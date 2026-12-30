using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArknightsAutoChess
{
    public sealed class CombatUnit
    {
        public int Uid;
        public UnityUnitDef Def;
        public StarMultiplierSet StarMult;
        public int Star = 1;
        public int Team; // 0 = Left (Player), 1 = Right (Enemy)
        public SpineUnitActor Actor;

        public float X;
        public float Y;
        public float HitRadius;
        public float MaxHp;
        public float Hp;
        public float BaseAtk;
        public float Atk;
        public float BaseDef;
        public float Armor;
        public float BaseRes;
        public float Res;
        public float ResPen;
        public float AttackInterval;
        public float BaseAtkSpeedBonus;
        public float MoveSpeed;
        public float Range;
        public string DamageType;
        public bool CanNormalAttack;
        public bool CanHitAir;
        public bool Immovable;
        public bool Flying;
        public bool LowAltitude;
        public bool InnateFlying;
        public bool StealthCapable;
        public bool Stealthed;
        public int TauntLevel;
        public string TargetRule;
        public bool IsHitCount;
        public bool IsSummon;
        public bool IsSupportObject;
        public bool IsUntargetableSupport;
        public bool ControlImmune;
        public int OwnerUid;

        // Status & Combat state
        public bool Dead;
        public bool Reviving;
        public float ReviveTimer;
        public bool Phase2;
        public bool EmberUsed;
        public bool IsEmberForm;
        public float EmberTimer;
        public bool IsDeepPoolClone;
        public int DeepPoolReviveTier = -1;
        public bool OnNetherseaBrand;
        public bool InPoison;
        public bool Blocked;
        public readonly HashSet<int> BlockedPartners = new HashSet<int>();
        public float InvulnTimer;

        // Trait modifiers
        public float CritChance;
        public float CritAcc;
        public float Lifesteal;
        public float ArtsDamageMult = 1f;
        public float ElemBuildupMult = 1f;
        public float VsGroundDmgBonus;
        public bool PreferAirTarget;
        public float DmgReduction;
        public float ShieldHp;
        public float MaxShieldHp;
        public float ShieldDmgReduction;
        public float ShieldRegenTimer;

        // Debuffs
        public float ResShred;
        public float ResShredTimer;
        public float DefShredRatio;
        public float DefShredTimer;
        public float PermDefShredFlat;
        public float HealReduction;
        public float HealReductionTimer;
        public float StunTimer;
        public float FrozenTimer;
        public float ColdTimer;
        public int ColdStacks;
        public float ParalysisTimer;
        public float AuraSlow;
        public int ShackledByUid;
        public int ShackleTargetUid;
        public float ShackleTimeLeft;
        public float ShackleTickTimer;
        public bool ShackleUsed;

        // Elemental buildup [0:neural, 1:burn, 2:corrosion, 3:necrosis]
        public float ElemThreshold = 1000f;
        public readonly float[] ElemBar = new float[4];
        public readonly float[] ElemCd = new float[4];
        public float NecrosisTimer;
        public float NecrosisMaxDuration = 15f;
        public float NecrosisDps;

        // Timers & Unit-specific state
        public float AttackTimer;
        public float SkillTimer;
        public float SkillTimer2;
        public float SkillTimer3;
        public int AttackCounter;
        public int BrokenBladesLeft;
        public int ArmorStacks;
        public float ArmorStackTimer;
        public int MoltCount;
        public int MoltHitCounter;
        public float DodgeAccum;
        public bool Awakened;
        public float DormantTimer;
        public bool PartnerLinked;
        public int FocusTargetUid;
        public int FocusStacks;
        public bool HasCoin;
        public float CoinTimer;
        public bool HalfHpTriggered;
        public bool OverdriveTriggered;
        public bool OathTriggered;
        public bool Burrowed;
        public float BurrowTimer;
        public bool MindCollapseTriggered;
        public float NextHpTriggerRatio = -1f;
        public float NextDominionHpRatio = -1f;
        public float BoostActiveTimer;
        public float InspireBuffTimer;
        public int QuintusStage = 1;
        public float DamageDealt;
        public float DamageTaken;

        // Support wall (#18, #920 化灵壁, #23)
        public int ProtectHitsLeft;
        public float ProtectReduction;
        public float ProtectRadius = 4f;

        // 22-Pact Stronghold stack-scaled state
        public bool ReunionTransferDone;
        public float UndyingTimer;
        public bool UndyingUsed;
        public float Omnivamp;
        public float HuawuAuraTimer;
        public int HuawuCounterCharges;
        public float HuawuCounterActiveBonus;
        public float HuawuCounterWindowTime = -1f;
        public bool HasRefraction;
        public float DmgDealtMult = 1f;
        public float OverflowAspdAtkMult = 1f;
        public float IntervAspdBuffTimer;
        public float IntervAspdBuffBonus;
        public float CannonDmgRedValue;
        public float CannonDmgRedTimer;
        public float DefIgnoreRatio;
        public float CritDmgMult = 1.65f;
        public float CritBonusTrueRatio;
        public float CritLifestealRatio;
        public float VsAirDmgBonus;
        public float SniperDistDmgPerTile;
        public float CasterArtsResShred;
        public float PermResShred;
        public float BurnExtraArtsRatio;
        public float BurnOnHitAmount;
        public float ReflectRatio;
        public CombatUnit SummonOwner;

        // 65-Unit Personal Trait Combat State
        public float TraitCapMult = 1f;
        public readonly Dictionary<string, int> TraitCounterMap = new Dictionary<string, int>();
        public float DamageTakenAccum;
        public float ShieldAbsorbAccum;
        public float NeuralDealtAccum;
        public bool MarkedByCannon;
        public int StunnedByUid;
        public int MaritusBuffedByUid;
        public bool ReunionDeathCounted;
        public bool SteamCarCannonUsed;
        public int StarRings;
        public float StarRingPulseTimer;
        public float SteamLiftTimer;
        public Vector2 DuckWaypoint;
        public float DuckWaypointTimer;
        public readonly HashSet<int> DuckInsideAllies = new HashSet<int>();
        public int NearestAllyUid;
    }

    public sealed class DelayedStrike
    {
        public int OwnerUid;
        public int Team;
        public float X;
        public float Y;
        public float Radius;
        public float Timer;
        public float Damage;
        public string DamageType = "arts";
        public string ElemType;
        public float ElemBuildup;
        public float StunDuration;
        public bool CanHitAir = true;
        public string VfxKey = "explosion";
        public Color Color = new Color(1f, 0.55f, 0.18f);
    }

    public sealed class MovingProjectile
    {
        public int VfxId;
        public int OwnerUid;
        public int Team;
        public int Star = 1;
        public float X;
        public float Y;
        public float Vx;
        public float Vy;
        public float Age;
        public float MaxAge = 10f;
        public float DistanceLeft;
        public float CollisionRadius = 0.65f;
        public float BlastRadius = 1.8f;
        public float Damage;
        public float BurnBuildup;
    }

    public sealed class GroundZone
    {
        public string Id;
        public string Type; // "dominion" | "nethersea" | "burn"
        public int Team;
        public float X;
        public float Y;
        public float Radius;
        public float Ttl;
        public float DmgReduction;
        public float Slow;
    }

    /// <summary>
    /// Full Arknights Auto-Chess C# Combat Engine:
    /// Cost-tiered exponential star scaling, 7 Factions + 12 Classes,
    /// eternal sourceless elemental bursts + built-in CD, 120s linear Poison Zone,
    /// hit-count wards, flying/lowAltitude drops, real Spine 3.8 summons, and signature skills.
    /// </summary>
    public class ArknightsCombatEngine
    {
        public delegate SpineUnitActor SummonSpawnHandler(int summonId, int unitTemplateId, int team, float x, float y, UnityUnitDef syntheticDef);

        private const float PoisonStart = 120f;
        private const float PoisonInterval = 10f;
        private const float PoisonInsetStep = 1f;
        private const float PoisonBaseAtkBuff = 0.30f;
        private const float PoisonBaseAspdBuff = 0.15f;
        private const float PoisonBaseDrain = 0.012f;

        private sealed class SuiThunderCrossZone
        {
            public int OwnerUid;
            public int Team;
            public int TileX;
            public int TileY;
            public float Remaining;
            public float TickTimer;
            public float TickDamage;
        }

        private sealed class SuiSkyFallDot
        {
            public int OwnerUid;
            public int TargetUid;
            public float Remaining;
            public float TickTimer;
            public int TicksDone;
            public float BaseAtk;
        }

        private readonly List<CombatUnit> _units = new List<CombatUnit>();
        private readonly List<DelayedStrike> _delayedStrikes = new List<DelayedStrike>();
        private readonly List<MovingProjectile> _projectiles = new List<MovingProjectile>();
        private readonly List<GroundZone> _zones = new List<GroundZone>();
        private readonly List<SuiThunderCrossZone> _suiCrossZones = new List<SuiThunderCrossZone>();
        private readonly List<SuiSkyFallDot> _suiSkyDots = new List<SuiSkyFallDot>();

        private readonly Dictionary<string, TraitStatusEntry>[] _teamTraits =
        {
            new Dictionary<string, TraitStatusEntry>(),
            new Dictionary<string, TraitStatusEntry>()
        };
        private readonly float[] _teamElemBurstMult = { 1f, 1f };
        private readonly float[] _teamElemCdDiv = { 1f, 1f };
        private float _enemyHpMult = 1f;
        private float _enemyAtkMult = 1f;
        private readonly int[] _summonBonusTier = { -1, -1 };
        private readonly float[] _summonStatMult = { 1f, 1f };
        private readonly int[] _summonExtraHits = { 0, 0 };
        private readonly float[] _summonExplodeDmg = { 0f, 0f };
        private readonly float[] _controlVulnBonus = { 0f, 0f };
        private readonly float[] _controlDurMult = { 1f, 1f };
        private readonly float[] _controlDps = { 0f, 0f };
        private readonly float[] _teamRegenPct = { 0f, 0f };
        private readonly int[] _seabornTier = { -1, -1 };
        private readonly float[] _seabornBrandAspd = { 0.15f, 0.15f };
        private readonly float[] _seabornBrandNeuralPerSec = { 45f, 45f };
        private readonly float[] _seabornHitNeuralRatio = { 0f, 0f };
        private readonly float[] _seabornCdRecoveryMult = { 1f, 1f };
        private readonly int[] _ursusTier = { -1, -1 };
        private readonly float[] _ursusStealRatio = { 0.10f, 0.10f };
        private readonly int[] _ursusRage = { 0, 0 };
        private readonly int[] _ursusGold = { 0, 0 };
        private readonly int[] _cannonTier = { -1, -1 };
        private readonly float[] _cannonCd = { 0f, 0f };
        private readonly float[] _cannonDmg = { 900f, 900f };
        private readonly float[] _cannonRadius = { 2.2f, 2.2f };
        private readonly float[] _cannonTimer = { 0f, 0f };
        private readonly float[] _cannonAllyDr = { 0f, 0f };
        private readonly int[] _reunionTier = { -1, -1 };
        private readonly float[] _reunionTransferRatio = { 0.10f, 0.10f };
        private readonly float[] _reunionUndyingSec = { 10f, 10f };
        private readonly int[] _huawuTier = { -1, -1 };
        private readonly int[] _huawuHits = { 4, 4 };
        private readonly float[] _huawuDr = { 0.20f, 0.20f };
        private readonly float[] _huawuAuraDps = { 0f, 0f };
        private const int HuawuCounterMaxCharges = 4;
        private readonly float[] _huawuCounterPerCharge = { 0f, 0f };
        public int HuawuCounterProcs { get; private set; }
        private readonly int[] _deepPoolTier = { -1, -1 };
        private readonly float[] _dpCloneHpRatio = { 0.45f, 0.45f };
        private readonly float[] _dpCloneAtkRatio = { 0.60f, 0.60f };
        private readonly float[] _diffDefShred = { 0f, 0f };
        private readonly float[] _diffResShred = { 0f, 0f };
        private readonly bool[] _burnInfiniteResShred = { false, false };
        private readonly float[] _burnResShredAmt = { 20f, 20f };
        private readonly Dictionary<string, int>[] _teamStacks =
        {
            new Dictionary<string, int>(),
            new Dictionary<string, int>()
        };
        private readonly int[] _teamGold = { 0, 0 };
        private readonly Action<string, int>[] _onTeamStackGain = new Action<string, int>[2];
        private Action<int> _onLeftKillStreak;
        private int _leftCombatKills;
        private readonly HashSet<string>[] _teamActiveTraits = { new HashSet<string>(), new HashSet<string>() };
        private readonly int[] _pendingStartCannonVolleys = { 0, 0 };
        private readonly float[] _startCannonTimer = { 0.6f, 0.6f };
        private readonly int[] _teamTotalTrades = { 0, 0 };
        private bool _rightTraitsSymmetryEnabled;

        private bool CanTeamStack(int team) => team == 0 || (team == 1 && _rightTraitsSymmetryEnabled);

        public int GetLastNetherseaZoneCount(int team)
        {
            int cnt = 0;
            for (int i = 0; i < _zones.Count; i++)
                if (_zones[i].Type == "nethersea" && _zones[i].Team == team) cnt++;
            return cnt;
        }

        public int LastNetherseaZoneCount => GetLastNetherseaZoneCount(0);

        private int GetStacks(int team, string traitName)
        {
            if (team < 0 || team > 1 || string.IsNullOrEmpty(traitName)) return 0;
            return _teamStacks[team].TryGetValue(traitName, out int v) ? Mathf.Clamp(v, 0, StrongholdTraitCatalog.EffectiveMaxStacks) : 0;
        }

        private void NotifyStackGain(int team, string traitName, int amount)
        {
            if (!CanTeamStack(team) || amount <= 0 || string.IsNullOrEmpty(traitName)) return;
            var cb = _onTeamStackGain[team];
            if (cb != null) cb.Invoke(traitName, amount);
        }

        private void AddUnitTraitStack(CombatUnit u, string traitName, int rawAmount, int baseCap, string capKey = "default")
        {
            if (u == null || !CanTeamStack(u.Team) || string.IsNullOrEmpty(traitName) || rawAmount <= 0) return;

            // #36 伊祖米克: living Izumik within 3 tiles adds +1 per stack gain for Seaborn allies
            int finalAmt = rawAmount;
            if (HasFaction(u, "海嗣"))
            {
                for (int i = 0; i < _units.Count; i++)
                {
                    var o = _units[i];
                    if (!o.Dead && o.Team == u.Team && o.Def != null && o.Def.id == 36 && Dist(u, o) <= 3.0f)
                        finalAmt += 1;
                }
            }

            if (baseCap > 0)
            {
                int effCap = Mathf.CeilToInt(baseCap * u.TraitCapMult);
                u.TraitCounterMap.TryGetValue(capKey, out int used);
                if (used >= effCap) return;
                int allow = Mathf.Min(finalAmt, effCap - used);
                if (allow <= 0) return;
                u.TraitCounterMap[capKey] = used + allow;
                NotifyStackGain(u.Team, traitName, allow);
            }
            else
            {
                NotifyStackGain(u.Team, traitName, finalAmt);
            }
        }

        private void AddUnitActiveTraitsStack(CombatUnit u, int rawAmount, int baseCap, string capKey = "active", bool capPerTrait = false, CombatUnit capOwner = null)
        {
            if (u == null || !CanTeamStack(u.Team) || u.Def == null || rawAmount <= 0) return;
            var owner = capOwner ?? u;
            var activeSet = _teamActiveTraits[u.Team];
            var list = new List<string>(4);
            if (u.Def.factions != null)
            {
                foreach (var f in u.Def.factions)
                    if (!string.IsNullOrEmpty(f) && activeSet.Contains(f)) list.Add(f);
            }
            if (u.Def.classes != null)
            {
                foreach (var c in u.Def.classes)
                    if (!string.IsNullOrEmpty(c) && activeSet.Contains(c)) list.Add(c);
            }
            if (list.Count == 0) return;

            if (capPerTrait)
            {
                foreach (var tr in list)
                {
                    string key = $"{capKey}_{tr}";
                    if (baseCap > 0)
                    {
                        int effCap = Mathf.CeilToInt(baseCap * owner.TraitCapMult);
                        owner.TraitCounterMap.TryGetValue(key, out int used);
                        if (used >= effCap) continue;
                        int allow = Mathf.Min(rawAmount, effCap - used);
                        owner.TraitCounterMap[key] = used + allow;
                        AddUnitTraitStack(u, tr, allow, 0);
                    }
                    else AddUnitTraitStack(u, tr, rawAmount, 0);
                }
            }
            else
            {
                int allow = rawAmount;
                if (baseCap > 0)
                {
                    int effCap = Mathf.CeilToInt(baseCap * owner.TraitCapMult);
                    owner.TraitCounterMap.TryGetValue(capKey, out int used);
                    if (used >= effCap) return;
                    allow = Mathf.Min(rawAmount, effCap - used);
                    owner.TraitCounterMap[capKey] = used + allow;
                }
                foreach (var tr in list) AddUnitTraitStack(u, tr, allow, 0);
            }
        }

        private void NotifyAllySkillCast(CombatUnit caster)
        {
            if (caster == null || !CanTeamStack(caster.Team)) return;
            // #63 克丽斯腾: allies within 1.5 tiles casting a skill grant her active traits +2*s (cap 16*s)
            for (int i = 0; i < _units.Count; i++)
            {
                var k = _units[i];
                if (!k.Dead && k.Team == caster.Team && k.Def != null && k.Def.id == 63 && Dist(k, caster) <= 1.5f)
                {
                    int s = StrongholdUnitTraitCatalog.ScaleValue(1, k.Star);
                    AddUnitActiveTraitsStack(k, 2 * s, 16 * s, "kristen_skill");
                }
            }
        }

        private void NotifySkillCast(CombatUnit u)
        {
            NotifyAllySkillCast(u);
        }

        private void SpawnVictoriaCannonStrike(int team, float tx, float ty, float dmgMult = 1f)
        {
            float radius = _cannonRadius[team] > 0.5f ? _cannonRadius[team] : 2.2f;
            float dmg = (_cannonDmg[team] > 100f ? _cannonDmg[team] : 900f) * dmgMult;
            _delayedStrikes.Add(new DelayedStrike
            {
                OwnerUid = 0,
                Team = team,
                X = tx,
                Y = ty,
                Radius = radius,
                Timer = 1.0f,
                Damage = dmg,
                DamageType = "true",
                VfxKey = "victoria_cannon",
                Color = new Color(0.98f, 0.78f, 0.22f),
            });
            if (_vfx != null)
            {
                _vfx.SpawnImpactRing(ArknightsArenaBuilder.ArenaToWorld(tx, ty), new Color(0.98f, 0.68f, 0.16f), radius * 2f, 1.0f);
            }
        }

        private VfxManager _vfx;
        private SummonSpawnHandler _spawnHandler;
        private int _nextUid = 100;
        private int _nextProjectileId = 1;
        private int _zoneCounter = 1;
        private float _zoneSmokeTimer;

        public float Elapsed { get; private set; }
        public int ElementalBursts { get; private set; }
        public int SummonsSpawned { get; private set; }
        public int PoisonStage { get; private set; }
        public float PoisonAtkBonus { get; private set; }
        public float PoisonAspdBonus { get; private set; }
        public float PoisonHpDrain { get; private set; }
        public int UrsusGoldLeft => _ursusGold[0];
        public int UrsusGoldRight => _ursusGold[1];
        public int ActiveZonesCount => _zones.Count;

        public bool IsFinished { get; private set; }
        public bool PlayerWon { get; private set; }
        public int SurvivingAllies { get; private set; }
        public int SurvivingEnemies { get; private set; }

        public void BeginBattle(
            IEnumerable<(UnityUnitDef def, int star, float x, float y, SpineUnitActor actor)> leftTeam,
            IEnumerable<(UnityUnitDef def, int star, float x, float y, SpineUnitActor actor)> rightTeam,
            VfxManager vfx,
            SummonSpawnHandler spawnHandler,
            Dictionary<string, int> leftStacks = null,
            int leftGold = 0,
            Action<string, int> onLeftStackGain = null,
            Action<int> onLeftKillStreak = null,
            int leftExtraCannonVolleys = 0,
            int leftTotalTrades = 0,
            HashSet<string> leftActiveTraits = null,
            float enemyHpMult = 1f,
            float enemyAtkMult = 1f,
            Dictionary<string, int> rightStacks = null,
            int rightGold = 0,
            Action<string, int> onRightStackGain = null,
            int rightExtraCannonVolleys = 0,
            int rightTotalTrades = 0,
            HashSet<string> rightActiveTraits = null)
        {
            _enemyHpMult = Mathf.Max(0.1f, enemyHpMult);
            _enemyAtkMult = Mathf.Max(0.1f, enemyAtkMult);
            _vfx = vfx;
            _spawnHandler = spawnHandler;
            _onTeamStackGain[0] = onLeftStackGain;
            _onTeamStackGain[1] = onRightStackGain;
            _onLeftKillStreak = onLeftKillStreak;
            _leftCombatKills = 0;
            _pendingStartCannonVolleys[0] = Mathf.Max(0, leftExtraCannonVolleys);
            _pendingStartCannonVolleys[1] = Mathf.Max(0, rightExtraCannonVolleys);
            _startCannonTimer[0] = 0.6f;
            _startCannonTimer[1] = 0.6f;
            _teamTotalTrades[0] = Mathf.Max(0, leftTotalTrades);
            _teamTotalTrades[1] = Mathf.Max(0, rightTotalTrades);
            _teamActiveTraits[0] = leftActiveTraits != null ? new HashSet<string>(leftActiveTraits) : new HashSet<string>();
            _teamActiveTraits[1] = rightActiveTraits != null ? new HashSet<string>(rightActiveTraits) : new HashSet<string>();
            _rightTraitsSymmetryEnabled = rightStacks != null || rightActiveTraits != null || onRightStackGain != null || rightGold > 0 || rightExtraCannonVolleys > 0 || rightTotalTrades > 0;
            _units.Clear();
            _delayedStrikes.Clear();
            _projectiles.Clear();
            _zones.Clear();
            _suiCrossZones.Clear();
            _suiSkyDots.Clear();
            if (_vfx != null) _vfx.ClearTemporaryVfx();

            Elapsed = 0f;
            ElementalBursts = 0;
            SummonsSpawned = 0;
            HuawuCounterProcs = 0;
            PoisonStage = 0;
            PoisonAtkBonus = 0f;
            PoisonAspdBonus = 0f;
            PoisonHpDrain = 0f;
            IsFinished = false;
            PlayerWon = false;
            SurvivingAllies = 0;
            SurvivingEnemies = 0;
            _nextUid = 100;
            _nextProjectileId = 1;
            _zoneCounter = 1;
            _zoneSmokeTimer = 0f;

            for (int t = 0; t < 2; t++)
            {
                _teamTraits[t].Clear();
                _teamStacks[t].Clear();
                _teamGold[t] = t == 0 ? Mathf.Max(0, leftGold) : Mathf.Max(0, rightGold);
                _teamElemBurstMult[t] = 1f;
                _teamElemCdDiv[t] = 1f;
                _summonBonusTier[t] = -1;
                _summonStatMult[t] = 1f;
                _summonExtraHits[t] = 0;
                _summonExplodeDmg[t] = 0f;
                _controlVulnBonus[t] = 0f;
                _controlDurMult[t] = 1f;
                _controlDps[t] = 0f;
                _teamRegenPct[t] = 0f;
                _seabornTier[t] = -1;
                _seabornBrandAspd[t] = 0.15f;
                _seabornBrandNeuralPerSec[t] = 45f;
                _seabornHitNeuralRatio[t] = 0f;
                _seabornCdRecoveryMult[t] = 1f;
                _ursusTier[t] = -1;
                _ursusStealRatio[t] = 0.10f;
                _ursusRage[t] = 0;
                _ursusGold[t] = 0;
                _cannonTier[t] = -1;
                _cannonCd[t] = 0f;
                _cannonDmg[t] = 900f;
                _cannonRadius[t] = 2.2f;
                _cannonTimer[t] = 0f;
                _cannonAllyDr[t] = 0f;
                _reunionTier[t] = -1;
                _reunionTransferRatio[t] = 0.10f;
                _reunionUndyingSec[t] = 10f;
                _huawuTier[t] = -1;
                _huawuHits[t] = 4;
                _huawuDr[t] = 0.20f;
                _huawuAuraDps[t] = 0f;
                _huawuCounterPerCharge[t] = 0f;
                _deepPoolTier[t] = -1;
                _dpCloneHpRatio[t] = 0.45f;
                _dpCloneAtkRatio[t] = 0.60f;
                _diffDefShred[t] = 0f;
                _diffResShred[t] = 0f;
                _burnInfiniteResShred[t] = false;
                _burnResShredAmt[t] = 20f;
            }
            if (leftStacks != null)
            {
                foreach (var kv in leftStacks)
                {
                    if (!string.IsNullOrEmpty(kv.Key))
                        _teamStacks[0][kv.Key] = Mathf.Clamp(kv.Value, 0, StrongholdTraitCatalog.EffectiveMaxStacks);
                }
            }
            if (rightStacks != null)
            {
                foreach (var kv in rightStacks)
                {
                    if (!string.IsNullOrEmpty(kv.Key))
                        _teamStacks[1][kv.Key] = Mathf.Clamp(kv.Value, 0, StrongholdTraitCatalog.EffectiveMaxStacks);
                }
            }

            foreach (var item in leftTeam)
            {
                AddTeamEntry(item.def, item.star, 0, item.x, item.y, item.actor);
            }
            foreach (var item in rightTeam)
            {
                AddTeamEntry(item.def, item.star, 1, item.x, item.y, item.actor);
            }

            ApplyPreCombatTraitsForTeam(0);
            ApplyPreCombatTraitsForTeam(1);
            for (int i = 0; i < _units.Count; i++)
            {
                var u = _units[i];
                float initAspd = 1f + u.BaseAtkSpeedBonus;
                u.OverflowAspdAtkMult = initAspd > 5.0f ? (1f + (initAspd - 5.0f) * 0.8f) : 1f;
            }
        }

        private void AddTeamEntry(UnityUnitDef def, int star, int team, float x, float y, SpineUnitActor primaryActor)
        {
            var main = CreateCombatUnit(def, star, team, x, y, primaryActor);
            _units.Add(main);

            // #52 乌萨斯裂兽 spawns 2 wolves per card!
            if (def.unitCount > 1 && _spawnHandler != null)
            {
                for (int i = 1; i < def.unitCount; i++)
                {
                    float ox = Mathf.Clamp(x + (team == 0 ? -0.35f : 0.35f), 0.5f, ArknightsArenaBuilder.ArenaWidth - 0.5f);
                    float oy = Mathf.Clamp(y + (i % 2 == 1 ? 0.65f : -0.65f), 0.5f, ArknightsArenaBuilder.ArenaHeight - 0.5f);
                    var cloneActor = _spawnHandler(0, def.id, team, ox, oy, CloneDefWithStar(def, star));
                    if (cloneActor != null)
                    {
                        _units.Add(CreateCombatUnit(def, star, team, ox, oy, cloneActor));
                    }
                }
            }
        }

        private CombatUnit CreateCombatUnit(UnityUnitDef def, int star, int team, float x, float y, SpineUnitActor actor, bool isSummon = false, bool isHitCount = false, bool isSupport = false)
        {
            var mult = StrongholdStarScaling.Get(star, def.cost);
            float maxHp = isHitCount ? Mathf.Max(1f, Mathf.Round(def.hp * mult.Hp)) : Mathf.Max(1f, Mathf.Round(def.hp * mult.Hp));
            float baseAtkVal = def.attackMode == "fireball" && def.fireballAtk > 0f ? def.fireballAtk : def.atk;
            float scaledAtk = Mathf.Round(baseAtkVal * mult.Atk);
            float scaledDef = Mathf.Round(def.def * mult.Def);
            float shield = Mathf.Round(def.shieldHp * mult.Shield);
            if (team == 1 && !isHitCount && !isSupport)
            {
                maxHp = Mathf.Max(1f, Mathf.Round(maxHp * _enemyHpMult));
                scaledAtk = Mathf.Max(1f, Mathf.Round(scaledAtk * _enemyAtkMult));
                shield = Mathf.Round(shield * _enemyHpMult);
            }

            var cu = new CombatUnit
            {
                Uid = _nextUid++,
                Def = def,
                StarMult = mult,
                Star = star,
                Team = team,
                Actor = actor,
                X = x,
                Y = y,
                HitRadius = def.hitRadius,
                MaxHp = maxHp,
                Hp = maxHp,
                BaseAtk = scaledAtk,
                Atk = scaledAtk,
                BaseDef = scaledDef,
                Armor = scaledDef,
                BaseRes = def.res,
                Res = def.res,
                ResPen = def.resPen,
                AttackInterval = Mathf.Max(0.25f, def.attackInterval),
                MoveSpeed = def.moveSpeed,
                Range = Mathf.Max(0.85f, def.range),
                DamageType = string.IsNullOrEmpty(def.damageType) ? "physical" : def.damageType,
                CanNormalAttack = def.canNormalAttack,
                CanHitAir = def.canHitAir || def.range > 1.8f,
                Immovable = def.immovable,
                Flying = def.flying,
                LowAltitude = def.lowAltitude,
                InnateFlying = def.innateFlying,
                StealthCapable = def.stealthCapable,
                Stealthed = def.stealthCapable,
                TauntLevel = def.tauntLevel,
                TargetRule = string.IsNullOrEmpty(def.targetRule) ? "nearest" : def.targetRule,
                IsHitCount = isHitCount,
                IsSummon = isSummon,
                IsSupportObject = isSupport,
                IsUntargetableSupport = def.isUntargetableSupport,
                ControlImmune = def.controlImmune,
                DmgReduction = def.dmgReduction,
                ShieldHp = shield,
                MaxShieldHp = shield,
                ElemThreshold = def.elemThreshold > 100f ? def.elemThreshold : 1000f,
                AttackTimer = UnityEngine.Random.Range(0.08f, 0.35f),
                SkillTimer = GetInitSkillTimer(def, mult),
                SkillTimer2 = GetInitSkill2Timer(def, mult),
                SkillTimer3 = def.dragonBreathCd > 0f ? Mathf.Max(0.5f, 12f * mult.CdMult) : 0f,
                BrokenBladesLeft = def.brokenBladeStacks,
                HasCoin = def.coinRegenCd > 0f,
                ArmorStackTimer = def.stackArmorInterval,
                DormantTimer = def.dormantMaxTime,
                NextHpTriggerRatio = def.hpTriggerStep > 0f ? 1f - def.hpTriggerStep : -1f,
                NextDominionHpRatio = def.hasDominionMechanic ? 0.5f : -1f,
                ProtectHitsLeft = isSupport ? Mathf.Max(1, Mathf.RoundToInt(def.mirrorHits > 0 ? def.mirrorHits : maxHp)) : 0,
                ProtectReduction = def.mirrorReduction,
                ProtectRadius = def.mirrorProtectRadius > 0f ? def.mirrorProtectRadius : 4f,
            };

            if (cu.Actor != null)
            {
                cu.Actor.ArenaX = x;
                cu.Actor.ArenaY = y;
                cu.Actor.SyncTransform();
                cu.Actor.SyncVisualState(cu.Hp, cu.MaxHp, cu.ShieldHp, cu.IsHitCount, cu.Stealthed, false, false, false);
            }
            return cu;
        }

        private static float GetInitSkillTimer(UnityUnitDef d, StarMultiplierSet m)
        {
            if (d.c4Cd > 0f) return Mathf.Max(0.5f, (d.c4Init > 0f ? d.c4Init : d.c4Cd) * m.CdMult);
            if (d.summonSkillCd > 0f) return Mathf.Max(0.5f, (d.summonSkillInit > 0f ? d.summonSkillInit : d.summonSkillCd) * m.CdMult);
            if (d.purpleShotCd > 0f) return Mathf.Max(0.5f, (d.purpleShotInit > 0f ? d.purpleShotInit : d.purpleShotCd) * m.CdMult);
            if (d.bombardCd > 0f) return Mathf.Max(0.5f, (d.bombardInit > 0f ? d.bombardInit : d.bombardCd) * m.CdMult);
            if (d.stealthAuraCd > 0f) return Mathf.Max(0.5f, d.stealthAuraCd * 0.35f * m.CdMult);
            if (d.frostRingCd > 0f) return Mathf.Max(0.5f, d.frostRingCd * m.CdMult);
            if (d.amberCd > 0f) return Mathf.Max(0.5f, d.amberCd * 0.4f * m.CdMult);
            if (d.crossBlastCd > 0f) return Mathf.Max(0.5f, d.crossBlastCd * 0.5f * m.CdMult);
            if (d.vacuoleCd > 0f) return Mathf.Max(0.5f, d.vacuoleCd * 0.5f * m.CdMult);
            if (d.tideCd > 0f) return Mathf.Max(0.5f, d.tideCd * 0.45f * m.CdMult);
            if (d.gazeCd > 0f) return Mathf.Max(0.5f, d.gazeCd * 0.35f * m.CdMult);
            if (d.boostCd > 0f) return Mathf.Max(0.5f, d.boostCd * 0.3f * m.CdMult);
            if (d.inspireCd > 0f) return Mathf.Max(0.5f, d.inspireCd * 0.3f * m.CdMult);
            if (d.burnBreathCd > 0f) return Mathf.Max(0.5f, d.burnBreathCd * 0.6f * m.CdMult);
            if (d.swordWaveCd > 0f) return Mathf.Max(0.5f, d.swordWaveCd * 0.35f * m.CdMult);
            if (d.thunderCd > 0f) return Mathf.Max(0.5f, d.thunderCd * 0.35f * m.CdMult);
            if (d.predatorCd > 0f) return Mathf.Max(0.5f, 1.5f * m.CdMult);
            if (d.izumikSpawnCd > 0f) return Mathf.Max(0.5f, 3.0f * m.CdMult);
            if (d.dominateCd > 0f) return Mathf.Max(0.5f, 4.0f * m.CdMult);
            if (d.foolDominionCd > 0f) return Mathf.Max(0.5f, 6.0f * m.CdMult);
            if (d.projectionCd > 0f) return Mathf.Max(0.5f, 8.0f * m.CdMult);
            if (d.id == 58) return 6.0f;
            return 0f;
        }

        private static float GetInitSkill2Timer(UnityUnitDef d, StarMultiplierSet m)
        {
            if (d.collapseCd > 0f) return Mathf.Max(0.5f, d.collapseCd * m.CdMult);
            if (d.frostFreezeCd > 0f) return Mathf.Max(0.5f, d.frostFreezeCd * m.CdMult);
            if (d.tentacleCd > 0f) return Mathf.Max(0.5f, d.tentacleCd * 0.4f * m.CdMult);
            if (d.bloodMistCd > 0f) return Mathf.Max(0.5f, d.bloodMistCd * 0.45f * m.CdMult);
            if (d.coronaCd > 0f) return Mathf.Max(0.5f, d.coronaCd * m.CdMult);
            if (d.detonateCd > 0f) return Mathf.Max(0.5f, d.detonateCd * m.CdMult);
            if (d.skyFallCd > 0f) return Mathf.Max(0.5f, 5.0f * m.CdMult);
            if (d.predatorCd > 0f) return Mathf.Max(2.0f, 8.0f * m.CdMult);
            return 0f;
        }

        private void ApplyPreCombatTraitsForTeam(int team)
        {
            var teamDefs = new List<UnityUnitDef>();
            var allies = new List<CombatUnit>();
            foreach (var u in _units)
            {
                if (!u.Dead && !u.IsSupportObject && u.Team == team)
                {
                    allies.Add(u);
                    if (u.Def.id != 61) teamDefs.Add(u.Def);
                }
            }

            var traits = StrongholdTraitCatalog.ComputeTraits(teamDefs, null, _teamStacks[team]);
            foreach (var t in traits) _teamTraits[team][t.Def.Name] = t;

            // 特异 (3/6): maxHp boost + team regen%
            if (_teamTraits[team].TryGetValue("特异", out var specT) && specT.ActiveTierIndex >= 0)
            {
                int st = GetStacks(team, "特异");
                float full = 0.18f + st * 0.012f;
                foreach (var u in allies)
                {
                    if (u.Def.id == 61 || u.IsHitCount) continue;
                    float bonus = HasClass(u, "特异") ? full : full * 0.5f;
                    u.MaxHp = Mathf.Round(u.MaxHp * (1f + bonus));
                    u.Hp = u.MaxHp;
                }
                if (specT.ActiveTierIndex >= 1)
                {
                    _teamRegenPct[team] = Mathf.Min(0.18f, 0.025f + st * 0.0008f);
                }
            }

            // 盾卫 (3/6): DEF + RES + reflect
            if (_teamTraits[team].TryGetValue("盾卫", out var defT) && defT.ActiveTierIndex >= 0)
            {
                int st = GetStacks(team, "盾卫");
                float dAdd = 140f + st * 8f;
                float rAdd = 12f + st * 0.35f;
                float reflect = defT.ActiveTierIndex >= 1 ? Mathf.Clamp(0.22f + st * 0.008f, 0.22f, 2.5f) : 0f;
                foreach (var u in allies)
                {
                    if (HasClass(u, "盾卫"))
                    {
                        u.Armor += dAdd;
                        u.BaseDef += dAdd;
                        u.BaseRes += rAdd;
                        u.Res += rAdd;
                        u.ReflectRatio += reflect;
                    }
                }
            }

            // 主战 (3/6): ATK% + DEF ignore
            if (_teamTraits[team].TryGetValue("主战", out var warT) && warT.ActiveTierIndex >= 0)
            {
                int st = GetStacks(team, "主战");
                float mult = 0.16f + st * 0.010f;
                float defIgn = warT.ActiveTierIndex >= 1 ? Mathf.Clamp(0.22f + st * 0.005f, 0.22f, 0.90f) : 0f;
                foreach (var u in allies)
                {
                    if (HasClass(u, "主战"))
                    {
                        u.Atk = Mathf.Round(u.Atk * (1f + mult));
                        u.DefIgnoreRatio = Mathf.Max(u.DefIgnoreRatio, defIgn);
                    }
                }
            }

            // 致命 (3/6): crit + overflow->critDmg + 6-tier true dmg & lifesteal on crit
            if (_teamTraits[team].TryGetValue("致命", out var critT) && critT.ActiveTierIndex >= 0)
            {
                int st = GetStacks(team, "致命");
                float rawCrit = 0.22f + st * 0.006f;
                float effCrit = Mathf.Min(1.0f, rawCrit);
                float overflow = Mathf.Max(0f, rawCrit - 1.0f);
                float critDmg = 1.65f + st * 0.008f + overflow;
                float bonusTrue = critT.ActiveTierIndex >= 1 ? (0.15f + st * 0.006f) : 0f;
                float critVamp = critT.ActiveTierIndex >= 1 ? (0.15f + st * 0.004f) : 0f;
                foreach (var u in allies)
                {
                    if (HasClass(u, "致命"))
                    {
                        float totalC = u.CritChance + effCrit;
                        if (totalC > 1f)
                        {
                            u.CritDmgMult = Mathf.Max(u.CritDmgMult, critDmg + (totalC - 1f));
                            u.CritChance = 1f;
                        }
                        else
                        {
                            u.CritChance = totalC;
                            u.CritDmgMult = Mathf.Max(u.CritDmgMult, critDmg);
                        }
                        u.CritBonusTrueRatio = Mathf.Max(u.CritBonusTrueRatio, bonusTrue);
                        u.CritLifestealRatio = Mathf.Max(u.CritLifestealRatio, critVamp);
                    }
                }
            }

            // 狙击 (3/6): ASPD + prioritize air + vsAir + 6-tier range+1 & distance dmg
            if (_teamTraits[team].TryGetValue("狙击", out var snpT) && snpT.ActiveTierIndex >= 0)
            {
                int st = GetStacks(team, "狙击");
                float aspd = 0.18f + st * 0.008f;
                float vsAir = 0.25f + st * 0.008f;
                float distBonus = snpT.ActiveTierIndex >= 1 ? (0.08f + st * 0.003f) : 0f;
                foreach (var u in allies)
                {
                    if (HasClass(u, "狙击"))
                    {
                        u.BaseAtkSpeedBonus += aspd;
                        u.PreferAirTarget = true;
                        u.VsAirDmgBonus += vsAir;
                        if (snpT.ActiveTierIndex >= 1)
                        {
                            u.Range += 1.0f;
                            u.SniperDistDmgPerTile += distBonus;
                        }
                    }
                }
            }

            // 术师 (3/6): Arts + RES pen + 6-tier permanent RES shred on Arts hit (negative OK)
            if (_teamTraits[team].TryGetValue("术师", out var casT) && casT.ActiveTierIndex >= 0)
            {
                int st = GetStacks(team, "术师");
                float bonus = 0.16f + st * 0.010f;
                float pen = 10f + st * 0.35f;
                float shred = casT.ActiveTierIndex >= 1 ? (2.5f + st * 0.15f) : 0f;
                foreach (var u in allies)
                {
                    if (HasClass(u, "术师"))
                    {
                        u.ArtsDamageMult += bonus;
                        u.ResPen += pen;
                        u.CasterArtsResShred += shred;
                    }
                }
            }

            // 元素 (2/4): buildup + team-wide elemental burst multiplier + 4-tier CD speed
            if (_teamTraits[team].TryGetValue("元素", out var elmT) && elmT.ActiveTierIndex >= 0)
            {
                int st = GetStacks(team, "元素");
                float buildup = 0.25f + st * 0.012f;
                float burst = 0.25f + st * 0.015f;
                if (elmT.ActiveTierIndex >= 1)
                {
                    burst += 0.60f + st * 0.025f;
                    _teamElemCdDiv[team] = 1f + 0.25f + st * 0.012f;
                }
                _teamElemBurstMult[team] = 1f + burst;
                foreach (var u in allies)
                {
                    if (HasClass(u, "元素")) u.ElemBuildupMult += buildup;
                }
            }

            // 灼燃 (2/4): on-hit burn buildup & bonus Arts dmg + 4-tier infinite-stacking RES shred
            if (_teamTraits[team].TryGetValue("灼燃", out var brnT) && brnT.ActiveTierIndex >= 0)
            {
                int st = GetStacks(team, "灼燃");
                float burnAmt = 110f + st * 6f;
                float extraArts = 0.14f + st * 0.008f;
                if (brnT.ActiveTierIndex >= 1)
                {
                    _burnInfiniteResShred[team] = true;
                    _burnResShredAmt[team] = 20f + st * 0.15f;
                }
                foreach (var u in allies)
                {
                    if (HasClass(u, "灼燃"))
                    {
                        u.BurnOnHitAmount += burnAmt;
                        u.BurnExtraArtsRatio += extraArts;
                    }
                }
            }

            // 扩散 (3/6): DEF/RES shred + 6-tier damage dealt bonus
            if (_teamTraits[team].TryGetValue("扩散", out var difT) && difT.ActiveTierIndex >= 0)
            {
                int st = GetStacks(team, "扩散");
                _diffDefShred[team] = Mathf.Clamp(0.16f + st * 0.004f, 0.16f, 0.85f);
                _diffResShred[team] = 10f + st * 0.4f;
                if (difT.ActiveTierIndex >= 1)
                {
                    float dmgMult = 0.22f + st * 0.012f;
                    foreach (var u in allies)
                    {
                        if (HasClass(u, "扩散")) u.DmgDealtMult += dmgMult;
                    }
                }
            }

            // 召唤 (2/4): stat mult + hit bonus + 4-tier death explosion
            if (_teamTraits[team].TryGetValue("召唤", out var sumT) && sumT.ActiveTierIndex >= 0)
            {
                int st = GetStacks(team, "召唤");
                _summonBonusTier[team] = sumT.ActiveTierIndex;
                _summonStatMult[team] = 1f + 0.35f + st * 0.015f;
                _summonExtraHits[team] = 1 + st / 15;
                if (sumT.ActiveTierIndex >= 1)
                {
                    _summonExplodeDmg[team] = 500f + st * 35f;
                }
            }

            // 控制 (3/6): vuln + duration mult + DPS while controlled
            if (_teamTraits[team].TryGetValue("控制", out var ctrlT) && ctrlT.ActiveTierIndex >= 0)
            {
                int st = GetStacks(team, "控制");
                _controlVulnBonus[team] = 0.20f + st * 0.010f;
                if (ctrlT.ActiveTierIndex >= 1)
                {
                    _controlDurMult[team] = Mathf.Min(3.0f, 1.25f + st * 0.008f);
                    _controlDps[team] = 180f + st * 14f;
                }
            }

            // 整合运动 (4/8): transfer ATK+HP + 8-tier 0-HP undying
            if (_teamTraits[team].TryGetValue("整合运动", out var reuT) && reuT.ActiveTierIndex >= 0)
            {
                int st = GetStacks(team, "整合运动");
                _reunionTier[team] = reuT.ActiveTierIndex;
                _reunionTransferRatio[team] = 0.10f + st * 0.008f;
                _reunionUndyingSec[team] = 10f + st * 0.12f;
            }

            // 卡兹戴尔 (4/8): ASPD + 12 RES + 8-tier 30% omnivamp
            if (_teamTraits[team].TryGetValue("卡兹戴尔", out var kazT) && kazT.ActiveTierIndex >= 0)
            {
                int st = GetStacks(team, "卡兹戴尔");
                float aspd = 0.10f + st * 0.008f;
                float rAdd = 12f;
                float omni = kazT.ActiveTierIndex >= 1 ? 0.30f : 0f;
                foreach (var u in allies)
                {
                    if (HasFaction(u, "卡兹戴尔"))
                    {
                        u.BaseRes += rAdd;
                        u.Res += rAdd;
                        u.BaseAtkSpeedBonus += aspd;
                        u.Omnivamp += omni;
                    }
                }
            }

            // 化物 (4/8): 化灵壁 hits + DR + 8-tier radius-1 arts ring
            if (_teamTraits[team].TryGetValue("化物", out var huaT) && huaT.ActiveTierIndex >= 0)
            {
                int st = GetStacks(team, "化物");
                _huawuTier[team] = huaT.ActiveTierIndex;
                _huawuHits[team] = 4 + st / 7;
                _huawuDr[team] = Mathf.Clamp(0.20f + st * 0.004f, 0.20f, 0.85f);
                _huawuAuraDps[team] = huaT.ActiveTierIndex >= 1 ? (180f + st * 14f) : 0f;
                _huawuCounterPerCharge[team] = huaT.ActiveTierIndex >= 1 ? (0.25f + st * 0.007f) : 0f;
            }

            // 深池 (3/6): Refraction (RES + ATK%) + 6-tier transform to 深池战士
            if (_teamTraits[team].TryGetValue("深池", out var dpT) && dpT.ActiveTierIndex >= 0)
            {
                int st = GetStacks(team, "深池");
                _deepPoolTier[team] = dpT.ActiveTierIndex;
                float rAdd = Mathf.Min(85f, 18f + st * 0.4f);
                float atkBonus = 0.12f + st * 0.010f;
                _dpCloneHpRatio[team] = 0.45f + st * 0.008f;
                _dpCloneAtkRatio[team] = 0.60f + st * 0.010f;
                foreach (var u in allies)
                {
                    if (HasFaction(u, "深池"))
                    {
                        u.HasRefraction = true;
                        u.BaseRes += rAdd;
                        u.Res += rAdd;
                        u.Atk = Mathf.Round(u.Atk * (1f + atkBonus));
                        if (dpT.ActiveTierIndex >= 1) u.DeepPoolReviveTier = dpT.ActiveTierIndex;
                    }
                }
            }

            // 海嗣 (4/8): 溟痕 + neural/s + ASPD + 8-tier hit->neural + enemy burst CD recovery
            if (_teamTraits[team].TryGetValue("海嗣", out var seaT) && seaT.ActiveTierIndex >= 0)
            {
                int st = GetStacks(team, "海嗣");
                _seabornTier[team] = seaT.ActiveTierIndex;
                _seabornBrandAspd[team] = 0.15f + st * 0.008f;
                _seabornBrandNeuralPerSec[team] = 45f + st * 3.5f;
                if (seaT.ActiveTierIndex >= 1)
                {
                    _seabornHitNeuralRatio[team] = 0.05f + st * 0.002f;
                    _seabornCdRecoveryMult[team] = 1f + (5f + st * 0.4f) * 0.02f;
                }
                foreach (var u in allies)
                {
                    if (HasFaction(u, "海嗣")) SpawnZone("nethersea", team, u.X, u.Y, 1.6f, 999f);
                }
            }

            // 维多利亚 (4/8): cannon + dmg dealt mult + 8-tier ally DR inside cannon zone
            if (_teamTraits[team].TryGetValue("维多利亚", out var vicT) && vicT.ActiveTierIndex >= 0)
            {
                int st = GetStacks(team, "维多利亚");
                _cannonTier[team] = vicT.ActiveTierIndex;
                _cannonCd[team] = Mathf.Max(1.6f, 7.2f / (1f + st * 0.012f));
                _cannonDmg[team] = 900f + st * 45f;
                _cannonRadius[team] = vicT.ActiveTierIndex >= 1 ? 2.6f : 2.2f;
                _cannonTimer[team] = _cannonCd[team] * 0.55f;
                float dmgBonus = 0.12f + st * 0.010f;
                if (vicT.ActiveTierIndex >= 1) _cannonAllyDr[team] = Mathf.Clamp(0.25f + st * 0.004f, 0.25f, 0.85f);
                foreach (var u in allies)
                {
                    if (HasFaction(u, "维多利亚")) u.DmgDealtMult += dmgBonus;
                }
            }

            // 乌萨斯 (4/8): kill stat steal + 8-tier gold-to-ATK (max 50g)
            if (_teamTraits[team].TryGetValue("乌萨斯", out var ursT) && ursT.ActiveTierIndex >= 0)
            {
                int st = GetStacks(team, "乌萨斯");
                _ursusTier[team] = ursT.ActiveTierIndex;
                _ursusStealRatio[team] = Mathf.Clamp(0.10f + st * 0.004f, 0.10f, 1.50f);
                if (ursT.ActiveTierIndex >= 1)
                {
                    const int ursusGoldCap = 50;
                    int cappedGold = Mathf.Min(ursusGoldCap, _teamGold[team]);
                    float mult = 1f + cappedGold * (0.005f + st * 0.0002f);
                    foreach (var u in allies)
                    {
                        if (HasFaction(u, "乌萨斯")) u.Atk = Mathf.Round(u.Atk * mult);
                    }
                }
            }

            // 起飞 (2 only): vs ground dmg bonus
            if (_teamTraits[team].TryGetValue("起飞", out var airT) && airT.ActiveTierIndex >= 0)
            {
                int st = GetStacks(team, "起飞");
                float bonus = 0.25f + st * 0.012f;
                foreach (var u in allies)
                {
                    if (HasClass(u, "起飞")) u.VsGroundDmgBonus += bonus;
                }
            }

            // Personal Trait Battle-Start Stat Scaling & Positional Links
            int reunionSt = GetStacks(team, "整合运动");
            int kazSt = GetStacks(team, "卡兹戴尔");
            int vicSt = GetStacks(team, "维多利亚");
            foreach (var u in allies)
            {
                int s = StrongholdUnitTraitCatalog.ScaleValue(1, u.Star);
                switch (u.Def.id)
                {
                    case 6: // 浮士德: ASPD scales with 整合运动 stacks
                        u.BaseAtkSpeedBonus += reunionSt * (u.Star >= 3 ? 0.025f : (u.Star == 2 ? 0.018f : 0.012f));
                        break;
                    case 10: // 塔露拉: ATK scales with 整合运动 stacks
                        u.Atk = Mathf.Round(u.Atk * (1f + reunionSt * (u.Star >= 3 ? 0.032f : (u.Star == 2 ? 0.022f : 0.015f))));
                        break;
                    case 13: // 萨卡兹术师: initial shackle stun timer
                        u.SkillTimer = 2.0f;
                        break;
                    case 14: // 萨卡兹恶咒者: ATK scales with 卡兹戴尔 stacks
                        u.Atk = Mathf.Round(u.Atk * (1f + kazSt * (u.Star >= 3 ? 0.024f : (u.Star == 2 ? 0.018f : 0.012f))));
                        break;
                    case 17: // 特雷西斯: +20*s 卡兹戴尔 at combat start
                        if (CanTeamStack(team)) AddUnitTraitStack(u, "卡兹戴尔", 20 * s, 0);
                        break;
                    case 24: // 自在: initial 破桎 shield from barrierShieldP1
                        if (u.Def.barrierShieldP1 > 0f)
                        {
                            u.MaxShieldHp = Mathf.Round(u.Def.barrierShieldP1 * u.StarMult.Shield);
                            u.ShieldHp = u.MaxShieldHp;
                            u.SkillTimer2 = 12.0f;
                        }
                        break;
                    case 35: // 玛丽图斯: initial ally boost timer
                        u.SkillTimer = 1.2f;
                        break;
                    case 50: // 最后的蒸汽骑士: ATK & Shield scale with 维多利亚 stacks
                        float vm = 1f + vicSt * 0.012f;
                        u.Atk = Mathf.Round(u.Atk * vm);
                        float baseShield = u.MaxShieldHp > 0f ? u.MaxShieldHp : Mathf.Round(u.MaxHp * 0.25f);
                        u.MaxShieldHp = Mathf.Round(baseShield * vm);
                        u.ShieldHp = u.MaxShieldHp;
                        u.SteamLiftTimer = 9.0f;
                        break;
                    case 58: // 狂躁异质裂兽: ATK & HP scale with total run buys+sells
                        if (CanTeamStack(team) && _teamTotalTrades[team] > 0)
                        {
                            float tm = 1f + _teamTotalTrades[team] * 0.025f;
                            u.Atk = Mathf.Round(u.Atk * tm);
                            u.MaxHp = Mathf.Round(u.MaxHp * tm);
                            u.Hp = u.MaxHp;
                        }
                        break;
                    case 63: // 克丽斯腾: 3 Star Rings (DR + periodic slow/arts pulse)
                        u.StarRings = 3;
                        u.DmgReduction = Mathf.Max(u.DmgReduction, 0.30f);
                        u.StarRingPulseTimer = 2.2f;
                        break;
                    case 62: // 鸭爵: random rapid roaming
                        u.DuckWaypoint = new Vector2(UnityEngine.Random.Range(1.8f, 14.2f), UnityEngine.Random.Range(1.2f, 8.8f));
                        u.DuckWaypointTimer = 1.1f;
                        break;
                }

                // Positional nearest-ally links (#15 杜卡雷, #39 深池伙友影刃, #40 深池伙友卫队)
                if (u.Def.id == 15 || u.Def.id == 39 || u.Def.id == 40)
                {
                    CombatUnit nearest = null;
                    float bestD = float.MaxValue;
                    foreach (var other in allies)
                    {
                        if (other == u || other.Dead || other.IsSupportObject) continue;
                        float d = Dist(u, other);
                        if (d < bestD) { bestD = d; nearest = other; }
                    }
                    if (nearest != null)
                    {
                        if (u.Def.id == 15) nearest.TraitCapMult += 0.75f;
                        else if (u.Def.id == 39) nearest.TraitCapMult += 0.50f;
                        else if (u.Def.id == 40) u.NearestAllyUid = nearest.Uid;
                    }
                }
            }
        }

        public void ClearStats()
        {
            _units.Clear();
            _delayedStrikes.Clear();
            _projectiles.Clear();
            _zones.Clear();
            _suiCrossZones.Clear();
            _suiSkyDots.Clear();
            _nextProjectileId = 1;
            Elapsed = 0f;
            IsFinished = false;
            PlayerWon = false;
            SurvivingAllies = 0;
            SurvivingEnemies = 0;
        }

        public void FillCombatStats(List<CombatStatEntry> dest)
        {
            if (dest == null) return;
            dest.Clear();
            for (int i = 0; i < _units.Count; i++)
            {
                var u = _units[i];
                if (u.IsSupportObject || u.IsUntargetableSupport) continue;
                dest.Add(new CombatStatEntry
                {
                    Uid = u.Uid,
                    UnitId = u.Def != null ? u.Def.id : 0,
                    Name = u.Def != null ? u.Def.name : "",
                    AvatarResource = u.Def != null ? u.Def.avatarResource : null,
                    Team = u.Team,
                    Star = u.Star,
                    IsDead = u.Dead,
                    IsSummon = u.IsSummon,
                    DamageDealt = u.DamageDealt,
                    DamageTaken = u.DamageTaken,
                });
            }
        }

        public CombatUnit FindUnitByActor(SpineUnitActor actor)
        {
            if (actor == null) return null;
            for (int i = 0; i < _units.Count; i++)
            {
                if (_units[i].Actor == actor) return _units[i];
            }
            return null;
        }

        public void ForceFastForwardForTest(float targetSeconds)
        {
            Elapsed = Mathf.Max(Elapsed, targetSeconds);
        }

        public void Step(float dt)
        {
            if (IsFinished) return;
            Elapsed += dt;

            UpdatePoisonZone(dt);
            StepZones(dt);
            StepSuiEffects(dt);
            StepTraitsTick(dt);
            StepBlockingState();
            StepUnitTimersAndActions(dt);
            StepBlockingState();
            StepUnitSeparation(dt);
            StepProjectiles(dt);
            StepDelayedStrikes(dt);
            CheckBattleOutcome();
        }

        private static float GetBodyRadius(CombatUnit u) => u.HitRadius > 0.1f ? u.HitRadius : 0.42f;

        private static bool CanParticipateInBlock(CombatUnit u)
        {
            return u != null && !u.Dead && !u.IsSupportObject && !u.IsUntargetableSupport
                && !u.Flying && u.InvulnTimer <= 0f && u.Def != null && u.Def.id != 62;
        }

        private static float GetBlockEngageDist(CombatUnit a, CombatUnit b)
        {
            return GetBodyRadius(a) + GetBodyRadius(b) + 0.08f;
        }

        private static float GetBlockBreakDist(CombatUnit a, CombatUnit b)
        {
            return GetBodyRadius(a) + GetBodyRadius(b) + 0.45f;
        }

        private void ClearBlocking(CombatUnit u)
        {
            if (u == null) return;
            if (u.BlockedPartners.Count > 0)
            {
                foreach (int pUid in u.BlockedPartners)
                {
                    var p = FindUnitByUid(pUid);
                    if (p != null)
                    {
                        p.BlockedPartners.Remove(u.Uid);
                        p.Blocked = p.BlockedPartners.Count > 0;
                    }
                }
                u.BlockedPartners.Clear();
            }
            u.Blocked = false;
        }

        /// <summary>Applies forced displacement (knockback/pull/shift) and immediately cancels blocking.</summary>
        public void ApplyForcedDisplacement(CombatUnit u, float deltaX, float deltaY)
        {
            if (u == null || u.Dead || u.Immovable) return;
            u.X = Mathf.Clamp(u.X + deltaX, 0.5f, ArknightsArenaBuilder.ArenaWidth - 0.5f);
            u.Y = Mathf.Clamp(u.Y + deltaY, 0.5f, ArknightsArenaBuilder.ArenaHeight - 0.5f);
            ClearBlocking(u);
            if (u.Actor != null)
            {
                u.Actor.ArenaX = u.X;
                u.Actor.ArenaY = u.Y;
                u.Actor.SyncTransform();
            }
        }

        private readonly List<int> _blockScratchIds = new List<int>(8);

        private void StepBlockingState()
        {
            int count = _units.Count;

            // 1. Validate existing mutual block links
            for (int i = 0; i < count; i++)
            {
                var u = _units[i];
                if (!CanParticipateInBlock(u))
                {
                    ClearBlocking(u);
                    continue;
                }
                if (u.BlockedPartners.Count == 0) continue;

                _blockScratchIds.Clear();
                foreach (int pUid in u.BlockedPartners) _blockScratchIds.Add(pUid);
                for (int k = 0; k < _blockScratchIds.Count; k++)
                {
                    int pUid = _blockScratchIds[k];
                    var p = FindUnitByUid(pUid);
                    if (!CanParticipateInBlock(p) || p.Team == u.Team || Dist(u, p) > GetBlockBreakDist(u, p))
                    {
                        u.BlockedPartners.Remove(pUid);
                        if (p != null) p.BlockedPartners.Remove(u.Uid);
                    }
                }
            }

            // 2. Engage new mutual blocks when opposing ground units come into contact
            for (int i = 0; i < count; i++)
            {
                var a = _units[i];
                if (!CanParticipateInBlock(a)) continue;
                for (int j = i + 1; j < count; j++)
                {
                    var b = _units[j];
                    if (!CanParticipateInBlock(b) || a.Team == b.Team) continue;
                    if (Dist(a, b) <= GetBlockEngageDist(a, b))
                    {
                        a.BlockedPartners.Add(b.Uid);
                        b.BlockedPartners.Add(a.Uid);
                    }
                }
            }

            // 3. Sync Blocked flags
            for (int i = 0; i < count; i++)
            {
                var u = _units[i];
                u.Blocked = u.BlockedPartners.Count > 0;
            }
        }

        private void UpdatePoisonZone(float dt)
        {
            if (Elapsed >= PoisonStart)
            {
                float after = Elapsed - PoisonStart;
                PoisonStage = Mathf.FloorToInt(after / PoisonInterval) + 1;
                float inset = PoisonStage * PoisonInsetStep;
                float safeW = ArknightsArenaBuilder.ArenaWidth - inset * 2f;
                float safeH = ArknightsArenaBuilder.ArenaHeight - inset * 2f;
                bool areaZero = safeW <= 0f || safeH <= 0f;
                float minX = areaZero ? ArknightsArenaBuilder.ArenaWidth * 0.5f : inset;
                float maxX = areaZero ? minX : ArknightsArenaBuilder.ArenaWidth - inset;
                float minY = areaZero ? ArknightsArenaBuilder.ArenaHeight * 0.5f : inset;
                float maxY = areaZero ? minY : ArknightsArenaBuilder.ArenaHeight - inset;

                PoisonAtkBonus = PoisonBaseAtkBuff * PoisonStage;
                PoisonAspdBonus = PoisonBaseAspdBuff * PoisonStage;
                PoisonHpDrain = PoisonBaseDrain * PoisonStage;

                foreach (var u in _units)
                {
                    if (u.Dead || u.IsSupportObject)
                    {
                        u.InPoison = false;
                        continue;
                    }
                    u.InPoison = areaZero || u.X < minX || u.X > maxX || u.Y < minY || u.Y > maxY;
                    if (u.InPoison && !u.IsUntargetableSupport && !u.Reviving && u.InvulnTimer <= 0f)
                    {
                        float drain = u.MaxHp * PoisonHpDrain * dt;
                        ApplyDamage(null, u, drain, "elemental", sourceless: true, ignoreMirror: true, isBurst: true);
                    }
                }

                if (_vfx != null) _vfx.UpdatePoisonOverlay(minX, maxX, minY, maxY, true);
            }
            else
            {
                PoisonStage = 0;
                PoisonAtkBonus = 0f;
                PoisonAspdBonus = 0f;
                PoisonHpDrain = 0f;
                foreach (var u in _units) u.InPoison = false;
                if (_vfx != null) _vfx.UpdatePoisonOverlay(0f, ArknightsArenaBuilder.ArenaWidth, 0f, ArknightsArenaBuilder.ArenaHeight, false);
            }
        }

        private void StepZones(float dt)
        {
            _zoneSmokeTimer -= dt;
            bool emitSmoke = _zoneSmokeTimer <= 0f;
            if (emitSmoke) _zoneSmokeTimer = 0.26f;

            for (int i = _zones.Count - 1; i >= 0; i--)
            {
                var z = _zones[i];
                z.Ttl -= dt;
                if (z.Ttl <= 0f)
                {
                    _zones.RemoveAt(i);
                    continue;
                }
                if (_vfx != null)
                {
                    Color col = z.Type == "dominion"
                        ? new Color(0.10f, 0.08f, 0.14f, 0.56f)
                        : z.Type == "bloodmist"
                            ? new Color(0.72f, 0.06f, 0.14f, 0.42f)
                            : z.Type == "nethersea"
                                ? new Color(0.14f, 0.68f, 0.95f, 0.32f)
                                : new Color(0.95f, 0.45f, 0.16f, 0.28f);
                    Vector3 worldPos = ArknightsArenaBuilder.ArenaToWorld(z.X, z.Y);
                    _vfx.SyncZoneMarker(z.Id, worldPos, z.Radius, col);
                    if (emitSmoke && (z.Type == "dominion" || z.Type == "bloodmist"))
                    {
                        _vfx.SpawnZoneAmbientSmoke(worldPos, z.Radius, z.Type == "bloodmist");
                    }
                }
            }
        }

        private void SpawnZone(string type, int team, float x, float y, float radius, float ttl, float dmgRed = 0f, float slow = 0f)
        {
            if (type == "nethersea")
            {
                foreach (var existing in _zones)
                {
                    if (existing.Type == "nethersea" && existing.Team == team && Hypot(existing.X - x, existing.Y - y) < 0.9f)
                    {
                        existing.Radius = Mathf.Max(existing.Radius, radius);
                        return;
                    }
                }
            }
            _zones.Add(new GroundZone
            {
                Id = $"{type}_{_zoneCounter++}",
                Type = type,
                Team = team,
                X = x,
                Y = y,
                Radius = radius,
                Ttl = ttl,
                DmgReduction = dmgRed,
                Slow = slow,
            });
        }

        private CombatUnit FindUnitByUid(int uid)
        {
            for (int i = 0; i < _units.Count; i++)
            {
                if (_units[i].Uid == uid) return _units[i];
            }
            return null;
        }

        private void ApplySuiCrossTileDamage(CombatUnit owner, int enemyTeam, int tileX, int tileY, float dmg)
        {
            foreach (var e in GetLivingCombatUnits(enemyTeam))
            {
                int ex = Mathf.FloorToInt(e.X);
                int ey = Mathf.FloorToInt(e.Y);
                if (Mathf.Abs(ex - tileX) + Mathf.Abs(ey - tileY) <= 1)
                {
                    ApplyDamage(owner, e, dmg, "arts");
                }
            }
        }

        private void StepSuiEffects(float dt)
        {
            for (int i = _suiCrossZones.Count - 1; i >= 0; i--)
            {
                var z = _suiCrossZones[i];
                z.Remaining -= dt;
                if (z.Remaining <= 0f)
                {
                    _suiCrossZones.RemoveAt(i);
                    continue;
                }
                z.TickTimer -= dt;
                if (z.TickTimer <= 0f)
                {
                    z.TickTimer = 1.5f;
                    var owner = FindUnitByUid(z.OwnerUid);
                    if (owner == null || owner.Dead) continue;
                    ApplySuiCrossTileDamage(owner, 1 - z.Team, z.TileX, z.TileY, z.TickDamage);
                    if (_vfx != null)
                    {
                        Vector3 tileWorld = ArknightsArenaBuilder.ArenaToWorld(z.TileX + 0.5f, z.TileY + 0.5f, 0f);
                        _vfx.PlaySkillVfx("boss_skill_26", WorldPos(owner), tileWorld, 1.5f, new Color(1f, 0.88f, 0.36f), 0.75f);
                    }
                }
            }

            for (int i = _suiSkyDots.Count - 1; i >= 0; i--)
            {
                var d = _suiSkyDots[i];
                d.Remaining -= dt;
                if (d.Remaining <= 0f)
                {
                    _suiSkyDots.RemoveAt(i);
                    continue;
                }
                var tgt = FindUnitByUid(d.TargetUid);
                if (tgt == null || tgt.Dead)
                {
                    _suiSkyDots.RemoveAt(i);
                    continue;
                }
                d.TickTimer -= dt;
                if (d.TickTimer <= 0f)
                {
                    d.TickTimer = 1.0f;
                    d.TicksDone++;
                    float mult = 0.25f + 0.25f * (d.TicksDone / 2);
                    ApplyDamage(FindUnitByUid(d.OwnerUid), tgt, d.BaseAtk * mult, "arts");
                }
            }
        }

        private void StepTraitsTick(float dt)
        {
            // #51 哈洛德 opening extra Victoria cannon volleys (stacks via 投资人 2x/3x!)
            for (int stTeam = 0; stTeam < 2; stTeam++)
            {
                if (_pendingStartCannonVolleys[stTeam] > 0)
                {
                    _startCannonTimer[stTeam] -= dt;
                    if (_startCannonTimer[stTeam] <= 0f)
                    {
                        _pendingStartCannonVolleys[stTeam]--;
                        _startCannonTimer[stTeam] = 0.55f;
                        var enemies = GetLivingCombatUnits(1 - stTeam);
                        if (enemies.Count > 0)
                        {
                            var tgt = enemies[UnityEngine.Random.Range(0, enemies.Count)];
                            SpawnVictoriaCannonStrike(stTeam, tgt.X, tgt.Y);
                        }
                    }
                }
            }

            for (int t = 0; t < 2; t++)
            {
                int enemyTeam = 1 - t;

                // 维多利亚 伦蒂尼姆城防炮
                if (_cannonTier[t] >= 0)
                {
                    _cannonTimer[t] -= dt;
                    if (_cannonTimer[t] <= 0f)
                    {
                        _cannonTimer[t] = _cannonCd[t];
                        var enemies = GetLivingCombatUnits(enemyTeam);
                        if (enemies.Count > 0)
                        {
                            float radius = _cannonRadius[t];
                            var best = enemies[0];
                            int bestScore = -1;
                            foreach (var cand in enemies)
                            {
                                int cnt = 0;
                                foreach (var o in enemies) if (Dist(cand, o) <= radius) cnt++;
                                if (cnt > bestScore) { bestScore = cnt; best = cand; }
                            }
                            SpawnVictoriaCannonStrike(t, best.X, best.Y);
                        }
                    }
                }

                // 海嗣 溟痕（无回血，攻速标记 + 敌方地面神经损伤，随层数提升）
                if (_seabornTier[t] >= 0)
                {
                    float neuralPerSec = _seabornBrandNeuralPerSec[t];
                    int unitCount = _units.Count;
                    for (int ui = 0; ui < unitCount; ui++)
                    {
                        var u = _units[ui];
                        if (u.Dead || u.IsSupportObject) continue;
                        bool onBrand = false;
                        foreach (var z in _zones)
                        {
                            if (z.Type == "nethersea" && z.Team == t && Hypot(u.X - z.X, u.Y - z.Y) <= z.Radius)
                            {
                                onBrand = true;
                                break;
                            }
                        }
                        if (u.Team == t)
                        {
                            u.OnNetherseaBrand = onBrand && HasFaction(u, "海嗣");
                        }
                        else if (!u.Flying && onBrand)
                        {
                            ApplyElemental(null, u, "neural", neuralPerSec * dt, t);
                        }
                    }
                }
            }
        }

        private void StepUnitTimersAndActions(float dt)
        {
            // Collect per-team regen mults & auras
            float[] teamRegenMult = { 1f, 1f };
            float[] teamAtkAura = { 0f, 0f };
            float[] teamDefAura = { 0f, 0f };
            foreach (var u in _units)
            {
                if (u.Dead || u.IsSupportObject) continue;
                teamRegenMult[u.Team] = Mathf.Max(teamRegenMult[u.Team], u.Def.teamRegenMult);
                teamAtkAura[u.Team] = Mathf.Max(teamAtkAura[u.Team], u.Def.teamAtkAuraPct);
                teamDefAura[u.Team] += u.Def.teamDefAuraFlat;
            }

            // Snapshot count to safely allow mid-tick spawns/deaths
            int unitCount = _units.Count;
            for (int idx = 0; idx < unitCount; idx++)
            {
                var u = _units[idx];
                if (u.Dead) continue;

                // Orphan cleanup for support wards (#18, #920 化灵壁, #23) + 8化物 radius-1 arts ring
                if (u.IsSupportObject)
                {
                    if (u.Def.id == 920 && _huawuAuraDps[u.Team] > 0f)
                    {
                        u.HuawuAuraTimer -= dt;
                        if (u.HuawuAuraTimer <= 0f)
                        {
                            u.HuawuAuraTimer = 0.5f;
                            float pulseDmg = _huawuAuraDps[u.Team] * 0.5f;
                            foreach (var enemy in GetLivingCombatUnits(1 - u.Team))
                            {
                                if (Dist(u, enemy) <= 1.0f + enemy.HitRadius)
                                {
                                    ApplyDamage(u, enemy, pulseDmg, "arts", sourceless: false, ignoreMirror: true);
                                }
                            }
                            if (_vfx != null)
                            {
                                _vfx.SpawnImpactRing(WorldPos(u), new Color(0.64f, 0.92f, 0.24f, 0.85f), 2.0f, 0.45f);
                            }
                        }
                    }
                    if (u.Actor != null) u.Actor.SyncVisualState(u.Hp, u.MaxHp, 0f, true, false, false, false, false);
                    continue;
                }

                // 8整合: 0-HP undying timer countdown
                if (u.UndyingTimer > 0f)
                {
                    u.UndyingTimer -= dt;
                    u.Hp = 1f;
                    if (u.UndyingTimer <= 0f)
                    {
                        HandleUnitDeath(u, null);
                        continue;
                    }
                }

                // Ember revive form (#41 深池逐火精锐护卫)
                if (u.IsEmberForm)
                {
                    u.EmberTimer -= dt;
                    if (u.EmberTimer <= 0f)
                    {
                        u.IsEmberForm = false;
                        u.IsHitCount = false;
                        u.MaxHp = Mathf.Max(1f, Mathf.Round(u.Def.hp * u.StarMult.Hp));
                        u.Hp = u.MaxHp;
                        u.CanNormalAttack = true;
                        if (u.Actor != null) u.Actor.PlaySkill();
                        if (_vfx != null) _vfx.PlaySkillVfx("ember_revive", WorldPos(u), WorldPos(u), 1.4f, new Color(0.86f, 0.42f, 1.0f), 0.55f);
                        // #41 深池逐火精锐护卫: completing ember revive grants +2*s 深池
                        if (CanTeamStack(u.Team) && u.Def.id == 41)
                            AddUnitTraitStack(u, "深池", StrongholdUnitTraitCatalog.ScaleValue(2, u.Star), 0);
                    }
                    if (u.Actor != null) u.Actor.SyncVisualState(u.Hp, u.MaxHp, 0f, u.IsHitCount, false, false, false, false);
                    continue;
                }

                // Boss Phase 2 reviving transition (#56 内卫 / #8 / #9 / #15 / #42 / etc.)
                if (u.Reviving)
                {
                    float prevRevive = u.ReviveTimer;
                    u.ReviveTimer -= dt;
                    if (u.Def.id == 8 && _vfx != null && Mathf.FloorToInt(prevRevive * 1.1f) != Mathf.FloorToInt(u.ReviveTimer * 1.1f))
                    {
                        _vfx.SpawnPatriotAuraPulse(WorldPos(u));
                    }
                    if (u.ReviveTimer <= 0f)
                    {
                        u.Reviving = false;
                        u.InvulnTimer = 0f;
                        u.Phase2 = true;
                        if (u.Actor != null) u.Actor.SwitchToPhase2Animations();
                        u.MaxHp = Mathf.Max(1f, Mathf.Round(u.MaxHp * (u.Def.id == 9 ? 1f : 1f)));
                        u.Hp = u.MaxHp;
                        if (u.Def.id == 9) u.Atk = Mathf.Round(u.Atk * 1.5f);
                        if (u.Def.id == 56) u.NextDominionHpRatio = 0.75f;
                        if (u.Def.id == 8) { u.SkillTimer2 = 4.5f; u.SkillTimer3 = 1.25f; }
                        // #50 最后的蒸汽骑士 Phase 2: cannon dmg +25% & extra volley + refresh shield
                        if (u.Def.id == 50)
                        {
                            _cannonDmg[u.Team] *= 1.25f;
                            u.ShieldHp = u.MaxShieldHp;
                            var ens = GetLivingCombatUnits(1 - u.Team);
                            if (ens.Count > 0) SpawnVictoriaCannonStrike(u.Team, ens[0].X, ens[0].Y);
                        }
                        // #63 克丽斯腾 Phase 2【热寂】: global arts blast + refresh 3 Star Rings
                        if (u.Def.id == 63)
                        {
                            u.StarRings = 3;
                            foreach (var e in GetLivingCombatUnits(1 - u.Team))
                                ApplyDamage(u, e, u.Atk * 1.5f * u.StarMult.SkillMult, "arts");
                            NotifyAllySkillCast(u);
                        }
                        string reviveVfxKey = u.Def.id == 8 ? "patriot_phase2"
                            : (u.Def.id == 56 ? "pursuer_phase2"
                            : (u.Def.id == 43 ? "eblana_phase2"
                            : (u.Def.id == 9 ? "frostnova_phase2"
                            : (u.Def.id == 50 ? "steam_knight_phase2"
                            : (u.Def.id == 59 ? "blacksnake_phase2"
                            : (u.Def.id == 63 ? "kristen_heatdeath"
                            : (u.Def.id == 16 ? "manfred_phase2"
                            : (u.Def.id == 25 ? "chong_molt"
                            : (u.Def.id == 51 ? "harold_phase2"
                            : (u.Def.id == 61 ? "rosmontis_phase2" : "phase2_revive"))))))))));
                        if (_vfx != null) _vfx.PlaySkillVfx(reviveVfxKey, WorldPos(u), WorldPos(u), 2.2f, new Color(0.95f, 0.25f, 0.35f), 0.7f);
                    }
                    if (u.Actor != null) u.Actor.SyncVisualState(u.Hp, u.MaxHp, u.ShieldHp, false, false, false, true, u.InPoison);
                    continue;
                }

                // Update elemental cooldowns (8海嗣 accelerates neural CD recovery on enemies) & necrosis DoT
                float neuralCdRate = _seabornCdRecoveryMult[1 - u.Team];
                for (int e = 0; e < 4; e++)
                {
                    if (u.ElemCd[e] > 0f)
                    {
                        float rate = (e == 0) ? neuralCdRate : 1f;
                        u.ElemCd[e] = Mathf.Max(0f, u.ElemCd[e] - dt * rate);
                    }
                }
                if (u.NecrosisTimer > 0f)
                {
                    u.NecrosisTimer = Mathf.Max(0f, u.NecrosisTimer - dt);
                    ApplyDamage(null, u, u.NecrosisDps * dt, "elemental", sourceless: true, ignoreMirror: true, isBurst: true);
                    if (u.Dead) continue;
                }
                if (u.CannonDmgRedTimer > 0f)
                {
                    u.CannonDmgRedTimer = Mathf.Max(0f, u.CannonDmgRedTimer - dt);
                    if (u.CannonDmgRedTimer <= 0f) u.CannonDmgRedValue = 0f;
                }
                // 6控制: continuous arts DPS while controlled
                if (_controlDps[1 - u.Team] > 0f && (u.StunTimer > 0f || u.FrozenTimer > 0f || u.ShackledByUid > 0))
                {
                    ApplyDamage(null, u, _controlDps[1 - u.Team] * dt, "arts", sourceless: true, ignoreMirror: true, isBurst: true);
                    if (u.Dead) continue;
                }
                // 6特异: team-wide % maxHP regen per second
                if (_teamRegenPct[u.Team] > 0f && !u.IsHitCount && u.Hp < u.MaxHp && u.UndyingTimer <= 0f)
                {
                    float sRegen = u.MaxHp * _teamRegenPct[u.Team] * Mathf.Max(0f, 1f - u.HealReduction) * dt;
                    u.Hp = Mathf.Min(u.MaxHp, u.Hp + sRegen);
                }

                // Decay status timers
                if (u.InvulnTimer > 0f) u.InvulnTimer = Mathf.Max(0f, u.InvulnTimer - dt);
                if (u.ResShredTimer > 0f) { u.ResShredTimer -= dt; if (u.ResShredTimer <= 0f) u.ResShred = 0f; }
                if (u.DefShredTimer > 0f) { u.DefShredTimer -= dt; if (u.DefShredTimer <= 0f) u.DefShredRatio = 0f; }
                if (u.HealReductionTimer > 0f) { u.HealReductionTimer -= dt; if (u.HealReductionTimer <= 0f) u.HealReduction = 0f; }
                if (u.StunTimer > 0f) u.StunTimer = Mathf.Max(0f, u.StunTimer - dt);
                if (u.FrozenTimer > 0f) u.FrozenTimer = Mathf.Max(0f, u.FrozenTimer - dt);
                if (u.ColdTimer > 0f) { u.ColdTimer -= dt; if (u.ColdTimer <= 0f) u.ColdStacks = 0; }
                if (u.ParalysisTimer > 0f) u.ParalysisTimer = Mathf.Max(0f, u.ParalysisTimer - dt);
                if (u.BoostActiveTimer > 0f) u.BoostActiveTimer = Mathf.Max(0f, u.BoostActiveTimer - dt);
                if (u.InspireBuffTimer > 0f) u.InspireBuffTimer = Mathf.Max(0f, u.InspireBuffTimer - dt);
                if (u.ShieldRegenTimer > 0f)
                {
                    u.ShieldRegenTimer -= dt;
                    if (u.ShieldRegenTimer <= 0f && u.MaxShieldHp > 0f) u.ShieldHp = u.MaxShieldHp;
                }

                // Regen (#1, #5 team regen aura)
                if (u.Def.regenPerSec > 0f && !u.IsHitCount && u.Hp < u.MaxHp)
                {
                    float r = u.Def.regenPerSec * u.StarMult.Heal * teamRegenMult[u.Team] * Mathf.Max(0f, 1f - u.HealReduction) * dt;
                    u.Hp = Mathf.Min(u.MaxHp, u.Hp + r);
                }

                // Dormant awaken (#29 富营养的收割者 / #14)
                if (!u.Awakened && u.DormantTimer > 0f)
                {
                    u.DormantTimer -= dt;
                    if (u.DormantTimer <= 0f) u.Awakened = true;
                }
                if (u.Awakened && u.Def.awakenedAuraNeuralPerSec > 0f)
                {
                    u.Hp = Mathf.Max(1f, u.Hp - u.MaxHp * 0.015f * dt);
                    float auraR = u.Def.awakenedAuraRadius * u.StarMult.RadiusMult;
                    u.SkillTimer3 -= dt;
                    if (u.SkillTimer3 <= 0f)
                    {
                        u.SkillTimer3 = 0.85f;
                        if (_vfx != null) _vfx.PlaySkillVfx("reaper_neural_aura", WorldPos(u), WorldPos(u), auraR, new Color(0.34f, 0.94f, 0.92f), 0.65f);
                    }
                    foreach (var enemy in GetLivingCombatUnits(1 - u.Team))
                    {
                        if (Dist(u, enemy) <= auraR)
                        {
                            ApplyElemental(u, enemy, "neural", u.Def.awakenedAuraNeuralPerSec * dt, u.Team);
                        }
                    }
                }

                // Periodic armor stack (#46)
                if (u.Def.stackArmorInterval > 0f && u.ArmorStacks < u.Def.stackArmorMax)
                {
                    u.ArmorStackTimer -= dt;
                    if (u.ArmorStackTimer <= 0f)
                    {
                        u.ArmorStackTimer = u.Def.stackArmorInterval;
                        u.ArmorStacks++;
                        u.Armor += u.Def.stackDefBonus * u.StarMult.Def;
                        u.Res += u.Def.stackResBonus;
                        if (_vfx != null && u.Def.id == 46)
                            _vfx.PlaySkillVfx("visitor_shield_stack", WorldPos(u), WorldPos(u), 0.85f, new Color(0.62f, 0.92f, 1.0f), 0.40f);
                    }
                }

                // Partner link check (#39 / #40 深池伙友)
                u.PartnerLinked = false;
                if (u.Def.partnerId > 0)
                {
                    foreach (var ally in GetLivingCombatUnits(u.Team))
                    {
                        if (ally.Def.id == u.Def.partnerId && Dist(u, ally) <= u.Def.partnerRange)
                        {
                            u.PartnerLinked = true;
                            break;
                        }
                    }
                }

                // Calculate Dominion / partner / poison slow & speed
                float slowMult = 1f;
                foreach (var z in _zones)
                {
                    if ((z.Type == "dominion" || z.Type == "bloodmist") && z.Team != u.Team && z.Slow > 0f && Hypot(u.X - z.X, u.Y - z.Y) <= z.Radius)
                    {
                        slowMult = Mathf.Min(slowMult, 1f - z.Slow);
                    }
                }
                if (u.ColdStacks > 0) slowMult *= 0.7f;

                // Stunned/Frozen units skip actions
                if (u.StunTimer > 0f || u.FrozenTimer > 0f || u.ShackledByUid > 0)
                {
                    if (u.Actor != null) u.Actor.SyncVisualState(u.Hp, u.MaxHp, u.ShieldHp, u.IsHitCount, u.Stealthed, u.FrozenTimer > 0f, u.StunTimer > 0f, u.InPoison);
                    continue;
                }

                // Periodic Skills (C4, Summons, Heals, Bombs, etc.)
                StepUnitSkills(u, dt);
                if (u.Dead) continue;

                // #62 鸭爵: random rapid roaming, allies entering radius 1.0 grant +1*s 投资人 (cap 16*s)
                if (u.Def.id == 62)
                {
                    u.DuckWaypointTimer -= dt;
                    float wdx = u.DuckWaypoint.x - u.X;
                    float wdy = u.DuckWaypoint.y - u.Y;
                    float wd = Mathf.Sqrt(wdx * wdx + wdy * wdy);
                    if (u.DuckWaypointTimer <= 0f || wd < 0.35f)
                    {
                        u.DuckWaypoint = new Vector2(UnityEngine.Random.Range(1.5f, 14.5f), UnityEngine.Random.Range(1.0f, 9.0f));
                        u.DuckWaypointTimer = 1.15f;
                        wdx = u.DuckWaypoint.x - u.X;
                        wdy = u.DuckWaypoint.y - u.Y;
                        wd = Mathf.Max(0.01f, Mathf.Sqrt(wdx * wdx + wdy * wdy));
                    }
                    float stepD = Mathf.Min(wd, u.MoveSpeed * dt);
                    u.X = Mathf.Clamp(u.X + (wdx / wd) * stepD, 0.6f, ArknightsArenaBuilder.ArenaWidth - 0.6f);
                    u.Y = Mathf.Clamp(u.Y + (wdy / wd) * stepD, 0.6f, ArknightsArenaBuilder.ArenaHeight - 0.6f);
                    if (u.Actor != null)
                    {
                        u.Actor.SetFacing(wdx >= 0f);
                        u.Actor.ArenaX = u.X;
                        u.Actor.ArenaY = u.Y;
                        u.Actor.SyncTransform();
                        u.Actor.PlayMove(Mathf.Clamp(u.MoveSpeed / 0.85f, 1.15f, 1.80f));
                        u.Actor.SyncVisualState(u.Hp, u.MaxHp, u.ShieldHp, u.IsHitCount, u.Stealthed, u.FrozenTimer > 0f, u.StunTimer > 0f, u.InPoison);
                    }
                    if (CanTeamStack(u.Team))
                    {
                        int s = StrongholdUnitTraitCatalog.ScaleValue(1, u.Star);
                        foreach (var al in _units)
                        {
                            if (al == u || al.Dead || al.Team != u.Team || al.IsSupportObject) continue;
                            float ad = Dist(u, al);
                            if (ad <= 1.0f)
                            {
                                if (u.DuckInsideAllies.Add(al.Uid))
                                {
                                    AddUnitTraitStack(u, "投资人", 1 * s, 16 * s, "duck_enter");
                                    if (_vfx != null) _vfx.PlaySkillVfx("duck_bump", WorldPos(u), WorldPos(al), 0.85f, new Color(1.0f, 0.86f, 0.30f), 0.45f);
                                }
                            }
                            else if (ad > 1.25f)
                            {
                                u.DuckInsideAllies.Remove(al.Uid);
                            }
                        }
                    }
                    continue;
                }

                // Target selection & movement / attack (overflow ASPD above 5.0x converts to ATK: 1% -> +0.8%)
                if (u.IntervAspdBuffTimer > 0f)
                {
                    u.IntervAspdBuffTimer = Mathf.Max(0f, u.IntervAspdBuffTimer - dt);
                    if (u.IntervAspdBuffTimer <= 0f) u.IntervAspdBuffBonus = 0f;
                }
                float rawAspd = (1f + u.BaseAtkSpeedBonus + u.IntervAspdBuffBonus
                    + (u.PartnerLinked ? u.Def.partnerAtkSpeedBonus : 0f)
                    + (u.OnNetherseaBrand ? _seabornBrandAspd[u.Team] : 0f)
                    + (u.BoostActiveTimer > 0f ? 1f : 0f)
                    + (u.InPoison ? PoisonAspdBonus : 0f)) * slowMult;
                float aspdMult = Mathf.Clamp(rawAspd, 0.25f, 5.0f);
                u.OverflowAspdAtkMult = rawAspd > 5.0f ? (1f + (rawAspd - 5.0f) * 0.8f) : 1f;

                CombatUnit target = PickBestTarget(u);
                float dx = 0f, dy = 0f, dist = float.MaxValue;
                if (target != null)
                {
                    dx = target.X - u.X;
                    dy = target.Y - u.Y;
                    dist = Mathf.Max(0f, Mathf.Sqrt(dx * dx + dy * dy) - u.HitRadius - target.HitRadius);
                }

                // While blocked, prioritize a living blocker if primary target is missing or out of range
                if (u.Blocked && (target == null || (dist > u.Range && !u.BlockedPartners.Contains(target.Uid))))
                {
                    CombatUnit bestBlocker = null;
                    float bestBD = float.MaxValue;
                    foreach (int pUid in u.BlockedPartners)
                    {
                        var p = FindUnitByUid(pUid);
                        if (p == null || p.Dead) continue;
                        float bd = Dist(u, p);
                        if (bd < bestBD) { bestBD = bd; bestBlocker = p; }
                    }
                    if (bestBlocker != null)
                    {
                        target = bestBlocker;
                        dx = target.X - u.X;
                        dy = target.Y - u.Y;
                        dist = Mathf.Max(0f, Mathf.Sqrt(dx * dx + dy * dy) - u.HitRadius - target.HitRadius);
                    }
                }

                if (target == null)
                {
                    if (u.Actor != null) u.Actor.PlayIdle();
                    continue;
                }

                if (u.Actor != null) u.Actor.SetFacing(dx >= 0f);

                bool isBlockedByTarget = u.Blocked && u.BlockedPartners.Contains(target.Uid);
                if (!u.Blocked && dist > u.Range && !u.Immovable && u.MoveSpeed > 0f)
                {
                    float speed = u.MoveSpeed * (u.Awakened ? u.Def.awakenedMoveSpeedMult : 1f) * slowMult;
                    float fullD = Mathf.Max(0.01f, Mathf.Sqrt(dx * dx + dy * dy));
                    float maxStep = Mathf.Max(0f, dist - u.Range * 0.96f);
                    if (CanParticipateInBlock(u) && CanParticipateInBlock(target))
                    {
                        float contactStop = GetBodyRadius(u) + GetBodyRadius(target) + 0.04f;
                        maxStep = Mathf.Min(maxStep, Mathf.Max(0f, fullD - contactStop));
                    }
                    float step = Mathf.Min(maxStep, speed * 1.05f * dt);
                    u.X = Mathf.Clamp(u.X + (dx / fullD) * step, 0.5f, ArknightsArenaBuilder.ArenaWidth - 0.5f);
                    u.Y = Mathf.Clamp(u.Y + (dy / fullD) * step, 0.5f, ArknightsArenaBuilder.ArenaHeight - 0.5f);
                    if (u.Actor != null)
                    {
                        u.Actor.ArenaX = u.X;
                        u.Actor.ArenaY = u.Y;
                        u.Actor.SyncTransform();
                        u.Actor.PlayMove(Mathf.Clamp(speed / 0.85f, 0.90f, 1.75f));
                    }
                }
                else if (dist <= u.Range || isBlockedByTarget)
                {
                    u.AttackTimer -= dt * aspdMult;
                    if (u.AttackTimer <= 0f && u.CanNormalAttack)
                    {
                        u.AttackTimer = u.AttackInterval;
                        PerformNormalAttack(u, target, aspdMult, teamAtkAura[u.Team]);
                    }
                    else if (u.Actor != null)
                    {
                        u.Actor.PlayIdle();
                    }
                }
                else if (u.Actor != null)
                {
                    u.Actor.PlayIdle();
                }

                if (u.Actor != null)
                {
                    u.Actor.SyncVisualState(u.Hp, u.MaxHp, u.ShieldHp, u.IsHitCount, u.Stealthed, u.FrozenTimer > 0f, u.StunTimer > 0f, u.InPoison);
                    SyncActorElementalGauge(u);
                }
            }
        }

        private static void SyncActorElementalGauge(CombatUnit u)
        {
            if (u.Actor == null) return;
            int bestCdIdx = -1;
            float bestCdRatio = 0f;
            for (int e = 0; e < 4; e++)
            {
                if (u.ElemCd[e] <= 0f) continue;
                float baseCd = e == 2 ? 8f : (e == 3 ? 15f : 10f);
                float r = Mathf.Clamp01(u.ElemCd[e] / baseCd);
                if (r > bestCdRatio) { bestCdRatio = r; bestCdIdx = e; }
            }
            if (bestCdIdx >= 0)
            {
                u.Actor.SyncElementalGauge(bestCdIdx, bestCdRatio, true);
                return;
            }
            int bestBarIdx = -1;
            float bestBarRatio = 0f;
            for (int e = 0; e < 4; e++)
            {
                if (u.ElemBar[e] <= 0f) continue;
                float r = Mathf.Clamp01(u.ElemBar[e] / Mathf.Max(1f, u.ElemThreshold));
                if (r > bestBarRatio) { bestBarRatio = r; bestBarIdx = e; }
            }
            if (bestBarIdx >= 0)
                u.Actor.SyncElementalGauge(bestBarIdx, bestBarRatio, false);
            else
                u.Actor.SyncElementalGauge(-1, 0f, false);
        }

        private void StepUnitSeparation(float dt)
        {
            int count = _units.Count;
            float maxX = ArknightsArenaBuilder.ArenaWidth - 0.5f;
            float maxY = ArknightsArenaBuilder.ArenaHeight - 0.5f;
            float blend = Mathf.Min(1f, dt * 10f);

            for (int i = 0; i < count; i++)
            {
                var a = _units[i];
                if (a.Dead || a.IsSupportObject || a.IsUntargetableSupport || (a.Def != null && a.Def.id == 62)) continue;

                for (int j = i + 1; j < count; j++)
                {
                    var b = _units[j];
                    if (b.Dead || b.IsSupportObject || b.IsUntargetableSupport || (b.Def != null && b.Def.id == 62)) continue;
                    // Opposing units halt via mutual blocking rather than pushing each other
                    if (a.Team != b.Team) continue;
                    if (a.Flying != b.Flying) continue;
                    bool aFixed = a.Immovable || a.Blocked;
                    bool bFixed = b.Immovable || b.Blocked;
                    if (aFixed && bFixed) continue;

                    float ra = a.HitRadius > 0.1f ? a.HitRadius : 0.42f;
                    float rb = b.HitRadius > 0.1f ? b.HitRadius : 0.42f;
                    float minDist = ra + rb;

                    float dx = b.X - a.X;
                    float dy = b.Y - a.Y;
                    float dSq = dx * dx + dy * dy;
                    if (dSq >= minDist * minDist) continue;

                    float d = Mathf.Sqrt(dSq);
                    float nx, ny;
                    if (d < 0.001f)
                    {
                        float ang = ((a.Uid * 37 + b.Uid * 17) % 360) * Mathf.Deg2Rad;
                        nx = Mathf.Cos(ang);
                        ny = Mathf.Sin(ang);
                    }
                    else
                    {
                        nx = dx / d;
                        ny = dy / d;
                    }

                    float push = (minDist - d) * blend;
                    if (!aFixed && !bFixed)
                    {
                        a.X = Mathf.Clamp(a.X - nx * push * 0.5f, 0.5f, maxX);
                        a.Y = Mathf.Clamp(a.Y - ny * push * 0.5f, 0.5f, maxY);
                        b.X = Mathf.Clamp(b.X + nx * push * 0.5f, 0.5f, maxX);
                        b.Y = Mathf.Clamp(b.Y + ny * push * 0.5f, 0.5f, maxY);
                    }
                    else if (!aFixed)
                    {
                        a.X = Mathf.Clamp(a.X - nx * push, 0.5f, maxX);
                        a.Y = Mathf.Clamp(a.Y - ny * push, 0.5f, maxY);
                    }
                    else
                    {
                        b.X = Mathf.Clamp(b.X + nx * push, 0.5f, maxX);
                        b.Y = Mathf.Clamp(b.Y + ny * push, 0.5f, maxY);
                    }

                    if (a.Actor != null)
                    {
                        a.Actor.ArenaX = a.X;
                        a.Actor.ArenaY = a.Y;
                        a.Actor.SyncTransform();
                    }
                    if (b.Actor != null)
                    {
                        b.Actor.ArenaX = b.X;
                        b.Actor.ArenaY = b.Y;
                        b.Actor.SyncTransform();
                    }
                }
            }
        }

        private void StepUnitSkills(CombatUnit u, float dt)
        {
            // #19 废食 periodic summon 无畏 (919)
            if (u.Def.summonSkillCd > 0f)
            {
                u.SkillTimer -= dt;
                if (u.SkillTimer <= 0f)
                {
                    u.SkillTimer = Mathf.Max(0.5f, u.Def.summonSkillCd * u.StarMult.CdMult);
                    SpawnSummonForUnit(u, 919, "无畏", u.Def.summonHits, u.Def.summonAtk, true, 1.45f, 0.85f);
                    if (_vfx != null) _vfx.PlaySkillVfx("feishi_summon", WorldPos(u), WorldPos(u), 1.35f, new Color(0.90f, 0.90f, 1.0f), 0.50f);
                }
            }

            // #22 招财 coin recharge cooldown
            if (u.Def.coinRegenCd > 0f && !u.HasCoin)
            {
                u.CoinTimer -= dt;
                if (u.CoinTimer <= 0f) u.HasCoin = true;
            }

            // #23 清明 stealth aura pulse (stealthAuraCd)
            if (u.Def.stealthAuraCd > 0f)
            {
                u.SkillTimer -= dt;
                if (u.SkillTimer <= 0f)
                {
                    u.SkillTimer = Mathf.Max(5.0f, u.Def.stealthAuraCd * u.StarMult.CdMult);
                    float r = u.Def.stealthAuraRadius * u.StarMult.RadiusMult;
                    if (_vfx != null) _vfx.PlaySkillVfx("qingming_stealth", WorldPos(u), WorldPos(u), r, new Color(0.86f, 0.80f, 0.56f), 0.50f);
                    if (u.Actor != null) u.Actor.PlaySkill();
                    NotifySkillCast(u);
                }
            }

            // #33 首言者 5-shot Corrosive Vacuole (侵蚀液泡)
            if (u.Def.vacuoleCd > 0f)
            {
                u.SkillTimer -= dt;
                if (u.SkillTimer <= 0f)
                {
                    u.SkillTimer = Mathf.Max(6.0f, u.Def.vacuoleCd * u.StarMult.CdMult);
                    var ens = GetLivingCombatUnits(1 - u.Team);
                    if (ens.Count > 0)
                    {
                        u.InvulnTimer = Mathf.Max(u.InvulnTimer, 2.0f);
                        if (_vfx != null) _vfx.PlaySkillVfx("vacuole_cast", WorldPos(u), WorldPos(u), 1.4f, new Color(0.45f, 0.25f, 0.85f), 0.6f);
                        if (u.Actor != null) u.Actor.PlaySkill();
                        float dmg = u.Atk * 0.95f * u.StarMult.SkillMult;
                        for (int shot = 0; shot < 5; shot++)
                        {
                            var tgt = ens[shot % ens.Count];
                            if (_vfx != null)
                            {
                                var capTgt = tgt;
                                _vfx.SpawnVacuoleOrb(
                                    WorldPos(u) + Vector3.up * 0.72f,
                                    WorldPos(tgt) + Vector3.up * 0.48f,
                                    () =>
                                    {
                                        if (!capTgt.Dead)
                                        {
                                            ApplyDamage(u, capTgt, dmg, "arts");
                                            if (!capTgt.Dead) ApplyElemental(u, capTgt, "neural", 220f, u.Team);
                                        }
                                    });
                            }
                            else
                            {
                                ApplyDamage(u, tgt, dmg, "arts");
                                if (!tgt.Dead) ApplyElemental(u, tgt, "neural", 220f, u.Team);
                            }
                        }
                        NotifySkillCast(u);
                    }
                }
            }

            // #58 狂躁异质裂兽 3-target ground-eruption AoE
            if (u.Def.id == 58)
            {
                u.SkillTimer -= dt;
                if (u.SkillTimer <= 0f)
                {
                    u.SkillTimer = Mathf.Max(5.0f, 12.0f * u.StarMult.CdMult);
                    var ens = GetLivingCombatUnits(1 - u.Team);
                    int cnt = Mathf.Min(3, ens.Count);
                    if (cnt > 0)
                    {
                        float dmg = u.Atk * 1.35f * u.StarMult.SkillMult;
                        for (int i = 0; i < cnt; i++)
                        {
                            var tgt = ens[i];
                            ApplyDamage(u, tgt, dmg, "physical");
                            if (_vfx != null) _vfx.PlaySkillVfx("rabid_eruption", WorldPos(u), WorldPos(tgt), 1.35f, new Color(0.95f, 0.18f, 0.22f), 0.55f);
                        }
                        if (u.Actor != null) u.Actor.PlaySkill();
                        NotifySkillCast(u);
                    }
                }
            }

            // #6 浮士德 empowered purple shot cooldown
            if (u.Def.purpleShotCd > 0f && u.SkillTimer > 0f)
            {
                u.SkillTimer = Mathf.Max(0f, u.SkillTimer - dt);
            }

            // #8 爱国者 Phase 2 Spear Throw (投矛) & dark crimson aura pulse
            if (u.Def.id == 8 && u.Phase2)
            {
                u.SkillTimer2 -= dt;
                if (u.SkillTimer2 <= 0f)
                {
                    u.SkillTimer2 = Mathf.Max(4.0f, 8.5f * u.StarMult.CdMult);
                    var ens = GetLivingCombatUnits(1 - u.Team);
                    if (ens.Count > 0)
                    {
                        ens.Sort((a, b) =>
                        {
                            int ra = a.Range > 1.8f ? 0 : 1;
                            int rb = b.Range > 1.8f ? 0 : 1;
                            int cmp = ra.CompareTo(rb);
                            return cmp != 0 ? cmp : Dist(u, b).CompareTo(Dist(u, a));
                        });
                        var tgt = ens[0];
                        float spearDmg = u.Atk * 1.85f * u.StarMult.SkillMult;
                        if (u.Actor != null) u.Actor.PlaySkill();
                        if (_vfx != null)
                        {
                            var capTgt = tgt;
                            _vfx.SpawnPatriotSpearThrowVfx(
                                WorldPos(u) + Vector3.up * 0.65f,
                                WorldPos(tgt) + Vector3.up * 0.50f,
                                () => { if (!capTgt.Dead) ApplyDamage(u, capTgt, spearDmg, "physical"); });
                        }
                        else
                        {
                            ApplyDamage(u, tgt, spearDmg, "physical");
                        }
                        NotifySkillCast(u);
                    }
                }
                u.SkillTimer3 -= dt;
                if (u.SkillTimer3 <= 0f)
                {
                    u.SkillTimer3 = 1.25f;
                    if (_vfx != null) _vfx.SpawnPatriotAuraPulse(WorldPos(u));
                    foreach (var e in GetLivingCombatUnits(1 - u.Team))
                    {
                        if (Dist(u, e) <= 2.2f)
                            ApplyDamage(u, e, u.Atk * 0.22f, "true");
                    }
                }
            }

            // #15 杜卡雷 血珀 (amberCd) & 血雾 (bloodMistCd)
            if (u.Def.amberCd > 0f)
            {
                u.SkillTimer -= dt;
                if (u.SkillTimer <= 0f)
                {
                    u.SkillTimer = Mathf.Max(4.0f, u.Def.amberCd * u.StarMult.CdMult);
                    var ens = GetLivingCombatUnits(1 - u.Team);
                    var tgt = ens.Count > 0 ? ens[0] : u;
                    SpawnSummonForUnit(u, 9151, "血珀", 3f, 0f, true, 99f, 0.5f);
                    if (_vfx != null) _vfx.PlaySkillVfx("duqarael_amber", WorldPos(u), WorldPos(tgt), 1.3f, new Color(0.88f, 0.08f, 0.16f), 0.65f);
                    if (u.Actor != null) u.Actor.PlaySkill();
                    NotifySkillCast(u);
                }
            }
            if (u.Def.bloodMistCd > 0f)
            {
                u.SkillTimer2 -= dt;
                if (u.SkillTimer2 <= 0f)
                {
                    u.SkillTimer2 = Mathf.Max(6.0f, u.Def.bloodMistCd * u.StarMult.CdMult);
                    var ens = GetLivingCombatUnits(1 - u.Team);
                    if (ens.Count > 0)
                    {
                        ens.Sort((a, b) => Dist(u, a).CompareTo(Dist(u, b)));
                        var tgt = ens[0];
                        float r = 2.6f * u.StarMult.RadiusMult;
                        SpawnZone("bloodmist", u.Team, tgt.X, tgt.Y, r, 12f, 0f, 0.35f);
                        foreach (var e in ens)
                        {
                            if (Dist(tgt, e) <= r)
                                ApplyDamage(u, e, u.Atk * 1.15f * u.StarMult.SkillMult, "arts");
                        }
                        if (!u.IsHitCount)
                            u.Hp = Mathf.Min(u.MaxHp, u.Hp + u.MaxHp * 0.08f * Mathf.Max(0f, 1f - u.HealReduction));
                        if (_vfx != null) _vfx.PlaySkillVfx("duqarael_bloodmist", WorldPos(u), WorldPos(tgt), r, new Color(0.82f, 0.08f, 0.16f), 0.65f);
                        if (u.Actor != null) u.Actor.PlaySkill();
                        NotifySkillCast(u);
                    }
                }
            }

            // #5 梅菲斯特 team multi-heal
            if (u.Def.healSkillTargets > 0 && u.Def.healSkillAmount > 0f)
            {
                u.SkillTimer -= dt;
                if (u.SkillTimer <= 0f)
                {
                    u.SkillTimer = u.AttackInterval;
                    var allies = GetLivingCombatUnits(u.Team);
                    allies.Sort((a, b) => (a.Hp / a.MaxHp).CompareTo(b.Hp / b.MaxHp));
                    int cnt = Mathf.Min(u.Def.healSkillTargets, allies.Count);
                    float amt = u.Def.healSkillAmount * u.StarMult.Heal;
                    for (int i = 0; i < cnt; i++)
                    {
                        var al = allies[i];
                        if (al.IsHitCount) continue;
                        float eff = amt * Mathf.Max(0f, 1f - al.HealReduction);
                        al.Hp = Mathf.Min(al.MaxHp, al.Hp + eff);
                        if (_vfx != null) _vfx.PlaySkillVfx("mephisto_heal", WorldPos(u), WorldPos(al), 0.7f, new Color(0.32f, 0.95f, 0.52f), 0.35f);
                    }
                    // #5 梅菲斯特: each heal triggers active traits +2*s (cap 6*s)
                    if (CanTeamStack(u.Team) && u.Def.id == 5 && cnt > 0)
                    {
                        int s = StrongholdUnitTraitCatalog.ScaleValue(1, u.Star);
                        AddUnitActiveTraitsStack(u, 2 * s, 6 * s, "mephisto_heal");
                    }
                    NotifyAllySkillCast(u);
                }
            }

            // #13 萨卡兹术师: periodic shackle stun (drives stunned-target hit Kazdel trait)
            if (u.Def.id == 13 && u.Def.shackleMaxDuration > 0f)
            {
                u.SkillTimer -= dt;
                if (u.SkillTimer <= 0f)
                {
                    u.SkillTimer = Mathf.Max(5.0f, 10.0f * u.StarMult.CdMult);
                    var ens = GetLivingCombatUnits(1 - u.Team);
                    if (ens.Count > 0)
                    {
                        ens.Sort((a, b) => Dist(u, a).CompareTo(Dist(u, b)));
                        var tgt = ens[0];
                        ApplyControlStun(tgt, u.Def.shackleMaxDuration, isFreeze: false, source: u);
                        if (_vfx != null) _vfx.PlaySkillVfx("sarkaz_shackle", WorldPos(u), WorldPos(tgt), 1.0f, new Color(0.92f, 0.14f, 0.28f), 0.70f);
                        NotifyAllySkillCast(u);
                    }
                }
            }

            // #24 自在: periodic 破桎 shield refresh
            if (u.Def.id == 24 && u.Def.barrierShieldP1 > 0f)
            {
                u.SkillTimer2 -= dt;
                if (u.SkillTimer2 <= 0f)
                {
                    u.SkillTimer2 = Mathf.Max(8.0f, 12.0f * u.StarMult.CdMult);
                    u.MaxShieldHp = Mathf.Round(u.Def.barrierShieldP1 * u.StarMult.Shield);
                    u.ShieldHp = u.MaxShieldHp;
                    if (_vfx != null) _vfx.PlaySkillVfx("zizai_barrier", WorldPos(u), WorldPos(u), 1.4f, new Color(0.32f, 0.88f, 1.0f), 0.55f);
                    NotifyAllySkillCast(u);
                }
            }

            // #24 自在 纬地经天 cross blast
            if (u.Def.crossBlastCd > 0f)
            {
                u.SkillTimer -= dt;
                if (u.SkillTimer <= 0f)
                {
                    u.SkillTimer = Mathf.Max(6.0f, u.Def.crossBlastCd * u.StarMult.CdMult);
                    var ens = GetLivingCombatUnits(1 - u.Team);
                    if (ens.Count > 0)
                    {
                        ens.Sort((a, b) => Dist(u, a).CompareTo(Dist(u, b)));
                        var tgt = ens[0];
                        float dmg = u.Atk * 1.45f * u.StarMult.SkillMult;
                        foreach (var e in ens)
                        {
                            bool inCross = (Mathf.Abs(e.X - tgt.X) <= 1.2f && Mathf.Abs(e.Y - tgt.Y) <= 3.5f)
                                || (Mathf.Abs(e.Y - tgt.Y) <= 1.2f && Mathf.Abs(e.X - tgt.X) <= 3.5f);
                            if (inCross) ApplyDamage(u, e, dmg, "arts");
                        }
                        if (_vfx != null) _vfx.PlaySkillVfx("zizai_cross", WorldPos(u), WorldPos(tgt), 2.5f, new Color(0.96f, 0.18f, 0.22f), 0.55f);
                        if (u.Actor != null) u.Actor.PlaySkill();
                        NotifySkillCast(u);
                    }
                }
            }

            // #9 霜星 ice prison / tile-freeze burst
            if (u.Def.frostFreezeCd > 0f)
            {
                u.SkillTimer2 -= dt;
                if (u.SkillTimer2 <= 0f)
                {
                    u.SkillTimer2 = Mathf.Max(8.0f, u.Def.frostFreezeCd * u.StarMult.CdMult);
                    var ens = GetLivingCombatUnits(1 - u.Team);
                    if (ens.Count > 0)
                    {
                        ens.Sort((a, b) => b.Hp.CompareTo(a.Hp));
                        var tgt = ens[0];
                        ApplyDamage(u, tgt, u.Atk * u.Def.frostFreezeAtkMult * u.StarMult.SkillMult, "arts");
                        ApplyControlStun(tgt, 2.5f, isFreeze: true, source: u);
                        if (_vfx != null) _vfx.PlaySkillVfx("frostnova_freeze", WorldPos(u), WorldPos(tgt), 1.2f, new Color(0.45f, 0.92f, 1.0f), 0.70f);
                        if (u.Actor != null) u.Actor.PlaySkill();
                        NotifySkillCast(u);
                    }
                }
            }

            // #10 塔露拉 corona burst
            if (u.Def.coronaCd > 0f)
            {
                u.SkillTimer2 -= dt;
                if (u.SkillTimer2 <= 0f)
                {
                    u.SkillTimer2 = Mathf.Max(10.0f, u.Def.coronaCd * u.StarMult.CdMult);
                    var ens = GetLivingCombatUnits(1 - u.Team);
                    if (ens.Count > 0)
                    {
                        ens.Sort((a, b) => Dist(u, a).CompareTo(Dist(u, b)));
                        var tgt = ens[0];
                        float dmg = u.Atk * 1.25f * u.StarMult.SkillMult;
                        foreach (var e in ens)
                        {
                            if (Dist(tgt, e) <= 2.6f)
                            {
                                ApplyDamage(u, e, dmg, "arts");
                                if (!e.Dead) ApplyElemental(u, e, "burn", 350f, u.Team);
                            }
                        }
                        if (_vfx != null) _vfx.PlaySkillVfx("talulah_corona", WorldPos(u), WorldPos(tgt), 2.6f, new Color(1.0f, 0.62f, 0.16f), 0.60f);
                        if (u.Actor != null) u.Actor.PlaySkill();
                        NotifySkillCast(u);
                    }
                }
            }

            // #59 不死的黑蛇 ignition detonate
            if (u.Def.detonateCd > 0f)
            {
                u.SkillTimer2 -= dt;
                if (u.SkillTimer2 <= 0f)
                {
                    u.SkillTimer2 = Mathf.Max(10.0f, u.Def.detonateCd * u.StarMult.CdMult);
                    var ens = GetLivingCombatUnits(1 - u.Team);
                    if (ens.Count > 0)
                    {
                        ens.Sort((a, b) => Dist(u, a).CompareTo(Dist(u, b)));
                        var tgt = ens[0];
                        float dmg = u.Atk * 1.35f * u.StarMult.SkillMult;
                        foreach (var e in ens)
                        {
                            if (Dist(tgt, e) <= 2.6f) ApplyDamage(u, e, dmg, "true");
                        }
                        if (_vfx != null) _vfx.PlaySkillVfx("blacksnake_detonate", WorldPos(u), WorldPos(tgt), 2.6f, new Color(1.0f, 0.42f, 0.14f), 0.60f);
                        if (u.Actor != null) u.Actor.PlaySkill();
                        NotifySkillCast(u);
                    }
                }
            }

            // #35 玛丽图斯: periodic ally boost (buffed ally death triggers Maritus evolution trait)
            if (u.Def.id == 35)
            {
                u.SkillTimer -= dt;
                if (u.SkillTimer <= 0f)
                {
                    float cd = u.Def.boostCd > 0f ? u.Def.boostCd : 4.5f;
                    u.SkillTimer = Mathf.Max(3.0f, cd * u.StarMult.CdMult);
                    var allies = GetLivingCombatUnits(u.Team);
                    allies.Remove(u);
                    if (allies.Count > 0)
                    {
                        var pick = allies[UnityEngine.Random.Range(0, allies.Count)];
                        pick.BoostActiveTimer = 6.0f;
                        pick.MaritusBuffedByUid = u.Uid;
                        if (_vfx != null) _vfx.PlaySkillVfx("maritus_boost", WorldPos(u), WorldPos(pick), 1.0f, new Color(0.76f, 0.92f, 1.0f), 0.55f);
                        NotifyAllySkillCast(u);
                    }
                }
            }

            // #35 玛丽图斯 predator summon (predatorCd)
            if (u.Def.predatorCd > 0f)
            {
                u.SkillTimer2 -= dt;
                if (u.SkillTimer2 <= 0f)
                {
                    u.SkillTimer2 = Mathf.Max(8.0f, u.Def.predatorCd * u.StarMult.CdMult);
                    SpawnSummonForUnit(u, 935, "单核掠食者", 4500f, 420f, false, 1.6f, 0.85f);
                    if (_vfx != null) _vfx.PlaySkillVfx("maritus_predator", WorldPos(u), WorldPos(u), 1.2f, new Color(0.46f, 0.34f, 0.86f), 0.55f);
                    if (u.Actor != null) u.Actor.PlaySkill();
                    NotifySkillCast(u);
                }
            }

            // #51 哈洛德 Inspire buff + Phase 2 mortar barrage
            if (u.Def.inspireCd > 0f)
            {
                u.SkillTimer -= dt;
                if (u.SkillTimer <= 0f)
                {
                    u.SkillTimer = Mathf.Max(6.0f, u.Def.inspireCd * u.StarMult.CdMult);
                    var allies = GetLivingCombatUnits(u.Team);
                    foreach (var al in allies)
                    {
                        if (Dist(u, al) <= 3.5f) al.InspireBuffTimer = 6.0f;
                    }
                    if (_vfx != null) _vfx.PlaySkillVfx("harold_inspire", WorldPos(u), WorldPos(u), 2.2f, new Color(0.98f, 0.24f, 0.22f), 0.50f);
                    if (u.Phase2)
                    {
                        var ens = GetLivingCombatUnits(1 - u.Team);
                        int cnt = Mathf.Min(2, ens.Count);
                        for (int i = 0; i < cnt; i++)
                        {
                            _delayedStrikes.Add(new DelayedStrike
                            {
                                OwnerUid = u.Uid,
                                Team = u.Team,
                                X = ens[i].X,
                                Y = ens[i].Y,
                                Radius = 1.6f * u.StarMult.RadiusMult,
                                Timer = 1.0f,
                                Damage = u.Atk * 1.35f * u.StarMult.SkillMult,
                                DamageType = "arts",
                                VfxKey = "harold_barrage",
                                Color = new Color(1.0f, 0.78f, 0.26f),
                            });
                        }
                    }
                    if (u.Actor != null) u.Actor.PlaySkill();
                    NotifySkillCast(u);
                }
            }

            // #60 最后的圣愚 Dominion / Fear spread
            if (u.Def.foolDominionCd > 0f)
            {
                u.SkillTimer -= dt;
                if (u.SkillTimer <= 0f)
                {
                    u.SkillTimer = Mathf.Max(8.0f, u.Def.foolDominionCd * u.StarMult.CdMult);
                    var ens = GetLivingCombatUnits(1 - u.Team);
                    if (ens.Count > 0)
                    {
                        ens.Sort((a, b) => Dist(u, a).CompareTo(Dist(u, b)));
                        var tgt = ens[0];
                        float r = 2.8f * u.StarMult.RadiusMult;
                        SpawnZone("dominion", u.Team, tgt.X, tgt.Y, r, 14f, 0.25f, 0.5f);
                        foreach (var e in ens)
                        {
                            if (Dist(tgt, e) <= r)
                                ApplyDamage(u, e, u.Atk * 1.15f * u.StarMult.SkillMult, "arts");
                        }
                        if (_vfx != null) _vfx.PlaySkillVfx("fool_dominion", WorldPos(u), WorldPos(tgt), r, new Color(0.86f, 0.14f, 0.24f), 0.60f);
                        if (u.Actor != null) u.Actor.PlaySkill();
                        NotifySkillCast(u);
                    }
                }
            }

            // #50 最后的蒸汽骑士: periodic liftoff boosts cannon dmg +25%, refreshes shield & calls extra volley
            if (u.Def.id == 50)
            {
                u.SteamLiftTimer -= dt;
                if (u.SteamLiftTimer <= 0f)
                {
                    u.SteamLiftTimer = 10.0f;
                    _cannonDmg[u.Team] *= 1.25f;
                    u.ShieldHp = u.MaxShieldHp;
                    var ens = GetLivingCombatUnits(1 - u.Team);
                    if (ens.Count > 0) SpawnVictoriaCannonStrike(u.Team, ens[0].X, ens[0].Y);
                    if (_vfx != null) _vfx.PlaySkillVfx("steam_knight_liftoff", WorldPos(u), ens.Count > 0 ? WorldPos(ens[0]) : WorldPos(u), 2.2f, new Color(1.0f, 0.92f, 0.62f), 0.65f);
                    NotifyAllySkillCast(u);
                }
            }

            // #63 克丽斯腾: PRTS Star Ring pulse (AoE arts damage & slow)
            if (u.Def.id == 63 && u.StarRings > 0)
            {
                u.StarRingPulseTimer -= dt;
                if (u.StarRingPulseTimer <= 0f)
                {
                    u.StarRingPulseTimer = 2.6f;
                    foreach (var e in GetLivingCombatUnits(1 - u.Team))
                    {
                        if (Dist(u, e) <= 2.2f)
                        {
                            ApplyDamage(u, e, u.Atk * 0.65f * u.StarMult.SkillMult, "arts");
                            e.AuraSlow = Mathf.Max(e.AuraSlow, 0.25f);
                        }
                    }
                    if (_vfx != null) _vfx.PlaySkillVfx("kristen_starring", WorldPos(u), WorldPos(u), 2.2f, new Color(1.0f, 0.76f, 0.24f), 0.60f);
                    NotifyAllySkillCast(u);
                }
            }

            // #7 W lock-on C4 (必中!)
            if (u.Def.c4Cd > 0f)
            {
                u.SkillTimer -= dt;
                if (u.SkillTimer <= 0f)
                {
                    u.SkillTimer = Mathf.Max(0.5f, u.Def.c4Cd * u.StarMult.CdMult);
                    var enemies = GetLivingCombatUnits(1 - u.Team);
                    int cnt = Mathf.Min(u.Hp <= u.MaxHp * 0.5f ? u.Def.c4LowHpTargets : 1, enemies.Count);
                    for (int i = 0; i < cnt; i++)
                    {
                        var tgt = enemies[i];
                        float dmg = u.Atk * u.Def.c4AtkMult * u.StarMult.SkillMult;
                        _delayedStrikes.Add(new DelayedStrike
                        {
                            OwnerUid = u.Uid,
                            Team = u.Team,
                            X = tgt.X,
                            Y = tgt.Y,
                            Radius = u.Def.c4Radius * u.StarMult.RadiusMult,
                            Timer = u.Def.c4Delay,
                            Damage = dmg,
                            DamageType = "physical",
                            StunDuration = 1.2f,
                            CanHitAir = true,
                            VfxKey = "w_c4_blast",
                            Color = new Color(1f, 0.42f, 0.14f),
                        });
                        if (_vfx != null)
                        {
                            _vfx.SpawnLinkBeam(WorldPos(u) + Vector3.up * 0.45f, WorldPos(tgt) + Vector3.up * 0.45f, new Color(1f, 0.38f, 0.14f), 0.5f);
                            _vfx.SpawnImpactRing(WorldPos(tgt), new Color(1.0f, 0.34f, 0.14f, 0.92f), u.Def.c4Radius * u.StarMult.RadiusMult * 1.4f, 0.75f);
                        }
                    }
                    if (u.Actor != null) u.Actor.PlaySkill();
                    NotifySkillCast(u);
                }
            }

            // #56 内卫 坍缩恐惧 / #9 霜星 / #48 轰炸 / #34 盐风 / #10 塔露拉 / #17 末代蒸汽 / #24 / #61
            if (u.Def.collapseCd > 0f)
            {
                u.SkillTimer2 -= dt;
                if (u.SkillTimer2 <= 0f)
                {
                    u.SkillTimer2 = Mathf.Max(0.5f, u.Def.collapseCd * u.StarMult.CdMult);
                    float r = (u.Phase2 ? u.Def.collapseRadiusP2 : u.Def.collapseRadiusP1) * u.StarMult.RadiusMult;
                    foreach (var e in GetLivingCombatUnits(1 - u.Team))
                    {
                        if (Dist(u, e) <= r)
                        {
                            ApplyDamage(u, e, u.Atk * 1.4f * u.StarMult.SkillMult, "arts");
                            ApplyControlStun(e, 1.8f);
                        }
                    }
                    SpawnZone("dominion", u.Team, u.X, u.Y, r + 0.5f, 18f, u.Def.dominionDmgReduction, u.Def.dominionSlow > 0f ? u.Def.dominionSlow : 0.5f);
                    if (_vfx != null) _vfx.PlaySkillVfx("eblade_collapse", WorldPos(u), WorldPos(u), r, new Color(0.58f, 0.25f, 0.92f), 0.55f);
                    NotifySkillCast(u);
                }
            }

            if (u.Def.frostRingCd > 0f)
            {
                u.SkillTimer -= dt;
                if (u.SkillTimer <= 0f)
                {
                    u.SkillTimer = Mathf.Max(0.5f, u.Def.frostRingCd * u.StarMult.CdMult);
                    float r = u.Def.frostRingRadius * u.StarMult.RadiusMult;
                    int hitCount = 0;
                    foreach (var e in GetLivingCombatUnits(1 - u.Team))
                    {
                        if (Dist(u, e) <= r)
                        {
                            ApplyDamage(u, e, u.Atk * u.Def.frostRingAtkMult * u.StarMult.SkillMult, "arts");
                            ApplyCold(e, 5f);
                            hitCount++;
                        }
                    }
                    // #9 霜星: each enemy hit by ice ring adds +1*s 整合运动 & +1*s 术师 (each cap 8*s)
                    if (CanTeamStack(u.Team) && u.Def.id == 9 && hitCount > 0)
                    {
                        int s = StrongholdUnitTraitCatalog.ScaleValue(1, u.Star);
                        for (int h = 0; h < hitCount; h++)
                        {
                            AddUnitTraitStack(u, "整合运动", 1 * s, 8 * s, "fn_reunion");
                            AddUnitTraitStack(u, "术师", 1 * s, 8 * s, "fn_caster");
                        }
                    }
                    if (_vfx != null) _vfx.PlaySkillVfx("frostnova_ring", WorldPos(u), WorldPos(u), r, new Color(0.35f, 0.85f, 1f), 0.5f);
                    NotifySkillCast(u);
                }
            }

            if (u.Def.bombardCd > 0f)
            {
                u.SkillTimer -= dt;
                if (u.SkillTimer <= 0f)
                {
                    u.SkillTimer = Mathf.Max(0.5f, u.Def.bombardCd * u.StarMult.CdMult);
                    var enemies = GetLivingCombatUnits(1 - u.Team);
                    int cnt = Mathf.Min(u.Def.bombardCount, enemies.Count);
                    for (int i = 0; i < cnt; i++)
                    {
                        _delayedStrikes.Add(new DelayedStrike
                        {
                            OwnerUid = u.Uid,
                            Team = u.Team,
                            X = enemies[i].X,
                            Y = enemies[i].Y,
                            Radius = u.Def.bombardRadius * u.StarMult.RadiusMult,
                            Timer = 1.0f,
                            Damage = u.Def.bombardAtk * u.StarMult.Atk * u.StarMult.SkillMult,
                            DamageType = "arts",
                            VfxKey = "victoria_bombard",
                            Color = new Color(0.98f, 0.58f, 0.20f),
                        });
                        if (_vfx != null)
                        {
                            _vfx.SpawnImpactRing(
                                ArknightsArenaBuilder.ArenaToWorld(enemies[i].X, enemies[i].Y),
                                new Color(0.86f, 0.32f, 0.98f, 0.85f),
                                u.Def.bombardRadius * u.StarMult.RadiusMult * 1.4f,
                                0.95f);
                        }
                    }
                    // #48 城防自行炮: shorten Victoria cannon CD by 1.5s & +3*s 维多利亚 (cap 9*s)
                    if (u.Def.id == 48)
                    {
                        _cannonTimer[u.Team] = Mathf.Max(0.1f, _cannonTimer[u.Team] - 1.5f);
                        if (CanTeamStack(u.Team))
                        {
                            int s = StrongholdUnitTraitCatalog.ScaleValue(1, u.Star);
                            AddUnitTraitStack(u, "维多利亚", 3 * s, 9 * s, "self_cannon");
                        }
                    }
                    NotifySkillCast(u);
                }
            }

            // #36 伊祖米克 periodic offspring summon + AoE neural pulse
            if (u.Def.izumikSpawnCd > 0f)
            {
                u.SkillTimer -= dt;
                if (u.SkillTimer <= 0f)
                {
                    u.SkillTimer = Mathf.Max(8.0f, u.Def.izumikSpawnCd * u.StarMult.CdMult);
                    SpawnSummonForUnit(u, 936, "伊祖米克的子代", 3200f, 320f, false, 1.8f, 0.85f);
                    float dmg = u.Atk * 0.90f * u.StarMult.SkillMult;
                    foreach (var e in GetLivingCombatUnits(1 - u.Team))
                    {
                        if (Dist(u, e) <= 3.5f)
                        {
                            ApplyDamage(u, e, dmg, "arts");
                            if (!e.Dead) ApplyElemental(u, e, "neural", 180f, u.Team);
                        }
                    }
                    if (_vfx != null) _vfx.PlaySkillVfx("izumik_spawn", WorldPos(u), WorldPos(u), 2.8f, new Color(0.55f, 0.94f, 1.0f), 0.65f);
                    if (u.Actor != null) u.Actor.PlaySkill();
                    NotifySkillCast(u);
                }
            }

            if (u.Def.tideCd > 0f || u.Def.swordWaveCd > 0f || u.Def.burnBreathCd > 0f || u.Def.dominateCd > 0f || u.Def.projectionCd > 0f)
            {
                u.SkillTimer -= dt;
                if (u.SkillTimer <= 0f)
                {
                    float baseCd = Mathf.Max(3f, Mathf.Max(u.Def.tideCd, Mathf.Max(u.Def.swordWaveCd, Mathf.Max(u.Def.burnBreathCd, Mathf.Max(u.Def.dominateCd, u.Def.projectionCd)))));
                    u.SkillTimer = Mathf.Max(0.8f, baseCd * u.StarMult.CdMult);
                    var enemies = GetLivingCombatUnits(1 - u.Team);
                    if (enemies.Count > 0)
                    {
                        float r = 2.4f * u.StarMult.RadiusMult;
                        var center = enemies[0];
                        foreach (var e in enemies)
                        {
                            if (Dist(center, e) <= r)
                            {
                                float dmg = (u.Def.tideAtk > 0f ? u.Def.tideAtk * u.StarMult.Atk : u.Atk * 1.45f) * u.StarMult.SkillMult;
                                ApplyDamage(u, e, dmg, u.Def.damageType == "true" ? "true" : "arts");
                                if (u.Def.tideNeural > 0f) ApplyElemental(u, e, "neural", u.Def.tideNeural, u.Team);
                                if (u.Def.burnBreathCd > 0f) ApplyElemental(u, e, "burn", 350f, u.Team);
                            }
                        }
                        if (_vfx != null) _vfx.PlaySkillVfx($"boss_skill_{u.Def.id}", WorldPos(u), WorldPos(center), r, new Color(0.45f, 0.85f, 1f), 0.55f);
                        if (u.Actor != null) u.Actor.PlaySkill();
                    }
                }
            }

            // #26 岁相 远山惊雷: up to 3 ranged-priority targets, exact 5-tile cross (center + up/down/left/right)
            if (u.Def.thunderCd > 0f)
            {
                u.SkillTimer -= dt;
                if (u.SkillTimer <= 0f)
                {
                    u.SkillTimer = Mathf.Max(3.0f, u.Def.thunderCd * u.StarMult.CdMult);
                    var enemies = GetLivingCombatUnits(1 - u.Team);
                    if (enemies.Count > 0)
                    {
                        enemies.Sort((a, b) =>
                        {
                            int ra = a.Range > 1.8f ? 0 : 1;
                            int rb = b.Range > 1.8f ? 0 : 1;
                            int cmp = ra.CompareTo(rb);
                            return cmp != 0 ? cmp : Dist(u, a).CompareTo(Dist(u, b));
                        });
                        float tickDmg = u.Atk * 0.30f * u.StarMult.SkillMult;
                        int maxTargets = Mathf.Min(3, enemies.Count);
                        for (int i = 0; i < maxTargets; i++)
                        {
                            var tgt = enemies[i];
                            int tx = Mathf.Clamp(Mathf.FloorToInt(tgt.X), 0, Mathf.RoundToInt(ArknightsArenaBuilder.ArenaWidth) - 1);
                            int ty = Mathf.Clamp(Mathf.FloorToInt(tgt.Y), 0, Mathf.RoundToInt(ArknightsArenaBuilder.ArenaHeight) - 1);
                            ApplySuiCrossTileDamage(u, 1 - u.Team, tx, ty, tickDmg);
                            _suiCrossZones.Add(new SuiThunderCrossZone
                            {
                                OwnerUid = u.Uid,
                                Team = u.Team,
                                TileX = tx,
                                TileY = ty,
                                Remaining = 6.0f,
                                TickTimer = 1.5f,
                                TickDamage = tickDmg,
                            });
                            if (_vfx != null)
                            {
                                Vector3 tileWorld = ArknightsArenaBuilder.ArenaToWorld(tx + 0.5f, ty + 0.5f, 0f);
                                _vfx.PlaySkillVfx("boss_skill_26", WorldPos(u), tileWorld, 1.5f, new Color(1f, 0.88f, 0.36f), 0.75f);
                            }
                        }
                        if (u.Actor != null) u.Actor.PlaySkill();
                    }
                }
            }

            // #42 蔓德拉 石柱注目 (gazeCd)
            if (u.Def.gazeCd > 0f)
            {
                u.SkillTimer -= dt;
                if (u.SkillTimer <= 0f)
                {
                    u.SkillTimer = Mathf.Max(1.0f, u.Def.gazeCd * u.StarMult.CdMult);
                    var enemies = GetLivingCombatUnits(1 - u.Team);
                    if (enemies.Count > 0)
                    {
                        enemies.Sort((a, b) => Dist(u, a).CompareTo(Dist(u, b)));
                        var tgt = enemies[0];
                        float r = 1.8f * u.StarMult.RadiusMult;
                        foreach (var e in enemies)
                        {
                            if (Dist(tgt, e) <= r)
                            {
                                ApplyDamage(u, e, u.Atk * 1.45f * u.StarMult.SkillMult, "arts");
                                ApplyControlStun(e, 1.8f);
                            }
                        }
                        if (_vfx != null) _vfx.PlaySkillVfx("mandragora_gaze", WorldPos(u), WorldPos(tgt), r, new Color(1.0f, 0.84f, 0.26f), 0.65f);
                        if (u.Actor != null) u.Actor.PlaySkill();
                    }
                }
            }

            // #26 岁相 天坠 (skyFallCd): prioritize nearest melee target, 2 physical strikes + escalating arts DOT
            if (u.Def.skyFallCd > 0f)
            {
                u.SkillTimer2 -= dt;
                if (u.SkillTimer2 <= 0f)
                {
                    u.SkillTimer2 = Mathf.Max(2.0f, u.Def.skyFallCd * u.StarMult.CdMult);
                    var enemies = GetLivingCombatUnits(1 - u.Team);
                    if (enemies.Count > 0)
                    {
                        enemies.Sort((a, b) =>
                        {
                            int ma = a.Range <= 1.8f ? 0 : 1;
                            int mb = b.Range <= 1.8f ? 0 : 1;
                            int cmp = ma.CompareTo(mb);
                            return cmp != 0 ? cmp : Dist(u, a).CompareTo(Dist(u, b));
                        });
                        var tgt = enemies[0];
                        float physHit = u.Atk * 1.15f * u.StarMult.SkillMult;
                        ApplyDamage(u, tgt, physHit, "physical");
                        if (!tgt.Dead) ApplyDamage(u, tgt, physHit, "physical");
                        if (!tgt.Dead)
                        {
                            _suiSkyDots.Add(new SuiSkyFallDot
                            {
                                OwnerUid = u.Uid,
                                TargetUid = tgt.Uid,
                                Remaining = 6.0f,
                                TickTimer = 1.0f,
                                TicksDone = 0,
                                BaseAtk = u.Atk * u.StarMult.SkillMult,
                            });
                        }
                        if (_vfx != null) _vfx.PlaySkillVfx("sui_skyfall", WorldPos(u), WorldPos(tgt), 1.4f, new Color(1f, 0.80f, 0.28f), 0.55f);
                        if (u.Actor != null) u.Actor.PlaySkill();
                    }
                }
            }

            // #26 岁相 十方吐纳 (dragonBreathCd): 5-row corridor, frontmost unit per row takes 100% hybrid dmg, back units take 50%
            if (u.Def.dragonBreathCd > 0f)
            {
                u.SkillTimer3 -= dt;
                if (u.SkillTimer3 <= 0f)
                {
                    u.SkillTimer3 = Mathf.Max(4.0f, u.Def.dragonBreathCd * u.StarMult.CdMult);
                    var enemies = GetLivingCombatUnits(1 - u.Team);
                    if (enemies.Count > 0)
                    {
                        var rowClosest = new Dictionary<int, CombatUnit>();
                        var inRows = new List<CombatUnit>();
                        foreach (var e in enemies)
                        {
                            if (Mathf.Abs(e.Y - u.Y) > 2.5f) continue;
                            inRows.Add(e);
                            int row = Mathf.FloorToInt(e.Y);
                            if (!rowClosest.TryGetValue(row, out var prev) || Mathf.Abs(e.X - u.X) < Mathf.Abs(prev.X - u.X))
                            {
                                rowClosest[row] = e;
                            }
                        }
                        foreach (var e in inRows)
                        {
                            int row = Mathf.FloorToInt(e.Y);
                            bool isFront = rowClosest.TryGetValue(row, out var front) && front == e;
                            float ratio = isFront ? 0.80f : 0.40f;
                            float halfDmg = u.Atk * ratio * u.StarMult.SkillMult;
                            ApplyDamage(u, e, halfDmg, "physical");
                            if (!e.Dead) ApplyDamage(u, e, halfDmg, "arts");
                            if (!e.Dead) ApplyElemental(u, e, "burn", isFront ? 300f : 150f, u.Team);
                        }
                        enemies.Sort((a, b) => Dist(u, a).CompareTo(Dist(u, b)));
                        var center = inRows.Count > 0 ? inRows[0] : enemies[0];
                        if (_vfx != null) _vfx.PlaySkillVfx("sui_breath", WorldPos(u), WorldPos(center), 3.2f, new Color(1f, 0.78f, 0.22f), 0.75f);
                        if (u.Actor != null) u.Actor.PlaySkill();
                    }
                }
            }

            if (u.Def.tentacleCd > 0f)
            {
                u.SkillTimer2 -= dt;
                if (u.SkillTimer2 <= 0f)
                {
                    u.SkillTimer2 = Mathf.Max(2f, u.Def.tentacleCd * u.StarMult.CdMult);
                    SpawnSummonForUnit(u, 936, "溟痕触手", u.Def.tentacleHp > 0f ? u.Def.tentacleHp : 4000f, u.Def.tentacleAtk > 0f ? u.Def.tentacleAtk : 300f, false, 1.8f, 0.85f);
                    if (_vfx != null && u.Def.id == 34) _vfx.PlaySkillVfx("quintus_tentacle", WorldPos(u), WorldPos(u), 1.2f, new Color(0.32f, 0.84f, 1.0f), 0.50f);
                }
            }
        }

        private void PerformNormalAttack(CombatUnit u, CombatUnit target, float aspdMult, float teamAtkAuraPct)
        {
            if (u.Actor != null) u.Actor.PlayAttack(aspdMult);
            u.AttackCounter++;
            bool brokeStealth = u.Stealthed;
            if (u.Stealthed) u.Stealthed = false;

            // Fireball caster (#37 深池塑能术师)
            if (u.Def.attackMode == "fireball")
            {
                float d = Mathf.Max(0.1f, Hypot(target.X - u.X, target.Y - u.Y));
                float dirX = (target.X - u.X) / d;
                float dirY = (target.Y - u.Y) / d;
                float spd = 1.95f;
                float poisonAtk = u.InPoison ? 1f + PoisonAtkBonus : 1f;
                float startX = Mathf.Clamp(u.X + dirX * 0.42f, 0.5f, ArknightsArenaBuilder.ArenaWidth - 0.5f);
                float startY = Mathf.Clamp(u.Y + dirY * 0.42f, 0.5f, ArknightsArenaBuilder.ArenaHeight - 0.5f);
                int vfxId = _nextProjectileId++;
                _projectiles.Add(new MovingProjectile
                {
                    VfxId = vfxId,
                    OwnerUid = u.Uid,
                    Team = u.Team,
                    Star = u.Star,
                    X = startX,
                    Y = startY,
                    Vx = dirX * spd,
                    Vy = dirY * spd,
                    MaxAge = 10f,
                    DistanceLeft = ArknightsArenaBuilder.ArenaWidth,
                    CollisionRadius = 0.55f * u.StarMult.RadiusMult,
                    BlastRadius = (u.Def.splashRadius > 0f ? u.Def.splashRadius : 1.75f) * u.StarMult.RadiusMult,
                    Damage = u.Atk * poisonAtk,
                    BurnBuildup = (u.Def.fireballBurnBuildup > 0f ? u.Def.fireballBurnBuildup : u.Atk) * poisonAtk,
                });
                if (_vfx != null)
                {
                    _vfx.SpawnEvokerFireball(vfxId, ArknightsArenaBuilder.ArenaToWorld(startX, startY, 0.54f), new Vector3(dirX, 0f, -dirY), u.Star);
                }
                return;
            }

            // Delayed artillery strike (#57 帝国炮火中枢先兆者)
            if (u.Def.shellRadius > 0f)
            {
                float shellAtk = u.Atk * (1f + teamAtkAuraPct) * (u.InPoison ? 1f + PoisonAtkBonus : 1f);
                float r = u.Def.shellRadius * u.StarMult.RadiusMult;
                float delay = Mathf.Max(0.4f, u.Def.shellDelay);
                _delayedStrikes.Add(new DelayedStrike
                {
                    OwnerUid = u.Uid,
                    Team = u.Team,
                    X = target.X,
                    Y = target.Y,
                    Radius = r,
                    Timer = delay,
                    Damage = shellAtk,
                    DamageType = "physical",
                    CanHitAir = true,
                    VfxKey = "artillery_shell_impact",
                    Color = new Color(1.0f, 0.42f, 0.14f),
                });
                if (_vfx != null)
                {
                    _vfx.PlaySkillVfx("artillery_lockon", WorldPos(u), WorldPos(target), r, new Color(0.96f, 0.16f, 0.18f), delay);
                }
                return;
            }

            float atkVal = u.Atk * (1f + teamAtkAuraPct) * (u.InPoison ? 1f + PoisonAtkBonus : 1f);
            if (u.LowAltitude == false && u.Def.lowHpThreshold > 0f && u.Hp <= u.MaxHp * u.Def.lowHpThreshold)
            {
                atkVal *= u.Def.lowHpAtkMult;
            }
            bool empoweredStrike = false;
            if (u.BrokenBladesLeft > 0)
            {
                empoweredStrike = true;
                atkVal *= u.Def.brokenBladeAtkMult;
                u.BrokenBladesLeft--;
                // #21 新硎: each empowered attack adds +1*s 化物
                if (CanTeamStack(u.Team) && u.Def.id == 21)
                    AddUnitTraitStack(u, "化物", StrongholdUnitTraitCatalog.ScaleValue(1, u.Star), 0);
            }
            if (u.Def.coinRegenCd > 0f && u.HasCoin)
            {
                empoweredStrike = true;
                u.HasCoin = false;
                u.CoinTimer = Mathf.Max(1.0f, u.Def.coinRegenCd * u.StarMult.CdMult);
                atkVal *= (u.Def.coinAtkMult > 0f ? u.Def.coinAtkMult : 2f);
            }
            if (u.Def.purpleShotCd > 0f && u.SkillTimer <= 0f)
            {
                empoweredStrike = true;
                u.SkillTimer = Mathf.Max(2.0f, u.Def.purpleShotCd * u.StarMult.CdMult);
                atkVal *= (u.Def.purpleShotAtkMult > 0f ? u.Def.purpleShotAtkMult : 2f);
            }
            if ((u.Def.id == 49 && u.OverdriveTriggered) || (u.Def.id == 43 && u.Phase2) || (u.Def.id == 50 && u.Phase2) || (u.Def.id == 16 && u.Phase2) || (u.Def.id == 25 && u.Phase2) || (u.Def.id == 3 && u.Hp <= u.MaxHp * 0.5f) || (u.Def.id == 31 && u.HalfHpTriggered) || (u.Def.id == 61 && u.Phase2))
            {
                empoweredStrike = true;
            }

            float distToTgt = Dist(u, target);
            string dType = u.DamageType;
            if (!string.IsNullOrEmpty(u.Def.meleeDamageType) && distToTgt <= 1.15f)
            {
                dType = u.Def.meleeDamageType;
                atkVal *= u.Def.meleeAtkMult;
            }
            else if (!string.IsNullOrEmpty(u.Def.rangedDamageType) && distToTgt > 1.15f)
            {
                dType = u.Def.rangedDamageType;
                atkVal *= u.Def.rangedAtkMult;
            }

            Color fxCol = dType == "arts" ? new Color(0.75f, 0.45f, 1f) : dType == "true" ? new Color(0.25f, 0.95f, 1f) : new Color(1f, 0.78f, 0.35f);
            int hitCount = Mathf.Max(1, u.Def.normalAttackHits);
            float originLift = u.Def.id == 26 ? 1.15f : 0.48f;

            if (u.Range > 1.8f && _vfx != null)
            {
                var capturedTarget = target;
                float capturedDmg = atkVal * hitCount;
                string capturedType = dType;
                _vfx.SpawnUnitNormalAttackVfx(
                    u.Def.id,
                    WorldPos(u) + Vector3.up * originLift,
                    WorldPos(target) + Vector3.up * 0.48f,
                    true,
                    target.X >= u.X,
                    fxCol,
                    brokeStealth,
                    () =>
                    {
                        if (!capturedTarget.Dead) ResolveHitImpact(u, capturedTarget, capturedDmg, capturedType);
                    },
                    empoweredStrike);

                // #26 岁相 / #34 盐风主教 / #14 萨卡兹恶咒者 multi-target, or #63 克丽斯腾 P2 dual target
                int extraCount = (u.Def.id == 26 || u.Def.id == 34 || u.Def.id == 14) ? (u.Def.multiTargetCount - 1) : ((u.Def.id == 63 && u.Phase2) ? 1 : 0);
                if (extraCount > 0)
                {
                    var others = GetLivingCombatUnits(1 - u.Team);
                    int extra = 0;
                    for (int i = 0; i < others.Count && extra < extraCount; i++)
                    {
                        var sec = others[i];
                        if (sec == target || sec.Dead) continue;
                        extra++;
                        var capSec = sec;
                        _vfx.SpawnUnitNormalAttackVfx(
                            u.Def.id,
                            WorldPos(u) + Vector3.up * originLift,
                            WorldPos(sec) + Vector3.up * 0.48f,
                            true,
                            sec.X >= u.X,
                            fxCol,
                            false,
                            () =>
                            {
                                if (!capSec.Dead) ResolveHitImpact(u, capSec, capturedDmg, capturedType);
                            },
                            empoweredStrike);
                    }
                }
            }
            else
            {
                if (_vfx != null)
                {
                    _vfx.SpawnUnitNormalAttackVfx(
                        u.Def.id,
                        WorldPos(u) + Vector3.up * originLift,
                        WorldPos(target) + Vector3.up * 0.48f,
                        false,
                        target.X >= u.X,
                        fxCol,
                        brokeStealth,
                        null,
                        empoweredStrike);
                }
                ResolveHitImpact(u, target, atkVal * hitCount, dType);
            }
        }

        private void ResolveHitImpact(CombatUnit u, CombatUnit target, float dmg, string dmgType)
        {
            if (u.Dead || target.Dead) return;

            ApplyDamage(u, target, dmg, dmgType);

            // Splash (#47 访问团术师)
            if (u.Def.splashRadius > 0f)
            {
                foreach (var other in GetLivingCombatUnits(1 - u.Team))
                {
                    if (other != target && Dist(target, other) <= u.Def.splashRadius * u.StarMult.RadiusMult)
                    {
                        ApplyDamage(u, other, dmg * 0.65f, dmgType);
                    }
                }
            }

            // On-hit traits (灼燃 2/4, 扩散 3/6)
            if (u.BurnOnHitAmount > 0f)
            {
                ApplyElemental(u, target, "burn", u.BurnOnHitAmount, u.Team);
                if (u.BurnExtraArtsRatio > 0f && !target.Dead)
                {
                    ApplyDamage(u, target, u.Atk * u.BurnExtraArtsRatio, "arts", sourceless: false, ignoreMirror: false);
                }
            }
            if (_diffDefShred[u.Team] > 0f && HasClass(u, "扩散"))
            {
                target.DefShredRatio = Mathf.Max(target.DefShredRatio, _diffDefShred[u.Team]);
                target.DefShredTimer = Mathf.Max(target.DefShredTimer, 4f);
                target.ResShred = Mathf.Max(target.ResShred, _diffResShred[u.Team]);
                target.ResShredTimer = Mathf.Max(target.ResShredTimer, 4f);
            }

            // Unit-specific on-hit mechanics
            if (u.Def.burnBuildup > 0f) ApplyElemental(u, target, "burn", u.Def.burnBuildup, u.Team);
            if (u.Def.corrosionPerHit > 0f) ApplyElemental(u, target, "corrosion", u.Def.corrosionPerHit, u.Team);
            if (u.Def.neuralPerHit > 0f) ApplyElemental(u, target, "neural", u.Def.neuralPerHit, u.Team);
            if (u.Def.coldEveryN > 0 && u.AttackCounter % u.Def.coldEveryN == 0) ApplyCold(target, u.Def.coldDuration);
            // #64 流泪小子 (PRTS): normal attack stuns target for 4s
            if (u.Def.id == 64 && !target.Dead) ApplyControlStun(target, 4.0f, isFreeze: false, source: u);

            // #30 投嗣育母 summon 注亡拟嗣 (930)
            if (u.Def.summonOnHitMax > 0)
            {
                int activeOwnedSummons = 0;
                foreach (var s in _units) if (!s.Dead && s.IsSummon && s.OwnerUid == u.Uid) activeOwnedSummons++;
                if (activeOwnedSummons < u.Def.summonOnHitMax)
                {
                    SpawnSummonForUnit(u, 930, "注亡拟嗣", u.Def.summonOnHitHp, u.Def.summonOnHitAtk, false, u.Def.summonOnHitAttackInterval, 0.85f);
                }
            }
        }

        private void ApplyCold(CombatUnit target, float duration)
        {
            if (target.Dead || target.InvulnTimer > 0f) return;
            target.ColdStacks++;
            target.ColdTimer = duration;
            if (target.ColdStacks >= 2)
            {
                target.ColdStacks = 0;
                ApplyControlStun(target, 2.5f, isFreeze: true);
                if (_vfx != null) _vfx.PlaySkillVfx("freeze_burst", WorldPos(target), WorldPos(target), 1.0f, new Color(0.42f, 0.88f, 1.0f), 0.70f);
            }
            else
            {
                if (_vfx != null) _vfx.PlaySkillVfx("cold_apply", WorldPos(target), WorldPos(target), 0.85f, new Color(0.58f, 0.92f, 1.0f), 0.75f);
            }
        }

        private void ApplyControlStun(CombatUnit target, float duration, bool isFreeze = false, CombatUnit source = null)
        {
            if (target.Dead || target.InvulnTimer > 0f || target.ControlImmune) return;
            float dur = duration * _controlDurMult[1 - target.Team];
            target.StunTimer = Mathf.Max(target.StunTimer, dur);
            if (source != null) target.StunnedByUid = source.Uid;
            if (isFreeze) target.FrozenTimer = Mathf.Max(target.FrozenTimer, dur);
            if (target.LowAltitude && target.Flying && !target.InnateFlying)
            {
                target.Flying = false;
                target.Range = 0.85f;
            }
            // #64 流泪小子: on stun, allies within 1.5 tiles gain +1*s to active traits (total cap 4*s)
            if (source != null && CanTeamStack(source.Team) && source.Def != null && source.Def.id == 64)
            {
                int s = StrongholdUnitTraitCatalog.ScaleValue(1, source.Star);
                int effCap = Mathf.CeilToInt(4 * s * source.TraitCapMult);
                source.TraitCounterMap.TryGetValue("cryboy_stun", out int used);
                if (used < effCap)
                {
                    int add = Mathf.Min(1 * s, effCap - used);
                    source.TraitCounterMap["cryboy_stun"] = used + add;
                    for (int i = 0; i < _units.Count; i++)
                    {
                        var al = _units[i];
                        if (!al.Dead && al.Team == source.Team && !al.IsSupportObject && Dist(source, al) <= 1.5f)
                            AddUnitActiveTraitsStack(al, add, 0);
                    }
                }
            }
        }

        private void ApplyElemental(CombatUnit attacker, CombatUnit target, string elemType, float amount, int sourceTeam = -1)
        {
            if (target.Dead || target.IsHitCount || target.IsSupportObject || target.InvulnTimer > 0f || amount <= 0f) return;
            int idx = elemType == "neural" ? 0 : elemType == "burn" ? 1 : elemType == "corrosion" ? 2 : 3;
            if (target.ElemCd[idx] > 0f) return;

            float mult = attacker != null ? attacker.ElemBuildupMult : 1f;
            // #29 富营养的收割者: every 100 neural damage dealt adds +2*s 海嗣 (cap 6*s)
            if (elemType == "neural" && attacker != null && CanTeamStack(attacker.Team) && attacker.Def.id == 29)
            {
                attacker.NeuralDealtAccum += amount * mult;
                int s = StrongholdUnitTraitCatalog.ScaleValue(1, attacker.Star);
                while (attacker.NeuralDealtAccum >= 100f)
                {
                    attacker.NeuralDealtAccum -= 100f;
                    AddUnitTraitStack(attacker, "海嗣", 2 * s, 6 * s, "reaper_neural");
                }
            }
            target.ElemBar[idx] += amount * mult;
            if (target.ElemBar[idx] >= target.ElemThreshold)
            {
                target.ElemBar[idx] = 0f;
                int teamIdx = attacker != null ? attacker.Team : sourceTeam;
                float cdDiv = (teamIdx >= 0 && teamIdx < 2) ? _teamElemCdDiv[teamIdx] : 1f;
                float baseCd = idx == 2 ? 8f : idx == 3 ? 15f : 10f;
                target.ElemCd[idx] = Mathf.Max(0.4f, baseCd / cdDiv);
                ElementalBursts++;

                float burstMult = (teamIdx >= 0 && teamIdx < 2) ? _teamElemBurstMult[teamIdx] : 1f;

                if (CanTeamStack(teamIdx))
                {
                    if (attacker != null && attacker.Def.id == 37)
                    {
                        int s = StrongholdUnitTraitCatalog.ScaleValue(1, attacker.Star);
                        AddUnitTraitStack(attacker, "深池", 2 * s, 4 * s, "evoker_burst");
                    }
                    else if (attacker == null)
                    {
                        NotifyStackGain(teamIdx, "元素", 1);
                    }
                }

                if (idx == 0) // Neural
                {
                    ApplyDamage(null, target, 6000f * burstMult, "elemental", sourceless: true, ignoreMirror: true, isBurst: true);
                    if (!target.Dead) ApplyControlStun(target, 1.5f);
                    if (_vfx != null) _vfx.PlaySkillVfx("elem_neural", WorldPos(target), WorldPos(target), 1.2f, new Color(0.66f, 0.34f, 0.98f), 0.55f);
                }
                else if (idx == 1) // Burn
                {
                    if (teamIdx >= 0 && teamIdx < 2 && _burnInfiniteResShred[teamIdx])
                    {
                        target.PermResShred += _burnResShredAmt[teamIdx];
                    }
                    else
                    {
                        target.ResShred = Mathf.Max(target.ResShred, 20f);
                        target.ResShredTimer = Mathf.Max(target.ResShredTimer, 10f);
                    }
                    ApplyDamage(null, target, 7000f * burstMult, "elemental", sourceless: true, ignoreMirror: true, isBurst: true);
                    if (_vfx != null) _vfx.PlaySkillVfx("elem_burn", WorldPos(target), WorldPos(target), 1.2f, new Color(0.98f, 0.44f, 0.52f), 0.55f);
                }
                else if (idx == 2) // Corrosion
                {
                    target.PermDefShredFlat += 120f;
                    ApplyDamage(null, target, 5000f * burstMult, "elemental", sourceless: true, ignoreMirror: true, isBurst: true);
                    if (_vfx != null) _vfx.PlaySkillVfx("elem_corrosion", WorldPos(target), WorldPos(target), 1.2f, new Color(0.52f, 0.80f, 0.09f), 0.55f);
                }
                else // Necrosis
                {
                    target.NecrosisTimer = 15f;
                    target.NecrosisMaxDuration = 15f;
                    target.NecrosisDps = 800f * burstMult;
                    if (_vfx != null) _vfx.PlaySkillVfx("elem_necrosis", WorldPos(target), WorldPos(target), 1.2f, new Color(0.39f, 0.40f, 0.95f), 0.55f);
                }
            }
        }

        private float ApplyDamage(CombatUnit attacker, CombatUnit target, float rawAmount, string dmgType, bool sourceless = false, bool ignoreMirror = false, bool isBurst = false, bool isReflect = false)
        {
            if (target.Dead || target.InvulnTimer > 0f || target.UndyingTimer > 0f || dmgType == "none" || rawAmount <= 0f) return 0f;

            // Deterministic dodge (#16 曼弗雷德: dodge adds +1*s 卡兹戴尔, cap 8*s)
            if (target.Def.dodgeRate > 0f && !isBurst && (dmgType == "physical" || dmgType == "arts"))
            {
                target.DodgeAccum += target.Def.dodgeRate;
                if (target.DodgeAccum >= 0.9999f)
                {
                    target.DodgeAccum -= 1f;
                    if (target.Def.id == 16 && _vfx != null)
                        _vfx.PlaySkillVfx("manfred_dodge", WorldPos(target), WorldPos(target), 0.9f, new Color(0.86f, 0.12f, 0.18f), 0.35f);
                    if (CanTeamStack(target.Team) && target.Def.id == 16)
                    {
                        int s = StrongholdUnitTraitCatalog.ScaleValue(1, target.Star);
                        AddUnitTraitStack(target, "卡兹戴尔", 1 * s, 8 * s, "manfred_dodge");
                    }
                    return 0f;
                }
            }

            float amount = rawAmount;
            bool didCrit = false;
            if (attacker != null && !isBurst)
            {
                if (!attacker.IsSupportObject && !sourceless && !isReflect)
                {
                    if (attacker.HuawuCounterWindowTime >= 0f && Elapsed - attacker.HuawuCounterWindowTime <= 0.06f && attacker.HuawuCounterActiveBonus > 0f)
                    {
                        amount *= 1f + attacker.HuawuCounterActiveBonus;
                    }
                    else if (attacker.HuawuCounterCharges > 0 && _huawuCounterPerCharge[attacker.Team] > 0f)
                    {
                        float bonus = attacker.HuawuCounterCharges * _huawuCounterPerCharge[attacker.Team];
                        attacker.HuawuCounterCharges = 0;
                        attacker.HuawuCounterActiveBonus = bonus;
                        attacker.HuawuCounterWindowTime = Elapsed;
                        amount *= 1f + bonus;
                        HuawuCounterProcs++;
                        if (_vfx != null)
                            _vfx.SpawnImpactRing(WorldPos(target), new Color(0.70f, 0.96f, 0.28f), 1.05f, 0.30f);
                    }
                    else if (attacker.HuawuCounterActiveBonus > 0f && Elapsed - attacker.HuawuCounterWindowTime > 0.06f)
                    {
                        attacker.HuawuCounterActiveBonus = 0f;
                        attacker.HuawuCounterWindowTime = -1f;
                    }
                }
                if (attacker.DmgDealtMult > 1f) amount *= attacker.DmgDealtMult;
                if (!attacker.IsSupportObject && !sourceless && !isReflect && attacker.OverflowAspdAtkMult > 1f)
                    amount *= attacker.OverflowAspdAtkMult;
                if (attacker.VsGroundDmgBonus > 0f && !target.Flying) amount *= 1f + attacker.VsGroundDmgBonus;
                if (attacker.VsAirDmgBonus > 0f && target.Flying) amount *= 1f + attacker.VsAirDmgBonus;
                if (attacker.SniperDistDmgPerTile > 0f)
                {
                    amount *= 1f + Dist(attacker, target) * attacker.SniperDistDmgPerTile;
                }
                // #12 萨卡兹雇佣狙击手: further distance -> higher ATK
                if (attacker.Def.id == 12)
                {
                    float perTile = attacker.Star >= 3 ? 0.22f : (attacker.Star == 2 ? 0.16f : 0.12f);
                    amount *= 1f + Dist(attacker, target) * perTile;
                }
                // #33 首言者: bonus ATK while on Nethersea Brand
                if (attacker.Def.id == 33 && attacker.OnNetherseaBrand)
                {
                    amount *= attacker.Star >= 3 ? 1.75f : (attacker.Star == 2 ? 1.50f : 1.35f);
                }
                // #45 访问团强攻手: +25% dmg against cannon-marked targets
                if (attacker.Def.id == 45 && target.MarkedByCannon)
                {
                    amount *= 1.25f;
                }
                if (dmgType == "arts") amount *= attacker.ArtsDamageMult;
                if (attacker.CritChance > 0f && !isReflect)
                {
                    attacker.CritAcc += attacker.CritChance;
                    if (attacker.CritAcc >= 0.9999f)
                    {
                        attacker.CritAcc -= 1f;
                        didCrit = true;
                        amount *= attacker.CritDmgMult;
                    }
                }
                if (_controlVulnBonus[attacker.Team] > 0f && (target.StunTimer > 0f || target.FrozenTimer > 0f || target.ShackledByUid > 0))
                {
                    amount *= 1f + _controlVulnBonus[attacker.Team];
                }
            }

            if ((dmgType == "physical" || dmgType == "arts") && !isBurst)
            {
                if (target.DmgReduction > 0f) amount *= Mathf.Max(0.05f, 1f - target.DmgReduction);
                if (target.CannonDmgRedValue > 0f) amount *= Mathf.Max(0.05f, 1f - target.CannonDmgRedValue);
                if (target.ShieldHp > 0f && target.ShieldDmgReduction > 0f) amount *= Mathf.Max(0.05f, 1f - target.ShieldDmgReduction);
                if (target.Def.dominionDmgReduction > 0f)
                {
                    foreach (var z in _zones)
                    {
                        if (z.Type == "dominion" && Hypot(target.X - z.X, target.Y - z.Y) <= z.Radius)
                        {
                            amount *= 1f - target.Def.dominionDmgReduction;
                            break;
                        }
                    }
                }
            }

            // Allied support ward / mirror damage reduction (#18 / 化物 化灵壁)
            if (!ignoreMirror)
            {
                CombatUnit bestMirror = null;
                float bestD = float.MaxValue;
                foreach (var m in _units)
                {
                    if (!m.Dead && m.IsSupportObject && m.Team == target.Team && m.ProtectHitsLeft > 0)
                    {
                        float d = Dist(m, target);
                        if (d <= m.ProtectRadius && d < bestD) { bestD = d; bestMirror = m; }
                    }
                }
                if (bestMirror != null)
                {
                    if (_vfx != null) _vfx.SpawnLinkBeam(WorldPos(bestMirror) + Vector3.up * 0.45f, WorldPos(target) + Vector3.up * 0.45f, new Color(0.95f, 0.84f, 0.45f), 0.22f);
                    amount *= 1f - bestMirror.ProtectReduction;
                    if (_huawuTier[target.Team] >= 1 && !target.IsSupportObject && _huawuCounterPerCharge[target.Team] > 0f)
                    {
                        target.HuawuCounterCharges = Mathf.Min(HuawuCounterMaxCharges, target.HuawuCounterCharges + 1);
                    }
                    bestMirror.ProtectHitsLeft--;
                    bestMirror.Hp = Mathf.Max(0f, bestMirror.ProtectHitsLeft);
                    if (bestMirror.ProtectHitsLeft <= 0)
                    {
                        bestMirror.Dead = true;
                        if (bestMirror.Actor != null) bestMirror.Actor.PlayDie();
                        // #18 言省 黄铜镜 (918): dying adds +1*s 化物
                        if (CanTeamStack(bestMirror.Team) && bestMirror.Def.id == 918 && bestMirror.SummonOwner != null)
                        {
                            int s = StrongholdUnitTraitCatalog.ScaleValue(1, bestMirror.SummonOwner.Star);
                            AddUnitTraitStack(bestMirror.SummonOwner, "化物", 1 * s, 0);
                        }
                    }
                }
            }

            float dealt;
            float totalTaken;
            if (target.IsHitCount)
            {
                dealt = 1f;
                totalTaken = 1f;
                target.Hp = Mathf.Max(0f, target.Hp - 1f);
            }
            else
            {
                // Official Arknights Stronghold Protocol 弱点伤害 (#3 复仇者, #38 深池侦察兵)
                bool isWeakness = attacker != null && (attacker.Def.id == 3 || attacker.Def.id == 38) && (dmgType == "physical" || dmgType == "arts");
                float ComputePhys()
                {
                    float baseAfterFlat = Mathf.Max(0f, target.Armor - target.PermDefShredFlat);
                    float effDef = baseAfterFlat * Mathf.Max(0.1f, 1f - target.DefShredRatio);
                    float ignoreR = attacker != null ? attacker.DefIgnoreRatio : 0f;
                    // #28 富营养的穿刺者: armor pen scales with target missing HP ratio
                    if (attacker != null && attacker.Def.id == 28 && target.MaxHp > 0f)
                    {
                        float miss = Mathf.Clamp01(1f - target.Hp / target.MaxHp);
                        float maxPen = attacker.Star >= 3 ? 0.90f : (attacker.Star == 2 ? 0.75f : 0.60f);
                        ignoreR = Mathf.Clamp01(ignoreR + miss * maxPen);
                    }
                    if (ignoreR > 0f) effDef *= Mathf.Max(0.05f, 1f - ignoreR);
                    return Mathf.Max(amount * 0.05f, amount - effDef);
                }
                float ComputeArts()
                {
                    float pen = attacker != null ? attacker.ResPen : 0f;
                    float effRes = Mathf.Max(-300f, target.BaseRes - target.ResShred - target.PermResShred - pen);
                    return amount * Mathf.Max(0.05f, (100f - effRes) / 100f);
                }

                if (isWeakness)
                {
                    float pd = ComputePhys();
                    float ad = ComputeArts();
                    dealt = Mathf.Max(pd, ad);
                    if (ad >= pd && attacker.CasterArtsResShred > 0f)
                        target.PermResShred = Mathf.Min(350f, target.PermResShred + attacker.CasterArtsResShred);
                }
                else if (dmgType == "physical")
                {
                    dealt = ComputePhys();
                }
                else if (dmgType == "arts")
                {
                    dealt = ComputeArts();
                    if (attacker != null && attacker.CasterArtsResShred > 0f)
                    {
                        target.PermResShred = Mathf.Min(350f, target.PermResShred + attacker.CasterArtsResShred);
                    }
                }
                else
                {
                    dealt = amount;
                }

                totalTaken = dealt;
                if (target.ShieldHp > 0f && (dmgType == "physical" || dmgType == "arts"))
                {
                    float abs = Mathf.Min(target.ShieldHp, dealt);
                    target.ShieldHp -= abs;
                    dealt -= abs;
                    // #24 自在: shield absorbing 1000 dmg adds active traits +3*s (cap 6*s)
                    if (CanTeamStack(target.Team) && target.Def.id == 24 && abs > 0f)
                    {
                        target.ShieldAbsorbAccum += abs;
                        int s = StrongholdUnitTraitCatalog.ScaleValue(1, target.Star);
                        while (target.ShieldAbsorbAccum >= 1000f)
                        {
                            target.ShieldAbsorbAccum -= 1000f;
                            AddUnitActiveTraitsStack(target, 3 * s, 6 * s, "free_shield");
                        }
                    }
                }
                target.Hp = Mathf.Max(0f, target.Hp - dealt);
            }

            if (totalTaken > 0f)
            {
                target.DamageTaken += totalTaken;
                // #25 祟 periodic molt (moltEveryNHits)
                if (target.Def.moltEveryNHits > 0 && !target.Dead && target.MoltCount < 4)
                {
                    target.MoltHitCounter++;
                    if (target.MoltHitCounter >= target.Def.moltEveryNHits)
                    {
                        target.MoltHitCounter = 0;
                        target.MoltCount++;
                        target.Armor = Mathf.Max(200f, target.Armor * 0.85f);
                        target.BaseAtkSpeedBonus += 0.12f;
                        if (_vfx != null) _vfx.PlaySkillVfx("chong_molt", WorldPos(target), WorldPos(target), 1.6f, new Color(0.92f, 0.16f, 0.20f), 0.50f);
                    }
                }
                // #8 爱国者: every 1000 dmg taken -> +1*s 盾卫 (cap 8*s)
                if (CanTeamStack(target.Team) && target.Def.id == 8)
                {
                    target.DamageTakenAccum += totalTaken;
                    int s = StrongholdUnitTraitCatalog.ScaleValue(1, target.Star);
                    while (target.DamageTakenAccum >= 1000f)
                    {
                        target.DamageTakenAccum -= 1000f;
                        AddUnitTraitStack(target, "盾卫", 1 * s, 8 * s, "patriot_dmg");
                    }
                }
                // #46 访问团持盾者: while in Victoria cannon DR zone, every 1000 dmg taken -> +1*s 维多利亚 & 盾卫 (cap 6*s)
                if (CanTeamStack(target.Team) && target.Def.id == 46 && target.CannonDmgRedTimer > 0f)
                {
                    target.DamageTakenAccum += totalTaken;
                    int s = StrongholdUnitTraitCatalog.ScaleValue(1, target.Star);
                    while (target.DamageTakenAccum >= 1000f)
                    {
                        target.DamageTakenAccum -= 1000f;
                        AddUnitTraitStack(target, "维多利亚", 1 * s, 6 * s, "vic_shield_v");
                        AddUnitTraitStack(target, "盾卫", 1 * s, 6 * s, "vic_shield_d");
                    }
                }
            }

            if (target.Actor != null && !isBurst) target.Actor.TriggerHitFlash();

            // Lifesteal, Omnivamp, 6致命 bonus true/heal, 6盾卫 reflect & 8海嗣 damage-to-neural
            if (attacker != null && totalTaken > 0f && !isBurst)
            {
                attacker.DamageDealt += totalTaken;
                // #61 迷迭香: each damage dealt adds +3*s 奇迹 (cap 6*s)
                if (CanTeamStack(attacker.Team) && attacker.Def.id == 61 && !isReflect)
                {
                    int s = StrongholdUnitTraitCatalog.ScaleValue(1, attacker.Star);
                    AddUnitTraitStack(attacker, "奇迹", 3 * s, 6 * s, "rosmontis_dmg");
                }
                // #13 萨卡兹术师: stunned enemy taking damage adds +1*s 卡兹戴尔 (cap 2*s)
                if (!isReflect && target.StunTimer > 0f && target.StunnedByUid > 0)
                {
                    var sc = FindByUid(target.StunnedByUid);
                    if (sc != null && CanTeamStack(sc.Team) && sc.Def.id == 13)
                    {
                        int s = StrongholdUnitTraitCatalog.ScaleValue(1, sc.Star);
                        AddUnitTraitStack(sc, "卡兹戴尔", 1 * s, 2 * s, "sarkaz_stun");
                    }
                }
                // #40 深池伙友卫队: nearest ally dealing damage adds +1*s 深池 (cap 6*s)
                if (CanTeamStack(attacker.Team) && !isReflect)
                {
                    for (int gi = 0; gi < _units.Count; gi++)
                    {
                        var g = _units[gi];
                        if (!g.Dead && g.Team == attacker.Team && g.Def.id == 40 && g.NearestAllyUid == attacker.Uid)
                        {
                            int s = StrongholdUnitTraitCatalog.ScaleValue(1, g.Star);
                            AddUnitTraitStack(g, "深池", 1 * s, 6 * s, "dp_guard_hit");
                        }
                    }
                }
                if (dealt > 0f && !attacker.Dead && !attacker.IsHitCount)
                {
                    float totalVamp = attacker.Lifesteal + attacker.Omnivamp + (didCrit ? attacker.CritLifestealRatio : 0f);
                    if (totalVamp > 0f)
                    {
                        float heal = dealt * totalVamp * Mathf.Max(0f, 1f - attacker.HealReduction);
                        attacker.Hp = Mathf.Min(attacker.MaxHp, attacker.Hp + heal);
                    }
                }
                if (didCrit && attacker.CritBonusTrueRatio > 0f && !target.Dead)
                {
                    ApplyDamage(attacker, target, dealt * attacker.CritBonusTrueRatio, "true", sourceless: false, ignoreMirror: true, isBurst: true, isReflect: true);
                }
                if (dealt > 0f && _seabornHitNeuralRatio[attacker.Team] > 0f && HasFaction(attacker, "海嗣") && !target.Dead)
                {
                    ApplyElemental(attacker, target, "neural", dealt * _seabornHitNeuralRatio[attacker.Team], attacker.Team);
                }
                if (!isReflect && target.ReflectRatio > 0f && !target.Dead && !attacker.Dead && !attacker.IsSupportObject)
                {
                    ApplyDamage(target, attacker, totalTaken * target.ReflectRatio, "arts", sourceless: false, ignoreMirror: true, isBurst: false, isReflect: true);
                }
            }

            // Threshold triggers (#27 爬行者, #56 国度, #49, #31)
            CheckThresholdTriggers(target);

            if (target.Hp <= 0f)
            {
                HandleUnitDeath(target, attacker);
            }
            return dealt;
        }

        private void CheckThresholdTriggers(CombatUnit u)
        {
            if (u.Dead || u.Hp <= 0f) return;

            if (u.NextHpTriggerRatio > 0f && (u.Hp / u.MaxHp) <= u.NextHpTriggerRatio)
            {
                u.NextHpTriggerRatio -= u.Def.hpTriggerStep;
                float r = u.Def.thornsRadius * u.StarMult.RadiusMult;
                foreach (var e in GetLivingCombatUnits(1 - u.Team))
                {
                    if (Dist(u, e) <= r)
                    {
                        ApplyDamage(u, e, u.Atk * 0.9f, "arts");
                        ApplyElemental(u, e, "neural", 220f, u.Team);
                    }
                }
                if (_vfx != null) _vfx.PlaySkillVfx("crawler_thorns", WorldPos(u), WorldPos(u), r, new Color(0.28f, 0.78f, 0.98f), 0.45f);
            }

            if (u.NextDominionHpRatio > 0f && (u.Hp / u.MaxHp) <= u.NextDominionHpRatio)
            {
                u.NextDominionHpRatio -= u.Phase2 ? 0.25f : 0.5f;
                SpawnZone("dominion", u.Team, u.X, u.Y, 2.5f * u.StarMult.RadiusMult, 25f, u.Def.dominionDmgReduction, u.Def.dominionSlow > 0f ? u.Def.dominionSlow : 0.5f);
            }

            if (!u.HalfHpTriggered && u.Def.halfHpDefMult > 0f && u.Hp <= u.MaxHp * 0.5f)
            {
                u.HalfHpTriggered = true;
                u.Armor *= u.Def.halfHpDefMult;
                if (u.Def.laysNetherseaOnHalfHp) SpawnZone("nethersea", u.Team, u.X, u.Y, 1.8f, 999f);
                if (u.Def.id == 31 && _vfx != null) _vfx.PlaySkillVfx("brandguider_halfhp", WorldPos(u), WorldPos(u), 1.8f, new Color(0.18f, 0.42f, 0.98f), 0.60f);
            }

            if (!u.OverdriveTriggered && u.Def.overdriveThreshold > 0f && u.Hp <= u.MaxHp * u.Def.overdriveThreshold)
            {
                u.OverdriveTriggered = true;
                u.BaseAtkSpeedBonus += 1f;
                u.MoveSpeed *= 2f;
                u.ControlImmune = true;
                if (_vfx != null) _vfx.PlaySkillVfx("steam_overdrive", WorldPos(u), WorldPos(u), 1.6f, new Color(1.0f, 0.52f, 0.14f), 0.65f);
                // #49 蒸汽战车: overdrive calls Victoria cannon once & adds +4*s 维多利亚 / 主战
                if (u.Def.id == 49 && !u.SteamCarCannonUsed)
                {
                    u.SteamCarCannonUsed = true;
                    SpawnVictoriaCannonStrike(u.Team, u.X, u.Y);
                    if (CanTeamStack(u.Team))
                    {
                        int s = StrongholdUnitTraitCatalog.ScaleValue(1, u.Star);
                        AddUnitTraitStack(u, "维多利亚", 4 * s, 4 * s, "car_v");
                        AddUnitTraitStack(u, "主战", 4 * s, 4 * s, "car_m");
                    }
                }
            }
        }

        private void HandleUnitDeath(CombatUnit victim, CombatUnit killer)
        {
            if (victim.Dead) return;

            // Boss Phase 2 Revive (#56, #8, #9, #15, #16, #24, #25, #42, #43, #50, #51, #59, #61)
            if (victim.Def.hasPhase2Revive && !victim.Phase2 && !victim.Reviving)
            {
                victim.Reviving = true;
                float revDur = Mathf.Clamp(victim.Def.reviveDuration > 0f ? victim.Def.reviveDuration : 3.0f, 2.0f, 5.0f);
                victim.InvulnTimer = revDur;
                victim.ReviveTimer = revDur;
                victim.Hp = 1f;
                return;
            }

            // Ember revive (#41 深池逐火精锐护卫)
            if (victim.Def.emberHits > 0 && !victim.EmberUsed && !victim.IsEmberForm)
            {
                victim.EmberUsed = true;
                victim.IsEmberForm = true;
                victim.IsHitCount = true;
                victim.MaxHp = Mathf.Max(1f, Mathf.Round(victim.Def.emberHits * victim.StarMult.Hp));
                victim.Hp = victim.MaxHp;
                victim.CanNormalAttack = false;
                victim.EmberTimer = Mathf.Max(2f, victim.Def.emberReviveTime);
                if (_vfx != null) _vfx.PlaySkillVfx("ember_collapse", WorldPos(victim), WorldPos(victim), 1.1f, new Color(0.76f, 0.22f, 0.92f), 0.55f);
                return;
            }

            // 8整合: trigger 4整合 transfer once, then fight at 0 HP for 10s(+0.12s/stack)
            if (_reunionTier[victim.Team] >= 1 && !victim.UndyingUsed && !victim.IsSummon && !victim.IsSupportObject && HasFaction(victim, "整合运动"))
            {
                victim.UndyingUsed = true;
                PerformReunionTransfer(victim);
                // #1 宿主流浪者 death count triggers once even if entering undying
                if (CanTeamStack(victim.Team) && victim.Def.id == 1 && !victim.ReunionDeathCounted && _teamActiveTraits[victim.Team].Contains("整合运动"))
                {
                    victim.ReunionDeathCounted = true;
                    AddUnitTraitStack(victim, "整合运动", StrongholdUnitTraitCatalog.ScaleValue(1, victim.Star), 0);
                }
                victim.Hp = 1f;
                victim.UndyingTimer = _reunionUndyingSec[victim.Team];
                if (_vfx != null) _vfx.SpawnImpactRing(WorldPos(victim), new Color(1.00f, 0.44f, 0.18f), 1.8f, 0.65f);
                return;
            }

            victim.Dead = true;
            ClearBlocking(victim);
            if (victim.Actor != null) victim.Actor.PlayDie();

            // #63 克丽斯腾 final death【热寂】blast
            if (victim.Def.id == 63 && victim.Phase2)
            {
                if (_vfx != null) _vfx.PlaySkillVfx("kristen_heatdeath", WorldPos(victim), WorldPos(victim), 3.6f, new Color(1.0f, 0.72f, 0.20f), 0.75f);
                foreach (var e in GetLivingCombatUnits(1 - victim.Team))
                    ApplyDamage(victim, e, victim.Atk * 1.5f * victim.StarMult.SkillMult, "arts");
            }

            // 4召唤: allied summon death explosion + owner heal & CD reduction
            if (victim.IsSummon && _summonExplodeDmg[victim.Team] > 0f)
            {
                float exDmg = _summonExplodeDmg[victim.Team];
                foreach (var enemy in GetLivingCombatUnits(1 - victim.Team))
                {
                    if (Dist(victim, enemy) <= 2.2f + enemy.HitRadius)
                    {
                        ApplyDamage(victim, enemy, exDmg, "arts", sourceless: false, ignoreMirror: true);
                    }
                }
                if (victim.SummonOwner != null && !victim.SummonOwner.Dead)
                {
                    var ow = victim.SummonOwner;
                    if (!ow.IsHitCount) ow.Hp = Mathf.Min(ow.MaxHp, ow.Hp + ow.MaxHp * 0.12f);
                    ow.SkillTimer = Mathf.Max(0f, ow.SkillTimer - 1.5f);
                    ow.SkillTimer2 = Mathf.Max(0f, ow.SkillTimer2 - 1.5f);
                }
                if (_vfx != null) _vfx.PlaySkillVfx("summon_explode", WorldPos(victim), WorldPos(victim), 2.2f, new Color(0.29f, 0.90f, 0.56f), 0.45f);
            }

            // Kill traits
            if (killer != null && !victim.IsSupportObject)
            {
                if (killer.Team == 0 && !victim.IsSummon)
                {
                    _leftCombatKills++;
                    if (_leftCombatKills >= 3 && _leftCombatKills % 3 == 0 && _onLeftKillStreak != null)
                    {
                        _onLeftKillStreak.Invoke(_leftCombatKills);
                    }
                }
                // 4乌萨斯: steal victim's stats (ATK/HP/DEF/RES) scaled by stacks
                if (_ursusTier[killer.Team] >= 0 && HasFaction(killer, "乌萨斯"))
                {
                    float sr = _ursusStealRatio[killer.Team];
                    killer.Atk += Mathf.Round(Mathf.Max(0f, victim.BaseAtk) * sr);
                    float hpSteal = Mathf.Round(Mathf.Max(0f, victim.MaxHp) * sr);
                    if (!killer.IsHitCount && hpSteal > 0f)
                    {
                        killer.MaxHp += hpSteal;
                        killer.Hp = Mathf.Min(killer.MaxHp, killer.Hp + hpSteal);
                    }
                    killer.Armor += victim.BaseDef * sr;
                    killer.BaseDef += victim.BaseDef * sr;
                    killer.BaseRes += victim.BaseRes * sr;
                    killer.Res += victim.BaseRes * sr;
                    if (CanTeamStack(killer.Team)) NotifyStackGain(killer.Team, "乌萨斯", 1);
                }
                if (_seabornTier[killer.Team] >= 0 && HasFaction(killer, "海嗣"))
                {
                    SpawnZone("nethersea", killer.Team, victim.X, victim.Y, 1.45f, 999f);
                }
                if (CanTeamStack(killer.Team))
                {
                    int ks = StrongholdUnitTraitCatalog.ScaleValue(1, killer.Star);
                    if (killer.Def.id == 2 && _teamActiveTraits[killer.Team].Contains("整合运动")) // 整合弩兵
                        AddUnitTraitStack(killer, "整合运动", 1 * ks, 2 * ks, "xbow_kill");
                    else if (killer.Def.id == 11) // 萨卡兹大剑手
                        AddUnitActiveTraitsStack(killer, 1 * ks, 1 * ks, "sarkaz_sword_kill");
                    else if (killer.Def.id == 45 && victim.MarkedByCannon) // 访问团强攻手
                    {
                        AddUnitTraitStack(killer, "维多利亚", 2 * ks, 4 * ks, "vic_sniper_v");
                        AddUnitTraitStack(killer, "狙击", 2 * ks, 4 * ks, "vic_sniper_s");
                    }
                }
            }

            // Summon death traits (#19 无谓, #30 注亡拟嗣)
            if (CanTeamStack(victim.Team) && victim.IsSummon && victim.SummonOwner != null)
            {
                int os = StrongholdUnitTraitCatalog.ScaleValue(1, victim.SummonOwner.Star);
                if (victim.Def.id == 919) // 无谓
                    AddUnitTraitStack(victim.SummonOwner, "化物", 1 * os, 2 * os, "feishi_die");
                else if (victim.Def.id == 930) // 注亡拟嗣
                {
                    AddUnitTraitStack(victim.SummonOwner, "海嗣", 2 * os, 4 * os, "mother_s");
                    AddUnitTraitStack(victim.SummonOwner, "召唤", 2 * os, 4 * os, "mother_sum");
                }
            }

            // Deathrattle units & traits
            if (!victim.IsSupportObject && !victim.IsSummon)
            {
                if (CanTeamStack(victim.Team))
                {
                    int vs = StrongholdUnitTraitCatalog.ScaleValue(1, victim.Star);
                    if (victim.Def.id == 1 && !victim.ReunionDeathCounted && _teamActiveTraits[victim.Team].Contains("整合运动"))
                    {
                        victim.ReunionDeathCounted = true;
                        AddUnitTraitStack(victim, "整合运动", 1 * vs, 0);
                    }
                    else if (victim.Def.id == 27)
                    {
                        AddUnitTraitStack(victim, "海嗣", 1 * vs, 0);
                        AddUnitTraitStack(victim, "元素", 1 * vs, 0);
                    }
                    // #35 玛丽图斯: buffed ally dying grants its active traits +2*ms (per-trait cap 8*ms)
                    if (victim.MaritusBuffedByUid > 0)
                    {
                        var mar = FindByUid(victim.MaritusBuffedByUid);
                        if (mar != null)
                        {
                            int ms = StrongholdUnitTraitCatalog.ScaleValue(1, mar.Star);
                            AddUnitActiveTraitsStack(victim, 2 * ms, 8 * ms, "maritus", capPerTrait: true, capOwner: mar);
                        }
                    }
                }

                // #18 言省 -> 918 黄铜镜
                if (victim.Def.mirrorHits > 0)
                {
                    SpawnSupportWard(victim, 918, "黄铜镜", victim.Def.mirrorHits, victim.Def.mirrorReduction, victim.Def.mirrorProtectRadius);
                    if (_vfx != null) _vfx.PlaySkillVfx("brass_mirror_ward", WorldPos(victim), WorldPos(victim), 1.8f, new Color(0.95f, 0.85f, 0.48f), 0.55f);
                }
                // #23 清明 -> 923 铜灯盘
                if (victim.Def.lampHits > 0)
                {
                    SpawnSupportWard(victim, 923, "铜灯盘", victim.Def.lampHits, 0.35f, 3.5f);
                    if (_vfx != null) _vfx.PlaySkillVfx("qingming_lamp", WorldPos(victim), WorldPos(victim), 1.4f, new Color(0.96f, 0.84f, 0.42f), 0.55f);
                }
                // #21 新硎 -> 921 铁矛头
                if (victim.Def.spearheadHits > 0)
                {
                    SpawnSummonForUnit(victim, 921, "铁矛头", victim.Def.spearheadHits, victim.Def.spearheadAtk, true, 1.4f, 0.85f);
                    if (_vfx != null) _vfx.PlaySkillVfx("ink_spearhead_spawn", WorldPos(victim), WorldPos(victim), 1.4f, new Color(0.96f, 0.88f, 0.62f), 0.45f);
                }

                // 4整合: transfer ATK + MaxHP (+heal) to nearest ally (once)
                PerformReunionTransfer(victim);

                // 4化物: 化灵壁 (920)
                if (_huawuTier[victim.Team] >= 0 && HasFaction(victim, "化物"))
                {
                    SpawnSupportWard(victim, 920, "化灵壁", _huawuHits[victim.Team], _huawuDr[victim.Team], 4.0f);
                }

                // 6深池: transform into 938 深池战士 once
                if (victim.DeepPoolReviveTier >= 0 && !victim.IsDeepPoolClone && HasFaction(victim, "深池"))
                {
                    float hp = Mathf.Max(1500f, Mathf.Round(victim.MaxHp * _dpCloneHpRatio[victim.Team]));
                    float atk = Mathf.Max(260f, Mathf.Round(victim.Atk * _dpCloneAtkRatio[victim.Team]));
                    var clone = SpawnSummonForUnit(victim, 938, "深池战士", hp, atk, false, 1.45f, 0.85f, isSummonFlag: false);
                    if (clone != null) clone.IsDeepPoolClone = true;
                }
            }
        }

        private void PerformReunionTransfer(CombatUnit victim)
        {
            if (victim == null || victim.ReunionTransferDone) return;
            if (_reunionTier[victim.Team] < 0 || !HasFaction(victim, "整合运动")) return;
            victim.ReunionTransferDone = true;
            var allies = GetLivingCombatUnits(victim.Team);
            allies.Remove(victim);
            if (allies.Count == 0) return;
            allies.Sort((a, b) => Dist(victim, a).CompareTo(Dist(victim, b)));
            float ratio = _reunionTransferRatio[victim.Team];
            float atkGain = Mathf.Max(40f, Mathf.Round(victim.Atk * ratio));
            float hpGain = Mathf.Max(200f, Mathf.Round(victim.MaxHp * ratio));
            var rec = allies[0];
            rec.Atk += atkGain;
            if (!rec.IsHitCount)
            {
                rec.MaxHp += hpGain;
                rec.Hp = Mathf.Min(rec.MaxHp, rec.Hp + hpGain);
            }
            if (_vfx != null) _vfx.SpawnLinkBeam(WorldPos(victim) + Vector3.up * 0.45f, WorldPos(rec) + Vector3.up * 0.45f, new Color(0.98f, 0.57f, 0.24f), 0.45f);
        }

        private void SpawnSupportWard(CombatUnit owner, int summonId, string name, int hits, float reduction, float radius)
        {
            if (_spawnHandler == null) return;
            float bonusMult = _summonStatMult[owner.Team];
            int scaledHits = Mathf.Max(1, Mathf.RoundToInt(hits * owner.StarMult.Hp * bonusMult) + _summonExtraHits[owner.Team]);

            var def = new UnityUnitDef
            {
                id = summonId,
                name = name,
                cost = 1,
                hp = scaledHits,
                atk = 0,
                immovable = true,
                canNormalAttack = false,
                mirrorHits = scaledHits,
                mirrorReduction = reduction,
                mirrorProtectRadius = radius,
                footprintW = 1,
                footprintH = 1,
            };
            var actor = _spawnHandler(summonId, 0, owner.Team, owner.X, owner.Y, def);
            if (actor != null && owner.Actor != null) actor.InheritOwnerScale(owner.Actor, owner.Star);
            var cu = CreateCombatUnit(def, 1, owner.Team, owner.X, owner.Y, actor, isSummon: true, isHitCount: true, isSupport: true);
            cu.OwnerUid = owner.Uid;
            cu.SummonOwner = owner;
            cu.ProtectHitsLeft = scaledHits;
            cu.ProtectReduction = reduction;
            cu.ProtectRadius = radius;
            _units.Add(cu);
            SummonsSpawned++;
        }

        private CombatUnit SpawnSummonForUnit(CombatUnit owner, int summonId, string name, float hp, float atk, bool isHitCount, float atkInt, float range, bool isSummonFlag = true)
        {
            if (_spawnHandler == null) return null;
            float bonusMult = isSummonFlag ? _summonStatMult[owner.Team] : 1f;
            int extraH = isSummonFlag ? _summonExtraHits[owner.Team] : 0;
            float finalHp = isHitCount ? Mathf.Max(1f, Mathf.Round(hp * owner.StarMult.Hp * bonusMult) + extraH) : Mathf.Max(100f, Mathf.Round(hp * owner.StarMult.Hp * bonusMult));
            float finalAtk = Mathf.Round(atk * owner.StarMult.Atk * bonusMult);

            float sx = Mathf.Clamp(owner.X + (owner.Team == 0 ? 0.55f : -0.55f), 0.5f, ArknightsArenaBuilder.ArenaWidth - 0.5f);
            float sy = Mathf.Clamp(owner.Y + UnityEngine.Random.Range(-0.45f, 0.45f), 0.5f, ArknightsArenaBuilder.ArenaHeight - 0.5f);

            var def = new UnityUnitDef
            {
                id = summonId,
                name = name,
                cost = 1,
                hp = finalHp,
                atk = finalAtk,
                def = 100f,
                res = 20f,
                attackInterval = atkInt,
                moveSpeed = 0.85f,
                range = range,
                damageType = "physical",
                canNormalAttack = finalAtk > 0f,
                footprintW = 1,
                footprintH = 1,
            };
            var actor = _spawnHandler(summonId, 0, owner.Team, sx, sy, def);
            if (actor != null)
            {
                if (owner.Actor != null && summonId != 930) actor.InheritOwnerScale(owner.Actor, owner.Star);
                else actor.SetSummonVisualStar(owner.Star);
            }
            var cu = CreateCombatUnit(def, 1, owner.Team, sx, sy, actor, isSummon: isSummonFlag, isHitCount: isHitCount, isSupport: false);
            cu.Star = owner.Star;
            cu.OwnerUid = owner.Uid;
            cu.SummonOwner = owner;
            _units.Add(cu);
            SummonsSpawned++;
            return cu;
        }

        private void StepProjectiles(float dt)
        {
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                var p = _projectiles[i];
                float step = Mathf.Sqrt(p.Vx * p.Vx + p.Vy * p.Vy) * dt;
                p.X += p.Vx * dt;
                p.Y += p.Vy * dt;
                p.Age += dt;
                p.DistanceLeft -= step;

                float decayMult = Mathf.Max(0.30f, 1f - 0.70f * (p.Age / Mathf.Max(1f, p.MaxAge)));
                float decayT = Mathf.Clamp01((decayMult - 0.30f) / 0.70f);
                float visualScale = Mathf.Lerp(0.48f, 1.00f, decayT);
                float effBlast = p.BlastRadius * Mathf.Lerp(0.55f, 1f, decayT);
                float effCol = p.CollisionRadius * Mathf.Lerp(0.65f, 1f, decayT);

                CombatUnit hit = null;
                foreach (var e in GetLivingCombatUnits(1 - p.Team))
                {
                    if (!e.Flying && e.InvulnTimer <= 0f && Hypot(p.X - e.X, p.Y - e.Y) <= effCol + e.HitRadius)
                    {
                        hit = e;
                        break;
                    }
                }

                if (hit != null)
                {
                    CombatUnit caster = FindByUid(p.OwnerUid);
                    foreach (var bt in GetLivingCombatUnits(1 - p.Team))
                    {
                        if (Hypot(p.X - bt.X, p.Y - bt.Y) <= effBlast + bt.HitRadius)
                        {
                            ApplyDamage(caster, bt, p.Damage * decayMult, "arts");
                            ApplyElemental(caster, bt, "burn", p.BurnBuildup * decayMult, p.Team);
                        }
                    }
                    if (_vfx != null) _vfx.DetonateEvokerFireball(p.VfxId, ArknightsArenaBuilder.ArenaToWorld(p.X, p.Y, 0.46f), effBlast, visualScale, p.Star);
                    _projectiles.RemoveAt(i);
                    continue;
                }

                if (p.DistanceLeft <= 0f || p.X < 0f || p.X > ArknightsArenaBuilder.ArenaWidth || p.Y < 0f || p.Y > ArknightsArenaBuilder.ArenaHeight)
                {
                    if (_vfx != null) _vfx.DissipateEvokerFireball(p.VfxId);
                    _projectiles.RemoveAt(i);
                    continue;
                }

                if (_vfx != null)
                {
                    _vfx.UpdateEvokerFireball(p.VfxId, ArknightsArenaBuilder.ArenaToWorld(p.X, p.Y, 0.54f), visualScale, decayMult);
                }
            }
        }

        private void StepDelayedStrikes(float dt)
        {
            for (int i = _delayedStrikes.Count - 1; i >= 0; i--)
            {
                var ds = _delayedStrikes[i];
                ds.Timer -= dt;
                if (ds.Timer <= 0f)
                {
                    CombatUnit caster = FindByUid(ds.OwnerUid);
                    foreach (var e in GetLivingCombatUnits(1 - ds.Team))
                    {
                        if ((!e.Flying || ds.CanHitAir) && Hypot(ds.X - e.X, ds.Y - e.Y) <= ds.Radius + e.HitRadius)
                        {
                            ApplyDamage(caster, e, ds.Damage, ds.DamageType, sourceless: ds.OwnerUid == 0);
                            if (ds.StunDuration > 0f) ApplyControlStun(e, ds.StunDuration, isFreeze: false, source: caster);
                            if (!string.IsNullOrEmpty(ds.ElemType) && ds.ElemBuildup > 0f) ApplyElemental(caster, e, ds.ElemType, ds.ElemBuildup, ds.Team);
                            if (ds.VfxKey == "victoria_cannon")
                            {
                                e.MarkedByCannon = true;
                                // #47 访问团术师: cannon hit shreds 15 RES permanently & adds +1*s 扩散 per enemy hit (cap 6*s)
                                if (CanTeamStack(ds.Team))
                                {
                                    for (int ci = 0; ci < _units.Count; ci++)
                                    {
                                        var c47 = _units[ci];
                                        if (!c47.Dead && c47.Team == ds.Team && c47.Def.id == 47)
                                        {
                                            e.PermResShred = Mathf.Min(350f, e.PermResShred + 15f);
                                            int s = StrongholdUnitTraitCatalog.ScaleValue(1, c47.Star);
                                            AddUnitTraitStack(c47, "扩散", 1 * s, 6 * s, "vic_caster_diff");
                                        }
                                    }
                                }
                            }
                        }
                    }
                    // #44 访问团新兵: cannon landing grants active traits +1*s (cap 4*s)
                    if (ds.VfxKey == "victoria_cannon" && CanTeamStack(ds.Team))
                    {
                        for (int ri = 0; ri < _units.Count; ri++)
                        {
                            var r44 = _units[ri];
                            if (!r44.Dead && r44.Team == ds.Team && r44.Def.id == 44)
                            {
                                int s = StrongholdUnitTraitCatalog.ScaleValue(1, r44.Star);
                                AddUnitActiveTraitsStack(r44, 1 * s, 4 * s, "vic_recruit");
                            }
                        }
                    }
                    // 8维多利亚: allies inside cannon blast zone gain DR for 5s
                    if (ds.VfxKey == "victoria_cannon" && _cannonAllyDr[ds.Team] > 0f)
                    {
                        foreach (var al in GetLivingCombatUnits(ds.Team))
                        {
                            if (Hypot(ds.X - al.X, ds.Y - al.Y) <= ds.Radius + al.HitRadius)
                            {
                                al.CannonDmgRedValue = Mathf.Max(al.CannonDmgRedValue, _cannonAllyDr[ds.Team]);
                                al.CannonDmgRedTimer = 5.0f;
                            }
                        }
                    }
                    if (_vfx != null) _vfx.PlaySkillVfx(ds.VfxKey, ArknightsArenaBuilder.ArenaToWorld(ds.X, ds.Y), ArknightsArenaBuilder.ArenaToWorld(ds.X, ds.Y), ds.Radius, ds.Color, 0.45f);
                    _delayedStrikes.RemoveAt(i);
                }
            }
        }

        private void CheckBattleOutcome()
        {
            int leftAlive = 0;
            int rightAlive = 0;
            foreach (var u in _units)
            {
                if (u.Dead || u.IsSupportObject || u.IsUntargetableSupport) continue;
                if (u.Team == 0) leftAlive++;
                else rightAlive++;
            }
            if (leftAlive == 0 || rightAlive == 0)
            {
                IsFinished = true;
                PlayerWon = leftAlive > 0 && rightAlive == 0;
                SurvivingAllies = leftAlive;
                SurvivingEnemies = rightAlive;
            }
        }

        private CombatUnit PickBestTarget(CombatUnit attacker)
        {
            CombatUnit best = null;
            float bestScore = float.MaxValue;
            // Pass 1: standard rules (reveal stealth within 1.25 tiles)
            foreach (var e in _units)
            {
                if (e.Dead || e.IsSupportObject || e.IsUntargetableSupport || e.InvulnTimer > 0f || e.Team == attacker.Team) continue;
                float d = Dist(attacker, e);
                if (e.Stealthed && !e.Blocked && d > 1.25f) continue;
                if (!attacker.CanHitAir && e.Flying) continue;

                float score = d;
                if (attacker.PreferAirTarget && e.Flying) score -= 50f;
                if (attacker.TargetRule == "lowest_hp_ratio") score = (e.Hp / e.MaxHp) * 100f + d * 0.01f;
                else if (attacker.TargetRule == "highest_atk") score = -e.Atk + d * 0.01f;
                else if (attacker.TargetRule == "highest_def") score = -e.Armor + d * 0.01f;
                else score -= e.TauntLevel * 40f;

                if (score < bestScore) { bestScore = score; best = e; }
            }
            if (best != null) return best;

            // Pass 2: anti-stalemate fallback when only flying/stealthed enemies remain
            foreach (var e in _units)
            {
                if (e.Dead || e.IsSupportObject || e.IsUntargetableSupport || e.InvulnTimer > 0f || e.Team == attacker.Team) continue;
                float d = Dist(attacker, e);
                if (d < bestScore) { bestScore = d; best = e; }
            }
            return best;
        }

        private CombatUnit FindByUid(int uid)
        {
            foreach (var u in _units) if (u.Uid == uid) return u;
            return null;
        }

        private List<CombatUnit> GetLivingCombatUnits(int team)
        {
            var list = new List<CombatUnit>();
            foreach (var u in _units)
            {
                if (!u.Dead && !u.IsSupportObject && u.Team == team) list.Add(u);
            }
            return list;
        }

        private static UnityUnitDef CloneDefWithStar(UnityUnitDef src, int star)
        {
            return new UnityUnitDef
            {
                id = src.id,
                name = src.name,
                cost = src.cost,
                hp = src.hp,
                atk = src.atk,
                def = src.def,
                res = src.res,
                attackInterval = src.attackInterval,
                moveSpeed = src.moveSpeed,
                range = src.range,
                damageType = src.damageType,
                footprintW = src.footprintW,
                footprintH = src.footprintH,
                avatarResource = src.avatarResource,
                skelResource = src.skelResource,
                atlasResource = src.atlasResource,
                textureResources = src.textureResources,
                factions = src.factions,
                classes = src.classes,
            };
        }

        private static bool HasFaction(CombatUnit u, string name)
        {
            if (u.Def.factions == null) return false;
            foreach (var f in u.Def.factions) if (f == name) return true;
            return false;
        }

        private static bool HasClass(CombatUnit u, string name)
        {
            if (u.Def.classes == null) return false;
            foreach (var c in u.Def.classes) if (c == name) return true;
            return false;
        }

        private static float Hypot(float dx, float dy)
        {
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private static float Dist(CombatUnit a, CombatUnit b)
        {
            return Mathf.Max(0f, Hypot(a.X - b.X, a.Y - b.Y) - a.HitRadius - b.HitRadius);
        }

        // ==================== AvA Spectator / Referee Interventions ====================
        public int ApplyInterventionStim(int team, float aspdBonus = 0.40f, float duration = 6.0f, float shieldRatio = 0.20f)
        {
            if (IsFinished) return 0;
            int count = 0;
            for (int i = 0; i < _units.Count; i++)
            {
                var u = _units[i];
                if (u.Dead || u.IsSupportObject || u.Team != team) continue;
                u.IntervAspdBuffBonus = Mathf.Max(u.IntervAspdBuffBonus, aspdBonus);
                u.IntervAspdBuffTimer = Mathf.Max(u.IntervAspdBuffTimer, duration);
                if (!u.IsHitCount && shieldRatio > 0f)
                {
                    float addShield = Mathf.Round(u.MaxHp * shieldRatio);
                    u.MaxShieldHp += addShield;
                    u.ShieldHp += addShield;
                }
                if (_vfx != null)
                {
                    _vfx.SpawnImpactRing(WorldPos(u), new Color(0.26f, 0.94f, 0.80f), 1.35f, 0.55f);
                }
                count++;
            }
            return count;
        }

        public string ApplyInterventionLightning(int targetTeam, float trueDmgRatio = 0.18f, float stunSec = 3.0f)
        {
            if (IsFinished) return "";
            CombatUnit best = null;
            float bestAtk = -1f;
            for (int i = 0; i < _units.Count; i++)
            {
                var u = _units[i];
                if (u.Dead || u.IsSupportObject || u.IsUntargetableSupport || u.Team != targetTeam) continue;
                if (u.Atk > bestAtk) { bestAtk = u.Atk; best = u; }
            }
            if (best == null) return "";
            float dmg = best.IsHitCount ? 2f : Mathf.Max(80f, Mathf.Round(best.MaxHp * trueDmgRatio));
            ApplyDamage(null, best, dmg, "true", sourceless: true, ignoreMirror: true);
            if (!best.Dead) ApplyControlStun(best, stunSec, isFreeze: false, source: null);
            if (_vfx != null)
            {
                _vfx.PlaySkillVfx("victoria_cannon", WorldPos(best), WorldPos(best), 1.6f, new Color(1.00f, 0.86f, 0.24f), 0.55f);
                _vfx.SpawnImpactRing(WorldPos(best), new Color(1.00f, 0.34f, 0.36f), 2.1f, 0.60f);
            }
            CheckBattleOutcome();
            return best.Def != null ? best.Def.name : "敌方核心";
        }

        public int ApplyInterventionFrostWave(int targetTeam, float coldSec = 4.0f, float freezeSec = 1.6f)
        {
            if (IsFinished) return 0;
            int count = 0;
            for (int i = 0; i < _units.Count; i++)
            {
                var u = _units[i];
                if (u.Dead || u.IsSupportObject || u.IsUntargetableSupport || u.Team != targetTeam) continue;
                ApplyCold(u, coldSec);
                ApplyControlStun(u, freezeSec, isFreeze: true, source: null);
                if (_vfx != null)
                {
                    _vfx.PlaySkillVfx("frostnova_ring", WorldPos(u), WorldPos(u), 1.15f, new Color(0.36f, 0.86f, 1.00f), 0.50f);
                }
                count++;
            }
            return count;
        }

        private static Vector3 WorldPos(CombatUnit u)
        {
            return ArknightsArenaBuilder.ArenaToWorld(u.X, u.Y);
        }
    }
}
