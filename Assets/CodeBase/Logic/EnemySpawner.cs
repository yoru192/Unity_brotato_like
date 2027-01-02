using System.Collections.Generic;
using System.Threading.Tasks;
using CodeBase.Enemy;
using CodeBase.Infrastructure.Factory;
using CodeBase.StaticData.Enemy;
using Pathfinding;
using CodeBase.Logic.Arena;
using UnityEngine;

namespace CodeBase.Logic
{
    public class EnemySpawner : MonoBehaviour
    {
        [Header("Spawn Settings")]
        public Transform player;
        public float minDistanceFromPlayer = 5f;

        [Header("Off-screen spawning (arena scenes)")]
        [Tooltip("How far outside the camera view enemies appear, in units.")]
        [SerializeField] private float offscreenMargin = 3f;
        [Tooltip("Keep spawns this far inside the arena bounds.")]
        [SerializeField] private float boundsInset = 1f;
        [Tooltip("Elliptical arenas: how far inside the ellipse spawns stay (border wall depth + a margin).")]
        [SerializeField] private float ellipseWallInset = 6f;

        [Header("Recycling (enemies left far behind come back just off-screen)")]
        [Tooltip("An enemy further than this outside the camera view is moved to a fresh off-screen spot.")]
        [SerializeField] private float recycleMargin = 14f;
        [Tooltip("Seconds between checks.")]
        [SerializeField] private float recycleInterval = 0.5f;

        private float _recycleTimer;

        /// <summary>A tracked enemy died (the wave objective counts these).</summary>
        public event System.Action EnemyKilled;

        private IGameFactory _gameFactory;
        private List<GameObject> _spawnedEnemies = new List<GameObject>();
        // Pooled enemies stay here after they are gone; Track writes the type again in their next life.
        private readonly Dictionary<GameObject, EnemyTypeId> _types = new Dictionary<GameObject, EnemyTypeId>();
        private List<Vector2> _spawnPositions;
        // Kept to unsubscribe from enemies that leave without dying (an exploded Kamikadze): they are pooled, and
        // a leftover handler would count their next death twice.
        private readonly Dictionary<GameObject, (EnemyDeath death, System.Action onDying)> _deathHandlers =
            new Dictionary<GameObject, (EnemyDeath death, System.Action onDying)>();

        /// <summary>Enemies of the fight that are alive now. The boss is not among them.</summary>
        public IReadOnlyList<GameObject> Alive => _spawnedEnemies;

        private bool _spawnOffscreen;
        private Rect _arenaBounds;
        private ArenaShape _arenaShape;
        private Camera _camera;

        public void Construct(IGameFactory gameFactory, List<Vector2> spawnPositions, Transform playerTransform)
        {
            _gameFactory = gameFactory;
            _spawnPositions = spawnPositions;
            player = playerTransform;
        }

        /// <summary>
        /// Spawns enemies on a ring just outside the camera view around the player (clamped to the arena)
        /// instead of the fixed spawn points.
        /// </summary>
        public void SpawnOffscreen(Rect arenaBounds, Camera viewCamera, ArenaShape arenaShape = ArenaShape.Rectangle)
        {
            _spawnOffscreen = true;
            _arenaBounds = arenaBounds;
            _arenaShape = arenaShape;
            _camera = viewCamera;
        }

        private void Update()
        {
            if (!_spawnOffscreen) return;

            _recycleTimer -= Time.deltaTime;
            if (_recycleTimer > 0f) return;
            _recycleTimer = recycleInterval;

            RecycleFarEnemies();
        }

        /// <summary>
        /// Like Vampire Survivors: an enemy left far behind (the hero ran off) does not walk across the whole arena
        /// through A*; it reappears just off-screen. Enemies in a scripted move (dash, escape) are left alone.
        /// </summary>
        private void RecycleFarEnemies()
        {
            Vector2 center = ViewCenter();
            Vector2 half = ViewHalfSize();
            for (int i = 0; i < _spawnedEnemies.Count; i++)
            {
                GameObject enemy = _spawnedEnemies[i];
                if (enemy == null || !enemy.activeInHierarchy) continue;

                Vector2 offset = (Vector2)enemy.transform.position - center;
                if (!IsFarOutsideView(offset, half, recycleMargin)) continue;

                if (!enemy.TryGetComponent(out FollowerEntity ai) || !ai.simulateMovement) continue;
                if (enemy.TryGetComponent(out EnemyHealth health) && health.Current <= 0f) continue;

                ai.Teleport(OffscreenSpawnPosition(), true);
            }
        }

        /// <summary>Whether a point at <paramref name="offset"/> from the view centre is more than
        /// <paramref name="margin"/> outside a view of <paramref name="halfSize"/>.</summary>
        public static bool IsFarOutsideView(Vector2 offset, Vector2 halfSize, float margin) =>
            Mathf.Abs(offset.x) > halfSize.x + margin || Mathf.Abs(offset.y) > halfSize.y + margin;

