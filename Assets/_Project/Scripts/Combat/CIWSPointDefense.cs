using System.Collections.Generic;

namespace StrikeZero.Combat
{
    public struct IncomingMissileInfo
    {
        public int Id;
        public float X;
        public float Z;
        public bool Alive;
    }

    /// <summary>Head-mounted 2x 75mm "Igelstellung" CIWS auto-intercepts up to 60% of nearby enemy missiles.</summary>
    public sealed class CIWSPointDefense
    {
        public const float BaseRangePx = 160f;
        public const float OverclockRangePx = 240f;
        public const float ScanIntervalMs = 100f;
        public const float CooldownMs = 350f;
        public const float MaxInterceptRatio = 0.6f;

        private float _scanTimerMs;
        private float _cooldownMs;

        public int TickScan(
            float dt,
            float playerX,
            float playerZ,
            bool overclockHammer,
            List<IncomingMissileInfo> missiles,
            List<int> interceptedIdsOut)
        {
            interceptedIdsOut.Clear();
            _cooldownMs = System.Math.Max(0f, _cooldownMs - dt * 1000f);
            _scanTimerMs -= dt * 1000f;
            if (_scanTimerMs > 0f || _cooldownMs > 0f) return 0;
            _scanTimerMs = ScanIntervalMs;

            float range = overclockHammer ? OverclockRangePx : BaseRangePx;
            float rSq = range * range;
            int found = 0;
            for (int i = 0; i < missiles.Count; i++)
            {
                var m = missiles[i];
                if (!m.Alive) continue;
                float dx = m.X - playerX;
                float dz = m.Z - playerZ;
                if (dx * dx + dz * dz <= rSq)
                {
                    interceptedIdsOut.Add(m.Id);
                    found++;
                }
            }
            if (found == 0) return 0;

            int cap = System.Math.Max(1, (int)System.Math.Floor(found * MaxInterceptRatio));
            if (interceptedIdsOut.Count > cap)
                interceptedIdsOut.RemoveRange(cap, interceptedIdsOut.Count - cap);

            _cooldownMs = CooldownMs;
            return interceptedIdsOut.Count;
        }
    }
}
