using CodeBase.StaticData.Hero;
using CodeBase.StaticData.Weapon;
using NUnit.Framework;
using UnityEngine;

namespace CodeBase.Editor.Tests
{
    public class HeroLookTests
    {
        [Test]
        public void HeroesWithoutAStarterSwordDoNotLookLikeTheDefaultKnight()
        {
            foreach (HeroStaticData hero in Resources.LoadAll<HeroStaticData>("StaticData/Heroes"))
            {
                if (hero.heroTypeId == HeroTypeId.Unknown || hero.startWeapons.Contains(WeaponTypeId.Melee))
                    continue;

                Assert.IsTrue(hero.look.IsSet, hero.name);
                Assert.IsFalse(hero.look.armor.Contains(null), hero.name);
                Assert.IsNotNull(hero.look.hair, hero.name);
                foreach (string part in new[] { "Riser", "Limb" })
                    Assert.IsTrue(hero.look.bow.Exists(s => s && s.name == part), $"{hero.name}: {part}");
            }
        }
    }
}
