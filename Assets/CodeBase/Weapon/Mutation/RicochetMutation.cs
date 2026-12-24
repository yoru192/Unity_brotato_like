using System.Collections.Generic;
using CodeBase.Common;
using CodeBase.Enemy;
using CodeBase.Logic;
using CodeBase.StaticData.Weapon;
using CodeBase.Weapon.ArrowWeapon;
using UnityEngine;

namespace CodeBase.Weapon.Mutation
{
    /// <summary>Bow transformation: an arrow that hit flies on to the nearest enemy it has not hit yet.</summary>
    [RequireComponent(typeof(ArrowAttack))]
    public class RicochetMutation : ProjectileHitHandler
    {
        private static readonly List<Collider2D> QueryBuffer = new List<Collider2D>(64);

        private WeaponMutationLevel _level;
        private ContactFilter2D _filter;

        public void Construct(WeaponMutationLevel level)
        {
            _level = level;
            _filter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = PhysicsLayers.HittableMask,
                useTriggers = Physics2D.queriesHitTriggers
            };

            ArrowAttack bow = GetComponent<ArrowAttack>();
            bow.DirectDamageFactor = level.directDamageFactor;
            bow.HitHandler = this;
        }

        public override bool OnHit(Projectile projectile, IHealth target)
        {
            // The first hit is the shot itself, every next one is a bounce.
            if (projectile.HitCount > _level.bounces) return false;

            Transform next = FindNext(projectile);
            if (next == null) return false;

            projectile.Redirect(next, _level.bounceDamageFactor);
            return true;
        }

        private Transform FindNext(Projectile projectile)
        {
            Vector2 origin = projectile.transform.position;
            int count = Physics2D.OverlapCircle(origin, _level.bounceRadius, _filter, QueryBuffer);

            Transform nearest = null;
            float nearestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Transform candidate = QueryBuffer[i].transform;
                float distance = ((Vector2)candidate.position - origin).sqrMagnitude;
                if (distance >= nearestDistance) continue;

                EnemyHealth health = QueryBuffer[i].GetComponentInParent<EnemyHealth>();
                if (health == null || health.Current <= 0f || projectile.HasHit(health)) continue;

                nearest = candidate;
                nearestDistance = distance;
            }

            QueryBuffer.Clear();
            return nearest;
        }
    }
}
