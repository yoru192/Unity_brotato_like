using System.Collections.Generic;
using UnityEngine;

namespace CodeBase.Weapon.ArrowWeapon
{
    /// <summary>Lets a weapon transformation replace the bow's flying arrows with something else.</summary>
    public abstract class ArrowShotHandler : MonoBehaviour
    {
        /// <param name="targets">Enemy colliders in range, the nearest first. Only valid during the call.</param>
        /// <param name="count">How many of them are filled.</param>
        /// <param name="arrows">1 + the Multishot perk.</param>
        /// <returns>The point the hero turns the bow to.</returns>
        public abstract Vector2 Shoot(List<Collider2D> targets, int count, int arrows);
    }
}
