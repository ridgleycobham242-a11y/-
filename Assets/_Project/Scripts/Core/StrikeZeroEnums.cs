namespace StrikeZero.Core
{
    public enum StrikerPackId
    {
        BASE,
        AILE,
        SWORD,
        LAUNCHER,
        GUNBARREL,
        IWSP,
        LIGHTNING,
        PERFECT
    }

    public enum DamageElement
    {
        KINETIC,
        BEAM,
        EXPLOSIVE,
        BEAM_KINETIC
    }

    public enum PowerArmorType
    {
        BatteryPS,
        NuclearNJC,
        LightNoPS
    }

    public enum BoonSlot
    {
        SHOOT,
        MELEE,
        MOBILITY,
        LOCK,
        SEED_SUPPORT
    }

    public enum BoonRarity
    {
        COMMON,
        RARE,
        EPIC,
        ACE
    }

    public enum StatusEffectId
    {
        SCORCH,
        SUNDER,
        JAM
    }

    public enum MobileSuitFSMState
    {
        IDLE,
        MOVE,
        ATTACK_SHOOT,
        ATTACK_CHARGE,
        ATTACK_MELEE,
        GUARD,
        PARRY_COUNTER,
        BOOST_DASH,
        RAINBOW_STEP,
        LOADOUT_SWAP,
        FINISHER,
        HITSTUN,
        SEED_BURST
    }

    public enum BufferedAction
    {
        NONE,
        SHOOT_TAP,
        MELEE,
        BOOST_DASH,
        RAINBOW_STEP,
        GUARD,
        SPECIAL,
        SWAP_PACK,
        SEED_BURST,
        PAUSE,
        DEBUG_TOGGLE
    }

    public enum EnemyArchetype
    {
        GINN,
        GINN_HM,
        CGUE,
        BOSS_DUEL,
        BOSS_BUSTER,
        BOSS_BLITZ,
        BOSS_AEGIS
    }
}
