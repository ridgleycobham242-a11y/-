#if UNITY_5_3_OR_NEWER
using UnityEngine;
using StrikeZero.Core;
using StrikeZero.Combat;
using StrikeZero.Data;

namespace StrikeZero.AI
{
    /// <summary>Drives Duel (50% Armor Purge), Buster (dual-cannon switch), Blitz (cloak disables PS), and Aegis (3-phase Scylla).</summary>
    public sealed class BossFSM : MonoBehaviour
    {
        public EnemyDataSO enemyData;
        public NarrativeEventChannelSO narrativeChannel;
        public float Hp { get; private set; }
        public int Phase { get; private set; } = 1;
        public bool ArmorPurged { get; private set; }
        public bool IsCloaked { get; private set; }
        public bool HasPsArmor { get; private set; } = true;
        public ACSStrain Strain { get; private set; }

        private void Awake()
        {
            Hp = enemyData != null ? enemyData.maxHp : 960f;
            HasPsArmor = enemyData == null || enemyData.hasPsArmor;
            Strain = new ACSStrain(enemyData != null ? enemyData.maxImpact : 260f);
        }

        private void Update()
        {
            Strain.Tick(Time.deltaTime, false);
            if (enemyData == null) return;

            if (enemyData.archetype == EnemyArchetype.BOSS_DUEL && !ArmorPurged && Hp <= enemyData.maxHp * 0.5f)
            {
                ArmorPurged = true;
                Phase = 2;
                narrativeChannel?.Raise("ON_ARMOR_PURGE", "DUEL");
            }
            else if (enemyData.archetype == EnemyArchetype.BOSS_AEGIS)
            {
                if (Phase == 1 && Hp <= enemyData.maxHp * 0.65f) Phase = 2;
                else if (Phase == 2 && Hp <= enemyData.maxHp * 0.35f)
                {
                    Phase = 3;
                    narrativeChannel?.Raise("ON_BOSS_INTRO", "AEGIS_SCYLLA");
                }
            }
        }

        public float TakeDamage(float raw, DamageElement element, float instantImpact, float cumImpact)
        {
            float finalDmg = raw;
            if (enemyData != null && enemyData.archetype == EnemyArchetype.BOSS_BLITZ)
            {
                bool cloak = IsCloaked;
                bool ps = HasPsArmor;
                var res = BossRules.EvaluateBlitzHit(raw, Strain.MaxImpact, ref cloak, ref ps, element);
                IsCloaked = cloak;
                HasPsArmor = ps;
                finalDmg = res.Damage;
                instantImpact += res.ImpactBonus;
            }
            else if (HasPsArmor && element != DamageElement.BEAM)
            {
                finalDmg *= 0.5f;
            }

            Hp = Mathf.Max(0f, Hp - finalDmg);
            Strain.ApplyImpact(instantImpact, cumImpact, false);
            return finalDmg;
        }
    }
}
#endif
