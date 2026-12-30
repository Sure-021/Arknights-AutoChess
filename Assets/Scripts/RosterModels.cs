using System;
using UnityEngine;

namespace ArknightsAutoChess
{
    public sealed class StarMultiplierSet
    {
        public float Hp = 1f;
        public float Atk = 1f;
        public float Heal = 1f;
        public float Def = 1f;
        public float Shield = 1f;
        public float CdMult = 1f;
        public float RadiusMult = 1f;
        public float SkillMult = 1f;
    }

    public static class StrongholdStarScaling
    {
        public static StarMultiplierSet Get(int star, int cost)
        {
            int c = Mathf.Clamp(cost, 1, 5);
            int s = Mathf.Clamp(star, 1, 3);
            if (s == 1) return new StarMultiplierSet();

            switch (c)
            {
                case 1:
                    return s == 2
                        ? new StarMultiplierSet { Hp = 1.60f, Atk = 1.55f, Heal = 1.55f, Def = 1.10f, Shield = 1.60f, CdMult = 0.94f, RadiusMult = 1.06f, SkillMult = 1.05f }
                        : new StarMultiplierSet { Hp = 2.65f, Atk = 2.50f, Heal = 2.50f, Def = 1.25f, Shield = 2.65f, CdMult = 0.86f, RadiusMult = 1.15f, SkillMult = 1.12f };
                case 2:
                    return s == 2
                        ? new StarMultiplierSet { Hp = 1.75f, Atk = 1.68f, Heal = 1.68f, Def = 1.14f, Shield = 1.75f, CdMult = 0.90f, RadiusMult = 1.09f, SkillMult = 1.08f }
                        : new StarMultiplierSet { Hp = 3.20f, Atk = 2.95f, Heal = 2.95f, Def = 1.34f, Shield = 3.20f, CdMult = 0.78f, RadiusMult = 1.22f, SkillMult = 1.20f };
                case 3:
                    return s == 2
                        ? new StarMultiplierSet { Hp = 1.90f, Atk = 1.82f, Heal = 1.82f, Def = 1.18f, Shield = 1.90f, CdMult = 0.85f, RadiusMult = 1.12f, SkillMult = 1.12f }
                        : new StarMultiplierSet { Hp = 3.85f, Atk = 3.55f, Heal = 3.55f, Def = 1.45f, Shield = 3.85f, CdMult = 0.68f, RadiusMult = 1.30f, SkillMult = 1.30f };
                case 4:
                    return s == 2
                        ? new StarMultiplierSet { Hp = 2.10f, Atk = 2.00f, Heal = 2.00f, Def = 1.24f, Shield = 2.10f, CdMult = 0.80f, RadiusMult = 1.16f, SkillMult = 1.16f }
                        : new StarMultiplierSet { Hp = 4.80f, Atk = 4.40f, Heal = 4.40f, Def = 1.62f, Shield = 4.80f, CdMult = 0.58f, RadiusMult = 1.40f, SkillMult = 1.42f };
                default:
                    return s == 2
                        ? new StarMultiplierSet { Hp = 2.35f, Atk = 2.25f, Heal = 2.25f, Def = 1.30f, Shield = 2.35f, CdMult = 0.74f, RadiusMult = 1.22f, SkillMult = 1.22f }
                        : new StarMultiplierSet { Hp = 6.20f, Atk = 5.80f, Heal = 5.80f, Def = 1.82f, Shield = 6.20f, CdMult = 0.48f, RadiusMult = 1.55f, SkillMult = 1.60f };
            }
        }
    }

    [Serializable]
    public class UnityRosterRoot
    {
        public int arenaWidth = 16;
        public int arenaHeight = 10;
        public int unitCount;
        public int summonCount;
        public UnityUnitDef[] units;
        public UnityAltFormDef[] altForms;
        public UnitySummonDef[] summons;
    }

