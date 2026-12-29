using System.Collections.Generic;
using CodeBase.Logic;
using CodeBase.StaticData.Weapon;
using CodeBase.Weapon.ArrowWeapon;
using Pathfinding;
using UnityEngine;

namespace CodeBase.Weapon.Mutation
{
    /// <summary>
    /// Bow transformation: the shot goes up and falls on the densest group. It cannot miss, but it lands with a delay,
    /// and the miss chance of the distance becomes scatter. Every Multishot arrow is one more rain on another group.
    /// </summary>
    [RequireComponent(typeof(ArrowAttack))]
    public class ArrowRainMutation : ArrowShotHandler
    {
        private readonly List<Vector2> _candidates = new List<Vector2>(64);
        private readonly List<Collider2D> _candidateColliders = new List<Collider2D>(64);
        private readonly List<Vector2> _taken = new List<Vector2>(8);

        private ArrowAttack _bow;
        private WeaponMutationLevel _level;
        private GameObject _rainPrefab;

        public void Construct(WeaponMutationLevel level, GameObject rainPrefab)
        {
            _level = level;
            _rainPrefab = rainPrefab;
            _bow = GetComponent<ArrowAttack>();
            _bow.DirectDamageFactor = level.directDamageFactor;
            _bow.CooldownFactor = level.cooldownFactor;
            _bow.ShotHandler = this;
        }

        public override Vector2 Shoot(List<Collider2D> targets, int count, int arrows)
        {
            CollectCandidates(targets, count);

            _taken.Clear();
            for (int i = 0; i < arrows; i++)
            {
                int index = PickDensest(_candidates, _taken, _level.rainRadius);

                // Everyone is covered already: one more rain near the first one.
                Vector2 point = index >= 0
                    ? _candidates[index]
                    : _taken[0] + Random.insideUnitCircle * _level.rainRadius;
                Vector2 lead = index >= 0 ? LeadOf(_candidateColliders[index]) : Vector2.zero;
                _taken.Add(point);
                DropRain(point + lead, _bow.ArrowFactor(i, point));
            }

            _candidateColliders.Clear();
            return _taken[0];
        }

        private void CollectCandidates(List<Collider2D> targets, int count)
        {
            _candidates.Clear();
            _candidateColliders.Clear();
            Vector2 origin = transform.position;
            for (int i = 0; i < count; i++)
            {
                Vector2 position = targets[i].transform.position;

                // The first one is the nearest: it stays even when everybody is far away.
                if (i > 0 && (position - origin).sqrMagnitude > _level.rainRange * _level.rainRange) continue;

                _candidates.Add(position);
                _candidateColliders.Add(targets[i]);
            }
        }

        // Enemies keep walking while the arrows fall.
        private Vector2 LeadOf(Collider2D target)
        {
            IAstarAI agent = target.GetComponentInParent<IAstarAI>();
            return agent != null ? (Vector2)agent.velocity * _level.rainDelay : Vector2.zero;
        }

        private void DropRain(Vector2 point, float damageFactor)
        {
            point += Random.insideUnitCircle * (_bow.MissShareAt(point) * _level.rainScatter);

            GameObject rain = ObjectPoolManager.SpawnObject(_rainPrefab, point, Quaternion.identity,
                ObjectPoolManager.PoolType.Projectile);
            rain.GetComponent<ArrowRain>().Launch(_bow, _level, damageFactor);
        }

        /// <summary>
        /// Index of the point with the most others within <paramref name="radius"/>, skipping points that a taken circle
        /// already covers. The earlier one wins a tie. -1 if all are covered. Covered by ArrowRainTests.
        /// </summary>
        public static int PickDensest(List<Vector2> points, List<Vector2> taken, float radius)
        {
            float sqrRadius = radius * radius;
            int best = -1;
            int bestCount = 0;
            for (int i = 0; i < points.Count; i++)
            {
                if (CountWithin(taken, points[i], sqrRadius) > 0) continue;

                int count = CountWithin(points, points[i], sqrRadius);
                if (count <= bestCount) continue;

                bestCount = count;
                best = i;
            }

            return best;
        }

        private static int CountWithin(List<Vector2> points, Vector2 center, float sqrRadius)
        {
            int count = 0;
            for (int i = 0; i < points.Count; i++)
            {
                if ((points[i] - center).sqrMagnitude <= sqrRadius)
                    count++;
            }

            return count;
        }
    }
}
