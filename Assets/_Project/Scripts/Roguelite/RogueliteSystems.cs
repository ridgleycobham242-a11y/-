using System.Collections.Generic;
using StrikeZero.Core;

namespace StrikeZero.Roguelite
{
    public sealed class BoonEngine
    {
        public const float DualStatusBonusMult = 1.40f;

        public readonly Dictionary<BoonSlot, string> ActiveSlots = new Dictionary<BoonSlot, string>();
        public readonly HashSet<string> Hammers = new HashSet<string>();
        public readonly HashSet<string> Duos = new HashSet<string>();
        public int DuoMissStreak { get; private set; }

        public float GetDuoChance()
        {
            int pity = System.Math.Max(0, DuoMissStreak - 1);
            return System.Math.Min(1.0f, 0.20f + pity * 0.20f);
        }

        public void RecordDuoMiss() => DuoMissStreak++;
        public void RecordDuoOffered() => DuoMissStreak = 0;

        public static float GetRarityMultiplier(BoonRarity rarity) => rarity switch
        {
            BoonRarity.RARE => 1.3f,
            BoonRarity.EPIC => 1.6f,
            BoonRarity.ACE => 2.0f,
            _ => 1.0f
        };

        public static float GetStatusDamageMultiplier(float scorchSec, float sunderSec, float jamSec)
        {
            int active = 0;
            if (scorchSec > 0f) active++;
            if (sunderSec > 0f) active++;
            if (jamSec > 0f) active++;
            return active >= 2 ? DualStatusBonusMult : 1.0f;
        }
    }

    public readonly struct AfterActionMetrics
    {
        public readonly int ClearedSectors;
        public readonly int ParryCount;
        public readonly int FinisherCount;
        public readonly int DamageTaken;
        public readonly int AlertLevel;
        public readonly float RunSeconds;
        public readonly bool Victory;

        public AfterActionMetrics(int clearedSectors, int parryCount, int finisherCount, int damageTaken, int alertLevel, float runSeconds, bool victory)
        {
            ClearedSectors = clearedSectors;
            ParryCount = parryCount;
            FinisherCount = finisherCount;
            DamageTaken = damageTaken;
            AlertLevel = alertLevel;
            RunSeconds = runSeconds;
            Victory = victory;
        }
    }

    public static class SaveManager
    {
        public const string PlayerPrefsKey = "strike_zero_save_v1";

        public static (int Score, string Grade, int DataEarned) ComputeRating(AfterActionMetrics m)
        {
            int timeBonus = (int)System.Math.Max(0f, 600f - m.RunSeconds) * 5;
            int score = m.ClearedSectors * 1200 + m.ParryCount * 180 + m.FinisherCount * 120 - m.DamageTaken * 4 + m.AlertLevel * 600 + timeBonus;
            string grade = "C";
            if (m.Victory && score >= 10500) grade = "S";
            else if (m.Victory && score >= 8000) grade = "A";
            else if (m.Victory && score >= 5500) grade = "B";
            else if (score >= 8000) grade = "B";
            float alertMult = 1f + m.AlertLevel * 0.15f;
            int data = (int)System.Math.Max(25, System.Math.Round((System.Math.Max(0, score) / 28.0 + (m.Victory ? 120 : 0)) * alertMult));
            return (score, grade, data);
        }
    }
}
