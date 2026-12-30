using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ArknightsAutoChess
{
    public partial class StrongholdHudBuilder
    {
        // ==================== AvA Events ====================
        public event Action<int> OnSetGameMode; // 0=PvE, 1=PvA, 2=AvA
        public event Action<string, Action<string, string>> OnAvAAskStrategy;
        public event Action<int, int> OnAvAConfirmPreMatch;
        public event Action<int, int> OnAvASetRoundBet;
        public event Action OnAvAClaimBailout;
        public event Action<string, int> OnAvATriggerIntervention;
        public event Action OnAvACheckpointKeep;
        public event Action<int> OnAvACheckpointAdd;
        public event Action<int, int> OnAvACheckpointSwitch;
        public event Action<int> OnAvAChangeSupportSide;
        public event Action<int, string> OnAvASendSpectatorMessage;

        // ==================== AvA State ====================
        private int _lastKnownGameMode; // 0=PvE, 1=PvA, 2=AvA
        private GameObject _avaHudRoot;
        private GameObject _avaBottomDeckRoot;
        private GameObject _avaRoastBarRoot;
        private GameObject _avaFpDeckRoot;
        private GameObject _avaPreMatchModal;
        private GameObject _avaCheckpointModal;

        // Directed Roast Bar refs
        private int _avaRoastTargetSide;
        private Image _avaRoastLeftBg, _avaRoastLeftBorder;
        private Text _avaRoastLeftText;
        private Image _avaRoastRightBg, _avaRoastRightBorder;
        private Text _avaRoastRightText;
        private InputField _avaRoastInput;
        private Button _avaRoastSendBtn;

        // First-Person POV & Step-by-Step Operation Demo refs
        private bool _avaFpActive;
        private int _avaFpSide;
        private int _avaFpStepCursor;
        private int _avaFpLastRound = -1;
        private readonly PvABotController[] _avaCachedBots = new PvABotController[2];
        private Image _avaFpDeckBorder;
        private Text _avaFpHeaderText;
        private Text _avaFpStatsText;
        private Text _avaFpStepTitleText;
        private Text _avaFpStepDescText;
        private Button _avaFpDemoStepBtn;
        private Text _avaFpDemoStepBtnText;
        private GameObject _avaFpDoneBtnRow;
        private Text _avaFpDoneSwitchText;
        private Text _avaFpRosterText;
        private readonly GameObject[] _avaFpSlotRoots = new GameObject[5];
        private readonly Image[] _avaFpSlotBorders = new Image[5];
        private readonly Image[] _avaFpSlotTopBars = new Image[5];
        private readonly RawImage[] _avaFpSlotAvatars = new RawImage[5];
        private readonly Text[] _avaFpSlotNames = new Text[5];
        private readonly Text[] _avaFpSlotCosts = new Text[5];
        private readonly Text[] _avaFpSlotTags = new Text[5];
        private readonly GameObject[] _avaFpSlotSoldOverlays = new GameObject[5];
        private readonly GameObject[] _avaFpSlotHlBadges = new GameObject[5];
        private readonly GameObject[] _avaFpSlotEmptyLabels = new GameObject[5];

        public bool IsAvAFirstPersonActive => _avaFpActive;

        // Dual side card holder
        private sealed class AvASideWidgets
        {
            public GameObject CardRoot;
            public Text NameText;
            public Image StatusDot;
            public Text StatusText;
            public Text HpText;
            public Image HpFill;
            public Image HpGhost;
            public Text DmgFloat;
            public Text EconText;
            public Text ActionText;
            public GameObject BubbleRoot;
            public CanvasGroup BubbleGroup;
            public Text TalkText;
            public float BubbleHideTimer;
            public GameObject TraitsPanelRoot;
            public Transform TraitsGridRoot;
            public readonly List<GameObject> TraitOrbItems = new List<GameObject>();
            public string LastTraitsSig = "";
            public float TargetRatio = 1f;
            public float GhostRatio = 1f;
            public float FloatTimer;
            public string FullTalk = "";
            public int ShownChars;
            public float TypeAccum;
            public int LastSeq = -1;
            public float PulsePhase;
        }
        private const float AvABubbleVisibleDuration = 9.0f;
        private const float AvABubbleFadeDuration = 0.8f;
        private readonly AvASideWidgets[] _avaSideWidgets = new AvASideWidgets[2];

        // Bottom Spectator Deck refs
        private Text _avaChipsText;
        private Text _avaProfitText;
        private Text _avaWinRateText;
        private Text _avaChampSummaryText;
        private Button _avaBailoutBtn;

        private Text _avaRoundPromptText;
        private Text _avaRoundOddsBlueText;
        private Text _avaRoundOddsRedText;
        private Image _avaPickBlueBg, _avaPickBlueBorder;
        private Text _avaPickBlueText;
        private Image _avaPickRedBg, _avaPickRedBorder;
        private Text _avaPickRedText;
        private Image _avaPickPassBg, _avaPickPassBorder;
        private Text _avaPickPassText;
        private int _avaRoundStakePreset = 100;
        private readonly Image[] _avaStakeBgs = new Image[5];
        private readonly Image[] _avaStakeBorders = new Image[5];
        private readonly Text[] _avaStakeTexts = new Text[5];
        private Text _avaRoundBetStatusText;

        private Text _avaIntervHeaderText;
        private Text _avaIntervRemainText;
        private Button _avaSupBlueBtn;
        private Image _avaSupBlueBg, _avaSupBlueBorder;
        private Text _avaSupBlueText;
        private Button _avaSupRedBtn;
        private Image _avaSupRedBg, _avaSupRedBorder;
        private Text _avaSupRedText;
        private readonly Button[] _avaIntervBtns = new Button[6];
        private readonly string[] _avaIntervIds =
        {
            AvAMatchManager.IntervStimMoney,
            AvAMatchManager.IntervBoostStacks,
            AvAMatchManager.IntervBattleStim,
            AvAMatchManager.IntervTaxAudit,
            AvAMatchManager.IntervLightning,
            AvAMatchManager.IntervFrostWave
        };
        private int _avaCachedSupportSide;
        private int _avaCachedChips = AvAMatchManager.StartingChips;
        private float _avaCachedBlueRoundOdds = 1.90f;
        private float _avaCachedRedRoundOdds = 1.90f;
        private string _avaCachedLeftName = "AI 01";
        private string _avaCachedRightName = "AI 02";

        // Pre-Match Press Conference & Champion Bet Modal refs
        private Text _avaPreBlueHdrText;
        private Text _avaPreRedHdrText;
        private Text _avaPreBlueReplyText;
        private Text _avaPreRedReplyText;
        private Text _avaPreOddsText;
        private InputField _avaPreQuestionInput;
        private Button _avaPreAskBtn;
        private int _avaPreChampSide; // 0 blue, 1 red
        private int _avaPreChampStake = 200;
        private Image _avaPreBlueBg, _avaPreBlueBorder;
        private Text _avaPreBlueText;
        private Image _avaPreRedBg, _avaPreRedBorder;
        private Text _avaPreRedText;
        private readonly Image[] _avaPreStakeBgs = new Image[4];
        private readonly Image[] _avaPreStakeBorders = new Image[4];
        private readonly Text[] _avaPreStakeTexts = new Text[4];
        private static readonly int[] ChampStakePresets = { 100, 200, 300, 500 };

        // Every-8-Round Checkpoint Modal refs
        private Text _avaCpTitleText;
        private Text _avaCpBlueStatsText;
        private Text _avaCpRedStatsText;
        private Text _avaCpCurBetText;
        private Text _avaCpOddsText;
        private Text _avaCpBlueReplyText;
        private Text _avaCpRedReplyText;
        private InputField _avaCpQuestionInput;
        private int _avaCpStake = 200;
        private readonly Image[] _avaCpStakeBgs = new Image[4];
        private readonly Image[] _avaCpStakeBorders = new Image[4];
        private readonly Text[] _avaCpStakeTexts = new Text[4];
        private Text _avaCpSwitchBtnText;
        private int _avaCpCurrentSide;

        // Title mode selector refs for 3 buttons (PvE / PvA / AvA)
        private Image _modeAvABg;
        private Image _modeAvABorder;
        private Text _modeAvAText;

        // AvA Persona quick selectors inside PvA Config Modal
        private readonly Image[] _avaCfgBluePersonaBgs = new Image[3];
        private readonly Image[] _avaCfgBluePersonaBorders = new Image[3];
        private readonly Text[] _avaCfgBluePersonaTexts = new Text[3];
        private readonly Image[] _avaCfgRedPersonaBgs = new Image[3];
        private readonly Image[] _avaCfgRedPersonaBorders = new Image[3];
        private readonly Text[] _avaCfgRedPersonaTexts = new Text[3];

        public bool IsAvAPreMatchModalOpen => _avaPreMatchModal != null && _avaPreMatchModal.activeSelf;
        public bool IsAvACheckpointModalOpen => _avaCheckpointModal != null && _avaCheckpointModal.activeSelf;

        public void SetAvAHudVisible(bool visible)
        {
            if (_avaHudRoot != null) _avaHudRoot.SetActive(visible);
            if (!visible) CloseAvAFirstPerson();
        }

        public void OpenAvAFirstPerson(int side)
        {
            if (_avaHudRoot == null || !_avaHudRoot.activeSelf) return;
            int target = side == 1 ? 1 : 0;
            if (_avaCachedBots[target] == null) return;
            _avaFpActive = true;
            _avaFpSide = target;
            _avaFpStepCursor = 0;
            _avaFpLastRound = _avaCachedBots[target].ReplayRound;
            if (_avaBottomDeckRoot != null) _avaBottomDeckRoot.SetActive(false);
            if (_avaRoastBarRoot != null) _avaRoastBarRoot.SetActive(false);
            if (_avaFpDeckRoot != null) _avaFpDeckRoot.SetActive(true);
            RefreshAvAFirstPersonView();
        }

        public void CloseAvAFirstPerson()
        {
            _avaFpActive = false;
            if (_avaFpDeckRoot != null) _avaFpDeckRoot.SetActive(false);
            if (_avaBottomDeckRoot != null) _avaBottomDeckRoot.SetActive(true);
            if (_avaRoastBarRoot != null) _avaRoastBarRoot.SetActive(true);
        }

        public void SwitchAvAFirstPersonOpponent()
        {
            int nextSide = 1 - _avaFpSide;
            if (_avaCachedBots[nextSide] == null) return;
            OpenAvAFirstPerson(nextSide);
        }

        public void AdvanceAvAFirstPersonStep()
        {
            if (!_avaFpActive) return;
            var bot = _avaCachedBots[_avaFpSide];
            if (bot == null) return;
            int lastStepIdx = Mathf.Max(0, bot.RoundReplaySteps.Count - 1);
            if (_avaFpStepCursor <= lastStepIdx)
            {
                _avaFpStepCursor++;
            }
            RefreshAvAFirstPersonView();
        }

        public void RestartAvAFirstPersonDemo()
        {
            _avaFpStepCursor = 0;
            RefreshAvAFirstPersonView();
        }

        private void SubmitDirectedRoast()
        {
            if (_avaRoastInput == null) return;
            string msg = (_avaRoastInput.text ?? "").Trim();
            if (string.IsNullOrEmpty(msg)) return;
            _avaRoastInput.SetTextWithoutNotify("");
            OnAvASendSpectatorMessage?.Invoke(_avaRoastTargetSide, msg);
        }

        private void RefreshAvARoastTargetVisuals()
        {
            if (_avaRoastLeftText != null) _avaRoastLeftText.text = $"@{_avaCachedLeftName}";
            if (_avaRoastRightText != null) _avaRoastRightText.text = $"@{_avaCachedRightName}";
            StyleSegment(_avaRoastLeftBg, _avaRoastLeftBorder, _avaRoastLeftText, _avaRoastTargetSide == 0, new Color(0.24f, 0.80f, 1.00f));
            StyleSegment(_avaRoastRightBg, _avaRoastRightBorder, _avaRoastRightText, _avaRoastTargetSide == 1, new Color(0.98f, 0.40f, 0.36f));
        }

        public void HideAllAvAModals()
        {
            if (_avaPreMatchModal != null) _avaPreMatchModal.SetActive(false);
            if (_avaCheckpointModal != null) _avaCheckpointModal.SetActive(false);
        }

        public void FlushAvATypewriters()
        {
            for (int i = 0; i < 2; i++)
            {
                var w = _avaSideWidgets[i];
                if (w == null) continue;
                w.ShownChars = w.FullTalk.Length;
                if (w.TalkText != null) w.TalkText.text = w.FullTalk;
                if (w.BubbleRoot != null)
                {
                    bool hasText = !string.IsNullOrWhiteSpace(w.FullTalk);
                    w.BubbleRoot.SetActive(hasText);
                    if (hasText)
                    {
                        w.BubbleHideTimer = AvABubbleVisibleDuration;
                        if (w.BubbleGroup != null) w.BubbleGroup.alpha = 1f;
                    }
                }
            }
        }

        public void TriggerAvASideHpLoss(int side, int hpLoss, int newHp)
        {
            if (side < 0 || side > 1) return;
            var w = _avaSideWidgets[side];
            if (w == null) return;
            w.TargetRatio = Mathf.Clamp01(newHp / 100f);
            if (w.HpFill != null) w.HpFill.rectTransform.anchorMax = new Vector2(w.TargetRatio, 1f);
            if (w.HpText != null) w.HpText.text = $"{Mathf.Max(0, newHp)}";
            if (hpLoss > 0 && w.DmgFloat != null)
            {
                w.DmgFloat.text = $"-{hpLoss}";
                w.DmgFloat.gameObject.SetActive(true);
                w.FloatTimer = 1.25f;
            }
        }

        private static (string left, string right) ResolveAvASideNames(PvABotController leftBot, PvABotController rightBot, PvAConfig cfg, bool isEightPlayer)
        {
            if (isEightPlayer)
            {
                string ln = leftBot != null && !string.IsNullOrWhiteSpace(leftBot.SideName) ? leftBot.SideName : "选手 01";
                string rn = rightBot != null && !string.IsNullOrWhiteSpace(rightBot.SideName) ? rightBot.SideName : "选手 02";
                return (ln, rn);
            }
            var c = cfg ?? new PvAConfig();
            return (c.GetAvASideDisplayName(0), c.GetAvASideDisplayName(1));
        }

        public void OpenAvAPreMatchModal(PvAConfig cfg, AvAMatchManager match, string blueInitReply = null, string redInitReply = null)
        {
            EnsureBuilt();
            HideAllAvAModals();
            var (leftName, rightName) = ResolveAvASideNames(null, null, cfg, false);
            _avaCachedLeftName = leftName;
            _avaCachedRightName = rightName;
            _avaPreChampSide = 0;
            _avaPreChampStake = Mathf.Min(200, Mathf.Max(100, match != null ? match.Chips : 1000));
            if (_avaPreBlueHdrText != null) _avaPreBlueHdrText.text = $"{leftName} 发言（左半场）";
            if (_avaPreRedHdrText != null) _avaPreRedHdrText.text = $"{rightName} 发言（右半场）";
            if (_avaPreBlueText != null) _avaPreBlueText.text = $"看好 {leftName} 夺冠";
            if (_avaPreRedText != null) _avaPreRedText.text = $"看好 {rightName} 夺冠";
            if (_avaPreBlueReplyText != null)
                _avaPreBlueReplyText.text = !string.IsNullOrEmpty(blueInitReply) ? blueInitReply : "“你好呀观众老板！点击下方【提问双方AI】或者直接输入问题，我给你透个底。”";
            if (_avaPreRedReplyText != null)
                _avaPreRedReplyText.text = !string.IsNullOrEmpty(redInitReply) ? redInitReply : $"“别听{leftName}吹牛！有啥战术问题尽管问，押我夺冠准没错！”";
            if (_avaPreOddsText != null && match != null)
                _avaPreOddsText.text = $"赛前初始夺冠赔率：  <color=#4CE8FF>{leftName} {match.LiveBlueChampOdds:0.00}x</color>   VS   <color=#FF7A6B>{rightName} {match.LiveRedChampOdds:0.00}x</color>   ·   当前筹码 {match.Chips}";
            if (_avaPreQuestionInput != null) _avaPreQuestionInput.SetTextWithoutNotify("");
            RefreshAvAPreMatchVisuals();
            if (_avaPreMatchModal != null) _avaPreMatchModal.SetActive(true);
        }

        public void SetAvAPreMatchReplies(string blueReply, string redReply)
        {
            if (_avaPreBlueReplyText != null) _avaPreBlueReplyText.text = blueReply;
            if (_avaPreRedReplyText != null) _avaPreRedReplyText.text = redReply;
        }

        public void OpenAvACheckpointModal(int completedRound, PvABotController blue, PvABotController red, AvAMatchManager match)
        {
            EnsureBuilt();
            HideAllAvAModals();
            if (match == null) return;
            _avaCpCurrentSide = match.ChampionSide >= 0 ? match.ChampionSide : 0;
            _avaCpStake = Mathf.Min(200, Mathf.Max(100, match.Chips));
            int other = 1 - _avaCpCurrentSide;
            string leftName = blue != null && !string.IsNullOrWhiteSpace(blue.SideName) ? blue.SideName : _avaCachedLeftName;
            string rightName = red != null && !string.IsNullOrWhiteSpace(red.SideName) ? red.SideName : _avaCachedRightName;
            _avaCachedLeftName = leftName;
            _avaCachedRightName = rightName;
            string curName = _avaCpCurrentSide == 0 ? leftName : rightName;
            string otherName = other == 0 ? leftName : rightName;
            if (_avaCpTitleText != null)
                _avaCpTitleText.text = $"1v1 竞猜中场休息（已完成 {StrongholdTraitCatalog.FormatRoundLabel(completedRound)}）· 是否加注或改注？";
            if (_avaCpBlueStatsText != null && blue != null)
                _avaCpBlueStatsText.text = $"{leftName}  |  生命 {blue.Hp}  ·  Lv.{blue.Level}  ·  金币 {blue.Gold}\n{FormatTopTraitsPlain(blue)}";
            if (_avaCpRedStatsText != null && red != null)
                _avaCpRedStatsText.text = $"{rightName}  |  生命 {red.Hp}  ·  Lv.{red.Level}  ·  金币 {red.Gold}\n{FormatTopTraitsPlain(red)}";
            if (_avaCpCurBetText != null)
                _avaCpCurBetText.text = $"当前冠军注单：{curName}（本金 {match.ChampionTotalStake}，中奖可得 {match.ChampionExpectedPayout}）   ·   可用筹码 {match.Chips}";
            if (_avaCpOddsText != null)
                _avaCpOddsText.text = $"实时夺冠赔率：  <color=#4CE8FF>{leftName} {match.LiveBlueChampOdds:0.00}x</color>   VS   <color=#FF7A6B>{rightName} {match.LiveRedChampOdds:0.00}x</color>   （改注退回原注 80%）";
            if (_avaCpSwitchBtnText != null)
                _avaCpSwitchBtnText.text = $"反手改押 {otherName}";
            if (_avaCpBlueReplyText != null)
                _avaCpBlueReplyText.text = "“半场总结一下？可输入问题继续追问我的后期思路。”";
            if (_avaCpRedReplyText != null)
                _avaCpRedReplyText.text = "“下半场才是真正的较量，趁现在调整注单还不晚！”";
            if (_avaCpQuestionInput != null) _avaCpQuestionInput.SetTextWithoutNotify("");
            RefreshAvACheckpointStakeVisuals();
            if (_avaCheckpointModal != null) _avaCheckpointModal.SetActive(true);
        }

        private static string FormatTopTraitsPlain(PvABotController bot)
        {
            var top = bot.GetTopActiveTraits(3);
            if (top.Count == 0) return "盟约：发育中";
            var parts = new List<string>(top.Count);
            for (int i = 0; i < top.Count; i++)
                parts.Add(top[i].ActiveTierIndex >= 0 ? $"{top[i].Count}{top[i].Def.Name}({top[i].Stacks})" : $"{top[i].Count}{top[i].Def.Name}");
            return "核心盟约：" + string.Join("  ", parts);
        }

        public void RefreshAvAHud(int round, bool isCombat, PvABotController blue, PvABotController red, AvAMatchManager match, PvAConfig cfg, bool isEightPlayer = false)
        {
            if (_avaHudRoot == null || match == null) return;
            _avaCachedSupportSide = match.SupportTargetSide;
            _avaCachedChips = match.Chips;
            _avaCachedBlueRoundOdds = match.LiveBlueRoundOdds;
            _avaCachedRedRoundOdds = match.LiveRedRoundOdds;

            var (leftName, rightName) = ResolveAvASideNames(blue, red, cfg, isEightPlayer);
            _avaCachedLeftName = leftName;
            _avaCachedRightName = rightName;
            _avaCachedBots[0] = blue;
            _avaCachedBots[1] = red;
            RefreshAvARoastTargetVisuals();
            RefreshAvASideCard(0, leftName, blue, isCombat);
            RefreshAvASideCard(1, rightName, red, isCombat);
            if (_avaPickBlueText != null) _avaPickBlueText.text = $"押 {leftName}";
            if (_avaPickRedText != null) _avaPickRedText.text = $"押 {rightName}";
            if (_avaSupBlueText != null) _avaSupBlueText.text = $"支持 {leftName}";
            if (_avaSupRedText != null) _avaSupRedText.text = $"支持 {rightName}";

            // Bankroll Panel
            if (_avaChipsText != null) _avaChipsText.text = $"{match.Chips}";
            if (_avaProfitText != null)
            {
                int np = match.NetProfit;
                _avaProfitText.text = np >= 0 ? $"盈亏 +{np}" : $"盈亏 {np}";
                _avaProfitText.color = np >= 0 ? new Color(0.24f, 0.94f, 0.66f) : new Color(1.0f, 0.44f, 0.46f);
            }
            if (_avaWinRateText != null) _avaWinRateText.text = $"回合胜率 {match.GetWinRateText()}";
            if (_avaChampSummaryText != null && !isEightPlayer)
            {
                if (match.ChampionSide >= 0)
                {
                    string cSide = match.ChampionSide == 0 ? $"<color=#4CE8FF>{leftName}</color>" : $"<color=#FF7A6B>{rightName}</color>";
                    _avaChampSummaryText.text = $"冠军注：{cSide} {match.ChampionTotalStake} (预计 {match.ChampionExpectedPayout})";
                }
                else _avaChampSummaryText.text = "冠军注：未下注";
            }
            if (_avaBailoutBtn != null) _avaBailoutBtn.gameObject.SetActive(match.CanClaimBailout);

            // Round Betting Panel
            if (_avaRoundPromptText != null)
                _avaRoundPromptText.text = isCombat
                    ? $"第 {StrongholdTraitCatalog.FormatRoundLabel(round)} 回合交战中 — 已封盘"
                    : $"第 {StrongholdTraitCatalog.FormatRoundLabel(round)} 回合：你认为本回合谁赢？";
            if (_avaRoundOddsBlueText != null) _avaRoundOddsBlueText.text = $"{match.LiveBlueRoundOdds:0.00}x";
            if (_avaRoundOddsRedText != null) _avaRoundOddsRedText.text = $"{match.LiveRedRoundOdds:0.00}x";

            StyleSegment(_avaPickBlueBg, _avaPickBlueBorder, _avaPickBlueText, match.RoundBetSide == 0, new Color(0.24f, 0.80f, 1.00f));
            StyleSegment(_avaPickRedBg, _avaPickRedBorder, _avaPickRedText, match.RoundBetSide == 1, new Color(0.98f, 0.40f, 0.36f));
            StyleSegment(_avaPickPassBg, _avaPickPassBorder, _avaPickPassText, match.RoundBetSide < 0, new Color(0.62f, 0.72f, 0.84f));

            int[] stakeVals = { 50, 100, 200, -1, -2 };
            for (int i = 0; i < 5; i++)
                StyleSegment(_avaStakeBgs[i], _avaStakeBorders[i], _avaStakeTexts[i], _avaRoundStakePreset == stakeVals[i], new Color(0.98f, 0.78f, 0.28f));

            bool allowBlackWhistle = cfg == null || cfg.AllowAvAInterventions;
            if (_avaRoundBetStatusText != null)
            {
                if (match.RoundBetSide == 0)
                    _avaRoundBetStatusText.text = $"本回合已押 {leftName} {match.RoundBetStake}（赔率 {match.RoundBetOdds:0.00}x，赢可得 {Mathf.RoundToInt(match.RoundBetStake * match.RoundBetOdds)}）";
                else if (match.RoundBetSide == 1)
                    _avaRoundBetStatusText.text = $"本回合已押 {rightName} {match.RoundBetStake}（赔率 {match.RoundBetOdds:0.00}x，赢可得 {Mathf.RoundToInt(match.RoundBetStake * match.RoundBetOdds)}）";
                else if (!allowBlackWhistle)
                    _avaRoundBetStatusText.text = isCombat ? "本回合观望中，静待胜负揭晓" : "点击上方押注按钮下注（公平无黑哨模式）";
                else
                    _avaRoundBetStatusText.text = isCombat ? "本回合观望中，静待胜负揭晓" : "点击上方押注按钮下注，也可随时干预战局";
            }

            // Intervention Panel
            int rem = Mathf.Max(0, AvAMatchManager.MaxInterventionsPerRound - match.InterventionsThisRound);
            if (_avaIntervHeaderText != null)
                _avaIntervHeaderText.text = allowBlackWhistle ? "场外应援 & 黑哨干预台" : "黑哨系统（已关闭）";
            if (_avaIntervRemainText != null)
            {
                if (!allowBlackWhistle)
                {
                    _avaIntervRemainText.text = "本局已关闭黑哨系统（公平竞技）";
                    _avaIntervRemainText.color = new Color(0.56f, 0.78f, 0.86f);
                }
                else
                {
                    _avaIntervRemainText.text = $"本回合剩余干预：{rem}/{AvAMatchManager.MaxInterventionsPerRound}";
                    _avaIntervRemainText.color = new Color(0.98f, 0.82f, 0.42f);
                }
            }
            StyleSegment(_avaSupBlueBg, _avaSupBlueBorder, _avaSupBlueText, match.SupportTargetSide == 0, new Color(0.24f, 0.80f, 1.00f));
            StyleSegment(_avaSupRedBg, _avaSupRedBorder, _avaSupRedText, match.SupportTargetSide == 1, new Color(0.98f, 0.40f, 0.36f));
            if (_avaSupBlueBtn != null)
            {
                _avaSupBlueBtn.interactable = allowBlackWhistle;
                var cgB = _avaSupBlueBtn.GetComponent<CanvasGroup>();
                if (cgB == null) cgB = _avaSupBlueBtn.gameObject.AddComponent<CanvasGroup>();
                cgB.alpha = allowBlackWhistle ? 1f : 0.35f;
            }
            if (_avaSupRedBtn != null)
            {
                _avaSupRedBtn.interactable = allowBlackWhistle;
                var cgR = _avaSupRedBtn.GetComponent<CanvasGroup>();
                if (cgR == null) cgR = _avaSupRedBtn.gameObject.AddComponent<CanvasGroup>();
                cgR.alpha = allowBlackWhistle ? 1f : 0.35f;
            }

            for (int i = 0; i < 6; i++)
            {
                var btn = _avaIntervBtns[i];
                if (btn == null) continue;
                string id = _avaIntervIds[i];
                int cost = AvAMatchManager.GetInterventionCost(id);
                bool canUse = allowBlackWhistle && rem > 0 && match.Chips >= cost && AvAMatchManager.IsInterventionAvailableInPhase(id, isCombat);
                btn.interactable = canUse;
                var cg = btn.GetComponent<CanvasGroup>();
                if (cg == null) cg = btn.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = allowBlackWhistle ? (canUse ? 1f : 0.45f) : 0.25f;
            }

            if (_avaFpActive)
            {
                var fpBot = _avaCachedBots[_avaFpSide];
                if (fpBot != null && fpBot.ReplayRound != _avaFpLastRound)
                {
                    _avaFpLastRound = fpBot.ReplayRound;
                    _avaFpStepCursor = 0;
                }
                RefreshAvAFirstPersonView();
            }
        }

        private void RefreshAvASideCard(int side, string title, PvABotController bot, bool isCombat)
        {
            var w = _avaSideWidgets[side];
            if (w == null || bot == null) return;
            if (w.NameText != null) w.NameText.text = title;
            if (w.StatusText != null) w.StatusText.text = isCombat ? "交战中" : bot.CurrentStatusLabel;
            if (w.StatusDot != null)
            {
                w.StatusDot.color = isCombat
                    ? new Color(0.98f, 0.38f, 0.42f)
                    : (bot.IsThinking ? new Color(0.98f, 0.78f, 0.24f) : new Color(0.22f, 0.92f, 0.66f));
            }
            w.TargetRatio = Mathf.Clamp01(bot.Hp / 100f);
            if (w.GhostRatio < w.TargetRatio) w.GhostRatio = w.TargetRatio;
            if (w.HpFill != null) w.HpFill.rectTransform.anchorMax = new Vector2(w.TargetRatio, 1f);
            if (w.HpText != null) w.HpText.text = $"{bot.Hp}";
            if (w.EconText != null)
                w.EconText.text = $"Lv.{bot.Level}  ·  金 {bot.Gold}  ·  阵 {bot.DeployedPop}/{bot.Level}  ·  备 {bot.BenchCount}/9";
            if (w.ActionText != null) w.ActionText.text = $"最新操作：{bot.LastActionSummary}";

            // Refresh Left / Right native circular Trait Orbs (matching PvE/PvA top bar style)
            var displayTraits = bot.GetDisplayTraits(12);
            var sigSb = new System.Text.StringBuilder(160);
            for (int i = 0; i < displayTraits.Count; i++)
            {
                var tr = displayTraits[i];
                sigSb.Append(tr.Def.Name)
                     .Append(':').Append(tr.Count)
                     .Append(':').Append(tr.ActiveTierIndex)
                     .Append(':').Append(tr.Stacks).Append(';');
            }
            string sig = sigSb.ToString();
            if (w.TraitsGridRoot != null && sig != w.LastTraitsSig)
            {
                w.LastTraitsSig = sig;
                for (int i = 0; i < w.TraitOrbItems.Count; i++)
                {
                    if (w.TraitOrbItems[i] != null) UnityEngine.Object.Destroy(w.TraitOrbItems[i]);
                }
                w.TraitOrbItems.Clear();
                for (int i = 0; i < displayTraits.Count; i++)
                {
                    var orb = CreateTraitCircleBadge(w.TraitsGridRoot, displayTraits[i]);
                    w.TraitOrbItems.Add(orb);
                }
            }

            // On-demand floating speech bubble (NO title, hidden when AI is silent)
            if (bot.TrashTalkSeq != w.LastSeq)
            {
                w.LastSeq = bot.TrashTalkSeq;
                string incoming = (bot.CurrentTrashTalk ?? "").Trim();
                w.FullTalk = incoming;
                w.ShownChars = 0;
                w.TypeAccum = 0f;
                if (w.TalkText != null) w.TalkText.text = "";
                if (!string.IsNullOrEmpty(incoming))
                {
                    w.BubbleHideTimer = AvABubbleVisibleDuration;
                    if (w.BubbleRoot != null) w.BubbleRoot.SetActive(true);
                    if (w.BubbleGroup != null) w.BubbleGroup.alpha = 1f;
                }
                else
                {
                    w.BubbleHideTimer = 0f;
                    if (w.BubbleRoot != null) w.BubbleRoot.SetActive(false);
                }
            }
        }

        private static void ApplyMoodToWidgets(string mood, Image bg, Text txt)
        {
            if (bg == null || txt == null) return;
            switch ((mood ?? "taunt").ToLowerInvariant())
            {
                case "smug": txt.text = "得意"; bg.color = new Color(0.58f, 0.42f, 0.08f, 0.92f); break;
                case "tilted": txt.text = "破防"; bg.color = new Color(0.62f, 0.14f, 0.22f, 0.92f); break;
                case "hyped": txt.text = "兴奋"; bg.color = new Color(0.10f, 0.48f, 0.36f, 0.92f); break;
                case "focused": txt.text = "专注"; bg.color = new Color(0.12f, 0.34f, 0.56f, 0.92f); break;
                default: txt.text = "嚣张"; bg.color = new Color(0.56f, 0.22f, 0.10f, 0.92f); break;
            }
        }

        private void StepAvAHudAnimations(float dt)
        {
            if (_avaHudRoot == null || !_avaHudRoot.activeSelf) return;
            for (int i = 0; i < 2; i++)
            {
                var w = _avaSideWidgets[i];
                if (w == null) continue;
                if (w.GhostRatio > w.TargetRatio && w.HpGhost != null)
                {
                    w.GhostRatio = Mathf.MoveTowards(w.GhostRatio, w.TargetRatio, dt * 0.45f);
                    w.HpGhost.rectTransform.anchorMax = new Vector2(w.GhostRatio, 1f);
                }
                if (w.FloatTimer > 0f && w.DmgFloat != null)
                {
                    w.FloatTimer = Mathf.Max(0f, w.FloatTimer - dt);
                    float u = 1f - (w.FloatTimer / 1.25f);
                    w.DmgFloat.rectTransform.anchoredPosition = new Vector2(-64f, Mathf.Lerp(-34f, -54f, u));
                    float a = u < 0.12f ? (u / 0.12f) : Mathf.Clamp01(1f - (u - 0.12f) / 0.88f);
                    w.DmgFloat.color = new Color(1f, 0.78f, 0.26f, a);
                    if (w.FloatTimer <= 0f) w.DmgFloat.gameObject.SetActive(false);
                }
                if (w.TalkText != null && w.ShownChars < w.FullTalk.Length)
                {
                    w.TypeAccum += dt * 36f;
                    int add = Mathf.FloorToInt(w.TypeAccum);
                    if (add > 0)
                    {
                        w.TypeAccum -= add;
                        w.ShownChars = Mathf.Min(w.FullTalk.Length, w.ShownChars + add);
                        w.TalkText.text = w.FullTalk.Substring(0, w.ShownChars);
                    }
                }
                if (w.BubbleRoot != null && w.BubbleRoot.activeSelf)
                {
                    w.BubbleHideTimer -= dt;
                    if (w.BubbleHideTimer <= 0f)
                    {
                        w.BubbleRoot.SetActive(false);
                        if (w.BubbleGroup != null) w.BubbleGroup.alpha = 0f;
                    }
                    else if (w.BubbleHideTimer < AvABubbleFadeDuration && w.BubbleGroup != null)
                    {
                        w.BubbleGroup.alpha = Mathf.Clamp01(w.BubbleHideTimer / AvABubbleFadeDuration);
                    }
                    else if (w.BubbleGroup != null)
                    {
                        w.BubbleGroup.alpha = 1f;
                    }
                }
                if (w.StatusDot != null && w.StatusText != null && (w.StatusText.text.Contains("思考") || w.StatusText.text.Contains("追搜")))
                {
                    w.PulsePhase += dt * 5f;
                    var c = w.StatusDot.color;
                    c.a = 0.50f + 0.50f * Mathf.Sin(w.PulsePhase);
                    w.StatusDot.color = c;
                }
            }
        }

        // ==================== Build In-Game AvA Spectator HUD ====================
        private void BuildAvAGameplayHud(Transform root)
        {
            _avaHudRoot = new GameObject("AvASpectatorHud");
            _avaHudRoot.transform.SetParent(root, false);
            StretchFull(_avaHudRoot);

            BuildAvASidePanel(_avaHudRoot.transform, 0, isLeft: true);
            BuildAvASidePanel(_avaHudRoot.transform, 1, isLeft: false);
            BuildAvABottomDeck(_avaHudRoot.transform);
            BuildAvARoastBar(_avaHudRoot.transform);
            BuildAvAFirstPersonDeck(_avaHudRoot.transform);
            BuildAvAPreMatchModal(root);
            BuildAvACheckpointModal(root);

            _avaHudRoot.SetActive(false);
        }

        private void BuildAvASidePanel(Transform parent, int side, bool isLeft)
        {
            var w = new AvASideWidgets();
            _avaSideWidgets[side] = w;
            Color accent = isLeft ? new Color(0.24f, 0.80f, 1.00f) : new Color(0.98f, 0.38f, 0.36f);
            float xOff = isLeft ? 16f : -16f;
            Vector2 anc = new Vector2(isLeft ? 0f : 1f, 1f);

            var card = CreatePanel(parent, isLeft ? "AvABlueCard" : "AvARedCard", new Color(0.030f, 0.048f, 0.082f, 0.86f), 10f);
            w.CardRoot = card;
            SetAnchoredRect(card, anc, anc, anc, new Vector2(xOff, -68f), new Vector2(316f, 116f));
            AddGlassBorder(card, new Color(accent.r, accent.g, accent.b, 0.52f), 10f);
            var cardBtn = card.AddComponent<Button>();
            cardBtn.transition = Selectable.Transition.None;
            int capSide = side;
            cardBtn.onClick.AddListener(() => OpenAvAFirstPerson(capSide));
            var accBar = CreateFlatPanel(card.transform, "TopAccent", accent);
            SetAnchoredRect(accBar, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(-24f, 2f));

            w.NameText = CreateText(card.transform, "Name", isLeft ? "AI 01" : "AI 02", 14, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            w.NameText.resizeTextForBestFit = true;
            w.NameText.resizeTextMinSize = 10;
            w.NameText.resizeTextMaxSize = 14;
            w.NameText.horizontalOverflow = HorizontalWrapMode.Overflow;
            SetAnchoredRect(w.NameText.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -10f), new Vector2(198f, 22f));

            var pill = CreatePanel(card.transform, "StatusPill", new Color(0.05f, 0.09f, 0.16f, 0.90f), 6f);
            SetAnchoredRect(pill, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-10f, -10f), new Vector2(92f, 22f));
            var dotGo = new GameObject("Dot");
            dotGo.transform.SetParent(pill.transform, false);
            SetAnchoredRect(dotGo, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(7f, 0f), new Vector2(7f, 7f));
            w.StatusDot = dotGo.AddComponent<Image>();
            w.StatusDot.sprite = _circleSprite;
            w.StatusDot.color = new Color(0.22f, 0.92f, 0.66f);
            w.StatusDot.raycastTarget = false;
            w.StatusText = CreateText(pill.transform, "Status", "待命", 11, new Color(0.88f, 0.94f, 1f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(w.StatusText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(9f, 0f), new Vector2(-20f, 0f));

            var hpLbl = CreateText(card.transform, "HpLbl", "生命", 12, new Color(0.80f, 0.88f, 0.96f), TextAnchor.MiddleLeft, FontStyle.Normal);
            SetAnchoredRect(hpLbl.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -36f), new Vector2(68f, 20f));
            w.HpText = CreateText(card.transform, "HpVal", "100", 17, accent, TextAnchor.MiddleRight, FontStyle.Bold);
            SetAnchoredRect(w.HpText.gameObject, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-12f, -35f), new Vector2(60f, 22f));
            w.DmgFloat = CreateText(card.transform, "DmgFloat", "-10", 17, new Color(1f, 0.78f, 0.26f), TextAnchor.MiddleRight, FontStyle.Bold);
            SetAnchoredRect(w.DmgFloat.gameObject, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-64f, -34f), new Vector2(60f, 22f));
            AddTextShadow(w.DmgFloat);
            w.DmgFloat.gameObject.SetActive(false);

            var track = CreatePanel(card.transform, "HpTrack", new Color(0.02f, 0.03f, 0.06f, 0.92f), 4f);
            SetAnchoredRect(track, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -59f), new Vector2(-24f, 8f));
            var ghost = new GameObject("Ghost"); ghost.transform.SetParent(track.transform, false);
            var grt = ghost.AddComponent<RectTransform>(); grt.anchorMin = Vector2.zero; grt.anchorMax = Vector2.one; grt.offsetMin = Vector2.zero; grt.offsetMax = Vector2.zero;
            w.HpGhost = ghost.AddComponent<Image>(); w.HpGhost.sprite = _roundSprite; w.HpGhost.type = Image.Type.Sliced; w.HpGhost.color = new Color(1f, 0.80f, 0.36f, 0.88f);
            var fill = new GameObject("Fill"); fill.transform.SetParent(track.transform, false);
            var frt = fill.AddComponent<RectTransform>(); frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one; frt.offsetMin = Vector2.zero; frt.offsetMax = Vector2.zero;
            w.HpFill = fill.AddComponent<Image>(); w.HpFill.sprite = _roundSprite; w.HpFill.type = Image.Type.Sliced; w.HpFill.color = accent;

            w.EconText = CreateText(card.transform, "Econ", "Lv.1  ·  金 1  ·  阵 0/1  ·  备 0/9", 12, new Color(0.88f, 0.94f, 1f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(w.EconText.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(-24f, 20f));
            w.ActionText = CreateText(card.transform, "Action", "最新操作：等待开局", 11, new Color(0.62f, 0.80f, 0.92f), TextAnchor.MiddleLeft, FontStyle.Normal);
            SetAnchoredRect(w.ActionText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(-42f, 6f), new Vector2(-108f, 19f));

            var fpBadge = CreatePanel(card.transform, "FpBadge", new Color(accent.r * 0.22f, accent.g * 0.22f, accent.b * 0.22f, 0.92f), 5f);
            SetAnchoredRect(fpBadge, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-10f, 6f), new Vector2(82f, 19f));
            AddGlassBorder(fpBadge, new Color(accent.r, accent.g, accent.b, 0.62f), 5f);
            var fpLbl = CreateText(fpBadge.transform, "Label", "第一人称", 10, new Color(0.92f, 0.98f, 1f), TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(fpLbl.gameObject);

            // Left / Right native circular Trait & Stack orb grid (transparent, borderless)
            var tPanel = new GameObject(isLeft ? "AvABlueTraitsPanel" : "AvARedTraitsPanel");
            tPanel.transform.SetParent(parent, false);
            SetAnchoredRect(tPanel, anc, anc, anc, new Vector2(xOff, -196f), new Vector2(316f, 400f));
            w.TraitsPanelRoot = tPanel;
            w.TraitsGridRoot = tPanel.transform;
            var grid = tPanel.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(74f, 92f);
            grid.spacing = new Vector2(6f, 8f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 4;
            grid.startCorner = isLeft ? GridLayoutGroup.Corner.UpperLeft : GridLayoutGroup.Corner.UpperRight;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.childAlignment = isLeft ? TextAnchor.UpperLeft : TextAnchor.UpperRight;

            // Floating on-demand Speech Bubble (NO title header, hidden until AI actually speaks)
            float bX = isLeft ? 344f : -344f;
            var bubble = CreatePanel(parent, isLeft ? "AvABlueBubble" : "AvARedBubble", new Color(0.032f, 0.052f, 0.094f, 0.94f), 12f);
            w.BubbleRoot = bubble;
            w.BubbleGroup = bubble.AddComponent<CanvasGroup>();
            w.BubbleGroup.alpha = 0f;
            w.BubbleGroup.blocksRaycasts = false;
            SetAnchoredRect(bubble, anc, anc, anc, new Vector2(bX, -68f), new Vector2(304f, 82f));
            AddGlassBorder(bubble, new Color(accent.r, accent.g, accent.b, 0.68f), 12f);

            var tail = CreateFlatPanel(bubble.transform, "Tail", new Color(0.032f, 0.052f, 0.094f, 0.94f));
            tail.GetComponent<Image>().raycastTarget = false;
            var tRt = tail.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(isLeft ? 0f : 1f, 0.5f);
            tRt.anchorMax = new Vector2(isLeft ? 0f : 1f, 0.5f);
            tRt.pivot = new Vector2(0.5f, 0.5f);
            tRt.anchoredPosition = new Vector2(isLeft ? -2f : 2f, 12f);
            tRt.sizeDelta = new Vector2(12f, 12f);
            tRt.localRotation = Quaternion.Euler(0f, 0f, 45f);

            w.TalkText = CreateText(bubble.transform, "Body", "", 13, new Color(0.96f, 0.98f, 1f), TextAnchor.MiddleLeft, FontStyle.Normal);
            w.TalkText.horizontalOverflow = HorizontalWrapMode.Wrap;
            w.TalkText.verticalOverflow = VerticalWrapMode.Truncate;
            w.TalkText.lineSpacing = 1.24f;
            w.TalkText.resizeTextForBestFit = true;
            w.TalkText.resizeTextMinSize = 11;
            w.TalkText.resizeTextMaxSize = 13;
            SetAnchoredRect(w.TalkText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-26f, -16f));
            AddTextShadow(w.TalkText);
            bubble.SetActive(false);
        }

        private void BuildAvABottomDeck(Transform parent)
        {
            var dock = CreateFlatPanel(parent, "AvABottomSpectatorDeck", new Color(0.024f, 0.038f, 0.068f, 0.94f));
            _avaBottomDeckRoot = dock;
            SetAnchoredRect(dock, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 224f));
            var topLineL = CreateFlatPanel(dock.transform, "TopLineL", new Color(0.24f, 0.80f, 1.00f, 0.90f));
            SetAnchoredRect(topLineL, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 2.5f));
            var topLineR = CreateFlatPanel(dock.transform, "TopLineR", new Color(0.98f, 0.40f, 0.36f, 0.90f));
            SetAnchoredRect(topLineR, new Vector2(0.5f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 2.5f));

            // 1. Left Bankroll Card (16..316, w=300)
            var bank = CreatePanel(dock.transform, "BankCard", new Color(0.04f, 0.064f, 0.105f, 0.92f), 10f);
            SetAnchoredRect(bank, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(300f, 196f));
            AddGlassBorder(bank, new Color(0.98f, 0.78f, 0.28f, 0.44f), 10f);

            var bkTitle = CreateText(bank.transform, "Title", "场下筹码账户", 13, new Color(0.98f, 0.82f, 0.40f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(bkTitle.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(-28f, 22f));
            _avaChipsText = CreateText(bank.transform, "Chips", "1000", 42, new Color(1.00f, 0.86f, 0.32f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(_avaChipsText.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -38f), new Vector2(180f, 48f));
            AddTextShadow(_avaChipsText);
            _avaProfitText = CreateText(bank.transform, "Profit", "盈亏 +0", 15, new Color(0.24f, 0.94f, 0.66f), TextAnchor.MiddleRight, FontStyle.Bold);
            SetAnchoredRect(_avaProfitText.gameObject, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-14f, -48f), new Vector2(120f, 28f));

            _avaWinRateText = CreateText(bank.transform, "WinRate", "回合胜率 --", 13, new Color(0.82f, 0.90f, 0.98f), TextAnchor.MiddleLeft, FontStyle.Normal);
            SetAnchoredRect(_avaWinRateText.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -96f), new Vector2(-28f, 22f));
            _avaChampSummaryText = CreateText(bank.transform, "ChampSum", "冠军注：未下注", 13, new Color(0.92f, 0.94f, 0.98f), TextAnchor.MiddleLeft, FontStyle.Bold);
            _avaChampSummaryText.supportRichText = true;
            SetAnchoredRect(_avaChampSummaryText.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -122f), new Vector2(-28f, 24f));

            _avaBailoutBtn = CreateTacticalButton(bank.transform, "BailoutBtn", new Color(0.46f, 0.28f, 0.08f, 0.96f), new Color(1f, 0.82f, 0.30f, 0.82f), Color.white, 7f, out _, out _, out _);
            SetAnchoredRect(_avaBailoutBtn.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(268f, 34f));
            var blTxt = CreateText(_avaBailoutBtn.transform, "Label", "筹码见底 · 领取救援低保 +200", 13, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(blTxt.gameObject);
            _avaBailoutBtn.onClick.AddListener(() => OnAvAClaimBailout?.Invoke());
            _avaBailoutBtn.gameObject.SetActive(false);

            // 2. Center Round Betting Card (x=330, w=690)
            var betCard = CreatePanel(dock.transform, "RoundBetCard", new Color(0.04f, 0.064f, 0.105f, 0.92f), 10f);
            SetAnchoredRect(betCard, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(330f, 0f), new Vector2(690f, 196f));
            AddGlassBorder(betCard, new Color(0.45f, 0.72f, 0.92f, 0.34f), 10f);

            _avaRoundPromptText = CreateText(betCard.transform, "Prompt", "第 1-1 回合：你认为本回合谁赢？", 16, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(_avaRoundPromptText.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(-32f, 26f));

            // Pick buttons: side 0 / 观望 / side 1
            var bPick = CreateSegmentedButton(betCard.transform, "PickBlue", "押 AI 01", new Vector2(16f, -48f), new Vector2(260f, 54f), out _avaPickBlueBg, out _avaPickBlueBorder, out _avaPickBlueText);
            _avaPickBlueText.fontSize = 15;
            _avaPickBlueText.resizeTextForBestFit = true;
            _avaPickBlueText.resizeTextMinSize = 10;
            _avaPickBlueText.resizeTextMaxSize = 15;
            _avaPickBlueText.alignment = TextAnchor.MiddleLeft;
            _avaPickBlueText.rectTransform.offsetMin = new Vector2(14f, 0f);
            _avaPickBlueText.rectTransform.offsetMax = new Vector2(-84f, 0f);
            _avaRoundOddsBlueText = CreateText(bPick.transform, "Odds", "1.90x", 20, new Color(0.42f, 0.92f, 1f), TextAnchor.MiddleRight, FontStyle.Bold);
            SetAnchoredRect(_avaRoundOddsBlueText.gameObject, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-12f, 0f), new Vector2(74f, 34f));
            bPick.onClick.AddListener(() => OnAvASetRoundBet?.Invoke(0, ResolveRoundStakeAmount()));

            var pPick = CreateSegmentedButton(betCard.transform, "PickPass", "观 望", new Vector2(288f, -48f), new Vector2(114f, 54f), out _avaPickPassBg, out _avaPickPassBorder, out _avaPickPassText);
            pPick.onClick.AddListener(() => OnAvASetRoundBet?.Invoke(-1, 0));

            var rPick = CreateSegmentedButton(betCard.transform, "PickRed", "押 AI 02", new Vector2(414f, -48f), new Vector2(260f, 54f), out _avaPickRedBg, out _avaPickRedBorder, out _avaPickRedText);
            _avaPickRedText.fontSize = 15;
            _avaPickRedText.resizeTextForBestFit = true;
            _avaPickRedText.resizeTextMinSize = 10;
            _avaPickRedText.resizeTextMaxSize = 15;
            _avaPickRedText.alignment = TextAnchor.MiddleLeft;
            _avaPickRedText.rectTransform.offsetMin = new Vector2(14f, 0f);
            _avaPickRedText.rectTransform.offsetMax = new Vector2(-84f, 0f);
            _avaRoundOddsRedText = CreateText(rPick.transform, "Odds", "1.90x", 20, new Color(1.00f, 0.52f, 0.46f), TextAnchor.MiddleRight, FontStyle.Bold);
            SetAnchoredRect(_avaRoundOddsRedText.gameObject, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-12f, 0f), new Vector2(74f, 34f));
            rPick.onClick.AddListener(() => OnAvASetRoundBet?.Invoke(1, ResolveRoundStakeAmount()));

            // Stake presets
            string[] stLabels = { "50 筹码", "100 筹码", "200 筹码", "半仓", "ALL IN" };
            int[] stVals = { 50, 100, 200, -1, -2 };
            for (int i = 0; i < 5; i++)
            {
                int sv = stVals[i];
                var sb = CreateSegmentedButton(betCard.transform, $"Stake_{i}", stLabels[i], new Vector2(16f + i * 133f, -114f), new Vector2(124f, 34f), out _avaStakeBgs[i], out _avaStakeBorders[i], out _avaStakeTexts[i]);
                sb.onClick.AddListener(() => { _avaRoundStakePreset = sv; RefreshStakePresetHighlight(); });
            }

            _avaRoundBetStatusText = CreateText(betCard.transform, "BetStatus", "点击上方押注按钮下注，也可随时干预战局", 13, new Color(0.98f, 0.86f, 0.48f), TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(_avaRoundBetStatusText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(-32f, 26f));

            // 3. Right Support Buff & Sabotage Debuff Card (x=1034, w=870)
            var intCard = CreatePanel(dock.transform, "InterventionCard", new Color(0.04f, 0.064f, 0.105f, 0.92f), 10f);
            SetAnchoredRect(intCard, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 0.5f), new Vector2(1034f, 0f), new Vector2(-1050f, 196f));
            AddGlassBorder(intCard, new Color(0.98f, 0.44f, 0.36f, 0.38f), 10f);

            _avaIntervHeaderText = CreateText(intCard.transform, "Hdr", "场外应援 & 黑哨干预台", 15, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(_avaIntervHeaderText.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -12f), new Vector2(220f, 26f));
            _avaIntervRemainText = CreateText(intCard.transform, "Remain", "本回合剩余干预：2/2", 13, new Color(0.98f, 0.82f, 0.42f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(_avaIntervRemainText.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(224f, -12f), new Vector2(250f, 26f));

            _avaSupBlueBtn = CreateSegmentedButton(intCard.transform, "SupBlue", "支持 AI 01", new Vector2(534f, -10f), new Vector2(154f, 28f), out _avaSupBlueBg, out _avaSupBlueBorder, out _avaSupBlueText);
            _avaSupBlueText.resizeTextForBestFit = true; _avaSupBlueText.resizeTextMinSize = 9; _avaSupBlueText.resizeTextMaxSize = 12;
            _avaSupBlueBtn.onClick.AddListener(() => { _avaCachedSupportSide = 0; OnAvAChangeSupportSide?.Invoke(0); });
            _avaSupRedBtn = CreateSegmentedButton(intCard.transform, "SupRed", "支持 AI 02", new Vector2(696f, -10f), new Vector2(154f, 28f), out _avaSupRedBg, out _avaSupRedBorder, out _avaSupRedText);
            _avaSupRedText.resizeTextForBestFit = true; _avaSupRedText.resizeTextMinSize = 9; _avaSupRedText.resizeTextMaxSize = 12;
            _avaSupRedBtn.onClick.AddListener(() => { _avaCachedSupportSide = 1; OnAvAChangeSupportSide?.Invoke(1); });

            string[] btnTitles =
            {
                "偷偷塞钱\n+6金 · 备战 (80)",
                "紧急加层\n+25层 · 任意 (100)",
                "战地兴奋剂\n攻速+盾 · 交战 (120)",
                "税务稽查\n对面-5金 · 备战 (80)",
                "黑哨雷罚\n真伤+晕3s · 交战 (120)",
                "场地寒潮\n冻结减速 · 交战 (110)"
            };
            Color[] btnFills =
            {
                new Color(0.06f, 0.28f, 0.40f, 0.96f),
                new Color(0.06f, 0.32f, 0.34f, 0.96f),
                new Color(0.08f, 0.36f, 0.28f, 0.96f),
                new Color(0.42f, 0.16f, 0.12f, 0.96f),
                new Color(0.48f, 0.12f, 0.18f, 0.96f),
                new Color(0.24f, 0.18f, 0.44f, 0.96f)
            };
            Color[] btnBorders =
            {
                new Color(0.28f, 0.84f, 1.00f, 0.72f),
                new Color(0.24f, 0.92f, 0.76f, 0.72f),
                new Color(0.32f, 0.96f, 0.64f, 0.72f),
                new Color(0.98f, 0.62f, 0.32f, 0.72f),
                new Color(1.00f, 0.38f, 0.42f, 0.72f),
                new Color(0.68f, 0.56f, 1.00f, 0.72f)
            };
            for (int i = 0; i < 6; i++)
            {
                int row = i / 3;
                int col = i % 3;
                string iid = _avaIntervIds[i];
                var b = CreateTacticalButton(intCard.transform, $"Interv_{iid}", btnFills[i], btnBorders[i], Color.white, 9f, out _, out _, out _);
                SetAnchoredRect(b.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f + col * 281f, -52f - row * 68f), new Vector2(268f, 58f));
                var t = CreateText(b.transform, "Label", btnTitles[i], 13, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                t.lineSpacing = 1.18f;
                StretchFull(t.gameObject);
                b.onClick.AddListener(() => OnAvATriggerIntervention?.Invoke(iid, _avaCachedSupportSide));
                _avaIntervBtns[i] = b;
            }
        }

        private int ResolveRoundStakeAmount()
        {
            if (_avaRoundStakePreset == -1) return Mathf.Max(1, _avaCachedChips / 2);
            if (_avaRoundStakePreset == -2) return Mathf.Max(1, _avaCachedChips);
            return Mathf.Clamp(_avaRoundStakePreset, 1, Mathf.Max(1, _avaCachedChips));
        }

        // ==================== Directed Spectator Roast Bar ====================
        private void BuildAvARoastBar(Transform parent)
        {
            var bar = CreatePanel(parent, "AvARoastBar", new Color(0.024f, 0.042f, 0.076f, 0.92f), 10f);
            _avaRoastBarRoot = bar;
            SetAnchoredRect(bar, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 232f), new Vector2(960f, 44f));
            AddGlassBorder(bar, new Color(0.38f, 0.72f, 0.96f, 0.48f), 10f);

            var lbl = CreateText(bar.transform, "Lbl", "定向吐槽", 12, new Color(0.98f, 0.84f, 0.42f), TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(lbl.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(62f, 28f));

            var lBtn = CreateSegmentedButton(bar.transform, "TargetLeft", "@AI 01", new Vector2(78f, -7f), new Vector2(156f, 30f), out _avaRoastLeftBg, out _avaRoastLeftBorder, out _avaRoastLeftText);
            _avaRoastLeftText.resizeTextForBestFit = true; _avaRoastLeftText.resizeTextMinSize = 9; _avaRoastLeftText.resizeTextMaxSize = 12;
            lBtn.onClick.AddListener(() => { _avaRoastTargetSide = 0; RefreshAvARoastTargetVisuals(); });

            var rBtn = CreateSegmentedButton(bar.transform, "TargetRight", "@AI 02", new Vector2(240f, -7f), new Vector2(156f, 30f), out _avaRoastRightBg, out _avaRoastRightBorder, out _avaRoastRightText);
            _avaRoastRightText.resizeTextForBestFit = true; _avaRoastRightText.resizeTextMinSize = 9; _avaRoastRightText.resizeTextMaxSize = 12;
            rBtn.onClick.AddListener(() => { _avaRoastTargetSide = 1; RefreshAvARoastTargetVisuals(); });

            var inBox = CreatePanel(bar.transform, "RoastInputBox", new Color(0.012f, 0.022f, 0.044f, 0.98f), 7f);
            SetAnchoredRect(inBox, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(406f, 0f), new Vector2(452f, 30f));
            AddGlassBorder(inBox, new Color(0.38f, 0.68f, 0.90f, 0.45f), 7f);
            var ph = CreateText(inBox.transform, "Ph", "向指定 AI 发送吐槽或建议（AI 自行思考是否遵守）…", 12, new Color(0.50f, 0.64f, 0.78f), TextAnchor.MiddleLeft, FontStyle.Italic);
            StretchFull(ph.gameObject); ph.rectTransform.offsetMin = new Vector2(10f, 2f); ph.rectTransform.offsetMax = new Vector2(-10f, -2f);
            var tx = CreateText(inBox.transform, "Text", "", 13, Color.white, TextAnchor.MiddleLeft, FontStyle.Normal);
            StretchFull(tx.gameObject); tx.rectTransform.offsetMin = new Vector2(10f, 2f); tx.rectTransform.offsetMax = new Vector2(-10f, -2f);
            _avaRoastInput = inBox.AddComponent<InputField>();
            _avaRoastInput.textComponent = tx;
            _avaRoastInput.placeholder = ph;
            _avaRoastInput.lineType = InputField.LineType.SingleLine;
            _avaRoastInput.characterLimit = 90;
            _avaRoastInput.onSubmit.AddListener(_ => SubmitDirectedRoast());

            _avaRoastSendBtn = CreateTacticalButton(bar.transform, "RoastSendBtn", new Color(0.08f, 0.36f, 0.50f, 0.98f), new Color(0.34f, 0.86f, 1.00f, 0.82f), Color.white, 7f, out _, out _, out _);
            SetAnchoredRect(_avaRoastSendBtn.gameObject, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-10f, 0f), new Vector2(82f, 30f));
            var sTxt = CreateText(_avaRoastSendBtn.transform, "Label", "发 送", 13, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(sTxt.gameObject);
            _avaRoastSendBtn.onClick.AddListener(SubmitDirectedRoast);
            RefreshAvARoastTargetVisuals();
        }

        // ==================== First-Person POV & Step-by-Step Operation Demo Deck ====================
        private void BuildAvAFirstPersonDeck(Transform parent)
        {
            var dock = CreateFlatPanel(parent, "AvAFirstPersonDeck", new Color(0.020f, 0.032f, 0.060f, 0.96f));
            _avaFpDeckRoot = dock;
            SetAnchoredRect(dock, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 224f));

            var topLine = CreateFlatPanel(dock.transform, "FpTopLine", new Color(0.24f, 0.80f, 1.00f, 0.95f));
            _avaFpDeckBorder = topLine.GetComponent<Image>();
            SetAnchoredRect(topLine, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 3f));

            // Header bar
            _avaFpHeaderText = CreateText(dock.transform, "FpHeader", "第一人称视角 · AI 01 · 第 1-1 回合", 16, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(_avaFpHeaderText.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -10f), new Vector2(460f, 28f));

            _avaFpStatsText = CreateText(dock.transform, "FpStats", "Lv.1 · 金币 1 · 人口 0/1 · 备战席 0/9", 14, new Color(0.98f, 0.86f, 0.44f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(_avaFpStatsText.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(488f, -10f), new Vector2(680f, 28f));

            var topOppBtn = CreateTacticalButton(dock.transform, "FpTopOppBtn", new Color(0.16f, 0.22f, 0.34f, 0.96f), new Color(0.62f, 0.78f, 0.98f, 0.65f), Color.white, 7f, out _, out _, out _);
            SetAnchoredRect(topOppBtn.gameObject, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-156f, -10f), new Vector2(118f, 28f));
            var topOppLbl = CreateText(topOppBtn.transform, "Label", "对方视角", 12, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(topOppLbl.gameObject);
            topOppBtn.onClick.AddListener(SwitchAvAFirstPersonOpponent);

            var topBackBtn = CreateTacticalButton(dock.transform, "FpTopBackBtn", new Color(0.08f, 0.30f, 0.44f, 0.96f), new Color(0.32f, 0.84f, 1f, 0.78f), Color.white, 7f, out _, out _, out _);
            SetAnchoredRect(topBackBtn.gameObject, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -10f), new Vector2(130f, 28f));
            var topBackLbl = CreateText(topBackBtn.transform, "Label", "返回押注界面", 12, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(topBackLbl.gameObject);
            topBackBtn.onClick.AddListener(CloseAvAFirstPerson);

            // Left Step Control Card (x=16, w=396, h=164)
            var ctrl = CreatePanel(dock.transform, "FpCtrlCard", new Color(0.036f, 0.058f, 0.100f, 0.94f), 10f);
            SetAnchoredRect(ctrl, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(16f, 12f), new Vector2(396f, 164f));
            AddGlassBorder(ctrl, new Color(0.98f, 0.78f, 0.30f, 0.44f), 10f);

            _avaFpStepTitleText = CreateText(ctrl.transform, "StepTitle", "本回合初始商店", 15, new Color(0.42f, 0.90f, 1f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(_avaFpStepTitleText.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(-28f, 26f));

            _avaFpStepDescText = CreateText(ctrl.transform, "StepDesc", "点击下方「操作演示」，每点击一次展示 AI 的下一步操作。", 14, new Color(0.92f, 0.96f, 1f), TextAnchor.UpperLeft, FontStyle.Normal);
            _avaFpStepDescText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _avaFpStepDescText.lineSpacing = 1.28f;
            SetAnchoredRect(_avaFpStepDescText.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -42f), new Vector2(-28f, 58f));

            _avaFpDemoStepBtn = CreateTacticalButton(ctrl.transform, "FpDemoStepBtn", new Color(0.06f, 0.40f, 0.30f, 0.98f), new Color(0.28f, 0.94f, 0.72f, 0.90f), Color.white, 9f, out _, out _, out _);
            SetAnchoredRect(_avaFpDemoStepBtn.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(368f, 46f));
            _avaFpDemoStepBtnText = CreateText(_avaFpDemoStepBtn.transform, "Label", "▶ 操作演示", 16, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(_avaFpDemoStepBtnText.gameObject);
            _avaFpDemoStepBtn.onClick.AddListener(AdvanceAvAFirstPersonStep);

            _avaFpDoneBtnRow = new GameObject("FpDoneBtnRow");
            _avaFpDoneBtnRow.transform.SetParent(ctrl.transform, false);
            SetAnchoredRect(_avaFpDoneBtnRow, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(368f, 46f));

            var doneBackBtn = CreateTacticalButton(_avaFpDoneBtnRow.transform, "DoneBackBtn", new Color(0.08f, 0.34f, 0.50f, 0.98f), new Color(0.32f, 0.84f, 1f, 0.88f), Color.white, 8f, out _, out _, out _);
            SetAnchoredRect(doneBackBtn.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(142f, 44f));
            var dbLbl = CreateText(doneBackBtn.transform, "Label", "返回押注界面", 14, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(dbLbl.gameObject);
            doneBackBtn.onClick.AddListener(CloseAvAFirstPerson);

            var doneOppBtn = CreateTacticalButton(_avaFpDoneBtnRow.transform, "DoneOppBtn", new Color(0.46f, 0.20f, 0.22f, 0.98f), new Color(0.98f, 0.52f, 0.44f, 0.88f), Color.white, 8f, out _, out _, out _);
            SetAnchoredRect(doneOppBtn.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(150f, 0f), new Vector2(130f, 44f));
            _avaFpDoneSwitchText = CreateText(doneOppBtn.transform, "Label", "对方视角", 14, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(_avaFpDoneSwitchText.gameObject);
            doneOppBtn.onClick.AddListener(SwitchAvAFirstPersonOpponent);

            var replayBtn = CreateTacticalButton(_avaFpDoneBtnRow.transform, "DoneReplayBtn", new Color(0.14f, 0.20f, 0.30f, 0.96f), new Color(0.58f, 0.72f, 0.88f, 0.68f), Color.white, 8f, out _, out _, out _);
            SetAnchoredRect(replayBtn.gameObject, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(80f, 44f));
            var rpLbl = CreateText(replayBtn.transform, "Label", "重播", 14, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(rpLbl.gameObject);
            replayBtn.onClick.AddListener(RestartAvAFirstPersonDemo);
            _avaFpDoneBtnRow.SetActive(false);

            // Right 5-card shop grid (x=426, total w=1478 -> 5 * 286 + 4 * 12)
            for (int i = 0; i < 5; i++)
            {
                float sx = 426f + i * 298f;
                var slot = CreatePanel(dock.transform, $"FpShopSlot_{i}", new Color(0.044f, 0.068f, 0.114f, 0.96f), 9f);
                _avaFpSlotRoots[i] = slot;
                SetAnchoredRect(slot, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(sx, 40f), new Vector2(286f, 136f));
                var border = AddGlassBorder(slot, new Color(0.42f, 0.58f, 0.78f, 0.50f), 9f);
                _avaFpSlotBorders[i] = border;

                var barTop = CreateFlatPanel(slot.transform, "CostBar", new Color(0.45f, 0.72f, 0.92f));
                _avaFpSlotTopBars[i] = barTop.GetComponent<Image>();
                SetAnchoredRect(barTop, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(-18f, 4f));

                var avGo = new GameObject("Avatar");
                avGo.transform.SetParent(slot.transform, false);
                SetAnchoredRect(avGo, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, -2f), new Vector2(82f, 108f));
                var avImg = avGo.AddComponent<RawImage>();
                avImg.color = Color.white;
                avImg.raycastTarget = false;
                _avaFpSlotAvatars[i] = avImg;

                var nm = CreateText(slot.transform, "Name", "", 17, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
                nm.resizeTextForBestFit = true; nm.resizeTextMinSize = 12; nm.resizeTextMaxSize = 17;
                SetAnchoredRect(nm.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(106f, -18f), new Vector2(-176f, 28f));
                _avaFpSlotNames[i] = nm;

                var cs = CreateText(slot.transform, "Cost", "1 金", 15, new Color(1f, 0.86f, 0.36f), TextAnchor.MiddleRight, FontStyle.Bold);
                SetAnchoredRect(cs.gameObject, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-12f, -18f), new Vector2(60f, 28f));
                _avaFpSlotCosts[i] = cs;

                var tg = CreateText(slot.transform, "Tags", "", 12, new Color(0.76f, 0.88f, 0.98f), TextAnchor.UpperLeft, FontStyle.Normal);
                tg.horizontalOverflow = HorizontalWrapMode.Wrap;
                tg.lineSpacing = 1.25f;
                SetAnchoredRect(tg.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(106f, -52f), new Vector2(-118f, 68f));
                _avaFpSlotTags[i] = tg;

                var emptyLbl = CreateText(slot.transform, "Empty", "空槽位", 14, new Color(0.45f, 0.54f, 0.66f), TextAnchor.MiddleCenter, FontStyle.Normal);
                StretchFull(emptyLbl.gameObject);
                _avaFpSlotEmptyLabels[i] = emptyLbl.gameObject;
                emptyLbl.gameObject.SetActive(false);

                var sold = CreatePanel(slot.transform, "SoldOverlay", new Color(0.012f, 0.020f, 0.036f, 0.80f), 9f);
                StretchFull(sold);
                var soldPill = CreatePanel(sold.transform, "StampPill", new Color(0.06f, 0.09f, 0.14f, 0.96f), 6f);
                SetAnchoredRect(soldPill, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(106f, 34f));
                AddGlassBorder(soldPill, new Color(0.84f, 0.92f, 1f, 0.55f), 6f);
                var soldStamp = CreateText(soldPill.transform, "Stamp", "已购入", 17, new Color(0.94f, 0.97f, 1f, 0.96f), TextAnchor.MiddleCenter, FontStyle.Bold);
                StretchFull(soldStamp.gameObject);
                sold.SetActive(false);
                _avaFpSlotSoldOverlays[i] = sold;

                var hl = CreatePanel(slot.transform, "HlBadge", new Color(0.96f, 0.72f, 0.14f, 0.98f), 6f);
                SetAnchoredRect(hl, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-10f, 8f), new Vector2(94f, 24f));
                var hlLbl = CreateText(hl.transform, "Label", "★ 本步买入", 12, new Color(0.08f, 0.06f, 0.02f), TextAnchor.MiddleCenter, FontStyle.Bold);
                StretchFull(hlLbl.gameObject);
                hl.SetActive(false);
                _avaFpSlotHlBadges[i] = hl;
            }

            // Bottom roster strip (board + bench snapshot for current step)
            _avaFpRosterText = CreateText(dock.transform, "FpRoster", "上阵：无   |   备战席：无", 12, new Color(0.82f, 0.92f, 1f), TextAnchor.MiddleLeft, FontStyle.Bold);
            _avaFpRosterText.supportRichText = true;
            SetAnchoredRect(_avaFpRosterText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(428f, 10f), new Vector2(-444f, 24f));

            dock.SetActive(false);
        }

        private void RefreshAvAFirstPersonView()
        {
            if (!_avaFpActive || _avaFpDeckRoot == null) return;
            var bot = _avaCachedBots[_avaFpSide];
            if (bot == null) return;

            string sideName = _avaFpSide == 0 ? _avaCachedLeftName : _avaCachedRightName;
            string oppName = _avaFpSide == 0 ? _avaCachedRightName : _avaCachedLeftName;
            Color accent = _avaFpSide == 0 ? new Color(0.24f, 0.80f, 1.00f) : new Color(0.98f, 0.40f, 0.36f);
            if (_avaFpDeckBorder != null) _avaFpDeckBorder.color = accent;

            var steps = bot.RoundReplaySteps;
            int totalOps = Mathf.Max(0, steps.Count - 1);
            int roundNum = steps.Count > 0 ? bot.ReplayRound : bot.CurrentRound;
            if (_avaFpHeaderText != null)
                _avaFpHeaderText.text = $"第一人称视角 · {sideName} · 第 {StrongholdTraitCatalog.FormatRoundLabel(roundNum)} 回合";
            if (_avaFpDoneSwitchText != null)
                _avaFpDoneSwitchText.text = $"对方视角";

            bool isFinished = _avaFpStepCursor > totalOps;
            PvABotController.BotReplayStep step = null;
            if (steps.Count > 0)
            {
                int idx = Mathf.Clamp(_avaFpStepCursor, 0, steps.Count - 1);
                step = steps[idx];
            }

            if (step != null)
            {
                int xpNext = bot.CurrentXpToNext;
                string xpStr = xpNext > 0 ? $"{step.Xp}/{xpNext}" : "MAX";
                if (_avaFpStatsText != null)
                    _avaFpStatsText.text = $"Lv.{step.Level} ({xpStr})  ·  金币 {step.Gold}  ·  上阵 {step.DeployedPop}/{step.Level}  ·  备战席 {step.Bench.Count}/9" + (step.FreeRefresh ? "  ·  免费刷新!" : "");

                if (_avaFpRosterText != null)
                {
                    var bList = new List<string>();
                    for (int i = 0; i < step.Board.Count; i++)
                        bList.Add($"{step.Board[i].Star}★{step.Board[i].Def.name}");
                    var bnList = new List<string>();
                    for (int i = 0; i < step.Bench.Count; i++)
                        bnList.Add($"{step.Bench[i].Star}★{step.Bench[i].Def.name}");
                    string bStr = bList.Count > 0 ? string.Join("  ", bList) : "无";
                    string bnStr = bnList.Count > 0 ? string.Join("  ", bnList) : "无";
                    _avaFpRosterText.text = $"<color=#6CE0FF>上阵：</color>{bStr}    <color=#7892AA>|</color>    <color=#FFD870>备战席：</color>{bnStr}";
                }

                // Populate 5 authentic shop cards for this step
                for (int i = 0; i < 5; i++)
                {
                    var s = step.Shop[i];
                    bool hasDef = s != null && s.Def != null;
                    bool isHl = !isFinished && step.HighlightShopSlot == i;
                    _avaFpSlotEmptyLabels[i].SetActive(!hasDef);
                    _avaFpSlotAvatars[i].gameObject.SetActive(hasDef);
                    _avaFpSlotNames[i].gameObject.SetActive(hasDef);
                    _avaFpSlotCosts[i].gameObject.SetActive(hasDef);
                    _avaFpSlotTags[i].gameObject.SetActive(hasDef);
                    _avaFpSlotHlBadges[i].SetActive(isHl);
                    _avaFpSlotSoldOverlays[i].SetActive(hasDef && s.Purchased);

                    if (!hasDef)
                    {
                        _avaFpSlotTopBars[i].color = new Color(0.28f, 0.36f, 0.46f);
                        _avaFpSlotBorders[i].color = new Color(0.32f, 0.42f, 0.56f, 0.40f);
                        continue;
                    }

                    Color costCol = GetCostColor(s.Def.cost);
                    _avaFpSlotTopBars[i].color = isHl ? new Color(1f, 0.84f, 0.24f) : costCol;
                    _avaFpSlotBorders[i].color = isHl
                        ? new Color(1f, 0.84f, 0.24f, 0.98f)
                        : new Color(costCol.r, costCol.g, costCol.b, s.Purchased ? 0.26f : 0.72f);

                    Texture2D tex = GetCachedAvatar(s.Def.avatarResource);
                    _avaFpSlotAvatars[i].texture = tex;
                    _avaFpSlotAvatars[i].color = tex != null ? Color.white : new Color(0.2f, 0.25f, 0.35f, 0.5f);
                    _avaFpSlotNames[i].text = s.Def.name;
                    _avaFpSlotCosts[i].text = $"{s.EffectiveCost} 金";
                    string fStr = s.Def.factions != null ? string.Join(" / ", s.Def.factions) : "";
                    string cStr = s.Def.classes != null ? string.Join(" / ", s.Def.classes) : "";
                    _avaFpSlotTags[i].text = $"{fStr}\n<color=#9FD0F0>{cStr}</color>";
                }
            }

            if (isFinished)
            {
                if (_avaFpStepTitleText != null)
                {
                    _avaFpStepTitleText.text = $"操作演示结束（共 {totalOps} 步）";
                    _avaFpStepTitleText.color = new Color(1f, 0.84f, 0.32f);
                }
                if (_avaFpStepDescText != null)
                {
                    _avaFpStepDescText.text = "操作结束，您可以选择返回押注界面或者对方视角。";
                    _avaFpStepDescText.color = new Color(1f, 0.92f, 0.58f);
                }
                _avaFpDemoStepBtn.gameObject.SetActive(false);
                _avaFpDoneBtnRow.SetActive(true);
            }
            else
            {
                _avaFpDemoStepBtn.gameObject.SetActive(true);
                _avaFpDoneBtnRow.SetActive(false);
                if (_avaFpStepCursor == 0)
                {
                    if (_avaFpStepTitleText != null)
                    {
                        _avaFpStepTitleText.text = $"本回合初始商店（待演示 {totalOps} 步）";
                        _avaFpStepTitleText.color = accent;
                    }
                    if (_avaFpStepDescText != null)
                    {
                        _avaFpStepDescText.text = totalOps > 0
                            ? $"当前为 {sideName} 本回合操作前的初始 5 格商店。\n点击下方「操作演示」，每点击一次展示一步 AI 操作！"
                            : $"当前为 {sideName} 本回合初始 5 格商店（本回合暂无已执行操作）。";
                        _avaFpStepDescText.color = new Color(0.92f, 0.96f, 1f);
                    }
                    if (_avaFpDemoStepBtnText != null)
                        _avaFpDemoStepBtnText.text = totalOps > 0 ? "▶ 操作演示" : "结束查看 →";
                }
                else
                {
                    if (_avaFpStepTitleText != null)
                    {
                        _avaFpStepTitleText.text = $"第 {_avaFpStepCursor}/{totalOps} 步 · {FormatReplayOpLabel(step?.OpType)}";
                        _avaFpStepTitleText.color = new Color(0.32f, 0.96f, 0.72f);
                    }
                    if (_avaFpStepDescText != null)
                    {
                        _avaFpStepDescText.text = step != null ? step.ActionText : "";
                        _avaFpStepDescText.color = Color.white;
                    }
                    if (_avaFpDemoStepBtnText != null)
                        _avaFpDemoStepBtnText.text = _avaFpStepCursor < totalOps
                            ? $"下一步操作 ({_avaFpStepCursor + 1}/{totalOps}) →"
                            : "完成演示 →";
                }
            }
        }

        private static string FormatReplayOpLabel(string op)
        {
            switch (op)
            {
                case "buy": return "购入干员";
                case "sell": return "出售干员";
                case "refresh": return "刷新商店";
                case "buy_xp": return "购买经验";
                case "deploy": return "上阵部署";
                case "bench": return "撤回备战席";
                case "move": return "调整站位";
                default: return "操作";
            }
        }

        private void RefreshStakePresetHighlight()
        {
            int[] stVals = { 50, 100, 200, -1, -2 };
            for (int i = 0; i < 5; i++)
                StyleSegment(_avaStakeBgs[i], _avaStakeBorders[i], _avaStakeTexts[i], _avaRoundStakePreset == stVals[i], new Color(0.98f, 0.78f, 0.28f));
        }

        // ==================== Pre-Match Press Conference & Champion Bet Modal ====================
        private void BuildAvAPreMatchModal(Transform parent)
        {
            _avaPreMatchModal = CreatePanel(parent, "AvAPreMatchModal", new Color(0.008f, 0.015f, 0.032f, 0.84f));
            StretchFull(_avaPreMatchModal);
            var blocker = _avaPreMatchModal.GetComponent<Image>();
            blocker.raycastTarget = true;

            var card = CreatePanel(_avaPreMatchModal.transform, "Card", new Color(0.030f, 0.050f, 0.090f, 0.98f), 14f);
            SetAnchoredRect(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 640f));
            AddGlassBorder(card, new Color(0.98f, 0.76f, 0.28f, 0.62f), 14f);

            var topAcc = CreateFlatPanel(card.transform, "TopAcc", new Color(0.98f, 0.76f, 0.28f, 0.95f));
            SetAnchoredRect(topAcc, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(-48f, 3f));

            var title = CreateText(card.transform, "Title", "1v1 竞猜模式 · 赛前发布会与冠军预测", 26, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(title.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(-48f, 36f));
            var sub = CreateText(card.transform, "Sub", "正式开战前，你可以先向双方 AI 提问打探策略，再押注你认为最终会赢的一方！（每 8 回合可加注或改注）", 13, new Color(0.72f, 0.86f, 0.96f), TextAnchor.MiddleCenter, FontStyle.Normal);
            SetAnchoredRect(sub.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -58f), new Vector2(-48f, 22f));

            // Dual AI Interview Reply Cards
            var blueBox = CreatePanel(card.transform, "BlueReplyBox", new Color(0.020f, 0.045f, 0.082f, 0.96f), 10f);
            SetAnchoredRect(blueBox, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -96f), new Vector2(442f, 148f));
            AddGlassBorder(blueBox, new Color(0.24f, 0.80f, 1.00f, 0.56f), 10f);
            _avaPreBlueHdrText = CreateText(blueBox.transform, "Hdr", "AI 01 发言（左半场）", 14, new Color(0.42f, 0.90f, 1f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(_avaPreBlueHdrText.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(-28f, 24f));
            _avaPreBlueReplyText = CreateText(blueBox.transform, "Body", "", 14, new Color(0.92f, 0.96f, 1f), TextAnchor.UpperLeft, FontStyle.Normal);
            _avaPreBlueReplyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _avaPreBlueReplyText.lineSpacing = 1.28f;
            SetAnchoredRect(_avaPreBlueReplyText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -14f), new Vector2(-28f, -48f));

            var redBox = CreatePanel(card.transform, "RedReplyBox", new Color(0.060f, 0.028f, 0.046f, 0.96f), 10f);
            SetAnchoredRect(redBox, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -96f), new Vector2(442f, 148f));
            AddGlassBorder(redBox, new Color(0.98f, 0.40f, 0.36f, 0.56f), 10f);
            _avaPreRedHdrText = CreateText(redBox.transform, "Hdr", "AI 02 发言（右半场）", 14, new Color(1.00f, 0.56f, 0.50f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(_avaPreRedHdrText.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(-28f, 24f));
            _avaPreRedReplyText = CreateText(redBox.transform, "Body", "", 14, new Color(0.96f, 0.92f, 0.94f), TextAnchor.UpperLeft, FontStyle.Normal);
            _avaPreRedReplyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _avaPreRedReplyText.lineSpacing = 1.28f;
            SetAnchoredRect(_avaPreRedReplyText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -14f), new Vector2(-28f, -48f));

            // Quick interview chips
            string[] quickQs = { "你们这把打算主玩什么体系？", "你觉得自己最怕什么克制？", "赛前放一句狠话给对手！" };
            string[] quickLbls = { "问：主玩什么体系？", "问：最怕什么克制？", "问：赛前放一句狠话！" };
            for (int i = 0; i < 3; i++)
            {
                string qq = quickQs[i];
                var qb = CreateTacticalButton(card.transform, $"QuickQ_{i}", new Color(0.08f, 0.14f, 0.24f, 0.95f), new Color(0.42f, 0.72f, 0.94f, 0.48f), Color.white, 7f, out _, out _, out _);
                SetAnchoredRect(qb.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f + i * 214f, -264f), new Vector2(202f, 32f));
                var qt = CreateText(qb.transform, "Label", quickLbls[i], 12, new Color(0.84f, 0.94f, 1f), TextAnchor.MiddleCenter, FontStyle.Bold);
                StretchFull(qt.gameObject);
                qb.onClick.AddListener(() => { if (_avaPreQuestionInput != null) _avaPreQuestionInput.text = qq; TriggerPreMatchInterview(qq); });
            }

            // Custom Question Input
            var qBox = CreatePanel(card.transform, "QInputBox", new Color(0.016f, 0.028f, 0.052f, 0.98f), 8f);
            SetAnchoredRect(qBox, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -310f), new Vector2(724f, 42f));
            AddGlassBorder(qBox, new Color(0.36f, 0.68f, 0.90f, 0.52f), 8f);
            var qPh = CreateText(qBox.transform, "Placeholder", "输入任意问题采访双方 AI 的策略思路…", 14, new Color(0.48f, 0.60f, 0.72f), TextAnchor.MiddleLeft, FontStyle.Italic);
            StretchFull(qPh.gameObject); qPh.rectTransform.offsetMin = new Vector2(14f, 2f); qPh.rectTransform.offsetMax = new Vector2(-14f, -2f);
            var qTxt = CreateText(qBox.transform, "Text", "", 15, Color.white, TextAnchor.MiddleLeft, FontStyle.Normal);
            StretchFull(qTxt.gameObject); qTxt.rectTransform.offsetMin = new Vector2(14f, 2f); qTxt.rectTransform.offsetMax = new Vector2(-14f, -2f);
            _avaPreQuestionInput = qBox.AddComponent<InputField>();
            _avaPreQuestionInput.textComponent = qTxt;
            _avaPreQuestionInput.placeholder = qPh;
            _avaPreQuestionInput.caretColor = new Color(0.24f, 0.92f, 0.72f, 1f);
            _avaPreQuestionInput.customCaretColor = true;
            _avaPreQuestionInput.lineType = InputField.LineType.SingleLine;

            _avaPreAskBtn = CreateTacticalButton(card.transform, "AskBothBtn", new Color(0.10f, 0.28f, 0.42f, 0.98f), new Color(0.34f, 0.84f, 1.00f, 0.74f), Color.white, 8f, out _, out _, out _);
            SetAnchoredRect(_avaPreAskBtn.gameObject, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -310f), new Vector2(168f, 42f));
            var askLbl = CreateText(_avaPreAskBtn.transform, "Label", "提问双方 AI", 14, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(askLbl.gameObject);
            _avaPreAskBtn.onClick.AddListener(() =>
            {
                string q = _avaPreQuestionInput != null && !string.IsNullOrWhiteSpace(_avaPreQuestionInput.text)
                    ? _avaPreQuestionInput.text.Trim()
                    : "你们这把打算主玩什么体系？";
                TriggerPreMatchInterview(q);
            });

            // Divider
            var sep = CreateFlatPanel(card.transform, "Sep", new Color(1f, 1f, 1f, 0.14f));
            SetAnchoredRect(sep, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -374f), new Vector2(-56f, 1f));

            _avaPreOddsText = CreateText(card.transform, "OddsInfo", "赛前初始夺冠赔率：AI 01 1.90x  VS  AI 02 1.90x", 14, new Color(0.96f, 0.88f, 0.62f), TextAnchor.MiddleCenter, FontStyle.Bold);
            _avaPreOddsText.supportRichText = true;
            SetAnchoredRect(_avaPreOddsText.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -390f), new Vector2(-56f, 26f));

            var pickB = CreateSegmentedButton(card.transform, "ChampBlue", "看好 AI 01 夺冠", new Vector2(120f, -430f), new Vector2(340f, 52f), out _avaPreBlueBg, out _avaPreBlueBorder, out _avaPreBlueText);
            _avaPreBlueText.fontSize = 15;
            _avaPreBlueText.resizeTextForBestFit = true; _avaPreBlueText.resizeTextMinSize = 11; _avaPreBlueText.resizeTextMaxSize = 16;
            pickB.onClick.AddListener(() => { _avaPreChampSide = 0; RefreshAvAPreMatchVisuals(); });
            var pickR = CreateSegmentedButton(card.transform, "ChampRed", "看好 AI 02 夺冠", new Vector2(500f, -430f), new Vector2(340f, 52f), out _avaPreRedBg, out _avaPreRedBorder, out _avaPreRedText);
            _avaPreRedText.fontSize = 15;
            _avaPreRedText.resizeTextForBestFit = true; _avaPreRedText.resizeTextMinSize = 11; _avaPreRedText.resizeTextMaxSize = 16;
            pickR.onClick.AddListener(() => { _avaPreChampSide = 1; RefreshAvAPreMatchVisuals(); });

            for (int i = 0; i < 4; i++)
            {
                int sv = ChampStakePresets[i];
                var sb = CreateSegmentedButton(card.transform, $"PreStake_{i}", $"押 {sv} 筹码", new Vector2(150f + i * 170f, -498f), new Vector2(154f, 36f), out _avaPreStakeBgs[i], out _avaPreStakeBorders[i], out _avaPreStakeTexts[i]);
                sb.onClick.AddListener(() => { _avaPreChampStake = sv; RefreshAvAPreMatchVisuals(); });
            }

            var startBtn = CreateTacticalButton(card.transform, "ConfirmStartAvA", new Color(0.05f, 0.38f, 0.28f, 0.98f), new Color(0.24f, 0.92f, 0.72f, 0.90f), Color.white, 10f, out _, out _, out _);
            SetAnchoredRect(startBtn.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(380f, 52f));
            var sLbl = CreateText(startBtn.transform, "Label", "锁定冠军注单 · 比赛正式开始！", 17, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(sLbl.gameObject);
            startBtn.onClick.AddListener(() =>
            {
                _avaPreMatchModal.SetActive(false);
                OnAvAConfirmPreMatch?.Invoke(_avaPreChampSide, _avaPreChampStake);
            });

            _avaPreMatchModal.SetActive(false);
        }

        private void TriggerPreMatchInterview(string q)
        {
            if (_avaPreBlueReplyText != null) _avaPreBlueReplyText.text = $"{_avaCachedLeftName} 思考回应中…";
            if (_avaPreRedReplyText != null) _avaPreRedReplyText.text = $"{_avaCachedRightName} 思考回应中…";
            OnAvAAskStrategy?.Invoke(q, (b, r) =>
            {
                if (_avaPreBlueReplyText != null && !string.IsNullOrEmpty(b)) _avaPreBlueReplyText.text = $"“{b}”";
                if (_avaPreRedReplyText != null && !string.IsNullOrEmpty(r)) _avaPreRedReplyText.text = $"“{r}”";
            });
        }

        private void RefreshAvAPreMatchVisuals()
        {
            StyleSegment(_avaPreBlueBg, _avaPreBlueBorder, _avaPreBlueText, _avaPreChampSide == 0, new Color(0.24f, 0.80f, 1.00f));
            StyleSegment(_avaPreRedBg, _avaPreRedBorder, _avaPreRedText, _avaPreChampSide == 1, new Color(0.98f, 0.40f, 0.36f));
            for (int i = 0; i < 4; i++)
                StyleSegment(_avaPreStakeBgs[i], _avaPreStakeBorders[i], _avaPreStakeTexts[i], _avaPreChampStake == ChampStakePresets[i], new Color(0.98f, 0.78f, 0.28f));
        }

        // ==================== Every-8-Round Checkpoint Modal ====================
        private void BuildAvACheckpointModal(Transform parent)
        {
            _avaCheckpointModal = CreatePanel(parent, "AvACheckpointModal", new Color(0.008f, 0.015f, 0.032f, 0.84f));
            StretchFull(_avaCheckpointModal);
            _avaCheckpointModal.GetComponent<Image>().raycastTarget = true;

            var card = CreatePanel(_avaCheckpointModal.transform, "Card", new Color(0.030f, 0.050f, 0.090f, 0.98f), 14f);
            SetAnchoredRect(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 560f));
            AddGlassBorder(card, new Color(0.98f, 0.76f, 0.28f, 0.62f), 14f);

            var topAcc = CreateFlatPanel(card.transform, "TopAcc", new Color(0.98f, 0.76f, 0.28f, 0.95f));
            SetAnchoredRect(topAcc, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(-44f, 3f));

            _avaCpTitleText = CreateText(card.transform, "Title", "阶段中场休息（已完成 1-8）· 是否加注或改注？", 24, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(_avaCpTitleText.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(-48f, 34f));

            var bs = CreatePanel(card.transform, "BlueStats", new Color(0.020f, 0.045f, 0.082f, 0.95f), 9f);
            SetAnchoredRect(bs, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -72f), new Vector2(404f, 70f));
            AddGlassBorder(bs, new Color(0.24f, 0.80f, 1.00f, 0.52f), 9f);
            _avaCpBlueStatsText = CreateText(bs.transform, "Text", "", 13, new Color(0.88f, 0.96f, 1f), TextAnchor.MiddleLeft, FontStyle.Bold);
            _avaCpBlueStatsText.lineSpacing = 1.3f;
            SetAnchoredRect(_avaCpBlueStatsText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-24f, -12f));

            var rs = CreatePanel(card.transform, "RedStats", new Color(0.060f, 0.028f, 0.046f, 0.95f), 9f);
            SetAnchoredRect(rs, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -72f), new Vector2(404f, 70f));
            AddGlassBorder(rs, new Color(0.98f, 0.40f, 0.36f, 0.52f), 9f);
            _avaCpRedStatsText = CreateText(rs.transform, "Text", "", 13, new Color(0.98f, 0.92f, 0.94f), TextAnchor.MiddleLeft, FontStyle.Bold);
            _avaCpRedStatsText.lineSpacing = 1.3f;
            SetAnchoredRect(_avaCpRedStatsText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-24f, -12f));

            _avaCpCurBetText = CreateText(card.transform, "CurBet", "", 14, new Color(0.96f, 0.88f, 0.56f), TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(_avaCpCurBetText.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -158f), new Vector2(-48f, 24f));
            _avaCpOddsText = CreateText(card.transform, "Odds", "", 14, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            _avaCpOddsText.supportRichText = true;
            SetAnchoredRect(_avaCpOddsText.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -186f), new Vector2(-48f, 24f));

            // Optional mid-match interview
            var brBox = CreatePanel(card.transform, "CpBlueReply", new Color(0.02f, 0.04f, 0.075f, 0.92f), 8f);
            SetAnchoredRect(brBox, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -222f), new Vector2(404f, 84f));
            _avaCpBlueReplyText = CreateText(brBox.transform, "Body", "", 13, new Color(0.84f, 0.95f, 1f), TextAnchor.MiddleLeft, FontStyle.Normal);
            _avaCpBlueReplyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            SetAnchoredRect(_avaCpBlueReplyText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-24f, -12f));

            var rrBox = CreatePanel(card.transform, "CpRedReply", new Color(0.055f, 0.026f, 0.042f, 0.92f), 8f);
            SetAnchoredRect(rrBox, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -222f), new Vector2(404f, 84f));
            _avaCpRedReplyText = CreateText(rrBox.transform, "Body", "", 13, new Color(0.98f, 0.90f, 0.92f), TextAnchor.MiddleLeft, FontStyle.Normal);
            _avaCpRedReplyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            SetAnchoredRect(_avaCpRedReplyText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-24f, -12f));

            var cqBox = CreatePanel(card.transform, "CpQBox", new Color(0.016f, 0.028f, 0.052f, 0.98f), 7f);
            SetAnchoredRect(cqBox, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -318f), new Vector2(648f, 38f));
            AddGlassBorder(cqBox, new Color(0.36f, 0.68f, 0.90f, 0.50f), 7f);
            var cPh = CreateText(cqBox.transform, "Ph", "可选：追问双方下半场变阵思路…", 13, new Color(0.48f, 0.60f, 0.72f), TextAnchor.MiddleLeft, FontStyle.Italic);
            StretchFull(cPh.gameObject); cPh.rectTransform.offsetMin = new Vector2(12f, 2f); cPh.rectTransform.offsetMax = new Vector2(-12f, -2f);
            var cTxt = CreateText(cqBox.transform, "Text", "", 14, Color.white, TextAnchor.MiddleLeft, FontStyle.Normal);
            StretchFull(cTxt.gameObject); cTxt.rectTransform.offsetMin = new Vector2(12f, 2f); cTxt.rectTransform.offsetMax = new Vector2(-12f, -2f);
            _avaCpQuestionInput = cqBox.AddComponent<InputField>();
            _avaCpQuestionInput.textComponent = cTxt;
            _avaCpQuestionInput.placeholder = cPh;
            _avaCpQuestionInput.lineType = InputField.LineType.SingleLine;

            var cAsk = CreateTacticalButton(card.transform, "CpAskBtn", new Color(0.10f, 0.28f, 0.42f, 0.98f), new Color(0.34f, 0.84f, 1f, 0.72f), Color.white, 7f, out _, out _, out _);
            SetAnchoredRect(cAsk.gameObject, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -318f), new Vector2(162f, 38f));
            var caLbl = CreateText(cAsk.transform, "Label", "追问双方 AI", 13, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(caLbl.gameObject);
            cAsk.onClick.AddListener(() =>
            {
                string q = _avaCpQuestionInput != null && !string.IsNullOrWhiteSpace(_avaCpQuestionInput.text)
                    ? _avaCpQuestionInput.text.Trim()
                    : "下半场你们怎么调整阵容？";
                if (_avaCpBlueReplyText != null) _avaCpBlueReplyText.text = $"{_avaCachedLeftName} 思考中…";
                if (_avaCpRedReplyText != null) _avaCpRedReplyText.text = $"{_avaCachedRightName} 思考中…";
                OnAvAAskStrategy?.Invoke(q, (b, r) =>
                {
                    if (_avaCpBlueReplyText != null && !string.IsNullOrEmpty(b)) _avaCpBlueReplyText.text = $"“{b}”";
                    if (_avaCpRedReplyText != null && !string.IsNullOrEmpty(r)) _avaCpRedReplyText.text = $"“{r}”";
                });
            });

            // Stake amount selector for Add / Switch
            for (int i = 0; i < 4; i++)
            {
                int sv = ChampStakePresets[i];
                var sb = CreateSegmentedButton(card.transform, $"CpStake_{i}", $"金额 {sv}", new Vector2(128f + i * 160f, -386f), new Vector2(144f, 34f), out _avaCpStakeBgs[i], out _avaCpStakeBorders[i], out _avaCpStakeTexts[i]);
                sb.onClick.AddListener(() => { _avaCpStake = sv; RefreshAvACheckpointStakeVisuals(); });
            }

            // 3 Decision Buttons
            var keepBtn = CreateTacticalButton(card.transform, "CpKeepBtn", new Color(0.10f, 0.22f, 0.34f, 0.96f), new Color(0.56f, 0.78f, 0.96f, 0.65f), Color.white, 9f, out _, out _, out _);
            SetAnchoredRect(keepBtn.gameObject, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(28f, 30f), new Vector2(256f, 52f));
            var kLbl = CreateText(keepBtn.transform, "Label", "维持原注 · 继续下一阶段", 15, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(kLbl.gameObject);
            keepBtn.onClick.AddListener(() => { _avaCheckpointModal.SetActive(false); OnAvACheckpointKeep?.Invoke(); });

            var addBtn = CreateTacticalButton(card.transform, "CpAddBtn", new Color(0.05f, 0.38f, 0.28f, 0.98f), new Color(0.24f, 0.92f, 0.72f, 0.88f), Color.white, 9f, out _, out _, out _);
            SetAnchoredRect(addBtn.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(256f, 52f));
            var aLbl = CreateText(addBtn.transform, "Label", "加注当前支持方", 16, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(aLbl.gameObject);
            addBtn.onClick.AddListener(() => { _avaCheckpointModal.SetActive(false); OnAvACheckpointAdd?.Invoke(_avaCpStake); });

            var swBtn = CreateTacticalButton(card.transform, "CpSwitchBtn", new Color(0.52f, 0.16f, 0.18f, 0.98f), new Color(0.98f, 0.44f, 0.42f, 0.86f), Color.white, 9f, out _, out _, out _);
            SetAnchoredRect(swBtn.gameObject, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 30f), new Vector2(256f, 52f));
            _avaCpSwitchBtnText = CreateText(swBtn.transform, "Label", "反手改注换边", 16, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(_avaCpSwitchBtnText.gameObject);
            swBtn.onClick.AddListener(() => { _avaCheckpointModal.SetActive(false); OnAvACheckpointSwitch?.Invoke(1 - _avaCpCurrentSide, _avaCpStake); });

            _avaCheckpointModal.SetActive(false);
        }

        private void RefreshAvACheckpointStakeVisuals()
        {
            for (int i = 0; i < 4; i++)
                StyleSegment(_avaCpStakeBgs[i], _avaCpStakeBorders[i], _avaCpStakeTexts[i], _avaCpStake == ChampStakePresets[i], new Color(0.98f, 0.78f, 0.28f));
        }
    }
}
