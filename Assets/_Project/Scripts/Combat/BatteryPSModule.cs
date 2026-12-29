using StrikeZero.Core;

namespace StrikeZero.Combat
{
    /// <summary>Strategy contract allowing BatteryPS (Strike), NuclearNJC (Freedom), or LightNoPS (Astray).</summary>
    public interface IPowerArmorSystem
    {
        float CurrentEnergy { get; }
        float MaxEnergy { get; }
        bool IsPowerDown { get; }
        float ProcessIncomingDamage(float rawDamage, DamageElement element, out bool staggerImmune, out bool triggeredOSP);
        void DrainEnergy(float amount);
        void RestoreEnergy(float amount);
        void OnEnemyKilled(float bonusRestore = 0f);
        void Tick(float dt, float drainMult = 1f);
    }

    /// <summary>GAT-X105 Phase Shift Armor + Battery + Perfect Strike 4 detachable packs + One-Shot Protection.</summary>
    public sealed class BatteryPSModule : IPowerArmorSystem
    {
        public const float HitBatteryDrain = 12f;
        public const float KillBatteryRestore = 40f;
        public const float ExternalPackCapacity = 25f;
        public const float SpeedBonusPerDroppedPack = 0.06f;
        public const float OspThreshold = 0.35f;
        public const float OspInvulnMs = 500f;

        public float Hp { get; set; }
        public float MaxHp { get; set; }
        public float CurrentEnergy { get; private set; }
        public float MaxEnergy { get; private set; }
        public bool IsPowerDown { get; private set; }
        public float DrainRate { get; set; } = 1.0f;
        public int ExternalPacksRemaining { get; private set; }
        public float ExternalPackBuffer { get; private set; }
        public float OspCooldownMs { get; private set; }
        public float OspGrantedInvulnMs { get; private set; }
        public int DroppedPackCount { get; private set; }

        public event System.Action OnPowerDown;
        public event System.Action OnPowerRestart;
        public event System.Action<int> OnExternalPackDropped;

        public BatteryPSModule(float maxHp = 220f, float maxBattery = 100f, int externalPacks = 0)
        {
            MaxHp = maxHp;
            Hp = maxHp;
            MaxEnergy = maxBattery;
            CurrentEnergy = maxBattery;
            ExternalPacksRemaining = externalPacks;
            ExternalPackBuffer = externalPacks > 0 ? ExternalPackCapacity : 0f;
        }

        public float GetEffectiveMassMult(float baseMassMult)
        {
            return System.Math.Max(0.88f, baseMassMult - DroppedPackCount * SpeedBonusPerDroppedPack);
        }

        public void DrainEnergy(float amount)
        {
            if (amount <= 0f) return;
            float rem = amount;
            while (rem > 0f && ExternalPacksRemaining > 0)
            {
                if (ExternalPackBuffer > rem)
                {
                    ExternalPackBuffer -= rem;
                    rem = 0f;
                }
                else
                {
                    rem -= ExternalPackBuffer;
                    ExternalPacksRemaining--;
                    DroppedPackCount++;
                    ExternalPackBuffer = ExternalPacksRemaining > 0 ? ExternalPackCapacity : 0f;
                    OnExternalPackDropped?.Invoke(ExternalPacksRemaining);
                }
            }

            if (rem > 0f)
                CurrentEnergy = System.Math.Max(0f, CurrentEnergy - rem);

            if (CurrentEnergy <= 0f && ExternalPacksRemaining <= 0 && !IsPowerDown)
            {
                IsPowerDown = true;
                OnPowerDown?.Invoke();
            }
        }

        public void RestoreEnergy(float amount)
        {
            if (amount <= 0f) return;
            bool wasDown = IsPowerDown;
            CurrentEnergy = System.Math.Min(MaxEnergy, CurrentEnergy + amount);
            if (wasDown && CurrentEnergy > 0f)
            {
                IsPowerDown = false;
                OnPowerRestart?.Invoke();
            }
        }

        public float ProcessIncomingDamage(float rawDamage, DamageElement element, out bool staggerImmune, out bool triggeredOSP)
        {
            bool isBeam = element == DamageElement.BEAM;
            float finalDmg = rawDamage;
            staggerImmune = false;

            if (!isBeam && !IsPowerDown)
            {
                finalDmg = (float)System.Math.Round(rawDamage * 0.5f);
                staggerImmune = true;
                DrainEnergy(HitBatteryDrain);
            }

            triggeredOSP = false;
            if (OspCooldownMs <= 0f && Hp > MaxHp * OspThreshold && Hp - finalDmg <= 0f)
            {
                finalDmg = System.Math.Max(0f, Hp - 1f);
                OspGrantedInvulnMs = OspInvulnMs;
                OspCooldownMs = 6000f;
                triggeredOSP = true;
            }

            Hp = System.Math.Max(0f, Hp - finalDmg);
            return finalDmg;
        }

        public void OnEnemyKilled(float bonusRestore = 0f) => RestoreEnergy(KillBatteryRestore + bonusRestore);

        public void Tick(float dt, float drainMult = 1f)
        {
            if (OspCooldownMs > 0f) OspCooldownMs = System.Math.Max(0f, OspCooldownMs - dt * 1000f);
            if (OspGrantedInvulnMs > 0f) OspGrantedInvulnMs = System.Math.Max(0f, OspGrantedInvulnMs - dt * 1000f);
            if (IsPowerDown || DrainRate <= 0f) return;
            DrainEnergy(1.15f * DrainRate * drainMult * dt);
        }
    }
}
