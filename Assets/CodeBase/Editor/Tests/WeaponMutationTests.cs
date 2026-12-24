using System.Collections.Generic;
using CodeBase.Data;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.Infrastructure.Services.WeaponMutation;
using CodeBase.StaticData.Map;
using CodeBase.StaticData.Weapon;
using NUnit.Framework;
using UnityEngine;

namespace CodeBase.Editor.Tests
{
    public class WeaponMutationTests
    {
        private readonly List<Object> _created = new List<Object>();
        private FakeStaticDataService _staticData;
        private WeaponMutationService _service;
        private State _state;
        private WeaponMutationStaticData _fireDragon;
        private WeaponMutationStaticData _ricochet;
        private WeaponMutationStaticData _otherSword;

        [SetUp]
        public void SetUp()
        {
            _fireDragon = Create(WeaponMutationId.FireDragon, WeaponTypeId.Melee);
            _otherSword = Create(WeaponMutationId.Whirlwind, WeaponTypeId.Melee);
            _ricochet = Create(WeaponMutationId.Ricochet, WeaponTypeId.Arrow);

            _staticData = new FakeStaticDataService();
            _staticData.WeaponMutations.AddRange(new[] { _fireDragon, _otherSword, _ricochet });
            var progress = new PersistentProgressService { Progress = new PlayerProgress("Arena") };
            _state = progress.Progress.playerState;
            _service = new WeaponMutationService(_staticData, progress);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object asset in _created)
                Object.DestroyImmediate(asset);
            _created.Clear();
        }

        [Test]
        public void Offers_OnlyForOwnedWeapons()
        {
            CollectionAssert.IsEmpty(_service.GetOffers());

            _state.OwnedWeapons.Add(WeaponTypeId.Melee);
            CollectionAssert.AreEquivalent(new[] { _fireDragon, _otherSword }, _service.GetOffers());
        }

        [Test]
        public void TakenMutation_ClosesTheOthersOfThatWeapon()
        {
            _state.OwnedWeapons.Add(WeaponTypeId.Melee);
            _state.OwnedWeapons.Add(WeaponTypeId.Arrow);
            _service.Take(WeaponMutationId.FireDragon);

            CollectionAssert.AreEquivalent(new[] { _fireDragon, _ricochet }, _service.GetOffers());
            Assert.AreEqual(2, _service.NextLevel(_fireDragon));

            _service.Take(WeaponMutationId.Whirlwind);
            Assert.AreEqual(1, _state.weaponMutations.Count);
        }

        [Test]
        public void MaxLevel_IsNotOfferedAnyMore()
        {
            _state.OwnedWeapons.Add(WeaponTypeId.Arrow);
            for (int i = 0; i < 5; i++)
                _service.Take(WeaponMutationId.Ricochet);

            Assert.IsTrue(_service.TryGet(WeaponTypeId.Arrow, out WeaponMutationStaticData taken, out int level));
            Assert.AreSame(_ricochet, taken);
            Assert.AreEqual(2, level);
            CollectionAssert.IsEmpty(_service.GetOffers());
        }

        [Test]
        public void EliteReward_FollowsTheChanceAndAwakensTheTakenForm()
        {
            _state.OwnedWeapons.Add(WeaponTypeId.Melee);
            Assert.IsNull(_service.RollEliteReward(), "no map settings");

            _staticData.MapSettings = ScriptableObject.CreateInstance<MapStaticData>();
            _created.Add(_staticData.MapSettings);
            _staticData.MapSettings.eliteMutationChance = 0f;
            Assert.IsNull(_service.RollEliteReward());

            // Random.value can be exactly 1.
            _staticData.MapSettings.eliteMutationChance = 1.1f;
            Assert.IsNotNull(_service.RollEliteReward());

            _service.Take(WeaponMutationId.FireDragon);
            Assert.AreSame(_fireDragon, _service.RollEliteReward());

            _service.Take(WeaponMutationId.FireDragon);
            Assert.IsNull(_service.RollEliteReward(), "already awakened");
        }

        [Test]
        public void Assets_AreComplete()
        {
            WeaponMutationStaticData[] assets =
                Resources.LoadAll<WeaponMutationStaticData>("StaticData/WeaponMutations");
            var ids = new HashSet<WeaponMutationId>();

            Assert.GreaterOrEqual(assets.Length, 4);
            foreach (WeaponMutationStaticData asset in assets)
            {
                Assert.IsTrue(ids.Add(asset.id), $"{asset.name}: duplicate id");
                Assert.AreEqual(2, asset.MaxLevel, asset.name);
                Assert.IsTrue(asset.icon, asset.name);
                Assert.IsNotEmpty(asset.displayName, asset.name);
                foreach (WeaponMutationLevel level in asset.levels)
                {
                    Assert.IsNotEmpty(level.description, asset.name);
                    Assert.Greater(level.price, 0, asset.name);
                }
            }

            AssertEffect<CodeBase.Weapon.Mutation.FireWave>(assets, WeaponMutationId.FireDragon);
            AssertEffect<CodeBase.Weapon.Mutation.WhirlwindEffect>(assets, WeaponMutationId.Whirlwind);
            AssertEffect<CodeBase.Weapon.Mutation.ArrowRain>(assets, WeaponMutationId.ArrowRain);

            // The shop offers a choice of two for every weapon.
            foreach (WeaponTypeId weapon in new[] { WeaponTypeId.Melee, WeaponTypeId.Arrow })
                Assert.GreaterOrEqual(System.Array.FindAll(assets, a => a.weaponTypeId == weapon).Length, 2, weapon.ToString());
        }

        private static void AssertEffect<T>(WeaponMutationStaticData[] assets, WeaponMutationId id) where T : Component
        {
            WeaponMutationStaticData data = System.Array.Find(assets, a => a.id == id);
            Assert.IsTrue(data && data.effectPrefab && data.effectPrefab.GetComponent<T>(), id.ToString());
        }

        private WeaponMutationStaticData Create(WeaponMutationId id, WeaponTypeId weapon)
        {
            var data = ScriptableObject.CreateInstance<WeaponMutationStaticData>();
            data.id = id;
            data.weaponTypeId = weapon;
            for (int i = 0; i < 2; i++)
                data.levels.Add(new WeaponMutationLevel());
            _created.Add(data);
            return data;
        }
    }
}