        private Vector2 ViewCenter() =>
            _camera != null ? (Vector2)_camera.transform.position
            : player != null ? (Vector2)player.position : _arenaBounds.center;

        private Vector2 ViewHalfSize()
        {
            float halfHeight = _camera != null ? _camera.orthographicSize : 20f;
            float halfWidth = _camera != null ? halfHeight * _camera.aspect : halfHeight * 16f / 9f;
            return new Vector2(halfWidth, halfHeight);
        }

        public Task<GameObject> TrySpawnEnemy(EnemyTypeId enemyTypeId, int maxAlive) =>
            TrySpawnEnemyAt(enemyTypeId, maxAlive, PickSpawnPosition(), 0f);

        /// <summary>A spawn point for the next enemy or pack: just off-screen in arenas, else a fixed point.</summary>
        public Vector2 PickSpawnPosition()
        {
            if (_spawnOffscreen)
                return OffscreenSpawnPosition();
            return _spawnPositions != null && _spawnPositions.Count > 0 ? GetValidSpawnPosition() : Vector2.zero;
        }

        /// <summary>
        /// Spawns within <paramref name="scatter"/> of <paramref name="center"/> (a pack member), moved onto a walkable
        /// spot inside the arena. Null when <paramref name="maxAlive"/> enemies are already alive.
        /// </summary>
        public async Task<GameObject> TrySpawnEnemyAt(EnemyTypeId enemyTypeId, int maxAlive, Vector2 center, float scatter)
        {
            if (_spawnedEnemies.Count >= maxAlive)
                return null;

            if (!_spawnOffscreen && (_spawnPositions == null || _spawnPositions.Count == 0))
                return null;

            Vector2 spawnPosition = scatter > 0f ? ClampToArena(center + Random.insideUnitCircle * scatter) : center;
            GameObject enemy = await _gameFactory.CreateEnemy(enemyTypeId, spawnPosition);

            if (enemy != null)
                Track(enemy, enemyTypeId);

            return enemy;
        }

        /// <summary>Turns a just-spawned enemy into a champion (see <see cref="IGameFactory.MakeChampion"/>).</summary>
        public bool MakeChampion(GameObject enemy, EnemyTypeId enemyTypeId) =>
            _gameFactory.MakeChampion(enemy, enemyTypeId);

        /// <summary>
        /// Counts an enemy spawned elsewhere (Splitter children) as part of the current wave: the wave waits
        /// for it and <see cref="KillAll"/> reaches it. Ignores <c>maxAlive</c>.
        /// </summary>
        public void Track(GameObject enemy, EnemyTypeId enemyTypeId)
        {
            if (enemy == null) return;

            _types[enemy] = enemyTypeId;
            if (_spawnedEnemies.Contains(enemy)) return;

            _spawnedEnemies.Add(enemy);

            EnemyDeath death = enemy.GetComponent<EnemyDeath>();
            if (death != null)
            {
                void HandleDying()
                {
                    _spawnedEnemies.Remove(enemy);
                    StopListening(enemy);
                    EnemyKilled?.Invoke();
                }
                death.OnDying += HandleDying;
                _deathHandlers[enemy] = (death, HandleDying);
            }
        }

        private void StopListening(GameObject enemy)
        {
            if (_deathHandlers.Remove(enemy, out (EnemyDeath death, System.Action onDying) handler))
                handler.death.OnDying -= handler.onDying;
        }

        /// <summary>
        /// Спавнить ворога (боса) на точці спавну, чия відстань до гравця найближча до preferredDistance,
        /// без ліміту maxAlive і без обліку в цьому спавнері — щоб звичайні хвилі не чекали на його смерть.
        /// </summary>
        public Task<GameObject> SpawnUntracked(EnemyTypeId enemyTypeId, float preferredDistance)
        {
            return _gameFactory.CreateEnemy(enemyTypeId, SpawnPositionNearDistance(preferredDistance));
        }

        private Vector2 SpawnPositionNearDistance(float preferredDistance)
        {
            if (_spawnOffscreen && player != null)
                return ClampToArena((Vector2)player.position + Random.insideUnitCircle.normalized * preferredDistance);

            if (_spawnPositions == null || _spawnPositions.Count == 0)
                return player != null ? (Vector2)player.position + Vector2.right * preferredDistance : Vector2.zero;
            if (player == null)
                return _spawnPositions[0];

            Vector2 best = _spawnPositions[0];
            float bestError = float.MaxValue;
            foreach (Vector2 position in _spawnPositions)
            {
                float error = Mathf.Abs(Vector2.Distance(position, player.position) - preferredDistance);
                if (error < bestError)
                {
                    bestError = error;
                    best = position;
                }
            }
            return best;
        }

