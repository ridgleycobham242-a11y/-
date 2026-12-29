namespace StrikeZero.Combat
{
    /// <summary>Armored Core 6-inspired dual-layer ACS posture strain with Scorch decay lock.</summary>
    public sealed class ACSStrain
    {
        public const float BreakDurationSec = 2.6f;
        public const float DecayRatePerSec = 14f;
        public const float SunderImpactMult = 1.35f;

        public float MaxImpact { get; }
        public float InstantImpact { get; private set; }
        public float CumulativeImpact { get; private set; }
        public float BreakTimer { get; private set; }
        public bool IsBroken => BreakTimer > 0f;

        public ACSStrain(float maxImpact)
        {
            MaxImpact = maxImpact > 1f ? maxImpact : 1f;
        }

        public bool ApplyImpact(float instant, float cumulative, bool sunderActive)
        {
            if (IsBroken) return false;
            float scaledInst = sunderActive ? instant * SunderImpactMult : instant;
            CumulativeImpact = System.Math.Min(MaxImpact, CumulativeImpact + cumulative);
            InstantImpact = System.Math.Min(MaxImpact, System.Math.Max(CumulativeImpact, InstantImpact + scaledInst));
            if (InstantImpact >= MaxImpact)
            {
                BreakTimer = BreakDurationSec;
                return true;
            }
            return false;
        }

        public void ForceFullBreak()
        {
            InstantImpact = MaxImpact;
            CumulativeImpact = MaxImpact;
            BreakTimer = BreakDurationSec;
        }

        public void Tick(float dt, bool scorchLocksDecay)
        {
            if (IsBroken)
            {
                BreakTimer = System.Math.Max(0f, BreakTimer - dt);
                if (BreakTimer <= 0f)
                {
                    InstantImpact = 0f;
                    CumulativeImpact = 0f;
                }
                return;
            }
            if (!scorchLocksDecay && InstantImpact > CumulativeImpact)
            {
                InstantImpact = System.Math.Max(CumulativeImpact, InstantImpact - DecayRatePerSec * dt);
            }
        }
    }
}
