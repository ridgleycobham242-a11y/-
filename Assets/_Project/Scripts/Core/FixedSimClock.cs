namespace StrikeZero.Core
{
    /// <summary>Deterministic 60Hz fixed simulation clock with accumulator clamping and alpha interpolation.</summary>
    public sealed class FixedSimClock
    {
        public const double FixedStep = 1.0 / 60.0;
        public const int MaxStepsPerFrame = 5;
        public const double MaxFrameDelta = 0.25;

        private double _accumulator;
        public long TickCount { get; private set; }
        public double Alpha { get; private set; }

        public int Advance(double rawDeltaSec)
        {
            if (rawDeltaSec < 0) rawDeltaSec = 0;
            if (rawDeltaSec > MaxFrameDelta) rawDeltaSec = MaxFrameDelta;
            _accumulator += rawDeltaSec;

            int steps = 0;
            while (_accumulator >= FixedStep && steps < MaxStepsPerFrame)
            {
                _accumulator -= FixedStep;
                TickCount++;
                steps++;
            }
            if (steps >= MaxStepsPerFrame) _accumulator = 0;
            Alpha = _accumulator / FixedStep;
            return steps;
        }

        public void Reset()
        {
            _accumulator = 0;
            TickCount = 0;
            Alpha = 0;
        }
    }
}
