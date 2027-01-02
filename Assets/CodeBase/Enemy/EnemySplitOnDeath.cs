using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CodeBase.Common;
using CodeBase.Infrastructure.Factory;
using CodeBase.Infrastructure.Services;
using CodeBase.Infrastructure.Services.Vfx;
using CodeBase.Logic;
using CodeBase.StaticData.Enemy;
using CodeBase.StaticData.Vfx;
using UnityEngine;

namespace CodeBase.Enemy
{
    /// <summary>
    /// Splitter: on death spawns <see cref="EnemyStaticData.splitCount"/> enemies of
    /// <see cref="EnemyStaticData.splitIntoTypeId"/> around the corpse. They are tracked by the wave's
    /// <see cref="EnemySpawner"/> (the wave waits for them, <see cref="EnemySpawner.KillAll"/> reaches them).
    /// Skipped when the death comes from a clean-up (<see cref="EnemyDeath.SuppressOnDeathEffects"/>).
    /// </summary>
    [RequireComponent(typeof(EnemyDeath))]
    public class EnemySplitOnDeath : MonoBehaviour
    {
        private const float WallCheckRadius = 0.5f;

        private static readonly Collider2D[] WallBuffer = new Collider2D[1];
        private static readonly List<Vector2> Points = new List<Vector2>();

        private IGameFactory _factory;
        private EnemyTypeId _childType;
        private int _count;
        private float _scatter;
        private EnemyDeath _death;
        private IVfxService _vfx;

        public void Construct(IGameFactory factory, EnemyStaticData data)
        {
            _factory = factory;
            _childType = data.splitIntoTypeId;
            _count = data.splitCount;
            _scatter = data.splitScatter;
        }

        private void Awake()
        {
            _death = GetComponent<EnemyDeath>();
            _vfx = AllServices.Container.Single<IVfxService>();
        }

        private void OnEnable() => _death.OnDying += Split;

        private void OnDisable() => _death.OnDying -= Split;

        private void Split()
        {
            if (_factory == null || _count <= 0 || _death.SuppressOnDeathEffects) return;

            Vector2 center = transform.position;
            if (_vfx != null)
                _vfx.Play(VfxId.Split, center);

            float startAngle = UnityEngine.Random.Range(0f, 360f);
            PickSplitPoints(center, _count, _scatter, startAngle, IsInsideWall, Points);

            EnemySpawner spawner = _factory.EnemySpawner;
            foreach (Vector2 point in Points)
                _ = SpawnChild(point, spawner);
            Points.Clear();
        }

        private async Task SpawnChild(Vector2 position, EnemySpawner spawner)
        {
            try
            {
                GameObject child = await _factory.CreateEnemy(_childType, position);

                // The level may have been unloaded while the child was loading.
                if (child == null || spawner == null) return;

                spawner.Track(child, _childType);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        private static bool IsInsideWall(Vector2 point) =>
            Physics2D.OverlapCircleNonAlloc(point, WallCheckRadius, WallBuffer, PhysicsLayers.WallsMask) > 0;

        /// <summary>
        /// Fills <paramref name="result"/> with <paramref name="count"/> points spread evenly on a circle of
        /// <paramref name="scatter"/> around <paramref name="center"/>. A point inside a wall is pulled to half
        /// the distance, then to the centre (the corpse itself is always walkable).
        /// </summary>
        public static void PickSplitPoints(Vector2 center, int count, float scatter, float startAngleDeg,
            Func<Vector2, bool> isBlocked, List<Vector2> result)
        {
            result.Clear();
            if (count <= 0) return;

            float step = 360f / count;
            for (int i = 0; i < count; i++)
            {
                float rad = (startAngleDeg + step * i) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

                Vector2 point = center + dir * scatter;
                if (isBlocked(point))
                {
                    point = center + dir * (scatter * 0.5f);
                    if (isBlocked(point))
                        point = center;
                }

                result.Add(point);
            }
        }
    }
}
