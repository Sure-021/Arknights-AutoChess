using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ArknightsAutoChess
{
    /// <summary>
    /// Connects the Stronghold Protocol (卫戍协议) HUD, 3D Bench, 16x10 battlefield,
    /// Spine 3.8 unit/summon standees, and the full ArknightsCombatEngine simulation.
    /// </summary>
    public class BattleDemoController : MonoBehaviour
    {
        private class OwnedUnit
        {
            public int Uid;
            public UnityUnitDef Def;
            public SpineUnitActor Actor;
            public int Star = 1;
            public bool IsBench;
            public int BenchSlot = -1;
            public float HomeX;
            public float HomeY;
            public int PaidGold;
        }

        private class EnemyPreview
        {
            public UnityUnitDef Def;
            public SpineUnitActor Actor;
            public int Star = 1;
            public float X;
            public float Y;
        }

        private sealed class ShopSlotState
        {
            public UnityUnitDef Unit;
            public bool Purchased;
        }

        private const int MaxRounds = 48;
        private const int MaxLevel = 10;
        private const int RefreshCost = 2;
        private const int XpBuyCost = 4;
        private const float PrepDuration = 60f;
        private const float TargetAspect16x9 = 16f / 9f;

        private const string PrefKey_Borderless = "ZCC_Borderless";
        private const string PrefKey_WinResPreset = "ZCC_WinResPreset";
        private const string PrefKey_DefaultSpeed = "ZCC_DefaultSpeed";
        private const string PrefKey_UncappedMode = "ZCC_UncappedMode";
        private const string PrefKey_Difficulty = "ZCC_Difficulty";
        private static readonly int[] WindowPresetWidths = { 1280, 1600, 1920, 2560, 3840 };
        private static readonly int[] WindowPresetHeights = { 720, 900, 1080, 1440, 2160 };

        private static int GetDefaultWindowResPreset()
        {
            int sw = Display.main.systemWidth;
            int sh = Display.main.systemHeight;
            if (sw >= 3840 && sh >= 2160) return 3; // 4K monitor -> comfortable 2K windowed default (4K selectable + native borderless)
            if (sw >= 2560 && sh >= 1440) return 2; // 2K monitor -> comfortable 1080p windowed default (2K selectable + native borderless)
            if (sw >= 1920 && sh >= 1080) return 1; // 1080p monitor -> 900p windowed default
            return 0;
        }

        private static float GetUiPixelScale()
        {
            return Mathf.Max(0.75f, Screen.height / 1080f);
        }

        private Camera _letterboxClearCam;
        private int _lastViewportW = -1;
        private int _lastViewportH = -1;
        private bool _lastFullscreen;
        private bool _isBorderlessMode;
        private int _windowResPreset;
        private float _defaultCombatSpeed = 1f;
        private bool _uncappedStacksMode;
        private int _difficultyIndex = 1; // 1 = 困难 (default baseline)
        private readonly PvAConfig _pvaConfig = new PvAConfig();
        private PvABotController _pvaBot;
        private PvABotController _avaBlueBot;
        private PvABotController _avaRedBot;
        private readonly SharedCardPool _sharedPool = new SharedCardPool();
        private LobbyTournamentManager _lobby;
        private int _preferredFeaturedSeat;
        private readonly AvAMatchManager _avaMatch = new AvAMatchManager();
        private bool _avaWaitingModal;
        private string _lastPvARoundOutcome = "第 1 回合开局";
        private string _lastAvABlueOutcome = "第 1 回合开局";
        private string _lastAvARedOutcome = "第 1 回合开局";
        private float _resizeDebounceTimer = -1f;
        public bool IsBorderlessMode => _isBorderlessMode;
        public int WindowResPreset => _windowResPreset;
        public float DefaultCombatSpeed => _defaultCombatSpeed;
        public bool IsUncappedStacksMode => _uncappedStacksMode;
        public int DifficultyIndex => _difficultyIndex;
        public bool IsPvAMode => _pvaConfig.IsPvAMode;
        public bool IsAvAMode => _pvaConfig.IsAvAMode;
        public bool IsEightPlayerLobby => (IsPvAMode || IsAvAMode) && _pvaConfig.EightPlayerLobby;
        public PvAConfig PvAConfig => _pvaConfig;
        public PvABotController PvABot => _pvaBot;
        public PvABotController AvABlueBot => _avaBlueBot;
        public PvABotController AvARedBot => _avaRedBot;
        public AvAMatchManager AvAMatch => _avaMatch;
        public SharedCardPool SharedPool => _sharedPool;
        public LobbyTournamentManager Lobby => _lobby;

        private static readonly int[] XpToNext = { 0, 2, 4, 8, 12, 20, 32, 48, 68, 84, 0 };
        private static readonly int[][] ShopOdds =
        {
            new[] { 100, 0, 0, 0, 0 },
            new[] { 100, 0, 0, 0, 0 },
            new[] { 100, 0, 0, 0, 0 },
            new[] { 75, 25, 0, 0, 0 },
            new[] { 55, 30, 15, 0, 0 },
            new[] { 45, 33, 20, 2, 0 },
            new[] { 30, 40, 25, 5, 0 },
            new[] { 19, 30, 40, 10, 1 },
            new[] { 18, 25, 32, 22, 3 },
            new[] { 10, 17, 25, 33, 15 },
            new[] { 5, 10, 20, 40, 25 },
        };

        private UnityRosterRoot _roster;
        private readonly Dictionary<int, UnityUnitDef> _byId = new Dictionary<int, UnityUnitDef>();
        private readonly Dictionary<string, UnityAltFormDef> _altFormsBySlug = new Dictionary<string, UnityAltFormDef>();
        private readonly Dictionary<int, UnitySummonDef> _summonsById = new Dictionary<int, UnitySummonDef>();
        private readonly List<UnityUnitDef>[] _byCost = new List<UnityUnitDef>[6];
        private readonly List<OwnedUnit> _ownedUnits = new List<OwnedUnit>();
        private readonly List<EnemyPreview> _enemies = new List<EnemyPreview>();
        private readonly List<SpineUnitActor> _runtimeTempActors = new List<SpineUnitActor>();
        private readonly ShopSlotState[] _shopSlots = new ShopSlotState[5];

        private readonly ArknightsCombatEngine _engine = new ArknightsCombatEngine();
        private VfxManager _vfx;
        private ArenaAudioManager _audio;
        private StrongholdHudBuilder _hud;
        private Transform _unitsRoot;

        private int _nextUid = 1;
        private int _round = 1;
        private int _playerHp = 100;
        private int _gold = 1;
        private int _level = 1;
        private int _xp;
        private bool _shopFrozen;
        private bool _isCombatPhase;
        private bool _inTitleScreen;
        private bool _inIntroTransition;
        private float _introTimer;
        private const float IntroCamDuration = 0.72f;
        private Vector3 _introCamStartPos;
        private Quaternion _introCamStartRot;
        private float _introCamStartFov = 46f;
        private static readonly Vector3 GameplayCamPos = new Vector3(ArknightsArenaBuilder.ArenaWidth * 0.5f, 15.4f, -9.1f);
        private static readonly Vector3 GameplayCamLookAt = new Vector3(ArknightsArenaBuilder.ArenaWidth * 0.5f, 0f, 2.55f);
        private bool _showcaseMode;
        private bool _gameEnded;
        private bool _victory;
        private float _prepTimer = PrepDuration;
        private int _lastPrepCountdownSec = 11;
        private float _camShakeTimer;
        private float _camShakeDuration;
        private float _camShakeIntensity;
        private Vector3 _camRestPos;
        private bool _camRestCaptured;
        private float _speedMult = 1f;
        private string _statusNotice = "";
        private float _noticeTimer;

        private OwnedUnit _selectedUnit;
        private OwnedUnit _draggingUnit;
        private bool _wasDragMoved;
        private Vector2 _dragStartScreenPos;
        private SpineUnitActor _rangePreviewActor;
        private Vector3 _dragRangePreviewPos;
        private bool _hasDragRangePreviewPos;
        private GameObject _rangeRingRoot;
        private Transform _rangeFillTf;
        private MeshFilter _rangeOutlineMf;
        private MeshFilter _rangeGlowMf;
        private Material _rangeFillMat;
        private Material _rangeOutlineMat;
        private Material _rangeGlowMat;
        private float _rangeLastBuiltRadius = -1f;
        private bool _rangeLastIsEnemy;
        private int _uiRefreshTimerFrame;
        private readonly List<CombatStatEntry> _statsBuffer = new List<CombatStatEntry>();
        private float _statsRefreshTimer;
        private bool _worldUnitHovered;
        private readonly UnitHoverInfo _hoverInfoBuffer = new UnitHoverInfo();

        // Stronghold Protocol 999-stack & Economy Pacts state
        private readonly Dictionary<string, int> _traitStacks = new Dictionary<string, int>();
        private bool _traitHudDirty;
        private int _visionGoldMilestones;
        private bool _vision80Unlocked;
        private bool _vision150Unlocked;
        private int _miracleGoldMilestones;
        private bool _miracle100Unlocked;
        private bool _nextRefreshFree;
        private int _boughtThisRound;
        private int _soldThisRound;
        private int _soldLastRound;
        private int _totalTradesRun;
        private int _pendingHaroldsCannonVolleys;
        private int _lastNetherseaZoneCount;
        private string _currentWaveTheme = "";
        private float _currentWaveHpMult = 1f;
        private float _currentWaveAtkMult = 1f;

        private static readonly int[] ReunionPoolIds = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };
        private static readonly int[] UrsusLowCostIds = { 52, 53, 54, 55 };

        private static int GetMergeCopyCount(int unitId) => unitId == 65 ? 2 : 3;

        public ArknightsCombatEngine Engine => _engine;

        public int ActiveActorCount
        {
            get
            {
                int cnt = 0;
                foreach (var u in _ownedUnits) if (!u.IsBench && u.Actor != null && !u.Actor.IsDead) cnt++;
                foreach (var e in _enemies) if (e.Actor != null && !e.Actor.IsDead) cnt++;
                foreach (var s in _runtimeTempActors) if (s != null && !s.IsDead) cnt++;
                return cnt;
            }
        }

        public int BenchCount
        {
            get
            {
                int cnt = 0;
                foreach (var u in _ownedUnits) if (u.IsBench) cnt++;
                return cnt;
            }
        }

        public int DeployedPop
        {
            get
            {
                int pop = 0;
                foreach (var u in _ownedUnits) if (!u.IsBench) pop += Mathf.Max(1, u.Def.pop);
                return pop;
            }
        }

        public string CurrentPhase => _isCombatPhase ? "combat" : (_gameEnded ? "ended" : "prep");

        private void Awake()
        {
            ArknightsArenaBuilder.BuildArenaInScene();
            _vfx = GetComponent<VfxManager>();
            if (_vfx == null) _vfx = gameObject.AddComponent<VfxManager>();
            _audio = GetComponent<ArenaAudioManager>();
            if (_audio == null) _audio = gameObject.AddComponent<ArenaAudioManager>();
            _hud = GetComponent<StrongholdHudBuilder>();
            if (_hud == null) _hud = gameObject.AddComponent<StrongholdHudBuilder>();
            _hud.EnsureBuilt();

            _hud.OnBuyShopSlot += BuyShopSlot;
            _hud.OnRefreshShop += () => RefreshShop(false);
            _hud.OnToggleFreeze += ToggleFreeze;
            _hud.OnBuyXp += BuyXp;
            _hud.OnToggleReady += HandleReadyOrRestart;
            _hud.OnToggleSpeed += ToggleSpeed;
            _hud.OnToggleMute += ToggleMute;
            _hud.OnToggleDisplayMode += ToggleDisplayMode;
            _hud.OnSetDisplayMode += borderless => SetDisplayMode(borderless, true);
            _hud.OnSetWindowResPreset += SetWindowResPreset;
            _hud.OnSetMasterVolume += SetMasterVolume;
            _hud.OnSetSfxVolume += SetSfxVolume;
            _hud.OnSetDefaultSpeed += SetDefaultCombatSpeed;
            _hud.OnTestAudio += () => _audio?.PlayTestChime();
            _hud.OnResetSettings += ResetSettingsToDefaults;
            _hud.OnSetUncappedStacksMode += SetUncappedStacksMode;
            _hud.OnSetDifficulty += SetDifficulty;
            _hud.OnSetPvAMode += SetPvAMode;
            _hud.OnSetGameMode += SetGameModeIndex;
            _hud.OnSetUseOfflineBot += SetUseOfflineBot;
            _hud.OnSetAvABlackWhistle += SetAvABlackWhistleEnabled;
            _hud.OnSavePvAConfig += SavePvAConfig;
            _hud.OnTestPvAConnection += (draft, cb) => StartCoroutine(PvAAiClient.TestConnection(draft, cb));
            _hud.OnAvAAskStrategy += HandleAvAAskStrategy;
            _hud.OnAvAConfirmPreMatch += ConfirmAvAPreMatch;
            _hud.OnAvASetRoundBet += HandleAvASetRoundBet;
            _hud.OnAvAClaimBailout += HandleAvAClaimBailout;
            _hud.OnAvATriggerIntervention += HandleAvATriggerIntervention;
            _hud.OnAvAChangeSupportSide += side => { _avaMatch.SupportTargetSide = side; RefreshAvAHudOnly(); };
            _hud.OnAvACheckpointKeep += HandleAvACheckpointKeep;
            _hud.OnAvACheckpointAdd += HandleAvACheckpointAdd;
            _hud.OnAvACheckpointSwitch += HandleAvACheckpointSwitch;
            _hud.OnAvASendSpectatorMessage += HandleAvASendSpectatorMessage;
            _hud.OnSetEightPlayerLobby += SetEightPlayerLobby;
            _hud.OnLobbySelectSeat += HandleLobbySelectSeat;
            _hud.OnLobbyAskInterview += HandleLobbyAskInterview;
            _hud.OnLobbyConfirmPreMatch += ConfirmLobby8PreMatch;
            _hud.OnLobbyCheckpointSwitchSeat += HandleLobbyCheckpointSwitchSeat;
            _hud.OnSellSelected += SellSelectedUnit;
            _hud.OnStartGameFromTitle += StartGameFromTitle;
            _hud.OnReturnToTitle += EnterTitleScreen;
            _hud.OnExitApplication += QuitApp;
            _hud.OnQuit += QuitApp;

            int defaultResPreset = GetDefaultWindowResPreset();
            _windowResPreset = Mathf.Clamp(PlayerPrefs.GetInt(PrefKey_WinResPreset, defaultResPreset), 0, WindowPresetWidths.Length - 1);
            float savedSpd = PlayerPrefs.GetFloat(PrefKey_DefaultSpeed, 1f);
            _defaultCombatSpeed = savedSpd >= 3.5f ? 4f : (savedSpd >= 1.5f ? 2f : 1f);
            _uncappedStacksMode = PlayerPrefs.GetInt(PrefKey_UncappedMode, 0) != 0;
            StrongholdTraitCatalog.UncappedStacksMode = _uncappedStacksMode;
            _difficultyIndex = Mathf.Clamp(PlayerPrefs.GetInt(PrefKey_Difficulty, 1), 0, 3);

            int savedBorderless = PlayerPrefs.GetInt(PrefKey_Borderless, -1);
#if UNITY_EDITOR
            _isBorderlessMode = savedBorderless != 0;
#else
            _isBorderlessMode = savedBorderless >= 0
                ? (savedBorderless != 0)
                : (Screen.fullScreenMode != FullScreenMode.Windowed);
            ApplyDisplayResolution(_isBorderlessMode, _windowResPreset);
#endif
            _hud.SetAudioMuted(_audio.Muted);
            _hud.SetDisplayMode(_isBorderlessMode);
            _hud.SetUncappedStacksMode(_uncappedStacksMode);
            _hud.SetDifficulty(_difficultyIndex);
            _pvaConfig.LoadFromPrefs();
            _hud.ApplyPvAConfigSnapshot(_pvaConfig);
            PushSettingsSnapshotToHud();

            var ur = GameObject.Find("UnitsRoot");
            _unitsRoot = ur != null ? ur.transform : new GameObject("UnitsRoot").transform;

            for (int c = 1; c <= 5; c++) _byCost[c] = new List<UnityUnitDef>();
            for (int i = 0; i < 5; i++) _shopSlots[i] = new ShopSlotState();

            var jsonAsset = Resources.Load<TextAsset>("Data/unity_roster");
            if (jsonAsset != null)
            {
                _roster = JsonUtility.FromJson<UnityRosterRoot>(jsonAsset.text);
                if (_roster != null && _roster.units != null)
                {
                    foreach (var u in _roster.units)
                    {
                        _byId[u.id] = u;
                        int c = Mathf.Clamp(u.cost, 1, 5);
                        _byCost[c].Add(u);
                    }
                    _hud.SetCompendiumUnits(_roster.units);
                }
                if (_roster != null && _roster.altForms != null)
                {
                    foreach (var af in _roster.altForms)
                    {
                        if (!string.IsNullOrEmpty(af.slug)) _altFormsBySlug[af.slug] = af;
                    }
                }
                if (_roster != null && _roster.summons != null)
                {
                    foreach (var sm in _roster.summons)
                    {
                        _summonsById[sm.id] = sm;
                    }
                }
            }

            _pvaBot = new PvABotController(this, _byId, _byCost, _unitsRoot, _vfx, _audio, teamIndex: 1);
            _pvaBot.OnBoardVisualsChanged += () =>
            {
                if (IsPvAMode && _hud != null && !_inTitleScreen)
                    _hud.RefreshPvAOpponentPanel(_pvaBot, _pvaConfig.GetSideConfig(0), _isCombatPhase);
            };
            _pvaBot.OnTrashTalkUpdated += (line, mood, actNote) =>
            {
                if (IsPvAMode && _hud != null && !_inTitleScreen)
                    _hud.RefreshPvAOpponentPanel(_pvaBot, _pvaConfig.GetSideConfig(0), _isCombatPhase);
            };

            _avaBlueBot = new PvABotController(this, _byId, _byCost, _unitsRoot, _vfx, _audio, teamIndex: 0, personaOverride: _pvaConfig.BluePersonaIndex);
            _avaRedBot = new PvABotController(this, _byId, _byCost, _unitsRoot, _vfx, _audio, teamIndex: 1, personaOverride: _pvaConfig.RedPersonaIndex);
            System.Action avaChanged = () =>
            {
                if (IsAvAMode && _hud != null && !_inTitleScreen)
                {
                    _avaMatch.UpdateLiveOdds(_avaBlueBot, _avaRedBot);
                    _hud.RefreshAvAHud(_round, _isCombatPhase, _avaBlueBot, _avaRedBot, _avaMatch, _pvaConfig);
                }
            };
            _avaBlueBot.OnBoardVisualsChanged += avaChanged;
            _avaRedBot.OnBoardVisualsChanged += avaChanged;
            _avaBlueBot.OnTrashTalkUpdated += (l, m, a) => avaChanged();
            _avaRedBot.OnTrashTalkUpdated += (l, m, a) => avaChanged();

            _lobby = new LobbyTournamentManager(this, _byId, _byCost, _unitsRoot, _vfx, _audio);
            _lobby.OnLobbyStateChanged += () =>
            {
                if (IsEightPlayerLobby && _hud != null && !_inTitleScreen)
                {
                    if (IsAvAMode)
                    {
                        var f = _lobby.GetFeaturedPairing();
                        _avaMatch.UpdateLiveOdds(f?.SeatA?.Bot, f?.SeatB?.Bot);
                        _hud.RefreshAvAHud(_round, _isCombatPhase, f?.SeatA?.Bot, f?.SeatB?.Bot, _avaMatch, _pvaConfig);
                    }
                    _hud.RefreshLobbyHud(_lobby, _playerHp, _level, _gold, _avaMatch, IsAvAMode);
                }
            };

            EnforceAspect16x9(true);
        }

        private void Start()
        {
            EnterTitleScreen();
        }

        public void EnterTitleScreen()
        {
            _inTitleScreen = true;
            _inIntroTransition = false;
            _introTimer = 0f;
            _isCombatPhase = false;
            _gameEnded = false;
            _showcaseMode = false;
            _speedMult = 1f;
            Time.timeScale = 1f;
            _selectedUnit = null;
            _draggingUnit = null;
            _rangePreviewActor = null;
            _hasDragRangePreviewPos = false;
            _camShakeTimer = 0f;
            if (_pvaBot != null) _pvaBot.CancelTurnCoroutine();
            if (_avaBlueBot != null) _avaBlueBot.CancelTurnCoroutine();
            if (_avaRedBot != null) _avaRedBot.CancelTurnCoroutine();
            if (_lobby != null) _lobby.CancelAllCoroutines();
            _avaWaitingModal = false;
            ClearAllActors();
            _engine.ClearStats();
            _statsBuffer.Clear();
            if (_vfx != null) _vfx.ClearTemporaryVfx();
            if (ArenaStageDirector.Instance != null)
            {
                ArenaStageDirector.Instance.SetArenaState(false, false, false);
            }
            if (_hud != null)
            {
                _hud.HideAllUnitTooltips();
                _hud.HidePrepCountdownEmphasis();
                _hud.SetPvAHudVisible(false);
                _hud.SetAvAHudVisible(false);
                _hud.CloseAvAFirstPerson();
                _hud.SetEightPlayerLobbyVisible(false, false);
                _hud.HideAllAvAModals();
                _hud.HideAllLobbyModals();
                _hud.SetTitleScreenVisible(true);
                _hud.SetAudioMuted(_audio != null && _audio.Muted);
                _hud.SetDisplayMode(_isBorderlessMode);
                _hud.ApplyPvAConfigSnapshot(_pvaConfig);
                PushSettingsSnapshotToHud();
            }
        }

        public void StartGameFromTitle()
        {
            if (_inIntroTransition) return;
            _hud?.CloseAllTitleModals();
            var cam = Camera.main;
            if (cam != null)
            {
                _introCamStartPos = cam.transform.position;
                _introCamStartRot = cam.transform.rotation;
                _introCamStartFov = cam.fieldOfView;
            }
            else
            {
                _introCamStartPos = GameplayCamPos;
                _introCamStartRot = Quaternion.LookRotation(GameplayCamLookAt - GameplayCamPos, Vector3.up);
                _introCamStartFov = 46f;
            }
            _inTitleScreen = false;
            _inIntroTransition = true;
            _introTimer = 0f;
            _audio?.PlayCombatStart();
            StartNewRun(playIntro: true);
        }

        public void StepIntroTransition(float elapsed)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                float u = Mathf.Clamp01(elapsed / IntroCamDuration);
                float ease = u < 0.5f ? 4f * u * u * u : 1f - Mathf.Pow(-2f * u + 2f, 3f) * 0.5f;
                Quaternion targetRot = Quaternion.LookRotation(GameplayCamLookAt - GameplayCamPos, Vector3.up);
                Vector3 pos = Vector3.Lerp(_introCamStartPos, GameplayCamPos, ease);
                pos.y += Mathf.Sin(u * Mathf.PI) * 0.30f;
                cam.transform.position = u >= 1f ? GameplayCamPos : pos;
                cam.transform.rotation = u >= 1f ? targetRot : Quaternion.Slerp(_introCamStartRot, targetRot, ease);
                cam.fieldOfView = Mathf.Lerp(_introCamStartFov, 46f, ease);
            }
            if (_hud != null) _hud.SetIntroProgress(elapsed);
            if (elapsed >= StrongholdHudBuilder.IntroTotalDuration)
            {
                _inIntroTransition = false;
            }
        }

        public void StartNewRun(bool playIntro = false)
        {
            _showcaseMode = false;
            ClearAllActors();
            _engine.ClearStats();
            _statsBuffer.Clear();
            _statsRefreshTimer = 0f;
            _worldUnitHovered = false;
            if (_hud != null)
            {
                _hud.HideAllUnitTooltips();
                _hud.CloseAvAFirstPerson();
            }
            _round = 1;
            _playerHp = 100;
            _gold = 1;
            _level = 1;
            _xp = 0;
            _shopFrozen = false;
            _isCombatPhase = false;
            _lastPrepCountdownSec = 11;
            if (_hud != null) _hud.HidePrepCountdownEmphasis();
            _gameEnded = false;
            _victory = false;
            _speedMult = _defaultCombatSpeed;
            Time.timeScale = _speedMult;
            _selectedUnit = null;
            _draggingUnit = null;
            _rangePreviewActor = null;
            _hasDragRangePreviewPos = false;

            _traitStacks.Clear();
            StrongholdTraitCatalog.UncappedStacksMode = _uncappedStacksMode;
            _visionGoldMilestones = 0;
            _vision80Unlocked = false;
            _vision150Unlocked = false;
            _miracleGoldMilestones = 0;
            _miracle100Unlocked = false;
            _nextRefreshFree = false;
            _boughtThisRound = 0;
            _soldThisRound = 0;
            _soldLastRound = 0;
            _totalTradesRun = 0;
            _pendingHaroldsCannonVolleys = 0;
            _lastNetherseaZoneCount = 0;
            _lastPvARoundOutcome = "第 1 回合开局";
            _lastAvABlueOutcome = "第 1 回合开局";
            _lastAvARedOutcome = "第 1 回合开局";
            _avaWaitingModal = false;
            _preferredFeaturedSeat = 0;
            if (IsEightPlayerLobby && _lobby != null)
            {
                _sharedPool.Initialize(_byId);
                _lobby.InitializeLobby(IsAvAMode, _sharedPool, _pvaConfig);
                if (IsAvAMode) _avaMatch.Reset();
            }
            else if (IsPvAMode && _pvaBot != null)
            {
                _pvaBot.ResetForNewMatch();
            }
            else if (IsAvAMode && _avaBlueBot != null && _avaRedBot != null)
            {
                _avaMatch.Reset();
                _avaBlueBot.ResetForNewMatch();
                _avaRedBot.ResetForNewMatch();
                _avaBlueBot.SetSideDisplayName(_pvaConfig.GetAvASideDisplayName(0));
                _avaRedBot.SetSideDisplayName(_pvaConfig.GetAvASideDisplayName(1));
                _avaMatch.UpdateLiveOdds(_avaBlueBot, _avaRedBot);
            }

            if (!playIntro)
            {
                var cam = Camera.main;
                if (cam != null)
                {
                    cam.transform.position = GameplayCamPos;
                    cam.transform.LookAt(GameplayCamLookAt);
                    cam.fieldOfView = 46f;
                }
                if (_hud != null) _hud.SetTitleScreenVisible(false);
            }

            if (IsEightPlayerLobby && IsAvAMode && _lobby != null)
            {
                _avaWaitingModal = true;
                _isCombatPhase = false;
                _prepTimer = PrepDuration;
                SetNotice("循环竞猜模式（8人共享卡池）：请选择看好的总冠军选手，开战前可采访热门选手！");
                RefreshHud();
                if (_hud != null) _hud.OpenLobby8PreMatchModal(_lobby, _avaMatch);
                if (playIntro && _hud != null) _hud.BeginBattlefieldIntro();
                return;
            }
            if (IsAvAMode && _avaBlueBot != null && _avaRedBot != null)
            {
                _avaWaitingModal = true;
                _isCombatPhase = false;
                _prepTimer = PrepDuration;
                SetNotice("1v1 竞猜模式赛前发布会：可先提问双方 AI 策略，再锁定全场冠军注单！");
                RefreshHud();
                if (_hud != null) _hud.OpenAvAPreMatchModal(_pvaConfig, _avaMatch);
                if (playIntro && _hud != null) _hud.BeginBattlefieldIntro();
                return;
            }

            EnterPrepPhase(true);
            if (IsPvAMode)
                SetNotice($"PvA 第 {StrongholdTraitCatalog.FormatRoundLabel(1)} 回合 · 对手【{_pvaConfig.GetDisplayLabel()}】正在备战部署！");
            else
                SetNotice($"回合 {StrongholdTraitCatalog.FormatRoundLabel(1)} 备战 · 来袭【{_currentWaveTheme}】· 在下方商店招募干员并部署至左半场");
            RefreshHud();
            if (_hud != null) _hud.RefreshCombatStats(_statsBuffer, false, _round, false);
            if (playIntro && _hud != null) _hud.BeginBattlefieldIntro();
        }

        /// <summary>
        /// Spawns the signature 6v6 patch showcase (内卫国度 + W锁头C4 + 深池塑能火球 + 雪怪冰冻 + 海嗣 + 言省)
        /// and immediately starts full combat so all mechanisms & summons can be tested in one click.
        /// </summary>
        public void StartMechanicsShowcase()
        {
            _showcaseMode = true;
            ClearAllActors();
            _isCombatPhase = false;
            _lastPrepCountdownSec = 11;
            if (_hud != null) _hud.HidePrepCountdownEmphasis();
            _gameEnded = false;
            _victory = false;
            _selectedUnit = null;
            _draggingUnit = null;
            _rangePreviewActor = null;
            _hasDragRangePreviewPos = false;

            int[] leftIds = { 56, 18, 29, 7, 4, 37 };
            float[,] leftPos = { { 5.5f, 3.5f }, { 5.5f, 6.5f }, { 4.5f, 5.5f }, { 2.5f, 2.5f }, { 1.5f, 5.5f }, { 1.5f, 7.5f } };
            for (int i = 0; i < leftIds.Length; i++) SpawnOwnedUnit(leftIds[i], false, -1, leftPos[i, 0], leftPos[i, 1]);

            ClearEnemies();
            int[] rightIds = { 41, 20, 21, 30, 28, 47 };
            float[,] rightPos = { { 10.5f, 3.5f }, { 10.5f, 6.5f }, { 11.5f, 5.5f }, { 13.5f, 2.5f }, { 14.5f, 5.5f }, { 14.5f, 7.5f } };
            for (int i = 0; i < rightIds.Length; i++) SpawnEnemyAt(rightIds[i], 1, rightPos[i, 0], rightPos[i, 1]);

            _level = Mathf.Max(_level, 6);
            StartCombat();
            SetNotice("6v6 机制演练开启：内卫国度 · W C4 · 雪怪冰冻 · 火球灼燃 · 亡语召唤物");
            RefreshHud();
        }

        private void ClearAllActors()
        {
            if (_pvaBot != null)
            {
                _pvaBot.CancelTurnCoroutine();
                _pvaBot.ClearAllActors();
            }
            if (_avaBlueBot != null)
            {
                _avaBlueBot.CancelTurnCoroutine();
                _avaBlueBot.ClearAllActors();
            }
            if (_avaRedBot != null)
            {
                _avaRedBot.CancelTurnCoroutine();
                _avaRedBot.ClearAllActors();
            }
            if (_lobby != null)
            {
                _lobby.CancelAllCoroutines();
                _lobby.ClearAllActors();
            }
            ClearTempCombatActors();
            _ownedUnits.Clear();
            _enemies.Clear();
            if (_vfx != null) _vfx.ClearTemporaryVfx();
            if (_unitsRoot != null)
            {
                for (int i = _unitsRoot.childCount - 1; i >= 0; i--) Destroy(_unitsRoot.GetChild(i).gameObject);
            }
        }

        private void ClearTempCombatActors()
        {
            foreach (var a in _runtimeTempActors)
            {
                if (a != null) Destroy(a.gameObject);
            }
            _runtimeTempActors.Clear();
        }

        private void EnterPrepPhase(bool initial)
        {
            _isCombatPhase = false;
            _prepTimer = PrepDuration;
            _lastPrepCountdownSec = 11;
            if (_hud != null) _hud.HidePrepCountdownEmphasis();
            ClearTempCombatActors();
            ClearEnemies();
            if (_vfx != null) _vfx.ClearTemporaryVfx();

            foreach (var u in _ownedUnits)
            {
                if (u.IsBench)
                {
                    u.Actor.ResetForPrep(0f, 0f);
                    u.Actor.SetBenchMode(true, u.BenchSlot, ArknightsArenaBuilder.BenchSlotToWorld(u.BenchSlot));
                }
                else
                {
                    u.Actor.SetBenchMode(false, -1, ArknightsArenaBuilder.ArenaToWorld(u.HomeX, u.HomeY));
                    u.Actor.ResetForPrep(u.HomeX, u.HomeY);
                }
            }

            if (initial || !_shopFrozen) RollShopSlots();
            else _shopFrozen = false;

            if (ArenaStageDirector.Instance != null)
            {
                ArenaStageDirector.Instance.SetArenaState(false, IsBossRound(_round), false);
            }

            if (IsEightPlayerLobby && _lobby != null && !_showcaseMode)
            {
                ClearEnemies();
                _currentWaveTheme = IsAvAMode ? "循环竞猜模式" : "8人循环对战";
                _currentWaveHpMult = 1f;
                _currentWaveAtkMult = 1f;
                _lobby.GeneratePairings(_round, _playerHp, _preferredFeaturedSeat);
                if (IsAvAMode)
                {
                    var f = _lobby.GetFeaturedPairing();
                    _avaMatch.BeginNewRound(f?.SeatA?.Bot, f?.SeatB?.Bot);
                }
                _lobby.StartAllAiPrep(_round, _pvaConfig, BuildPlayerVisibleSnapshot(), _playerHp);
                if (_hud != null)
                {
                    _hud.SetEightPlayerLobbyVisible(true, IsAvAMode);
                    _hud.RefreshLobbyHud(_lobby, _playerHp, _level, _gold, _avaMatch, IsAvAMode);
                    if (IsAvAMode)
                    {
                        var f = _lobby.GetFeaturedPairing();
                        _hud.RefreshAvAHud(_round, false, f?.SeatA?.Bot, f?.SeatB?.Bot, _avaMatch, _pvaConfig);
                    }
                }
            }
            else if (IsAvAMode && _avaBlueBot != null && _avaRedBot != null && !_showcaseMode)
            {
                ClearEnemies();
                _currentWaveTheme = "1v1 竞猜模式";
                _currentWaveHpMult = 1f;
                _currentWaveAtkMult = 1f;
                _avaMatch.BeginNewRound(_avaBlueBot, _avaRedBot);
                string blueSnap = _avaBlueBot.BuildVisibleSnapshotJson();
                string redSnap = _avaRedBot.BuildVisibleSnapshotJson();
                _avaBlueBot.BeginPrepPhase(_round, _pvaConfig.GetSideConfig(0), redSnap, _lastAvABlueOutcome);
                _avaRedBot.BeginPrepPhase(_round, _pvaConfig.GetSideConfig(1), blueSnap, _lastAvARedOutcome);
                if (_hud != null)
                {
                    _hud.SetAvAHudVisible(true);
                    _hud.RefreshAvAHud(_round, false, _avaBlueBot, _avaRedBot, _avaMatch, _pvaConfig);
                }
            }
            else if (IsPvAMode && _pvaBot != null && !_showcaseMode)
            {
                ClearEnemies();
                PvAConfig sideCfg = _pvaConfig.GetSideConfig(0);
                _currentWaveTheme = sideCfg.GetDisplayLabel();
                _currentWaveHpMult = 1f;
                _currentWaveAtkMult = 1f;
                _pvaBot.BeginPrepPhase(_round, sideCfg, BuildPlayerVisibleSnapshot(), _lastPvARoundOutcome);
                if (_hud != null)
                {
                    _hud.SetPvAHudVisible(true);
                    _hud.RefreshPvAOpponentPanel(_pvaBot, sideCfg, false);
                }
            }
            else
            {
                PrepareWaveMetadata(_round);
            }
            RefreshHud();
        }

        private void PrepareWaveMetadata(int round)
        {
            ClearEnemies();
            if (_byId.Count == 0) return;
            var spec = BuildEnemyWaveForRound(round);
            _currentWaveTheme = spec.ThemeName;
            _currentWaveHpMult = spec.HpMult;
            _currentWaveAtkMult = spec.AtkMult;
        }

        private void ClearEnemies()
        {
            foreach (var e in _enemies)
            {
                if (e.Actor != null) Destroy(e.Actor.gameObject);
            }
            _enemies.Clear();
        }

        private OwnedUnit SpawnOwnedUnit(int id, bool isBench, int benchSlot, float arenaX, float arenaY)
        {
            if (!_byId.TryGetValue(id, out var def)) return null;
            var go = new GameObject($"Ally_{_nextUid}_{def.name}");
            go.transform.SetParent(_unitsRoot, false);
            var actor = go.AddComponent<SpineUnitActor>();
            actor.Initialize(def, true, arenaX, arenaY);

            var owned = new OwnedUnit
            {
                Uid = _nextUid++,
                Def = def,
                Actor = actor,
                Star = 1,
                IsBench = isBench,
                BenchSlot = benchSlot,
                HomeX = arenaX,
                HomeY = arenaY,
            };
            if (isBench) actor.SetBenchMode(true, benchSlot, ArknightsArenaBuilder.BenchSlotToWorld(benchSlot));
            _ownedUnits.Add(owned);
            return owned;
        }

        private void SpawnEnemyAt(int unitId, int star, float sx, float sy)
        {
            if (!_byId.TryGetValue(unitId, out var def)) return;
            var go = new GameObject($"Enemy_R{_round}_{def.name}");
            go.transform.SetParent(_unitsRoot, false);
            var actor = go.AddComponent<SpineUnitActor>();
            actor.Initialize(def, false, sx, sy);
            actor.SetStar(star);

            _enemies.Add(new EnemyPreview
            {
                Def = def,
                Actor = actor,
                Star = star,
                X = sx,
                Y = sy,
            });
        }

        private void SpawnWavePreview(int round)
        {
            ClearEnemies();
            if (_byId.Count == 0) return;

            var spec = BuildEnemyWaveForRound(round);
            _currentWaveTheme = spec.ThemeName;
            _currentWaveHpMult = spec.HpMult;
            _currentWaveAtkMult = spec.AtkMult;
            var picks = spec.Units;
            int n = picks.Count;
            var usedTiles = new HashSet<int>();
            int meleeSeen = 0;
            int rangedSeen = 0;
            int[] rowOrder = { 4, 5, 3, 6, 2, 7, 1, 8, 0, 9 };

            for (int i = 0; i < n; i++)
            {
                var (unitId, star) = picks[i];
                if (!_byId.TryGetValue(unitId, out var def)) continue;

                bool ranged = def.range > 1.8f || def.immovable;
                int laneIdx = ranged ? rangedSeen++ : meleeSeen++;
                int colBand = laneIdx / 5;
                int rowBand = laneIdx % 5;

                int prefCol = ranged ? Mathf.Clamp(13 - colBand, 8, 15) : Mathf.Clamp(9 + colBand, 8, 15);
                int prefRow = rowOrder[(rowBand * 2 + (ranged ? 1 : 0)) % rowOrder.Length];
                if (def.footprintW >= 3 || def.footprintH >= 3)
                {
                    prefCol = Mathf.Clamp(prefCol, 10, 13);
                    prefRow = Mathf.Clamp(prefRow, 2, 7);
                }

                int chosenCol = prefCol;
                int chosenRow = prefRow;
                int key = chosenCol * 100 + chosenRow;
                if (usedTiles.Contains(key))
                {
                    int[] colTry = ranged ? new[] { 13, 14, 12, 11, 15, 10, 9, 8 } : new[] { 9, 10, 11, 12, 13, 14, 8, 15 };
                    foreach (int r in rowOrder)
                    {
                        bool found = false;
                        foreach (int c in colTry)
                        {
                            int k = c * 100 + r;
                            if (!usedTiles.Contains(k))
                            {
                                chosenCol = c;
                                chosenRow = r;
                                key = k;
                                found = true;
                                break;
                            }
                        }
                        if (found) break;
                    }
                }
                usedTiles.Add(key);

                SpawnEnemyAt(unitId, star, chosenCol + 0.5f, chosenRow + 0.5f);
            }
        }

        private struct EnemyWaveSpec
        {
            public string ThemeName;
            public string FactionKey;
            public float HpMult;
            public float AtkMult;
            public List<(int id, int star)> Units;
        }

        private static readonly int[] ThemeReunion = { 1, 2, 4, 3, 5, 6, 7, 8, 9, 10 };
        private static readonly int[] ThemeKazdel = { 11, 12, 13, 7, 14, 15, 16, 17 };
        private static readonly int[] ThemeHuawu = { 18, 19, 20, 21, 22, 23, 24, 25, 26 };
        private static readonly int[] ThemeSeaborn = { 27, 28, 29, 30, 31, 32, 33, 34, 35, 36 };
        private static readonly int[] ThemeDeepPool = { 38, 37, 39, 40, 41, 42, 43 };
        private static readonly int[] ThemeVictoria = { 44, 45, 46, 47, 48, 49, 16, 50, 51 };
        private static readonly int[] ThemeUrsus = { 52, 53, 54, 55, 56, 57, 58, 59, 60 };
        private static readonly int[] ThemeNeutral = { 64, 65, 62, 61, 63 };

        private EnemyWaveSpec BuildEnemyWaveForRound(int round)
        {
            int r = Mathf.Clamp(round, 1, MaxRounds);
            var spec = new EnemyWaveSpec { Units = new List<(int, int)>() };

            // Calibrated quality scaling curve across R1..R48 (star scaling already multiplies stats)
            if (r <= 8)
            {
                float t = (r - 1) / 7f;
                spec.HpMult = Mathf.Lerp(0.50f, 0.80f, t);
                spec.AtkMult = Mathf.Lerp(0.52f, 0.80f, t);
            }
            else if (r <= 16)
            {
                float t = (r - 8) / 8f;
                spec.HpMult = Mathf.Lerp(0.92f, 1.00f, t);
                spec.AtkMult = Mathf.Lerp(0.92f, 0.98f, t);
            }
            else if (r <= 24)
            {
                float t = (r - 16) / 8f;
                spec.HpMult = Mathf.Lerp(1.02f, 1.12f, t);
                spec.AtkMult = Mathf.Lerp(1.00f, 1.06f, t);
            }
            else if (r <= 32)
            {
                float t = (r - 24) / 8f;
                spec.HpMult = Mathf.Lerp(1.14f, 1.24f, t);
                spec.AtkMult = Mathf.Lerp(1.08f, 1.14f, t);
            }
            else if (r <= 40)
            {
                float t = (r - 32) / 8f;
                spec.HpMult = Mathf.Lerp(1.26f, 1.38f, t);
                spec.AtkMult = Mathf.Lerp(1.16f, 1.24f, t);
            }
            else
            {
                float t = (r - 40) / 8f;
                spec.HpMult = Mathf.Lerp(1.40f, 1.55f, t);
                spec.AtkMult = Mathf.Lerp(1.26f, 1.35f, t);
            }

            // Apply selected difficulty tier scaling (困难 = 1.00x baseline)
            var diffCfg = StrongholdTraitCatalog.GetDifficulty(_difficultyIndex);
            spec.HpMult *= diffCfg.EnemyHpMult;
            spec.AtkMult *= diffCfg.EnemyAtkMult;

            // Population curve: gentle R1..R8 (1 -> 5), then 6 -> 20 across R9..R48
            int count;
            if (r <= 8)
            {
                int[] earlyCounts = { 0, 1, 2, 2, 3, 3, 4, 4, 5 };
                count = earlyCounts[r];
            }
            else if (r <= 16) count = Mathf.Clamp(6 + (r - 9) * 3 / 7, 6, 9);
            else if (r <= 24) count = Mathf.Clamp(9 + (r - 17) * 3 / 7, 9, 12);
            else if (r <= 32) count = Mathf.Clamp(12 + (r - 25) * 3 / 7, 12, 15);
            else if (r <= 40) count = Mathf.Clamp(15 + (r - 33) * 3 / 7, 15, 18);
            else count = Mathf.Clamp(18 + (r - 41) * 2 / 7, 18, 20);

            // Hand-crafted themed Boss Waves every 8 rounds
            if (r == 8)
            {
                spec.ThemeName = "整合先遣队"; spec.FactionKey = "整合运动";
                spec.Units.AddRange(new[] { (3, 1), (1, 1), (2, 1), (4, 1), (1, 1) });
                return spec;
            }
            if (r == 16)
            {
                spec.ThemeName = "深池焚城大队"; spec.FactionKey = "深池";
                spec.Units.AddRange(new[] { (41, 2), (40, 2), (39, 2), (37, 2), (38, 2), (40, 1), (39, 1), (37, 1), (42, 1) });
                return spec;
            }
            if (r == 24)
            {
                spec.ThemeName = "乌萨斯皇帝利刃"; spec.FactionKey = "乌萨斯";
                spec.Units.AddRange(new[] { (56, 2), (56, 1), (57, 2), (54, 2), (54, 2), (55, 2), (55, 2), (53, 2), (53, 2), (52, 2), (52, 2), (58, 1) });
                return spec;
            }
            if (r == 32)
            {
                spec.ThemeName = "整合雪怪游击队"; spec.FactionKey = "整合运动";
                spec.Units.AddRange(new[] { (8, 2), (9, 2), (10, 1), (7, 2), (6, 2), (5, 2), (3, 3), (3, 2), (4, 3), (4, 2), (2, 3), (2, 2), (1, 3), (1, 2), (4, 2) });
                return spec;
            }
            if (r == 40)
            {
                spec.ThemeName = "卡兹戴尔摄政王庭"; spec.FactionKey = "卡兹戴尔";
                spec.Units.AddRange(new[] { (17, 2), (17, 2), (15, 2), (16, 2), (16, 2), (14, 3), (14, 2), (7, 2), (13, 3), (13, 2), (11, 3), (11, 3), (11, 2), (12, 3), (12, 3), (12, 2), (14, 2), (15, 2) });
                return spec;
            }
            if (r == 48)
            {
                spec.ThemeName = "终焉诸王竞技场"; spec.FactionKey = "终焉联军";
                spec.Units.AddRange(new[]
                {
                    (17, 3), (59, 2), (60, 2), (61, 2), (63, 2),
                    (10, 3), (43, 2), (36, 2), (26, 2), (50, 2),
                    (8, 3), (9, 3), (15, 2), (16, 2), (25, 2),
                    (24, 2), (34, 2), (51, 2), (56, 3), (65, 3)
                });
                return spec;
            }

            // Fun neutral / cameo waves at R15, R31, R47
            if (r == 15 || r == 31 || r == 47)
            {
                spec.ThemeName = r == 15 ? "大帝宝藏小队" : (r == 31 ? "孤星奇遇团" : "泰拉传奇杂耍团");
                spec.FactionKey = "无阵营";
                int starBase = r == 15 ? 1 : (r == 31 ? 2 : 3);
                for (int i = 0; i < count; i++)
                {
                    int uid = (r == 15 && i >= count - 2) ? (i % 2 == 0 ? 64 : 65) : ThemeNeutral[(i + r) % ThemeNeutral.Length];
                    if (r == 15 && (uid == 61 || uid == 63)) uid = (i % 2 == 0 ? 64 : 62);
                    int st = (r == 47 && (uid == 61 || uid == 63)) ? 2 : starBase;
                    spec.Units.Add((uid, st));
                }
                return spec;
            }

            // Single-faction themed regular waves cycling cleanly across all 7 factions
            int themeIdx = (r - 1) % 7;
            int[] pool;
            switch (themeIdx)
            {
                case 0: spec.ThemeName = "整合运动突击群"; spec.FactionKey = "整合运动"; pool = ThemeReunion; break;
                case 1: spec.ThemeName = "卡兹戴尔雇佣兵"; spec.FactionKey = "卡兹戴尔"; pool = ThemeKazdel; break;
                case 2: spec.ThemeName = "化物岁影阵";     spec.FactionKey = "化物";     pool = ThemeHuawu; break;
                case 3: spec.ThemeName = "海嗣深渊潮";     spec.FactionKey = "海嗣";     pool = ThemeSeaborn; break;
                case 4: spec.ThemeName = "深池逐火队";     spec.FactionKey = "深池";     pool = ThemeDeepPool; break;
                case 5: spec.ThemeName = "维多利亚访问团"; spec.FactionKey = "维多利亚"; pool = ThemeVictoria; break;
                default: spec.ThemeName = "乌萨斯集团军";  spec.FactionKey = "乌萨斯";   pool = ThemeUrsus; break;
            }

            int maxIdx = r <= 3 ? Mathf.Min(2, pool.Length)
                : r <= 7 ? Mathf.Min(3, pool.Length)
                : r <= 14 ? Mathf.Min(4, pool.Length)
                : r <= 23 ? Mathf.Min(6, pool.Length)
                : r <= 31 ? Mathf.Min(8, pool.Length)
                : pool.Length;
            int minIdx = r <= 16 ? 0 : (r <= 28 ? 1 : (r <= 38 ? 2 : 3));
            minIdx = Mathf.Clamp(minIdx, 0, maxIdx - 1);

            for (int i = 0; i < count; i++)
            {
                // Front-load 1-2 higher-tier elites for cohesive faction feel
                int pickIdx;
                if (i == 0 && r >= 17) pickIdx = maxIdx - 1;
                else if (i == 1 && r >= 29 && maxIdx >= 2) pickIdx = maxIdx - 2;
                else pickIdx = minIdx + ((i * 3 + r) % (maxIdx - minIdx));

                int uid = pool[pickIdx];
                int star = 1;
                if (r >= 41) star = (i < count * 2 / 3 && uid != 17 && uid != 26 && uid != 36 && uid != 59 && uid != 60) ? 3 : 2;
                else if (r >= 33) star = (i < count / 3 && pickIdx <= 3) ? 3 : 2;
                else if (r >= 25) star = (i < 2 && pickIdx <= 2) ? 3 : 2;
                else if (r >= 17) star = (i < count - 2) ? 2 : 1;
                else if (r >= 11) star = (i < (r - 9)) ? 2 : 1;
                spec.Units.Add((uid, star));
            }
            return spec;
        }

        public string DebugGetWaveSummary(int round)
        {
            var s = BuildEnemyWaveForRound(round);
            return $"R{round:00} [{s.ThemeName}|{s.FactionKey}] n={s.Units.Count} hp={s.HpMult:F2}x atk={s.AtkMult:F2}x";
        }

        public bool DebugValidateAllWaves(out string errorMsg)
        {
            for (int r = 1; r <= MaxRounds; r++)
            {
                var s = BuildEnemyWaveForRound(r);
                if (string.IsNullOrEmpty(s.ThemeName) || s.Units.Count < 1)
                {
                    errorMsg = $"Wave {r} invalid theme or count";
                    return false;
                }
                foreach (var (uid, st) in s.Units)
                {
                    if (!_byId.TryGetValue(uid, out var d))
                    {
                        errorMsg = $"Wave {r} unknown unit id={uid}";
                        return false;
                    }
                    if (r < 48 && s.FactionKey != "无阵营")
                    {
                        bool match = d.factions != null && System.Array.IndexOf(d.factions, s.FactionKey) >= 0;
                        if (!match)
                        {
                            errorMsg = $"Wave {r} ({s.FactionKey}) contains off-theme unit #{uid} {d.name}";
                            return false;
                        }
                    }
                }
            }
            errorMsg = "";
            return true;
        }

        private void RollShopSlots()
        {
            bool usePool = IsEightPlayerLobby && IsPvAMode;
            if (usePool)
            {
                for (int i = 0; i < 5; i++)
                {
                    if (!_shopSlots[i].Purchased && _shopSlots[i].Unit != null)
                        _sharedPool.ReturnSingleCopy(_shopSlots[i].Unit.id);
                }
            }

            int[] odds = ShopOdds[Mathf.Clamp(_level, 1, MaxLevel)];
            int highestUnlockedCost = 1;
            for (int c = 5; c >= 1; c--)
            {
                if (odds[c - 1] > 0 && _byCost[c] != null && _byCost[c].Count > 0)
                {
                    highestUnlockedCost = c;
                    break;
                }
            }
            for (int i = 0; i < 5; i++)
            {
                int chosenCost = 1;
                if (i == 0 && _miracle100Unlocked && IsTraitActive("奇迹"))
                {
                    chosenCost = highestUnlockedCost;
                }
                else
                {
                    int roll = Random.Range(0, 100);
                    int acc = 0;
                    for (int c = 0; c < 5; c++)
                    {
                        acc += odds[c];
                        if (roll < acc) { chosenCost = c + 1; break; }
                    }
                }
                if (usePool)
                {
                    _shopSlots[i].Unit = _sharedPool.DrawRandomByCost(chosenCost, _byCost);
                }
                else
                {
                    var bucket = _byCost[chosenCost];
                    if (bucket == null || bucket.Count == 0) bucket = _byCost[1];
                    _shopSlots[i].Unit = (bucket != null && bucket.Count > 0) ? bucket[Random.Range(0, bucket.Count)] : null;
                }
                _shopSlots[i].Purchased = false;
            }
        }

        private static bool IsBossRound(int round) => round > 0 && round % 8 == 0;

        private void SyncBenchEngineLedVisuals()
        {
            if (ArenaStageDirector.Instance == null) return;
            var colors = new Color[ArknightsArenaBuilder.BenchSlotCount];
            var pulsing = new bool[ArknightsArenaBuilder.BenchSlotCount];
            Color emptyCol = new Color(0.14f, 0.24f, 0.34f, 1f);
            Color normalCol = new Color(0.24f, 0.72f, 0.96f, 1f);
            for (int i = 0; i < colors.Length; i++)
            {
                colors[i] = emptyCol;
                pulsing[i] = false;
            }
            foreach (var u in _ownedUnits)
            {
                if (!u.IsBench || u.BenchSlot < 0 || u.BenchSlot >= colors.Length || u.Def == null) continue;
                int s = u.BenchSlot;
                if (UnitHasClass(u.Def, "投资人")) { colors[s] = new Color(1.55f, 1.12f, 0.26f, 1f); pulsing[s] = true; }
                else if (UnitHasClass(u.Def, "远见")) { colors[s] = new Color(0.28f, 1.32f, 1.75f, 1f); pulsing[s] = true; }
                else if (UnitHasClass(u.Def, "奇迹")) { colors[s] = new Color(1.28f, 0.68f, 1.75f, 1f); pulsing[s] = true; }
                else
                {
                    var ut = StrongholdUnitTraitCatalog.GetTrait(u.Def.id);
                    if (ut != null && ut.WorksOnBench) { colors[s] = new Color(0.32f, 1.18f, 1.48f, 1f); pulsing[s] = true; }
                    else { colors[s] = normalCol; pulsing[s] = false; }
                }
            }
            ArenaStageDirector.Instance.UpdateBenchSlotStates(colors, pulsing);
        }

        private static bool UnitHasClass(UnityUnitDef def, string clsName)
        {
            if (def == null || def.classes == null || string.IsNullOrEmpty(clsName)) return false;
            for (int i = 0; i < def.classes.Length; i++)
                if (def.classes[i] == clsName) return true;
            return false;
        }

        private List<TraitStatusEntry> GetCurrentTraitStatuses()
        {
            var deployedDefs = new List<UnityUnitDef>();
            var benchDefs = new List<UnityUnitDef>();
            foreach (var u in _ownedUnits)
            {
                if (u.Def == null) continue;
                if (u.IsBench) benchDefs.Add(u.Def);
                else deployedDefs.Add(u.Def);
            }
            return StrongholdTraitCatalog.ComputeTraits(deployedDefs, benchDefs, _traitStacks);
        }

        private bool IsTraitActive(string traitName)
        {
            var list = GetCurrentTraitStatuses();
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Def.Name == traitName) return list[i].ActiveTierIndex >= 0;
            }
            return false;
        }

        private int GetTraitStacks(string traitName)
        {
            if (string.IsNullOrEmpty(traitName)) return 0;
            return _traitStacks.TryGetValue(traitName, out int v) ? Mathf.Clamp(v, 0, StrongholdTraitCatalog.EffectiveMaxStacks) : 0;
        }

        private float GetFactionStackMultiplier(string traitName)
        {
            return 1f;
        }

        private HashSet<string> GetActiveTraitNameSet()
        {
            var list = GetCurrentTraitStatuses();
            var set = new HashSet<string>();
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].ActiveTierIndex >= 0) set.Add(list[i].Def.Name);
            }
            return set;
        }

        private void AddStacksToUnitActiveTraits(UnityUnitDef def, int amount)
        {
            if (def == null || amount <= 0) return;
            var activeSet = GetActiveTraitNameSet();
            if (def.factions != null)
            {
                foreach (var f in def.factions)
                    if (activeSet.Contains(f)) AddTraitStacks(f, amount);
            }
            if (def.classes != null)
            {
                foreach (var c in def.classes)
                    if (activeSet.Contains(c)) AddTraitStacks(c, amount);
            }
        }

        private OwnedUnit FindOwnedUnitById(int unitId, bool deployedOnly)
        {
            OwnedUnit best = null;
            foreach (var u in _ownedUnits)
            {
                if (u.Def == null || u.Def.id != unitId) continue;
                if (deployedOnly && u.IsBench) continue;
                if (best == null || u.Star > best.Star) best = u;
            }
            return best;
        }

        private void GrantUnitToBench(int unitId, int depth)
        {
            if (!_byId.TryGetValue(unitId, out var def)) return;
            if (IsEightPlayerLobby && IsPvAMode && !_sharedPool.TryTakeCopy(unitId)) return;
            int emptyBench = FindFirstFreeBenchSlot();
            OwnedUnit spawned = null;
            if (emptyBench >= 0)
            {
                spawned = SpawnOwnedUnit(unitId, true, emptyBench, 0f, 0f);
            }
            else if (!_isCombatPhase && DeployedPop + Mathf.Max(1, def.pop) <= _level)
            {
                var tile = FindFreeAllyTile(def.range > 1.8f || def.immovable);
                spawned = SpawnOwnedUnit(unitId, false, -1, tile.x, tile.y);
            }
            else
            {
                spawned = SpawnOwnedUnit(unitId, true, ArknightsArenaBuilder.BenchSlotCount - 1, 0f, 0f);
            }
            if (spawned != null)
            {
                spawned.PaidGold = 0;
                OnUnitAcquired(def, 1, depth + 1);
                TryCascadeStarUpgrade();
                SyncDualBossForms();
            }
        }

        private void AddTraitStacks(string traitName, int amount)
        {
            if (string.IsNullOrEmpty(traitName) || amount <= 0) return;
            float mult = GetFactionStackMultiplier(traitName);
            int gain = Mathf.Max(1, Mathf.RoundToInt(amount * mult));
            int cur = GetTraitStacks(traitName);
            int next = Mathf.Clamp(cur + gain, 0, StrongholdTraitCatalog.EffectiveMaxStacks);
            _traitStacks[traitName] = next;
            if (next != cur) _traitHudDirty = true;
            CheckEconomyMilestones();
        }

        private void CheckEconomyMilestones()
        {
            if (IsTraitActive("远见"))
            {
                int vst = GetTraitStacks("远见");
                int targetMilestones = vst / 10;
                if (targetMilestones > _visionGoldMilestones)
                {
                    int delta = targetMilestones - _visionGoldMilestones;
                    _visionGoldMilestones = targetMilestones;
                    _gold += delta * 2;
                    _audio?.PlayGoldBurst(delta * 2);
                    SetNotice($"远见触发 +{delta * 2} 金币（当前 {vst} 层）");
                }
                if (vst >= 80 && !_vision80Unlocked)
                {
                    _vision80Unlocked = true;
                    SetNotice("远见达 80 层：【远见】棋子购买价格永久 -1 金！");
                }
                if (vst >= 150 && !_vision150Unlocked)
                {
                    _vision150Unlocked = true;
                    SetNotice("远见达 150 层：全体棋子购买价格永久 -1 金（最低 0 金）！");
                }
            }
            if (IsTraitActive("奇迹"))
            {
                int mst = GetTraitStacks("奇迹");
                int targetMilestones = mst / 100;
                if (targetMilestones > _miracleGoldMilestones)
                {
                    int delta = targetMilestones - _miracleGoldMilestones;
                    _miracleGoldMilestones = targetMilestones;
                    _gold += delta * 20;
                    _audio?.PlayGoldBurst(delta * 20);
                    SetNotice($"奇迹触发 +{delta * 20} 金币（当前 {mst} 层）");
                }
                if (mst >= 100 && !_miracle100Unlocked)
                {
                    _miracle100Unlocked = true;
                    SetNotice("奇迹达 100 层：刷新商店保底出现 1 张当前最高费卡！");
                }
            }
        }

        private int GetEffectiveShopCost(UnityUnitDef def)
        {
            if (def == null) return 0;
            int c = def.cost;
            if (_vision150Unlocked) c -= 1;
            else if (_vision80Unlocked && UnitHasClass(def, "远见")) c -= 1;
            return Mathf.Max(0, c);
        }

        private void OnUnitAcquired(UnityUnitDef def, int star, int depth = 0)
        {
            if (def == null) return;
            _boughtThisRound++;
            _totalTradesRun++;

            // #60 最后的圣愚 [场下生效]: every 3 purchases -> free refresh + 6 奇迹 + 4 乌萨斯
            var foolAny = FindOwnedUnitById(60, deployedOnly: false);
            if (foolAny != null && _boughtThisRound % 3 == 0)
            {
                int fs = StrongholdUnitTraitCatalog.ScaleValue(1, foolAny.Star);
                _nextRefreshFree = true;
                AddTraitStacks("奇迹", 6 * fs);
                AddTraitStacks("乌萨斯", 4 * fs);
                _audio?.PlayMiracleFreeChime();
                SetNotice($"圣愚清算：免费刷新并【奇迹】+{6 * fs}【乌萨斯】+{4 * fs}！");
            }
            // #59 + #60 dual deployed: every buy adds 2*s 乌萨斯
            var snakeDep = FindOwnedUnitById(59, deployedOnly: true);
            var foolDep = FindOwnedUnitById(60, deployedOnly: true);
            if (snakeDep != null && foolDep != null)
            {
                AddTraitStacks("乌萨斯", StrongholdUnitTraitCatalog.ScaleValue(2, foolDep.Star));
            }

            int repeats = 1;
            if (IsTraitActive("投资人"))
            {
                repeats = GetTraitStacks("投资人") >= 100 ? 3 : 2;
            }
            int s = StrongholdUnitTraitCatalog.ScaleValue(1, star);
            bool triggeredOnBuy = false;
            int acquiredBonusGold = 0;

            for (int r = 0; r < repeats; r++)
            {
                switch (def.id)
                {
                    case 51: // 哈洛德
                        AddTraitStacks("维多利亚", 6 * s);
                        _pendingHaroldsCannonVolleys += 1;
                        triggeredOnBuy = true;
                        break;
                    case 52: // 乌萨斯裂兽
                        AddTraitStacks("乌萨斯", 2 * s);
                        triggeredOnBuy = true;
                        break;
                    case 53: // 乌萨斯突袭弩手
                        AddTraitStacks("乌萨斯", 2 * s);
                        AddTraitStacks("狙击", 2 * s);
                        triggeredOnBuy = true;
                        break;
                    case 55: // 乌萨斯着铠术师
                        AddTraitStacks("远见", 3 * s);
                        AddTraitStacks("乌萨斯", 2 * s);
                        if (_boughtThisRound >= 3) AddTraitStacks("远见", 3 * s);
                        triggeredOnBuy = true;
                        break;
                    case 57: // 帝国炮火中枢先兆者
                        AddTraitStacks("奇迹", 4 * s);
                        triggeredOnBuy = true;
                        if (depth < 2)
                        {
                            int giftId = UrsusLowCostIds[Random.Range(0, UrsusLowCostIds.Length)];
                            GrantUnitToBench(giftId, depth);
                        }
                        break;
                    case 59: // 不死的黑蛇
                        AddTraitStacks("投资人", 10 * s);
                        AddTraitStacks("乌萨斯", 10 * s);
                        _gold += 4 * s;
                        acquiredBonusGold += 4 * s;
                        triggeredOnBuy = true;
                        break;
                }
            }
            if (acquiredBonusGold > 0)
            {
                _audio?.PlayGoldBurst(acquiredBonusGold);
            }
            if (triggeredOnBuy && repeats > 1)
            {
                SetNotice($"投资人×{repeats} 触发【{def.name}】获得时特质！");
            }
        }

        private void TriggerPrepEndTraits()
        {
            var activeSet = GetActiveTraitNameSet();

            foreach (var u in _ownedUnits)
            {
                if (u.Def == null) continue;
                int baseAmt = u.Star >= 3 ? 4 : (u.Star == 2 ? 2 : 1);
                if (!u.IsBench)
                {
                    if (u.Def.factions != null)
                        foreach (var f in u.Def.factions)
                            if (activeSet.Contains(f)) AddTraitStacks(f, baseAmt);
                    if (u.Def.classes != null)
                        foreach (var c in u.Def.classes)
                            if (activeSet.Contains(c)) AddTraitStacks(c, baseAmt);
                }
                else if (u.Def.classes != null)
                {
                    foreach (var c in u.Def.classes)
                    {
                        var td = StrongholdTraitCatalog.GetByName(c);
                        if (td != null && td.CountsBench && activeSet.Contains(c)) AddTraitStacks(c, baseAmt);
                    }
                }

                if (u.IsBench) continue;
                int s = StrongholdUnitTraitCatalog.ScaleValue(1, u.Star);
                switch (u.Def.id)
                {
                    case 4: // 雪怪小队术师
                        AddStacksToUnitActiveTraits(u.Def, 1 * s);
                        break;
                    case 32: // 掠海漂移体
                        AddStacksToUnitActiveTraits(u.Def, 4 * s);
                        break;
                    case 43: // “领袖”
                        if (_boughtThisRound > 0)
                            AddStacksToUnitActiveTraits(u.Def, Mathf.Min(12 * s, _boughtThisRound * 2 * s));
                        break;
                    case 56: // 皇帝的内卫
                        if (_boughtThisRound > 0)
                        {
                            int g = Mathf.Min(16 * s, _boughtThisRound * 2 * s);
                            AddTraitStacks("乌萨斯", g);
                            AddTraitStacks("扩散", g);
                        }
                        break;
                }
            }
            CheckEconomyMilestones();
        }

        private void TriggerPrepEnterTraits()
        {
            int prepGold = 0;
            foreach (var u in _ownedUnits)
            {
                if (u.Def == null || u.IsBench) continue;
                int s = StrongholdUnitTraitCatalog.ScaleValue(1, u.Star);
                switch (u.Def.id)
                {
                    case 20: // 果腹
                        AddStacksToUnitActiveTraits(u.Def, 2 * s);
                        break;
                    case 22: // 招财
                        _gold += 2 * s;
                        prepGold += 2 * s;
                        break;
                    case 23: // 清明
                        AddStacksToUnitActiveTraits(u.Def, 3 * s);
                        break;
                    case 25: // 祟
                        AddTraitStacks("化物", 8 * s);
                        break;
                    case 31: // 引痕者
                        if (_lastNetherseaZoneCount > 0)
                            AddTraitStacks("海嗣", Mathf.Min(8 * s, _lastNetherseaZoneCount * 1 * s));
                        break;
                    case 42: // 蔓德拉
                        AddTraitStacks("深池", 12 * s);
                        break;
                    case 58: // 狂躁异质裂兽
                        if (_soldLastRound > 0)
                        {
                            int g = Mathf.Min(16 * s, _soldLastRound * 2 * s);
                            AddTraitStacks("乌萨斯", g);
                            AddTraitStacks("致命", g);
                        }
                        break;
                }
            }
            if (prepGold > 0)
            {
                _audio?.PlayGoldBurst(prepGold);
            }
            CheckEconomyMilestones();
        }

        public void BuyShopSlot(int slotIndex)
        {
            if (_gameEnded || slotIndex < 0 || slotIndex >= _shopSlots.Length) return;
            var slot = _shopSlots[slotIndex];
            if (slot.Unit == null || slot.Purchased) return;

            int price = GetEffectiveShopCost(slot.Unit);
            if (_gold < price)
            {
                _audio?.PlayInvalidAction();
                SetNotice($"金币不足（需要 {price} 金）");
                RefreshHud();
                return;
            }

            GetOwnedCopyStats(slot.Unit.id, out _, out int ownedCopies, out _);
            int emptyBench = FindFirstFreeBenchSlot();
            bool canAutoDeploy = !_isCombatPhase && DeployedPop + Mathf.Max(1, slot.Unit.pop) <= _level;

            int mergeReq = GetMergeCopyCount(slot.Unit.id);
            if (emptyBench < 0 && !canAutoDeploy && ownedCopies < mergeReq - 1)
            {
                _audio?.PlayInvalidAction();
                SetNotice("待战区已满且当前人口已达上限");
                RefreshHud();
                return;
            }

            _gold -= price;
            slot.Purchased = true;
            _audio?.PlayShopBuy(slot.Unit.cost);

            OwnedUnit spawned;
            if (emptyBench >= 0) spawned = SpawnOwnedUnit(slot.Unit.id, true, emptyBench, 0f, 0f);
            else if (canAutoDeploy)
            {
                var tile = FindFreeAllyTile(slot.Unit.range > 1.8f || slot.Unit.immovable);
                spawned = SpawnOwnedUnit(slot.Unit.id, false, -1, tile.x, tile.y);
            }
            else spawned = SpawnOwnedUnit(slot.Unit.id, true, ArknightsArenaBuilder.BenchSlotCount - 1, 0f, 0f);

            if (spawned != null) spawned.PaidGold = price;
            OnUnitAcquired(slot.Unit, 1, 0);
            TryCascadeStarUpgrade();
            SyncDualBossForms();
            CheckEconomyMilestones();
            RefreshHud();
        }

        private void GetOwnedCopyStats(int unitId, out int totalEquivalentCopies, out int oneStarCopies, out bool hasThreeStar)
        {
            int req = GetMergeCopyCount(unitId);
            totalEquivalentCopies = 0;
            oneStarCopies = 0;
            hasThreeStar = false;
            foreach (var u in _ownedUnits)
            {
                if (u.Def.id != unitId) continue;
                int eq = u.Star == 1 ? 1 : (u.Star == 2 ? req : req * req);
                totalEquivalentCopies += eq;
                if (u.Star == 1) oneStarCopies++;
                if (u.Star >= 3) hasThreeStar = true;
            }
        }

        private void SyncDualBossForms()
        {
            bool hasSnakeDeployed = false;
            bool hasFoolDeployed = false;
            foreach (var u in _ownedUnits)
            {
                if (u.IsBench) continue;
                if (u.Def.id == 59) hasSnakeDeployed = true;
                if (u.Def.id == 60) hasFoolDeployed = true;
            }
            if (!hasSnakeDeployed) return;

            bool useAlt = hasFoolDeployed && _altFormsBySlug.TryGetValue("59_alt_不死的黑蛇_联合作战", out var altDef);
            _altFormsBySlug.TryGetValue("59_alt_不死的黑蛇_联合作战", out altDef);
            foreach (var u in _ownedUnits)
            {
                if (u.Def.id != 59 || u.Actor == null) continue;
                if (!u.IsBench && useAlt && altDef != null)
                {
                    u.Actor.SwapSkeletonResources(altDef.skelResource, altDef.atlasResource, altDef.textureResources);
                }
                else
                {
                    u.Actor.SwapSkeletonResources(u.Def.skelResource, u.Def.atlasResource, u.Def.textureResources);
                }
            }
        }

        private void TryCascadeStarUpgrade()
        {
            int highestNewStar = 0;
            int highestNewStarCost = 1;
            bool merged = true;
            while (merged)
            {
                merged = false;
                for (int star = 1; star <= 2 && !merged; star++)
                {
                    foreach (var kvp in _byId)
                    {
                        var matches = new List<OwnedUnit>();
                        foreach (var u in _ownedUnits) if (u.Def.id == kvp.Key && u.Star == star) matches.Add(u);
                        int req = GetMergeCopyCount(kvp.Key);
                        if (matches.Count >= req)
                        {
                            OwnedUnit keeper = matches[0];
                            foreach (var m in matches) if (!m.IsBench) { keeper = m; break; }
                            var absorbedActors = new List<SpineUnitActor>(req - 1);
                            int removed = 0;
                            foreach (var m in matches)
                            {
                                if (m == keeper) continue;
                                if (removed >= req - 1) break;
                                if (_selectedUnit == m) _selectedUnit = keeper;
                                if (_draggingUnit == m) _draggingUnit = null;
                                if (m.Actor != null) absorbedActors.Add(m.Actor);
                                _ownedUnits.Remove(m);
                                removed++;
                            }
                            keeper.Star = star + 1;
                            if (keeper.Star > highestNewStar || (keeper.Star == highestNewStar && keeper.Def.cost > highestNewStarCost))
                            {
                                highestNewStar = keeper.Star;
                                highestNewStarCost = keeper.Def.cost;
                            }
                            keeper.Actor.SetStar(keeper.Star);
                            if (_vfx != null && absorbedActors.Count > 0)
                            {
                                _vfx.SpawnStarMergeVfx(absorbedActors, keeper.Actor, keeper.Star);
                            }
                            else
                            {
                                foreach (var a in absorbedActors) if (a != null) Destroy(a.gameObject);
                            }
                            SetNotice($"★ 合成成功：{keeper.Def.name} 升至 {keeper.Star} 星！");
                            if (keeper.Star >= 3 && ArenaStageDirector.Instance != null)
                            {
                                ArenaStageDirector.Instance.TriggerGoldCelebrationWave();
                            }
                            merged = true;
                            break;
                        }
                    }
                }
            }
            if (highestNewStar >= 2)
            {
                _audio?.PlayStarUpgrade(highestNewStar, highestNewStarCost);
            }
        }

        private int FindFirstFreeBenchSlot()
        {
            var occupied = new bool[ArknightsArenaBuilder.BenchSlotCount];
            foreach (var u in _ownedUnits)
            {
                if (u.IsBench && u.BenchSlot >= 0 && u.BenchSlot < occupied.Length) occupied[u.BenchSlot] = true;
            }
            for (int i = 0; i < occupied.Length; i++) if (!occupied[i]) return i;
            return -1;
        }

        private OwnedUnit FindUnitInBenchSlot(int slot)
        {
            foreach (var u in _ownedUnits) if (u.IsBench && u.BenchSlot == slot) return u;
            return null;
        }

        private OwnedUnit FindDeployedUnitAtTile(float ax, float ay)
        {
            foreach (var u in _ownedUnits)
            {
                if (!u.IsBench && Mathf.Abs(u.HomeX - ax) <= 0.25f && Mathf.Abs(u.HomeY - ay) <= 0.25f) return u;
            }
            return null;
        }

        private Vector2 FindFreeAllyTile(bool ranged)
        {
            int[] cols = ranged ? new[] { 2, 1, 3, 0, 4, 5, 6, 7 } : new[] { 5, 4, 6, 3, 2, 1, 7, 0 };
            int[] rows = { 4, 5, 3, 6, 2, 7, 1, 8, 0, 9 };
            foreach (int c in cols)
            {
                foreach (int r in rows)
                {
                    float ax = c + 0.5f;
                    float ay = r + 0.5f;
                    if (FindDeployedUnitAtTile(ax, ay) == null) return new Vector2(ax, ay);
                }
            }
            return new Vector2(ranged ? 2.5f : 5.5f, 4.5f);
        }

        public void RefreshShop(bool free)
        {
            if (_gameEnded) return;
            bool consumedMiracleFree = false;
            bool miracleTriggered = false;
            if (!free)
            {
                if (_nextRefreshFree)
                {
                    _nextRefreshFree = false;
                    consumedMiracleFree = true;
                }
                else
                {
                    if (_gold < RefreshCost) { _audio?.PlayInvalidAction(); _hud?.TriggerRefreshButtonReject(); SetNotice($"刷新商店需要 {RefreshCost} 金"); RefreshHud(); return; }
                    _gold -= RefreshCost;
                }
            }

            // 2奇迹: roll chance for NEXT refresh to be free (18% + 0.25% * stacks, cap 100%)
            if (IsTraitActive("奇迹"))
            {
                float chance = Mathf.Min(1f, 0.18f + 0.0025f * GetTraitStacks("奇迹"));
                if (Random.value < chance)
                {
                    _nextRefreshFree = true;
                    miracleTriggered = true;
                    SetNotice($"★ 奇迹触发！下次刷新免费（当前概率 {chance * 100f:0.#}%）");
                }
                else if (consumedMiracleFree)
                {
                    SetNotice("已使用奇迹免费刷新！");
                }
            }
            else if (consumedMiracleFree)
            {
                SetNotice("已使用奇迹免费刷新！");
            }

            _shopFrozen = false;
            if (!free) _audio?.PlayShopRefresh(miracleTriggered, consumedMiracleFree);
            RollShopSlots();
            CheckEconomyMilestones();
            RefreshHud();
            _hud?.TriggerShopRefreshAnimation();
        }

        public void ToggleFreeze()
        {
            _shopFrozen = !_shopFrozen;
            _audio?.PlayShopFreeze(_shopFrozen);
            SetNotice(_shopFrozen ? "商店已冻结，下回合保留当前卡牌" : "已取消冻结商店");
            RefreshHud();
        }

        public void BuyXp()
        {
            if (_gameEnded) return;
            if (_level >= MaxLevel) { _audio?.PlayInvalidAction(); return; }
            if (_gold < XpBuyCost) { _audio?.PlayInvalidAction(); _hud?.TriggerBuyXpButtonReject(); SetNotice($"购买经验需要 {XpBuyCost} 金"); RefreshHud(); return; }
            _gold -= XpBuyCost;
            _audio?.PlayBuyXp();
            GrantXp(4);
            RefreshHud();
        }

        private void GrantXp(int amount)
        {
            if (_level >= MaxLevel) return;
            int prevLevel = _level;
            _xp += amount;
            while (_level < MaxLevel && XpToNext[_level] > 0 && _xp >= XpToNext[_level])
            {
                _xp -= XpToNext[_level];
                _level++;
                SetNotice($"人口等级提升至 LEVEL {_level}！可上阵 {_level} 人口");
            }
            if (_level >= MaxLevel) _xp = 0;
            if (_level > prevLevel) _audio?.PlayLevelUp(_level);
        }

        public void SetUncappedStacksMode(bool uncapped)
        {
            _uncappedStacksMode = uncapped;
            StrongholdTraitCatalog.UncappedStacksMode = uncapped;
            PlayerPrefs.SetInt(PrefKey_UncappedMode, uncapped ? 1 : 0);
            PlayerPrefs.Save();
            _audio?.PlayShopFreeze(false);
            _hud?.SetUncappedStacksMode(uncapped);
        }

        public void SetDifficulty(int difficultyIndex)
        {
            _difficultyIndex = Mathf.Clamp(difficultyIndex, 0, StrongholdTraitCatalog.Difficulties.Length - 1);
            PlayerPrefs.SetInt(PrefKey_Difficulty, _difficultyIndex);
            PlayerPrefs.Save();
            _audio?.PlayShopFreeze(false);
            _hud?.SetDifficulty(_difficultyIndex);
        }

        public void ToggleDisplayMode()
        {
            SetDisplayMode(!_isBorderlessMode, true);
        }

        public void SetDisplayMode(bool borderless, bool playSound = true)
        {
            _isBorderlessMode = borderless;
            PlayerPrefs.SetInt(PrefKey_Borderless, borderless ? 1 : 0);
            PlayerPrefs.Save();
#if !UNITY_EDITOR
            ApplyDisplayResolution(_isBorderlessMode, _windowResPreset);
#endif
            if (playSound) _audio?.PlayShopFreeze(false);
            _hud?.SetDisplayMode(_isBorderlessMode);
            PushSettingsSnapshotToHud();
            if (!_inTitleScreen && !_inIntroTransition)
            {
                SetNotice(_isBorderlessMode ? "已切换为无边框全屏（保持 16:9 画面）" : "已切换为 16:9 窗口模式");
                RefreshHud();
            }
        }

        public void SetWindowResPreset(int presetIndex)
        {
            _windowResPreset = Mathf.Clamp(presetIndex, 0, WindowPresetWidths.Length - 1);
            PlayerPrefs.SetInt(PrefKey_WinResPreset, _windowResPreset);
            PlayerPrefs.Save();
#if !UNITY_EDITOR
            if (!_isBorderlessMode)
            {
                ApplyDisplayResolution(false, _windowResPreset);
            }
#endif
            _audio?.PlayShopFreeze(false);
            PushSettingsSnapshotToHud();
        }

        private void ApplyDisplayResolution(bool borderless, int resPreset)
        {
            if (borderless)
            {
                Screen.SetResolution(Mathf.Max(1280, Display.main.systemWidth), Mathf.Max(720, Display.main.systemHeight), FullScreenMode.FullScreenWindow);
                return;
            }
            int idx = Mathf.Clamp(resPreset, 0, WindowPresetWidths.Length - 1);
            int sysW = Mathf.Max(1280, Display.main.systemWidth);
            int sysH = Mathf.Max(720, Display.main.systemHeight - 40);
            int targetW = Mathf.Min(WindowPresetWidths[idx], sysW);
            int targetH = Mathf.RoundToInt(targetW / TargetAspect16x9);
            if (targetH > sysH)
            {
                targetH = sysH;
                targetW = Mathf.RoundToInt(targetH * TargetAspect16x9);
            }
            Screen.SetResolution(targetW, targetH, FullScreenMode.Windowed);
        }

        public void SetMasterVolume(float vol)
        {
            if (_audio == null) return;
            _audio.SetMasterVolume(vol);
            PushSettingsSnapshotToHud();
        }

        public void SetSfxVolume(float vol)
        {
            if (_audio == null) return;
            _audio.SetSfxVolume(vol);
            PushSettingsSnapshotToHud();
        }

        public void SetDefaultCombatSpeed(float speed)
        {
            _defaultCombatSpeed = speed >= 3.5f ? 4f : (speed >= 1.5f ? 2f : 1f);
            PlayerPrefs.SetFloat(PrefKey_DefaultSpeed, _defaultCombatSpeed);
            PlayerPrefs.Save();
            _audio?.PlayShopFreeze(false);
            PushSettingsSnapshotToHud();
        }

        public void ResetSettingsToDefaults()
        {
            int defaultResPreset = GetDefaultWindowResPreset();
            _isBorderlessMode = true;
            _windowResPreset = defaultResPreset;
            _defaultCombatSpeed = 1f;
            PlayerPrefs.SetInt(PrefKey_Borderless, 1);
            PlayerPrefs.SetInt(PrefKey_WinResPreset, defaultResPreset);
            PlayerPrefs.SetFloat(PrefKey_DefaultSpeed, 1f);
            PlayerPrefs.Save();
#if !UNITY_EDITOR
            ApplyDisplayResolution(true, defaultResPreset);
#endif
            if (_audio != null)
            {
                _audio.SetMuted(false);
                _audio.SetMasterVolume(0.85f);
                _audio.SetSfxVolume(0.90f);
                _audio.PlayTestChime();
            }
            _hud?.SetAudioMuted(false);
            _hud?.SetDisplayMode(true);
            PushSettingsSnapshotToHud();
        }

        private void PushSettingsSnapshotToHud()
        {
            if (_hud == null) return;
            _hud.ApplySettingsSnapshot(new StrongholdSettingsSnapshot
            {
                IsBorderless = _isBorderlessMode,
                WindowResPreset = _windowResPreset,
                IsMuted = _audio != null && _audio.Muted,
                MasterVolume = _audio != null ? _audio.MasterVolume : 0.85f,
                SfxVolume = _audio != null ? _audio.SfxVolume : 0.90f,
                DefaultSpeed = _defaultCombatSpeed
            });
        }

        public void ToggleMute()
        {
            if (_audio == null) return;
            bool muted = _audio.ToggleMute();
            if (_hud != null) _hud.SetAudioMuted(muted);
            PushSettingsSnapshotToHud();
            if (!muted) _audio.PlayShopFreeze(false);
        }

        public void ToggleSpeed()
        {
            _speedMult = _speedMult >= 4f ? 1f : _speedMult * 2f;
            Time.timeScale = _speedMult;
            RefreshHud();
        }

        public void StartCombat(bool manualTrigger = false)
        {
            if (_gameEnded || _isCombatPhase) return;
            if (!_showcaseMode && !IsAvAMode)
            {
                if (DeployedPop == 0 && _ownedUnits.Count > 0)
                {
                    foreach (var u in _ownedUnits)
                    {
                        if (!u.IsBench) continue;
                        int pop = Mathf.Max(1, u.Def.pop);
                        if (DeployedPop + pop > _level) continue;
                        var tile = FindFreeAllyTile(u.Def.range > 1.8f || u.Def.immovable);
                        u.IsBench = false;
                        u.BenchSlot = -1;
                        u.HomeX = tile.x;
                        u.HomeY = tile.y;
                        u.Actor.ArenaX = tile.x;
                        u.Actor.ArenaY = tile.y;
                        u.Actor.SetBenchMode(false, -1, ArknightsArenaBuilder.ArenaToWorld(tile.x, tile.y));
                    }
                }
                if (DeployedPop == 0 && manualTrigger)
                {
                    _audio?.PlayInvalidAction();
                    SetNotice("请先在下方商店招募至少 1 名干员并部署至左半场！");
                    RefreshHud();
                    return;
                }
            }
            if (IsEightPlayerLobby && _lobby != null && !_showcaseMode)
            {
                _avaWaitingModal = false;
                _lobby.FinalizeAllBotsForCombat();
                var feat = _lobby.GetFeaturedPairing();
                if (feat == null) return;
                _selectedUnit = null;
                _draggingUnit = null;
                _rangePreviewActor = null;
                _hasDragRangePreviewPos = false;
                if (_hud != null) _hud.HidePrepCountdownEmphasis();
                _audio?.PlayCombatStart();
                _isCombatPhase = true;
                if (IsAvAMode)
                {
                    _avaMatch.LockRoundBet();
                    var bA = feat.SeatA.Bot;
                    var bB = feat.SeatB.Bot;
                    _engine.BeginBattle(
                        bA.BuildCombatTeam(), bB.BuildCombatTeam(), _vfx, SpawnRuntimeCombatActor,
                        bA.TraitStacks, bA.Gold, bA.AddTraitStacks, null,
                        bA.ConsumeStartCannonVolleys(), bA.TotalTradesRun, bA.GetActiveTraitNameSet(),
                        1f, 1f,
                        bB.TraitStacks, bB.Gold, bB.AddTraitStacks,
                        bB.ConsumeStartCannonVolleys(), bB.TotalTradesRun, bB.GetActiveTraitNameSet());
                    SetNotice($"循环竞猜焦点战：{feat.SeatA.Name} vs {feat.SeatB.Name}{(feat.IsGhost ? "[幽灵]" : "")}{(_pvaConfig.AllowAvAInterventions ? "！交战干预已解锁" : "！公平竞技（已关闭黑哨系统）")}");
                }
                else
                {
                    SyncDualBossForms();
                    TriggerPrepEndTraits();
                    var leftList8 = new List<(UnityUnitDef, int, float, float, SpineUnitActor)>();
                    foreach (var u in _ownedUnits) if (!u.IsBench) leftList8.Add((u.Def, u.Star, u.HomeX, u.HomeY, u.Actor));
                    var oppBot = feat.SeatB.Bot;
                    _engine.BeginBattle(
                        leftList8, oppBot.BuildCombatTeam(), _vfx, SpawnRuntimeCombatActor,
                        _traitStacks, _gold, AddTraitStacks,
                        kills => { if (ArenaStageDirector.Instance != null) ArenaStageDirector.Instance.TriggerGoldCelebrationWave(); },
                        _pendingHaroldsCannonVolleys, _totalTradesRun, GetActiveTraitNameSet(),
                        1f, 1f,
                        oppBot.TraitStacks, oppBot.Gold, oppBot.AddTraitStacks,
                        oppBot.ConsumeStartCannonVolleys(), oppBot.TotalTradesRun, oppBot.GetActiveTraitNameSet());
                    _pendingHaroldsCannonVolleys = 0;
                    _boughtThisRound = 0;
                    _soldLastRound = _soldThisRound;
                    _soldThisRound = 0;
                    SetNotice($"8人吃鸡 第 {StrongholdTraitCatalog.FormatRoundLabel(_round)} 回合 vs {feat.SeatB.Name}{(feat.IsGhost ? "[幽灵]" : "")}！");
                }
                _lobby.ResolveBackgroundPairings(_round, _playerHp);
                if (ArenaStageDirector.Instance != null) ArenaStageDirector.Instance.SetArenaState(true, _round % 8 == 0, false);
                _statsRefreshTimer = 0f;
                _worldUnitHovered = false;
                if (_hud != null) _hud.HideAllUnitTooltips();
                RefreshHud();
                return;
            }
            if (IsAvAMode && _avaBlueBot != null && _avaRedBot != null && !_showcaseMode)
            {
                _avaWaitingModal = false;
                _avaMatch.LockRoundBet();
                _avaBlueBot.ForceFinalizePrepImmediately();
                _avaRedBot.ForceFinalizePrepImmediately();
                _avaBlueBot.TriggerPrepEndTraits();
                _avaRedBot.TriggerPrepEndTraits();
                _avaBlueBot.SetCombatPhaseStatus();
                _avaRedBot.SetCombatPhaseStatus();
                var blueTeam = _avaBlueBot.BuildCombatTeam();
                var redTeam = _avaRedBot.BuildCombatTeam();
                var blueActive = _avaBlueBot.GetActiveTraitNameSet();
                var redActive = _avaRedBot.GetActiveTraitNameSet();
                _selectedUnit = null;
                _draggingUnit = null;
                _rangePreviewActor = null;
                _hasDragRangePreviewPos = false;
                if (_hud != null) _hud.HidePrepCountdownEmphasis();
                _audio?.PlayCombatStart();
                _isCombatPhase = true;
                _engine.BeginBattle(
                    blueTeam, redTeam, _vfx, SpawnRuntimeCombatActor,
                    _avaBlueBot.TraitStacks, _avaBlueBot.Gold, _avaBlueBot.AddTraitStacks, null,
                    _avaBlueBot.ConsumeStartCannonVolleys(), _avaBlueBot.TotalTradesRun, blueActive,
                    1f, 1f,
                    _avaRedBot.TraitStacks, _avaRedBot.Gold, _avaRedBot.AddTraitStacks,
                    _avaRedBot.ConsumeStartCannonVolleys(), _avaRedBot.TotalTradesRun, redActive);
                if (ArenaStageDirector.Instance != null) ArenaStageDirector.Instance.SetArenaState(true, _round % 8 == 0, false);
                _statsRefreshTimer = 0f;
                _worldUnitHovered = false;
                if (_hud != null)
                {
                    _hud.HideAllUnitTooltips();
                    _hud.RefreshAvAHud(_round, true, _avaBlueBot, _avaRedBot, _avaMatch, _pvaConfig);
                }
                SetNotice($"1v1 竞猜 第 {StrongholdTraitCatalog.FormatRoundLabel(_round)} 回合交战{(_pvaConfig.AllowAvAInterventions ? "！已封盘，交战干预道具已解锁" : "！公平竞技（已关闭黑哨系统）")}");
                RefreshHud();
                return;
            }
            if (!IsPvAMode && _enemies.Count == 0)
            {
                SpawnWavePreview(_round);
            }
            _selectedUnit = null;
            _draggingUnit = null;
            _rangePreviewActor = null;
            _hasDragRangePreviewPos = false;
            SyncDualBossForms();
            if (!_showcaseMode) TriggerPrepEndTraits();
            if (_hud != null) _hud.HidePrepCountdownEmphasis();
            _audio?.PlayCombatStart();
            _isCombatPhase = true;

            var leftList = new List<(UnityUnitDef, int, float, float, SpineUnitActor)>();
            foreach (var u in _ownedUnits)
            {
                if (!u.IsBench) leftList.Add((u.Def, u.Star, u.HomeX, u.HomeY, u.Actor));
            }
            var activeSet = GetActiveTraitNameSet();
            if (IsPvAMode && _pvaBot != null && !_showcaseMode)
            {
                _pvaBot.ForceFinalizePrepImmediately();
                _pvaBot.TriggerPrepEndTraits();
                _pvaBot.SetCombatPhaseStatus();
                var rightListPvA = _pvaBot.BuildCombatRightTeam();
                var rightActiveSet = _pvaBot.GetActiveTraitNameSet();
                _engine.BeginBattle(
                    leftList, rightListPvA, _vfx, SpawnRuntimeCombatActor, _traitStacks, _gold, AddTraitStacks,
                    kills => { if (ArenaStageDirector.Instance != null) ArenaStageDirector.Instance.TriggerGoldCelebrationWave(); },
                    _pendingHaroldsCannonVolleys, _totalTradesRun, activeSet,
                    1f, 1f,
                    _pvaBot.TraitStacks, _pvaBot.Gold, _pvaBot.AddTraitStacks,
                    _pvaBot.ConsumeStartCannonVolleys(), _pvaBot.TotalTradesRun, rightActiveSet);
                _pendingHaroldsCannonVolleys = 0;
                _boughtThisRound = 0;
                _soldLastRound = _soldThisRound;
                _soldThisRound = 0;
                if (ArenaStageDirector.Instance != null) ArenaStageDirector.Instance.SetArenaState(true, _round % 8 == 0, false);
                _statsRefreshTimer = 0f;
                _worldUnitHovered = false;
                if (_hud != null)
                {
                    _hud.HideAllUnitTooltips();
                    _hud.RefreshPvAOpponentPanel(_pvaBot, _pvaConfig.GetSideConfig(0), true);
                }
                PushCombatStats(true);
                SetNotice($"PvA 回合 {StrongholdTraitCatalog.FormatRoundLabel(_round)} 交战开始！对手 {_pvaConfig.GetDisplayLabel()} ({rightListPvA.Count} 单位)");
                RefreshHud();
                return;
            }
            var rightList = new List<(UnityUnitDef, int, float, float, SpineUnitActor)>();
            foreach (var e in _enemies)
            {
                rightList.Add((e.Def, e.Star, e.X, e.Y, e.Actor));
            }

            _engine.BeginBattle(
                leftList, rightList, _vfx, SpawnRuntimeCombatActor, _traitStacks, _gold, AddTraitStacks,
                kills => { if (ArenaStageDirector.Instance != null) ArenaStageDirector.Instance.TriggerGoldCelebrationWave(); },
                _pendingHaroldsCannonVolleys, _totalTradesRun, activeSet,
                _currentWaveHpMult, _currentWaveAtkMult);
            _pendingHaroldsCannonVolleys = 0;
            _boughtThisRound = 0;
            _soldLastRound = _soldThisRound;
            _soldThisRound = 0;
            if (ArenaStageDirector.Instance != null)
            {
                ArenaStageDirector.Instance.SetArenaState(true, IsBossRound(_round), false);
            }
            _statsRefreshTimer = 0f;
            _worldUnitHovered = false;
            if (_hud != null) _hud.HideAllUnitTooltips();
            PushCombatStats(true);
            if (!_showcaseMode) SetNotice($"回合 {StrongholdTraitCatalog.FormatRoundLabel(_round)}【{_currentWaveTheme}】({rightList.Count} 敌) 交战开始！");
            RefreshHud();
        }

        private void PushCombatStats(bool isLive)
        {
            _engine.FillCombatStats(_statsBuffer);
            if (_hud != null) _hud.RefreshCombatStats(_statsBuffer, isLive, _round, _showcaseMode);
        }

        private SpineUnitActor SpawnRuntimeCombatActor(int summonId, int unitTemplateId, int team, float x, float y, UnityUnitDef syntheticDef)
        {
            var go = new GameObject($"Runtime_{(team == 0 ? "L" : "R")}_{syntheticDef.name}");
            go.transform.SetParent(_unitsRoot, false);
            var actor = go.AddComponent<SpineUnitActor>();

            if (summonId > 0 && _summonsById.TryGetValue(summonId, out var sm))
            {
                actor.InitializeSummon(sm, syntheticDef, team == 0, x, y);
            }
            else if (unitTemplateId > 0 && _byId.TryGetValue(unitTemplateId, out var baseDef))
            {
                actor.Initialize(baseDef, team == 0, x, y);
            }
            else
            {
                actor.Initialize(syntheticDef, team == 0, x, y);
            }
            _runtimeTempActors.Add(actor);
            return actor;
        }

        private void HandleReadyOrRestart()
        {
            if (_gameEnded) { StartNewRun(); return; }
            StartCombat(true);
        }

        public void SellSelectedUnit()
        {
            if (_selectedUnit != null) SellUnit(_selectedUnit);
        }

        private void SellUnit(OwnedUnit unit)
        {
            if (unit == null) return;
            if (_isCombatPhase && !unit.IsBench)
            {
                _audio?.PlayInvalidAction();
                SetNotice("交战中无法出售场上单位");
                RefreshHud();
                return;
            }
            int refund = GetSellValue(unit);
            int soldId = unit.Def.id;
            int soldStar = unit.Star;
            bool soldIsUrsus = false;
            if (unit.Def.factions != null)
            {
                foreach (var f in unit.Def.factions) if (f == "乌萨斯") { soldIsUrsus = true; break; }
            }
            var soldDef = unit.Def;

            _gold += refund;
            if (_selectedUnit == unit) { _selectedUnit = null; _rangePreviewActor = null; }
            if (_draggingUnit == unit) { _draggingUnit = null; _hasDragRangePreviewPos = false; }
            Destroy(unit.Actor.gameObject);
            _ownedUnits.Remove(unit);
            if (IsEightPlayerLobby && IsPvAMode) _sharedPool.ReturnUnitCopies(soldId, soldStar);

            _soldThisRound++;
            _totalTradesRun++;
            int s = StrongholdUnitTraitCatalog.ScaleValue(1, soldStar);

            // Unit OnSell traits
            if (soldId == 7) // W: grant 1/2/3 random Reunion units
            {
                int count = Mathf.Clamp(soldStar, 1, 3);
                for (int i = 0; i < count; i++)
                {
                    int gid = ReunionPoolIds[Random.Range(0, ReunionPoolIds.Length)];
                    GrantUnitToBench(gid, 0);
                }
            }
            else if (soldId == 52) // 乌萨斯裂兽
            {
                AddTraitStacks("乌萨斯", 2 * s);
            }
            else if (soldId == 54) // 帝国前锋精锐
            {
                AddStacksToUnitActiveTraits(soldDef, 3 * s);
                _nextRefreshFree = true;
            }

            // Deployed #59 不死的黑蛇: selling any Ursus refunds +1g and +2*s 灼燃
            var snakeDep = FindOwnedUnitById(59, deployedOnly: true);
            if (snakeDep != null && soldIsUrsus)
            {
                _gold += 1;
                AddTraitStacks("灼燃", StrongholdUnitTraitCatalog.ScaleValue(2, snakeDep.Star));
            }
            // Dual #59 + #60 deployed: any sell adds +2*s 乌萨斯
            var foolDep = FindOwnedUnitById(60, deployedOnly: true);
            if (snakeDep != null && foolDep != null)
            {
                AddTraitStacks("乌萨斯", StrongholdUnitTraitCatalog.ScaleValue(2, foolDep.Star));
            }

            CheckEconomyMilestones();
            _audio?.PlayShopSell(refund);
            SetNotice($"已出售 {soldDef.name}，获得 +{refund} 金");
            RefreshHud();
        }

        private static int GetSellValue(OwnedUnit unit)
        {
            if (unit.Star == 1 && unit.PaidGold == 0) return 0;
            int req = GetMergeCopyCount(unit.Def.id);
            int copies = unit.Star == 1 ? 1 : (unit.Star == 2 ? req : req * req);
            return Mathf.Max(1, unit.Def.cost * copies - (unit.Star > 1 ? 1 : 0));
        }

        private void QuitApp()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void ApplyCamera16x9Viewport(Camera cam)
        {
            ApplyCamera16x9Viewport(cam, Screen.width, Screen.height);
        }

        public void ApplyCamera16x9Viewport(Camera cam, int width, int height)
        {
            if (cam == null) return;
            float curAspect = (float)Mathf.Max(1, width) / Mathf.Max(1, height);
            float scaleHeight = curAspect / TargetAspect16x9;

            if (Mathf.Abs(scaleHeight - 1f) < 0.005f)
            {
                cam.rect = new Rect(0f, 0f, 1f, 1f);
                if (_letterboxClearCam != null) _letterboxClearCam.enabled = false;
                return;
            }

            if (_letterboxClearCam == null)
            {
                var go = GameObject.Find("LetterboxClearCamera");
                if (go == null) go = new GameObject("LetterboxClearCamera");
                _letterboxClearCam = go.GetComponent<Camera>();
                if (_letterboxClearCam == null) _letterboxClearCam = go.AddComponent<Camera>();
                _letterboxClearCam.depth = -100;
                _letterboxClearCam.clearFlags = CameraClearFlags.SolidColor;
                _letterboxClearCam.backgroundColor = Color.black;
                _letterboxClearCam.cullingMask = 0;
                _letterboxClearCam.rect = new Rect(0f, 0f, 1f, 1f);
            }
            _letterboxClearCam.enabled = true;

            if (scaleHeight < 1f)
            {
                cam.rect = new Rect(0f, (1f - scaleHeight) * 0.5f, 1f, scaleHeight);
            }
            else
            {
                float scaleWidth = 1f / scaleHeight;
                cam.rect = new Rect((1f - scaleWidth) * 0.5f, 0f, scaleWidth, 1f);
            }
        }

        private void EnforceAspect16x9(bool immediate)
        {
            int w = Screen.width;
            int h = Screen.height;
            bool fs = Screen.fullScreen;
            if (immediate || w != _lastViewportW || h != _lastViewportH || fs != _lastFullscreen)
            {
#if !UNITY_EDITOR
                if (fs != _lastFullscreen)
                {
                    _isBorderlessMode = Screen.fullScreenMode != FullScreenMode.Windowed;
                    _hud?.SetDisplayMode(_isBorderlessMode);
                }
#endif
                _lastViewportW = w;
                _lastViewportH = h;
                _lastFullscreen = fs;
                ApplyCamera16x9Viewport(Camera.main, w, h);
#if !UNITY_EDITOR
                if (!fs && Mathf.Abs((float)w / Mathf.Max(1, h) - TargetAspect16x9) > 0.01f)
                {
                    _resizeDebounceTimer = immediate ? 0f : 0.20f;
                }
#endif
            }

#if !UNITY_EDITOR
            if (_resizeDebounceTimer >= 0f)
            {
                _resizeDebounceTimer -= Time.unscaledDeltaTime;
                if (_resizeDebounceTimer <= 0f)
                {
                    _resizeDebounceTimer = -1f;
                    if (!Screen.fullScreen && Mathf.Abs((float)Screen.width / Mathf.Max(1, Screen.height) - TargetAspect16x9) > 0.01f)
                    {
                        int sysW = Mathf.Max(960, Display.main.systemWidth);
                        int maxH = Mathf.Max(540, Display.main.systemHeight - 60);
                        int targetW = Mathf.Clamp(Screen.width, 960, sysW);
                        int targetH = Mathf.RoundToInt(targetW / TargetAspect16x9);
                        if (targetH > maxH)
                        {
                            targetH = maxH;
                            targetW = Mathf.RoundToInt(targetH * TargetAspect16x9);
                        }
                        Screen.SetResolution(targetW, targetH, FullScreenMode.Windowed);
                    }
                }
            }
#endif
        }

        private void Update()
        {
            EnforceAspect16x9(false);
            if (_inTitleScreen)
            {
                var cam = Camera.main;
                if (cam != null)
                {
                    float t = Time.unscaledTime;
                    cam.transform.position = new Vector3(
                        8.0f + Mathf.Sin(t * 0.24f) * 1.1f,
                        14.6f + Mathf.Cos(t * 0.17f) * 0.35f,
                        -9.5f);
                    cam.transform.LookAt(new Vector3(8.0f, 0.35f, 3.6f));
                }
                var kb = Keyboard.current;
                if (kb != null)
                {
                    bool modalOpen = _hud != null && _hud.IsAnyTitleModalOpen;
                    if (!modalOpen && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
                        _hud?.OpenModeSelectModal();
                    else if (!modalOpen && kb.cKey.wasPressedThisFrame)
                        _hud?.OpenCompendiumModal(0);
                    else if (!modalOpen && kb.oKey.wasPressedThisFrame)
                        _hud?.OpenSettingsModal();
                    else if (kb.mKey.wasPressedThisFrame)
                        ToggleMute();
                    else if (kb.f11Key.wasPressedThisFrame)
                        ToggleDisplayMode();
                    else if (kb.escapeKey.wasPressedThisFrame)
                    {
                        if (modalOpen)
                        {
                            if (_hud.IsModeSelectModalOpen) _hud.HandleModeSelectBackOrClose();
                            else _hud.CloseAllTitleModals();
                        }
                        else QuitApp();
                    }
                }
                return;
            }

            if (_inIntroTransition)
            {
                _introTimer += Mathf.Min(0.05f, Time.unscaledDeltaTime);
                StepIntroTransition(_introTimer);
                var kb = Keyboard.current;
                if (kb != null && kb.escapeKey.wasPressedThisFrame) EnterTitleScreen();
                return;
            }

            HandleKeyboardShortcuts();
            HandleMouseDragOrSelect();
            UpdateAttackRangeIndicator();
            UpdateWorldUnitHover();
            StepCameraShake(Time.unscaledDeltaTime);

            if (_noticeTimer > 0f)
            {
                _noticeTimer -= Time.unscaledDeltaTime;
                if (_noticeTimer <= 0f) { _statusNotice = ""; RefreshHud(); }
            }

            if (_gameEnded) return;

            if (!_isCombatPhase)
            {
                if (_avaWaitingModal) return;
                _prepTimer -= Time.unscaledDeltaTime;
                _hud.UpdateTimerOnly(_prepTimer, PrepDuration, false);
                int secLeft = Mathf.CeilToInt(Mathf.Max(0f, _prepTimer));
                if (secLeft <= 10 && secLeft >= 1 && secLeft < _lastPrepCountdownSec)
                {
                    _lastPrepCountdownSec = secLeft;
                    _audio?.PlayPrepCountdownTick(secLeft);
                    _hud?.TriggerPrepCountdownEmphasis(secLeft);
                }
                if (_prepTimer <= 0f) StartCombat();
                return;
            }

            _engine.Step(Time.deltaTime);
            if (ArenaStageDirector.Instance != null)
            {
                ArenaStageDirector.Instance.SetArenaState(true, IsBossRound(_round), _engine.PoisonStage > 0);
            }
            _hud.UpdateTimerOnly(_engine.Elapsed, 120f, true);
            _statsRefreshTimer += Time.unscaledDeltaTime;
            if (_statsRefreshTimer >= 0.10f)
            {
                _statsRefreshTimer = 0f;
                PushCombatStats(true);
                if (IsAvAMode && _hud != null)
                {
                    _hud.RefreshAvAHud(_round, true, _avaBlueBot, _avaRedBot, _avaMatch, _pvaConfig);
                }
                if (_traitHudDirty)
                {
                    _traitHudDirty = false;
                    RefreshHud();
                }
            }

            if (_engine.IsFinished)
            {
                ResolveCombatRound(_engine.PlayerWon, _engine.SurvivingEnemies);
            }
        }

        private void HandleKeyboardShortcuts()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (_hud != null && _hud.IsSettingsModalOpen)
            {
                if (kb.escapeKey.wasPressedThisFrame) _hud.CloseSettingsModal();
                return;
            }
            if (_hud != null && (_hud.IsAnyModalOpen || _hud.IsTypingInInputField())) return;
            if (kb.dKey.wasPressedThisFrame) RefreshShop(false);
            else if (kb.sKey.wasPressedThisFrame) ToggleFreeze();
            else if (kb.gKey.wasPressedThisFrame) BuyXp();
            else if (kb.cKey.wasPressedThisFrame) HandleReadyOrRestart();
            else if (kb.mKey.wasPressedThisFrame) ToggleMute();
            else if (kb.f11Key.wasPressedThisFrame) ToggleDisplayMode();
            else if (kb.escapeKey.wasPressedThisFrame) _hud?.OpenSettingsModal(0, true);
        }

        private void HandleMouseDragOrSelect()
        {
            var mouse = Mouse.current;
            var cam = Camera.main;
            if (mouse == null || cam == null || _gameEnded) return;

            Vector2 screenPos = mouse.position.ReadValue();
            Ray ray = cam.ScreenPointToRay(screenPos);
            Plane floorPlane = new Plane(Vector3.up, Vector3.zero);
            bool hitFloor = floorPlane.Raycast(ray, out float enterDist);
            Vector3 hitWorld = hitFloor ? ray.GetPoint(enterDist) : Vector3.zero;

            if (mouse.leftButton.wasPressedThisFrame)
            {
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

                if (IsAvAMode)
                {
                    if (hitFloor &&
                        hitWorld.x >= -0.5f && hitWorld.x <= ArknightsArenaBuilder.ArenaWidth + 0.5f &&
                        hitWorld.z >= -2.5f && hitWorld.z <= ArknightsArenaBuilder.ArenaHeight + 0.5f)
                    {
                        int side = hitWorld.x < ArknightsArenaBuilder.ArenaWidth * 0.5f ? 0 : 1;
                        _hud?.OpenAvAFirstPerson(side);
                    }
                    return;
                }

                OwnedUnit picked = PickOwnedUnitAt(hitWorld);
                if (picked != null && (!_isCombatPhase || picked.IsBench))
                {
                    _selectedUnit = picked;
                    _rangePreviewActor = picked.Actor;
                    _draggingUnit = picked;
                    _wasDragMoved = false;
                    _hasDragRangePreviewPos = false;
                    _dragStartScreenPos = screenPos;
                    RefreshHud();
                }
                else if (picked != null && _isCombatPhase)
                {
                    _selectedUnit = null;
                    _rangePreviewActor = picked.Actor;
                    RefreshHud();
                }
                else if (_selectedUnit != null && !_isCombatPhase && hitFloor)
                {
                    TryMoveUnitToWorld(_selectedUnit, hitWorld, screenPos);
                    _rangePreviewActor = _selectedUnit != null ? _selectedUnit.Actor : null;
                    RefreshHud();
                }
                else
                {
                    SpineUnitActor enemyPicked = PickEnemyActorAt(hitWorld);
                    _selectedUnit = null;
                    _rangePreviewActor = enemyPicked;
                    RefreshHud();
                }
            }
            else if (_draggingUnit != null && mouse.leftButton.isPressed)
            {
                if (Vector2.Distance(screenPos, _dragStartScreenPos) > 10f * GetUiPixelScale()) _wasDragMoved = true;
                if (_wasDragMoved && hitFloor)
                {
                    _draggingUnit.Actor.SetWorldPositionOverride(hitWorld + Vector3.up * 0.22f);
                    if (ArknightsArenaBuilder.TryWorldToAllyTile(hitWorld, out float px, out float py))
                        _dragRangePreviewPos = ArknightsArenaBuilder.ArenaToWorld(px, py);
                    else
                        _dragRangePreviewPos = hitWorld;
                    _hasDragRangePreviewPos = true;
                    if (Time.frameCount - _uiRefreshTimerFrame > 4)
                    {
                        _uiRefreshTimerFrame = Time.frameCount;
                        RefreshHud();
                    }
                }
            }
            else if (_draggingUnit != null && mouse.leftButton.wasReleasedThisFrame)
            {
                OwnedUnit dragged = _draggingUnit;
                _draggingUnit = null;
                _hasDragRangePreviewPos = false;
                if (_wasDragMoved && hitFloor) TryMoveUnitToWorld(dragged, hitWorld, screenPos);
                else SnapUnitBack(dragged);
                RefreshHud();
            }
        }

        private SpineUnitActor PickEnemyActorAt(Vector3 worldPos)
        {
            SpineUnitActor best = null;
            float bestDist = 1.05f;

            void Consider(SpineUnitActor actor)
            {
                if (actor == null || actor.IsDead || actor.Def == null || !actor.gameObject.activeInHierarchy) return;
                Vector3 pos = actor.transform.position;
                float hitBonus = Mathf.Max(0f, actor.Def.hitRadius);
                float d = Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(worldPos.x, worldPos.z)) - hitBonus;
                if (d < bestDist) { bestDist = d; best = actor; }
            }

            for (int i = 0; i < _enemies.Count; i++)
                Consider(_enemies[i]?.Actor);

            if (IsEightPlayerLobby && IsPvAMode && _lobby != null)
            {
                var feat = _lobby.GetFeaturedPairing();
                var oppBot = feat?.SeatA != null && feat.SeatA.IsHuman ? feat.SeatB?.Bot : feat?.SeatA?.Bot;
                if (oppBot != null)
                {
                    var units = oppBot.OwnedUnits;
                    for (int i = 0; i < units.Count; i++)
                        if (!units[i].IsBench) Consider(units[i].Actor);
                }
            }
            else if (IsPvAMode && _pvaBot != null)
            {
                var units = _pvaBot.OwnedUnits;
                for (int i = 0; i < units.Count; i++)
                    if (!units[i].IsBench) Consider(units[i].Actor);
            }

            return best;
        }

        private float GetUnitEffectiveAttackRange(SpineUnitActor actor)
        {
            if (actor == null || actor.Def == null) return 0.85f;
            float r = Mathf.Max(0.85f, actor.Def.range);
            if (actor.IsLeftTeam && UnitHasClass(actor.Def, "狙击"))
            {
                var traits = GetCurrentTraitStatuses();
                for (int i = 0; i < traits.Count; i++)
                {
                    if (traits[i].Def != null && traits[i].Def.Name == "狙击" && traits[i].ActiveTierIndex >= 1)
                    {
                        r += 1.0f;
                        break;
                    }
                }
            }
            r += Mathf.Max(0f, actor.Def.hitRadius);
            return Mathf.Min(r, 16.5f);
        }

        private static Material CreateRangeRingMaterial(Color color, int renderQueue)
        {
            var refMat = Resources.Load<Material>("Materials/URPUnlitTransparentRef");
            Material mat;
            if (refMat != null) mat = new Material(refMat);
            else
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
                if (sh == null) sh = Shader.Find("Sprites/Default");
                mat = new Material(sh);
            }
            mat.SetColor("_BaseColor", color);
            mat.color = color;
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.SetInt("_Cull", 0);
            mat.renderQueue = renderQueue;
            return mat;
        }

        private static Mesh BuildFlatDiscMesh(int segments)
        {
            var verts = new Vector3[segments + 1];
            var tris = new int[segments * 3];
            verts[0] = Vector3.zero;
            for (int i = 0; i < segments; i++)
            {
                float ang = (i / (float)segments) * Mathf.PI * 2f;
                verts[i + 1] = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                int next = (i + 1) % segments + 1;
                tris[i * 3] = 0;
                tris[i * 3 + 1] = next;
                tris[i * 3 + 2] = i + 1;
            }
            var m = new Mesh { name = "AttackRangeDisc" };
            m.vertices = verts;
            m.triangles = tris;
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildFlatRingMesh(float innerR, float outerR, int segments, string meshName)
        {
            float inR = Mathf.Max(0.02f, innerR);
            float outR = Mathf.Max(inR + 0.01f, outerR);
            var verts = new Vector3[segments * 2];
            var tris = new int[segments * 6];
            for (int i = 0; i < segments; i++)
            {
                float ang = (i / (float)segments) * Mathf.PI * 2f;
                float c = Mathf.Cos(ang);
                float s = Mathf.Sin(ang);
                verts[i * 2] = new Vector3(c * inR, 0f, s * inR);
                verts[i * 2 + 1] = new Vector3(c * outR, 0f, s * outR);
                int ni = (i + 1) % segments;
                int i0 = i * 2, o0 = i * 2 + 1;
                int i1 = ni * 2, o1 = ni * 2 + 1;
                int t = i * 6;
                tris[t] = i0; tris[t + 1] = o1; tris[t + 2] = o0;
                tris[t + 3] = i0; tris[t + 4] = i1; tris[t + 5] = o1;
            }
            var m = new Mesh { name = meshName };
            m.vertices = verts;
            m.triangles = tris;
            m.RecalculateBounds();
            return m;
        }

        private void EnsureAttackRangeVisual()
        {
            if (_rangeRingRoot != null) return;
            _rangeRingRoot = new GameObject("SelectedAttackRangeRing");
            _rangeRingRoot.transform.SetParent(transform, false);

            _rangeFillMat = CreateRangeRingMaterial(new Color(0.24f, 0.84f, 1.00f, 0.11f), 2660);
            _rangeGlowMat = CreateRangeRingMaterial(new Color(0.24f, 0.84f, 1.00f, 0.22f), 2668);
            _rangeOutlineMat = CreateRangeRingMaterial(new Color(0.30f, 0.92f, 1.00f, 0.92f), 2675);

            var fillGo = new GameObject("FillDisc");
            fillGo.transform.SetParent(_rangeRingRoot.transform, false);
            fillGo.transform.localPosition = Vector3.zero;
            fillGo.AddComponent<MeshFilter>().sharedMesh = BuildFlatDiscMesh(96);
            fillGo.AddComponent<MeshRenderer>().sharedMaterial = _rangeFillMat;
            _rangeFillTf = fillGo.transform;

            var glowGo = new GameObject("SoftGlowRing");
            glowGo.transform.SetParent(_rangeRingRoot.transform, false);
            glowGo.transform.localPosition = new Vector3(0f, 0.004f, 0f);
            _rangeGlowMf = glowGo.AddComponent<MeshFilter>();
            glowGo.AddComponent<MeshRenderer>().sharedMaterial = _rangeGlowMat;

            var outlineGo = new GameObject("OuterRing");
            outlineGo.transform.SetParent(_rangeRingRoot.transform, false);
            outlineGo.transform.localPosition = new Vector3(0f, 0.008f, 0f);
            _rangeOutlineMf = outlineGo.AddComponent<MeshFilter>();
            outlineGo.AddComponent<MeshRenderer>().sharedMaterial = _rangeOutlineMat;

            _rangeRingRoot.SetActive(false);
        }

        private void UpdateAttackRangeIndicator()
        {
            if (_selectedUnit != null && _selectedUnit.Actor != null && !_selectedUnit.Actor.IsDead)
            {
                _rangePreviewActor = _selectedUnit.Actor;
            }

            if (_rangePreviewActor == null || _rangePreviewActor.IsDead || !_rangePreviewActor.gameObject.activeInHierarchy ||
                _inTitleScreen || _gameEnded || IsAvAMode)
            {
                if (_rangeRingRoot != null && _rangeRingRoot.activeSelf) _rangeRingRoot.SetActive(false);
                return;
            }

            EnsureAttackRangeVisual();

            Vector3 center = (_draggingUnit != null && _wasDragMoved && _hasDragRangePreviewPos)
                ? _dragRangePreviewPos
                : _rangePreviewActor.transform.position;
            _rangeRingRoot.transform.position = new Vector3(center.x, 0.048f, center.z);

            float radius = GetUnitEffectiveAttackRange(_rangePreviewActor);
            bool isEnemy = !_rangePreviewActor.IsLeftTeam;

            if (Mathf.Abs(radius - _rangeLastBuiltRadius) > 0.01f)
            {
                _rangeLastBuiltRadius = radius;
                _rangeFillTf.localScale = new Vector3(radius, 1f, radius);
                if (_rangeOutlineMf.sharedMesh != null) Destroy(_rangeOutlineMf.sharedMesh);
                if (_rangeGlowMf.sharedMesh != null) Destroy(_rangeGlowMf.sharedMesh);
                _rangeOutlineMf.sharedMesh = BuildFlatRingMesh(radius - 0.045f, radius + 0.045f, 96, "AttackRangeOutline");
                _rangeGlowMf.sharedMesh = BuildFlatRingMesh(radius - 0.22f, radius + 0.10f, 96, "AttackRangeGlow");
            }

            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.2f);
            Color baseCol = isEnemy ? new Color(1.00f, 0.42f, 0.36f) : new Color(0.26f, 0.88f, 1.00f);
            Color fillCol = new Color(baseCol.r, baseCol.g, baseCol.b, 0.09f + 0.04f * pulse);
            Color glowCol = new Color(baseCol.r, baseCol.g, baseCol.b, 0.18f + 0.12f * pulse);
            Color outCol = isEnemy ? new Color(1.00f, 0.48f, 0.40f, 0.92f) : new Color(0.32f, 0.94f, 1.00f, 0.92f);

            _rangeFillMat.SetColor("_BaseColor", fillCol);
            _rangeFillMat.color = fillCol;
            _rangeGlowMat.SetColor("_BaseColor", glowCol);
            _rangeGlowMat.color = glowCol;
            if (isEnemy != _rangeLastIsEnemy || _rangeOutlineMat.color.r != outCol.r)
            {
                _rangeLastIsEnemy = isEnemy;
                _rangeOutlineMat.SetColor("_BaseColor", outCol);
                _rangeOutlineMat.color = outCol;
            }

            if (!_rangeRingRoot.activeSelf) _rangeRingRoot.SetActive(true);
        }

        private void OnDestroy()
        {
            if (_rangeOutlineMf != null && _rangeOutlineMf.sharedMesh != null) Destroy(_rangeOutlineMf.sharedMesh);
            if (_rangeGlowMf != null && _rangeGlowMf.sharedMesh != null) Destroy(_rangeGlowMf.sharedMesh);
            if (_rangeFillMat != null) Destroy(_rangeFillMat);
            if (_rangeGlowMat != null) Destroy(_rangeGlowMat);
            if (_rangeOutlineMat != null) Destroy(_rangeOutlineMat);
        }

        private void UpdateWorldUnitHover()
        {
            if (_hud == null || _gameEnded || _draggingUnit != null)
            {
                if (_worldUnitHovered)
                {
                    _worldUnitHovered = false;
                    if (_hud != null) _hud.HideWorldUnitTooltip();
                }
                return;
            }

            var mouse = Mouse.current;
            var cam = Camera.main;
            if (mouse == null || cam == null || (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
            {
                if (_worldUnitHovered)
                {
                    _worldUnitHovered = false;
                    _hud.HideWorldUnitTooltip();
                }
                return;
            }

            Vector2 screenPos = mouse.position.ReadValue();
            SpineUnitActor bestActor = null;
            int bestStar = 1;
            bool bestIsEnemy = false;
            Vector2 bestScreenPt = screenPos;
            float bestDist = float.MaxValue;

            void ConsiderActor(SpineUnitActor actor, int star, bool isEnemy)
            {
                if (actor == null || actor.IsDead || actor.Def == null) return;
                Vector3 sp = cam.WorldToScreenPoint(actor.GetCenterWorldPos());
                if (sp.z <= 0f) return;
                float hitPx = ((actor.Def.footprintW >= 3 || actor.Def.footprintH >= 3) ? 72f : 42f) * GetUiPixelScale();
                float d = Vector2.Distance(new Vector2(sp.x, sp.y), screenPos);
                if (d <= hitPx && d < bestDist)
                {
                    bestDist = d;
                    bestActor = actor;
                    bestStar = star;
                    bestIsEnemy = isEnemy;
                    bestScreenPt = new Vector2(sp.x, sp.y);
                }
            }

            for (int i = 0; i < _ownedUnits.Count; i++)
            {
                var u = _ownedUnits[i];
                ConsiderActor(u.Actor, u.Star, false);
            }
            for (int i = 0; i < _enemies.Count; i++)
            {
                var e = _enemies[i];
                ConsiderActor(e.Actor, e.Star, true);
            }
            if (IsPvAMode && _pvaBot != null)
            {
                var botUnits = _pvaBot.OwnedUnits;
                for (int i = 0; i < botUnits.Count; i++)
                {
                    var bu = botUnits[i];
                    if (!bu.IsBench) ConsiderActor(bu.Actor, bu.Star, true);
                }
            }
            if (IsEightPlayerLobby && _lobby != null)
            {
                var f = _lobby.GetFeaturedPairing();
                if (f != null)
                {
                    if (IsAvAMode && f.SeatA?.Bot != null)
                        foreach (var bu in f.SeatA.Bot.OwnedUnits) if (!bu.IsBench) ConsiderActor(bu.Actor, bu.Star, false);
                    if (f.SeatB?.Bot != null)
                        foreach (var ru in f.SeatB.Bot.OwnedUnits) if (!ru.IsBench) ConsiderActor(ru.Actor, ru.Star, true);
                }
            }
            else if (IsAvAMode && _avaBlueBot != null && _avaRedBot != null)
            {
                var bList = _avaBlueBot.OwnedUnits;
                for (int i = 0; i < bList.Count; i++)
                    if (!bList[i].IsBench) ConsiderActor(bList[i].Actor, bList[i].Star, false);
                var rList = _avaRedBot.OwnedUnits;
                for (int i = 0; i < rList.Count; i++)
                    if (!rList[i].IsBench) ConsiderActor(rList[i].Actor, rList[i].Star, true);
            }
            if (_isCombatPhase)
            {
                for (int i = 0; i < _runtimeTempActors.Count; i++)
                {
                    var ta = _runtimeTempActors[i];
                    if (ta != null) ConsiderActor(ta, ta.Star, !ta.IsLeftTeam);
                }
            }

            if (bestActor != null)
            {
                var def = bestActor.Def;
                _hoverInfoBuffer.Def = def;
                _hoverInfoBuffer.Star = bestStar;
                _hoverInfoBuffer.IsEnemy = bestIsEnemy;
                CombatUnit live = _isCombatPhase ? _engine.FindUnitByActor(bestActor) : null;
                if (live != null)
                {
                    _hoverInfoBuffer.IsLiveCombat = true;
                    _hoverInfoBuffer.Star = live.Star;
                    _hoverInfoBuffer.IsEnemy = live.Team != 0;
                    _hoverInfoBuffer.CurrentHp = live.Hp;
                    _hoverInfoBuffer.MaxHp = live.MaxHp;
                    _hoverInfoBuffer.ShieldHp = live.ShieldHp;
                    _hoverInfoBuffer.Atk = live.Atk;
                    _hoverInfoBuffer.Armor = live.Armor;
                    _hoverInfoBuffer.Res = live.Res;
                    _hoverInfoBuffer.AttackInterval = live.AttackInterval;
                    _hoverInfoBuffer.Range = live.Range;
                    _hoverInfoBuffer.MoveSpeed = live.MoveSpeed;
                    _hoverInfoBuffer.Flying = live.Flying;
                    _hoverInfoBuffer.Stealthed = live.Stealthed;
                }
                else
                {
                    var mult = StrongholdStarScaling.Get(bestStar, def.cost);
                    float maxHp = Mathf.Max(1f, Mathf.Round(def.hp * mult.Hp));
                    float baseAtk = def.attackMode == "fireball" && def.fireballAtk > 0f ? def.fireballAtk : def.atk;
                    _hoverInfoBuffer.IsLiveCombat = false;
                    _hoverInfoBuffer.CurrentHp = maxHp;
                    _hoverInfoBuffer.MaxHp = maxHp;
                    _hoverInfoBuffer.ShieldHp = Mathf.Round(def.shieldHp * mult.Shield);
                    _hoverInfoBuffer.Atk = Mathf.Round(baseAtk * mult.Atk);
                    _hoverInfoBuffer.Armor = Mathf.Round(def.def * mult.Def);
                    _hoverInfoBuffer.Res = def.res;
                    _hoverInfoBuffer.AttackInterval = Mathf.Max(0.25f, def.attackInterval);
                    _hoverInfoBuffer.Range = def.range;
                    _hoverInfoBuffer.MoveSpeed = def.moveSpeed;
                    _hoverInfoBuffer.Flying = def.flying;
                    _hoverInfoBuffer.Stealthed = def.stealthCapable;
                }
                _hud.ShowUnitTooltip(_hoverInfoBuffer, bestScreenPt, false);
                _worldUnitHovered = true;
            }
            else if (_worldUnitHovered)
            {
                _worldUnitHovered = false;
                _hud.HideWorldUnitTooltip();
            }
        }

        private OwnedUnit PickOwnedUnitAt(Vector3 worldPos)
        {
            OwnedUnit best = null;
            float bestDist = 0.95f;
            foreach (var u in _ownedUnits)
            {
                if (u.Actor == null || u.Actor.IsDead) continue;
                Vector3 pos = u.Actor.transform.position;
                float d = Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(worldPos.x, worldPos.z));
                if (d < bestDist) { bestDist = d; best = u; }
            }
            return best;
        }

        private void TryMoveUnitToWorld(OwnedUnit unit, Vector3 hitWorld, Vector2 screenPos)
        {
            if (_hud.IsPointerOverBottomSellZone(screenPos)) { SellUnit(unit); return; }

            if (ArknightsArenaBuilder.TryWorldToAllyTile(hitWorld, out float ax, out float ay))
            {
                OwnedUnit occupant = FindDeployedUnitAtTile(ax, ay);
                if (occupant != null && occupant != unit)
                {
                    if (unit.IsBench)
                    {
                        int netPop = DeployedPop - Mathf.Max(1, occupant.Def.pop) + Mathf.Max(1, unit.Def.pop);
                        if (netPop > _level)
                        {
                            _audio?.PlayInvalidAction();
                            SetNotice($"当前最多上阵 {_level} 人口（升级可增加上限）");
                            SnapUnitBack(unit);
                            return;
                        }
                        int oldSlot = unit.BenchSlot;
                        unit.IsBench = false;
                        unit.BenchSlot = -1;
                        unit.HomeX = ax;
                        unit.HomeY = ay;
                        unit.Actor.ArenaX = ax;
                        unit.Actor.ArenaY = ay;
                        unit.Actor.SetBenchMode(false, -1, ArknightsArenaBuilder.ArenaToWorld(ax, ay));

                        occupant.IsBench = true;
                        occupant.BenchSlot = oldSlot;
                        occupant.Actor.SetBenchMode(true, oldSlot, ArknightsArenaBuilder.BenchSlotToWorld(oldSlot));
                    }
                    else
                    {
                        float oldX = unit.HomeX;
                        float oldY = unit.HomeY;
                        unit.HomeX = ax;
                        unit.HomeY = ay;
                        unit.Actor.ArenaX = ax;
                        unit.Actor.ArenaY = ay;
                        unit.Actor.SetBenchMode(false, -1, ArknightsArenaBuilder.ArenaToWorld(ax, ay));

                        occupant.HomeX = oldX;
                        occupant.HomeY = oldY;
                        occupant.Actor.ArenaX = oldX;
                        occupant.Actor.ArenaY = oldY;
                        occupant.Actor.SetBenchMode(false, -1, ArknightsArenaBuilder.ArenaToWorld(oldX, oldY));
                    }
                    return;
                }

                if (unit.IsBench)
                {
                    if (DeployedPop + Mathf.Max(1, unit.Def.pop) > _level)
                    {
                        _audio?.PlayInvalidAction();
                        SetNotice($"当前最多上阵 {_level} 人口（升级可增加上限）");
                        SnapUnitBack(unit);
                        return;
                    }
                    unit.IsBench = false;
                    unit.BenchSlot = -1;
                }
                unit.HomeX = ax;
                unit.HomeY = ay;
                unit.Actor.ArenaX = ax;
                unit.Actor.ArenaY = ay;
                unit.Actor.SetBenchMode(false, -1, ArknightsArenaBuilder.ArenaToWorld(ax, ay));
                return;
            }

            int benchSlot = ArknightsArenaBuilder.TryWorldToBenchSlot(hitWorld);
            if (benchSlot >= 0)
            {
                OwnedUnit occupant = FindUnitInBenchSlot(benchSlot);
                if (occupant != null && occupant != unit)
                {
                    if (unit.IsBench)
                    {
                        int oldSlot = unit.BenchSlot;
                        unit.BenchSlot = benchSlot;
                        occupant.BenchSlot = oldSlot;
                        unit.Actor.SetBenchMode(true, benchSlot, ArknightsArenaBuilder.BenchSlotToWorld(benchSlot));
                        occupant.Actor.SetBenchMode(true, oldSlot, ArknightsArenaBuilder.BenchSlotToWorld(oldSlot));
                    }
                    else
                    {
                        float oldX = unit.HomeX;
                        float oldY = unit.HomeY;
                        unit.IsBench = true;
                        unit.BenchSlot = benchSlot;
                        unit.Actor.SetBenchMode(true, benchSlot, ArknightsArenaBuilder.BenchSlotToWorld(benchSlot));

                        occupant.IsBench = false;
                        occupant.BenchSlot = -1;
                        occupant.HomeX = oldX;
                        occupant.HomeY = oldY;
                        occupant.Actor.ArenaX = oldX;
                        occupant.Actor.ArenaY = oldY;
                        occupant.Actor.SetBenchMode(false, -1, ArknightsArenaBuilder.ArenaToWorld(oldX, oldY));
                    }
                }
                else
                {
                    unit.IsBench = true;
                    unit.BenchSlot = benchSlot;
                    unit.Actor.SetBenchMode(true, benchSlot, ArknightsArenaBuilder.BenchSlotToWorld(benchSlot));
                }
                return;
            }

            SnapUnitBack(unit);
        }

        private static void SnapUnitBack(OwnedUnit unit)
        {
            if (unit.IsBench) unit.Actor.SetBenchMode(true, unit.BenchSlot, ArknightsArenaBuilder.BenchSlotToWorld(unit.BenchSlot));
            else unit.Actor.SetBenchMode(false, -1, ArknightsArenaBuilder.ArenaToWorld(unit.HomeX, unit.HomeY));
        }

        private void ResolveCombatRound(bool playerWon, int survivingEnemies)
        {
            _isCombatPhase = false;
            PushCombatStats(false);
            if (_showcaseMode)
            {
                StartNewRun();
                SetNotice(playerWon ? "6v6 机制演练胜利！已返回自走棋模式" : "6v6 机制演练结束！已返回自走棋模式");
                return;
            }

            _lastNetherseaZoneCount = _engine.LastNetherseaZoneCount;
            TriggerPrepEnterTraits();
            int ursusBonus = _engine.UrsusGoldLeft;
            int interest = Mathf.Min(5, _gold / 10);
            int roundIncome = 5 + interest + (playerWon ? 1 : 0) + ursusBonus;
            _gold += roundIncome;
            if (roundIncome > 0) _audio?.PlayGoldBurst(roundIncome);
            GrantXp(2);

            if (IsEightPlayerLobby && _lobby != null)
            {
                var feat = _lobby.GetFeaturedPairing();
                string rLabel = StrongholdTraitCatalog.FormatRoundLabel(_round);
                if (IsAvAMode && feat != null && feat.SeatA?.Bot != null && feat.SeatB?.Bot != null)
                {
                    int winSide = playerWon ? 0 : 1;
                    var (betPlaced, betWon, payout, netDelta) = _avaMatch.SettleRoundBet(winSide);
                    feat.SeatA.Bot.ResolveCombatRound(winSide == 0, winSide == 1 ? survivingEnemies : 0, _round, _engine.GetLastNetherseaZoneCount(0), _engine.UrsusGoldLeft);
                    if (!feat.IsGhost)
                        feat.SeatB.Bot.ResolveCombatRound(winSide == 1, winSide == 0 ? _engine.SurvivingAllies : 0, _round, _engine.GetLastNetherseaZoneCount(1), _engine.UrsusGoldRight);
                    _lobby.CheckAndHandleElimination(feat.SeatA, feat.SeatB.Name, _round, rLabel, _playerHp);
                    if (!feat.IsGhost) _lobby.CheckAndHandleElimination(feat.SeatB, feat.SeatA.Name, _round, rLabel, _playerHp);

                    if (betPlaced && betWon) { _audio?.PlayRoundVictory(); _audio?.PlayGoldBurst(payout); }
                    else if (betPlaced) _audio?.PlayRoundDefeat();

                    int alive8 = _lobby.CountAlive(_playerHp);
                    if (alive8 <= 1)
                    {
                        var champ = _lobby.GetLastSurvivorOrLeader(_playerHp);
                        _avaMatch.SettleChampionBet(champ.SeatIndex);
                        champ.FinalPlacement = 1;
                        _gameEnded = true;
                        _victory = _avaMatch.NetProfit >= 0;
                        RefreshHud();
                        return;
                    }
                    if (_round % 8 == 0)
                    {
                        _avaWaitingModal = true;
                        RefreshHud();
                        if (_hud != null) _hud.OpenLobby8CheckpointModal(_round, _lobby, _avaMatch);
                        return;
                    }
                    _round++;
                    EnterPrepPhase(false);
                    return;
                }
                else if (feat != null && feat.SeatB?.Bot != null)
                {
                    if (!playerWon)
                    {
                        int hpLoss = PvABotController.ComputeRoundHpLoss(survivingEnemies, _round);
                        _playerHp = Mathf.Max(0, _playerHp - hpLoss);
                        _audio?.PlayPlayerHpLoss(hpLoss);
                        _audio?.PlayRoundDefeat();
                        _hud?.TriggerHpLossEffect(hpLoss, _playerHp);
                        _hud?.TriggerRoundResultBanner(false, _round, roundIncome, hpLoss);
                        TriggerCameraShake(Mathf.Clamp(0.16f + hpLoss * 0.012f, 0.18f, 0.36f), 0.36f);
                    }
                    else
                    {
                        _audio?.PlayRoundVictory();
                        _hud?.TriggerRoundResultBanner(true, _round, roundIncome, 0);
                    }
                    if (!feat.IsGhost)
                        feat.SeatB.Bot.ResolveCombatRound(!playerWon, playerWon ? _engine.SurvivingAllies : 0, _round, _engine.GetLastNetherseaZoneCount(1), _engine.UrsusGoldRight);
                    _lobby.CheckAndHandleElimination(feat.SeatB, "你（指挥官）", _round, rLabel, _playerHp);

                    if (_playerHp <= 0)
                    {
                        _lobby.MarkHumanEliminated(_round, feat.SeatB.Name);
                        _gameEnded = true;
                        _victory = _lobby.Seats[0].FinalPlacement <= 4;
                        RefreshHud();
                        return;
                    }
                    if (_lobby.CountAlive(_playerHp) <= 1)
                    {
                        _lobby.Seats[0].FinalPlacement = 1;
                        _gameEnded = true;
                        _victory = true;
                        RefreshHud();
                        return;
                    }
                    _round++;
                    EnterPrepPhase(false);
                    return;
                }
            }

            if (IsAvAMode && _avaBlueBot != null && _avaRedBot != null)
            {
                int winningSide = playerWon ? 0 : 1; // 0=Blue, 1=Red
                var (betPlaced, betWon, payout, netDelta) = _avaMatch.SettleRoundBet(winningSide);
                var (blueLoss, _) = _avaBlueBot.ResolveCombatRound(winningSide == 0, winningSide == 1 ? survivingEnemies : 0, _round, _engine.GetLastNetherseaZoneCount(0), _engine.UrsusGoldLeft);
                var (redLoss, _) = _avaRedBot.ResolveCombatRound(winningSide == 1, winningSide == 0 ? _engine.SurvivingAllies : 0, _round, _engine.GetLastNetherseaZoneCount(1), _engine.UrsusGoldRight);
                _lastAvABlueOutcome = winningSide == 0 ? "上回合获胜" : $"上回合失利(-{blueLoss}血)";
                _lastAvARedOutcome = winningSide == 1 ? "上回合获胜" : $"上回合失利(-{redLoss}血)";

                if (blueLoss > 0) _hud?.TriggerAvASideHpLoss(0, blueLoss, _avaBlueBot.Hp);
                if (redLoss > 0) _hud?.TriggerAvASideHpLoss(1, redLoss, _avaRedBot.Hp);
                if (betPlaced && betWon)
                {
                    _audio?.PlayRoundVictory();
                    _audio?.PlayGoldBurst(payout);
                }
                else if (betPlaced)
                {
                    _audio?.PlayRoundDefeat();
                }

                string winLbl = GetAvASideName(winningSide);
                string betMsg = !betPlaced ? "（本回合观望）" : (betWon ? $" · 竞猜命中 +{netDelta} 筹码！" : $" · 竞猜失利 {netDelta} 筹码");
                SetNotice($"第 {StrongholdTraitCatalog.FormatRoundLabel(_round)} 回合 {winLbl} 胜出{betMsg}");

                if (_avaBlueBot.Hp <= 0 || _avaRedBot.Hp <= 0)
                {
                    int champWinner = _avaBlueBot.Hp > _avaRedBot.Hp ? 0 : 1;
                    var (cWon, cPay) = _avaMatch.SettleChampionBet(champWinner);
                    _avaBlueBot.EmitEndGameTaunt(champWinner == 0, _pvaConfig.GetSideConfig(0));
                    _avaRedBot.EmitEndGameTaunt(champWinner == 1, _pvaConfig.GetSideConfig(1));
                    _gameEnded = true;
                    _victory = _avaMatch.NetProfit >= 0;
                    RefreshHud();
                    return;
                }

                if (_round % 8 == 0)
                {
                    _avaMatch.UpdateLiveOdds(_avaBlueBot, _avaRedBot);
                    _avaWaitingModal = true;
                    RefreshHud();
                    if (_hud != null) _hud.OpenAvACheckpointModal(_round, _avaBlueBot, _avaRedBot, _avaMatch);
                    return;
                }

                _round++;
                EnterPrepPhase(false);
                return;
            }

            if (IsPvAMode && _pvaBot != null)
            {
                var (aiHpLoss, _) = _pvaBot.ResolveCombatRound(!playerWon, playerWon ? _engine.SurvivingAllies : 0, _round, _engine.GetLastNetherseaZoneCount(1), _engine.UrsusGoldRight);
                _lastPvARoundOutcome = playerWon ? $"上回合AI失利(-{aiHpLoss}血)" : "上回合AI获胜";
                if (playerWon)
                {
                    _audio?.PlayRoundVictory();
                    _hud?.TriggerPvAEnemyHpLoss(aiHpLoss, _pvaBot.Hp);
                    _hud?.TriggerRoundResultBanner(true, _round, roundIncome, 0);
                    if (ArenaStageDirector.Instance != null) ArenaStageDirector.Instance.TriggerGoldCelebrationWave();
                    SetNotice($"回合 {StrongholdTraitCatalog.FormatRoundLabel(_round)} 胜利！对手损失 {aiHpLoss} 生命（剩 {_pvaBot.Hp}），你获 {roundIncome} 金");
                }
                else
                {
                    int hpLoss = PvABotController.ComputeRoundHpLoss(survivingEnemies, _round);
                    _playerHp = Mathf.Max(0, _playerHp - hpLoss);
                    _audio?.PlayPlayerHpLoss(hpLoss);
                    _audio?.PlayRoundDefeat();
                    _hud?.TriggerHpLossEffect(hpLoss, _playerHp);
                    _hud?.TriggerRoundResultBanner(false, _round, roundIncome, hpLoss);
                    if (ArenaStageDirector.Instance != null) ArenaStageDirector.Instance.TriggerDefeatAlertPulse();
                    TriggerCameraShake(Mathf.Clamp(0.16f + hpLoss * 0.012f, 0.18f, 0.36f), 0.36f);
                    SetNotice($"回合 {StrongholdTraitCatalog.FormatRoundLabel(_round)} 失利 (-{hpLoss} 生命)，获 {roundIncome} 金");
                }
                if (_playerHp <= 0)
                {
                    _gameEnded = true;
                    _victory = false;
                    _pvaBot.EmitEndGameTaunt(true, _pvaConfig.GetSideConfig(0));
                    RefreshHud();
                    return;
                }
                if (_pvaBot.Hp <= 0)
                {
                    _gameEnded = true;
                    _victory = true;
                    _pvaBot.EmitEndGameTaunt(false, _pvaConfig.GetSideConfig(0));
                    RefreshHud();
                    return;
                }
                _round++;
                EnterPrepPhase(false);
                if (_vfx != null)
                {
                    _vfx.SpawnImpactRing(
                        ArknightsArenaBuilder.ArenaToWorld(8f, 4.5f, 0.05f),
                        playerWon ? new Color(1f, 0.86f, 0.32f) : new Color(0.96f, 0.22f, 0.30f),
                        4.2f, 0.55f);
                }
                return;
            }

            if (!playerWon)
            {
                int hpLoss = PvABotController.ComputeRoundHpLoss(survivingEnemies, _round);
                _playerHp = Mathf.Max(0, _playerHp - hpLoss);
                _audio?.PlayPlayerHpLoss(hpLoss);
                _audio?.PlayRoundDefeat();
                _hud?.TriggerHpLossEffect(hpLoss, _playerHp);
                _hud?.TriggerRoundResultBanner(false, _round, roundIncome, hpLoss);
                if (ArenaStageDirector.Instance != null) ArenaStageDirector.Instance.TriggerDefeatAlertPulse();
                TriggerCameraShake(Mathf.Clamp(0.16f + hpLoss * 0.012f, 0.18f, 0.36f), 0.36f);
                SetNotice($"回合 {StrongholdTraitCatalog.FormatRoundLabel(_round)} 失利 (-{hpLoss} 生命)，获 {roundIncome} 金{(ursusBonus > 0 ? $"（含乌萨斯+{ursusBonus}）" : "")}");
            }
            else
            {
                _audio?.PlayRoundVictory();
                _hud?.TriggerRoundResultBanner(true, _round, roundIncome, 0);
                if (ArenaStageDirector.Instance != null) ArenaStageDirector.Instance.TriggerGoldCelebrationWave();
                SetNotice($"回合 {StrongholdTraitCatalog.FormatRoundLabel(_round)} 胜利！获 {roundIncome} 金{(ursusBonus > 0 ? $"（含乌萨斯+{ursusBonus}）" : "")}");
            }

            if (_playerHp <= 0) { _gameEnded = true; _victory = false; RefreshHud(); return; }
            if (_round >= MaxRounds && playerWon) { _gameEnded = true; _victory = true; RefreshHud(); return; }

            _round = Mathf.Min(MaxRounds, _round + 1);
            EnterPrepPhase(false);
            if (_vfx != null)
            {
                _vfx.SpawnImpactRing(
                    ArknightsArenaBuilder.ArenaToWorld(8f, 4.5f, 0.05f),
                    playerWon ? new Color(1f, 0.86f, 0.32f) : new Color(0.96f, 0.22f, 0.30f),
                    4.2f, 0.55f);
            }
        }

        private void TriggerCameraShake(float intensity, float duration)
        {
            var cam = Camera.main;
            if (cam == null) return;
            if (_camShakeTimer <= 0f)
            {
                _camRestPos = cam.transform.position;
                _camRestCaptured = true;
            }
            _camShakeIntensity = Mathf.Max(_camShakeIntensity, intensity);
            _camShakeDuration = Mathf.Max(_camShakeDuration, duration);
            _camShakeTimer = Mathf.Max(_camShakeTimer, duration);
        }

        private void StepCameraShake(float dt)
        {
            if (_camShakeTimer <= 0f) return;
            var cam = Camera.main;
            if (cam == null) { _camShakeTimer = 0f; return; }
            _camShakeTimer = Mathf.Max(0f, _camShakeTimer - dt);
            if (_camShakeTimer <= 0f)
            {
                if (_camRestCaptured) cam.transform.position = _camRestPos;
                _camRestCaptured = false;
                _camShakeIntensity = 0f;
                return;
            }
            float frac = _camShakeDuration > 0f ? (_camShakeTimer / _camShakeDuration) : 0f;
            float ox = Mathf.Sin(Time.unscaledTime * 68f) * _camShakeIntensity * frac;
            float oy = Mathf.Cos(Time.unscaledTime * 52f) * _camShakeIntensity * 0.65f * frac;
            cam.transform.position = _camRestPos + new Vector3(ox, oy, 0f);
        }

        private void SetNotice(string msg)
        {
            _statusNotice = msg;
            _noticeTimer = 5.0f;
        }

        private void RefreshHud()
        {
            if (_hud == null) return;
            _traitHudDirty = false;
            if (!_isCombatPhase) SyncDualBossForms();

            var traits = GetCurrentTraitStatuses();
            bool miracleOn = IsTraitActive("奇迹");
            float miraclePct = miracleOn ? Mathf.Min(100f, 18f + 0.25f * GetTraitStacks("奇迹")) : 0f;

            var cards = new ShopCardSnapshot[5];
            for (int i = 0; i < 5; i++)
            {
                var st = _shopSlots[i];
                int totalEq = 0;
                int oneStars = 0;
                bool has3 = false;
                if (st.Unit != null) GetOwnedCopyStats(st.Unit.id, out totalEq, out oneStars, out has3);
                int effCost = st.Unit != null ? GetEffectiveShopCost(st.Unit) : 0;
                cards[i] = new ShopCardSnapshot
                {
                    SlotIndex = i,
                    Unit = st.Unit,
                    Purchased = st.Purchased,
                    EffectiveCost = effCost,
                    IsDiscounted = st.Unit != null && effCost < st.Unit.cost,
                    CanAffordable = st.Unit != null && _gold >= effCost,
                    OwnedTotalCopies = totalEq,
                    OwnedOneStarCount = oneStars,
                    HasThreeStar = has3,
                };
            }

            var snap = new StrongholdUiSnapshot
            {
                Round = _round,
                MaxRounds = MaxRounds,
                IsCombatPhase = _isCombatPhase,
                PhaseTimeRemaining = _isCombatPhase ? _engine.Elapsed : _prepTimer,
                PhaseTimeTotal = _isCombatPhase ? 120f : PrepDuration,
                PlayerHp = _playerHp,
                MaxPlayerHp = 100,
                Gold = _gold,
                Level = _level,
                Xp = _xp,
                XpToNext = _level < XpToNext.Length ? XpToNext[_level] : 0,
                DeployedPop = DeployedPop,
                MaxPop = _level,
                ShopFrozen = _shopFrozen,
                RefreshCost = RefreshCost,
                NextRefreshFree = _nextRefreshFree,
                MiracleFreeChancePct = miraclePct,
                XpBuyCost = XpBuyCost,
                SpeedMult = _speedMult,
                CostOdds = ShopOdds[Mathf.Clamp(_level, 1, MaxLevel)],
                HasSelectedUnit = _selectedUnit != null,
                SelectedUnitLabel = _selectedUnit != null ? $"{_selectedUnit.Def.name} ({_selectedUnit.Star}★)" : "",
                SelectedUnitSellValue = _selectedUnit != null ? GetSellValue(_selectedUnit) : 0,
                IsDraggingUnit = _draggingUnit != null && _wasDragMoved,
                GameEnded = _gameEnded,
                Victory = _victory,
                UncappedStacksMode = _uncappedStacksMode,
                DifficultyIndex = _difficultyIndex,
                IsPvAMode = IsPvAMode,
                IsAvAMode = IsAvAMode,
                IsEightPlayerLobby = IsEightPlayerLobby,
                LobbyFinalPlacement = (_lobby != null && _lobby.Seats[0] != null) ? _lobby.Seats[0].FinalPlacement : 0,
                PvAOpponentLabel = _pvaConfig.GetDisplayLabel(),
                AvAWinnerLabel = (IsEightPlayerLobby && _lobby != null) ? _lobby.GetLastSurvivorOrLeader(_playerHp).Name : ((_avaBlueBot != null && _avaRedBot != null) ? GetAvASideName(_avaBlueBot.Hp >= _avaRedBot.Hp ? 0 : 1) : ""),
                AvAEndSummary = BuildAvAEndSummary(),
                StatusNotice = _statusNotice,
                ShopCards = cards,
                Traits = traits,
            };
            _hud.RefreshUI(snap);
            if (IsEightPlayerLobby && _lobby != null)
            {
                if (IsAvAMode)
                {
                    var f = _lobby.GetFeaturedPairing();
                    _hud.RefreshAvAHud(_round, _isCombatPhase, f?.SeatA?.Bot, f?.SeatB?.Bot, _avaMatch, _pvaConfig, isEightPlayer: true);
                }
                _hud.RefreshLobbyHud(_lobby, _playerHp, _level, _gold, _avaMatch, IsAvAMode);
            }
            else if (IsAvAMode && _avaBlueBot != null && _avaRedBot != null)
            {
                _hud.RefreshAvAHud(_round, _isCombatPhase, _avaBlueBot, _avaRedBot, _avaMatch, _pvaConfig);
            }
            else if (IsPvAMode && _pvaBot != null)
            {
                _hud.RefreshPvAOpponentPanel(_pvaBot, _pvaConfig, _isCombatPhase);
            }
            SyncBenchEngineLedVisuals();
        }

        private string BuildAvAEndSummary()
        {
            if (IsEightPlayerLobby && IsAvAMode && _lobby != null)
            {
                string w = _lobby.GetLastSurvivorOrLeader(_playerHp).Name;
                string cRes8 = _avaMatch.ChampionWon ? $"冠军单命中 (+{_avaMatch.ChampionPayout})" : "冠军单未中";
                string sign8 = _avaMatch.NetProfit >= 0 ? "+" : "";
                return $"8人赛总冠军：{w}  ·  {cRes8}\n最终筹码：{_avaMatch.Chips}（净盈亏 {sign8}{_avaMatch.NetProfit}）  ·  回合胜率：{_avaMatch.GetWinRateText()}  ·  干预 {_avaMatch.TotalInterventionsUsed} 次";
            }
            if (!IsAvAMode || _avaBlueBot == null || _avaRedBot == null) return "";
            string winner = GetAvASideName(_avaBlueBot.Hp >= _avaRedBot.Hp ? 0 : 1);
            string cRes = _avaMatch.ChampionWon ? $"冠军单命中 (+{_avaMatch.ChampionPayout})" : "冠军单未中";
            string sign = _avaMatch.NetProfit >= 0 ? "+" : "";
            return $"总冠军：{winner}  ·  {cRes}\n最终筹码：{_avaMatch.Chips}（净盈亏 {sign}{_avaMatch.NetProfit}）  ·  回合胜率：{_avaMatch.GetWinRateText()}  ·  干预 {_avaMatch.TotalInterventionsUsed} 次";
        }

        public void SetEightPlayerLobby(bool enabled)
        {
            _pvaConfig.EightPlayerLobby = enabled;
            _pvaConfig.SaveToPrefs();
            if (_hud != null) _hud.ApplyPvAConfigSnapshot(_pvaConfig);
        }

        private void HandleLobbySelectSeat(int seatIdx)
        {
            if (!IsEightPlayerLobby || _lobby == null || seatIdx < 0 || seatIdx >= 8) return;
            if (IsAvAMode && !_isCombatPhase)
            {
                _preferredFeaturedSeat = seatIdx;
                _lobby.SwitchFeaturedPairingBySeat(seatIdx);
                var f = _lobby.GetFeaturedPairing();
                _avaMatch.UpdateLiveOdds(f?.SeatA?.Bot, f?.SeatB?.Bot);
                RefreshHud();
            }
            else if (_hud != null)
            {
                _hud.OpenLobbyScoutModal(_lobby.Seats[seatIdx], _playerHp, _level, _gold);
            }
        }

        private void HandleLobbyAskInterview(string question, System.Action<string> onFormatted)
        {
            if (_lobby == null) return;
            _lobby.AnswerTopSeatsInterview(_pvaConfig, question, new[] { 0, 1, 2 }, onFormatted);
        }

        public void ConfirmLobby8PreMatch(int champSeatIdx, int champStake)
        {
            if (_lobby == null) return;
            float[] odds = _lobby.ComputeEightSeatChampionOdds();
            int seat = Mathf.Clamp(champSeatIdx, 0, 7);
            float o = (odds[seat] > 0f) ? odds[seat] : 6.50f;
            _avaMatch.PlaceInitialChampionBet(seat, champStake, o);
            _preferredFeaturedSeat = seat;
            _avaWaitingModal = false;
            if (_hud != null) _hud.HideAllLobbyModals();
            EnterPrepPhase(true);
            SetNotice($"已锁定总冠军注单：{_lobby.Seats[seat].Name} {champStake} 筹码（赔率 {o:0.00}x，预计 {_avaMatch.ChampionExpectedPayout}）！");
            RefreshHud();
        }

        private void HandleLobbyCheckpointSwitchSeat(int newSeatIdx, int newStake)
        {
            if (_lobby == null) return;
            float[] odds = _lobby.ComputeEightSeatChampionOdds();
            int seat = Mathf.Clamp(newSeatIdx, 0, 7);
            if (odds[seat] > 0f && _avaMatch.SwitchChampionBet(seat, newStake, odds[seat]))
            {
                _preferredFeaturedSeat = seat;
                _audio?.PlayShopSell(newStake);
                SetNotice($"反手换押 {_lobby.Seats[seat].Name} {newStake} 筹码（原注退 80%，预计 {_avaMatch.ChampionExpectedPayout}）！");
            }
            _avaWaitingModal = false;
            _round++;
            EnterPrepPhase(false);
            RefreshHud();
        }

        public void SetGameModeIndex(int modeIndex)
        {
            _pvaConfig.GameModeIndex = Mathf.Clamp(modeIndex, 0, 2);
            _pvaConfig.PvAMode = _pvaConfig.GameModeIndex == 1;
            _pvaConfig.SaveToPrefs();
            if (_hud != null) _hud.ApplyPvAConfigSnapshot(_pvaConfig);
        }

        public void SetUseOfflineBot(bool offline)
        {
            _pvaConfig.UseOfflineBot = offline;
            _pvaConfig.EightPlayerApiMode = offline ? 2 : 0;
            _pvaConfig.SaveToPrefs();
            if (_hud != null) _hud.ApplyPvAConfigSnapshot(_pvaConfig);
        }

        public void SetAvABlackWhistleEnabled(bool enabled)
        {
            _pvaConfig.AllowAvAInterventions = enabled;
            _pvaConfig.SaveToPrefs();
            if (_hud != null) _hud.ApplyPvAConfigSnapshot(_pvaConfig);
        }

        private void RefreshAvAHudOnly()
        {
            if (IsEightPlayerLobby && _lobby != null && _hud != null)
            {
                var f = _lobby.GetFeaturedPairing();
                _avaMatch.UpdateLiveOdds(f?.SeatA?.Bot, f?.SeatB?.Bot);
                _hud.RefreshAvAHud(_round, _isCombatPhase, f?.SeatA?.Bot, f?.SeatB?.Bot, _avaMatch, _pvaConfig, isEightPlayer: true);
                _hud.RefreshLobbyHud(_lobby, _playerHp, _level, _gold, _avaMatch, IsAvAMode);
                return;
            }
            if (IsAvAMode && _hud != null && _avaBlueBot != null && _avaRedBot != null)
            {
                _avaMatch.UpdateLiveOdds(_avaBlueBot, _avaRedBot);
                _hud.RefreshAvAHud(_round, _isCombatPhase, _avaBlueBot, _avaRedBot, _avaMatch, _pvaConfig);
            }
        }

        private string GetAvASideName(int side)
        {
            if (IsEightPlayerLobby && _lobby != null)
            {
                var f = _lobby.GetFeaturedPairing();
                var seat = side == 0 ? f?.SeatA : f?.SeatB;
                if (seat != null && !string.IsNullOrWhiteSpace(seat.Name)) return seat.Name;
            }
            return _pvaConfig.GetAvASideDisplayName(side == 0 ? 0 : 1);
        }

        private void HandleAvASendSpectatorMessage(int side, string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return;
            PvABotController targetBot = null;
            PvAConfig sideCfg = null;
            int targetSide = side == 1 ? 1 : 0;

            if (IsEightPlayerLobby && _lobby != null)
            {
                var f = _lobby.GetFeaturedPairing();
                var seat = targetSide == 0 ? f?.SeatA : f?.SeatB;
                if (seat != null && seat.Bot != null)
                {
                    targetBot = seat.Bot;
                    sideCfg = seat.SeatApiConfig ?? _pvaConfig.GetSideConfig(targetSide);
                }
            }
            else
            {
                targetBot = targetSide == 0 ? _avaBlueBot : _avaRedBot;
                sideCfg = _pvaConfig.GetSideConfig(targetSide);
            }

            if (targetBot == null) return;
            string sideName = GetAvASideName(targetSide);
            targetBot.SetSideDisplayName(sideName);
            SetNotice($"已向 {sideName} 发送吐槽：“{message}”（AI 思考中…）");
            targetBot.ReceiveSpectatorMessage(sideCfg, message, _isCombatPhase, () =>
            {
                RefreshAvAHudOnly();
            });
            RefreshAvAHudOnly();
        }

        private void HandleAvAAskStrategy(string question, System.Action<string, string> onBothReplied)
        {
            if (_avaBlueBot == null || _avaRedBot == null) return;
            _avaBlueBot.SetSideDisplayName(GetAvASideName(0));
            _avaRedBot.SetSideDisplayName(GetAvASideName(1));
            string ctx = $"第{StrongholdTraitCatalog.FormatRoundLabel(_round)}回合，{GetAvASideName(0)} HP={_avaBlueBot.Hp}(Lv.{_avaBlueBot.Level}) vs {GetAvASideName(1)} HP={_avaRedBot.Hp}(Lv.{_avaRedBot.Level})";
            string blueAns = null, redAns = null;
            bool bDone = false, rDone = false;
            _avaBlueBot.AnswerInterview(_pvaConfig.GetSideConfig(0), question, ctx, ans => { blueAns = ans; bDone = true; if (rDone) onBothReplied?.Invoke(blueAns, redAns); });
            _avaRedBot.AnswerInterview(_pvaConfig.GetSideConfig(1), question, ctx, ans => { redAns = ans; rDone = true; if (bDone) onBothReplied?.Invoke(blueAns, redAns); });
        }

        public void ConfirmAvAPreMatch(int champSide, int champStake)
        {
            if (_avaBlueBot == null || _avaRedBot == null) return;
            _avaMatch.UpdateLiveOdds(_avaBlueBot, _avaRedBot);
            float odds = champSide == 0 ? _avaMatch.LiveBlueChampOdds : _avaMatch.LiveRedChampOdds;
            _avaMatch.PlaceInitialChampionBet(champSide, champStake, odds);
            _avaWaitingModal = false;
            if (_hud != null) _hud.HideAllAvAModals();
            EnterPrepPhase(true);
            SetNotice($"已锁定冠军注单：{GetAvASideName(champSide)} {champStake} 筹码（预计可得 {_avaMatch.ChampionExpectedPayout}）！");
            RefreshHud();
        }

        private void HandleAvASetRoundBet(int side, int stake)
        {
            if (_isCombatPhase) return;
            if (IsEightPlayerLobby && _lobby != null)
            {
                var f = _lobby.GetFeaturedPairing();
                _avaMatch.UpdateLiveOdds(f?.SeatA?.Bot, f?.SeatB?.Bot);
            }
            else
            {
                _avaMatch.UpdateLiveOdds(_avaBlueBot, _avaRedBot);
            }
            _avaMatch.SetRoundBet(side, stake);
            if (side >= 0) _audio?.PlayShopBuy(1);
            RefreshAvAHudOnly();
        }

        private void HandleAvAClaimBailout()
        {
            if (_avaMatch.TryClaimBailout())
            {
                _audio?.PlayGoldBurst(200);
                SetNotice("已领取场外救援低保 +200 筹码，东山再起！");
                RefreshAvAHudOnly();
            }
        }

        public void HandleAvATriggerIntervention(string id, int targetSide)
        {
            if (!_pvaConfig.AllowAvAInterventions)
            {
                SetNotice("本局已关闭大手系统（公平竞技模式）");
                return;
            }
            PvABotController botLeft = IsEightPlayerLobby && _lobby != null ? _lobby.GetFeaturedPairing()?.SeatA?.Bot : _avaBlueBot;
            PvABotController botRight = IsEightPlayerLobby && _lobby != null ? _lobby.GetFeaturedPairing()?.SeatB?.Bot : _avaRedBot;
            if (botLeft == null || botRight == null) return;
            if (!AvAMatchManager.IsInterventionAvailableInPhase(id, _isCombatPhase)) return;
            if (!_avaMatch.TrySpendIntervention(id)) return;

            int tgt = targetSide == 1 ? 1 : 0;
            var tgtBot = tgt == 0 ? botLeft : botRight;
            string tgtLbl = GetAvASideName(tgt);

            switch (id)
            {
                case AvAMatchManager.IntervStimMoney:
                    tgtBot.ApplyExternalGoldDelta(6, $"大手空投+6金币给{tgtLbl}");
                    _audio?.PlayGoldBurst(6);
                    SetNotice($"大手生效：偷偷给{tgtLbl}塞了 +6 金币！");
                    break;
                case AvAMatchManager.IntervBoostStacks:
                    string tr = tgtBot.ApplyExternalTopTraitStackBoost(25, $"大手加层");
                    _audio?.PlayMiracleFreeChime();
                    SetNotice($"大手生效：{tgtLbl}【{tr}】直接 +25 层！");
                    break;
                case AvAMatchManager.IntervBattleStim:
                    int cnt = _engine.ApplyInterventionStim(tgt, 0.40f, 6.0f, 0.20f);
                    tgtBot.AppendRefereeEvent("大手投放战地兴奋剂(攻速+40%/20%护盾)");
                    _audio?.PlayCombatStart();
                    SetNotice($"大手生效：{tgtLbl} {cnt} 名单位注射兴奋剂（攻速+40% + 护盾）！");
                    break;
                case AvAMatchManager.IntervTaxAudit:
                    tgtBot.ApplyExternalGoldDelta(-5, $"大手对{tgtLbl}税务稽查-5金币");
                    _audio?.PlayInvalidAction();
                    SetNotice($"大手生效：没收{tgtLbl} 5 金币！");
                    break;
                case AvAMatchManager.IntervLightning:
                    string hitName = _engine.ApplyInterventionLightning(tgt, 0.18f, 3.0f);
                    tgtBot.AppendRefereeEvent($"大手雷罚劈中{hitName}(18%真伤+眩晕3秒)");
                    TriggerCameraShake(0.28f, 0.30f);
                    _audio?.PlayPlayerHpLoss(12);
                    SetNotice($"大手雷罚：一道闪电劈中{tgtLbl}核心【{hitName}】并眩晕 3 秒！");
                    break;
                case AvAMatchManager.IntervFrostWave:
                    int fc = _engine.ApplyInterventionFrostWave(tgt, 4.0f, 1.6f);
                    tgtBot.AppendRefereeEvent("大手释放场地寒潮冻结全员");
                    _audio?.PlayRoundDefeat();
                    SetNotice($"场地寒潮：{tgtLbl} {fc} 名单位被冻结减速！");
                    break;
            }
            RefreshAvAHudOnly();
        }

        private void HandleAvACheckpointKeep()
        {
            _avaWaitingModal = false;
            _round++;
            EnterPrepPhase(false);
            SetNotice("维持原冠军注单，进入下一阶段 8 回合！");
            RefreshHud();
        }

        private void HandleAvACheckpointAdd(int addStake)
        {
            float odds;
            if (IsEightPlayerLobby && _lobby != null)
            {
                float[] allOdds = _lobby.ComputeEightSeatChampionOdds();
                int cs = Mathf.Clamp(_avaMatch.ChampionSide, 0, 7);
                odds = allOdds[cs] > 0f ? allOdds[cs] : 2.0f;
            }
            else
            {
                _avaMatch.UpdateLiveOdds(_avaBlueBot, _avaRedBot);
                odds = _avaMatch.ChampionSide == 0 ? _avaMatch.LiveBlueChampOdds : _avaMatch.LiveRedChampOdds;
            }
            if (_avaMatch.AddChampionStake(addStake, odds))
            {
                _audio?.PlayGoldBurst(addStake);
                SetNotice($"已加注 {addStake} 筹码！当前冠军注预计可得 {_avaMatch.ChampionExpectedPayout}");
            }
            _avaWaitingModal = false;
            _round++;
            EnterPrepPhase(false);
            RefreshHud();
        }

        private void HandleAvACheckpointSwitch(int newSide, int newStake)
        {
            _avaMatch.UpdateLiveOdds(_avaBlueBot, _avaRedBot);
            float odds = newSide == 0 ? _avaMatch.LiveBlueChampOdds : _avaMatch.LiveRedChampOdds;
            if (_avaMatch.SwitchChampionBet(newSide, newStake, odds))
            {
                _audio?.PlayShopSell(newStake);
                SetNotice($"反手改押 {GetAvASideName(newSide)} {newStake} 筹码（原注已退 80%）！");
            }
            _avaWaitingModal = false;
            _round++;
            EnterPrepPhase(false);
            RefreshHud();
        }

        public void SetPvAMode(bool enabled)
        {
            _pvaConfig.PvAMode = enabled;
            _pvaConfig.SaveToPrefs();
            if (_hud != null) _hud.ApplyPvAConfigSnapshot(_pvaConfig);
        }

        public void SavePvAConfig(PvAConfig updated)
        {
            if (updated == null) return;
            _pvaConfig.CopyFrom(updated);
            _pvaConfig.SaveToPrefs();
            _avaBlueBot?.SetSideDisplayName(_pvaConfig.GetAvASideDisplayName(0));
            _avaRedBot?.SetSideDisplayName(_pvaConfig.GetAvASideDisplayName(1));
            if (_hud != null) _hud.ApplyPvAConfigSnapshot(_pvaConfig);
        }

        private string BuildPlayerVisibleSnapshot()
        {
            var sb = new System.Text.StringBuilder(256);
            sb.Append('{');
            sb.Append("\"hp\":").Append(_playerHp);
            sb.Append(",\"level\":").Append(_level);
            sb.Append(",\"gold\":").Append(_gold);
            sb.Append(",\"traits\":[");
            var traits = GetCurrentTraitStatuses();
            int added = 0;
            for (int i = 0; i < traits.Count && added < 4; i++)
            {
                if (traits[i].ActiveTierIndex < 0) continue;
                if (added > 0) sb.Append(',');
                sb.Append(MiniJson.Escape($"{traits[i].Count}{traits[i].Def.Name}({traits[i].Stacks}层)"));
                added++;
            }
            sb.Append("],\"board\":[");
            bool first = true;
            for (int i = 0; i < _ownedUnits.Count; i++)
            {
                var u = _ownedUnits[i];
                if (u.IsBench || u.Def == null) continue;
                if (!first) sb.Append(',');
                first = false;
                sb.Append(MiniJson.Escape($"{u.Star}★{u.Def.name}"));
            }
            sb.Append("]}");
            return sb.ToString();
        }

        // Verification & debug helpers
        public void DebugGrantGold(int amount) { _gold = Mathf.Max(0, _gold + amount); RefreshHud(); }
        public void DebugAddStacks(string traitName, int amount) { AddTraitStacks(traitName, amount); RefreshHud(); }
        public int DebugGetStacks(string traitName) => GetTraitStacks(traitName);
        public bool DebugIsNextRefreshFree() => _nextRefreshFree;
        public int DebugGetEffectiveCost(int unitId) => _byId.TryGetValue(unitId, out var d) ? GetEffectiveShopCost(d) : -1;
        public int DebugGetGold() => _gold;
        public void DebugSetShopSlotUnit(int slotIndex, int unitId)
        {
            if (slotIndex < 0 || slotIndex >= _shopSlots.Length || !_byId.TryGetValue(unitId, out var d)) return;
            _shopSlots[slotIndex].Unit = d;
            _shopSlots[slotIndex].Purchased = false;
            RefreshHud();
        }
        public void DebugSpawnOwned(int unitId, bool isBench, int benchSlot, float x = 5.5f, float y = 4.5f, int star = 1)
        {
            var u = SpawnOwnedUnit(unitId, isBench, benchSlot, x, y);
            if (u != null && star > 1) { u.Star = star; u.Actor.SetStar(star); }
            RefreshHud();
        }
        public void DebugSpawnEnemy(int unitId, int star, float x, float y) => SpawnEnemyAt(unitId, star, x, y);
        public void DebugClearBoardAndEnemies() { ClearAllActors(); RefreshHud(); }
        public void DebugOpenTraitTooltip(string traitName)
        {
            var list = GetCurrentTraitStatuses();
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Def.Name == traitName) { _hud.ShowTraitTooltipExternal(list[i]); return; }
            }
        }
        public int DebugRosterCount => _byId.Count;
        public int DebugOwnedCount => _ownedUnits.Count;
        public bool DebugVerifyUnitLoaded(int unitId, out string info)
        {
            info = "";
            if (!_byId.TryGetValue(unitId, out var d)) { info = "missing in _byId"; return false; }
            var av = Resources.Load<Texture2D>(d.avatarResource);
            var sk = Resources.Load<TextAsset>(d.skelResource);
            var at = Resources.Load<TextAsset>(d.atlasResource);
            info = $"{d.name} av={(av != null)} skel={(sk != null)} atlas={(at != null)}";
            return av != null && sk != null && at != null;
        }
        public void DebugSetLevel(int lvl) { _level = Mathf.Clamp(lvl, 1, MaxLevel); _xp = 0; RefreshHud(); }
        public void DebugSetRound(int r)
        {
            _round = Mathf.Clamp(r, 1, MaxRounds);
            if (ArenaStageDirector.Instance != null) ArenaStageDirector.Instance.SetArenaState(_isCombatPhase, IsBossRound(_round), false);
            RefreshHud();
        }
        public int DebugGetShopSlotCost(int slotIndex) => (slotIndex >= 0 && slotIndex < _shopSlots.Length && _shopSlots[slotIndex].Unit != null) ? _shopSlots[slotIndex].Unit.cost : -1;
    }
}
