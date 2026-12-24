using System.Collections.Generic;

namespace PixelSoul.Gameplay.Input
{
    public sealed class FakeInputSource : IPlayerInputSource
    {
        private readonly Queue<PlayerInputSnapshot> _pending = new();
        public PlayerInputSnapshot DefaultSnapshot { get; set; }
        public int PendingCount => _pending.Count;
        public int ReadCount { get; private set; }

        public void Enqueue(PlayerInputSnapshot snapshot) => _pending.Enqueue(snapshot);

        public void EnqueueRange(IEnumerable<PlayerInputSnapshot> snapshots)
        {
            foreach (var snapshot in snapshots) Enqueue(snapshot);
        }

        public void Clear()
        {
            _pending.Clear();
            ReadCount = 0;
        }

        public PlayerInputSnapshot ReadFrameSnapshot()
        {
            ReadCount++;
            return PendingCount == 0 ? DefaultSnapshot : _pending.Dequeue();
        }
    }
}
