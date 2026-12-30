using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace ArknightsAutoChess
{
    public partial class StrongholdHudBuilder
    {
        // ==================== 8-Player Lobby Events ====================
        public event Action<bool> OnSetEightPlayerLobby;
        public event Action<int> OnLobbySelectSeat;
        public event Action<string, Action<string>> OnLobbyAskInterview;
        public event Action<int, int> OnLobbyConfirmPreMatch;
        public event Action<int, int> OnLobbyCheckpointSwitchSeat;

        // ==================== 8-Player Lobby State ====================
        private bool _lastKnownEightPlayer;
        private GameObject _lobbyHudRoot;
        private GameObject _lobbyFeaturedRedCard;
        private Text _lobbyPoolBadgeText;
        private Text _lobbyTopHeaderText;
        private Text _lobbyTopSubText;
        private Text _lobbyChatBodyText;
        private Text _lobbyRedNameText;
        private Text _lobbyRedHpText;
        private Text _lobbyRedEconText;

        private sealed class LadderRowWidgets
        {
            public GameObject Root;
            public Image Bg;
            public Image Border;
            public Image Accent;
            public Text RankText;
            public Text NameText;
            public Text SubText;
            public Image HpFill;
            public Text HpText;
            public Button Btn;
            public int BoundSeatIndex = -1;
        }
        private readonly LadderRowWidgets[] _ladderRows = new LadderRowWidgets[8];

        // Scout popup (PvA 8P click any seat)
        private GameObject _lobbyScoutModal;
        private Text _lobbyScoutTitleText;
        private Text _lobbyScoutBodyText;

        // 8-Seat AvA Pre-Match Press Conference Modal
        private GameObject _lobby8PreModal;
        private readonly Image[] _l8PreSeatBgs = new Image[8];
        private readonly Image[] _l8PreSeatBorders = new Image[8];
        private readonly Text[] _l8PreSeatLabels = new Text[8];
        private Text _l8PreReplyText;
        private InputField _l8PreQuestionInput;
        private int _l8PreSelectedSeat;
        private int _l8PreStake = 200;
        private readonly Image[] _l8PreStakeBgs = new Image[4];
        private readonly Image[] _l8PreStakeBorders = new Image[4];
        private readonly Text[] _l8PreStakeTexts = new Text[4];

        // 8-Seat AvA Stage-8 Checkpoint Modal
        private GameObject _lobby8CpModal;
        private Text _l8CpTitleText;
        private Text _l8CpCurBetText;
        private readonly Image[] _l8CpSeatBgs = new Image[8];
        private readonly Image[] _l8CpSeatBorders = new Image[8];
        private readonly Text[] _l8CpSeatLabels = new Text[8];
        private readonly Button[] _l8CpSeatBtns = new Button[8];
        private int _l8CpSelectedSeat;
        private int _l8CpStake = 200;
        private readonly Image[] _l8CpStakeBgs = new Image[4];
        private readonly Image[] _l8CpStakeBorders = new Image[4];
        private readonly Text[] _l8CpStakeTexts = new Text[4];
        private Text _l8CpSwitchBtnText;

        // Title compact 1v1 / 8人赛 toggle inside _pvaSummaryRowRoot
        private Image _title1v1Bg, _title1v1Border;
        private Text _title1v1Text;
        private Image _title8pBg, _title8pBorder;
        private Text _title8pText;

        // 8P API mode selector inside PvAConfigModal
        private readonly Image[] _pva8ApiBgs = new Image[3];
        private readonly Image[] _pva8ApiBorders = new Image[3];
        private readonly Text[] _pva8ApiTexts = new Text[3];

        public bool IsLobby8PreMatchModalOpen => _lobby8PreModal != null && _lobby8PreModal.activeSelf;
        public bool IsLobby8CheckpointModalOpen => _lobby8CpModal != null && _lobby8CpModal.activeSelf;

        public void SetEightPlayerLobbyVisible(bool visible, bool showAvARedCard)
        {
            if (_lobbyHudRoot != null) _lobbyHudRoot.SetActive(visible);
            if (_lobbyFeaturedRedCard != null) _lobbyFeaturedRedCard.SetActive(visible && showAvARedCard);
        }

        public void HideAllLobbyModals()
        {
            if (_lobby8PreModal != null) _lobby8PreModal.SetActive(false);
            if (_lobby8CpModal != null) _lobby8CpModal.SetActive(false);
            if (_lobbyScoutModal != null) _lobbyScoutModal.SetActive(false);
        }

        public void OpenLobbyScoutModal(LobbySeat seat, int humanHp, int humanLvl, int humanGold)
        {
            if (seat == null || _lobbyScoutModal == null) return;
            if (_lobbyScoutTitleText != null)
                _lobbyScoutTitleText.text = $"侦查：{seat.Name}  ·  HP {seat.GetHp(humanHp)}  ·  Lv.{seat.GetLevel(humanLvl)}  ·  金币 {seat.GetGold(humanGold)}";
            if (_lobbyScoutBodyText != null)
            {
                if (seat.IsHuman || seat.Bot == null)
                {
                    _lobbyScoutBodyText.text = "这是你自己的阵容！点击右侧任意其他选手可实时侦查其盘面与羁绊。";
                }
                else
                {
                    var sb = new StringBuilder(256);
                    sb.AppendLine($"偏好流派：{seat.PreferredFaction}    ·    状态：{seat.Bot.CurrentStatusLabel}");
                    sb.AppendLine(FormatTopTraitsPlain(seat.Bot));
                    sb.Append("场上单位：");
                    int cnt = 0;
                    foreach (var u in seat.Bot.OwnedUnits)
                    {
                        if (u.IsBench || u.Def == null) continue;
                        if (cnt > 0) sb.Append("、");
                        sb.Append($"{u.Star}★{u.Def.name}");
                        cnt++;
                    }
                    if (cnt == 0) sb.Append("暂未部署");
                    sb.AppendLine();
                    sb.AppendLine($"最新发言：「{seat.Bot.CurrentTrashTalk}」");
                    _lobbyScoutBodyText.text = sb.ToString();
                }
            }
            _lobbyScoutModal.SetActive(true);
        }

        public void OpenLobby8PreMatchModal(LobbyTournamentManager lobby, AvAMatchManager match)
        {
            EnsureBuilt();
            HideAllLobbyModals();
            if (lobby == null || match == null) return;
            _l8PreSelectedSeat = 0;
            _l8PreStake = Mathf.Min(200, Mathf.Max(100, match.Chips));
            float[] odds = lobby.ComputeEightSeatChampionOdds();
            for (int i = 0; i < 8; i++)
            {
                var s = lobby.Seats[i];
                if (s == null || _l8PreSeatLabels[i] == null) continue;
                string pName = PvAConfig.GetPersonaNameByIndex(s.PersonaIndex);
                float o = odds[i] > 0f ? odds[i] : 6.50f;
                _l8PreSeatLabels[i].text = $"{s.Name}\n{s.PreferredFaction} · {pName}\n夺冠赔率 {o:0.00}x";
            }
            if (_l8PreReplyText != null)
                _l8PreReplyText.text = "点击下方【采访热门选手】或输入问题，听听 8 人循环赛各位 AI 选手的赛前宣言！";
            if (_l8PreQuestionInput != null) _l8PreQuestionInput.SetTextWithoutNotify("");
            RefreshLobby8PreMatchVisuals();
            if (_lobby8PreModal != null) _lobby8PreModal.SetActive(true);
        }

        public void OpenLobby8CheckpointModal(int completedRound, LobbyTournamentManager lobby, AvAMatchManager match)
        {
            EnsureBuilt();
            HideAllLobbyModals();
            if (lobby == null || match == null) return;
            _l8CpSelectedSeat = match.ChampionSide >= 0 && match.ChampionSide < 8 ? match.ChampionSide : 0;
            if (lobby.Seats[_l8CpSelectedSeat] == null || lobby.Seats[_l8CpSelectedSeat].FinalPlacement != 0)
            {
                for (int i = 0; i < 8; i++)
                    if (lobby.Seats[i] != null && lobby.Seats[i].FinalPlacement == 0) { _l8CpSelectedSeat = i; break; }
            }
            _l8CpStake = Mathf.Min(200, Mathf.Max(100, match.Chips));
            float[] odds = lobby.ComputeEightSeatChampionOdds();
            if (_l8CpTitleText != null)
                _l8CpTitleText.text = $"循环竞猜中场休息（已完成 {StrongholdTraitCatalog.FormatRoundLabel(completedRound)}）· 是否加注或换押？";
            string curName = match.ChampionSide >= 0 && match.ChampionSide < 8 && lobby.Seats[match.ChampionSide] != null
                ? lobby.Seats[match.ChampionSide].Name : "未下注";
            if (_l8CpCurBetText != null)
                _l8CpCurBetText.text = $"当前冠军注单：{curName}（本金 {match.ChampionTotalStake}，预计返还 {match.ChampionExpectedPayout}）   ·   可用筹码 {match.Chips}   ·   改注退80%";
            for (int i = 0; i < 8; i++)
            {
                var s = lobby.Seats[i];
                if (s == null || _l8CpSeatLabels[i] == null) continue;
                bool alive = s.FinalPlacement == 0 && s.Bot != null && s.Bot.Hp > 0;
                if (alive)
                    _l8CpSeatLabels[i].text = $"{s.Name}\nHP {s.Bot.Hp} · Lv.{s.Bot.Level}\n赔率 {odds[i]:0.00}x";
                else
                    _l8CpSeatLabels[i].text = $"{s.Name}\n已淘汰 (第{s.FinalPlacement}名)\n--";
                if (_l8CpSeatBtns[i] != null) _l8CpSeatBtns[i].interactable = alive;
            }
            RefreshLobby8CheckpointVisuals(lobby);
            if (_lobby8CpModal != null) _lobby8CpModal.SetActive(true);
        }

        public void RefreshLobbyHud(LobbyTournamentManager lobby, int humanHp, int humanLvl, int humanGold, AvAMatchManager avaMatch, bool isAvA)
        {
            if (_lobbyHudRoot == null || lobby == null) return;
            if (_lobbyPoolBadgeText != null && lobby.Pool != null)
                _lobbyPoolBadgeText.text = $"卡池 {lobby.Pool.TotalRemainingCopies()}/{lobby.Pool.TotalMaxCopies()}";

            // Standings ladder
            var sorted = lobby.GetSortedStandings(humanHp, humanLvl);
            for (int i = 0; i < 8; i++)
            {
                var row = _ladderRows[i];
                if (row == null) continue;
                if (i >= sorted.Count) { row.Root.SetActive(false); continue; }
                row.Root.SetActive(true);
                var seat = sorted[i];
                row.BoundSeatIndex = seat.SeatIndex;
                bool alive = seat.IsAlive(humanHp);
                int hp = seat.GetHp(humanHp);
                bool isFeatured = seat.SeatIndex == lobby.FeaturedSeatA || seat.SeatIndex == lobby.FeaturedSeatB;
                bool isChamp = isAvA && avaMatch != null && avaMatch.ChampionSide == seat.SeatIndex;

                row.RankText.text = alive ? $"{i + 1}" : $"#{seat.FinalPlacement}";
                row.NameText.text = (isChamp ? "★" : "") + seat.Name;
                row.NameText.color = alive ? Color.white : new Color(0.50f, 0.56f, 0.64f);
                row.Accent.color = alive ? seat.AccentColor : new Color(0.32f, 0.36f, 0.42f);
                row.HpText.text = alive ? $"{hp}" : "出局";
                row.HpText.color = alive ? (hp <= 25 ? new Color(1f, 0.40f, 0.42f) : Color.white) : new Color(0.60f, 0.42f, 0.44f);
                row.HpFill.rectTransform.anchorMax = new Vector2(alive ? Mathf.Clamp01(hp / 100f) : 0f, 1f);
                row.HpFill.color = alive ? seat.AccentColor : new Color(0.3f, 0.3f, 0.35f);
                string tag = isFeatured ? "⚔ " : "";
                string traitBrief = seat.IsHuman ? $"Lv.{humanLvl}" : $"Lv.{seat.GetLevel(humanLvl)} · {seat.PreferredFaction}";
                row.SubText.text = tag + traitBrief;
                row.Bg.color = isFeatured
                    ? new Color(0.08f, 0.14f, 0.24f, 0.94f)
                    : (alive ? new Color(0.032f, 0.050f, 0.084f, 0.88f) : new Color(0.025f, 0.030f, 0.044f, 0.72f));
                if (row.Border != null)
                    row.Border.color = isChamp ? new Color(1f, 0.82f, 0.28f, 0.85f) : (isFeatured ? new Color(0.34f, 0.84f, 1f, 0.72f) : new Color(1f, 1f, 1f, 0.12f));
            }

            // Top-left featured summary + 8P public chat log
            var feat = lobby.GetFeaturedPairing();
            if (feat != null)
            {
                if (_lobbyTopHeaderText != null)
                {
                    string gTag = feat.IsGhost ? " [幽灵]" : "";
                    _lobbyTopHeaderText.text = isAvA
                        ? $"焦点战：{feat.SeatA.Name} vs {feat.SeatB.Name}{gTag}"
                        : $"本轮对手：{feat.SeatB.Name}{gTag}";
                }
                if (_lobbyTopSubText != null)
                {
                    var bSeat = isAvA ? feat.SeatA : feat.SeatB;
                    if (bSeat != null && bSeat.Bot != null)
                        _lobbyTopSubText.text = $"HP {bSeat.Bot.Hp} · Lv.{bSeat.Bot.Level} · 金 {bSeat.Bot.Gold} · {bSeat.Bot.CurrentStatusLabel}";
                }
            }

            if (_lobbyChatBodyText != null)
            {
                int start = Mathf.Max(0, lobby.ChatLog.Count - 6);
                var sb = new StringBuilder(512);
                for (int i = start; i < lobby.ChatLog.Count; i++)
                {
                    var e = lobby.ChatLog[i];
                    if (sb.Length > 0) sb.Append('\n');
                    string hex = ColorUtility.ToHtmlStringRGB(e.SpeakerColor);
                    if (e.IsSystem)
                        sb.Append($"<color=#{hex}>[{e.RoundLabel}] {e.Message}</color>");
                    else
                        sb.Append($"<color=#{hex}>{e.Speaker}</color>：{e.Message}");
                }
                _lobbyChatBodyText.text = sb.ToString();
            }

            // Featured Right/Red card below standings ladder (AvA 8P only)
            if (isAvA && avaMatch != null && _avaChampSummaryText != null && avaMatch.ChampionSide >= 0 && avaMatch.ChampionSide < 8 && lobby.Seats[avaMatch.ChampionSide] != null)
            {
                var cs = lobby.Seats[avaMatch.ChampionSide];
                string hex = ColorUtility.ToHtmlStringRGB(cs.AccentColor);
                _avaChampSummaryText.text = $"冠军注：<color=#{hex}>{cs.Name}</color> {avaMatch.ChampionTotalStake} (预计 {avaMatch.ChampionExpectedPayout})";
            }
            if (isAvA && feat != null && _lobbyFeaturedRedCard != null && _lobbyFeaturedRedCard.activeSelf && feat.SeatB.Bot != null)
            {
                var rb = feat.SeatB.Bot;
                if (_lobbyRedNameText != null) _lobbyRedNameText.text = $"右方 · {feat.SeatB.Name}{(feat.IsGhost ? "(幽灵)" : "")}";
                if (_lobbyRedHpText != null) _lobbyRedHpText.text = $"HP {rb.Hp}";
                if (_lobbyRedEconText != null) _lobbyRedEconText.text = $"Lv.{rb.Level} · 金 {rb.Gold} · {FormatTopTraitsPlain(rb)}";
            }
        }

        // ==================== Build In-Game 8P Lobby UI ====================
        private void BuildLobby8UI(Transform root)
        {
            _lobbyHudRoot = new GameObject("Lobby8HudRoot");
            _lobbyHudRoot.transform.SetParent(root, false);
            StretchFull(_lobbyHudRoot);

            // 1. Top-Left: Featured Match Header + 8-Player Public Chat & Elimination Feed (316 x 268)
            var chatCard = CreatePanel(_lobbyHudRoot.transform, "Lobby8ChatCard", new Color(0.030f, 0.048f, 0.082f, 0.86f), 10f);
            SetAnchoredRect(chatCard, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -68f), new Vector2(316f, 268f));
            AddGlassBorder(chatCard, new Color(0.98f, 0.78f, 0.28f, 0.48f), 10f);
            var chAcc = CreateFlatPanel(chatCard.transform, "TopAcc", new Color(0.98f, 0.78f, 0.28f, 0.90f));
            SetAnchoredRect(chAcc, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(-24f, 2f));

            _lobbyTopHeaderText = CreateText(chatCard.transform, "Header", "8人循环赛 · 公屏频道", 13, new Color(0.98f, 0.84f, 0.42f), TextAnchor.MiddleLeft, FontStyle.Bold);
            _lobbyTopHeaderText.resizeTextForBestFit = true; _lobbyTopHeaderText.resizeTextMinSize = 11; _lobbyTopHeaderText.resizeTextMaxSize = 13;
            SetAnchoredRect(_lobbyTopHeaderText.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(-24f, 22f));

            _lobbyTopSubText = CreateText(chatCard.transform, "Sub", "HP 100 · Lv.1 · 金 1", 11, new Color(0.68f, 0.86f, 0.98f), TextAnchor.MiddleLeft, FontStyle.Normal);
            SetAnchoredRect(_lobbyTopSubText.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -31f), new Vector2(-24f, 18f));

            var cSep = CreateFlatPanel(chatCard.transform, "Sep", new Color(1f, 1f, 1f, 0.12f));
            SetAnchoredRect(cSep, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -52f), new Vector2(-24f, 1f));

            _lobbyChatBodyText = CreateText(chatCard.transform, "ChatBody", "", 11, new Color(0.92f, 0.95f, 0.98f), TextAnchor.LowerLeft, FontStyle.Normal);
            _lobbyChatBodyText.supportRichText = true;
            _lobbyChatBodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _lobbyChatBodyText.verticalOverflow = VerticalWrapMode.Truncate;
            _lobbyChatBodyText.lineSpacing = 1.18f;
            SetAnchoredRect(_lobbyChatBodyText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -21f), new Vector2(-24f, -74f));

            // 2. Top-Right: 8-Player Standings Ladder (272 x 404)
            var ladder = CreatePanel(_lobbyHudRoot.transform, "Lobby8Standings", new Color(0.028f, 0.044f, 0.078f, 0.88f), 10f);
            SetAnchoredRect(ladder, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -68f), new Vector2(272f, 404f));
            AddGlassBorder(ladder, new Color(0.28f, 0.80f, 1.00f, 0.46f), 10f);

            var lHdr = CreateText(ladder.transform, "Title", "8人循环赛排行", 14, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(lHdr.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -10f), new Vector2(130f, 22f));
            _lobbyPoolBadgeText = CreateText(ladder.transform, "PoolBadge", "卡池 --/--", 11, new Color(0.32f, 0.92f, 0.72f), TextAnchor.MiddleRight, FontStyle.Bold);
            SetAnchoredRect(_lobbyPoolBadgeText.gameObject, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-10f, -10f), new Vector2(118f, 22f));

            for (int i = 0; i < 8; i++)
            {
                var rw = new LadderRowWidgets();
                _ladderRows[i] = rw;
                var rowGo = CreatePanel(ladder.transform, $"Row_{i}", new Color(0.032f, 0.050f, 0.084f, 0.88f), 6f);
                SetAnchoredRect(rowGo, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f - i * 44f), new Vector2(252f, 39f));
                rw.Root = rowGo;
                rw.Bg = rowGo.GetComponent<Image>();
                rw.Border = AddGlassBorder(rowGo, new Color(1f, 1f, 1f, 0.12f), 6f);
                rw.Btn = rowGo.AddComponent<Button>();
                rw.Btn.targetGraphic = rw.Bg;
                ApplyButtonStyle(rw.Btn);
                int rowIdx = i;
                rw.Btn.onClick.AddListener(() => { if (_ladderRows[rowIdx].BoundSeatIndex >= 0) OnLobbySelectSeat?.Invoke(_ladderRows[rowIdx].BoundSeatIndex); });

                var acc = CreateFlatPanel(rowGo.transform, "Acc", Color.cyan);
                SetAnchoredRect(acc, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(4f, 0f), new Vector2(3f, 26f));
                rw.Accent = acc.GetComponent<Image>();

                rw.RankText = CreateText(rowGo.transform, "Rank", $"{i + 1}", 13, new Color(0.98f, 0.84f, 0.42f), TextAnchor.MiddleCenter, FontStyle.Bold);
                SetAnchoredRect(rw.RankText.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(22f, 26f));

                rw.NameText = CreateText(rowGo.transform, "Name", "选手", 12, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
                SetAnchoredRect(rw.NameText.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(34f, -3f), new Vector2(150f, 18f));

                rw.SubText = CreateText(rowGo.transform, "Sub", "Lv.1", 10, new Color(0.68f, 0.80f, 0.92f), TextAnchor.MiddleLeft, FontStyle.Normal);
                SetAnchoredRect(rw.SubText.gameObject, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(34f, 3f), new Vector2(150f, 14f));

                rw.HpText = CreateText(rowGo.transform, "Hp", "100", 13, Color.white, TextAnchor.MiddleRight, FontStyle.Bold);
                SetAnchoredRect(rw.HpText.gameObject, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-8f, 4f), new Vector2(50f, 20f));

                var track = CreatePanel(rowGo.transform, "HpTrack", new Color(0.01f, 0.02f, 0.04f, 0.9f), 2f);
                SetAnchoredRect(track, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-8f, 5f), new Vector2(52f, 4f));
                var fill = new GameObject("Fill"); fill.transform.SetParent(track.transform, false);
                var frt = fill.AddComponent<RectTransform>(); frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one; frt.offsetMin = Vector2.zero; frt.offsetMax = Vector2.zero;
                rw.HpFill = fill.AddComponent<Image>(); rw.HpFill.sprite = _whiteSprite; rw.HpFill.color = Color.cyan;
            }

            // 3. Featured Right/Red compact card below ladder (for AvA 8P)
            _lobbyFeaturedRedCard = CreatePanel(_lobbyHudRoot.transform, "Lobby8FeaturedRed", new Color(0.055f, 0.028f, 0.046f, 0.90f), 9f);
            SetAnchoredRect(_lobbyFeaturedRedCard, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -480f), new Vector2(272f, 76f));
            AddGlassBorder(_lobbyFeaturedRedCard, new Color(0.98f, 0.40f, 0.36f, 0.58f), 9f);
            _lobbyRedNameText = CreateText(_lobbyFeaturedRedCard.transform, "Name", "右方选手", 13, new Color(1.00f, 0.62f, 0.56f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(_lobbyRedNameText.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -9f), new Vector2(-24f, 20f));
            _lobbyRedHpText = CreateText(_lobbyFeaturedRedCard.transform, "Hp", "HP 100", 14, Color.white, TextAnchor.MiddleRight, FontStyle.Bold);
            SetAnchoredRect(_lobbyRedHpText.gameObject, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-12f, -9f), new Vector2(78f, 20f));
            _lobbyRedEconText = CreateText(_lobbyFeaturedRedCard.transform, "Econ", "Lv.1 · 金 1", 11, new Color(0.92f, 0.86f, 0.90f), TextAnchor.UpperLeft, FontStyle.Normal);
            _lobbyRedEconText.horizontalOverflow = HorizontalWrapMode.Wrap;
            SetAnchoredRect(_lobbyRedEconText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -14f), new Vector2(-24f, -34f));
            _lobbyFeaturedRedCard.SetActive(false);

            // 4. Scout popup
            _lobbyScoutModal = CreatePanel(root, "LobbyScoutModal", new Color(0.025f, 0.044f, 0.080f, 0.96f), 10f);
            SetAnchoredRect(_lobbyScoutModal, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -196f), new Vector2(490f, 174f));
            AddGlassBorder(_lobbyScoutModal, new Color(0.32f, 0.84f, 1f, 0.62f), 10f);
            _lobbyScoutTitleText = CreateText(_lobbyScoutModal.transform, "Title", "侦查", 14, new Color(0.42f, 0.92f, 1f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(_lobbyScoutTitleText.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(-36f, -10f), new Vector2(-92f, 24f));
            var scClose = CreateTacticalButton(_lobbyScoutModal.transform, "Close", new Color(0.18f, 0.08f, 0.12f, 0.95f), new Color(0.96f, 0.40f, 0.42f, 0.65f), Color.white, 6f, out _, out _, out _);
            SetAnchoredRect(scClose.gameObject, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-10f, -8f), new Vector2(62f, 26f));
            var scLbl = CreateText(scClose.transform, "Label", "关闭", 12, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(scLbl.gameObject);
            scClose.onClick.AddListener(() => _lobbyScoutModal.SetActive(false));
            _lobbyScoutBodyText = CreateText(_lobbyScoutModal.transform, "Body", "", 13, Color.white, TextAnchor.UpperLeft, FontStyle.Normal);
            _lobbyScoutBodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _lobbyScoutBodyText.lineSpacing = 1.32f;
            SetAnchoredRect(_lobbyScoutBodyText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -16f), new Vector2(-28f, -46f));
            _lobbyScoutModal.SetActive(false);

            BuildLobby8PreMatchModal(root);
            BuildLobby8CheckpointModal(root);
            _lobbyHudRoot.SetActive(false);
        }

        private void BuildLobby8PreMatchModal(Transform parent)
        {
            _lobby8PreModal = CreatePanel(parent, "Lobby8PreMatchModal", new Color(0.008f, 0.015f, 0.032f, 0.86f));
            StretchFull(_lobby8PreModal);
            _lobby8PreModal.GetComponent<Image>().raycastTarget = true;

            var card = CreatePanel(_lobby8PreModal.transform, "Card", new Color(0.030f, 0.050f, 0.090f, 0.98f), 14f);
            SetAnchoredRect(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(980f, 650f));
            AddGlassBorder(card, new Color(0.98f, 0.76f, 0.28f, 0.62f), 14f);

            var title = CreateText(card.transform, "Title", "循环竞猜模式 · 赛前发布会与总冠军竞猜（共享卡池）", 24, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(title.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(-48f, 34f));
            var sub = CreateText(card.transform, "Sub", "选择你看好夺冠的 AI 选手，可先向热门选手提问打探思路；每 8 回合中场可加注或换押其他存活选手！", 13, new Color(0.72f, 0.86f, 0.96f), TextAnchor.MiddleCenter, FontStyle.Normal);
            SetAnchoredRect(sub.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -54f), new Vector2(-48f, 22f));

            // 2 x 4 grid of contestants
            for (int i = 0; i < 8; i++)
            {
                int seatIdx = i;
                int row = i / 4;
                int col = i % 4;
                var b = CreateSegmentedButton(card.transform, $"PreSeat_{i}", $"{i + 1}号", new Vector2(28f + col * 234f, -88f - row * 94f), new Vector2(222f, 84f), out _l8PreSeatBgs[i], out _l8PreSeatBorders[i], out _l8PreSeatLabels[i]);
                _l8PreSeatLabels[i].fontSize = 13;
                _l8PreSeatLabels[i].lineSpacing = 1.25f;
                b.onClick.AddListener(() => { _l8PreSelectedSeat = seatIdx; RefreshLobby8PreMatchVisuals(); });
            }

            // Interview reply box
            var rBox = CreatePanel(card.transform, "ReplyBox", new Color(0.018f, 0.032f, 0.060f, 0.96f), 9f);
            SetAnchoredRect(rBox, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -284f), new Vector2(-56f, 126f));
            AddGlassBorder(rBox, new Color(0.32f, 0.72f, 0.94f, 0.36f), 9f);
            _l8PreReplyText = CreateText(rBox.transform, "Body", "", 13, new Color(0.92f, 0.96f, 1f), TextAnchor.UpperLeft, FontStyle.Normal);
            _l8PreReplyText.supportRichText = true;
            _l8PreReplyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _l8PreReplyText.lineSpacing = 1.32f;
            SetAnchoredRect(_l8PreReplyText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-28f, -20f));

            // Question input + ask button
            var qBox = CreatePanel(card.transform, "QBox", new Color(0.016f, 0.028f, 0.052f, 0.98f), 7f);
            SetAnchoredRect(qBox, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -424f), new Vector2(736f, 40f));
            AddGlassBorder(qBox, new Color(0.36f, 0.68f, 0.90f, 0.50f), 7f);
            var qPh = CreateText(qBox.transform, "Ph", "输入问题采访热门选手（如：你们会互相卡乌萨斯吗？）…", 13, new Color(0.48f, 0.60f, 0.72f), TextAnchor.MiddleLeft, FontStyle.Italic);
            StretchFull(qPh.gameObject); qPh.rectTransform.offsetMin = new Vector2(12f, 2f); qPh.rectTransform.offsetMax = new Vector2(-12f, -2f);
            var qTxt = CreateText(qBox.transform, "Text", "", 14, Color.white, TextAnchor.MiddleLeft, FontStyle.Normal);
            StretchFull(qTxt.gameObject); qTxt.rectTransform.offsetMin = new Vector2(12f, 2f); qTxt.rectTransform.offsetMax = new Vector2(-12f, -2f);
            _l8PreQuestionInput = qBox.AddComponent<InputField>();
            _l8PreQuestionInput.textComponent = qTxt; _l8PreQuestionInput.placeholder = qPh; _l8PreQuestionInput.lineType = InputField.LineType.SingleLine;

            var askBtn = CreateTacticalButton(card.transform, "AskBtn", new Color(0.10f, 0.28f, 0.42f, 0.98f), new Color(0.34f, 0.84f, 1f, 0.74f), Color.white, 7f, out _, out _, out _);
            SetAnchoredRect(askBtn.gameObject, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -424f), new Vector2(174f, 40f));
            var aLbl = CreateText(askBtn.transform, "Label", "采访热门选手", 14, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(aLbl.gameObject);
            askBtn.onClick.AddListener(() =>
            {
                string q = _l8PreQuestionInput != null && !string.IsNullOrWhiteSpace(_l8PreQuestionInput.text)
                    ? _l8PreQuestionInput.text.Trim()
                    : "你们这把打算怎么吃鸡？";
                if (_l8PreReplyText != null) _l8PreReplyText.text = "选手们正在思考回应中…";
                OnLobbyAskInterview?.Invoke(q, res => { if (_l8PreReplyText != null) _l8PreReplyText.text = res; });
            });

            // Stake presets
            for (int i = 0; i < 4; i++)
            {
                int sv = ChampStakePresets[i];
                var sb = CreateSegmentedButton(card.transform, $"L8Stake_{i}", $"押 {sv} 筹码", new Vector2(160f + i * 170f, -490f), new Vector2(154f, 38f), out _l8PreStakeBgs[i], out _l8PreStakeBorders[i], out _l8PreStakeTexts[i]);
                sb.onClick.AddListener(() => { _l8PreStake = sv; RefreshLobby8PreMatchVisuals(); });
            }

            var goBtn = CreateTacticalButton(card.transform, "Start8PBtn", new Color(0.05f, 0.38f, 0.28f, 0.98f), new Color(0.24f, 0.92f, 0.72f, 0.90f), Color.white, 10f, out _, out _, out _);
            SetAnchoredRect(goBtn.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(400f, 52f));
            var gLbl = CreateText(goBtn.transform, "Label", "锁定总冠军注单 · 8人赛开战！", 17, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(gLbl.gameObject);
            goBtn.onClick.AddListener(() =>
            {
                _lobby8PreModal.SetActive(false);
                OnLobbyConfirmPreMatch?.Invoke(_l8PreSelectedSeat, _l8PreStake);
            });
            _lobby8PreModal.SetActive(false);
        }

        private void RefreshLobby8PreMatchVisuals()
        {
            for (int i = 0; i < 8; i++)
                StyleSegment(_l8PreSeatBgs[i], _l8PreSeatBorders[i], _l8PreSeatLabels[i], _l8PreSelectedSeat == i, new Color(0.98f, 0.78f, 0.28f));
            for (int i = 0; i < 4; i++)
                StyleSegment(_l8PreStakeBgs[i], _l8PreStakeBorders[i], _l8PreStakeTexts[i], _l8PreStake == ChampStakePresets[i], new Color(0.98f, 0.78f, 0.28f));
        }

        private void BuildLobby8CheckpointModal(Transform parent)
        {
            _lobby8CpModal = CreatePanel(parent, "Lobby8CheckpointModal", new Color(0.008f, 0.015f, 0.032f, 0.86f));
            StretchFull(_lobby8CpModal);
            _lobby8CpModal.GetComponent<Image>().raycastTarget = true;

            var card = CreatePanel(_lobby8CpModal.transform, "Card", new Color(0.030f, 0.050f, 0.090f, 0.98f), 14f);
            SetAnchoredRect(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(940f, 540f));
            AddGlassBorder(card, new Color(0.98f, 0.76f, 0.28f, 0.62f), 14f);

            _l8CpTitleText = CreateText(card.transform, "Title", "8人赛中场休息 · 是否加注或换押？", 24, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(_l8CpTitleText.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(-48f, 34f));
            _l8CpCurBetText = CreateText(card.transform, "CurBet", "", 14, new Color(0.98f, 0.86f, 0.48f), TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(_l8CpCurBetText.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -58f), new Vector2(-48f, 24f));

            for (int i = 0; i < 8; i++)
            {
                int seatIdx = i;
                int row = i / 4;
                int col = i % 4;
                var b = CreateSegmentedButton(card.transform, $"CpSeat_{i}", $"{i + 1}号", new Vector2(28f + col * 224f, -104f - row * 102f), new Vector2(212f, 90f), out _l8CpSeatBgs[i], out _l8CpSeatBorders[i], out _l8CpSeatLabels[i]);
                _l8CpSeatLabels[i].fontSize = 13;
                _l8CpSeatLabels[i].lineSpacing = 1.28f;
                _l8CpSeatBtns[i] = b;
                b.onClick.AddListener(() => { _l8CpSelectedSeat = seatIdx; RefreshLobby8CheckpointVisuals(null); });
            }

            for (int i = 0; i < 4; i++)
            {
                int sv = ChampStakePresets[i];
                var sb = CreateSegmentedButton(card.transform, $"CpL8Stake_{i}", $"金额 {sv}", new Vector2(148f + i * 165f, -338f), new Vector2(150f, 38f), out _l8CpStakeBgs[i], out _l8CpStakeBorders[i], out _l8CpStakeTexts[i]);
                sb.onClick.AddListener(() => { _l8CpStake = sv; RefreshLobby8CheckpointVisuals(null); });
            }

            var keepBtn = CreateTacticalButton(card.transform, "Keep", new Color(0.10f, 0.22f, 0.34f, 0.96f), new Color(0.56f, 0.78f, 0.96f, 0.65f), Color.white, 9f, out _, out _, out _);
            SetAnchoredRect(keepBtn.gameObject, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(28f, 34f), new Vector2(276f, 54f));
            var kl = CreateText(keepBtn.transform, "Label", "维持原注 · 继续下一阶段", 15, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(kl.gameObject);
            keepBtn.onClick.AddListener(() => { _lobby8CpModal.SetActive(false); OnAvACheckpointKeep?.Invoke(); });

            var addBtn = CreateTacticalButton(card.transform, "Add", new Color(0.05f, 0.38f, 0.28f, 0.98f), new Color(0.24f, 0.92f, 0.72f, 0.88f), Color.white, 9f, out _, out _, out _);
            SetAnchoredRect(addBtn.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(276f, 54f));
            var al = CreateText(addBtn.transform, "Label", "加注当前冠军选手", 16, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(al.gameObject);
            addBtn.onClick.AddListener(() => { _lobby8CpModal.SetActive(false); OnAvACheckpointAdd?.Invoke(_l8CpStake); });

            var swBtn = CreateTacticalButton(card.transform, "Switch", new Color(0.52f, 0.16f, 0.18f, 0.98f), new Color(0.98f, 0.44f, 0.42f, 0.86f), Color.white, 9f, out _, out _, out _);
            SetAnchoredRect(swBtn.gameObject, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 34f), new Vector2(276f, 54f));
            _l8CpSwitchBtnText = CreateText(swBtn.transform, "Label", "反手换押选中选手", 15, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(_l8CpSwitchBtnText.gameObject);
            swBtn.onClick.AddListener(() => { _lobby8CpModal.SetActive(false); OnLobbyCheckpointSwitchSeat?.Invoke(_l8CpSelectedSeat, _l8CpStake); });

            _lobby8CpModal.SetActive(false);
        }

        private void RefreshLobby8CheckpointVisuals(LobbyTournamentManager lobby)
        {
            for (int i = 0; i < 8; i++)
                StyleSegment(_l8CpSeatBgs[i], _l8CpSeatBorders[i], _l8CpSeatLabels[i], _l8CpSelectedSeat == i, new Color(0.98f, 0.78f, 0.28f));
            for (int i = 0; i < 4; i++)
                StyleSegment(_l8CpStakeBgs[i], _l8CpStakeBorders[i], _l8CpStakeTexts[i], _l8CpStake == ChampStakePresets[i], new Color(0.98f, 0.78f, 0.28f));
            if (_l8CpSwitchBtnText != null && lobby != null && lobby.Seats[_l8CpSelectedSeat] != null)
                _l8CpSwitchBtnText.text = $"反手换押 {lobby.Seats[_l8CpSelectedSeat].Name}";
        }
    }
}