        /// <summary>Добиває всіх живих ворогів зі спавнера (після смерті боса). Нагороди падають як завжди.</summary>
        /// <param name="withRewards">False at the end of a won fight: the leftovers vanish without XP or gold.</param>
        public void KillAll(bool withRewards = true)
        {
            // Копія: смерть прибирає ворога з _spawnedEnemies через OnDying.
            GameObject[] alive = _spawnedEnemies.ToArray();
            foreach (GameObject enemy in alive)
            {
                if (enemy == null || !enemy.activeInHierarchy) continue;
                if (enemy.TryGetComponent(out EnemyHealth health) && health.Current > 0f)
                {
                    if (enemy.TryGetComponent(out EnemyDeath death))
                    {
                        death.SuppressOnDeathEffects = true;
                        if (!withRewards)
                            death.RewardMultiplier = 0f;
                    }
                    health.TakeStatusDamage(health.Current, DamageElement.Physical);
                }
            }
        }

        private Vector2 OffscreenSpawnPosition()
        {
            // Centre on the camera, not the player: near the arena edge the camera is clamped and the
            // player is no longer in the middle of the view.
            Vector2 center = ViewCenter();
            Vector2 half = ViewHalfSize() + new Vector2(offscreenMargin, offscreenMargin);

            // A random point on the rectangle just outside the view. Near the arena edge one side may be
            // outside the walls; clamping would pull it back on screen, so retry a few times.
            Vector2 candidate = center;
            for (int attempt = 0; attempt < 8; attempt++)
            {
                candidate = ClampToArena(center + PointOnRectPerimeter(half));
                Vector2 offset = candidate - center;
                if (Mathf.Abs(offset.x) >= half.x - 0.01f || Mathf.Abs(offset.y) >= half.y - 0.01f)
                    return candidate;
            }

            return candidate;
        }

        private static Vector2 PointOnRectPerimeter(Vector2 half)
        {
            float perimeter = 4f * (half.x + half.y);
            float t = Random.value * perimeter;

            if (t < 2f * half.x) return new Vector2(-half.x + t, half.y);
            t -= 2f * half.x;
            if (t < 2f * half.x) return new Vector2(-half.x + t, -half.y);
            t -= 2f * half.x;
            if (t < 2f * half.y) return new Vector2(-half.x, -half.y + t);
            t -= 2f * half.y;
            return new Vector2(half.x, -half.y + t);
        }

        /// <summary>Clamps to the arena and moves the point off obstacles onto the nearest walkable node.</summary>
        private Vector2 ClampToArena(Vector2 position)
        {
            if (!_spawnOffscreen)
                return position;

            // An elliptical arena has its wall inside the bounds: keep spawns inside the wall, not in the filled corners.
            float inset = _arenaShape == ArenaShape.Ellipse ? ellipseWallInset : boundsInset;
            Vector2 clamped = _arenaShape.Clamp(_arenaBounds, position, inset);

            if (AstarPath.active == null)
                return clamped;

            NNInfo nearest = AstarPath.active.GetNearest(clamped, NNConstraint.Walkable);
            return nearest.node != null ? (Vector2)nearest.position : clamped;
        }

        private Vector2 GetValidSpawnPosition()
        {
            if (_spawnPositions.Count == 0)
                return Vector2.zero;

            int maxAttempts = _spawnPositions.Count * 2;
            int attempts = 0;

            while (attempts < maxAttempts)
            {
                Vector2 spawnPos = _spawnPositions[Random.Range(0, _spawnPositions.Count)];

                if (player != null)
                {
                    float distance = Vector2.Distance(spawnPos, player.position);
                    if (distance >= minDistanceFromPlayer)
                    {
                        return spawnPos;
                    }
                }
                else
                {
                    return spawnPos;
                }

                attempts++;
            }

            Debug.LogWarning($"Could not find spawn point with minimum distance {minDistanceFromPlayer} from player after {maxAttempts} attempts");
            return _spawnPositions[Random.Range(0, _spawnPositions.Count)];
        }
        
        public void CleanupDeadEnemies()
        {
            for (int i = _spawnedEnemies.Count - 1; i >= 0; i--)
            {
                GameObject enemy = _spawnedEnemies[i];
                if (enemy != null && enemy.activeInHierarchy) continue;

                _spawnedEnemies.RemoveAt(i);
                StopListening(enemy);
            }
        }
        
        public void ReturnAllEnemies()
        {
            foreach (var enemy in _spawnedEnemies)
            {
                StopListening(enemy);
                if (enemy != null && enemy.activeInHierarchy)
                    ObjectPoolManager.ReturnObjectToPool(enemy, ObjectPoolManager.PoolType.Enemy);
            }
            _spawnedEnemies.Clear();
        }

        public int GetAliveEnemiesCount()
        {
            return _spawnedEnemies.Count;
        }

        /// <summary>How many of the living enemies are of this type.</summary>
        public int CountAlive(EnemyTypeId enemyTypeId)
        {
            // Counted afresh: a Spore Bomb that blows itself up sends no death event, a running total would drift.
            int count = 0;
            foreach (GameObject enemy in _spawnedEnemies)
            {
                if (enemy != null && _types.TryGetValue(enemy, out EnemyTypeId type) && type == enemyTypeId)
                    count++;
            }
            return count;
        }
    }
}