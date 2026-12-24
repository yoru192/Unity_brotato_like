using System.Collections.Generic;
using CodeBase.Weapon;
using CodeBase.Weapon.Mutation;
using NUnit.Framework;
using UnityEngine;

namespace CodeBase.Editor.Tests
{
    public class ArrowRainTests
    {
        private static readonly List<Vector2> Points = new List<Vector2>
        {
            new Vector2(1f, 0f), // the nearest, alone
            new Vector2(8f, 0f), new Vector2(9f, 0f), new Vector2(10f, 0f), // a group around the middle one
            new Vector2(0f, 9f), new Vector2(0f, 10f), // a pair
        };

        [Test]
        public void FirstRainFallsOnTheDensestGroup() =>
            Assert.AreEqual(2, ArrowRainMutation.PickDensest(Points, new List<Vector2>(), 1.5f));

        [Test]
        public void NextRainsCoverOtherGroupsUntilNobodyIsLeft()
        {
            var taken = new List<Vector2> { Points[2] };
            Assert.AreEqual(4, ArrowRainMutation.PickDensest(Points, taken, 1.5f));

            taken.Add(Points[4]);
            Assert.AreEqual(0, ArrowRainMutation.PickDensest(Points, taken, 1.5f));

            taken.Add(Points[0]);
            Assert.AreEqual(-1, ArrowRainMutation.PickDensest(Points, taken, 1.5f));
        }

        [Test]
        public void WideSwingAddsReachToTheFullCircle()
        {
            Assert.AreEqual(2f, MeleeWeapon.FullCircleRadius(2f, 0f));
            Assert.AreEqual(3f, MeleeWeapon.FullCircleRadius(2f, 180f));
        }
    }
}
