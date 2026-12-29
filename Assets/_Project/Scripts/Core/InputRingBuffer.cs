namespace StrikeZero.Core
{
    /// <summary>Zero-GC 150ms input ring buffer ensuring responsive Zunda, parry, and combo cancels.</summary>
    public sealed class InputRingBuffer
    {
        public const double WindowMs = 150.0;
        private const int Capacity = 32;

        private struct Entry
        {
            public BufferedAction Action;
            public double TimeMs;
            public bool Consumed;
        }

        private readonly Entry[] _ring = new Entry[Capacity];
        private int _writeIdx;
        private int _count;

        public void Clear()
        {
            _writeIdx = 0;
            _count = 0;
            for (int i = 0; i < Capacity; i++)
            {
                _ring[i].Consumed = true;
                _ring[i].TimeMs = -99999;
            }
        }

        public void Push(BufferedAction action, double nowMs)
        {
            _ring[_writeIdx] = new Entry { Action = action, TimeMs = nowMs, Consumed = false };
            _writeIdx = (_writeIdx + 1) % Capacity;
            if (_count < Capacity) _count++;
        }

        public bool Peek(BufferedAction action, double nowMs, double windowMs = WindowMs)
        {
            for (int i = 0; i < _count; i++)
            {
                int idx = (_writeIdx - 1 - i + Capacity) % Capacity;
                if (_ring[idx].Consumed) continue;
                if (nowMs - _ring[idx].TimeMs > windowMs) continue;
                if (_ring[idx].Action == action) return true;
            }
            return false;
        }

        public bool Consume(BufferedAction action, double nowMs, double windowMs = WindowMs)
        {
            for (int i = 0; i < _count; i++)
            {
                int idx = (_writeIdx - 1 - i + Capacity) % Capacity;
                if (_ring[idx].Consumed) continue;
                if (nowMs - _ring[idx].TimeMs > windowMs) continue;
                if (_ring[idx].Action == action)
                {
                    _ring[idx].Consumed = true;
                    return true;
                }
            }
            return false;
        }
    }
}
