using System;
using System.Collections.Generic;
using NUnit.Framework;
using PixelSoul.Core.StateMachine;

namespace PixelSoul.Tests.EditMode
{
    public sealed class StateMachineTests
    {
        private sealed class RecordingState : IState
        {
            public readonly string Name;
            public readonly List<string> Log;

            public RecordingState(string name, List<string> log)
            {
                Name = name;
                Log = log;
            }

            public Action Entering;
            public Action Exiting;
            public void Enter()
            {
                Log.Add($"Enter:{Name}");
                Entering?.Invoke();
            }
            public void Tick(float deltaTime) => Log.Add($"Tick:{Name}");
            public void FixedTick(float fixedDeltaTime) => Log.Add($"FixedTick:{Name}");
            public void Exit()
            {
                Log.Add($"Exit:{Name}");
                Exiting?.Invoke();
            }
        }

        [Test]
        public void StateTransitions_InvokeLifecycleInStrictOrderAndIgnoreSelfTransition()
        {
            var log = new List<string>();
            var fsm = new StateMachine<RecordingState>();
            var idle = new RecordingState("Idle", log);
            var attack = new RecordingState("Attack", log);

            fsm.Initialize(idle);
            fsm.Tick(0.016f);
            fsm.ChangeState(idle); // 应忽略自切换
            fsm.ChangeState(attack);
            fsm.FixedTick(0.02f);

            CollectionAssert.AreEqual(
                new[] { "Enter:Idle", "Tick:Idle", "Exit:Idle", "Enter:Attack", "FixedTick:Attack" },
                log);
            Assert.AreSame(idle, fsm.PreviousState);
            Assert.AreSame(attack, fsm.CurrentState);
        }

        [Test]
        public void Initialize_RejectsNullAndRepeat()
        {
            var machine = new StateMachine<RecordingState>();
            Assert.Throws<ArgumentNullException>(() => machine.Initialize(null));
            var state = new RecordingState("A", new List<string>());
            machine.Initialize(state);
            Assert.Throws<InvalidOperationException>(() => machine.Initialize(state));
            CollectionAssert.AreEqual(new[] { "Enter:A" }, state.Log);
        }

        [Test]
        public void NestedEnterAndExit_PreserveLifecycleAndEventOrder()
        {
            var machine = new StateMachine<RecordingState>();
            var log = new List<string>();
            var a = new RecordingState("A", log);
            var b = new RecordingState("B", log);
            var c = new RecordingState("C", log);
            a.Entering = () => machine.ChangeState(b);
            a.Exiting = () => machine.ChangeState(c);
            machine.OnStateChanged += (prev, next) => log.Add($"{prev?.Name}>{next.Name}");
            machine.Initialize(a);
            CollectionAssert.AreEqual(new[] { "Enter:A", ">A", "Exit:A", "Enter:B", "A>B",
                "Exit:B", "Enter:C", "B>C" }, log);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void FailedCallback_ReleasesLockAndDropsPendingChanges(bool enter)
        {
            var machine = new StateMachine<RecordingState>();
            var log = new List<string>();
            var a = new RecordingState("A", log);
            var b = new RecordingState("B", log);
            var c = new RecordingState("C", log);
            machine.Initialize(a);
            Action fail = () =>
            {
                machine.ChangeState(c);
                throw new InvalidOperationException();
            };
            if (enter) b.Entering = fail;
            else a.Exiting = fail;
            Assert.Throws<InvalidOperationException>(() => machine.ChangeState(b));
            a.Exiting = b.Entering = null;
            machine.ChangeState(b);
            Assert.AreSame(b, machine.CurrentState);
            CollectionAssert.DoesNotContain(log, "Enter:C");
        }

        [Test]
        public void TransitionCycle_IsBounded()
        {
            var machine = new StateMachine<RecordingState>();
            var log = new List<string>();
            var a = new RecordingState("A", log);
            var b = new RecordingState("B", log);
            a.Entering = () => machine.ChangeState(b);
            b.Entering = () => machine.ChangeState(a);
            Assert.Throws<InvalidOperationException>(() => machine.Initialize(a));
        }
    }
}
