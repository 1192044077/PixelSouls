using NUnit.Framework;
using PixelSoul.Core;
using PixelSoul.Core.Combat;

namespace PixelSoul.Tests.EditMode
{
    public sealed class InputBufferTests
    {
        [Test]
        public void TryConsume_WithinDefaultWindow_SucceedsOnce()
        {
            var buffer = new InputBuffer(PixelConstants.DefaultInputBufferSeconds);
            buffer.Record(InputCommandType.LightAttack, 1.00f);

            Assert.IsTrue(buffer.TryConsume(InputCommandType.LightAttack, 1.14f));
            Assert.IsFalse(buffer.TryConsume(InputCommandType.LightAttack, 1.145f));
        }

        [Test]
        public void TryConsume_AfterBufferWindowExpires_ReturnsFalse()
        {
            var buffer = new InputBuffer(0.15f);
            buffer.Record(InputCommandType.Roll, 2.00f);

            Assert.IsFalse(buffer.TryConsume(InputCommandType.Roll, 2.16f));
        }

        [Test]
        public void TryConsumeMostRecent_PicksLatestUnexpiredCommand()
        {
            var buffer = new InputBuffer(0.15f);
            buffer.Record(InputCommandType.LightAttack, 5.00f);
            buffer.Record(InputCommandType.Roll, 5.06f);

            InputCommandType consumed = buffer.TryConsumeMostRecent(
                5.12f,
                InputCommandType.LightAttack,
                InputCommandType.Roll);

            Assert.AreEqual(InputCommandType.Roll, consumed);
            Assert.IsTrue(buffer.HasBuffered(InputCommandType.LightAttack, 5.12f));
        }

        [TestCase(0.15, true)]
        [TestCase(0.1500005, true)]
        [TestCase(0.150002, false)]
        public void Boundary_UsesDoublePrecisionAndTolerance(double age, bool expected)
        {
            var buffer = new InputBuffer();
            buffer.Record(InputCommandType.Roll, 1000000d);
            Assert.AreEqual(expected, buffer.TryConsume(InputCommandType.Roll, 1000000d + age));
        }

        [Test]
        public void ClockRollback_PreservesInputUntilClearOrConsumption()
        {
            var buffer = new InputBuffer();
            buffer.Record(InputCommandType.Roll, 2);
            Assert.IsFalse(buffer.TryConsume(InputCommandType.Roll, 1));
            Assert.IsTrue(buffer.HasBuffered(InputCommandType.Roll, 2));
            buffer.Clear();
            Assert.IsFalse(buffer.TryConsume(InputCommandType.Roll, 2));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Ties_UseRecordOrderAcrossFixedArityOverloads(bool reverse)
        {
            var buffer = new InputBuffer();
            const InputCommandType roll = InputCommandType.Roll, hit = InputCommandType.LightAttack;
            var first = reverse ? roll : hit;
            var last = reverse ? hit : roll;
            buffer.Record(hit, 1);
            buffer.Record(roll, 1);
            Assert.AreEqual(roll, buffer.TryConsumeMostRecent(1, first, last));
            buffer.Record(roll, 1);
            Assert.AreEqual(roll, buffer.TryConsumeMostRecent(1, first, InputCommandType.Heal, last));
            Assert.IsTrue(buffer.TryConsume(hit, 1));
        }

        [Test]
        public void FixedArityCalls_DoNotAllocateAfterWarmup()
        {
            var buffer = new InputBuffer();
            void Consume()
            {
                buffer.Record(InputCommandType.Roll, 1);
                buffer.Record(InputCommandType.Heal, 1);
                buffer.TryConsumeMostRecent(1, InputCommandType.Roll, InputCommandType.Heal);
                buffer.TryConsumeMostRecent(1, InputCommandType.Roll, InputCommandType.Heal, InputCommandType.Jump);
            }
            Consume();
            long start = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++) Consume();
            long allocated = System.GC.GetAllocatedBytesForCurrentThread() - start;
            Assert.AreEqual(0L, allocated);
        }
    }
}
