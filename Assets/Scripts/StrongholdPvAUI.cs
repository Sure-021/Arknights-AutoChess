using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ArknightsAutoChess
{
    public partial class StrongholdHudBuilder
    {
        // ==================== PvA Events & State ====================
        public event Action<bool> OnSetPvAMode;
        public event Action<bool> OnSetUseOfflineBot;
        public event Action<bool> OnSetAvABlackWhistle;
        public event Action<PvAConfig> OnSavePvAConfig;
        public event Action<PvAConfig, Action<bool, string, string>> OnTestPvAConnection;

        private bool _returnToModeSelectAfterPvAConfig;

        private bool _lastKnownPvAMode;
        private PvAConfig _pvaDraftConfig = new PvAConfig();
        private PvAConfig _pvaActiveConfig = new PvAConfig();

        // Title screen PvA selector refs
        private Image _modePvEBg;
        private Image _modePvEBorder;
        private Text _modePvEText;
        private Image _modePvABg;
        private Image _modePvABorder;
        private Text _modePvAText;
        private GameObject _diffRowRoot;
        private GameObject _pvaSummaryRowRoot;
        private Text _pvaSummaryModelText;

        // PvA API Config Modal refs (Two-Pane Multi-AI Manager)
        private GameObject _pvaConfigModal;
        private Transform _pvaProfileListContent;
        private Text _pvaProfileSummaryText;
        private int _pvaEditIndex;
        private InputField _pvaNameInput;
        private InputField _pvaUrlInput;
        private InputField _pvaModelInput;
        private InputField _pvaKeyInput;
        private InputField _pvaPersonaPromptInput;
        private bool _pvaKeyRevealed;
        private Text _pvaKeyRevealBtnText;
        private Image _pvaRememberBg;
        private Image _pvaRememberBorder;
        private Text _pvaRememberText;
        private readonly Image[] _pvaPersonaBgs = new Image[3];
        private readonly Image[] _pvaPersonaBorders = new Image[3];
        private readonly Text[] _pvaPersonaTexts = new Text[3];
        private Text _pvaTestStatusText;
        private Text _pvaTestSampleText;
        private Button _pvaTestBtn;
        private Text _pvaTestBtnLabel;
        private bool _pvaTesting;
        private bool _pvaSuppressInputCallbacks;

        private AiProfile CurrentEditProfile
        {
            get
            {
                _pvaDraftConfig.EnsureDefaultProfiles();
                _pvaEditIndex = Mathf.Clamp(_pvaEditIndex, 0, _pvaDraftConfig.Profiles.Count - 1);
                return _pvaDraftConfig.Profiles[_pvaEditIndex];
            }
        }

        // In-game PvA Opponent & Trash-Talk HUD refs
        private GameObject _pvaHudRoot;
        private Text _pvaOppNameText;
        private Image _pvaOppStatusDot;
        private Text _pvaOppStatusText;
        private Text _pvaOppHpText;
        private Image _pvaOppHpFill;
        private Image _pvaOppHpGhost;
        private Text _pvaOppDmgFloat;
        private float _pvaHpTargetRatio = 1f;
        private float _pvaHpGhostRatio = 1f;
        private float _pvaHpFloatTimer;
        private Text _pvaOppEconText;
        private Text _pvaOppTraitsText;
        private Image _pvaMoodBg;
        private Text _pvaMoodText;
        private Text _pvaTrashTalkText;
        private Text _pvaActionTickerText;
        private string _pvaFullTrashTalk = "";
        private int _pvaShownChars;
        private float _pvaTypeAccum;
        private int _lastTrashTalkSeq = -1;
        private float _pvaPulsePhase;

        public bool IsPvAConfigModalOpen => IsSettingsModalOpen && _settingsTabIndex == 1;
        public bool IsAnyModalOpen => IsModeSelectModalOpen || IsSettingsModalOpen || IsCompendiumModalOpen || IsPvAConfigModalOpen || IsAvAPreMatchModalOpen || IsAvACheckpointModalOpen || IsLobby8PreMatchModalOpen || IsLobby8CheckpointModalOpen;

        public bool IsTypingInInputField()
        {
            var es = EventSystem.current;
            if (es == null || es.currentSelectedGameObject == null) return false;
            var inp = es.currentSelectedGameObject.GetComponent<InputField>();
            return inp != null && inp.isFocused;
        }

        public void SetPvAMode(bool enabled)
        {
            _lastKnownPvAMode = enabled;
            _lastKnownGameMode = enabled ? 1 : (_lastKnownGameMode == 2 ? 2 : 0);
            RefreshModeSelectorVisuals();
        }

        public void SetGameModeIndex(int modeIndex)
        {
            _lastKnownGameMode = Mathf.Clamp(modeIndex, 0, 2);
            _lastKnownPvAMode = _lastKnownGameMode == 1;
            RefreshModeSelectorVisuals();
        }

        public void ApplyPvAConfigSnapshot(PvAConfig cfg)
        {
            if (cfg == null) return;
            _pvaActiveConfig = cfg.Clone();
            _lastKnownGameMode = Mathf.Clamp(cfg.GameModeIndex, 0, 2);
            _lastKnownPvAMode = _lastKnownGameMode == 1;
            _lastKnownEightPlayer = cfg.EightPlayerLobby;
            RefreshModeSelectorVisuals();
            if (_pvaOppNameText != null) _pvaOppNameText.text = _pvaActiveConfig.GetDisplayLabel();
        }

        public void OpenPvAConfigModal()
        {
            OpenPvAConfigModal(false, -1);
        }

        public void OpenPvAConfigModal(bool returnToModeSelect, int editIndex = -1)
        {
            EnsureBuilt();
            CloseAllTitleModals();
            _returnToModeSelectAfterPvAConfig = returnToModeSelect;
            PreparePvADraftForSettingsTab(editIndex);
            OpenSettingsModal(1, false);
        }

        private void PreparePvADraftForSettingsTab(int editIndex = -1)
        {
            _pvaDraftConfig = _pvaActiveConfig != null ? _pvaActiveConfig.Clone() : new PvAConfig();
            _pvaDraftConfig.EnsureDefaultProfiles();
            _pvaEditIndex = (editIndex >= 0 && editIndex < _pvaDraftConfig.Profiles.Count) ? editIndex : 0;
            _pvaKeyRevealed = false;
            _pvaTesting = false;
            RebuildPvAProfileListRows();
            SyncPvAModalControlsFromDraft();
            if (_pvaTestStatusText != null)
            {
                _pvaTestStatusText.text = "支持配置多个 AI，左侧勾选决定本局参赛阵容。";
                _pvaTestStatusText.color = new Color(0.68f, 0.84f, 0.94f);
            }
            if (_pvaTestSampleText != null) _pvaTestSampleText.text = "";
        }

        public void ClosePvAConfigModal()
        {
            CloseSettingsModal();
        }

        public void SetPvAHudVisible(bool visible)
        {
            if (_pvaHudRoot != null) _pvaHudRoot.SetActive(visible);
        }

        public void TriggerPvAEnemyHpLoss(int hpLoss, int newHp)
        {
            _pvaHpTargetRatio = Mathf.Clamp01(newHp / 100f);
            if (_pvaOppHpFill != null) _pvaOppHpFill.rectTransform.anchorMax = new Vector2(_pvaHpTargetRatio, 1f);
            if (_pvaOppHpText != null) _pvaOppHpText.text = $"{Mathf.Max(0, newHp)}";
            if (hpLoss > 0 && _pvaOppDmgFloat != null)
            {
                _pvaOppDmgFloat.text = $"-{hpLoss}";
                _pvaOppDmgFloat.gameObject.SetActive(true);
                _pvaHpFloatTimer = 1.25f;
            }
        }

        public void FlushPvATypewriter()
        {
            _pvaShownChars = _pvaFullTrashTalk.Length;
            if (_pvaTrashTalkText != null) _pvaTrashTalkText.text = _pvaFullTrashTalk;
        }

        public void RefreshPvAOpponentPanel(PvABotController bot, PvAConfig cfg, bool isCombat)
        {
            if (_pvaHudRoot == null || bot == null) return;
            if (_pvaOppNameText != null)
                _pvaOppNameText.text = cfg != null ? cfg.GetDisplayLabel() : "AI 对手";

            string status = isCombat ? "交战中" : bot.CurrentStatusLabel;
            if (_pvaOppStatusText != null) _pvaOppStatusText.text = status;
            if (_pvaOppStatusDot != null)
            {
                Color dc = isCombat
                    ? new Color(0.98f, 0.38f, 0.42f)
                    : (bot.IsThinking
                        ? new Color(0.98f, 0.78f, 0.24f)
                        : (bot.IsExecutingActions ? new Color(0.32f, 0.86f, 1.00f) : new Color(0.22f, 0.92f, 0.66f)));
                _pvaOppStatusDot.color = dc;
            }

            _pvaHpTargetRatio = Mathf.Clamp01(bot.Hp / 100f);
            if (_pvaHpGhostRatio < _pvaHpTargetRatio) _pvaHpGhostRatio = _pvaHpTargetRatio;
            if (_pvaOppHpFill != null) _pvaOppHpFill.rectTransform.anchorMax = new Vector2(_pvaHpTargetRatio, 1f);
            if (_pvaOppHpText != null) _pvaOppHpText.text = $"{bot.Hp}";

            if (_pvaOppEconText != null)
            {
                _pvaOppEconText.text = $"Lv.{bot.Level}   ·   金币 {bot.Gold}   ·   上阵 {bot.DeployedPop}/{bot.Level}   ·   备战 {bot.BenchCount}/9";
            }

            if (_pvaOppTraitsText != null)
            {
                var top = bot.GetTopActiveTraits(4);
                if (top.Count == 0)
                {
                    _pvaOppTraitsText.text = "盟约：等待部署";
                }
                else
                {
                    var parts = new List<string>(top.Count);
                    for (int i = 0; i < top.Count; i++)
                    {
                        var t = top[i];
                        string hex = ColorUtility.ToHtmlStringRGB(t.Def.AccentColor);
                        if (t.ActiveTierIndex >= 0)
                            parts.Add($"<color=#{hex}>{t.Count}{t.Def.Name}</color>({t.Stacks})");
                        else
                            parts.Add($"{t.Count}{t.Def.Name}");
                    }
                    _pvaOppTraitsText.text = string.Join("  ", parts);
                }
            }

            if (bot.TrashTalkSeq != _lastTrashTalkSeq)
            {
                _lastTrashTalkSeq = bot.TrashTalkSeq;
                _pvaFullTrashTalk = bot.CurrentTrashTalk ?? "";
                _pvaShownChars = 0;
                _pvaTypeAccum = 0f;
                if (_pvaTrashTalkText != null) _pvaTrashTalkText.text = "";
            }
            UpdatePvAMoodBadge(bot.CurrentMood);
            if (_pvaActionTickerText != null)
            {
                _pvaActionTickerText.text = $"最新操作：{bot.LastActionSummary}";
            }
        }

        private void UpdatePvAMoodBadge(string mood)
        {
            if (_pvaMoodBg == null || _pvaMoodText == null) return;
            switch ((mood ?? "taunt").ToLowerInvariant())
            {
                case "smug":
                    _pvaMoodText.text = "得意";
                    _pvaMoodBg.color = new Color(0.58f, 0.42f, 0.08f, 0.92f);
                    break;
                case "tilted":
                    _pvaMoodText.text = "破防";
                    _pvaMoodBg.color = new Color(0.62f, 0.14f, 0.22f, 0.92f);
                    break;
                case "hyped":
                    _pvaMoodText.text = "兴奋";
                    _pvaMoodBg.color = new Color(0.10f, 0.48f, 0.36f, 0.92f);
                    break;
                case "focused":
                    _pvaMoodText.text = "专注";
                    _pvaMoodBg.color = new Color(0.12f, 0.34f, 0.56f, 0.92f);
                    break;
                default:
                    _pvaMoodText.text = "嚣张";
                    _pvaMoodBg.color = new Color(0.56f, 0.22f, 0.10f, 0.92f);
                    break;
            }
        }

        private void StepPvAHudAnimations(float dt)
        {
            if (_pvaHudRoot == null || !_pvaHudRoot.activeSelf) return;

            // Ghost HP decay
            if (_pvaHpGhostRatio > _pvaHpTargetRatio && _pvaOppHpGhost != null)
            {
                _pvaHpGhostRatio = Mathf.MoveTowards(_pvaHpGhostRatio, _pvaHpTargetRatio, dt * 0.45f);
                _pvaOppHpGhost.rectTransform.anchorMax = new Vector2(_pvaHpGhostRatio, 1f);
            }

            // Floating AI damage
            if (_pvaHpFloatTimer > 0f && _pvaOppDmgFloat != null)
            {
                _pvaHpFloatTimer = Mathf.Max(0f, _pvaHpFloatTimer - dt);
                float u = 1f - (_pvaHpFloatTimer / 1.25f);
                _pvaOppDmgFloat.rectTransform.anchoredPosition = new Vector2(-64f, Mathf.Lerp(-36f, -56f, u));
                float a = u < 0.12f ? (u / 0.12f) : Mathf.Clamp01(1f - (u - 0.12f) / 0.88f);
                _pvaOppDmgFloat.color = new Color(1f, 0.78f, 0.26f, a);
                if (_pvaHpFloatTimer <= 0f) _pvaOppDmgFloat.gameObject.SetActive(false);
            }

            // Typewriter trash-talk
            if (_pvaTrashTalkText != null && _pvaShownChars < _pvaFullTrashTalk.Length)
            {
                _pvaTypeAccum += dt * 36f;
                int add = Mathf.FloorToInt(_pvaTypeAccum);
                if (add > 0)
                {
                    _pvaTypeAccum -= add;
                    _pvaShownChars = Mathf.Min(_pvaFullTrashTalk.Length, _pvaShownChars + add);
                    _pvaTrashTalkText.text = _pvaFullTrashTalk.Substring(0, _pvaShownChars);
                }
            }

            // Subtle pulse on thinking dot
            if (_pvaOppStatusDot != null && _pvaOppStatusText != null &&
                (_pvaOppStatusText.text.Contains("思考") || _pvaOppStatusText.text.Contains("追搜")))
            {
                _pvaPulsePhase += dt * 5f;
                var c = _pvaOppStatusDot.color;
                c.a = 0.50f + 0.50f * Mathf.Sin(_pvaPulsePhase);
                _pvaOppStatusDot.color = c;
            }
        }

        // ==================== In-Game PvA Opponent + Trash-Talk HUD ====================
        private void BuildPvAOpponentHud(Transform root)
        {
            _pvaHudRoot = new GameObject("PvAOpponentHud");
            _pvaHudRoot.transform.SetParent(root, false);
            StretchFull(_pvaHudRoot);

            // Card 1: Opponent Telemetry (top-left, clear of TopBar/TraitBar/Stats)
            var oppCard = CreatePanel(_pvaHudRoot.transform, "PvAOpponentCard", new Color(0.032f, 0.048f, 0.082f, 0.86f), 10f);
            SetAnchoredRect(oppCard, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -68f), new Vector2(316f, 128f));
            AddSoftShadowChild(oppCard, new Color(0f, 0f, 0f, 0.36f), -5f);
            AddGlassBorder(oppCard, new Color(0.96f, 0.44f, 0.38f, 0.46f), 10f);

            var oppAcc = CreateFlatPanel(oppCard.transform, "TopAccent", new Color(0.96f, 0.38f, 0.36f, 0.90f));
            oppAcc.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(oppAcc, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(-24f, 2f));

            _pvaOppNameText = CreateText(oppCard.transform, "OppName", "DeepSeek Flash", 15, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(_pvaOppNameText.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -10f), new Vector2(190f, 24f));
            AddTextShadow(_pvaOppNameText);

            var stPill = CreatePanel(oppCard.transform, "StatusPill", new Color(0.05f, 0.09f, 0.16f, 0.90f), 6f);
            SetAnchoredRect(stPill, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-12f, -11f), new Vector2(96f, 22f));
            AddGlassBorder(stPill, new Color(0.45f, 0.72f, 0.90f, 0.30f), 6f);
            var stDot = new GameObject("Dot");
            stDot.transform.SetParent(stPill.transform, false);
            SetAnchoredRect(stDot, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(7f, 7f));
            _pvaOppStatusDot = stDot.AddComponent<Image>();
            _pvaOppStatusDot.sprite = _circleSprite;
            _pvaOppStatusDot.color = new Color(0.22f, 0.92f, 0.66f);
            _pvaOppStatusDot.raycastTarget = false;
            _pvaOppStatusText = CreateText(stPill.transform, "StatusText", "待命", 11, new Color(0.86f, 0.94f, 1f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(_pvaOppStatusText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(10f, 0f), new Vector2(-22f, 0f));

            var hpLbl = CreateText(oppCard.transform, "HpLbl", "AI 生命", 12, new Color(0.86f, 0.72f, 0.72f), TextAnchor.MiddleLeft, FontStyle.Normal);
            SetAnchoredRect(hpLbl.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -38f), new Vector2(64f, 20f));
            _pvaOppHpText = CreateText(oppCard.transform, "HpVal", "100", 17, new Color(1.0f, 0.56f, 0.52f), TextAnchor.MiddleRight, FontStyle.Bold);
            SetAnchoredRect(_pvaOppHpText.gameObject, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-14f, -37f), new Vector2(64f, 22f));

            _pvaOppDmgFloat = CreateText(oppCard.transform, "HpDmgFloat", "-12", 18, new Color(1f, 0.78f, 0.26f), TextAnchor.MiddleRight, FontStyle.Bold);
            SetAnchoredRect(_pvaOppDmgFloat.gameObject, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-64f, -36f), new Vector2(70f, 24f));
            AddTextShadow(_pvaOppDmgFloat);
            _pvaOppDmgFloat.gameObject.SetActive(false);

            var hpTrack = CreatePanel(oppCard.transform, "HpTrack", new Color(0.02f, 0.03f, 0.06f, 0.92f), 4f);
            hpTrack.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(hpTrack, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -61f), new Vector2(-28f, 8f));
            var ghostGo = new GameObject("Ghost");
            ghostGo.transform.SetParent(hpTrack.transform, false);
            var grt = ghostGo.AddComponent<RectTransform>();
            grt.anchorMin = Vector2.zero; grt.anchorMax = Vector2.one; grt.offsetMin = Vector2.zero; grt.offsetMax = Vector2.zero;
            _pvaOppHpGhost = ghostGo.AddComponent<Image>();
            _pvaOppHpGhost.sprite = _roundSprite;
            _pvaOppHpGhost.type = Image.Type.Sliced;
            _pvaOppHpGhost.color = new Color(1f, 0.80f, 0.36f, 0.88f);
            _pvaOppHpGhost.raycastTarget = false;
            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(hpTrack.transform, false);
            var frt = fillGo.AddComponent<RectTransform>();
            frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one; frt.offsetMin = Vector2.zero; frt.offsetMax = Vector2.zero;
            _pvaOppHpFill = fillGo.AddComponent<Image>();
            _pvaOppHpFill.sprite = _roundSprite;
            _pvaOppHpFill.type = Image.Type.Sliced;
            _pvaOppHpFill.color = new Color(0.95f, 0.30f, 0.36f, 1f);
            _pvaOppHpFill.raycastTarget = false;

            _pvaOppEconText = CreateText(oppCard.transform, "EconText", "Lv.1   ·   金币 1   ·   上阵 0/1   ·   备战 0/9", 12, new Color(0.86f, 0.92f, 0.98f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(_pvaOppEconText.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -75f), new Vector2(-28f, 20f));

            _pvaOppTraitsText = CreateText(oppCard.transform, "TraitsText", "盟约：等待部署", 12, new Color(0.76f, 0.86f, 0.94f), TextAnchor.MiddleLeft, FontStyle.Normal);
            _pvaOppTraitsText.supportRichText = true;
            _pvaOppTraitsText.horizontalOverflow = HorizontalWrapMode.Wrap;
            SetAnchoredRect(_pvaOppTraitsText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 9f), new Vector2(-28f, 24f));

            // Card 2: AI Trash-Talk Channel
            var talkCard = CreatePanel(_pvaHudRoot.transform, "PvATrashTalkCard", new Color(0.032f, 0.052f, 0.090f, 0.86f), 10f);
            SetAnchoredRect(talkCard, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -206f), new Vector2(316f, 134f));
            AddSoftShadowChild(talkCard, new Color(0f, 0f, 0f, 0.36f), -5f);
            AddGlassBorder(talkCard, new Color(0.98f, 0.76f, 0.28f, 0.44f), 10f);

            var tkAcc = CreateFlatPanel(talkCard.transform, "TopAccent", new Color(0.98f, 0.76f, 0.28f, 0.88f));
            tkAcc.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(tkAcc, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(-24f, 2f));

            var tkHeader = CreateText(talkCard.transform, "Header", "AI 发言频道", 13, new Color(0.98f, 0.82f, 0.42f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(tkHeader.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -9f), new Vector2(160f, 22f));

            var moodGo = CreatePanel(talkCard.transform, "MoodPill", new Color(0.56f, 0.22f, 0.10f, 0.92f), 6f);
            SetAnchoredRect(moodGo, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-12f, -9f), new Vector2(52f, 21f));
            _pvaMoodBg = moodGo.GetComponent<Image>();
            _pvaMoodText = CreateText(moodGo.transform, "Text", "嚣张", 11, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(_pvaMoodText.gameObject);

            _pvaTrashTalkText = CreateText(talkCard.transform, "Body", "来吧，让我看看你的运营有几斤几两！", 14, new Color(0.95f, 0.97f, 1f), TextAnchor.UpperLeft, FontStyle.Normal);
            _pvaTrashTalkText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _pvaTrashTalkText.verticalOverflow = VerticalWrapMode.Truncate;
            _pvaTrashTalkText.lineSpacing = 1.25f;
            SetAnchoredRect(_pvaTrashTalkText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(-28f, -64f));
            AddTextShadow(_pvaTrashTalkText);

            var tickLine = CreateFlatPanel(talkCard.transform, "Sep", new Color(1f, 1f, 1f, 0.10f));
            SetAnchoredRect(tickLine, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(-28f, 1f));
            _pvaActionTickerText = CreateText(talkCard.transform, "ActionTicker", "最新操作：等待开局", 11, new Color(0.62f, 0.80f, 0.92f), TextAnchor.MiddleLeft, FontStyle.Normal);
            SetAnchoredRect(_pvaActionTickerText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(-28f, 20f));

            _pvaHudRoot.SetActive(false);
        }

        // ==================== Embedded Two-Pane Multi-AI Config Tab (Inside Settings) ====================
        private void BuildPvAConfigEmbeddedTab(Transform parent)
        {
            _pvaConfigModal = null;

            // ---- Left Pane: Profile Roster (x=28, y=-16, w=268, h=536) ----
            var leftPane = CreatePanel(parent, "LeftProfilePane", new Color(0.020f, 0.034f, 0.064f, 0.95f), 10f);
            SetAnchoredRect(leftPane, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -16f), new Vector2(268f, 536f));
            AddGlassBorder(leftPane, new Color(0.36f, 0.62f, 0.84f, 0.28f), 10f);

            var lpTitle = CreateText(leftPane.transform, "LpTitle", "已配置 AI", 15, new Color(0.86f, 0.94f, 1f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(lpTitle.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -12f), new Vector2(120f, 26f));

            var addBtn = CreateTacticalButton(leftPane.transform, "AddProfileBtn", new Color(0.06f, 0.30f, 0.24f, 0.96f), new Color(0.24f, 0.92f, 0.72f, 0.80f), new Color(0.42f, 1f, 0.84f, 1f), 7f, out _, out _, out _);
            SetAnchoredRect(addBtn.gameObject, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-12f, -10f), new Vector2(82f, 30f));
            var addLbl = CreateText(addBtn.transform, "Label", "+ 新增", 13, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(addLbl.gameObject);
            addBtn.onClick.AddListener(HandleAddAiProfile);

            var listGo = new GameObject("ProfileListContent");
            listGo.transform.SetParent(leftPane.transform, false);
            SetAnchoredRect(listGo, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -48f), new Vector2(-16f, 392f));
            var vlg = listGo.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.padding = new RectOffset(2, 2, 2, 2);
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            _pvaProfileListContent = listGo.transform;

            _pvaProfileSummaryText = CreateText(leftPane.transform, "SummaryText", "已勾选 1 个 AI", 12, new Color(0.56f, 0.88f, 0.78f), TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(_pvaProfileSummaryText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(-16f, 24f));

            // ---- Right Pane: Selected Profile Editor (x=312, y=-16, w=640, h=536) ----
            var rightPane = CreatePanel(parent, "RightEditorPane", new Color(0.024f, 0.040f, 0.072f, 0.92f), 10f);
            SetAnchoredRect(rightPane, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(312f, -16f), new Vector2(640f, 536f));
            AddGlassBorder(rightPane, new Color(0.36f, 0.62f, 0.84f, 0.28f), 10f);

            // Row 1: Quick Presets
            var presetLbl = CreateText(rightPane.transform, "PresetLbl", "快捷预设", 13, new Color(0.76f, 0.88f, 0.96f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(presetLbl.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -18f), new Vector2(88f, 30f));
            AddPresetBtn(rightPane.transform, "DeepSeek Flash", new Vector2(114f, -18f), 124f, "DeepSeek Flash", "https://api.deepseek.com/v1", "deepseek-flash");
            AddPresetBtn(rightPane.transform, "DeepSeek v4 Pro", new Vector2(244f, -18f), 130f, "DeepSeek v4 Pro", "https://api.deepseek.com/v1", "deepseek-v4-pro");
            AddPresetBtn(rightPane.transform, "GPT-4o-mini", new Vector2(380f, -18f), 112f, "GPT-4o-mini", "https://api.openai.com/v1", "gpt-4o-mini");
            AddPresetBtn(rightPane.transform, "本地 Ollama", new Vector2(498f, -18f), 112f, "Ollama 本地", "http://127.0.0.1:11434/v1", "qwen2.5:7b");

            // Row 2: Display Name
            _pvaNameInput = CreateLabeledInputFieldAt(rightPane.transform, "Name", "显示名称", 20f, 114f, -66f, 496f, "如 DeepSeek Flash / Gemini Helium", false);
            _pvaNameInput.onValueChanged.AddListener(v =>
            {
                if (_pvaSuppressInputCallbacks) return;
                CurrentEditProfile.DisplayName = v;
                RebuildPvAProfileListRows();
            });

            // Row 3: API Base URL
            _pvaUrlInput = CreateLabeledInputFieldAt(rightPane.transform, "Url", "API URL", 20f, 114f, -116f, 496f, "https://api.deepseek.com/v1", false);
            _pvaUrlInput.onValueChanged.AddListener(v =>
            {
                if (_pvaSuppressInputCallbacks) return;
                CurrentEditProfile.ApiBaseUrl = v;
            });

            // Row 4: Model Name
            _pvaModelInput = CreateLabeledInputFieldAt(rightPane.transform, "Model", "模型名称", 20f, 114f, -166f, 496f, "deepseek-flash", false);
            _pvaModelInput.onValueChanged.AddListener(v =>
            {
                if (_pvaSuppressInputCallbacks) return;
                CurrentEditProfile.ModelName = v;
                RebuildPvAProfileListRows();
            });

            // Row 5: API Key + reveal button
            _pvaKeyInput = CreateLabeledInputFieldAt(rightPane.transform, "ApiKey", "API Key", 20f, 114f, -216f, 412f, "输入 API Key (sk-...)", true);
            _pvaKeyInput.onValueChanged.AddListener(v =>
            {
                if (_pvaSuppressInputCallbacks) return;
                CurrentEditProfile.ApiKey = v;
            });

            var revBtn = CreateTacticalButton(rightPane.transform, "RevealKeyBtn", new Color(0.08f, 0.14f, 0.24f, 0.96f), new Color(0.38f, 0.72f, 0.94f, 0.50f), new Color(0.45f, 0.85f, 1f, 1f), 7f, out _, out _, out _);
            SetAnchoredRect(revBtn.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(534f, -216f), new Vector2(76f, 36f));
            _pvaKeyRevealBtnText = CreateText(revBtn.transform, "Label", "显 示", 13, new Color(0.86f, 0.94f, 1f), TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(_pvaKeyRevealBtnText.gameObject);
            revBtn.onClick.AddListener(() =>
            {
                _pvaKeyRevealed = !_pvaKeyRevealed;
                if (_pvaKeyInput != null)
                {
                    _pvaKeyInput.contentType = _pvaKeyRevealed ? InputField.ContentType.Standard : InputField.ContentType.Password;
                    _pvaKeyInput.ForceLabelUpdate();
                }
                if (_pvaKeyRevealBtnText != null) _pvaKeyRevealBtnText.text = _pvaKeyRevealed ? "隐 藏" : "显 示";
            });

            // Row 6: Remember Key toggle
            var remBtn = CreateSegmentedButton(rightPane.transform, "RemKeyBtn", "本地加密记住 Key", new Vector2(114f, -268f), new Vector2(204f, 32f), out _pvaRememberBg, out _pvaRememberBorder, out _pvaRememberText);
            remBtn.onClick.AddListener(() =>
            {
                CurrentEditProfile.RememberApiKey = !CurrentEditProfile.RememberApiKey;
                SyncPvAModalToggleVisuals();
            });

            // Row 7: 发言性格预设 + 自定义提示词
            var pLbl = CreateText(rightPane.transform, "PersonaLbl", "发言性格", 13, new Color(0.76f, 0.88f, 0.96f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(pLbl.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -314f), new Vector2(88f, 34f));
            for (int i = 0; i < 3; i++)
            {
                int pi = i;
                var pb = CreateSegmentedButton(rightPane.transform, $"Persona_{i}", PvAConfig.PersonaNames[i], new Vector2(114f + i * 168f, -314f), new Vector2(158f, 34f), out _pvaPersonaBgs[i], out _pvaPersonaBorders[i], out _pvaPersonaTexts[i]);
                pb.onClick.AddListener(() =>
                {
                    CurrentEditProfile.PersonaIndex = pi;
                    CurrentEditProfile.CustomPersonaPrompt = "";
                    if (_pvaPersonaPromptInput != null) _pvaPersonaPromptInput.SetTextWithoutNotify("");
                    SyncPvAModalToggleVisuals();
                });
            }

            var ppLbl = CreateText(rightPane.transform, "PersonaPromptLbl", "自定义提示词", 13, new Color(0.76f, 0.88f, 0.96f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(ppLbl.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -360f), new Vector2(88f, 32f));
            var ppBox = CreatePanel(rightPane.transform, "PersonaPromptBox", new Color(0.016f, 0.028f, 0.052f, 0.98f), 7f);
            SetAnchoredRect(ppBox, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(114f, -356f), new Vector2(496f, 60f));
            AddGlassBorder(ppBox, new Color(0.36f, 0.68f, 0.90f, 0.46f), 7f);
            var ppPh = CreateText(ppBox.transform, "Placeholder", "留空使用上方预设；输入自定义发言性格提示词可覆盖", 12, new Color(0.45f, 0.56f, 0.68f), TextAnchor.UpperLeft, FontStyle.Italic);
            ppPh.horizontalOverflow = HorizontalWrapMode.Wrap;
            StretchFull(ppPh.gameObject);
            ppPh.rectTransform.offsetMin = new Vector2(12f, 8f); ppPh.rectTransform.offsetMax = new Vector2(-12f, -8f);
            var ppTxt = CreateText(ppBox.transform, "Text", "", 13, Color.white, TextAnchor.UpperLeft, FontStyle.Normal);
            ppTxt.supportRichText = false;
            ppTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
            StretchFull(ppTxt.gameObject);
            ppTxt.rectTransform.offsetMin = new Vector2(12f, 8f); ppTxt.rectTransform.offsetMax = new Vector2(-12f, -8f);
            _pvaPersonaPromptInput = ppBox.AddComponent<InputField>();
            _pvaPersonaPromptInput.textComponent = ppTxt;
            _pvaPersonaPromptInput.placeholder = ppPh;
            _pvaPersonaPromptInput.caretColor = new Color(0.24f, 0.92f, 0.72f, 1f);
            _pvaPersonaPromptInput.customCaretColor = true;
            _pvaPersonaPromptInput.selectionColor = new Color(0.24f, 0.78f, 0.98f, 0.35f);
            _pvaPersonaPromptInput.lineType = InputField.LineType.MultiLineNewline;
            _pvaPersonaPromptInput.onValueChanged.AddListener(v =>
            {
                if (_pvaSuppressInputCallbacks) return;
                CurrentEditProfile.CustomPersonaPrompt = v;
                SyncPvAModalToggleVisuals();
            });

            // Row 8: Test Output Box
            var outBox = CreatePanel(rightPane.transform, "TestOutputBox", new Color(0.015f, 0.028f, 0.052f, 0.95f), 9f);
            SetAnchoredRect(outBox, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -428f), new Vector2(-40f, 92f));
            AddGlassBorder(outBox, new Color(0.32f, 0.62f, 0.84f, 0.28f), 9f);
            _pvaTestStatusText = CreateText(outBox.transform, "Status", "支持配置多个 AI，左侧勾选决定本局参赛阵容。", 13, new Color(0.68f, 0.84f, 0.94f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(_pvaTestStatusText.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(-24f, 24f));
            _pvaTestSampleText = CreateText(outBox.transform, "Sample", "", 13, new Color(0.98f, 0.88f, 0.56f), TextAnchor.UpperLeft, FontStyle.Normal);
            _pvaTestSampleText.horizontalOverflow = HorizontalWrapMode.Wrap;
            SetAnchoredRect(_pvaTestSampleText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -14f), new Vector2(-24f, -40f));

            // ---- Footer Buttons ----
            _pvaTestBtn = CreateTacticalButton(parent, "TestConnBtn", new Color(0.08f, 0.24f, 0.36f, 0.96f), new Color(0.30f, 0.80f, 0.98f, 0.68f), new Color(0.45f, 0.92f, 1f, 1f), 9f, out _, out _, out _);
            SetAnchoredRect(_pvaTestBtn.gameObject, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(28f, 20f), new Vector2(220f, 44f));
            _pvaTestBtnLabel = CreateText(_pvaTestBtn.transform, "Label", "测试当前 AI", 15, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(_pvaTestBtnLabel.gameObject);
            _pvaTestBtn.onClick.AddListener(HandlePvATestClick);

            var saveBtn = CreateTacticalButton(parent, "SavePvABtn", new Color(0.05f, 0.38f, 0.28f, 0.98f), new Color(0.24f, 0.92f, 0.72f, 0.86f), new Color(0.42f, 1f, 0.86f, 1f), 9f, out _, out _, out _);
            SetAnchoredRect(saveBtn.gameObject, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 20f), new Vector2(190f, 44f));
            var saveLbl = CreateText(saveBtn.transform, "Label", "保存配置", 16, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(saveLbl.gameObject);
            saveBtn.onClick.AddListener(() =>
            {
                CommitCurrentProfileInputs();
                _pvaActiveConfig = _pvaDraftConfig.Clone();
                OnSavePvAConfig?.Invoke(_pvaActiveConfig.Clone());
                RefreshModeSelectAiList();
                RefreshModeSelectorVisuals();
                ClosePvAConfigModal();
            });
        }

        private void HandleAddAiProfile()
        {
            _pvaDraftConfig.EnsureDefaultProfiles();
            if (_pvaDraftConfig.Profiles.Count >= 8)
            {
                if (_pvaTestStatusText != null)
                {
                    _pvaTestStatusText.text = "最多可配置 8 个 AI。";
                    _pvaTestStatusText.color = new Color(0.98f, 0.78f, 0.34f);
                }
                return;
            }
            CommitCurrentProfileInputs();
            int n = _pvaDraftConfig.Profiles.Count + 1;
            _pvaDraftConfig.Profiles.Add(new AiProfile
            {
                Id = Guid.NewGuid().ToString("N"),
                DisplayName = $"AI 配置 {n}",
                ApiBaseUrl = "https://api.deepseek.com/v1",
                ModelName = "deepseek-flash",
                ApiKey = "",
                RememberApiKey = true,
                PersonaIndex = (n - 1) % PvAConfig.PersonaNames.Length,
                Selected = true
            });
            _pvaEditIndex = _pvaDraftConfig.Profiles.Count - 1;
            RebuildPvAProfileListRows();
            SyncPvAModalControlsFromDraft();
        }

        private void CommitCurrentProfileInputs()
        {
            var p = CurrentEditProfile;
            if (_pvaNameInput != null) p.DisplayName = _pvaNameInput.text.Trim();
            if (_pvaUrlInput != null) p.ApiBaseUrl = _pvaUrlInput.text.Trim();
            if (_pvaModelInput != null) p.ModelName = _pvaModelInput.text.Trim();
            if (_pvaKeyInput != null) p.ApiKey = _pvaKeyInput.text.Trim();
            if (_pvaPersonaPromptInput != null) p.CustomPersonaPrompt = _pvaPersonaPromptInput.text.Trim();
        }

        private void RebuildPvAProfileListRows()
        {
            if (_pvaProfileListContent == null) return;
            for (int i = _pvaProfileListContent.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(_pvaProfileListContent.GetChild(i).gameObject);

            _pvaDraftConfig.EnsureDefaultProfiles();
            _pvaEditIndex = Mathf.Clamp(_pvaEditIndex, 0, _pvaDraftConfig.Profiles.Count - 1);
            int checkedCount = 0;

            for (int i = 0; i < _pvaDraftConfig.Profiles.Count; i++)
            {
                int idx = i;
                var p = _pvaDraftConfig.Profiles[i];
                if (p.Selected) checkedCount++;
                bool isEditing = i == _pvaEditIndex;

                var row = CreatePanel(_pvaProfileListContent, $"ProfileRow_{i}", isEditing ? new Color(0.08f, 0.20f, 0.30f, 0.98f) : new Color(0.042f, 0.068f, 0.118f, 0.92f), 7f);
                var le = row.AddComponent<LayoutElement>();
                le.preferredHeight = 42f;
                le.minHeight = 42f;
                AddGlassBorder(row, isEditing ? new Color(0.28f, 0.88f, 0.72f, 0.88f) : new Color(0.36f, 0.56f, 0.78f, 0.26f), 7f);

                // Checkbox
                var chkGo = CreatePanel(row.transform, "Check", p.Selected ? new Color(0.10f, 0.44f, 0.34f, 0.98f) : new Color(0.06f, 0.10f, 0.16f, 0.96f), 5f);
                SetAnchoredRect(chkGo, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(24f, 24f));
                AddGlassBorder(chkGo, p.Selected ? new Color(0.24f, 0.94f, 0.72f, 0.95f) : new Color(0.45f, 0.62f, 0.80f, 0.45f), 5f);
                var chkBtn = chkGo.AddComponent<Button>();
                chkBtn.targetGraphic = chkGo.GetComponent<Image>();
                var chkTxt = CreateText(chkGo.transform, "Tick", p.Selected ? "✓" : "", 15, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                StretchFull(chkTxt.gameObject);
                chkBtn.onClick.AddListener(() =>
                {
                    p.Selected = !p.Selected;
                    RebuildPvAProfileListRows();
                });

                // Select-for-edit button
                var selBtnGo = new GameObject("SelectBtn");
                selBtnGo.transform.SetParent(row.transform, false);
                var selImg = selBtnGo.AddComponent<Image>();
                selImg.color = new Color(0f, 0f, 0f, 0f);
                SetAnchoredRect(selBtnGo, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f), new Vector2(38f, 0f), new Vector2(_pvaDraftConfig.Profiles.Count > 1 ? -68f : -44f, 0f));
                var selBtn = selBtnGo.AddComponent<Button>();
                selBtn.targetGraphic = selImg;
                var nameTxt = CreateText(selBtnGo.transform, "Name", p.GetEffectiveName(), 13, isEditing ? Color.white : new Color(0.80f, 0.88f, 0.96f), TextAnchor.MiddleLeft, FontStyle.Bold);
                nameTxt.resizeTextForBestFit = true; nameTxt.resizeTextMinSize = 10; nameTxt.resizeTextMaxSize = 13;
                StretchFull(nameTxt.gameObject);
                selBtn.onClick.AddListener(() =>
                {
                    CommitCurrentProfileInputs();
                    _pvaEditIndex = idx;
                    RebuildPvAProfileListRows();
                    SyncPvAModalControlsFromDraft();
                });

                // Delete button (only when > 1 profile)
                if (_pvaDraftConfig.Profiles.Count > 1)
                {
                    var delGo = CreatePanel(row.transform, "Del", new Color(0.24f, 0.08f, 0.12f, 0.90f), 5f);
                    SetAnchoredRect(delGo, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-6f, 0f), new Vector2(22f, 22f));
                    var delBtn = delGo.AddComponent<Button>();
                    delBtn.targetGraphic = delGo.GetComponent<Image>();
                    var delTxt = CreateText(delGo.transform, "X", "×", 15, new Color(1f, 0.72f, 0.76f), TextAnchor.MiddleCenter, FontStyle.Bold);
                    StretchFull(delTxt.gameObject);
                    delBtn.onClick.AddListener(() =>
                    {
                        _pvaDraftConfig.Profiles.RemoveAt(idx);
                        _pvaEditIndex = Mathf.Clamp(_pvaEditIndex, 0, _pvaDraftConfig.Profiles.Count - 1);
                        RebuildPvAProfileListRows();
                        SyncPvAModalControlsFromDraft();
                    });
                }
            }

            if (_pvaProfileSummaryText != null)
                _pvaProfileSummaryText.text = $"已勾选 {checkedCount} 个 AI";
        }

        private void AddPresetBtn(Transform parent, string label, Vector2 pos, float width, string displayName, string url, string model)
        {
            var go = CreatePanel(parent, $"Preset_{model}", new Color(0.06f, 0.12f, 0.22f, 0.94f), 7f);
            SetAnchoredRect(go, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), pos, new Vector2(width, 30f));
            AddGlassBorder(go, new Color(0.42f, 0.68f, 0.88f, 0.42f), 7f);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            ApplyButtonStyle(btn);
            var txt = CreateText(go.transform, "Label", label, 12, new Color(0.86f, 0.94f, 1f), TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(txt.gameObject);
            btn.onClick.AddListener(() =>
            {
                var p = CurrentEditProfile;
                p.DisplayName = displayName;
                p.ApiBaseUrl = url;
                p.ModelName = model;
                SyncPvAModalControlsFromDraft();
                RebuildPvAProfileListRows();
            });
        }

        private InputField CreateLabeledInputFieldAt(Transform parent, string name, string label, float labelX, float inputX, float topY, float width, string placeholderText, bool isPassword)
        {
            var lbl = CreateText(parent, name + "Lbl", label, 13, new Color(0.76f, 0.88f, 0.96f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(lbl.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(labelX, topY), new Vector2(88f, 36f));

            var box = CreatePanel(parent, name + "InputBox", new Color(0.016f, 0.028f, 0.052f, 0.98f), 7f);
            SetAnchoredRect(box, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(inputX, topY), new Vector2(width, 36f));
            AddGlassBorder(box, new Color(0.36f, 0.68f, 0.90f, 0.46f), 7f);

            var ph = CreateText(box.transform, "Placeholder", placeholderText, 13, new Color(0.45f, 0.56f, 0.68f), TextAnchor.MiddleLeft, FontStyle.Italic);
            StretchFull(ph.gameObject);
            var phrt = ph.rectTransform; phrt.offsetMin = new Vector2(12f, 2f); phrt.offsetMax = new Vector2(-12f, -2f);

            var txt = CreateText(box.transform, "Text", "", 14, Color.white, TextAnchor.MiddleLeft, FontStyle.Normal);
            txt.supportRichText = false;
            StretchFull(txt.gameObject);
            var trt = txt.rectTransform; trt.offsetMin = new Vector2(12f, 2f); trt.offsetMax = new Vector2(-12f, -2f);

            var inp = box.AddComponent<InputField>();
            inp.textComponent = txt;
            inp.placeholder = ph;
            inp.caretColor = new Color(0.24f, 0.92f, 0.72f, 1f);
            inp.customCaretColor = true;
            inp.selectionColor = new Color(0.24f, 0.78f, 0.98f, 0.35f);
            inp.contentType = isPassword ? InputField.ContentType.Password : InputField.ContentType.Standard;
            inp.lineType = InputField.LineType.SingleLine;
            return inp;
        }

        private void SyncPvAModalControlsFromDraft()
        {
            var p = CurrentEditProfile;
            _pvaSuppressInputCallbacks = true;
            if (_pvaNameInput != null) _pvaNameInput.SetTextWithoutNotify(p.DisplayName ?? "");
            if (_pvaUrlInput != null) _pvaUrlInput.SetTextWithoutNotify(p.ApiBaseUrl ?? "");
            if (_pvaModelInput != null) _pvaModelInput.SetTextWithoutNotify(p.ModelName ?? "");
            if (_pvaKeyInput != null)
            {
                _pvaKeyInput.contentType = _pvaKeyRevealed ? InputField.ContentType.Standard : InputField.ContentType.Password;
                _pvaKeyInput.SetTextWithoutNotify(p.ApiKey ?? "");
                _pvaKeyInput.ForceLabelUpdate();
            }
            if (_pvaPersonaPromptInput != null) _pvaPersonaPromptInput.SetTextWithoutNotify(p.CustomPersonaPrompt ?? "");
            _pvaSuppressInputCallbacks = false;
            if (_pvaKeyRevealBtnText != null) _pvaKeyRevealBtnText.text = _pvaKeyRevealed ? "隐 藏" : "显 示";
            SyncPvAModalToggleVisuals();
        }

        private void SyncPvAModalToggleVisuals()
        {
            var p = CurrentEditProfile;
            bool usingPreset = string.IsNullOrWhiteSpace(p.CustomPersonaPrompt);
            StyleSegment(_pvaRememberBg, _pvaRememberBorder, _pvaRememberText, p.RememberApiKey, new Color(0.18f, 0.90f, 0.68f));
            for (int i = 0; i < 3; i++)
            {
                StyleSegment(_pvaPersonaBgs[i], _pvaPersonaBorders[i], _pvaPersonaTexts[i], usingPreset && i == p.PersonaIndex, new Color(0.96f, 0.44f, 0.40f));
            }
        }

        private void HandlePvATestClick()
        {
            if (_pvaTesting) return;
            CommitCurrentProfileInputs();
            var testCfg = _pvaDraftConfig.BuildConfigForProfile(CurrentEditProfile);
            testCfg.UseOfflineBot = false;

            if (OnTestPvAConnection == null) return;
            _pvaTesting = true;
            if (_pvaTestBtn != null) _pvaTestBtn.interactable = false;
            if (_pvaTestBtnLabel != null) _pvaTestBtnLabel.text = "连接测试中...";
            if (_pvaTestStatusText != null)
            {
                _pvaTestStatusText.text = "正在请求 " + testCfg.GetChatCompletionsEndpoint() + " ...";
                _pvaTestStatusText.color = new Color(0.56f, 0.84f, 0.98f);
            }
            if (_pvaTestSampleText != null) _pvaTestSampleText.text = "";

            OnTestPvAConnection.Invoke(testCfg, (ok, summary, sample) =>
            {
                _pvaTesting = false;
                if (_pvaTestBtn != null) _pvaTestBtn.interactable = true;
                if (_pvaTestBtnLabel != null) _pvaTestBtnLabel.text = "测试当前 AI";
                if (_pvaTestStatusText != null)
                {
                    _pvaTestStatusText.text = summary;
                    _pvaTestStatusText.color = ok ? new Color(0.24f, 0.94f, 0.68f) : new Color(1f, 0.44f, 0.46f);
                }
                if (_pvaTestSampleText != null)
                {
                    _pvaTestSampleText.text = ok && !string.IsNullOrEmpty(sample) ? $"AI 开场发言：「{sample}」" : "";
                }
            });
        }
    }
}
