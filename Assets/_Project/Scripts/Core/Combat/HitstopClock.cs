using System;

namespace PixelSoul.Core.Combat
{
    public sealed class HitstopClock
    {
        public float RemainingTime { get; private set; }
        public bool IsFrozen => RemainingTime > 0f;

        public void Trigger(float duration)
        {
            if (duration > 0f && duration <= float.MaxValue)
                RemainingTime = Math.Max(RemainingTime, duration);
        }

        public float Step(float deltaTime)
        {
            if (!(deltaTime > 0f && deltaTime <= float.MaxValue)) return 0f;
            float frozen = Math.Min(deltaTime, RemainingTime);
            RemainingTime -= frozen;
            return deltaTime - frozen;
        }

        public void Clear() => RemainingTime = 0f;
    }
}
