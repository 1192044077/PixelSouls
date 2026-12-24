using System.Collections.Generic;
using System;

namespace PixelSoul.Core.StateMachine
{
    /// <summary>
    /// 轻量无 GC 显式有限状态机，用于主角战斗、敌人 AI 与黑市议价状态管理。
    /// </summary>
    public sealed class StateMachine<TState> where TState : class, IState
    {
        private const int MaxTransitions = 32;
        private readonly Queue<TState> _pending = new(4);
        private bool _isTransitioning;

        public TState CurrentState { get; private set; }
        public TState PreviousState { get; private set; }

        public event Action<TState, TState> OnStateChanged;

        public void Initialize(TState initialState)
        {
            if (initialState == null)
                throw new ArgumentNullException(nameof(initialState));

            if (CurrentState != null || _isTransitioning)
                throw new InvalidOperationException("Already initialized. Use ChangeState.");

            ChangeState(initialState);
        }

        public void ChangeState(TState nextState)
        {
            if (nextState == null)
                throw new ArgumentNullException(nameof(nextState));

            _pending.Enqueue(nextState);
            if (_isTransitioning)
                return;

            _isTransitioning = true;
            try
            {
                int transitions = 0;
                while (_pending.Count > 0)
                {
                    TState next = _pending.Dequeue();
                    TState prev = CurrentState;
                    if (ReferenceEquals(prev, next))
                        continue;
                    if (++transitions > MaxTransitions)
                        throw new InvalidOperationException("State transition cycle detected.");

                    prev?.Exit();
                    PreviousState = prev;
                    CurrentState = next;
                    try
                    {
                        next.Enter();
                    }
                    catch
                    {
                        CurrentState = null;
                        throw;
                    }
                    OnStateChanged?.Invoke(prev, next);
                }
            }
            finally
            {
                _pending.Clear();
                _isTransitioning = false;
            }
        }

        public void Tick(float deltaTime)
        {
            CurrentState?.Tick(deltaTime);
        }

        public void FixedTick(float fixedDeltaTime)
        {
            CurrentState?.FixedTick(fixedDeltaTime);
        }
    }
}
