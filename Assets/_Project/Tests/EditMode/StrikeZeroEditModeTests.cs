#if UNITY_INCLUDE_TESTS || UNITY_EDITOR
using NUnit.Framework;
using StrikeZero.AI;
using StrikeZero.Combat;
using StrikeZero.Core;
using StrikeZero.Roguelite;

namespace StrikeZero.Tests
{
    public sealed class StrikeZeroEditModeTests
    {
        [Test]
        public void BatteryPS_KineticReduction_BeamPierce_RestartAndPerfectDrops()
        {
            var ps = new BatteryPSModule(220f, 100f, 0);
            float dmg = ps.ProcessIncomingDamage(40f, DamageElement.KINETIC, out bool immune, out bool osp);
            Assert.AreEqual(20f, dmg);
            Assert.IsTrue(immune);
            Assert.IsFalse(osp);
            Assert.AreEqual(88f, ps.CurrentEnergy);

            float beam = ps.ProcessIncomingDamage(40f, DamageElement.BEAM, out immune, out osp);
            Assert.AreEqual(40f, beam);
            Assert.IsFalse(immune);

            ps.DrainEnergy(999f);
            Assert.IsTrue(ps.IsPowerDown);
            ps.OnEnemyKilled();
            Assert.IsFalse(ps.IsPowerDown);
            Assert.AreEqual(40f, ps.CurrentEnergy);

            var perfect = new BatteryPSModule(220f, 100f, 4);
            perfect.DrainEnergy(25f);
            Assert.AreEqual(3, perfect.ExternalPacksRemaining);
            Assert.AreEqual(1.16f, perfect.GetEffectiveMassMult(1.22f), 0.001f);
        }

        [Test]
        public void BatteryPS_OneShotProtection_LeavesOneHp()
        {
            var ps = new BatteryPSModule(220f, 100f, 0);
            ps.ProcessIncomingDamage(9999f, DamageElement.BEAM, out _, out bool osp);
            Assert.IsTrue(osp);
            Assert.AreEqual(1f, ps.Hp);
            Assert.GreaterOrEqual(ps.OspGrantedInvulnMs, 500f);
        }

        [Test]
        public void ACSStrain_ScorchLocksDecay_AndDirectorCapsTokens()
        {
            var acs = new ACSStrain(100f);
            acs.ApplyImpact(45f, 20f, false);
            acs.Tick(1.0f, scorchLocksDecay: true);
            Assert.AreEqual(45f, acs.InstantImpact);

            var dir = new EnemyDirector();
            Assert.IsTrue(dir.RequestMeleeToken(1));
            Assert.IsTrue(dir.RequestMeleeToken(2));
            Assert.IsFalse(dir.RequestMeleeToken(3));
            Assert.IsTrue(dir.RequestRangedToken(10));
            Assert.IsTrue(dir.RequestRangedToken(11));
            Assert.IsTrue(dir.RequestRangedToken(12));
            Assert.IsFalse(dir.RequestRangedToken(13));
        }

        [Test]
        public void BlitzWeakness_AndRatingFormula()
        {
            bool cloaked = true;
            bool ps = false;
            var hit = BossRules.EvaluateBlitzHit(100f, 220f, ref cloaked, ref ps, DamageElement.KINETIC);
            Assert.IsTrue(hit.BrokeCloak);
            Assert.IsFalse(cloaked);
            Assert.AreEqual(180f, hit.Damage, 0.01f);
            Assert.AreEqual(132f, hit.ImpactBonus, 0.01f);

            var res = SaveManager.ComputeRating(new AfterActionMetrics(8, 5, 4, 100, 0, 420f, true));
            Assert.AreEqual(11480, res.Score);
            Assert.AreEqual("S", res.Grade);
        }
    }
}
#endif
