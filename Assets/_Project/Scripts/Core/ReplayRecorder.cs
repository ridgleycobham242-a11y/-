using System.Collections.Generic;

namespace StrikeZero.Core
{
    public struct ReplayInputFrame
    {
        public int Tick;
        public float MoveX;
        public float MoveZ;
        public float AimX;
        public float AimZ;
        public bool ShootHeld;
        public bool BoostHeld;
        public BufferedAction Action;
    }

    /// <summary>Bit-exact deterministic input recorder & FNV-1a state hasher for bug repro & QA.</summary>
    public sealed class ReplayRecorder
    {
        public uint Seed { get; private set; }
        public readonly List<ReplayInputFrame> Frames = new List<ReplayInputFrame>(1024);
        public string FinalHash { get; private set; } = string.Empty;

        public void Start(uint seed)
        {
            Seed = seed;
            Frames.Clear();
            FinalHash = string.Empty;
        }

        public void Record(ReplayInputFrame frame) => Frames.Add(frame);
        public void Stop(string finalHash) => FinalHash = finalHash;

        public static string HashState(params float[] values)
        {
            uint hash = 0x811C9DC5u;
            for (int i = 0; i < values.Length; i++)
            {
                int q = (int)System.Math.Round(values[i] * 1000.0);
                hash ^= (uint)(q & 0xFF); hash *= 0x01000193u;
                hash ^= (uint)((q >> 8) & 0xFF); hash *= 0x01000193u;
                hash ^= (uint)((q >> 16) & 0xFF); hash *= 0x01000193u;
                hash ^= (uint)((q >> 24) & 0xFF); hash *= 0x01000193u;
            }
            return hash.ToString("x8");
        }
    }
}
