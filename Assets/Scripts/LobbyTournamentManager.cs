using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ArknightsAutoChess
{
    public sealed class LobbySeat
    {
        public int SeatIndex;
        public string Name;
        public bool IsHuman;
        public PvABotController Bot;
        public Color AccentColor;
        public int PersonaIndex;
        public string PreferredFaction;
        public PvAConfig SeatApiConfig;
        public int EliminatedRound;
        public int FinalPlacement; // 0 = still alive, 1..8 = finished
        public int LastOpponentSeat = -1;
        public readonly Queue<int> RecentOpponents = new Queue<int>();

        public int GetHp(int humanHp) => IsHuman ? humanHp : (Bot != null ? Bot.Hp : 0);
        public int GetLevel(int humanLvl) => IsHuman ? humanLvl : (Bot != null ? Bot.Level : 1);
        public int GetGold(int humanGold) => IsHuman ? humanGold : (Bot != null ? Bot.Gold : 0);
        public bool IsAlive(int humanHp) => GetHp(humanHp) > 0 && FinalPlacement == 0;
    }

    public sealed class LobbyPairing
    {
        public LobbySeat SeatA;
        public LobbySeat SeatB;
        public bool IsGhost;
        public bool IsFeatured;
    }

    public sealed class LobbyChatEntry
    {
        public string Speaker;
        public Color SpeakerColor;
        public string Message;
        public string RoundLabel;
        public bool IsSystem;
    }

    public sealed class LobbyTournamentManager
    {
        private static readonly string[] SeatNames =
        {
            "1号·赤霄", "2号·银灰影", "3号·炎煌", "4号·深海客",
            "5号·天枢炮", "6号·岁影客", "7号·紫焰", "8号·财神爷"
        };
        private static readonly string[] SeatFactions =
        {
            "乌萨斯", "卡兹戴尔", "整合运动", "海嗣",
            "维多利亚", "化物", "深池", "乌萨斯"
        };
        private static readonly int[] SeatPersonas = { 0, 1, 2, 1, 0, 2, 0, 1 };
        private static readonly Color[] SeatColors =
        {
            new Color(0.98f, 0.42f, 0.40f),
            new Color(0.84f, 0.56f, 0.98f),
            new Color(0.98f, 0.62f, 0.24f),
            new Color(0.24f, 0.78f, 0.98f),
            new Color(0.98f, 0.80f, 0.24f),
            new Color(0.56f, 0.92f, 0.34f),
            new Color(0.58f, 0.54f, 0.98f),
            new Color(0.98f, 0.72f, 0.42f),
        };

        public readonly LobbySeat[] Seats = new LobbySeat[8];
        public readonly List<LobbyPairing> CurrentPairings = new List<LobbyPairing>();
        public readonly List<LobbyChatEntry> ChatLog = new List<LobbyChatEntry>();
        public bool IsAvALobby { get; private set; }
        public int FeaturedSeatA { get; private set; }
        public int FeaturedSeatB { get; private set; } = 1;
        public bool FeaturedIsGhost { get; private set; }
        public SharedCardPool Pool { get; private set; }

        private readonly MonoBehaviour _host;
        private readonly Dictionary<int, UnityUnitDef> _byId;
        private readonly List<UnityUnitDef>[] _byCost;
        private readonly Transform _unitsRoot;
        private readonly VfxManager _vfx;
        private readonly ArenaAudioManager _audio;
        private Coroutine _orchestratorCoroutine;
        private int _activeApiRequests;

        public Action OnLobbyStateChanged;

        public LobbyTournamentManager(
            MonoBehaviour host,
            Dictionary<int, UnityUnitDef> byId,
            List<UnityUnitDef>[] byCost,
            Transform unitsRoot,
            VfxManager vfx,
            ArenaAudioManager audio)
        {
            _host = host;
            _byId = byId;
            _byCost = byCost;
            _unitsRoot = unitsRoot;
            _vfx = vfx;
            _audio = audio;
        }

        public void InitializeLobby(bool isAvA, SharedCardPool sharedPool, PvAConfig masterCfg = null)
        {
            CancelAllCoroutines();
            ClearAllActors();
            IsAvALobby = isAvA;
            Pool = sharedPool;
            ChatLog.Clear();
            CurrentPairings.Clear();

            int aiOrdinal = 0;
            int totalAiSeats = isAvA ? 8 : 7;
            for (int i = 0; i < 8; i++)
            {
                bool isHuman = !isAvA && i == 0;
                PvAConfig seatCfg = null;
                string seatName = isHuman ? "你（指挥官）" : SeatNames[i];
                int personaIdx = SeatPersonas[i];
                if (!isHuman && masterCfg != null && !masterCfg.UseOfflineBot)
                {
                    seatCfg = masterCfg.GetLobbySeatConfig(aiOrdinal);
                    personaIdx = seatCfg.PersonaIndex;
                    seatName = masterCfg.GetLobbySeatName(aiOrdinal, totalAiSeats);
                    aiOrdinal++;
                }
                else if (!isHuman)
                {
                    aiOrdinal++;
                }
                var seat = new LobbySeat
                {
                    SeatIndex = i,
                    Name = seatName,
                    IsHuman = isHuman,
                    AccentColor = isHuman ? new Color(0.24f, 0.92f, 0.72f) : SeatColors[i],
                    PersonaIndex = personaIdx,
                    PreferredFaction = SeatFactions[i],
                    SeatApiConfig = seatCfg,
                    EliminatedRound = 0,
                    FinalPlacement = 0,
                    LastOpponentSeat = -1
                };
                if (!isHuman)
                {
                    var bot = new PvABotController(_host, _byId, _byCost, _unitsRoot, _vfx, _audio, teamIndex: i % 2, personaOverride: seat.PersonaIndex);
                    bot.ConfigureLobbySeat(i, seat.Name, seat.AccentColor, seat.PreferredFaction, sharedPool, singleStepApi: true, render3D: false);
                    bot.ResetForNewMatch();
                    int capturedSeat = i;
                    bot.OnTrashTalkUpdated += (line, mood, act) =>
                    {
                        AddChat(seat.Name, seat.AccentColor, line, "公屏", isSystem: false);
                        OnLobbyStateChanged?.Invoke();
                    };
                    bot.OnBoardVisualsChanged += () => OnLobbyStateChanged?.Invoke();
                    seat.Bot = bot;
                }
                Seats[i] = seat;
            }

            AddSystemChat($"8人循环赛开启！共享卡池已初始化（{sharedPool.GetPoolDebugSummary()}）", "1-1");
        }

        public void CancelAllCoroutines()
        {
            if (_orchestratorCoroutine != null && _host != null)
            {
                _host.StopCoroutine(_orchestratorCoroutine);
                _orchestratorCoroutine = null;
            }
            _activeApiRequests = 0;
            for (int i = 0; i < 8; i++)
                Seats[i]?.Bot?.CancelTurnCoroutine();
        }

        public void ClearAllActors()
        {
            for (int i = 0; i < 8; i++)
                Seats[i]?.Bot?.ClearAllActors();
        }

        public void AddSystemChat(string msg, string roundLabel)
        {
            AddChat("赛况播报", new Color(1.00f, 0.84f, 0.34f), msg, roundLabel, true);
        }

        private void AddChat(string speaker, Color col, string msg, string roundLabel, bool isSystem)
        {
            if (string.IsNullOrWhiteSpace(msg)) return;
            // Deduplicate consecutive identical message from same speaker
            if (ChatLog.Count > 0)
            {
                var last = ChatLog[ChatLog.Count - 1];
                if (last.Speaker == speaker && last.Message == msg) return;
            }
            ChatLog.Add(new LobbyChatEntry
            {
                Speaker = speaker,
                SpeakerColor = col,
                Message = msg,
                RoundLabel = roundLabel,
                IsSystem = isSystem
            });
            if (ChatLog.Count > 40) ChatLog.RemoveAt(0);
        }

        public int CountAlive(int humanHp)
        {
            int cnt = 0;
            for (int i = 0; i < 8; i++)
                if (Seats[i] != null && Seats[i].IsAlive(humanHp)) cnt++;
            return cnt;
        }

        public List<LobbySeat> GetSortedStandings(int humanHp, int humanLvl)
        {
            var list = new List<LobbySeat>(8);
            for (int i = 0; i < 8; i++)
                if (Seats[i] != null) list.Add(Seats[i]);
            list.Sort((a, b) =>
            {
                bool aAlive = a.IsAlive(humanHp);
                bool bAlive = b.IsAlive(humanHp);
                if (aAlive != bAlive) return bAlive.CompareTo(aAlive);
                if (!aAlive && !bAlive) return a.FinalPlacement.CompareTo(b.FinalPlacement);
                int hpCmp = b.GetHp(humanHp).CompareTo(a.GetHp(humanHp));
                if (hpCmp != 0) return hpCmp;
                return b.GetLevel(humanLvl).CompareTo(a.GetLevel(humanLvl));
            });
            return list;
        }

        public void GeneratePairings(int round, int humanHp, int preferredFeaturedSeat)
        {
            CurrentPairings.Clear();
            var alive = new List<LobbySeat>();
            for (int i = 0; i < 8; i++)
                if (Seats[i] != null && Seats[i].IsAlive(humanHp)) alive.Add(Seats[i]);
            if (alive.Count <= 1) return;

            // Shuffle so ties break randomly
            for (int i = alive.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                var tmp = alive[i]; alive[i] = alive[j]; alive[j] = tmp;
            }

            var unmatched = new List<LobbySeat>(alive);
            while (unmatched.Count >= 2)
            {
                var a = unmatched[0];
                unmatched.RemoveAt(0);
                int bestIdx = 0;
                int bestPenalty = int.MaxValue;
                for (int i = 0; i < unmatched.Count; i++)
                {
                    var b = unmatched[i];
                    int pen = 0;
                    if (a.LastOpponentSeat == b.SeatIndex) pen += 100;
                    if (b.LastOpponentSeat == a.SeatIndex) pen += 100;
                    if (a.RecentOpponents.Contains(b.SeatIndex)) pen += 15;
                    if (b.RecentOpponents.Contains(a.SeatIndex)) pen += 15;
                    if (pen < bestPenalty) { bestPenalty = pen; bestIdx = i; }
                }
                var opp = unmatched[bestIdx];
                unmatched.RemoveAt(bestIdx);
                RecordOpponent(a, opp.SeatIndex);
                RecordOpponent(opp, a.SeatIndex);
                CurrentPairings.Add(new LobbyPairing { SeatA = a, SeatB = opp, IsGhost = false });
            }

            // Odd survivor fights a ghost copy of a random alive opponent
            if (unmatched.Count == 1)
            {
                var solo = unmatched[0];
                LobbySeat ghostSource = null;
                for (int i = 0; i < alive.Count; i++)
                {
                    if (alive[i].SeatIndex == solo.SeatIndex) continue;
                    ghostSource = alive[i];
                    if (solo.LastOpponentSeat != ghostSource.SeatIndex) break;
                }
                if (ghostSource != null)
                {
                    CurrentPairings.Add(new LobbyPairing { SeatA = solo, SeatB = ghostSource, IsGhost = true });
                }
            }

            // Choose featured 3D stage pairing
            LobbyPairing featured = null;
            if (!IsAvALobby)
            {
                for (int i = 0; i < CurrentPairings.Count; i++)
                {
                    if (CurrentPairings[i].SeatA.IsHuman || (!CurrentPairings[i].IsGhost && CurrentPairings[i].SeatB.IsHuman))
                    {
                        featured = CurrentPairings[i];
                        // Ensure human is SeatA visually (left side)
                        if (featured.SeatB.IsHuman)
                        {
                            var t = featured.SeatA; featured.SeatA = featured.SeatB; featured.SeatB = t;
                        }
                        break;
                    }
                }
            }
            else
            {
                for (int i = 0; i < CurrentPairings.Count; i++)
                {
                    var p = CurrentPairings[i];
                    if (p.SeatA.SeatIndex == preferredFeaturedSeat || p.SeatB.SeatIndex == preferredFeaturedSeat)
                    {
                        featured = p;
                        break;
                    }
                }
            }
            if (featured == null && CurrentPairings.Count > 0) featured = CurrentPairings[0];

            if (featured != null)
            {
                featured.IsFeatured = true;
                FeaturedSeatA = featured.SeatA.SeatIndex;
                FeaturedSeatB = featured.SeatB.SeatIndex;
                FeaturedIsGhost = featured.IsGhost;
            }
            SyncStage3DVisibility();
        }

        public void SwitchFeaturedPairingBySeat(int seatIndex)
        {
            if (!IsAvALobby || CurrentPairings.Count == 0) return;
            for (int i = 0; i < CurrentPairings.Count; i++)
            {
                var p = CurrentPairings[i];
                if (p.SeatA.SeatIndex == seatIndex || p.SeatB.SeatIndex == seatIndex)
                {
                    for (int k = 0; k < CurrentPairings.Count; k++) CurrentPairings[k].IsFeatured = false;
                    p.IsFeatured = true;
                    FeaturedSeatA = p.SeatA.SeatIndex;
                    FeaturedSeatB = p.SeatB.SeatIndex;
                    FeaturedIsGhost = p.IsGhost;
                    SyncStage3DVisibility();
                    OnLobbyStateChanged?.Invoke();
                    return;
                }
            }
        }

        public void SyncStage3DVisibility()
        {
            for (int i = 0; i < 8; i++)
            {
                var s = Seats[i];
                if (s == null || s.IsHuman || s.Bot == null) continue;
                if (s.SeatIndex == FeaturedSeatA && IsAvALobby)
                    s.Bot.SetStageSideAndVisibility(0, render3D: true);
                else if (s.SeatIndex == FeaturedSeatB)
                    s.Bot.SetStageSideAndVisibility(1, render3D: true);
                else
                    s.Bot.SetStageSideAndVisibility(i % 2, render3D: false);
            }
        }

        private static void RecordOpponent(LobbySeat seat, int oppIdx)
        {
            seat.LastOpponentSeat = oppIdx;
            seat.RecentOpponents.Enqueue(oppIdx);
            while (seat.RecentOpponents.Count > 3) seat.RecentOpponents.Dequeue();
        }

        public LobbyPairing GetFeaturedPairing()
        {
            for (int i = 0; i < CurrentPairings.Count; i++)
                if (CurrentPairings[i].IsFeatured) return CurrentPairings[i];
            return CurrentPairings.Count > 0 ? CurrentPairings[0] : null;
        }

        public void StartAllAiPrep(int round, PvAConfig cfg, string humanSnapJson, int humanHp)
        {
            if (_orchestratorCoroutine != null && _host != null)
            {
                _host.StopCoroutine(_orchestratorCoroutine);
                _orchestratorCoroutine = null;
            }
            // Prepare all alive AI shops immediately so pool draws & featured visuals are ready on frame 1
            for (int i = 0; i < 8; i++)
            {
                var s = Seats[i];
                if (s == null || s.IsHuman || s.Bot == null || !s.IsAlive(humanHp)) continue;
                string prevNote = round == 1 ? "第1回合开局" : s.Bot.LastActionSummary;
                s.Bot.PrepareForLobbyPrepPhase(round, prevNote);
            }
            SyncStage3DVisibility();

            if (_host != null && _host.isActiveAndEnabled)
            {
                _orchestratorCoroutine = _host.StartCoroutine(OrchestrateStaggeredPrep(round, cfg, humanSnapJson, humanHp));
            }
            else
            {
                RunAllAiHeuristicImmediate(round, cfg);
            }
        }

        private IEnumerator OrchestrateStaggeredPrep(int round, PvAConfig cfg, string humanSnapJson, int humanHp)
        {
            var aliveSeats = GetSortedStandings(humanHp, 1);
            var topTwoIds = new HashSet<int>();
            for (int i = 0; i < aliveSeats.Count && topTwoIds.Count < 2; i++)
                if (!aliveSeats[i].IsHuman) topTwoIds.Add(aliveSeats[i].SeatIndex);

            var pending = new Queue<LobbySeat>();
            for (int i = 0; i < 8; i++)
            {
                var s = Seats[i];
                if (s != null && !s.IsHuman && s.Bot != null && s.IsAlive(humanHp))
                    pending.Enqueue(s);
            }

            _activeApiRequests = 0;
            while (pending.Count > 0)
            {
                while (_activeApiRequests >= 3) yield return null;
                var seat = pending.Dequeue();
                PvAConfig seatCfg = seat.SeatApiConfig ?? cfg;
                bool allowApi = ShouldSeatUseLiveApi(seatCfg, seat, topTwoIds);
                string oppJson = GetOpponentVisibleJsonForSeat(seat.SeatIndex, humanSnapJson);
                if (allowApi)
                {
                    _activeApiRequests++;
                    _host.StartCoroutine(RunTrackedSeatCoroutine(seat.Bot, round, seatCfg, oppJson, true));
                }
                else
                {
                    seat.Bot.RunHeuristicTurnImmediate(round, seatCfg, seat.Bot.LastActionSummary);
                }
            }

            while (_activeApiRequests > 0) yield return null;
            _orchestratorCoroutine = null;
            OnLobbyStateChanged?.Invoke();
        }

        private IEnumerator RunTrackedSeatCoroutine(PvABotController bot, int round, PvAConfig cfg, string oppJson, bool allowApi)
        {
            yield return bot.RunSinglePrepTurnCoroutine(round, cfg, oppJson, allowApi);
            _activeApiRequests = Mathf.Max(0, _activeApiRequests - 1);
        }

        private bool ShouldSeatUseLiveApi(PvAConfig cfg, LobbySeat seat, HashSet<int> topTwoIds)
        {
            if (cfg == null || !cfg.IsUsingLiveApi()) return false;
            if (cfg.EightPlayerApiMode == 2) return false; // 离线托管
            if (cfg.EightPlayerApiMode == 0) return true;  // 全员 API (default!)
            // 混合省流: featured seats + top 2 alive
            return seat.SeatIndex == FeaturedSeatA || seat.SeatIndex == FeaturedSeatB || topTwoIds.Contains(seat.SeatIndex);
        }

        private string GetOpponentVisibleJsonForSeat(int seatIdx, string humanSnapJson)
        {
            for (int i = 0; i < CurrentPairings.Count; i++)
            {
                var p = CurrentPairings[i];
                if (p.SeatA.SeatIndex == seatIdx)
                    return p.SeatB.IsHuman ? humanSnapJson : p.SeatB.Bot?.BuildVisibleSnapshotJson();
                if (!p.IsGhost && p.SeatB.SeatIndex == seatIdx)
                    return p.SeatA.IsHuman ? humanSnapJson : p.SeatA.Bot?.BuildVisibleSnapshotJson();
            }
            return null;
        }

        public void RunAllAiHeuristicImmediate(int round, PvAConfig cfg)
        {
            for (int i = 0; i < 8; i++)
            {
                var s = Seats[i];
                if (s == null || s.IsHuman || s.Bot == null || s.FinalPlacement != 0) continue;
                s.Bot.RunHeuristicTurnImmediate(round, cfg, s.Bot.LastActionSummary);
            }
            OnLobbyStateChanged?.Invoke();
        }

        public void FinalizeAllBotsForCombat()
        {
            CancelAllCoroutines();
            for (int i = 0; i < 8; i++)
            {
                var s = Seats[i];
                if (s == null || s.IsHuman || s.Bot == null || s.FinalPlacement != 0) continue;
                s.Bot.ForceFinalizePrepImmediately();
                s.Bot.TriggerPrepEndTraits();
            }
        }

        public void ResolveBackgroundPairings(int round, int humanHp)
        {
            string rLabel = StrongholdTraitCatalog.FormatRoundLabel(round);
            for (int i = 0; i < CurrentPairings.Count; i++)
            {
                var p = CurrentPairings[i];
                if (p.IsFeatured) continue;
                if (p.SeatA.IsHuman || p.SeatB.IsHuman) continue;
                var botA = p.SeatA.Bot;
                var botB = p.SeatB.Bot;
                if (botA == null || botB == null) continue;

                var eng = new ArknightsCombatEngine();
                eng.BeginBattle(
                    botA.BuildCombatTeam(), botB.BuildCombatTeam(),
                    null, (s, a, t, x, y, d) => null,
                    botA.TraitStacks, botA.Gold, botA.AddTraitStacks, null,
                    botA.ConsumeStartCannonVolleys(), botA.TotalTradesRun, botA.GetActiveTraitNameSet(),
                    1f, 1f,
                    botB.TraitStacks, botB.Gold, botB.AddTraitStacks,
                    botB.ConsumeStartCannonVolleys(), botB.TotalTradesRun, botB.GetActiveTraitNameSet());
                for (int step = 0; step < 2400 && !eng.IsFinished; step++) eng.Step(0.05f);
                bool aWon = eng.PlayerWon;

                botA.ResolveCombatRound(aWon, aWon ? 0 : eng.SurvivingEnemies, round, eng.GetLastNetherseaZoneCount(0), eng.UrsusGoldLeft);
                if (!p.IsGhost)
                {
                    botB.ResolveCombatRound(!aWon, aWon ? eng.SurvivingAllies : 0, round, eng.GetLastNetherseaZoneCount(1), eng.UrsusGoldRight);
                }

                CheckAndHandleElimination(p.SeatA, p.SeatB.Name, round, rLabel, humanHp);
                if (!p.IsGhost)
                    CheckAndHandleElimination(p.SeatB, p.SeatA.Name, round, rLabel, humanHp);
            }
            OnLobbyStateChanged?.Invoke();
        }

        public void CheckAndHandleElimination(LobbySeat victim, string killerName, int round, string rLabel, int humanHp)
        {
            if (victim == null || victim.IsHuman || victim.Bot == null) return;
            if (victim.FinalPlacement != 0) return;
            if (victim.Bot.Hp > 0) return;

            int aliveBefore = 0;
            for (int i = 0; i < 8; i++)
                if (Seats[i] != null && Seats[i].FinalPlacement == 0 && (Seats[i].IsHuman ? humanHp > 0 : true))
                    aliveBefore++;
            // Placement equals remaining alive count including victim
            victim.FinalPlacement = Mathf.Clamp(aliveBefore, 1, 8);
            victim.EliminatedRound = round;
            victim.Bot.ReturnAllCardsToPoolOnElimination();
            AddSystemChat($"{victim.Name} 被 {killerName} 抬走！第 {victim.FinalPlacement} 名出局，卡牌已回归卡池。", rLabel);
        }

        public void MarkHumanEliminated(int round, string killerName)
        {
            var human = Seats[0];
            if (human == null || !human.IsHuman || human.FinalPlacement != 0) return;
            int aliveCount = 0;
            for (int i = 0; i < 8; i++)
                if (Seats[i] != null && Seats[i].FinalPlacement == 0) aliveCount++;
            human.FinalPlacement = Mathf.Clamp(aliveCount, 1, 8);
            human.EliminatedRound = round;
            AddSystemChat($"你被 {killerName} 淘汰！最终名次：第 {human.FinalPlacement} 名。", StrongholdTraitCatalog.FormatRoundLabel(round));
        }

        public LobbySeat GetLastSurvivorOrLeader(int humanHp)
        {
            var sorted = GetSortedStandings(humanHp, 1);
            return sorted.Count > 0 ? sorted[0] : Seats[0];
        }

        public float[] ComputeEightSeatChampionOdds()
        {
            var odds = new float[8];
            float totalScore = 0f;
            var scores = new float[8];
            for (int i = 0; i < 8; i++)
            {
                var s = Seats[i];
                if (s == null || s.FinalPlacement != 0 || s.Bot == null || s.Bot.Hp <= 0) continue;
                scores[i] = Mathf.Max(20f, s.Bot.ComputePowerScore() * (0.4f + 0.6f * Mathf.Clamp01(s.Bot.Hp / 100f)));
                totalScore += scores[i];
            }
            if (totalScore <= 0.01f) return odds;
            for (int i = 0; i < 8; i++)
            {
                if (scores[i] <= 0f) { odds[i] = 0f; continue; }
                float prob = Mathf.Clamp(scores[i] / totalScore, 0.065f, 0.60f);
                odds[i] = Mathf.Clamp((float)Math.Round(0.95f / prob, 2), 1.60f, 14.0f);
            }
            return odds;
        }

        public void AnswerTopSeatsInterview(PvAConfig cfg, string question, int[] seatIndices, Action<string> onFormatted)
        {
            if (seatIndices == null || seatIndices.Length == 0)
            {
                onFormatted?.Invoke("");
                return;
            }
            var replies = new string[seatIndices.Length];
            int done = 0;
            string ctx = $"8人循环赛共享卡池，剩余存活 {CountAlive(100)} 人";
            for (int i = 0; i < seatIndices.Length; i++)
            {
                int slot = i;
                var seat = Seats[Mathf.Clamp(seatIndices[i], 0, 7)];
                if (seat == null || seat.Bot == null)
                {
                    replies[slot] = "";
                    done++;
                    if (done == seatIndices.Length) onFormatted?.Invoke(string.Join("\n", replies));
                    continue;
                }
                PvAConfig seatCfg = seat.SeatApiConfig ?? cfg;
                seat.Bot.AnswerInterview(seatCfg, question, ctx, ans =>
                {
                    string hex = ColorUtility.ToHtmlStringRGB(seat.AccentColor);
                    replies[slot] = $"<color=#{hex}>【{seat.Name}】</color>：{ans}";
                    done++;
                    if (done == seatIndices.Length) onFormatted?.Invoke(string.Join("\n", replies));
                });
            }
        }
    }
}
