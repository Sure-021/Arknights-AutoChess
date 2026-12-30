using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace ArknightsAutoChess
{
    public sealed class PvABotController
    {
        public sealed class BotOwnedUnit
        {
            public int Uid;
            public UnityUnitDef Def;
            public int Star = 1;
            public bool IsBench = true;
            public int Col = 10; // right half: 8..15
            public int Row = 4;  // 0..9
            public SpineUnitActor Actor;
            public float HomeX => Col + 0.5f;
            public float HomeY => Row + 0.5f;
        }

        public sealed class BotShopSlot
        {
            public UnityUnitDef Def;
            public bool Purchased;
        }

        public sealed class BotShopCardSnapshot
        {
            public UnityUnitDef Def;
            public int EffectiveCost;
            public bool Purchased;
        }

        public sealed class BotUnitSnapshot
        {
            public int Uid;
            public UnityUnitDef Def;
            public int Star;
            public bool IsBench;
            public int Col;
            public int Row;
        }

        public sealed class BotReplayStep
        {
            public int StepIndex;
            public string OpType;
            public string ActionText;
            public int HighlightShopSlot = -1;
            public int Gold;
            public int Level;
            public int Xp;
            public int DeployedPop;
            public bool FreeRefresh;
            public BotShopCardSnapshot[] Shop = new BotShopCardSnapshot[5];
            public List<BotUnitSnapshot> Board = new List<BotUnitSnapshot>();
            public List<BotUnitSnapshot> Bench = new List<BotUnitSnapshot>();
        }

        private const int MaxLevel = 10;
        private const int MaxBench = 9;
        private const int RefreshCost = 2;
        private const int XpBuyCost = 4;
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
        };
        private static readonly int[] ReunionPoolIds = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };
        private static readonly int[] UrsusLowCostIds = { 52, 53, 54, 55 };

        private readonly MonoBehaviour _host;
        private readonly Dictionary<int, UnityUnitDef> _byId;
        private readonly List<UnityUnitDef>[] _byCost;
        private readonly Transform _unitsRoot;
        private readonly VfxManager _vfx;
        private readonly ArenaAudioManager _audio;
        private int _teamIndex; // 0 = Blue Left (0..7), 1 = Red Right (8..15)
        private string _sideName;
        private readonly int _personaOverride; // -1 = use cfg.PersonaIndex
        private SharedCardPool _sharedPool;
        private bool _singleStepApiMode;
        private string _preferredFaction = "";
        private bool _render3DActors = true;

        public int SeatIndex { get; set; } = -1;
        public Color SeatColor { get; set; } = Color.white;
        public int TeamIndex => _teamIndex;
        public string SideName => _sideName;
        public void SetSideDisplayName(string name)
        {
            if (!string.IsNullOrWhiteSpace(name)) _sideName = name.Trim();
        }
        public string PreferredFaction => _preferredFaction;
        public bool IsLeftTeam => _teamIndex == 0;
        public bool IsEliminated => Hp <= 0;
        public int EffectivePersona(PvAConfig cfg) => _personaOverride >= 0 ? _personaOverride : (cfg != null ? cfg.PersonaIndex : 0);

        public void ConfigureLobbySeat(int seatIndex, string name, Color color, string preferredFaction, SharedCardPool pool, bool singleStepApi, bool render3D)
        {
            SeatIndex = seatIndex;
            _sideName = string.IsNullOrEmpty(name) ? _sideName : name;
            SeatColor = color;
            _preferredFaction = preferredFaction ?? "";
            _sharedPool = pool;
            _singleStepApiMode = singleStepApi;
            _render3DActors = render3D;
        }

        public void SetStageSideAndVisibility(int teamIndex, bool render3D)
        {
            int nextTeam = teamIndex == 0 ? 0 : 1;
            bool sideChanged = _teamIndex != nextTeam;
            _teamIndex = nextTeam;
            _render3DActors = render3D;

            if (sideChanged)
            {
                for (int i = 0; i < _ownedUnits.Count; i++)
                {
                    var u = _ownedUnits[i];
                    if (u.IsBench) continue;
                    if ((_teamIndex == 0 && u.Col > 7) || (_teamIndex == 1 && u.Col < 8))
                    {
                        u.Col = Mathf.Clamp(15 - u.Col, _teamIndex == 0 ? 0 : 8, _teamIndex == 0 ? 7 : 15);
                    }
                    DestroyUnitActor(u);
                }
            }

            if (!render3D) ClearAllActors();
            else RestoreDeployedActorsVisuals();
        }

        public void ReturnAllCardsToPoolOnElimination()
        {
            if (_sharedPool != null)
            {
                for (int i = 0; i < _ownedUnits.Count; i++)
                {
                    var u = _ownedUnits[i];
                    if (u.Def != null) _sharedPool.ReturnUnitCopies(u.Def.id, u.Star);
                }
                for (int i = 0; i < 5; i++)
                {
                    if (!_shopSlots[i].Purchased && _shopSlots[i].Def != null)
                        _sharedPool.ReturnSingleCopy(_shopSlots[i].Def.id);
                    _shopSlots[i].Def = null;
                    _shopSlots[i].Purchased = true;
                }
            }
            ClearAllActors();
            _ownedUnits.Clear();
        }

        private readonly List<BotOwnedUnit> _ownedUnits = new List<BotOwnedUnit>();
        private readonly BotShopSlot[] _shopSlots = new BotShopSlot[5];
        private readonly Dictionary<string, int> _traitStacks = new Dictionary<string, int>();
        private readonly List<Dictionary<string, object>> _pendingActions = new List<Dictionary<string, object>>();
        private readonly List<string> _pendingRefereeNotes = new List<string>();
        private readonly List<string> _pendingSpectatorMessages = new List<string>();
        private readonly List<BotReplayStep> _roundReplaySteps = new List<BotReplayStep>();
        private int _replayRound;

        private Coroutine _turnCoroutine;
        private int _nextUid = 1;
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
        private string _strategyNote = "稳住前期经济，顺手凑高星主战或阵营羁绊";
        private int _currentRound = 1;
        private PvAConfig _activeConfig;
        private string _lastActionNote = "等待开局";
        private string _lastOutcomeNote = "";

        public int Hp { get; private set; } = 100;
        public int Gold { get; private set; } = 1;
        public int Level { get; private set; } = 1;
        public int Xp { get; private set; }
        public bool IsThinking { get; private set; }
        public bool IsExecutingActions { get; private set; }
        public string CurrentStatusLabel { get; private set; } = "待命";
        public string CurrentTrashTalk { get; private set; } = "";
        public string CurrentMood { get; private set; } = "taunt";
        public string LastActionSummary => _lastActionNote;
        public string StrategyNote => _strategyNote;
        public int TrashTalkSeq { get; private set; }
        public int TotalTradesRun => _totalTradesRun;
        public Dictionary<string, int> TraitStacks => _traitStacks;
        public IReadOnlyList<BotOwnedUnit> OwnedUnits => _ownedUnits;
        public BotShopSlot[] ShopSlots => _shopSlots;
        public int ReplayRound => _replayRound;
        public IReadOnlyList<BotReplayStep> RoundReplaySteps => _roundReplaySteps;
        public int CurrentRound => _currentRound;
        public int CurrentXpToNext => Level >= MaxLevel ? 0 : XpToNext[Mathf.Clamp(Level, 1, XpToNext.Length - 1)];
        public bool NextRefreshFree => _nextRefreshFree;
        public int GetDisplayShopCost(UnityUnitDef def) => GetEffectiveShopCost(def);

        public Action OnBoardVisualsChanged;
        public Action<string, string, string> OnTrashTalkUpdated;

        public int DeployedPop
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < _ownedUnits.Count; i++)
                    if (!_ownedUnits[i].IsBench) sum += Mathf.Max(1, _ownedUnits[i].Def.pop);
                return sum;
            }
        }

        public int BenchCount
        {
            get
            {
                int cnt = 0;
                for (int i = 0; i < _ownedUnits.Count; i++)
                    if (_ownedUnits[i].IsBench) cnt++;
                return cnt;
            }
        }

        public PvABotController(
            MonoBehaviour host,
            Dictionary<int, UnityUnitDef> byId,
            List<UnityUnitDef>[] byCost,
            Transform unitsRoot,
            VfxManager vfx,
            ArenaAudioManager audio,
            int teamIndex = 1,
            int personaOverride = -1)
        {
            _host = host;
            _byId = byId;
            _byCost = byCost;
            _unitsRoot = unitsRoot;
            _vfx = vfx;
            _audio = audio;
            _teamIndex = teamIndex == 0 ? 0 : 1;
            _sideName = _teamIndex == 0 ? "蓝方AI" : "红方AI";
            _personaOverride = personaOverride;
            for (int i = 0; i < 5; i++) _shopSlots[i] = new BotShopSlot();
        }

        private static int GetMergeCopyCount(int unitId) => unitId == 65 ? 2 : 3;

        private static bool UnitHasClass(UnityUnitDef def, string cls)
        {
            if (def?.classes == null) return false;
            for (int i = 0; i < def.classes.Length; i++)
                if (def.classes[i] == cls) return true;
            return false;
        }

        public void ResetForNewMatch()
        {
            CancelTurnCoroutine();
            ClearAllActors();
            _ownedUnits.Clear();
            _traitStacks.Clear();
            _pendingActions.Clear();
            _pendingRefereeNotes.Clear();
            _pendingSpectatorMessages.Clear();
            _roundReplaySteps.Clear();
            _replayRound = 1;
            _currentRound = 1;
            _nextUid = 1;
            Hp = 100;
            Gold = 1;
            Level = 1;
            Xp = 0;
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
            _strategyNote = "稳住前期经济，顺手凑高星羁绊";
            _lastActionNote = "商店刷新中";
            _lastOutcomeNote = "开局第 1 回合";
            IsThinking = false;
            IsExecutingActions = false;
            CurrentStatusLabel = "待命";
            CurrentTrashTalk = "";
            RollShopSlots();
            BeginRoundReplayLog(1);
        }

        private BotReplayStep CaptureReplaySnapshot(int stepIdx, string opType, string actionText, int highlightSlot)
        {
            var snap = new BotReplayStep
            {
                StepIndex = stepIdx,
                OpType = opType ?? "op",
                ActionText = actionText ?? "",
                HighlightShopSlot = highlightSlot,
                Gold = Gold,
                Level = Level,
                Xp = Xp,
                DeployedPop = DeployedPop,
                FreeRefresh = _nextRefreshFree
            };
            for (int i = 0; i < 5; i++)
            {
                var sl = _shopSlots[i];
                snap.Shop[i] = new BotShopCardSnapshot
                {
                    Def = sl != null ? sl.Def : null,
                    EffectiveCost = sl != null && sl.Def != null ? GetEffectiveShopCost(sl.Def) : 0,
                    Purchased = sl == null || sl.Purchased
                };
            }
            for (int i = 0; i < _ownedUnits.Count; i++)
            {
                var u = _ownedUnits[i];
                if (u == null || u.Def == null) continue;
                var us = new BotUnitSnapshot
                {
                    Uid = u.Uid,
                    Def = u.Def,
                    Star = u.Star,
                    IsBench = u.IsBench,
                    Col = u.Col,
                    Row = u.Row
                };
                if (u.IsBench) snap.Bench.Add(us);
                else snap.Board.Add(us);
            }
            return snap;
        }

        private void BeginRoundReplayLog(int round)
        {
            _replayRound = round;
            _roundReplaySteps.Clear();
            _roundReplaySteps.Add(CaptureReplaySnapshot(0, "initial", "本回合初始商店（点击「操作演示」逐步查看 AI 决策）", -1));
        }

        private void RecordReplayStep(string opType, string actionText, int highlightShopSlot = -1)
        {
            if (string.IsNullOrEmpty(actionText)) return;
            if (_roundReplaySteps.Count == 0 || _replayRound != _currentRound)
                BeginRoundReplayLog(_currentRound);
            _roundReplaySteps.Add(CaptureReplaySnapshot(_roundReplaySteps.Count, opType, actionText, highlightShopSlot));
        }

        public void ClearAllActors()
        {
            for (int i = 0; i < _ownedUnits.Count; i++)
            {
                if (_ownedUnits[i].Actor != null)
                {
                    UnityEngine.Object.Destroy(_ownedUnits[i].Actor.gameObject);
                    _ownedUnits[i].Actor = null;
                }
            }
        }

        public void CancelTurnCoroutine()
        {
            if (_turnCoroutine != null && _host != null)
            {
                _host.StopCoroutine(_turnCoroutine);
            }
            _turnCoroutine = null;
            IsThinking = false;
            IsExecutingActions = false;
        }

        public void SetCombatPhaseStatus()
        {
            CurrentStatusLabel = "交战中";
            OnBoardVisualsChanged?.Invoke();
        }

        public void RestoreDeployedActorsVisuals()
        {
            for (int i = 0; i < _ownedUnits.Count; i++)
            {
                var u = _ownedUnits[i];
                if (u.IsBench)
                {
                    if (u.Actor != null)
                    {
                        UnityEngine.Object.Destroy(u.Actor.gameObject);
                        u.Actor = null;
                    }
                    continue;
                }
                EnsureDeployedActor(u);
                if (u.Actor != null)
                {
                    u.Actor.SetStar(u.Star);
                    u.Actor.ArenaX = u.HomeX;
                    u.Actor.ArenaY = u.HomeY;
                    u.Actor.SetBenchMode(false, -1, ArknightsArenaBuilder.ArenaToWorld(u.HomeX, u.HomeY));
                    u.Actor.ResetForPrep(u.HomeX, u.HomeY);
                }
            }
        }

        private void EnsureDeployedActor(BotOwnedUnit u)
        {
            if (!_render3DActors || u == null || u.IsBench || _unitsRoot == null) return;
            if (u.Actor != null) return;
            var go = new GameObject($"AI_{(_teamIndex == 0 ? "B" : "R")}_{u.Def.name}_{u.Uid}");
            go.transform.SetParent(_unitsRoot, false);
            var actor = go.AddComponent<SpineUnitActor>();
            actor.Initialize(u.Def, IsLeftTeam, u.HomeX, u.HomeY);
            actor.SetStar(u.Star);
            u.Actor = actor;
        }

        private void DestroyUnitActor(BotOwnedUnit u)
        {
            if (u != null && u.Actor != null)
            {
                UnityEngine.Object.Destroy(u.Actor.gameObject);
                u.Actor = null;
            }
        }

        public void PrepareForLobbyPrepPhase(int round, string lastOutcomeNote)
        {
            CancelTurnCoroutine();
            _currentRound = round;
            _lastOutcomeNote = lastOutcomeNote ?? "";
            _boughtThisRound = 0;
            _soldThisRound = 0;
            if (_render3DActors) RestoreDeployedActorsVisuals();
            if (round > 1) TriggerPrepEnterTraits();
            RollShopSlots();
            BeginRoundReplayLog(round);
            if (round == 1)
            {
                CurrentStatusLabel = "就绪";
                _lastActionNote = "初始商店就位";
            }
        }

        public IEnumerator RunSinglePrepTurnCoroutine(int round, PvAConfig cfg, string opponentVisibleJson, bool allowLiveApi)
        {
            _currentRound = round;
            _activeConfig = cfg != null ? cfg.Clone() : new PvAConfig { UseOfflineBot = true };
            if (!allowLiveApi || !_activeConfig.IsUsingLiveApi())
            {
                RunHeuristicTurnImmediate(round, _activeConfig, _lastOutcomeNote);
                yield break;
            }

            IsThinking = true;
            CurrentStatusLabel = "思考中...";
            OnBoardVisualsChanged?.Invoke();

            string sysPrompt = BuildSystemPrompt(_activeConfig);
            string usrPrompt = BuildStateSnapshotJson(round, opponentVisibleJson, 0);
            bool ok = false;
            string content = "";
            string err = "";
            yield return PvAAiClient.RequestChatCompletion(_activeConfig, sysPrompt, usrPrompt, 0.74f, 480, (s, c, e) =>
            {
                ok = s;
                content = c;
                err = e;
            });

            IsThinking = false;
            if (!ok)
            {
                Debug.LogWarning($"[LobbyBot {_sideName}] API fallback R{round}: {err}");
                CurrentStatusLabel = "本地托管";
                RunHeuristicTurnImmediate(round, _activeConfig, _lastOutcomeNote);
                yield break;
            }

            var obj = MiniJson.ExtractJsonObject(content);
            if (obj == null)
            {
                CurrentStatusLabel = "本地托管";
                RunHeuristicTurnImmediate(round, _activeConfig, _lastOutcomeNote);
                yield break;
            }
            _pendingRefereeNotes.Clear();
            _pendingSpectatorMessages.Clear();

            string newNote = MiniJson.GetString(obj, "strategy_note", "");
            if (!string.IsNullOrWhiteSpace(newNote))
                _strategyNote = newNote.Length > 40 ? newNote.Substring(0, 40) : newNote;

            string mood = SanitizeMood(MiniJson.GetString(obj, "mood", "taunt"));
            string talk = MiniJson.GetString(obj, "trash_talk", "").Trim();
            if (!string.IsNullOrWhiteSpace(talk))
            {
                if (talk.Length > 80) talk = talk.Substring(0, 80);
                EmitTrashTalk(talk, mood, _lastActionNote);
            }

            _pendingActions.Clear();
            if (obj.TryGetValue("actions", out object actsObj) && actsObj is List<object> acts)
            {
                for (int i = 0; i < acts.Count && i < 12; i++)
                    if (acts[i] is Dictionary<string, object> d) _pendingActions.Add(d);
            }
            while (_pendingActions.Count > 0)
            {
                var act = _pendingActions[0];
                _pendingActions.RemoveAt(0);
                string res = ExecuteSingleAction(act);
                if (!string.IsNullOrEmpty(res)) _lastActionNote = res;
            }
            EnsureBoardNotEmptyOrUnderPop();
            CurrentStatusLabel = "已就绪";
            OnBoardVisualsChanged?.Invoke();
        }

        // ==================== Prep Turn Lifecycle ====================
        public void BeginPrepPhase(int round, PvAConfig cfg, string playerVisibleJson, string lastOutcomeNote)
        {
            CancelTurnCoroutine();
            _currentRound = round;
            _activeConfig = cfg != null ? cfg.Clone() : new PvAConfig { UseOfflineBot = true };
            _lastOutcomeNote = lastOutcomeNote ?? "";
            _boughtThisRound = 0;
            _soldThisRound = 0;

            RestoreDeployedActorsVisuals();
            if (round > 1)
            {
                TriggerPrepEnterTraits();
            }
            RollShopSlots();
            BeginRoundReplayLog(round);

            if (round == 1 && !_activeConfig.IsUsingLiveApi())
            {
                EmitTrashTalk(GetOpeningTrashTalk(EffectivePersona(_activeConfig)), "taunt", "开局就位");
            }

            if (_host != null && _host.isActiveAndEnabled)
            {
                _turnCoroutine = _host.StartCoroutine(RunPrepTurnCoroutine(round, _activeConfig, playerVisibleJson));
            }
            else
            {
                RunHeuristicTurnImmediate(round, _activeConfig, _lastOutcomeNote);
            }
        }

        private IEnumerator RunPrepTurnCoroutine(int round, PvAConfig cfg, string playerVisibleJson)
        {
            if (!cfg.IsUsingLiveApi())
            {
                CurrentStatusLabel = "本地思考";
                IsThinking = true;
                OnBoardVisualsChanged?.Invoke();
                yield return new WaitForSeconds(0.35f);
                IsThinking = false;
                IsExecutingActions = true;
                CurrentStatusLabel = "操作中";
                OnBoardVisualsChanged?.Invoke();

                var ops = BuildHeuristicActionList();
                string summary = "";
                for (int i = 0; i < ops.Count; i++)
                {
                    summary = ExecuteSingleAction(ops[i]);
                    if (!string.IsNullOrEmpty(summary))
                    {
                        _lastActionNote = summary;
                        OnBoardVisualsChanged?.Invoke();
                        yield return new WaitForSeconds(0.24f);
                    }
                }
                EnsureBoardNotEmptyOrUnderPop();
                EmitHeuristicBanter(round, EffectivePersona(cfg));
                IsExecutingActions = false;
                CurrentStatusLabel = "已就绪";
                _turnCoroutine = null;
                OnBoardVisualsChanged?.Invoke();
                yield break;
            }

            // Live LLM multi-step decision loop (max 3 round-trips, or 1 in singleStepApiMode)
            int maxSteps = _singleStepApiMode ? 1 : 3;
            string sysPrompt = BuildSystemPrompt(cfg);
            for (int step = 0; step < maxSteps; step++)
            {
                IsThinking = true;
                IsExecutingActions = false;
                CurrentStatusLabel = step == 0 ? "思考中..." : "追搜决策...";
                OnBoardVisualsChanged?.Invoke();

                string usrPrompt = BuildStateSnapshotJson(round, playerVisibleJson, step);
                bool ok = false;
                string content = "";
                string err = "";

                yield return PvAAiClient.RequestChatCompletion(cfg, sysPrompt, usrPrompt, 0.72f, 700, (s, c, e) =>
                {
                    ok = s;
                    content = c;
                    err = e;
                });

                IsThinking = false;

                if (!ok)
                {
                    Debug.LogWarning($"[PvABot] API fallback on round {round} step {step}: {err}");
                    CurrentStatusLabel = "保底托管";
                    _lastActionNote = "接口超时，切本地托管";
                    RunHeuristicTurnImmediate(round, cfg, _lastOutcomeNote);
                    EmitTrashTalk(GetFallbackTrashTalk(EffectivePersona(cfg)), "focused", "保底托管完成");
                    _turnCoroutine = null;
                    OnBoardVisualsChanged?.Invoke();
                    yield break;
                }

                var obj = MiniJson.ExtractJsonObject(content);
                if (obj == null)
                {
                    Debug.LogWarning($"[PvABot] Invalid JSON on round {round} step {step}, falling back.");
                    CurrentStatusLabel = "保底托管";
                    RunHeuristicTurnImmediate(round, cfg, _lastOutcomeNote);
                    _turnCoroutine = null;
                    OnBoardVisualsChanged?.Invoke();
                    yield break;
                }
                _pendingRefereeNotes.Clear();
                _pendingSpectatorMessages.Clear();

                string newNote = MiniJson.GetString(obj, "strategy_note", "");
                if (!string.IsNullOrWhiteSpace(newNote))
                {
                    _strategyNote = newNote.Length > 40 ? newNote.Substring(0, 40) : newNote;
                }
                string mood = SanitizeMood(MiniJson.GetString(obj, "mood", "taunt"));
                string talk = MiniJson.GetString(obj, "trash_talk", "").Trim();
                if (!string.IsNullOrWhiteSpace(talk))
                {
                    if (talk.Length > 90) talk = talk.Substring(0, 90);
                    EmitTrashTalk(talk, mood, _lastActionNote);
                }

                _pendingActions.Clear();
                if (obj.TryGetValue("actions", out object actsObj) && actsObj is List<object> acts)
                {
                    for (int i = 0; i < acts.Count && i < 16; i++)
                    {
                        if (acts[i] is Dictionary<string, object> d)
                            _pendingActions.Add(d);
                    }
                }

                IsExecutingActions = true;
                CurrentStatusLabel = "操作中";
                OnBoardVisualsChanged?.Invoke();

                bool didRefresh = false;
                while (_pendingActions.Count > 0)
                {
                    var act = _pendingActions[0];
                    _pendingActions.RemoveAt(0);
                    string op = MiniJson.GetString(act, "op", "").ToLowerInvariant();
                    string res = ExecuteSingleAction(act);
                    if (op == "refresh" && !string.IsNullOrEmpty(res)) didRefresh = true;
                    if (!string.IsNullOrEmpty(res))
                    {
                        _lastActionNote = res;
                        OnBoardVisualsChanged?.Invoke();
                        yield return new WaitForSeconds(0.26f);
                    }
                }

                IsExecutingActions = false;
                bool wantContinue = MiniJson.GetBool(obj, "continue_turn", false);
                if (!wantContinue || (!didRefresh && Gold < RefreshCost))
                {
                    break;
                }
            }

            EnsureBoardNotEmptyOrUnderPop();
            CurrentStatusLabel = "已就绪";
            _turnCoroutine = null;
            OnBoardVisualsChanged?.Invoke();
        }

        public void ForceFinalizePrepImmediately()
        {
            if (_turnCoroutine != null && _host != null)
            {
                _host.StopCoroutine(_turnCoroutine);
                _turnCoroutine = null;
            }
            bool wasMidTurn = IsThinking || IsExecutingActions || _pendingActions.Count > 0;
            IsThinking = false;
            IsExecutingActions = false;

            while (_pendingActions.Count > 0)
            {
                var act = _pendingActions[0];
                _pendingActions.RemoveAt(0);
                string res = ExecuteSingleAction(act);
                if (!string.IsNullOrEmpty(res)) _lastActionNote = res;
            }

            if (wasMidTurn && DeployedPop == 0)
            {
                RunHeuristicTurnImmediate(_currentRound, _activeConfig ?? new PvAConfig { UseOfflineBot = true }, _lastOutcomeNote);
            }
            EnsureBoardNotEmptyOrUnderPop();
            CurrentStatusLabel = "已就绪";
            OnBoardVisualsChanged?.Invoke();
        }

        public void RunHeuristicTurnImmediate(int round, PvAConfig cfg, string lastOutcomeNote)
        {
            _currentRound = round;
            _lastOutcomeNote = lastOutcomeNote ?? "";
            var ops = BuildHeuristicActionList();
            for (int i = 0; i < ops.Count; i++)
            {
                string res = ExecuteSingleAction(ops[i]);
                if (!string.IsNullOrEmpty(res)) _lastActionNote = res;
            }
            EnsureBoardNotEmptyOrUnderPop();
            EmitHeuristicBanter(round, EffectivePersona(cfg));
            CurrentStatusLabel = "已就绪";
            OnBoardVisualsChanged?.Invoke();
        }

        private List<Dictionary<string, object>> BuildHeuristicActionList()
        {
            var ops = new List<Dictionary<string, object>>();

            // Buy XP if affordable and under curve
            int targetLvl = Mathf.Clamp((_currentRound + 2) / 3 + 1, 2, MaxLevel);
            if (Level < targetLvl && Gold >= XpBuyCost + 2 && Level < MaxLevel)
            {
                ops.Add(new Dictionary<string, object> { ["op"] = "buy_xp" });
            }

            // Prefer pairs / matching dominant faction in shop
            string domFaction = GetDominantFaction();
            int simGold = Gold;
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < 5; i++)
                {
                    var slot = _shopSlots[i];
                    if (slot.Purchased || slot.Def == null) continue;
                    int cost = GetEffectiveShopCost(slot.Def);
                    if (cost > simGold) continue;

                    bool isPair = HasOwnedUnitId(slot.Def.id);
                    bool matchesFaction = !string.IsNullOrEmpty(domFaction) && UnitHasFaction(slot.Def, domFaction);
                    bool needUnit = _ownedUnits.Count < Level + 1 || DeployedPop < Level;

                    if ((pass == 0 && (isPair || matchesFaction)) || (pass == 1 && (needUnit || (simGold >= 12 && slot.Def.cost >= 3))))
                    {
                        ops.Add(new Dictionary<string, object> { ["op"] = "buy", ["slot"] = i });
                        simGold -= cost;
                    }
                }
            }

            // Refresh once if rich and didn't hit much
            if (simGold >= 22 && _nextRefreshFree)
            {
                ops.Add(new Dictionary<string, object> { ["op"] = "refresh" });
            }
            else if (_nextRefreshFree && _ownedUnits.Count < Level)
            {
                ops.Add(new Dictionary<string, object> { ["op"] = "refresh" });
            }

            return ops;
        }

        private string GetDominantFaction()
        {
            var counts = new Dictionary<string, int>();
            for (int i = 0; i < _ownedUnits.Count; i++)
            {
                var d = _ownedUnits[i].Def;
                if (d?.factions == null) continue;
                foreach (var f in d.factions)
                {
                    if (string.IsNullOrEmpty(f)) continue;
                    counts.TryGetValue(f, out int c);
                    counts[f] = c + 1;
                }
            }
            string best = "";
            int bestC = 0;
            foreach (var kv in counts)
                if (kv.Value > bestC) { bestC = kv.Value; best = kv.Key; }
            return best;
        }

        private bool HasOwnedUnitId(int id)
        {
            for (int i = 0; i < _ownedUnits.Count; i++)
                if (_ownedUnits[i].Def != null && _ownedUnits[i].Def.id == id) return true;
            return false;
        }

        private static bool UnitHasFaction(UnityUnitDef d, string f)
        {
            if (d?.factions == null) return false;
            for (int i = 0; i < d.factions.Length; i++)
                if (d.factions[i] == f) return true;
            return false;
        }

        private void EnsureBoardNotEmptyOrUnderPop()
        {
            // Auto-deploy strongest bench units if population slots remain
            while (DeployedPop < Level)
            {
                BotOwnedUnit best = null;
                float bestScore = -1f;
                for (int i = 0; i < _ownedUnits.Count; i++)
                {
                    var u = _ownedUnits[i];
                    if (!u.IsBench) continue;
                    int pop = Mathf.Max(1, u.Def.pop);
                    if (DeployedPop + pop > Level) continue;
                    float score = u.Star * 100f + u.Def.cost * 18f;
                    if (score > bestScore) { bestScore = score; best = u; }
                }
                if (best == null) break;
                bool ranged = best.Def.range > 1.8f || best.Def.immovable;
                var tile = FindFreeRightTile(ranged);
                best.IsBench = false;
                best.Col = tile.col;
                best.Row = tile.row;
                EnsureDeployedActor(best);
                if (best.Actor != null)
                {
                    best.Actor.SetStar(best.Star);
                    best.Actor.ArenaX = best.HomeX;
                    best.Actor.ArenaY = best.HomeY;
                    best.Actor.SetBenchMode(false, -1, ArknightsArenaBuilder.ArenaToWorld(best.HomeX, best.HomeY));
                }
                _lastActionNote = $"部署 {best.Def.name}";
                RecordReplayStep("deploy", _lastActionNote, -1);
            }

            // If still 0 units deployed and shop has something affordable, buy & deploy one
            if (DeployedPop == 0)
            {
                for (int i = 0; i < 5; i++)
                {
                    if (!_shopSlots[i].Purchased && _shopSlots[i].Def != null && GetEffectiveShopCost(_shopSlots[i].Def) <= Gold)
                    {
                        string br = TryBuyShopSlot(i);
                        if (!string.IsNullOrEmpty(br))
                        {
                            _lastActionNote = br;
                            RecordReplayStep("buy", br, i);
                        }
                        break;
                    }
                }
                if (DeployedPop == 0 && BenchCount > 0)
                {
                    var first = _ownedUnits[0];
                    if (Mathf.Max(1, first.Def.pop) <= Level)
                    {
                        var tile = FindFreeRightTile(first.Def.range > 1.8f || first.Def.immovable);
                        string dr = TryDeployUnit(first.Uid, tile.col, tile.row);
                        if (!string.IsNullOrEmpty(dr))
                        {
                            _lastActionNote = dr;
                            RecordReplayStep("deploy", dr, -1);
                        }
                    }
                }
            }
        }

        // ==================== Symmetric Action Execution ====================
        private string ExecuteSingleAction(Dictionary<string, object> act)
        {
            if (act == null) return "";
            string op = MiniJson.GetString(act, "op", "").Trim().ToLowerInvariant();
            string res = "";
            int hlSlot = -1;
            switch (op)
            {
                case "buy":
                    hlSlot = MiniJson.GetInt(act, "slot", -1);
                    res = TryBuyShopSlot(hlSlot);
                    break;
                case "sell":
                    res = TrySellUnit(MiniJson.GetInt(act, "uid", -1));
                    break;
                case "refresh":
                    res = TryRefreshShop();
                    break;
                case "buy_xp":
                    res = TryBuyXp();
                    break;
                case "deploy":
                    res = TryDeployUnit(MiniJson.GetInt(act, "uid", -1), MiniJson.GetInt(act, "col", 10), MiniJson.GetInt(act, "row", 4));
                    break;
                case "bench":
                    res = TryBenchUnit(MiniJson.GetInt(act, "uid", -1));
                    break;
                case "move":
                    res = TryMoveUnit(MiniJson.GetInt(act, "uid", -1), MiniJson.GetInt(act, "col", 10), MiniJson.GetInt(act, "row", 4));
                    break;
                default:
                    return "";
            }
            if (!string.IsNullOrEmpty(res))
                RecordReplayStep(op, res, op == "buy" ? hlSlot : -1);
            return res;
        }

        public string TryBuyShopSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= 5) return "";
            var slot = _shopSlots[slotIndex];
            if (slot == null || slot.Purchased || slot.Def == null) return "";
            int cost = GetEffectiveShopCost(slot.Def);
            if (Gold < cost) return "";

            bool canMerge = CountOwnedCopies(slot.Def.id, 1) >= GetMergeCopyCount(slot.Def.id) - 1;
            int pop = Mathf.Max(1, slot.Def.pop);
            bool canAutoDeploy = DeployedPop + pop <= Level;
            if (!canMerge && !canAutoDeploy && BenchCount >= MaxBench) return "";

            Gold -= cost;
            slot.Purchased = true;
            var def = slot.Def;

            var u = new BotOwnedUnit
            {
                Uid = _nextUid++,
                Def = def,
                Star = 1,
                IsBench = !canAutoDeploy
            };
            if (canAutoDeploy)
            {
                bool ranged = def.range > 1.8f || def.immovable;
                var tile = FindFreeRightTile(ranged);
                u.Col = tile.col;
                u.Row = tile.row;
            }
            _ownedUnits.Add(u);
            if (!u.IsBench)
            {
                EnsureDeployedActor(u);
                if (u.Actor != null)
                    u.Actor.SetBenchMode(false, -1, ArknightsArenaBuilder.ArenaToWorld(u.HomeX, u.HomeY));
            }
            OnUnitAcquired(def, 1, 0);
            int mergedStar = TryAutoMerge(def.id);
            CheckEconomyMilestones();
            if (mergedStar > 1) return $"购买并合成 {mergedStar}★ {def.name}!";
            return $"购入 {def.name}" + (!u.IsBench ? " 并上阵" : "");
        }

        public string TrySellUnit(int uid)
        {
            BotOwnedUnit unit = FindUnitByUid(uid);
            if (unit == null) return "";
            int refund = GetSellValue(unit);
            int soldId = unit.Def.id;
            int soldStar = unit.Star;
            bool soldIsUrsus = UnitHasFaction(unit.Def, "乌萨斯");
            var soldDef = unit.Def;

            Gold += refund;
            DestroyUnitActor(unit);
            _ownedUnits.Remove(unit);
            _sharedPool?.ReturnUnitCopies(soldId, soldStar);
            _soldThisRound++;
            _totalTradesRun++;
            int s = StrongholdUnitTraitCatalog.ScaleValue(1, soldStar);

            if (soldId == 7) // W
            {
                int count = Mathf.Clamp(soldStar, 1, 3);
                for (int i = 0; i < count; i++)
                    GrantUnitToBench(ReunionPoolIds[UnityEngine.Random.Range(0, ReunionPoolIds.Length)], 0);
            }
            else if (soldId == 52)
            {
                AddTraitStacks("乌萨斯", 2 * s);
            }
            else if (soldId == 54)
            {
                AddStacksToUnitActiveTraits(soldDef, 3 * s);
                _nextRefreshFree = true;
            }

            var snakeDep = FindOwnedUnitById(59, deployedOnly: true);
            if (snakeDep != null && soldIsUrsus)
            {
                Gold += 1;
                AddTraitStacks("灼燃", StrongholdUnitTraitCatalog.ScaleValue(2, snakeDep.Star));
            }
            var foolDep = FindOwnedUnitById(60, deployedOnly: true);
            if (snakeDep != null && foolDep != null)
            {
                AddTraitStacks("乌萨斯", StrongholdUnitTraitCatalog.ScaleValue(2, foolDep.Star));
            }
            CheckEconomyMilestones();
            return $"出售 {soldDef.name} (+{refund}金)";
        }

        public string TryRefreshShop()
        {
            if (!_nextRefreshFree && Gold < RefreshCost) return "";
            if (_nextRefreshFree) _nextRefreshFree = false;
            else Gold -= RefreshCost;
            RollShopSlots();
            return "刷新商店";
        }

        public string TryBuyXp()
        {
            if (Level >= MaxLevel || Gold < XpBuyCost) return "";
            Gold -= XpBuyCost;
            int prevLvl = Level;
            GrantXp(4);
            return Level > prevLvl ? $"升本至 Lv.{Level}!" : "购买经验 +4";
        }

        public string TryDeployUnit(int uid, int col, int row)
        {
            var u = FindUnitByUid(uid);
            if (u == null || !u.IsBench) return "";
            int pop = Mathf.Max(1, u.Def.pop);
            if (DeployedPop + pop > Level) return "";
            var tile = SanitizeAndFindFreeRightTile(col, row, u.Def.range > 1.8f || u.Def.immovable, u.Uid);
            u.IsBench = false;
            u.Col = tile.col;
            u.Row = tile.row;
            EnsureDeployedActor(u);
            if (u.Actor != null)
            {
                u.Actor.SetStar(u.Star);
                u.Actor.ArenaX = u.HomeX;
                u.Actor.ArenaY = u.HomeY;
                u.Actor.SetBenchMode(false, -1, ArknightsArenaBuilder.ArenaToWorld(u.HomeX, u.HomeY));
            }
            return $"上阵 {u.Def.name}";
        }

        public string TryBenchUnit(int uid)
        {
            var u = FindUnitByUid(uid);
            if (u == null || u.IsBench || BenchCount >= MaxBench) return "";
            u.IsBench = true;
            DestroyUnitActor(u);
            return $"撤回 {u.Def.name}";
        }

        public string TryMoveUnit(int uid, int col, int row)
        {
            var u = FindUnitByUid(uid);
            if (u == null || u.IsBench) return "";
            var tile = SanitizeAndFindFreeRightTile(col, row, u.Def.range > 1.8f || u.Def.immovable, u.Uid);
            if (tile.col == u.Col && tile.row == u.Row) return "";
            u.Col = tile.col;
            u.Row = tile.row;
            if (u.Actor != null)
            {
                u.Actor.ArenaX = u.HomeX;
                u.Actor.ArenaY = u.HomeY;
                u.Actor.SetBenchMode(false, -1, ArknightsArenaBuilder.ArenaToWorld(u.HomeX, u.HomeY));
            }
            return $"调整 {u.Def.name} 站位";
        }

        private (int col, int row) SanitizeAndFindFreeRightTile(int reqCol, int reqRow, bool ranged, int ignoreUid = -1)
        {
            int minC = _teamIndex == 0 ? 0 : 8;
            int maxC = _teamIndex == 0 ? 7 : 15;
            int c;
            if (_teamIndex == 0)
                c = reqCol > 7 ? (15 - Mathf.Clamp(reqCol, 8, 15)) : Mathf.Clamp(reqCol, 0, 7);
            else
                c = reqCol < 8 ? (15 - Mathf.Clamp(reqCol, 0, 7)) : Mathf.Clamp(reqCol, 8, 15);
            int r = Mathf.Clamp(reqRow, 0, 9);
            if (!IsRightTileOccupied(c, r, ignoreUid)) return (c, r);

            int bestC = c, bestR = r;
            float bestDist = float.MaxValue;
            for (int tc = minC; tc <= maxC; tc++)
            {
                for (int tr = 0; tr <= 9; tr++)
                {
                    if (IsRightTileOccupied(tc, tr, ignoreUid)) continue;
                    float d = Mathf.Abs(tc - c) + Mathf.Abs(tr - r);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        bestC = tc;
                        bestR = tr;
                    }
                }
            }
            return bestDist < float.MaxValue ? (bestC, bestR) : FindFreeRightTile(ranged);
        }

        private (int col, int row) FindFreeRightTile(bool ranged)
        {
            int[] cols;
            if (_teamIndex == 0)
                cols = ranged ? new[] { 2, 1, 3, 4, 0, 5, 6, 7 } : new[] { 6, 5, 4, 3, 2, 1, 7, 0 };
            else
                cols = ranged ? new[] { 13, 14, 12, 11, 15, 10, 9, 8 } : new[] { 9, 10, 11, 12, 13, 14, 8, 15 };
            int[] rows = { 4, 5, 3, 6, 2, 7, 1, 8, 0, 9 };
            for (int ri = 0; ri < rows.Length; ri++)
                for (int ci = 0; ci < cols.Length; ci++)
                    if (!IsRightTileOccupied(cols[ci], rows[ri], -1))
                        return (cols[ci], rows[ri]);
            return (_teamIndex == 0 ? (ranged ? 2 : 6) : (ranged ? 13 : 9), 4);
        }

        private bool IsRightTileOccupied(int col, int row, int ignoreUid)
        {
            for (int i = 0; i < _ownedUnits.Count; i++)
            {
                var u = _ownedUnits[i];
                if (u.IsBench || u.Uid == ignoreUid) continue;
                if (u.Col == col && u.Row == row) return true;
            }
            return false;
        }

        private void RollShopSlots()
        {
            if (_sharedPool != null)
            {
                for (int i = 0; i < 5; i++)
                {
                    if (!_shopSlots[i].Purchased && _shopSlots[i].Def != null)
                        _sharedPool.ReturnSingleCopy(_shopSlots[i].Def.id);
                }
            }

            int lvlIdx = Mathf.Clamp(Level - 1, 0, ShopOdds.Length - 1);
            int[] odds = ShopOdds[lvlIdx];
            int maxAvailableCost = 1;
            for (int c = 1; c <= 5; c++)
                if (odds[c - 1] > 0 && _byCost[c] != null && _byCost[c].Count > 0) maxAvailableCost = c;

            for (int i = 0; i < 5; i++)
            {
                _shopSlots[i].Purchased = false;
                int chosenCost = 1;
                if (i == 0 && _miracle100Unlocked && _byCost[maxAvailableCost] != null && _byCost[maxAvailableCost].Count > 0)
                {
                    chosenCost = maxAvailableCost;
                }
                else
                {
                    int roll = UnityEngine.Random.Range(0, 100);
                    int acc = 0;
                    for (int c = 0; c < 5; c++)
                    {
                        acc += odds[c];
                        if (roll < acc) { chosenCost = c + 1; break; }
                    }
                }
                if (_sharedPool != null)
                {
                    _shopSlots[i].Def = _sharedPool.DrawRandomByCost(chosenCost, _byCost);
                }
                else
                {
                    while (chosenCost > 1 && (_byCost[chosenCost] == null || _byCost[chosenCost].Count == 0)) chosenCost--;
                    var pool = _byCost[chosenCost];
                    _shopSlots[i].Def = (pool != null && pool.Count > 0) ? pool[UnityEngine.Random.Range(0, pool.Count)] : null;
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

        private int GetSellValue(BotOwnedUnit unit)
        {
            int baseCost = unit.Def.cost;
            int copies = GetMergeCopyCount(unit.Def.id);
            if (unit.Star == 1) return Mathf.Max(1, baseCost);
            if (unit.Star == 2) return Mathf.Max(1, baseCost * copies - (copies > 2 ? 1 : 0));
            return Mathf.Max(1, baseCost * copies * copies - 2);
        }

        private void GrantXp(int amount)
        {
            if (Level >= MaxLevel) return;
            Xp += amount;
            while (Level < MaxLevel && Xp >= XpToNext[Level])
            {
                Xp -= XpToNext[Level];
                Level++;
            }
            if (Level >= MaxLevel) Xp = 0;
        }

        private int CountOwnedCopies(int unitId, int star)
        {
            int cnt = 0;
            for (int i = 0; i < _ownedUnits.Count; i++)
                if (_ownedUnits[i].Def.id == unitId && _ownedUnits[i].Star == star) cnt++;
            return cnt;
        }

        private void GrantUnitToBench(int unitId, int depth)
        {
            if (depth > 2 || !_byId.TryGetValue(unitId, out var def)) return;
            bool canMerge = CountOwnedCopies(unitId, 1) >= GetMergeCopyCount(unitId) - 1;
            if (!canMerge && BenchCount >= MaxBench) return;
            if (_sharedPool != null && !_sharedPool.TryTakeCopy(unitId)) return;
            _ownedUnits.Add(new BotOwnedUnit { Uid = _nextUid++, Def = def, Star = 1, IsBench = true });
            OnUnitAcquired(def, 1, depth + 1);
            TryAutoMerge(unitId);
        }

        private int TryAutoMerge(int unitId)
        {
            int needed = GetMergeCopyCount(unitId);
            int highestStar = 1;
            bool merged = true;
            while (merged)
            {
                merged = false;
                for (int star = 1; star <= 2; star++)
                {
                    var matches = new List<BotOwnedUnit>();
                    for (int i = 0; i < _ownedUnits.Count; i++)
                        if (_ownedUnits[i].Def.id == unitId && _ownedUnits[i].Star == star)
                            matches.Add(_ownedUnits[i]);
                    if (matches.Count >= needed)
                    {
                        BotOwnedUnit keeper = matches[0];
                        for (int k = 1; k < matches.Count; k++)
                            if (!matches[k].IsBench) { keeper = matches[k]; break; }
                        keeper.Star = star + 1;
                        highestStar = Mathf.Max(highestStar, keeper.Star);

                        int consumed = 0;
                        for (int k = 0; k < matches.Count && consumed < needed - 1; k++)
                        {
                            var sacrifice = matches[k];
                            if (sacrifice == keeper) continue;
                            DestroyUnitActor(sacrifice);
                            _ownedUnits.Remove(sacrifice);
                            consumed++;
                        }
                        if (!keeper.IsBench)
                        {
                            EnsureDeployedActor(keeper);
                            if (keeper.Actor != null) keeper.Actor.SetStar(keeper.Star);
                            if (_vfx != null)
                            {
                                _vfx.SpawnImpactRing(
                                    ArknightsArenaBuilder.ArenaToWorld(keeper.HomeX, keeper.HomeY, 0.08f),
                                    keeper.Star >= 3 ? new Color(1f, 0.85f, 0.25f) : new Color(0.75f, 0.92f, 1f),
                                    1.9f, 0.55f);
                            }
                        }
                        OnUnitAcquired(keeper.Def, keeper.Star, 1);
                        merged = true;
                        break;
                    }
                }
            }
            return highestStar;
        }

        // ==================== Stronghold Stacks & Economy Milestones ====================
        public void AddTraitStacks(string traitName, int amount)
        {
            if (string.IsNullOrEmpty(traitName) || amount <= 0) return;
            _traitStacks.TryGetValue(traitName, out int cur);
            int next = Mathf.Clamp(cur + amount, 0, StrongholdTraitCatalog.EffectiveMaxStacks);
            if (next != cur) _traitStacks[traitName] = next;
            CheckEconomyMilestones();
        }

        private int GetTraitStacks(string traitName)
        {
            return _traitStacks.TryGetValue(traitName, out int v) ? Mathf.Clamp(v, 0, StrongholdTraitCatalog.EffectiveMaxStacks) : 0;
        }

        public HashSet<string> GetActiveTraitNameSet()
        {
            var defs = new List<UnityUnitDef>();
            for (int i = 0; i < _ownedUnits.Count; i++)
                if (!_ownedUnits[i].IsBench && _ownedUnits[i].Def != null) defs.Add(_ownedUnits[i].Def);
            var set = new HashSet<string>();
            var list = StrongholdTraitCatalog.ComputeTraits(defs, GetBenchEconomyDefs(), _traitStacks);
            for (int i = 0; i < list.Count; i++)
                if (list[i].ActiveTierIndex >= 0) set.Add(list[i].Def.Name);
            return set;
        }

        private List<UnityUnitDef> GetBenchEconomyDefs()
        {
            var res = new List<UnityUnitDef>();
            for (int i = 0; i < _ownedUnits.Count; i++)
                if (_ownedUnits[i].IsBench && _ownedUnits[i].Def != null) res.Add(_ownedUnits[i].Def);
            return res;
        }

        private bool IsTraitActive(string name) => GetActiveTraitNameSet().Contains(name);

        private void AddStacksToUnitActiveTraits(UnityUnitDef def, int amount)
        {
            if (def == null || amount <= 0) return;
            var active = GetActiveTraitNameSet();
            if (def.factions != null)
                foreach (var f in def.factions) if (active.Contains(f)) AddTraitStacks(f, amount);
            if (def.classes != null)
                foreach (var c in def.classes) if (active.Contains(c)) AddTraitStacks(c, amount);
        }

        private void CheckEconomyMilestones()
        {
            if (IsTraitActive("远见"))
            {
                int vst = GetTraitStacks("远见");
                int target = vst / 10;
                if (target > _visionGoldMilestones)
                {
                    Gold += (target - _visionGoldMilestones) * 2;
                    _visionGoldMilestones = target;
                }
                if (vst >= 80) _vision80Unlocked = true;
                if (vst >= 150) _vision150Unlocked = true;
            }
            if (IsTraitActive("奇迹"))
            {
                int mst = GetTraitStacks("奇迹");
                int target = mst / 100;
                if (target > _miracleGoldMilestones)
                {
                    Gold += (target - _miracleGoldMilestones) * 20;
                    _miracleGoldMilestones = target;
                }
                if (mst >= 100) _miracle100Unlocked = true;
            }
        }

        private void OnUnitAcquired(UnityUnitDef def, int star, int depth)
        {
            if (def == null) return;
            _boughtThisRound++;
            _totalTradesRun++;

            var foolAny = FindOwnedUnitById(60, deployedOnly: false);
            if (foolAny != null && _boughtThisRound % 3 == 0)
            {
                int fs = StrongholdUnitTraitCatalog.ScaleValue(1, foolAny.Star);
                _nextRefreshFree = true;
                AddTraitStacks("奇迹", 6 * fs);
                AddTraitStacks("乌萨斯", 4 * fs);
            }
            var snakeDep = FindOwnedUnitById(59, deployedOnly: true);
            var foolDep = FindOwnedUnitById(60, deployedOnly: true);
            if (snakeDep != null && foolDep != null)
                AddTraitStacks("乌萨斯", StrongholdUnitTraitCatalog.ScaleValue(2, foolDep.Star));

            int repeats = IsTraitActive("投资人") ? (GetTraitStacks("投资人") >= 100 ? 3 : 2) : 1;
            int s = StrongholdUnitTraitCatalog.ScaleValue(1, star);
            for (int r = 0; r < repeats; r++)
            {
                switch (def.id)
                {
                    case 51: AddTraitStacks("维多利亚", 6 * s); _pendingHaroldsCannonVolleys++; break;
                    case 52: AddTraitStacks("乌萨斯", 2 * s); break;
                    case 53: AddTraitStacks("乌萨斯", 2 * s); AddTraitStacks("狙击", 2 * s); break;
                    case 55:
                        AddTraitStacks("远见", 3 * s); AddTraitStacks("乌萨斯", 2 * s);
                        if (_boughtThisRound >= 3) AddTraitStacks("远见", 3 * s);
                        break;
                    case 57:
                        AddTraitStacks("奇迹", 4 * s);
                        if (depth < 2) GrantUnitToBench(UrsusLowCostIds[UnityEngine.Random.Range(0, UrsusLowCostIds.Length)], depth);
                        break;
                    case 59:
                        AddTraitStacks("投资人", 10 * s); AddTraitStacks("乌萨斯", 10 * s); Gold += 4 * s;
                        break;
                }
            }
        }

        private void TriggerPrepEnterTraits()
        {
            for (int i = 0; i < _ownedUnits.Count; i++)
            {
                var u = _ownedUnits[i];
                if (u.Def == null || u.IsBench) continue;
                int s = StrongholdUnitTraitCatalog.ScaleValue(1, u.Star);
                switch (u.Def.id)
                {
                    case 20: AddStacksToUnitActiveTraits(u.Def, 2 * s); break;
                    case 22: Gold += 2 * s; break;
                    case 23: AddStacksToUnitActiveTraits(u.Def, 3 * s); break;
                    case 25: AddTraitStacks("化物", 8 * s); break;
                    case 31:
                        if (_lastNetherseaZoneCount > 0)
                            AddTraitStacks("海嗣", Mathf.Min(8 * s, _lastNetherseaZoneCount * s));
                        break;
                    case 42: AddTraitStacks("深池", 12 * s); break;
                    case 58:
                        if (_soldLastRound > 0)
                        {
                            int g = Mathf.Min(16 * s, _soldLastRound * 2 * s);
                            AddTraitStacks("乌萨斯", g);
                            AddTraitStacks("致命", g);
                        }
                        break;
                }
            }
            CheckEconomyMilestones();
        }

        public void TriggerPrepEndTraits()
        {
            var activeSet = GetActiveTraitNameSet();
            for (int i = 0; i < _ownedUnits.Count; i++)
            {
                var u = _ownedUnits[i];
                if (u.Def == null) continue;
                int baseAmt = u.Star >= 3 ? 4 : (u.Star == 2 ? 2 : 1);
                if (!u.IsBench)
                {
                    if (u.Def.factions != null)
                        foreach (var f in u.Def.factions) if (activeSet.Contains(f)) AddTraitStacks(f, baseAmt);
                    if (u.Def.classes != null)
                        foreach (var c in u.Def.classes) if (activeSet.Contains(c)) AddTraitStacks(c, baseAmt);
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
                    case 4: AddStacksToUnitActiveTraits(u.Def, 1 * s); break;
                    case 32: AddStacksToUnitActiveTraits(u.Def, 4 * s); break;
                    case 43:
                        if (_boughtThisRound > 0) AddStacksToUnitActiveTraits(u.Def, Mathf.Min(12 * s, _boughtThisRound * 2 * s));
                        break;
                    case 56:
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

        public int ConsumeStartCannonVolleys()
        {
            int v = _pendingHaroldsCannonVolleys;
            _pendingHaroldsCannonVolleys = 0;
            return v;
        }

        public List<(UnityUnitDef def, int star, float x, float y, SpineUnitActor actor)> BuildCombatRightTeam() => BuildCombatTeam();

        public List<(UnityUnitDef def, int star, float x, float y, SpineUnitActor actor)> BuildCombatTeam()
        {
            var list = new List<(UnityUnitDef, int, float, float, SpineUnitActor)>();
            for (int i = 0; i < _ownedUnits.Count; i++)
            {
                var u = _ownedUnits[i];
                if (u.IsBench) continue;
                EnsureDeployedActor(u);
                list.Add((u.Def, u.Star, u.HomeX, u.HomeY, u.Actor));
            }
            return list;
        }

        public void ApplyExternalGoldDelta(int delta, string refereeNote)
        {
            Gold = Mathf.Max(0, Gold + delta);
            AppendRefereeEvent(refereeNote);
            string talk = delta > 0
                ? $"感谢场下老板空投 {delta} 金币！这波直接起飞把对面扬了！"
                : $"喂裁判！无缘无故扣我 {Mathf.Abs(delta)} 金币，你收了多少钱？！";
            EmitTrashTalk(talk, delta > 0 ? "hyped" : "tilted", refereeNote);
            OnBoardVisualsChanged?.Invoke();
        }

        public string ApplyExternalTopTraitStackBoost(int amount, string refereeNote)
        {
            var top = GetTopActiveTraits(1);
            string traitName = top.Count > 0 ? top[0].Def.Name : GetDominantFaction();
            if (string.IsNullOrEmpty(traitName)) traitName = "主战";
            AddTraitStacks(traitName, amount);
            AppendRefereeEvent($"{refereeNote}（{traitName}+{amount}层）");
            EmitTrashTalk($"榜一大哥给我的【{traitName}】直接加了 {amount} 层！对面准备好融化吧！", "hyped", $"{traitName}+{amount}层");
            OnBoardVisualsChanged?.Invoke();
            return traitName;
        }

        public void AppendRefereeEvent(string note)
        {
            if (string.IsNullOrWhiteSpace(note)) return;
            _pendingRefereeNotes.Add(note);
            if (_pendingRefereeNotes.Count > 6) _pendingRefereeNotes.RemoveAt(0);
        }

        public float ComputePowerScore()
        {
            float score = Level * 12f + Gold * 0.4f;
            for (int i = 0; i < _ownedUnits.Count; i++)
            {
                var u = _ownedUnits[i];
                if (u.Def == null) continue;
                float mult = u.Star >= 3 ? 4.2f : (u.Star == 2 ? 2.1f : 1.0f);
                score += (u.Def.cost * 8f + 10f) * mult * (u.IsBench ? 0.35f : 1.0f);
            }
            var active = GetActiveTraitNameSet();
            foreach (var tr in active)
            {
                _traitStacks.TryGetValue(tr, out int st);
                score += 18f + st * 0.65f;
            }
            return Mathf.Max(20f, score);
        }

        public string BuildVisibleSnapshotJson()
        {
            var sb = new StringBuilder(256);
            sb.Append('{');
            sb.Append("\"side\":").Append(MiniJson.Escape(_sideName));
            sb.Append(",\"hp\":").Append(Hp);
            sb.Append(",\"level\":").Append(Level);
            sb.Append(",\"gold\":").Append(Gold);
            sb.Append(",\"traits\":[");
            var traits = GetTopActiveTraits(4);
            for (int i = 0; i < traits.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(MiniJson.Escape($"{traits[i].Count}{traits[i].Def.Name}({traits[i].Stacks}层)"));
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

        public void AnswerInterview(PvAConfig cfg, string question, string matchContext, Action<string> onReply)
        {
            int p = EffectivePersona(cfg);
            if (cfg != null && cfg.IsUsingLiveApi() && _host != null && _host.isActiveAndEnabled)
            {
                _host.StartCoroutine(PvAAiClient.RequestStrategyInterview(cfg, _sideName, p, matchContext, question, (ok, reply) =>
                {
                    if (ok && !string.IsNullOrWhiteSpace(reply))
                        onReply?.Invoke(reply);
                    else
                        onReply?.Invoke(BuildLocalInterviewReply(question, p));
                }));
            }
            else
            {
                onReply?.Invoke(BuildLocalInterviewReply(question, p));
            }
        }

        private string BuildLocalInterviewReply(string question, int personaIdx)
        {
            string q = question ?? "";
            string dom = GetDominantFaction();
            if (string.IsNullOrEmpty(dom)) dom = _teamIndex == 0 ? "维多利亚/乌萨斯" : "卡兹戴尔/海嗣";
            bool askingWeakness = q.Contains("怕") || q.Contains("克制") || q.Contains("弱点") || q.Contains("输");
            bool askingPlan = q.Contains("体系") || q.Contains("策略") || q.Contains("阵容") || q.Contains("怎么打") || q.Contains("思路") || q.Contains("经济");

            if (askingWeakness)
            {
                if (personaIdx == 1) return $"我最怕的呀？大概是场下观众手滑给我加错 buff 吧，别的还真没什么好担心的呢~";
                if (personaIdx == 2) return $"吾之阵线毫无破绽！硬要说弱点，便是对手太早倒下不够尽兴！";
                return $"怕？字典里没这个字！除非你当黑哨劈我主 C，不然对面拿头赢我？";
            }
            if (askingPlan)
            {
                if (personaIdx == 1) return $"思路很简单哦，打算往【{dom}】慢慢叠层发育，顺便欣赏对面慌张升本的样子~";
                if (personaIdx == 2) return $"吾将集结【{dom}】之精锐，前期蓄力吃息，后期层数爆发一举终结此战！";
                return $"直接【{dom}】一路碾过去！先拉经济吃满利息再 D 牌，押我赢绝对稳赚！";
            }
            if (personaIdx == 1) return $"这问题问得好有水平呢~ 总之我会用【{dom}】给观众献上一场体面的教学局。";
            if (personaIdx == 2) return $"记住今日之名！{_sideName}必以【{dom}】之威登顶此场巅峰，押吾必胜！";
            return $"问那么多干嘛？把筹码全押{_sideName}就对了，看我用【{dom}】把对面送走！";
        }

        public static int ComputeRoundHpLoss(int survivingWinners, int round)
        {
            int survivors = Mathf.Max(1, survivingWinners);
            int stage = Mathf.Max(1, (round - 1) / 8 + 1);
            int baseDmg, perUnit;
            switch (stage)
            {
                case 1: baseDmg = 2; perUnit = 1; break; // 1-1..1-8: ~3-7 dmg
                case 2: baseDmg = 3; perUnit = 1; break; // 2-1..2-8: ~4-10 dmg
                case 3: baseDmg = 4; perUnit = 2; break; // 3-1..3-8: ~6-16 dmg
                case 4: baseDmg = 6; perUnit = 2; break; // 4-1..4-8: ~8-20 dmg
                default: baseDmg = 8 + (stage - 5) * 2; perUnit = 2; break;
            }
            return Mathf.Max(2, baseDmg + survivors * perUnit);
        }

        public (int hpLoss, int roundIncome) ResolveCombatRound(bool botWon, int survivingPlayerUnits, int round, int rightNetherseaCount, int ursusGoldRight)
        {
            _lastNetherseaZoneCount = rightNetherseaCount;
            _soldLastRound = _soldThisRound;
            _soldThisRound = 0;
            _boughtThisRound = 0;

            int interest = Mathf.Min(5, Gold / 10);
            int roundIncome = 5 + interest + (botWon ? 1 : 0) + ursusGoldRight;
            Gold += roundIncome;
            GrantXp(2);

            int hpLoss = 0;
            if (!botWon)
            {
                hpLoss = ComputeRoundHpLoss(survivingPlayerUnits, round);
                Hp = Mathf.Max(0, Hp - hpLoss);
            }
            return (hpLoss, roundIncome);
        }

        public List<TraitStatusEntry> GetDisplayTraits(int maxCount = 9)
        {
            var defs = new List<UnityUnitDef>();
            for (int i = 0; i < _ownedUnits.Count; i++)
                if (!_ownedUnits[i].IsBench && _ownedUnits[i].Def != null) defs.Add(_ownedUnits[i].Def);
            var list = StrongholdTraitCatalog.ComputeTraits(defs, GetBenchEconomyDefs(), _traitStacks);
            var result = new List<TraitStatusEntry>();
            for (int i = 0; i < list.Count && result.Count < maxCount; i++)
                if (list[i].ActiveTierIndex >= 0 && list[i].Count > 0) result.Add(list[i]);
            for (int i = 0; i < list.Count && result.Count < maxCount; i++)
                if (list[i].ActiveTierIndex < 0 && list[i].Count > 0) result.Add(list[i]);
            return result;
        }

        public List<TraitStatusEntry> GetTopActiveTraits(int maxCount = 4)
        {
            var defs = new List<UnityUnitDef>();
            for (int i = 0; i < _ownedUnits.Count; i++)
                if (!_ownedUnits[i].IsBench && _ownedUnits[i].Def != null) defs.Add(_ownedUnits[i].Def);
            var list = StrongholdTraitCatalog.ComputeTraits(defs, GetBenchEconomyDefs(), _traitStacks);
            var result = new List<TraitStatusEntry>();
            for (int i = 0; i < list.Count && result.Count < maxCount; i++)
                if (list[i].ActiveTierIndex >= 0) result.Add(list[i]);
            if (result.Count == 0)
            {
                for (int i = 0; i < list.Count && result.Count < Mathf.Min(3, maxCount); i++)
                    if (list[i].Count > 0) result.Add(list[i]);
            }
            return result;
        }

        private BotOwnedUnit FindUnitByUid(int uid)
        {
            for (int i = 0; i < _ownedUnits.Count; i++)
                if (_ownedUnits[i].Uid == uid) return _ownedUnits[i];
            return null;
        }

        private BotOwnedUnit FindOwnedUnitById(int unitId, bool deployedOnly)
        {
            for (int i = 0; i < _ownedUnits.Count; i++)
            {
                var u = _ownedUnits[i];
                if (u.Def.id != unitId) continue;
                if (deployedOnly && u.IsBench) continue;
                return u;
            }
            return null;
        }

        // ==================== Prompts & Trash-Talk ====================
        private string BuildSystemPrompt(PvAConfig cfg)
        {
            string personaGuide = cfg != null
                ? cfg.GetEffectivePersonaPrompt(EffectivePersona(cfg))
                : PvAConfig.GetPresetPersonaGuide(EffectivePersona(cfg));
            string boardDesc = _teamIndex == 0
                ? "左半场 col 0~7, row 0~9，近战放前排(col 5~7)，远程放后排(col 1~3)"
                : "右半场 col 8~15, row 0~9，近战放前排(col 8~10)，远程放后排(col 12~14)";
            return
                $"你是《舟铲铲：卫戍协议×争锋频道》里的【{_sideName}】自走棋AI选手（操控{boardDesc}）。\n" +
                "【核心规则】初始100血淘汰制；备战买卡(cost金)/刷新(2金)/买经验(+4XP花4金)/卖卡/上阵(pop<=level)/撤回/移动；3张同id同星自动合成高星（id=65仅需2张）；每10金+1利息(最高5)。\n" +
                "【核心目标】凑大盟约(整合运动/卡兹戴尔/化物/海嗣/深池/维多利亚/乌萨斯)与小盟约叠层发育，击败对手。\n" +
                "【裁判事件】若状态里出现 referee_events（场下观众给你塞钱/加层，或劈雷/扣钱），务必在 trash_talk 里拟人化拍马屁或痛骂黑哨！\n" +
                "【观众私信】若状态里出现 spectator_messages（观众点名给你的吐槽或建议），你拥有自主权选择采纳、部分参考或直接拒绝吐槽回去，并可在 trash_talk 里回应！\n" +
                $"【发言性格】{personaGuide} 要求自然有梗、针对当前实际战况，绝不带脏话或人身攻击，18~55字。\n" +
                "【输出格式】严格只输出一个JSON对象，不要任何多余文字：\n" +
                "{\"actions\":[{\"op\":\"buy\",\"slot\":0},{\"op\":\"buy_xp\"},{\"op\":\"deploy\",\"uid\":1,\"col\":9,\"row\":4},{\"op\":\"move\",\"uid\":1,\"col\":9,\"row\":5},{\"op\":\"bench\",\"uid\":1},{\"op\":\"sell\",\"uid\":1},{\"op\":\"refresh\"}],\"continue_turn\":false,\"strategy_note\":\"<=25字下回合思路\",\"mood\":\"taunt|smug|tilted|hyped|focused\",\"trash_talk\":\"1~2句符合发言性格的拟人化中文发言\"}";
        }

        private string BuildStateSnapshotJson(int round, string playerVisibleJson, int step)
        {
            var sb = new StringBuilder(1024);
            sb.Append('{');
            sb.Append("\"round\":").Append(round);
            sb.Append(",\"round_label\":").Append(MiniJson.Escape(StrongholdTraitCatalog.FormatRoundLabel(round)));
            sb.Append(",\"step\":").Append(step);
            sb.Append(",\"uncapped\":").Append(StrongholdTraitCatalog.UncappedStacksMode ? "true" : "false");
            sb.Append(",\"last_outcome\":").Append(MiniJson.Escape(_lastOutcomeNote ?? ""));
            sb.Append(",\"ai\":{");
            sb.Append("\"hp\":").Append(Hp);
            sb.Append(",\"gold\":").Append(Gold);
            sb.Append(",\"level\":").Append(Level);
            sb.Append(",\"xp\":").Append(Xp);
            sb.Append(",\"pop\":").Append(DeployedPop);
            sb.Append(",\"free_refresh\":").Append(_nextRefreshFree ? "true" : "false");
            sb.Append(",\"strategy_note\":").Append(MiniJson.Escape(_strategyNote));
            sb.Append(",\"stacks\":{");
            bool firstSt = true;
            foreach (var kv in _traitStacks)
            {
                if (kv.Value <= 0) continue;
                if (!firstSt) sb.Append(',');
                firstSt = false;
                sb.Append(MiniJson.Escape(kv.Key)).Append(':').Append(kv.Value);
            }
            sb.Append("},\"shop\":[");
            for (int i = 0; i < 5; i++)
            {
                if (i > 0) sb.Append(',');
                var sl = _shopSlots[i];
                if (sl.Purchased || sl.Def == null) sb.Append("null");
                else
                {
                    sb.Append("{\"slot\":").Append(i)
                      .Append(",\"id\":").Append(sl.Def.id)
                      .Append(",\"name\":").Append(MiniJson.Escape(sl.Def.name))
                      .Append(",\"cost\":").Append(GetEffectiveShopCost(sl.Def))
                      .Append(",\"factions\":").Append(MiniJson.Escape(sl.Def.factions != null ? string.Join("/", sl.Def.factions) : ""))
                      .Append(",\"classes\":").Append(MiniJson.Escape(sl.Def.classes != null ? string.Join("/", sl.Def.classes) : ""))
                      .Append('}');
                }
            }
            sb.Append("],\"board\":[");
            bool firstB = true;
            for (int i = 0; i < _ownedUnits.Count; i++)
            {
                var u = _ownedUnits[i];
                if (u.IsBench) continue;
                if (!firstB) sb.Append(',');
                firstB = false;
                sb.Append("{\"uid\":").Append(u.Uid)
                  .Append(",\"name\":").Append(MiniJson.Escape(u.Def.name))
                  .Append(",\"star\":").Append(u.Star)
                  .Append(",\"col\":").Append(u.Col)
                  .Append(",\"row\":").Append(u.Row)
                  .Append(",\"ranged\":").Append((u.Def.range > 1.8f || u.Def.immovable) ? "true" : "false")
                  .Append('}');
            }
            sb.Append("],\"bench\":[");
            bool firstBn = true;
            for (int i = 0; i < _ownedUnits.Count; i++)
            {
                var u = _ownedUnits[i];
                if (!u.IsBench) continue;
                if (!firstBn) sb.Append(',');
                firstBn = false;
                sb.Append("{\"uid\":").Append(u.Uid)
                  .Append(",\"name\":").Append(MiniJson.Escape(u.Def.name))
                  .Append(",\"star\":").Append(u.Star)
                  .Append(",\"cost\":").Append(u.Def.cost)
                  .Append('}');
            }
            sb.Append("]}");
            if (_pendingRefereeNotes.Count > 0)
            {
                sb.Append(",\"referee_events\":[");
                for (int ri = 0; ri < _pendingRefereeNotes.Count; ri++)
                {
                    if (ri > 0) sb.Append(',');
                    sb.Append(MiniJson.Escape(_pendingRefereeNotes[ri]));
                }
                sb.Append(']');
            }
            if (_pendingSpectatorMessages.Count > 0)
            {
                sb.Append(",\"spectator_messages\":[");
                for (int si = 0; si < _pendingSpectatorMessages.Count; si++)
                {
                    if (si > 0) sb.Append(',');
                    sb.Append(MiniJson.Escape(_pendingSpectatorMessages[si]));
                }
                sb.Append(']');
            }
            if (!string.IsNullOrEmpty(playerVisibleJson))
            {
                sb.Append(",\"opponent_visible\":").Append(playerVisibleJson);
            }
            sb.Append('}');
            return sb.ToString();
        }

        private void EmitTrashTalk(string line, string mood, string actionNote)
        {
            CurrentTrashTalk = line;
            CurrentMood = SanitizeMood(mood);
            if (!string.IsNullOrEmpty(actionNote)) _lastActionNote = actionNote;
            TrashTalkSeq++;
            OnTrashTalkUpdated?.Invoke(CurrentTrashTalk, CurrentMood, _lastActionNote);
        }

        public void ReceiveSpectatorMessage(PvAConfig cfg, string message, bool isCombatPhase, Action onStateUpdated = null)
        {
            string msg = (message ?? "").Trim();
            if (string.IsNullOrEmpty(msg)) return;
            if (msg.Length > 100) msg = msg.Substring(0, 100);
            _pendingSpectatorMessages.Add(msg);

            var useCfg = cfg ?? _activeConfig ?? new PvAConfig { UseOfflineBot = true };
            if (useCfg.IsUsingLiveApi() && _host != null && _host.isActiveAndEnabled)
            {
                _host.StartCoroutine(RunSpectatorMessageCoroutine(useCfg, msg, isCombatPhase, onStateUpdated));
                return;
            }

            HandleOfflineSpectatorMessage(useCfg, msg, isCombatPhase);
            onStateUpdated?.Invoke();
        }

        private IEnumerator RunSpectatorMessageCoroutine(PvAConfig cfg, string msg, bool isCombatPhase, Action onStateUpdated)
        {
            string stateJson = BuildStateSnapshotJson(_currentRound, "", 0);
            bool ok = false;
            string decision = "ignore";
            string reply = "";
            List<Dictionary<string, object>> actions = null;

            yield return PvAAiClient.RequestSpectatorMessageReply(
                cfg, _sideName, EffectivePersona(cfg), stateJson, msg, !isCombatPhase,
                (s, d, r, acts) => { ok = s; decision = d; reply = r; actions = acts; });

            if (!ok)
            {
                HandleOfflineSpectatorMessage(cfg, msg, isCombatPhase);
                onStateUpdated?.Invoke();
                yield break;
            }

            _pendingSpectatorMessages.Remove(msg);
            string executedNote = "";
            if (!isCombatPhase && decision != "ignore" && actions != null && actions.Count > 0)
            {
                for (int i = 0; i < actions.Count; i++)
                {
                    string res = ExecuteSingleAction(actions[i]);
                    if (!string.IsNullOrEmpty(res))
                    {
                        executedNote = res;
                        _lastActionNote = $"听取吐槽：{res}";
                    }
                }
                EnsureBoardNotEmptyOrUnderPop();
                OnBoardVisualsChanged?.Invoke();
            }

            string tag = decision == "obey" ? "【已采纳】" : (decision == "partial" ? "【部分参考】" : "【拒绝】");
            string mood = decision == "obey" ? "hyped" : (decision == "partial" ? "focused" : "smug");
            EmitTrashTalk($"{tag}{reply}", mood, !string.IsNullOrEmpty(executedNote) ? $"听取吐槽：{executedNote}" : _lastActionNote);
            onStateUpdated?.Invoke();
        }

        private void HandleOfflineSpectatorMessage(PvAConfig cfg, string msg, bool isCombatPhase)
        {
            int p = Mathf.Clamp(EffectivePersona(cfg), 0, 2);
            bool wantXp = msg.Contains("升本") || msg.Contains("升级") || msg.Contains("拉人口") || msg.Contains("经验") || msg.Contains("人口");
            bool wantRefresh = msg.Contains("刷新") || msg.Contains("D牌") || msg.Contains("d牌") || msg.Contains("搜牌") || msg.Contains("刷");
            bool wantBuy = msg.Contains("买") || msg.Contains("购") || msg.Contains("拿");
            bool wantSell = msg.Contains("卖") || msg.Contains("出");
            bool wantSave = msg.Contains("存") || msg.Contains("别花") || msg.Contains("贪") || msg.Contains("忍");

            float obeyChance = p == 0 ? 0.50f : (p == 1 ? 0.55f : 0.65f);
            bool obey = UnityEngine.Random.value < obeyChance;
            bool hasActionIntent = wantXp || wantRefresh || wantBuy || wantSell || wantSave;

            if (isCombatPhase || !hasActionIntent)
            {
                if (obey && !wantSave)
                {
                    string line = p == 1 ? $"收到啦老板，下回合我会认真考虑“{ShortText(msg, 12)}”的哦~"
                        : (p == 2 ? $"吾听见观众席的呼唤了！下回合便依“{ShortText(msg, 12)}”布局！"
                        : $"行行行，下回合看心情参考一下“{ShortText(msg, 12)}”。");
                    EmitTrashTalk($"【部分参考】{line}", "focused", _lastActionNote);
                }
                else
                {
                    string line = p == 1 ? "哎呀你这么懂不如亲自上场呀，我先按自己的节奏来呢~"
                        : (p == 2 ? "哼，吾之棋道岂容凡人指手画脚！看我操作便是！"
                        : "少在台下当云指挥了，看我这波稳稳拿下！");
                    EmitTrashTalk($"【拒绝】{line}", "smug", _lastActionNote);
                }
                return;
            }

            if (wantSave)
            {
                if (obey)
                {
                    _pendingSpectatorMessages.Remove(msg);
                    EmitTrashTalk(p == 2 ? "善！吾即刻收敛锋芒，蓄财待发！" : "行，听你的这回合先稳住存钱吃利息！", "focused", _lastActionNote);
                }
                else
                {
                    EmitTrashTalk(p == 1 ? "存钱哪有赌狗刺激呀，我偏不信邪~" : "存什么存，对面都快脸接我拳头了！", "taunt", _lastActionNote);
                }
                return;
            }

            if (!obey)
            {
                string refuse = p == 1 ? "听起来很有道理呢，所以我决定不这么干哦~"
                    : (p == 2 ? "愚蠢的建议！吾有自己的必胜之法！"
                    : "你懂什么叫运营吗？别瞎指挥，我自己心里有数！");
                EmitTrashTalk($"【拒绝】{refuse}", "smug", _lastActionNote);
                return;
            }

            string execRes = "";
            if (wantXp && Level < MaxLevel && Gold >= XpBuyCost)
            {
                execRes = ExecuteSingleAction(new Dictionary<string, object> { ["op"] = "buy_xp" });
            }
            else if (wantRefresh && (_nextRefreshFree || Gold >= RefreshCost))
            {
                execRes = ExecuteSingleAction(new Dictionary<string, object> { ["op"] = "refresh" });
            }
            else if (wantBuy)
            {
                int bestSlot = -1;
                int bestCost = int.MaxValue;
                for (int i = 0; i < 5; i++)
                {
                    var sl = _shopSlots[i];
                    if (sl == null || sl.Purchased || sl.Def == null) continue;
                    int c = GetEffectiveShopCost(sl.Def);
                    if (c <= Gold && c < bestCost) { bestCost = c; bestSlot = i; }
                }
                if (bestSlot >= 0)
                    execRes = ExecuteSingleAction(new Dictionary<string, object> { ["op"] = "buy", ["slot"] = bestSlot });
            }
            else if (wantSell && _ownedUnits.Count > 1)
            {
                BotOwnedUnit sellTarget = null;
                for (int i = 0; i < _ownedUnits.Count; i++)
                {
                    if (_ownedUnits[i].IsBench) { sellTarget = _ownedUnits[i]; break; }
                }
                if (sellTarget != null)
                    execRes = ExecuteSingleAction(new Dictionary<string, object> { ["op"] = "sell", ["uid"] = sellTarget.Uid });
            }

            if (!string.IsNullOrEmpty(execRes))
            {
                _pendingSpectatorMessages.Remove(msg);
                EnsureBoardNotEmptyOrUnderPop();
                OnBoardVisualsChanged?.Invoke();
                string okLine = p == 1 ? $"既然你都开口啦，那就破例 {execRes} 吧~"
                    : (p == 2 ? $"既是天意所指，吾便施展【{execRes}】！"
                    : $"算你说得有点道理，已经 {execRes} 了，看好了！");
                EmitTrashTalk($"【已采纳】{okLine}", "hyped", $"听取吐槽：{execRes}");
            }
            else
            {
                EmitTrashTalk($"【部分参考】我想听你的但现在条件不够啊（金 {Gold}/Lv.{Level}），下回合再说！", "focused", _lastActionNote);
            }
        }

        private static string ShortText(string s, int maxLen)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Length <= maxLen ? s : s.Substring(0, maxLen) + "…";
        }

        public void EmitEndGameTaunt(bool botWon, PvAConfig cfg)
        {
            int p = EffectivePersona(cfg);
            if (botWon)
            {
                string[] lines =
                {
                    "GG！就这？建议先去 PvE 普通难度热热身再来挑战我！",
                    "哎呀真是承让了，您每一步都让我赢的好意外呢~",
                    "胜负已定！吾之棋盘今日无敌，下次再来一决高下吧！"
                };
                EmitTrashTalk(lines[Mathf.Clamp(p, 0, 2)], "smug", "对局胜利");
            }
            else
            {
                string[] lines =
                {
                    "切，发牌员纯纯演我！敢不敢再开一把，下把必掀你桌！",
                    "哇你好厉害哦，运气好到我差点以为你在测试外挂呢~",
                    "可恶……吾竟倒在此处！记住今天，下回必加倍奉还！"
                };
                EmitTrashTalk(lines[Mathf.Clamp(p, 0, 2)], "tilted", "对局落败");
            }
        }

        private void EmitHeuristicBanter(int round, int personaIdx)
        {
            int p = Mathf.Clamp(personaIdx, 0, 2);
            if (round <= 1) return;
            if (_lastOutcomeNote.Contains("胜"))
            {
                string[] pool = p == 1
                    ? new[] { "哎呀这把又让您破费了，下回合记得多上点人哦~", "您这阵容挺省心，我差点没操作就赢了呢。" }
                    : p == 2
                        ? new[] { "吾军势如破竹！下一个倒下的就是你的阵线！", "胜利的火焰在燃烧，看招！" }
                        : new[] { "就这强度也敢跟 AI 硬碰硬？再来！", "轻松拿下，你的站位跟靶子一样好打。" };
                EmitTrashTalk(pool[round % pool.Length], "smug", _lastActionNote);
            }
            else if (_lastOutcomeNote.Contains("负") || _lastOutcomeNote.Contains("失利"))
            {
                string[] pool = p == 1
                    ? new[] { "哇发牌员今天对您可真贴心呢，等我 D 出三星！", "这一把算我让着您，热热身而已啦~" }
                    : p == 2
                        ? new[] { "区区一败，只会让吾的反击更加猛烈！", "哼，刚才不过是试探，接下来动真格了！" }
                        : new[] { "算你走运，下回合我直接把你阵地扬了！", "发牌员睡着了吧？看我这回合怎么锁血反杀！" };
                EmitTrashTalk(pool[round % pool.Length], "tilted", _lastActionNote);
            }
            else
            {
                EmitTrashTalk(GetOpeningTrashTalk(p), "taunt", _lastActionNote);
            }
        }

        private static string GetOpeningTrashTalk(int p)
        {
            switch (Mathf.Clamp(p, 0, 2))
            {
                case 1: return "初次见面，希望您的运营配得上这场比赛呢~";
                case 2: return "宿命之战已启！就由我来检验你的真正实力吧！";
                default: return "准备好被 AI 吊打了吗？先把你的棋子摆整齐点！";
            }
        }

        private static string GetFallbackTrashTalk(int p)
        {
            switch (Mathf.Clamp(p, 0, 2))
            {
                case 1: return "网线稍微打了个盹，不过打您还是绰绰有余啦~";
                case 2: return "信号短暂受阻！但吾之战意绝不会中断！";
                default: return "API 抖了一下而已，别以为你就有机可乘！";
            }
        }

        private static string SanitizeMood(string m)
        {
            string s = (m ?? "").Trim().ToLowerInvariant();
            if (s == "smug" || s == "tilted" || s == "hyped" || s == "focused" || s == "taunt") return s;
            return "taunt";
        }
    }
}
