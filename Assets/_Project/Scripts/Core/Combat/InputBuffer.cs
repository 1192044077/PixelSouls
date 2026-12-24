using System.Collections.Generic;

namespace PixelSoul.Core.Combat
{
    public enum InputCommandType
    {
        None = 0,
        LightAttack = 1,
        HeavyAttack = 2,
        Roll = 3,
        Parry = 4,
        Heal = 5,
        Jump = 6,
        Interact = 7,
        QuickDrop = 8,
        SwapWeapon = 9
    }

    /// <summary>
    /// 确定性输入缓冲器（默认 0.15s TTL）。
    /// 在受击局部顿帧或动作后摇期间继续接收按键，在取消窗打开时立即消费，确保类魂手感跟手。
    /// </summary>
    public sealed class InputBuffer
    {
        private const double Tolerance = 1e-6;
        private readonly Dictionary<InputCommandType, (double time, long sequence)> _entries = new(8);
        private long _sequence;

        public InputBuffer(double bufferDuration = PixelConstants.DefaultInputBufferSeconds)
        {
            BufferDuration = bufferDuration > 0 ? bufferDuration : PixelConstants.DefaultInputBufferSeconds;
        }

        public double BufferDuration { get; }

        public void Record(InputCommandType command, double currentTime)
        {
            if (command != InputCommandType.None && !double.IsNaN(currentTime) && !double.IsInfinity(currentTime))
                _entries[command] = (currentTime, ++_sequence);
        }

        public bool HasBuffered(InputCommandType command, double currentTime)
        {
            if (!_entries.TryGetValue(command, out var entry) || !(currentTime >= entry.time))
                return false;
            if (currentTime - entry.time <= BufferDuration + Tolerance)
                return true;

            _entries.Remove(command);
            return false;
        }

        public bool TryConsume(InputCommandType command, double currentTime)
        {
            return HasBuffered(command, currentTime) && _entries.Remove(command);
        }

        private InputCommandType Pick(double now, InputCommandType best, InputCommandType candidate)
        {
            if (!HasBuffered(candidate, now))
                return best;
            if (best == InputCommandType.None)
                return candidate;

            var a = _entries[best];
            var b = _entries[candidate];
            return b.time > a.time || (b.time == a.time && b.sequence > a.sequence) ? candidate : best;
        }

        public InputCommandType TryConsumeMostRecent(double currentTime, InputCommandType a, InputCommandType b)
            => TryConsumeMostRecent(currentTime, a, b, InputCommandType.None);

        public InputCommandType TryConsumeMostRecent(double currentTime, InputCommandType a,
            InputCommandType b, InputCommandType c)
        {
            var best = Pick(currentTime, InputCommandType.None, a);
            best = Pick(currentTime, best, b);
            best = Pick(currentTime, best, c);
            _entries.Remove(best);
            return best;
        }

        public InputCommandType TryConsumeMostRecent(double currentTime, params InputCommandType[] candidates)
        {
            var best = InputCommandType.None;
            foreach (var candidate in candidates)
                best = Pick(currentTime, best, candidate);
            _entries.Remove(best);
            return best;
        }

        public void Clear() => _entries.Clear();
    }
}