    [Serializable]
    public class UnityUnitDef
    {
        public int id;
        public string name;
        public int cost = 1;
        public int pop = 1;
        public int footprintW = 1;
        public int footprintH = 1;
        public float hitRadius;
        public int unitCount = 1;
        public bool immovable;
        public bool flying;
        public bool lowAltitude;
        public bool innateFlying;
        public bool canNormalAttack = true;
        public bool canHitAir = true;
        public bool stealthCapable;
        public int tauntLevel;
        public string targetRule = "nearest";
        public string[] factions;
        public string[] classes;
        public float hp;
        public float atk;
        public float def;
        public float res;
        public float resPen;
        public float attackInterval = 2.0f;
        public float moveSpeed = 0.7f;
        public float range = 0.85f;
        public string damageType = "physical";
        public string rangedDamageType;
        public string meleeDamageType;
        public float rangedAtkMult = 1f;
        public float meleeAtkMult = 1f;
        public int normalAttackHits = 1;
        public float normalAtkMult = 1f;
        public float extraArtsHitMult;
        public int multiTargetCount = 1;
        public float regenPerSec;
        public float dmgReduction;
        public bool controlImmune;
        public float elemThreshold = 1000f;
        public string attackMode = "standard";
        public float fireballAtk;
        public float fireballBurnBuildup;
        public float splashRadius;
        public float lowHpThreshold;
        public float lowHpAtkMult = 1f;
        public int coldEveryN;
        public float coldDuration = 5f;
        public float shackleMaxDuration;
        public float shackleTickDamage;
        public float summonSkillInit;
        public float summonSkillCd;
        public int summonHits;
        public float summonAtk;
        public int mirrorHits;
        public float mirrorReduction;
        public float mirrorProtectRadius = 4f;
        public float hpTriggerStep;
        public float thornsRadius = 2f;
        public int summonOnHitMax;
        public float summonOnHitHp;
        public float summonOnHitAtk;
        public float summonOnHitAttackInterval = 1.45f;
        public int partnerId;
        public float partnerRange;
        public float partnerAtkSpeedBonus;
        public float partnerSlowRadius;
        public float partnerSlowAmount;
        public float stackArmorInterval;
        public int stackArmorMax;
        public float stackDefBonus;
        public float stackResBonus;
        public int healSkillTargets;
        public float healSkillAmount;
        public float teamRegenMult = 1f;
        public float purpleShotCd;
        public float purpleShotInit;
        public float purpleShotAtkMult = 2f;
        public float c4Cd;
        public float c4Init;
        public float c4Delay = 3.2f;
        public float c4AtkMult = 1.8f;
        public float c4Radius = 1.2f;
        public int c4LowHpTargets = 3;
        public float coinRegenCd;
        public float coinAtkMult = 2f;
        public float stealthAuraCd;
        public float stealthAuraDuration = 3f;
        public float stealthAuraRadius = 2f;
        public int lampHits;
        public float halfHpDefMult;
        public bool laysNetherseaOnHalfHp;
        public float corrosionPerHit;
        public float burnBuildup;
        public int emberHits;
        public float emberReviveTime = 4f;
        public float bombardCd;
        public float bombardInit;
        public int bombardCount = 3;
        public float bombardRadius = 1.8f;
        public float bombardAtk;
        public float overdriveThreshold;
        public bool hasDominionMechanic;
        public float dominionDmgReduction;
        public float dominionSlow;
        public float collapseCd;
        public float collapseRadiusP1 = 2f;
        public float collapseRadiusP2 = 2.5f;
        public float shellRadius;
        public float shellDelay = 1f;
        public bool hasPhase2Revive;
        public float reviveDuration = 7.2f;
        public float teamAtkAuraPct;
        public float teamDefAuraFlat;
        public float frostRingCd;
        public float frostRingRadius = 2f;
        public float frostRingAtkMult = 1.5f;
        public float frostFreezeCd;
        public float frostFreezeAtkMult = 4f;
        public float amberCd;
        public float bloodMistCd;
        public float dodgeRate;
        public float focusAspdPerHit;
        public int focusMaxStacks;
        public float crossBlastCd;
        public float barrierChargeCd;
        public float barrierShieldP1;
        public int moltEveryNHits;
        public float neuralPerHit;
        public float vacuoleCd;
        public float tideCd;
        public float tideAtk;
        public float tideNeural;
        public float tentacleCd;
        public float tentacleHp;
        public float tentacleAtk;
        public float shieldHp;
        public float shieldDmgReduction;
        public float gazeCd;
        public float boostCd;
        public float inspireCd;
        public float oathBombAtk;
        public int oathBombCount;
        public float coronaCd;
        public float burnBreathCd;
        public float swordWaveCd;
        public float swordWaveAtkMult = 1.5f;
        public float thunderCd;
        public float skyFallCd;
        public float dragonBreathCd;
        public bool isUntargetableSupport;
        public float predatorCd;
        public float izumikSpawnCd;
        public float dominateCd;
        public float detonateCd;
        public bool hasSnakeFoolPartner;
        public float foolDominionCd;
        public bool hasPsionicField;
        public float projectionCd;
        public int brokenBladeStacks;
        public float brokenBladeAtkMult = 1.65f;
        public int spearheadHits;
        public float spearheadAtk;
        public float dormantMaxTime;
        public float awakenedMoveSpeedMult = 4f;
        public float awakenedAuraRadius = 2.5f;
        public float awakenedAuraNeuralPerSec;

        public string mechTag;
        public string avatarResource;
        public string skelResource;
        public string atlasResource;
        public string[] textureResources;
    }

    [Serializable]
    public class UnityAltFormDef
    {
        public string slug;
        public string skelResource;
        public string atlasResource;
        public string[] textureResources;
    }

    [Serializable]
    public class UnitySummonDef
    {
        public int id;
        public string name;
        public string prtsSpinePage;
        public string skelResource;
        public string atlasResource;
        public string[] textureResources;
    }
}
