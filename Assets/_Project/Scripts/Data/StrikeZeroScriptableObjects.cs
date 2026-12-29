#if UNITY_5_3_OR_NEWER
using UnityEngine;
using StrikeZero.Core;

namespace StrikeZero.Data
{
    [CreateAssetMenu(menuName = "StrikeZero/MobileSuitData")]
    public class MobileSuitDataSO : ScriptableObject
    {
        public string suitId = "GAT-X105";
        public string displayName = "GAT-X105 强袭高达";
        public GameObject modelPrefab;
        public float maxHp = 220f;
        public float baseAccel = 45f;
        public float baseMaxSpeed = 16f;
        public float baseBoostMax = 100f;
        public PowerArmorType powerArmorType = PowerArmorType.BatteryPS;
        public StrikerPackDataSO defaultPack;
    }

    [CreateAssetMenu(menuName = "StrikeZero/StrikerPackData")]
    public class StrikerPackDataSO : ScriptableObject
    {
        public StrikerPackId packId = StrikerPackId.AILE;
        public string modelCode = "AQM/E-X01";
        public string displayName = "空战强袭";
        public GameObject suitVariantPrefab;
        public float massMult = 1.0f;
        public float maxBattery = 100f;
        public int externalBatteryCount = 0;
        public float drainRate = 1.0f;
        public float redLockRange = 29f;
        public float directMultShoot = 1.35f;
        public float directMultCharge = 1.55f;
        public float directMultMelee = 2.20f;
        public MoveSpecSO[] moves;
    }

    [CreateAssetMenu(menuName = "StrikeZero/MoveSpec")]
    public class MoveSpecSO : ScriptableObject
    {
        public string moveId;
        public string displayName;
        public float startupMs;
        public float activeMs;
        public float recoveryMs;
        public float cooldownMs;
        public float damage;
        public float instantImpact;
        public float cumulativeImpact;
        public float batteryCost;
        public DamageElement element = DamageElement.BEAM;
        public float range;
        public float width;
        public float hitstopMs;
    }

    [CreateAssetMenu(menuName = "StrikeZero/EnemyData")]
    public class EnemyDataSO : ScriptableObject
    {
        public EnemyArchetype archetype;
        public string displayName;
        public GameObject modelPrefab;
        public bool isBoss;
        public float maxHp = 90f;
        public float maxImpact = 70f;
        public bool hasPsArmor;
        public bool hasFrontShield;
        public float preferredRange = 19f;
    }

    [CreateAssetMenu(menuName = "StrikeZero/BoonData")]
    public class BoonDataSO : ScriptableObject
    {
        public string boonId;
        public BoonSlot slot;
        public string displayName;
        [TextArea] public string description;
        public float baseValue;
        public StatusEffectId statusTag;
        public Color accentColor = Color.cyan;
    }

    [CreateAssetMenu(menuName = "StrikeZero/BiomeData")]
    public class BiomeDataSO : ScriptableObject
    {
        public string biomeId = "HELIOPOLIS_0G";
        public string displayName = "赫利奥波利斯宇宙宙域";
        public float gravityFactor = 0f;
        public Material skyboxMaterial;
        public bool showEarth = true;
    }

    [CreateAssetMenu(menuName = "StrikeZero/NarrativeEventChannel")]
    public class NarrativeEventChannelSO : ScriptableObject
    {
        public event System.Action<string, string> OnNarrativeTrigger;
        public void Raise(string eventId, string contextTag = "") => OnNarrativeTrigger?.Invoke(eventId, contextTag);
    }

    [CreateAssetMenu(menuName = "StrikeZero/CommsDialogue")]
    public class CommsDialogueSO : ScriptableObject
    {
        public string eventId;
        public string speaker;
        public string callsign;
        [TextArea] public string line;
        public Sprite portrait;
        public Color accentColor = Color.cyan;
    }
}
#endif
