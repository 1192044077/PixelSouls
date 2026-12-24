using NUnit.Framework;
using PixelSoul.Gameplay.Input;

namespace PixelSoul.Tests.EditMode
{
    [TestFixture]
    public sealed class InputSourceTests
    {
        [TestCase(false, false, false, false)]
        [TestCase(true, false, false, false)]
        [TestCase(false, true, false, true)]
        [TestCase(true, true, false, false)]
        [TestCase(true, true, true, false)]
        [TestCase(true, false, true, true)]
        public void ShiftModifiesOnlyMouseAndHeavyWins(bool shift, bool click, bool rb, bool light)
        {
            var frame = new SoulslikeInputResolver().Resolve(new RawCombatInputState(
                shiftHeld: shift, mouseLeftPressed: click, gamepadRBPressed: rb));
            Assert.AreEqual(light, frame.LightAttackPressed);
            Assert.AreEqual(shift && click, frame.HeavyAttackPressed);
        }

        [TestCase(-2f, -1f)]
        [TestCase(-.2f, -.2f)]
        [TestCase(-.199f, 0f)]
        [TestCase(.19f, 0f)]
        [TestCase(.2f, .2f)]
        [TestCase(.75f, .75f)]
        [TestCase(2f, 1f)]
        [TestCase(float.NaN, 0f)]
        public void HorizontalDeadzoneAndClamp(float x, float expected)
        {
            var frame = new SoulslikeInputResolver().Resolve(new RawCombatInputState(moveX: x));
            Assert.AreEqual(expected, frame.Move.x);
            Assert.AreEqual(0f, frame.Move.y);
        }

        [Test]
        public void TriggerLatchIsPerPlayerAndRearmsStrictlyBelowQuarter()
        {
            var resolver = new SoulslikeInputResolver();
            bool Fire(float rt) => resolver.Resolve(new RawCombatInputState(gamepadRT: rt)).HeavyAttackPressed;
            Assert.IsFalse(Fire(.499f));
            Assert.IsTrue(Fire(.5f));
            Assert.IsFalse(Fire(1f));
            Assert.IsFalse(Fire(.25f));
            Assert.IsFalse(Fire(.51f));
            Assert.IsTrue(new SoulslikeInputResolver().Resolve(new RawCombatInputState(gamepadRT: .5f)).HeavyAttackPressed);
            Assert.IsFalse(Fire(.249f));
            Assert.IsTrue(Fire(.5f));
        }

        [TestCase(true, false, false)]
        [TestCase(false, true, false)]
        [TestCase(false, false, true)]
        [TestCase(false, false, false)]
        public void SwapBindings(bool q, bool y, bool right)
        {
            var frame = new SoulslikeInputResolver().Resolve(new RawCombatInputState(
                qPressed: q, gamepadYPressed: y, gamepadDPadRightPressed: right));
            Assert.AreEqual(q || y || right, frame.SwapWeaponPressed);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void BothDevicesSupportGuardRollAndHeal(bool pad)
        {
            var frame = new SoulslikeInputResolver().Resolve(new RawCombatInputState(
                mouseRightHeld: !pad, spacePressed: !pad, rPressed: !pad,
                gamepadLBHeld: pad, gamepadBPressed: pad, gamepadXPressed: pad));
            Assert.IsTrue(frame.GuardHeld && frame.RollPressed && frame.HealPressed);
            Assert.IsFalse(frame.JumpPressed || frame.InteractPressed || frame.CrouchHeld || frame.QuickDropPressed);
        }

        [Test]
        public void OldConstructorDefaultsSwapOff()
        {
            var frame = new PlayerInputSnapshot(default, true, false, false, false, false, false, false, false, true);
            Assert.IsTrue(frame.GuardHeld && frame.QuickDropPressed);
            Assert.IsFalse(frame.SwapWeaponPressed);
        }

        [Test]
        public void PlaybackIsFifoWithStickyFallbackAndClearResetsCounters()
        {
            var resolver = new SoulslikeInputResolver();
            var swap = resolver.Resolve(new RawCombatInputState(qPressed: true));
            var roll = resolver.Resolve(new RawCombatInputState(spacePressed: true));
            var source = new FakeInputSource { DefaultSnapshot = swap };
            source.Enqueue(roll);
            source.EnqueueRange(new[] { swap, default });
            Assert.AreEqual(3, source.PendingCount);
            Assert.IsTrue(source.ReadFrameSnapshot().RollPressed);
            Assert.IsTrue(source.ReadFrameSnapshot().SwapWeaponPressed);
            Assert.IsFalse(source.ReadFrameSnapshot().SwapWeaponPressed);
            Assert.IsTrue(source.ReadFrameSnapshot().SwapWeaponPressed);
            Assert.AreEqual(4, source.ReadCount);
            source.Enqueue(roll);
            source.Clear();
            Assert.AreEqual(0, source.PendingCount);
            Assert.AreEqual(0, source.ReadCount);
            Assert.IsTrue(source.ReadFrameSnapshot().SwapWeaponPressed);
        }
    }
}
