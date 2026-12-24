using CodeBase.Logic;
using UnityEngine;

namespace CodeBase.Weapon.ArrowWeapon
{
    /// <summary>Lets a weapon transformation decide what an arrow does after it hits.</summary>
    public abstract class ProjectileHitHandler : MonoBehaviour
    {
        /// <summary>Called after the damage. Return true if the projectile was redirected and flies on.</summary>
        public abstract bool OnHit(Projectile projectile, IHealth target);
    }
}
