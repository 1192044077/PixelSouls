using System.Collections.Generic;
using NUnit.Framework;
using PixelSoul.Core.Combat;
using PixelSoul.Data.Combat;
using PixelSoul.Gameplay.Combat;
using PixelSoul.Gameplay.Input;
using UnityEngine;

namespace PixelSoul.Tests.EditMode
{
    [TestFixture]
    public sealed class OffhandShieldTests
    {
        private const float Frame = 1f / 12f;
        private readonly WeaponSpec _sword = new("sword", "Sword", WeaponArchetype.StraightSword,
            22, 18, 6, .6f, new[] { new AttackStepSpec("Slash", 3, 2, 4, 5, 6) }, null);
        private readonly WeaponSpec _great = new("great", "Great", WeaponArchetype.Greatsword,
            42, 40, 16, .8f, null, null);
        private readonly ShieldSpec _shield = new("shield.wood", 7, .95f, .5f);

        private static void Guard(PlayerCombatBrain player)
        {
            player.CaptureInput(new PlayerInputSnapshot(default, true, false, false, false,
                false, false, false, false, false), 0);
            player.StepFixed(Frame);
        }

        [TestCase(false, false, 8f, 17f)]
        [TestCase(true, false, 1f, 8.5f)]
        [TestCase(true, true, 4f, 17f)]
        [TestCase(false, true, 4f, 17f)]
        public void GuardUsesOnlyActiveSlot(bool equipped, bool twoHanded, float damage, float drain)
        {
            var gear = new PlayerEquipmentModel(twoHanded ? _great : _sword,
                offhandShield: equipped ? _shield : null);
            var player = new PlayerCombatBrain(null, gear);
            var actions = new List<string>();
            player.OnActionStarted += (name, _) => actions.Add(name);
            Guard(player);
            player.StepFixed(2 * Frame);
            bool active = equipped && !twoHanded;
            Assert.AreEqual(active, gear.IsOffhandActive);
            CollectionAssert.AreEqual(active ? new[] { "Parry_Shield", "Guard_Shield" }
                : new[] { "Parry", "Guard" }, actions);
            var result = player.ApplyDamage(new DamagePayload(20, 20, 0, -1, 0, true));
            Assert.AreEqual(DamageOutcome.Guarded, result.Outcome);
            Assert.AreEqual(damage, result.AppliedHealthDamage, .001f);
            Assert.AreEqual(drain, result.StaminaDrain);
            Assert.AreEqual(100 - drain, player.Stamina.CurrentStamina);
        }

        [Test] public void StowingPreservesWeightAndReactivatesOnReturn()
        {
            var gear = new PlayerEquipmentModel(_sword, _great);
            var player = new PlayerCombatBrain(null, gear);
            var flags = new List<bool>();
            var loads = new List<float>();
            player.OnOffhandShieldChanged += (_, active) => flags.Add(active);
            player.OnLoadChanged += (_, weight) => loads.Add(weight);
            gear.EquipOffhandShield(_shield);
            Assert.IsTrue(gear.TrySwapSlot());
            Assert.AreSame(_shield, gear.OffhandShield);
            Assert.AreEqual(29, gear.TotalEquippedWeight);
            Assert.AreEqual(LoadTier.Heavy, gear.CurrentRollSpec.Tier);
            gear.TrySwapSlot();
            gear.EquipOffhandShield(null);
            Assert.AreEqual(LoadTier.Medium, gear.CurrentLoadTier);
            CollectionAssert.AreEqual(new[] { true, false, true, false }, flags);
            CollectionAssert.AreEqual(new[] { 29f, 22f }, loads);
        }

        [Test] public void RemovingShieldDuringGuardDoesNotReopenParry()
        {
            var player = new PlayerCombatBrain(null, new PlayerEquipmentModel(_sword, offhandShield: _shield));
            string action = null;
            player.OnActionStarted += (name, _) => action = name;
            Guard(player);
            player.StepFixed(2 * Frame);
            player.Equipment.EquipOffhandShield(null);
            Assert.AreEqual("Guard", action);
            Assert.IsFalse(player.CurrentState.IsParryWindowActive);
        }

        [Test] public void AttackDurationIsAvailableInsideActionEvent()
        {
            var player = new PlayerCombatBrain(null, new PlayerEquipmentModel(_sword));
            float duration = 0;
            player.OnActionStarted += (_, _) => duration = player.CurrentActionDurationSeconds;
            player.CaptureInput(new PlayerInputSnapshot(default, false, false, true, false,
                false, false, false, false, false), 0);
            player.StepFixed(Frame);
            Assert.AreEqual(.75f, duration);
            player.StepFixed(9 * Frame);
            Assert.AreEqual(0f, duration);
        }

        [Test] public void ShieldSnapshotKeepsIndependentAsset()
        {
            var asset = ScriptableObject.CreateInstance<ShieldDataSO>();
            try
            {
                var spec = ShieldSpec.FromAsset(asset);
                Assert.AreSame(asset, spec.SourceAsset);
                Assert.AreEqual(asset.EquipWeight, spec.EquipWeight);
                Assert.AreEqual(asset.GuardDamageReduction, spec.GuardDamageReduction);
                Assert.AreEqual(asset.GuardStaminaDrainMultiplier, spec.GuardStaminaDrainMultiplier);
            }
            finally { Object.DestroyImmediate(asset); }
        }
    }
}
