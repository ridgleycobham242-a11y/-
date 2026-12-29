using System.Collections.Generic;
using StrikeZero.Core;

namespace StrikeZero.AI
{
    /// <summary>Enforces global readability attack tokens: max 2 melee + 3 ranged simultaneously.</summary>
    public sealed class EnemyDirector
    {
        public const int MaxMeleeTokens = 2;
        public const int MaxRangedTokens = 3;

        private readonly HashSet<int> _meleeHolders = new HashSet<int>();
        private readonly HashSet<int> _rangedHolders = new HashSet<int>();

        public int ActiveMeleeTokens => _meleeHolders.Count;
        public int ActiveRangedTokens => _rangedHolders.Count;

        public bool RequestMeleeToken(int enemyId)
        {
            if (_meleeHolders.Contains(enemyId)) return true;
            if (_meleeHolders.Count >= MaxMeleeTokens) return false;
            _meleeHolders.Add(enemyId);
            return true;
        }

        public bool RequestRangedToken(int enemyId)
        {
            if (_rangedHolders.Contains(enemyId)) return true;
            if (_rangedHolders.Count >= MaxRangedTokens) return false;
            _rangedHolders.Add(enemyId);
            return true;
        }

        public void ReleaseAll(int enemyId)
        {
            _meleeHolders.Remove(enemyId);
            _rangedHolders.Remove(enemyId);
        }

        public void Clear()
        {
            _meleeHolders.Clear();
            _rangedHolders.Clear();
        }
    }

    /// <summary>Pure deterministic Blitz stealth & Duel purge damage evaluation helpers.</summary>
    public static class BossRules
    {
        public static (float Damage, float ImpactBonus, float StunSec, bool BrokeCloak) EvaluateBlitzHit(
            float rawDamage,
            float maxImpact,
            ref bool isCloaked,
            ref bool hasPsArmor,
            DamageElement element)
        {
            if (isCloaked)
            {
                // Canon weakness: Mirage Colloid forces PS armor OFF -> 1.8x ambush crit + 60% posture wipe + 1.2s stun!
                isCloaked = false;
                hasPsArmor = true;
                return (rawDamage * 1.8f, maxImpact * 0.6f, 1.2f, true);
            }
            float dmg = hasPsArmor && element != DamageElement.BEAM ? rawDamage * 0.5f : rawDamage;
            return (dmg, 0f, 0f, false);
        }
    }
}
