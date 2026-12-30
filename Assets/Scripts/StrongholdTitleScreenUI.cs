using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ArknightsAutoChess
{
    public partial class StrongholdHudBuilder
    {
        // ==================== Title Screen & Modals State ====================
        private static readonly Color CompBasePanelBg = new Color(0.031f, 0.078f, 0.145f, 0.95f);
        private static readonly Color CompTabAccent = new Color(0.000f, 0.898f, 1.000f);

        private bool _lastKnownBorderless = true;
        private bool _lastKnownMuted;
        private int _lastKnownResPreset = 1;
        private float _lastKnownMasterVol = 0.85f;
        private float _lastKnownSfxVol = 0.90f;
        private float _lastKnownDefaultSpeed = 1f;
        private bool _lastKnownUncappedMode;
        private int _lastKnownDifficulty = 1;

        private Text _titleStatusBadgeText;
        private Image _modeStdBg;
        private Image _modeStdBorder;
        private Text _modeStdText;
        private Image _modeUncappedBg;
        private Image _modeUncappedBorder;
        private Text _modeUncappedText;
        private readonly Image[] _diffBgs = new Image[4];
        private readonly Image[] _diffBorders = new Image[4];
        private readonly Text[] _diffTexts = new Text[4];

        // Centered Mode Selection Modal (Pages 0..6)
        private GameObject _modeSelectModal;
        private Text _modeModalTitleText;
        private GameObject _modeModalBackBtnGo;
        private GameObject _modeModalApiBtnGo;
        private GameObject _modeModalLaunchBtnGo;
        private Text _modeModalLaunchBtnText;
        private Transform _modeAiPickerListRoot;
        private Image _modeAvABwRowBorder;
        private Image _modeAvABwCheckBg;
        private Image _modeAvABwCheckBorder;
        private Text _modeAvABwTickText;
        private readonly GameObject[] _modeSelectPages = new GameObject[7];
        private int _modeSelectPage; // 0=root, 1=PvE, 2=PvA opp, 3=PvA format, 4=AvA format, 5=AvA black whistle, 6=AI picker
        private bool _modeDraftPvAOffline;
        private bool _modeDraftTargetIsAvA;
        private bool _modeDraft8P;
        private bool _modeDraftBlackWhistle = true;

        // Settings Modal (Tabbed: 基础设置 | 配置 API)
        private GameObject _settingsModal;
        private GameObject _settingsGeneralPage;
        private GameObject _settingsApiPage;
        private GameObject _settingsReturnTitleBtnObj;
        private RectTransform _settingsExitBtnRect;
        private int _settingsTabIndex;
        private Image _setTabGeneralBg;
        private Image _setTabGeneralBorder;
        private Text _setTabGeneralText;
        private Image _setTabApiBg;
        private Image _setTabApiBorder;
        private Text _setTabApiText;
        private Button _setModeBorderlessBtn;
        private Image _setModeBorderlessBg;
        private Image _setModeBorderlessBorder;
        private Text _setModeBorderlessText;
        private Button _setModeWindowBtn;
        private Image _setModeWindowBg;
        private Image _setModeWindowBorder;
        private Text _setModeWindowText;

        private readonly Image[] _setResBgs = new Image[5];
        private readonly Image[] _setResBorders = new Image[5];
        private readonly Text[] _setResTexts = new Text[5];
        private static readonly string[] ResPresetLabels = { "1280 × 720", "1600 × 900", "1920 × 1080", "2K (1440p)", "4K (2160p)" };

        private Image _setMuteBg;
        private Image _setMuteBorder;
        private Text _setMuteText;
        private Slider _setMasterSlider;
        private Text _setMasterValueText;
        private Slider _setSfxSlider;
        private Text _setSfxValueText;

        private readonly Image[] _setSpeedBgs = new Image[3];
        private readonly Image[] _setSpeedBorders = new Image[3];
        private readonly Text[] _setSpeedTexts = new Text[3];
        private static readonly float[] SpeedPresetValues = { 1f, 2f, 4f };

        // Compendium Modal
        private GameObject _compendiumModal;
        private GameObject _compUnitsPage;
        private GameObject _compTraitsPage;
        private Image _compTabUnitsBg;
        private Image _compTabUnitsBorder;
        private Text _compTabUnitsText;
        private Image _compTabTraitsBg;
        private Image _compTabTraitsBorder;
        private Text _compTabTraitsText;

        private readonly List<UnityUnitDef> _compendiumUnits = new List<UnityUnitDef>();
        private readonly List<UnityUnitDef> _compFilteredUnits = new List<UnityUnitDef>();
        private readonly List<GameObject> _compUnitCardObjects = new List<GameObject>();
        private readonly Dictionary<int, Image> _compCardBorders = new Dictionary<int, Image>();
        private readonly Dictionary<int, Image> _compCardBgs = new Dictionary<int, Image>();
        private readonly List<string> _compTraitScratch = new List<string>(6);

        private int _compCostFilter; // 0=all, 1..5
        private int _compFactionFilter; // 0=all, 1..7 factions, 8=economy
        private static readonly string[] CompFactionNames =
        {
            "全部阵营", "整合运动", "卡兹戴尔", "化物", "海嗣", "深池", "维多利亚", "乌萨斯", "经济盟约"
        };
        private static readonly string[] EconomyTraitNames = { "投资人", "远见", "奇迹" };

        private readonly Image[] _compCostFilterBgs = new Image[6];
        private readonly Image[] _compCostFilterBorders = new Image[6];
        private readonly Text[] _compCostFilterTexts = new Text[6];
        private readonly Image[] _compFactionFilterBgs = new Image[9];
        private readonly Image[] _compFactionFilterBorders = new Image[9];
        private readonly Text[] _compFactionFilterTexts = new Text[9];

        private Transform _compUnitGridContent;
        private ScrollRect _compUnitScrollRect;
        private Text _compUnitCountText;
        private int _compSelectedUnitId = -1;
        private int _compSelectedStar = 1;

        // Detail Inspector refs
        private Image _compDetailBorder;
        private Image _compDetailAvatarFrame;
        private RawImage _compDetailAvatarImg;
        private Text _compDetailNameText;
        private Text _compDetailMetaText;
        private readonly Image[] _compStarBgs = new Image[3];
        private readonly Image[] _compStarBorders = new Image[3];
        private readonly Text[] _compStarTexts = new Text[3];
        private readonly TraitChipWidget[] _compDetailTraitChips = new TraitChipWidget[4];
        private readonly Text[] _compDetailStatValues = new Text[8];
        private Text _compDetailTraitBodyText;
        private Text _compDetailMechBodyText;

        // Traits Tab refs
        private int _compTraitCatFilter; // 0=all, 1=faction, 2=combat, 3=economy
        private readonly Image[] _compTraitCatBgs = new Image[4];
        private readonly Image[] _compTraitCatBorders = new Image[4];
        private readonly Text[] _compTraitCatTexts = new Text[4];
        private Transform _compTraitGridContent;
        private ScrollRect _compTraitScrollRect;
        private Text _compTraitCountText;
        private readonly List<GameObject> _compTraitCardObjects = new List<GameObject>();

        // Public Queries
        public bool IsModeSelectModalOpen => _modeSelectModal != null && _modeSelectModal.activeSelf;
        public bool IsSettingsModalOpen => _settingsModal != null && _settingsModal.activeSelf;
        public bool IsCompendiumModalOpen => _compendiumModal != null && _compendiumModal.activeSelf;
        public bool IsAnyTitleModalOpen => IsModeSelectModalOpen || IsSettingsModalOpen || IsCompendiumModalOpen || IsPvAConfigModalOpen;
        public bool IsGuideModalOpen => IsAnyTitleModalOpen;
        public int CompendiumUnitCount => _compendiumUnits.Count;
        public int CompendiumVisibleUnitCount => _compFilteredUnits.Count;
        public int CompendiumTraitCount => StrongholdTraitCatalog.AllTraits.Length;
        public int CompendiumSelectedStar => _compSelectedStar;
        public int CompendiumSelectedUnitId => _compSelectedUnitId;

        public void CloseAllTitleModals()
        {
            if (_modeSelectModal != null) _modeSelectModal.SetActive(false);
            if (_settingsModal != null) _settingsModal.SetActive(false);
            if (_compendiumModal != null) _compendiumModal.SetActive(false);
            if (_pvaConfigModal != null) _pvaConfigModal.SetActive(false);
        }

        public void OpenModeSelectModal()
        {
            EnsureBuilt();
            CloseAllTitleModals();
            _returnToModeSelectAfterPvAConfig = false;
            if (_modeSelectModal != null)
            {
                _modeSelectModal.SetActive(true);
                ShowModeSelectPage(0);
            }
        }

        public void CloseModeSelectModal()
        {
            if (_modeSelectModal != null) _modeSelectModal.SetActive(false);
        }

        public void HandleModeSelectBackOrClose()
        {
            if (!IsModeSelectModalOpen) return;
            switch (_modeSelectPage)
            {
                case 6: ShowModeSelectPage(_modeDraftTargetIsAvA ? 4 : 3); break;
                case 5: ShowModeSelectPage(4); break;
                case 4: ShowModeSelectPage(0); break;
                case 3: ShowModeSelectPage(2); break;
                case 2: ShowModeSelectPage(0); break;
                case 1: ShowModeSelectPage(0); break;
                default: CloseModeSelectModal(); break;
            }
        }

        public void RefreshAvABlackWhistleCheckbox()
        {
            if (_modeAvABwCheckBg != null)
                _modeAvABwCheckBg.color = _modeDraftBlackWhistle ? new Color(0.10f, 0.44f, 0.34f, 0.98f) : new Color(0.06f, 0.10f, 0.16f, 0.96f);
            if (_modeAvABwCheckBorder != null)
                _modeAvABwCheckBorder.color = _modeDraftBlackWhistle ? new Color(0.24f, 0.94f, 0.72f, 0.95f) : new Color(0.45f, 0.62f, 0.80f, 0.45f);
            if (_modeAvABwRowBorder != null)
                _modeAvABwRowBorder.color = _modeDraftBlackWhistle ? new Color(0.24f, 0.90f, 0.70f, 0.78f) : new Color(0.38f, 0.56f, 0.76f, 0.34f);
            if (_modeAvABwTickText != null)
                _modeAvABwTickText.text = _modeDraftBlackWhistle ? "✓" : "";
        }

        public void ShowModeSelectPage(int page)
        {
            _modeSelectPage = Mathf.Clamp(page, 0, _modeSelectPages.Length - 1);
            for (int i = 0; i < _modeSelectPages.Length; i++)
            {
                if (_modeSelectPages[i] != null) _modeSelectPages[i].SetActive(i == _modeSelectPage);
            }
            if (_modeModalTitleText != null)
            {
                switch (_modeSelectPage)
                {
                    case 1: _modeModalTitleText.text = "闯关模式"; break;
                    case 2: _modeModalTitleText.text = "模拟对战"; break;
                    case 3: _modeModalTitleText.text = "模拟对战"; break;
                    case 4: _modeModalTitleText.text = "竞猜模式"; break;
                    case 5: _modeModalTitleText.text = "是否开启大手系统？"; break;
                    case 6: _modeModalTitleText.text = "选择参赛 AI"; break;
                    default: _modeModalTitleText.text = "选择游戏模式"; break;
                }
            }
            if (_modeModalBackBtnGo != null) _modeModalBackBtnGo.SetActive(_modeSelectPage != 0);
            if (_modeModalApiBtnGo != null) _modeModalApiBtnGo.SetActive(_modeSelectPage == 2 || _modeSelectPage == 4 || _modeSelectPage == 6);
            if (_modeModalLaunchBtnGo != null)
            {
                _modeModalLaunchBtnGo.SetActive(_modeSelectPage == 6);
                if (_modeModalLaunchBtnText != null)
                    _modeModalLaunchBtnText.text = _modeDraftTargetIsAvA ? "开始竞猜" : "开始对战";
            }
            if (_modeSelectPage == 4) RefreshAvABlackWhistleCheckbox();
            if (_modeSelectPage == 6) RefreshModeSelectAiList();
            RefreshModeSelectorVisuals();
        }

        public void RefreshModeSelectAiList()
        {
            if (_modeAiPickerListRoot == null) return;
            for (int i = _modeAiPickerListRoot.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(_modeAiPickerListRoot.GetChild(i).gameObject);

            if (_pvaActiveConfig == null) _pvaActiveConfig = new PvAConfig();
            _pvaActiveConfig.EnsureDefaultProfiles();

            for (int i = 0; i < _pvaActiveConfig.Profiles.Count; i++)
            {
                int idx = i;
                var p = _pvaActiveConfig.Profiles[i];
                var row = CreatePanel(_modeAiPickerListRoot, $"AiPickRow_{i}", p.Selected ? new Color(0.06f, 0.16f, 0.24f, 0.96f) : new Color(0.036f, 0.056f, 0.098f, 0.90f), 8f);
                var le = row.AddComponent<LayoutElement>();
                le.preferredHeight = 42f;
                le.minHeight = 42f;
                AddGlassBorder(row, p.Selected ? new Color(0.24f, 0.90f, 0.70f, 0.72f) : new Color(0.38f, 0.56f, 0.76f, 0.28f), 8f);

                // Checkbox toggle
                var chkGo = CreatePanel(row.transform, "Check", p.Selected ? new Color(0.10f, 0.44f, 0.34f, 0.98f) : new Color(0.06f, 0.10f, 0.16f, 0.96f), 5f);
                SetAnchoredRect(chkGo, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(24f, 24f));
                AddGlassBorder(chkGo, p.Selected ? new Color(0.24f, 0.94f, 0.72f, 0.95f) : new Color(0.45f, 0.62f, 0.80f, 0.45f), 5f);
                var chkBtn = chkGo.AddComponent<Button>();
                chkBtn.targetGraphic = chkGo.GetComponent<Image>();
                var chkTxt = CreateText(chkGo.transform, "Tick", p.Selected ? "✓" : "", 15, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                StretchFull(chkTxt.gameObject);
                chkBtn.onClick.AddListener(() =>
                {
                    p.Selected = !p.Selected;
                    OnSavePvAConfig?.Invoke(_pvaActiveConfig.Clone());
                    RefreshModeSelectAiList();
                });

                string nameLbl = p.GetEffectiveName();
                string modelLbl = string.IsNullOrWhiteSpace(p.ModelName) ? "" : p.ModelName.Trim();
                var nTxt = CreateText(row.transform, "Name", nameLbl, 15, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
                SetAnchoredRect(nTxt.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(48f, 0f), new Vector2(260f, 28f));

                var mTxt = CreateText(row.transform, "Model", modelLbl, 12, new Color(0.66f, 0.82f, 0.94f), TextAnchor.MiddleLeft, FontStyle.Normal);
                SetAnchoredRect(mTxt.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(316f, 0f), new Vector2(260f, 24f));

                // Edit button (zero remarks)
                var editBtn = CreateTacticalButton(row.transform, $"EditAiBtn_{i}", new Color(0.10f, 0.22f, 0.34f, 0.96f), new Color(0.32f, 0.78f, 0.98f, 0.72f), new Color(0.48f, 0.88f, 1f, 1f), 7f, out _, out _, out _);
                SetAnchoredRect(editBtn.gameObject, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-10f, 0f), new Vector2(78f, 28f));
                var eLbl = CreateText(editBtn.transform, "Label", "调 整", 13, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                StretchFull(eLbl.gameObject);
                editBtn.onClick.AddListener(() => OpenPvAConfigModal(true, idx));
            }
        }

        private void LaunchPvE(bool uncapped)
        {
            OnSetGameMode?.Invoke(0);
            OnSetPvAMode?.Invoke(false);
            OnSetEightPlayerLobby?.Invoke(false);
            OnSetUncappedStacksMode?.Invoke(uncapped);
            CloseModeSelectModal();
            OnStartGameFromTitle?.Invoke();
        }

        private void LaunchPvAFromDraft()
        {
            OnSetGameMode?.Invoke(1);
            OnSetPvAMode?.Invoke(true);
            OnSetUseOfflineBot?.Invoke(_modeDraftPvAOffline);
            OnSetEightPlayerLobby?.Invoke(_modeDraft8P);
            CloseModeSelectModal();
            OnStartGameFromTitle?.Invoke();
        }

        private void LaunchAvAFromDraft()
        {
            OnSetGameMode?.Invoke(2);
            OnSetPvAMode?.Invoke(false);
            OnSetUseOfflineBot?.Invoke(false);
            OnSetEightPlayerLobby?.Invoke(_modeDraft8P);
            OnSetAvABlackWhistle?.Invoke(_modeDraftBlackWhistle);
            CloseModeSelectModal();
            OnStartGameFromTitle?.Invoke();
        }

        public void CloseGuideModal()
        {
            CloseAllTitleModals();
        }

        public void OpenSettingsModal()
        {
            OpenSettingsModal(0, true);
        }

        public void OpenSettingsModal(int tabIndex, bool prepareApiDraft = true)
        {
            EnsureBuilt();
            if (_compendiumModal != null) _compendiumModal.SetActive(false);
            if (_settingsModal != null)
            {
                bool inGame = _titleOverlay == null || !_titleOverlay.activeSelf;
                if (_settingsReturnTitleBtnObj != null) _settingsReturnTitleBtnObj.SetActive(inGame);
                if (_settingsExitBtnRect != null) _settingsExitBtnRect.anchoredPosition = new Vector2(inGame ? 358f : 182f, 20f);
                RefreshSettingsControls();
                _settingsModal.SetActive(true);
                _settingsModal.transform.SetAsLastSibling();
                SwitchSettingsTab(tabIndex, prepareApiDraft);
            }
        }

        public void SwitchSettingsTab(int tabIndex, bool prepareApiDraft = true)
        {
            _settingsTabIndex = Mathf.Clamp(tabIndex, 0, 1);
            if (_settingsGeneralPage != null) _settingsGeneralPage.SetActive(_settingsTabIndex == 0);
            if (_settingsApiPage != null) _settingsApiPage.SetActive(_settingsTabIndex == 1);
            StyleSegment(_setTabGeneralBg, _setTabGeneralBorder, _setTabGeneralText, _settingsTabIndex == 0, new Color(0.18f, 0.90f, 0.68f));
            StyleSegment(_setTabApiBg, _setTabApiBorder, _setTabApiText, _settingsTabIndex == 1, new Color(0.98f, 0.72f, 0.28f));
            if (_settingsTabIndex == 0) RefreshSettingsControls();
            else if (prepareApiDraft) PreparePvADraftForSettingsTab(-1);
        }

        public void CloseSettingsModal()
        {
            if (_settingsModal != null) _settingsModal.SetActive(false);
            if (_returnToModeSelectAfterPvAConfig)
            {
                _returnToModeSelectAfterPvAConfig = false;
                if (_modeSelectModal != null)
                {
                    _modeSelectModal.SetActive(true);
                    ShowModeSelectPage(_modeSelectPage);
                }
            }
        }

        public void OpenCompendiumModal(int tabIndex = 0)
        {
            EnsureBuilt();
            EnsureCompendiumUnitsLoaded();
            if (_settingsModal != null) _settingsModal.SetActive(false);
            if (_compendiumModal != null)
            {
                _compendiumModal.SetActive(true);
                SwitchCompendiumTab(tabIndex);
            }
        }

        public void CloseCompendiumModal()
        {
            if (_compendiumModal != null) _compendiumModal.SetActive(false);
        }

        public void SetCompendiumUnits(UnityUnitDef[] units)
        {
            _compendiumUnits.Clear();
            if (units != null)
            {
                for (int i = 0; i < units.Length; i++)
                {
                    if (units[i] != null) _compendiumUnits.Add(units[i]);
                }
                _compendiumUnits.Sort((a, b) =>
                {
                    int cmp = a.cost.CompareTo(b.cost);
                    return cmp != 0 ? cmp : a.id.CompareTo(b.id);
                });
            }
            if (_compendiumUnits.Count > 0 && _compSelectedUnitId < 0)
            {
                _compSelectedUnitId = _compendiumUnits[0].id;
            }
            if (_compUnitGridContent != null)
            {
                RebuildCompendiumUnitCards();
                RefreshCompendiumDetailInspector();
            }
            if (_compTraitGridContent != null)
            {
                RebuildCompendiumTraitCards();
            }
        }

        public void ApplySettingsSnapshot(StrongholdSettingsSnapshot s)
        {
            if (s == null) return;
            _lastKnownBorderless = s.IsBorderless;
            _lastKnownResPreset = Mathf.Clamp(s.WindowResPreset, 0, ResPresetLabels.Length - 1);
            _lastKnownMuted = s.IsMuted;
            _lastKnownMasterVol = Mathf.Clamp01(s.MasterVolume);
            _lastKnownSfxVol = Mathf.Clamp01(s.SfxVolume);
            _lastKnownDefaultSpeed = s.DefaultSpeed >= 3.5f ? 4f : (s.DefaultSpeed >= 1.5f ? 2f : 1f);
            RefreshTitleStatusTelemetry();
            RefreshSettingsControls();
        }

        private void EnsureCompendiumUnitsLoaded()
        {
            if (_compendiumUnits.Count > 0) return;
            var jsonAsset = Resources.Load<TextAsset>("Data/unity_roster");
            if (jsonAsset == null) return;
            var root = JsonUtility.FromJson<UnityRosterRoot>(jsonAsset.text);
            if (root != null && root.units != null)
            {
                SetCompendiumUnits(root.units);
            }
        }

        public void SetUncappedStacksMode(bool uncapped)
        {
            _lastKnownUncappedMode = uncapped;
            RefreshModeSelectorVisuals();
        }

        public void SetDifficulty(int difficultyIndex)
        {
            _lastKnownDifficulty = Mathf.Clamp(difficultyIndex, 0, StrongholdTraitCatalog.Difficulties.Length - 1);
            RefreshModeSelectorVisuals();
        }

        private void RefreshModeSelectorVisuals()
        {
            for (int i = 0; i < StrongholdTraitCatalog.Difficulties.Length && i < _diffBgs.Length; i++)
            {
                if (_diffBgs[i] == null) continue;
                var d = StrongholdTraitCatalog.Difficulties[i];
                StyleSegment(_diffBgs[i], _diffBorders[i], _diffTexts[i], i == _lastKnownDifficulty, d.AccentColor);
            }
        }

        // ==================== Title Screen Overlay ====================
        private void BuildTitleScreenOverlay(Transform root)
        {
            _titleOverlay = new GameObject("TitleScreenOverlay");
            _titleOverlay.transform.SetParent(root, false);
            StretchFull(_titleOverlay);
            _titleCanvasGroup = _titleOverlay.AddComponent<CanvasGroup>();
            _titleCanvasGroup.alpha = 1f;
            _titleCanvasGroup.blocksRaycasts = true;
            _titleCanvasGroup.interactable = true;

            // 1. Atmospheric scrims (keep right-side live 3D arena vivid and breathing)
            var leftScrim = CreateFlatPanel(_titleOverlay.transform, "LeftScrim", new Color(0.014f, 0.024f, 0.050f, 0.94f));
            var lsImg = leftScrim.GetComponent<Image>();
            lsImg.sprite = CreateHorizontalLeftFadeSprite();
            lsImg.raycastTarget = false;
            SetAnchoredRect(leftScrim, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(1060f, 0f));

            var topScrim = CreateFlatPanel(_titleOverlay.transform, "TopScrim", new Color(0.010f, 0.018f, 0.038f, 0.65f));
            var tsImg = topScrim.GetComponent<Image>();
            tsImg.sprite = _fadeDownSprite;
            tsImg.raycastTarget = false;
            SetAnchoredRect(topScrim, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 88f));

            var botScrim = CreateFlatPanel(_titleOverlay.transform, "BotScrim", new Color(0.010f, 0.018f, 0.038f, 0.72f));
            var bsImg = botScrim.GetComponent<Image>();
            bsImg.sprite = _fadeUpSprite;
            bsImg.raycastTarget = false;
            SetAnchoredRect(botScrim, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 138f));

            // 2. Top Editorial Telemetry Strip (Sci-Fi Holographic Obsidian + Electric Cyan)
            var topStrip = CreateFlatPanel(_titleOverlay.transform, "TitleTopStrip", new Color(0.016f, 0.055f, 0.122f, 0.78f));
            SetAnchoredRect(topStrip, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 46f));
            var stripLine = CreateFlatPanel(topStrip.transform, "BottomHairline", new Color(0.000f, 0.898f, 1.000f, 0.48f));
            stripLine.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(stripLine, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 1.5f));

            var statusDot = CreateFlatPanel(topStrip.transform, "StandbyDot", new Color(0.294f, 0.906f, 0.820f, 1f));
            var sdImg = statusDot.GetComponent<Image>();
            sdImg.sprite = _circleSprite;
            sdImg.raycastTarget = false;
            SetAnchoredRect(statusDot, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(68f, 0f), new Vector2(8f, 8f));

            var stripLeft = CreateText(topStrip.transform, "StripLeft", "STRONGHOLD PROTOCOL  //  ARENA STANDBY", 12, new Color(0.000f, 0.898f, 1.000f, 0.96f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(stripLeft.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(86f, 0f), new Vector2(460f, 24f));

            var badgeBtnGo = CreatePanel(topStrip.transform, "TitleStatusBadgeBtn", new Color(0.067f, 0.110f, 0.176f, 0.92f), 6f);
            SetAnchoredRect(badgeBtnGo, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-68f, 0f), new Vector2(280f, 28f));
            AddGlassBorder(badgeBtnGo, new Color(0.000f, 0.898f, 1.000f, 0.52f), 6f);
            var badgeBtn = badgeBtnGo.AddComponent<Button>();
            badgeBtn.targetGraphic = badgeBtnGo.GetComponent<Image>();
            ApplyButtonStyle(badgeBtn);
            badgeBtn.onClick.AddListener(OpenSettingsModal);
            _titleStatusBadgeText = CreateText(badgeBtnGo.transform, "Text", "无边框全屏  ·  音量 85%", 12, new Color(0.765f, 0.961f, 1.000f), TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(_titleStatusBadgeText.gameObject);

            // 3. Left Hero Lockup & Command Deck
            var hero = new GameObject("HeroLockup");
            hero.transform.SetParent(_titleOverlay.transform, false);
            SetAnchoredRect(hero, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(96f, 0f), new Vector2(480f, 648f));
            _titleHeroRect = hero.GetComponent<RectTransform>();
            _titleHeroRestPos = _titleHeroRect.anchoredPosition;

            // Dual-tone holographic Sci-Fi vertical accent bar (Electric Cyan + Teal-Mint)
            var vAccTop = CreateFlatPanel(hero.transform, "AccentTop", new Color(0.000f, 0.898f, 1.000f, 1f));
            vAccTop.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(vAccTop, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(-22f, 224f), new Vector2(5f, 84f));
            var vAccBot = CreateFlatPanel(hero.transform, "AccentBot", new Color(0.294f, 0.906f, 0.820f, 1f));
            vAccBot.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(vAccBot, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(-22f, 148f), new Vector2(5f, 52f));
            var vAccTick = CreateFlatPanel(hero.transform, "AccentTick", new Color(0.765f, 0.961f, 1.000f, 0.92f));
            vAccTick.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(vAccTick, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(-13f, 264f), new Vector2(18f, 2f));

            var eyebrow = CreateText(hero.transform, "Eyebrow", "ARKNIGHTS AUTOCHESS  //  STRONGHOLD PROTOCOL", 13, new Color(0.000f, 0.898f, 1.000f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(eyebrow.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 252f), new Vector2(470f, 24f));
            AddTextShadow(eyebrow);

            var title = CreateText(hero.transform, "HeroTitle", "舟 铲 铲", 82, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(title.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(-2f, 188f), new Vector2(460f, 96f));
            AddTextShadow(title);

            var ulMain = CreateFlatPanel(hero.transform, "UnderlineMain", new Color(0.000f, 0.898f, 1.000f, 0.98f));
            ulMain.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(ulMain, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 134f), new Vector2(220f, 3f));
            var ulSub = CreateFlatPanel(hero.transform, "UnderlineSub", new Color(0.294f, 0.906f, 0.820f, 0.96f));
            ulSub.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(ulSub, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(228f, 134f), new Vector2(54f, 3f));

            var subtitle = CreateText(hero.transform, "HeroSubtitle", "卫戍协议 × 争锋频道", 23, new Color(0.765f, 0.961f, 1.000f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(subtitle.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 104f), new Vector2(460f, 34f));
            AddTextShadow(subtitle);

            // (1) Primary CTA: 开始游戏 (412 x 68, High-Luminance Electric Cyan matching Stitch Sci-Fi spec)
            var startBtn = CreateTacticalButton(
                hero.transform, "TitleStartBtn",
                new Color(0.000f, 0.898f, 1.000f, 0.98f),
                new Color(0.765f, 0.961f, 1.000f, 0.96f),
                new Color(0.000f, 0.212f, 0.239f, 0.90f),
                11f, out _, out _, out _);
            SetAnchoredRect(startBtn.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 12f), new Vector2(412f, 68f));
            var playBox = CreatePanel(startBtn.transform, "PlayEmblem", new Color(0.000f, 0.212f, 0.239f, 0.22f), 8f);
            playBox.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(playBox, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(40f, 40f));
            AddGlassBorder(playBox, new Color(0.000f, 0.212f, 0.239f, 0.56f), 8f);
            var playGlyph = CreateText(playBox.transform, "Glyph", "▶", 18, new Color(0.000f, 0.212f, 0.239f), TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(playGlyph.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(2f, 0f), new Vector2(36f, 36f));

            var stMain = CreateText(startBtn.transform, "MainLabel", "开始游戏", 25, new Color(0.000f, 0.212f, 0.239f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(stMain.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(72f, 0f), new Vector2(220f, 36f));
            var enterCap = CreateKeycapBadge(startBtn.transform, "ENTER", 58f, true);
            SetAnchoredRect(enterCap, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(58f, 24f));
            startBtn.onClick.AddListener(OpenModeSelectModal);

            // (2) Dual Secondary Cards: 图鉴 & 设置 (Obsidian Navy + Electric Cyan / Mint hairlines)
            var dualBaseBg = new Color(0.067f, 0.110f, 0.176f, 0.96f);
            var compBtn = CreateTacticalButton(
                hero.transform, "TitleCompendiumBtn",
                dualBaseBg,
                new Color(0.000f, 0.898f, 1.000f, 0.62f),
                new Color(0.000f, 0.898f, 1.000f, 1f),
                10f, out _, out _, out _);
            SetAnchoredRect(compBtn.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, -68f), new Vector2(200f, 58f));
            var compMain = CreateText(compBtn.transform, "MainLabel", "图 鉴", 21, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(compMain.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(120f, 32f));
            AddTextShadow(compMain);
            var cCap = CreateKeycapBadge(compBtn.transform, "C", 26f, false);
            SetAnchoredRect(cCap, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-14f, 0f), new Vector2(26f, 20f));
            compBtn.onClick.AddListener(() => OpenCompendiumModal(0));

            var setBtn = CreateTacticalButton(
                hero.transform, "TitleSettingsBtn",
                dualBaseBg,
                new Color(0.294f, 0.906f, 0.820f, 0.62f),
                new Color(0.294f, 0.906f, 0.820f, 1f),
                10f, out _, out _, out _);
            SetAnchoredRect(setBtn.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(212f, -68f), new Vector2(200f, 58f));
            var setMain = CreateText(setBtn.transform, "MainLabel", "设 置", 21, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(setMain.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(120f, 32f));
            AddTextShadow(setMain);
            var oCap = CreateKeycapBadge(setBtn.transform, "O", 26f, false);
            SetAnchoredRect(oCap, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-14f, 0f), new Vector2(26f, 20f));
            setBtn.onClick.AddListener(() => OpenSettingsModal(0, true));

            // (3) Exit Bar: 退出游戏 (Laser Alert Crimson hairline)
            var exitBtn = CreateTacticalButton(
                hero.transform, "TitleExitBtn",
                new Color(0.145f, 0.031f, 0.067f, 0.94f),
                new Color(1.000f, 0.353f, 0.431f, 0.62f),
                new Color(1.000f, 0.353f, 0.431f, 1f),
                9f, out _, out _, out _);
            SetAnchoredRect(exitBtn.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, -142f), new Vector2(412f, 48f));
            var exitLbl = CreateText(exitBtn.transform, "Label", "退出游戏", 17, new Color(1.000f, 0.698f, 0.718f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(exitLbl.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(200f, 28f));
            var exCap = CreateKeycapBadge(exitBtn.transform, "ESC", 42f, false);
            SetAnchoredRect(exCap, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(42f, 22f));
            exitBtn.onClick.AddListener(() => OnExitApplication?.Invoke());

            // 4. Bottom Footer + Sci-Fi Version Telemetry
            var footer = CreateText(_titleOverlay.transform, "Footer", "Enter 开始游戏   ·   C 图鉴   ·   O 设置   ·   F11 全屏切换   ·   ESC 退出", 13, new Color(0.68f, 0.80f, 0.92f, 0.88f), TextAnchor.MiddleLeft, FontStyle.Normal);
            SetAnchoredRect(footer.gameObject, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(96f, 28f), new Vector2(720f, 24f));
            var verTag = CreateText(_titleOverlay.transform, "VersionTag", "VER 1.4.0  //  2K · 4K HOLO TACTICAL UI", 12, new Color(0.000f, 0.898f, 1.000f, 0.72f), TextAnchor.MiddleRight, FontStyle.Bold);
            SetAnchoredRect(verTag.gameObject, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-68f, 28f), new Vector2(360f, 24f));

            // 5. Build Mode Select & Compendium Modals inside TitleScreenOverlay;
            //    Build SettingsModal at root canvas level so it opens seamlessly BOTH on Title Screen AND In-Game!
            BuildModeSelectModal(_titleOverlay.transform);
            BuildCompendiumModal(_titleOverlay.transform);
            BuildSettingsModal(root);

            RefreshModeSelectorVisuals();
            RefreshTitleStatusTelemetry();
            _titleOverlay.SetActive(false);
        }

        // ==================== Centered Mode Selection Modal (Pages 0..6) ====================
        private void BuildModeSelectModal(Transform parent)
        {
            _modeSelectModal = CreatePanel(parent, "ModeSelectModal", new Color(0.008f, 0.015f, 0.032f, 0.80f));
            StretchFull(_modeSelectModal);
            var backdropBtn = _modeSelectModal.AddComponent<Button>();
            backdropBtn.transition = Selectable.Transition.None;
            backdropBtn.onClick.AddListener(CloseModeSelectModal);

            var box = CreatePanel(_modeSelectModal.transform, "ModeSelectBox", new Color(0.031f, 0.078f, 0.145f, 0.98f), 14f);
            SetAnchoredRect(box, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 520f));
            AddSoftShadowSibling(box, new Color(0f, 0f, 0f, 0.80f), -10f);
            AddGlassBorder(box, new Color(0.000f, 0.898f, 1.000f, 0.62f), 14f);
            box.GetComponent<Image>().raycastTarget = true;

            var topBar = CreateFlatPanel(box.transform, "TopAccent", new Color(0.000f, 0.898f, 1.000f, 1f));
            topBar.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(topBar, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(-36f, 3f));

            // Header
            _modeModalTitleText = CreateText(box.transform, "HeaderTitle", "选择游戏模式", 24, new Color(0.765f, 0.961f, 1.000f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(_modeModalTitleText.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -20f), new Vector2(560f, 36f));
            AddTextShadow(_modeModalTitleText);

            var closeBtn = CreateModalCloseButton(box.transform, "ModeModalCloseBtn", CloseModeSelectModal);
            SetAnchoredRect(closeBtn.gameObject, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -18f), new Vector2(40f, 36f));

            var hDiv = CreateFlatPanel(box.transform, "HeaderDivider", new Color(0.000f, 0.898f, 1.000f, 0.28f));
            hDiv.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(hDiv, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -66f), new Vector2(-64f, 1f));

            // Content body area (756 x 356)
            var body = new GameObject("ModeBody");
            body.transform.SetParent(box.transform, false);
            SetAnchoredRect(body, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(756f, 356f));

            // Page 0: Root (3 compact Sci-Fi header buttons + obsidian description panels matching Stitch spec)
            var p0 = CreateModePage(body.transform, "Page0_Root");
            _modeSelectPages[0] = p0;
            CreateModeTopOptionWithDesc(
                p0.transform, "OptPvE", "闯关模式", null,
                "单人挑战 48 回合递进波次，自由招募干员、构筑盟约并叠加层数，抵御强敌直至通关。",
                -254f, 236f, 84f, 210f,
                new Color(0.045f, 0.250f, 0.265f, 0.96f), new Color(0.294f, 0.906f, 0.820f, 0.92f),
                () => ShowModeSelectPage(1));
            CreateModeTopOptionWithDesc(
                p0.transform, "OptPvA", "模拟对战", null,
                "由本地机器人或大语言模型 AI 操控对手阵容与你真人博弈，支持 1v1 单挑或 8 人循环赛。",
                0f, 236f, 84f, 210f,
                new Color(0.420f, 0.030f, 0.130f, 0.96f), new Color(1.000f, 0.353f, 0.431f, 0.92f),
                () => ShowModeSelectPage(2));
            CreateModeTopOptionWithDesc(
                p0.transform, "OptAvA", "竞猜模式", null,
                "全员 AI 自主发育对决，你作为场下观众押注每回合胜负与夺冠赔率，可选开启大手系统干预战局。",
                254f, 236f, 84f, 210f,
                new Color(0.025f, 0.235f, 0.360f, 0.96f), new Color(0.000f, 0.898f, 1.000f, 0.92f),
                () =>
                {
                    _modeDraftBlackWhistle = _pvaActiveConfig == null || _pvaActiveConfig.AllowAvAInterventions;
                    ShowModeSelectPage(4);
                });

            // Page 1: 闯关模式 (常规模式 / 无限模式 + descriptions + 4-tier difficulty row)
            var p1 = CreateModePage(body.transform, "Page1_PvE");
            _modeSelectPages[1] = p1;
            CreateModeTopOptionWithDesc(
                p1.transform, "OptPvEStd", "常规模式", null,
                "经典卫戍规则，盟约层数上限 999 层，考验稳健经济运营与阵容成型节奏。",
                -190f, 356f, 84f, 148f,
                new Color(0.05f, 0.24f, 0.21f, 0.96f), new Color(0.18f, 0.90f, 0.68f, 0.85f),
                () => LaunchPvE(false));
            CreateModeTopOptionWithDesc(
                p1.transform, "OptPvEUncap", "无限模式", null,
                "移除 999 层全局总上限（保留单回合叠层上限），畅享后期数值无限膨胀的爽感。",
                190f, 356f, 84f, 148f,
                new Color(0.24f, 0.19f, 0.08f, 0.96f), new Color(0.96f, 0.78f, 0.30f, 0.85f),
                () => LaunchPvE(true));

            var diffRow = new GameObject("ModeDiffRow");
            diffRow.transform.SetParent(p1.transform, false);
            SetAnchoredRect(diffRow, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -276f), new Vector2(736f, 40f));
            for (int i = 0; i < StrongholdTraitCatalog.Difficulties.Length; i++)
            {
                int diffIdx = i;
                var d = StrongholdTraitCatalog.Difficulties[i];
                var dBtn = CreateSegmentedButton(
                    diffRow.transform, $"ModeDiffBtn_{i}", d.Name,
                    new Vector2(i * 188f, 0f), new Vector2(172f, 40f),
                    out _diffBgs[i], out _diffBorders[i], out _diffTexts[i]);
                _diffTexts[i].fontSize = 15;
                dBtn.onClick.AddListener(() => OnSetDifficulty?.Invoke(diffIdx));
            }

            // Page 2: 模拟对战 - 选择对手 (与机器人作战 / 与 AI 作战 + 请先配置API + descriptions)
            var p2 = CreateModePage(body.transform, "Page2_PvAOpp");
            _modeSelectPages[2] = p2;
            CreateModeTopOptionWithDesc(
                p2.transform, "OptPvABot", "与机器人作战", null,
                "使用本地内置策略机器人作为对手，无需联网与 API Key，响应极快、随时开局。",
                -190f, 356f, 84f, 200f,
                new Color(0.06f, 0.18f, 0.28f, 0.96f), new Color(0.30f, 0.80f, 1.00f, 0.85f),
                () => { _modeDraftPvAOffline = true; ShowModeSelectPage(3); });
            CreateModeTopOptionWithDesc(
                p2.transform, "OptPvAAi", "与 AI 作战", "请先配置API",
                "接入大语言模型实时决策买牌、升本与站位，并按自定义发言性格在局内互动发言。",
                190f, 356f, 84f, 200f,
                new Color(0.24f, 0.11f, 0.11f, 0.96f), new Color(0.96f, 0.44f, 0.38f, 0.85f),
                () => { _modeDraftPvAOffline = false; ShowModeSelectPage(3); });

            // Page 3: 模拟对战 - 选择赛制 (单挑模式 / 循环模式 + descriptions)
            var p3 = CreateModePage(body.transform, "Page3_PvAFormat");
            _modeSelectPages[3] = p3;
            CreateModeTopOptionWithDesc(
                p3.transform, "OptPvA1v1", "单挑模式", null,
                "1v1 淘汰对决，双方各 100 血正面交锋，节奏紧凑，专注针对对手阵容博弈。",
                -190f, 356f, 84f, 200f,
                new Color(0.06f, 0.18f, 0.28f, 0.96f), new Color(0.30f, 0.80f, 1.00f, 0.85f),
                () =>
                {
                    _modeDraft8P = false;
                    if (_modeDraftPvAOffline) LaunchPvAFromDraft();
                    else { _modeDraftTargetIsAvA = false; ShowModeSelectPage(6); }
                });
            CreateModeTopOptionWithDesc(
                p3.transform, "OptPvALoop", "循环模式", null,
                "8 人共享卡池大乱斗（你 + 7 名对手），每回合轮换配对并支持互卡关键牌，活到最后吃鸡。",
                190f, 356f, 84f, 200f,
                new Color(0.24f, 0.19f, 0.08f, 0.96f), new Color(0.98f, 0.78f, 0.28f, 0.85f),
                () =>
                {
                    _modeDraft8P = true;
                    if (_modeDraftPvAOffline) LaunchPvAFromDraft();
                    else { _modeDraftTargetIsAvA = false; ShowModeSelectPage(6); }
                });

            // Page 4: 竞猜模式 - 选择赛制 (单挑模式 / 循环模式 + descriptions + 可勾选「开启黑哨系统」)
            var p4 = CreateModePage(body.transform, "Page4_AvAFormat");
            _modeSelectPages[4] = p4;
            CreateModeTopOptionWithDesc(
                p4.transform, "OptAvA1v1", "单挑模式", null,
                "两位 AI 1v1 对决，开赛前发布会发言、每回合押注胜负，每 8 回合开放加注或改注。",
                -190f, 356f, 84f, 148f,
                new Color(0.06f, 0.18f, 0.28f, 0.96f), new Color(0.30f, 0.80f, 1.00f, 0.85f),
                () => { _modeDraftTargetIsAvA = true; _modeDraft8P = false; ShowModeSelectPage(6); });
            CreateModeTopOptionWithDesc(
                p4.transform, "OptAvALoop", "循环模式", null,
                "8 位 AI 共享卡池循环淘汰赛，实时追踪全员血量榜，锁定夺冠热门与焦点战押注。",
                190f, 356f, 84f, 148f,
                new Color(0.24f, 0.19f, 0.08f, 0.96f), new Color(0.98f, 0.78f, 0.28f, 0.85f),
                () => { _modeDraftTargetIsAvA = true; _modeDraft8P = true; ShowModeSelectPage(6); });

            var bwToggleGo = CreatePanel(p4.transform, "AvABlackWhistleToggle", new Color(0.044f, 0.072f, 0.124f, 0.95f), 9f);
            SetAnchoredRect(bwToggleGo, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -276f), new Vector2(540f, 44f));
            _modeAvABwRowBorder = AddGlassBorder(bwToggleGo, new Color(0.24f, 0.90f, 0.70f, 0.78f), 9f);
            var bwBtn = bwToggleGo.AddComponent<Button>();
            bwBtn.targetGraphic = bwToggleGo.GetComponent<Image>();
            ApplyButtonStyle(bwBtn);
            var bwChk = CreatePanel(bwToggleGo.transform, "Check", new Color(0.10f, 0.44f, 0.34f, 0.98f), 5f);
            bwChk.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(bwChk, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(24f, 24f));
            _modeAvABwCheckBg = bwChk.GetComponent<Image>();
            _modeAvABwCheckBorder = AddGlassBorder(bwChk, new Color(0.24f, 0.94f, 0.72f, 0.95f), 5f);
            _modeAvABwTickText = CreateText(bwChk.transform, "Tick", "✓", 15, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(_modeAvABwTickText.gameObject);
            var bwLbl = CreateText(bwToggleGo.transform, "Label", "开启大手系统", 15, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(bwLbl.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(54f, 0f), new Vector2(120f, 26f));
            var bwHint = CreateText(bwToggleGo.transform, "Hint", "勾选后可场外塞钱、加层或雷罚并指定目标；取消为公平竞技", 12, new Color(0.68f, 0.82f, 0.92f), TextAnchor.MiddleLeft, FontStyle.Normal);
            SetAnchoredRect(bwHint.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(176f, 0f), new Vector2(360f, 24f));
            bwBtn.onClick.AddListener(() =>
            {
                _modeDraftBlackWhistle = !_modeDraftBlackWhistle;
                RefreshAvABlackWhistleCheckbox();
            });
            RefreshAvABlackWhistleCheckbox();

            // Page 5: 竞猜模式 - 是否开启大手系统？
            var p5 = CreateModePage(body.transform, "Page5_AvABlackWhistle");
            _modeSelectPages[5] = p5;
            CreateModeOptionCard(p5.transform, "OptAvABwOn", "开启大手系统", null, new Vector2(-176f, 0f), new Vector2(320f, 180f), new Color(0.28f, 0.10f, 0.12f, 0.96f), new Color(0.98f, 0.44f, 0.38f, 0.88f), () => { _modeDraftTargetIsAvA = true; _modeDraftBlackWhistle = true; ShowModeSelectPage(6); });
            CreateModeOptionCard(p5.transform, "OptAvABwOff", "关闭大手系统", null, new Vector2(176f, 0f), new Vector2(320f, 180f), new Color(0.05f, 0.24f, 0.21f, 0.96f), new Color(0.18f, 0.90f, 0.68f, 0.88f), () => { _modeDraftTargetIsAvA = true; _modeDraftBlackWhistle = false; ShowModeSelectPage(6); });

            // Page 6: 选择参赛 AI (check/uncheck + per-AI 调整 + launch)
            var p6 = CreateModePage(body.transform, "Page6_AiPicker");
            _modeSelectPages[6] = p6;
            var pickerList = new GameObject("AiPickerListRoot");
            pickerList.transform.SetParent(p6.transform, false);
            SetAnchoredRect(pickerList, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(692f, 314f));
            var pvlg = pickerList.AddComponent<VerticalLayoutGroup>();
            pvlg.spacing = 6f;
            pvlg.padding = new RectOffset(2, 2, 2, 2);
            pvlg.childControlWidth = true;
            pvlg.childControlHeight = false;
            pvlg.childForceExpandWidth = true;
            pvlg.childForceExpandHeight = false;
            _modeAiPickerListRoot = pickerList.transform;

            // Footer bar inside modal
            var backBtn = CreateTacticalButton(
                box.transform, "ModeModalBackBtn",
                new Color(0.08f, 0.14f, 0.24f, 0.94f),
                new Color(0.42f, 0.68f, 0.90f, 0.50f),
                new Color(0.48f, 0.78f, 1.00f, 1f),
                9f, out _, out _, out _);
            _modeModalBackBtnGo = backBtn.gameObject;
            SetAnchoredRect(backBtn.gameObject, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(32f, 18f), new Vector2(132f, 40f));
            var backLbl = CreateText(backBtn.transform, "Label", "← 返回", 15, new Color(0.88f, 0.95f, 1f), TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(backLbl.gameObject);
            backBtn.onClick.AddListener(HandleModeSelectBackOrClose);

            var modalApiBtn = CreateTacticalButton(
                box.transform, "ModeModalApiBtn",
                new Color(0.42f, 0.18f, 0.12f, 0.96f),
                new Color(0.98f, 0.62f, 0.36f, 0.78f),
                new Color(1.00f, 0.78f, 0.48f, 1f),
                9f, out _, out _, out _);
            _modeModalApiBtnGo = modalApiBtn.gameObject;
            SetAnchoredRect(modalApiBtn.gameObject, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-212f, 18f), new Vector2(148f, 40f));
            var mApiLbl = CreateText(modalApiBtn.transform, "Label", "新增 / 配置 AI", 14, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(mApiLbl.gameObject);
            modalApiBtn.onClick.AddListener(() => OpenPvAConfigModal(true, -1));

            var launchBtn = CreateTacticalButton(
                box.transform, "ModeModalLaunchBtn",
                new Color(0.05f, 0.38f, 0.28f, 0.98f),
                new Color(0.24f, 0.92f, 0.72f, 0.88f),
                new Color(0.42f, 1.00f, 0.86f, 1f),
                9f, out _, out _, out _);
            _modeModalLaunchBtnGo = launchBtn.gameObject;
            SetAnchoredRect(launchBtn.gameObject, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-32f, 18f), new Vector2(168f, 40f));
            _modeModalLaunchBtnText = CreateText(launchBtn.transform, "Label", "开始竞猜", 15, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(_modeModalLaunchBtnText.gameObject);
            launchBtn.onClick.AddListener(() =>
            {
                if (_modeDraftTargetIsAvA) LaunchAvAFromDraft();
                else LaunchPvAFromDraft();
            });

            ShowModeSelectPage(0);
            _modeSelectModal.SetActive(false);
        }

        private GameObject CreateModePage(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            StretchFull(go);
            return go;
        }

        private Button CreateModeTopOptionWithDesc(
            Transform parent,
            string name,
            string title,
            string smallNote,
            string description,
            float centerX,
            float width,
            float btnHeight,
            float descHeight,
            Color fill,
            Color border,
            Action onClick)
        {
            var btn = CreateTacticalButton(parent, name, fill, border, Color.Lerp(border, Color.white, 0.35f), 11f, out _, out _, out _);
            SetAnchoredRect(btn.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(centerX, -10f), new Vector2(width, btnHeight));

            bool hasNote = !string.IsNullOrEmpty(smallNote);
            var lbl = CreateText(btn.transform, "Title", title, 22, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(lbl.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, hasNote ? 10f : 0f), new Vector2(width - 20f, 34f));
            AddTextShadow(lbl);

            if (hasNote)
            {
                var note = CreateText(btn.transform, "SmallNote", smallNote, 12, new Color(0.98f, 0.82f, 0.44f), TextAnchor.MiddleCenter, FontStyle.Bold);
                SetAnchoredRect(note.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -18f), new Vector2(width - 20f, 18f));
            }

            btn.onClick.AddListener(() => onClick?.Invoke());

            var descBox = CreatePanel(parent, name + "_Desc", new Color(0.067f, 0.110f, 0.176f, 0.92f), 10f);
            SetAnchoredRect(descBox, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(centerX, -10f - btnHeight - 12f), new Vector2(width, descHeight));
            AddGlassBorder(descBox, new Color(border.r, border.g, border.b, 0.42f), 10f);

            var descTxt = CreateText(descBox.transform, "Text", description, 14, new Color(0.847f, 0.890f, 0.984f), TextAnchor.UpperLeft, FontStyle.Normal);
            descTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
            descTxt.lineSpacing = 1.42f;
            StretchFull(descTxt.gameObject);
            descTxt.rectTransform.offsetMin = new Vector2(18f, 16f);
            descTxt.rectTransform.offsetMax = new Vector2(-18f, -16f);

            return btn;
        }

        private Button CreateModeOptionCard(Transform parent, string name, string title, string smallNote, Vector2 pos, Vector2 size, Color fill, Color border, Action onClick)
        {
            var btn = CreateTacticalButton(parent, name, fill, border, Color.Lerp(border, Color.white, 0.35f), 12f, out _, out _, out _);
            SetAnchoredRect(btn.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);

            bool hasNote = !string.IsNullOrEmpty(smallNote);
            var lbl = CreateText(btn.transform, "Title", title, 25, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(lbl.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, hasNote ? 12f : 0f), new Vector2(size.x - 24f, 44f));
            AddTextShadow(lbl);

            if (hasNote)
            {
                var note = CreateText(btn.transform, "SmallNote", smallNote, 13, new Color(0.98f, 0.82f, 0.44f), TextAnchor.MiddleCenter, FontStyle.Bold);
                SetAnchoredRect(note.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -24f), new Vector2(size.x - 24f, 22f));
            }

            btn.onClick.AddListener(() => onClick?.Invoke());
            return btn;
        }

        private void RefreshTitleStatusTelemetry()
        {
            if (_titleStatusBadgeText == null) return;
            string dispStr = _lastKnownBorderless ? "无边框全屏" : ResPresetLabels[Mathf.Clamp(_lastKnownResPreset, 0, ResPresetLabels.Length - 1)].Replace(" ", "");
            string audStr = _lastKnownMuted ? "已静音" : $"音量 {Mathf.RoundToInt(_lastKnownMasterVol * 100f)}%";
            _titleStatusBadgeText.text = $"{dispStr}  ·  {audStr}";
        }

        // ==================== Settings Modal ====================
        private void BuildSettingsModal(Transform parent)
        {
            _settingsModal = CreatePanel(parent, "SettingsModal", new Color(0.008f, 0.015f, 0.032f, 0.78f));
            StretchFull(_settingsModal);
            var backdropBtn = _settingsModal.AddComponent<Button>();
            backdropBtn.transition = Selectable.Transition.None;
            backdropBtn.onClick.AddListener(CloseSettingsModal);

            var box = CreatePanel(_settingsModal.transform, "SettingsBox", new Color(0.031f, 0.078f, 0.145f, 0.98f), 14f);
            SetAnchoredRect(box, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(980f, 704f));
            AddSoftShadowSibling(box, new Color(0f, 0f, 0f, 0.76f), -10f);
            AddGlassBorder(box, new Color(0.000f, 0.898f, 1.000f, 0.58f), 14f);
            box.GetComponent<Image>().raycastTarget = true;

            var topBar = CreateFlatPanel(box.transform, "TopAccent", new Color(0.000f, 0.898f, 1.000f, 1f));
            topBar.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(topBar, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(-36f, 3f));

            // Header with Tabs: 基础设置 | 配置 API
            var hTitle = CreateText(box.transform, "HeaderTitle", "系统设置  //  SETTINGS", 24, new Color(0.765f, 0.961f, 1.000f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(hTitle.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -18f), new Vector2(320f, 38f));
            AddTextShadow(hTitle);

            var tabGenBtn = CreateSegmentedButton(box.transform, "SetTabGeneralBtn", "基础设置", new Vector2(380f, -18f), new Vector2(156f, 38f), out _setTabGeneralBg, out _setTabGeneralBorder, out _setTabGeneralText);
            _setTabGeneralText.fontSize = 15;
            tabGenBtn.onClick.AddListener(() => SwitchSettingsTab(0, true));

            var tabApiBtn = CreateSegmentedButton(box.transform, "SetTabApiBtn", "配置 API", new Vector2(548f, -18f), new Vector2(156f, 38f), out _setTabApiBg, out _setTabApiBorder, out _setTabApiText);
            _setTabApiText.fontSize = 15;
            tabApiBtn.onClick.AddListener(() => SwitchSettingsTab(1, true));

            var closeBtn = CreateModalCloseButton(box.transform, "SettingsCloseBtn", CloseSettingsModal);
            SetAnchoredRect(closeBtn.gameObject, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -18f), new Vector2(40f, 36f));

            var hDiv = CreateFlatPanel(box.transform, "HeaderDivider", new Color(0.000f, 0.898f, 1.000f, 0.28f));
            hDiv.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(hDiv, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -66f), new Vector2(-56f, 1f));

            // ---- Tab 0 Page: 基础设置 ----
            _settingsGeneralPage = new GameObject("SettingsGeneralPage");
            _settingsGeneralPage.transform.SetParent(box.transform, false);
            SetAnchoredRect(_settingsGeneralPage, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, -68f));

            // Section 1: 画面显示 (y = -18, height = 148) — supports 720p / 900p / 1080p / 2K / 4K
            var dispCard = CreateSettingsSectionCard(_settingsGeneralPage.transform, "DisplayCard", "画面显示", new Vector2(0f, -18f), new Vector2(924f, 148f));
            var dispRow1Lbl = CreateText(dispCard.transform, "ModeLbl", "显示模式", 16, new Color(0.847f, 0.890f, 0.984f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(dispRow1Lbl.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -48f), new Vector2(140f, 34f));

            _setModeBorderlessBtn = CreateSegmentedButton(dispCard.transform, "ModeBorderlessBtn", "无边框全屏", new Vector2(184f, -48f), new Vector2(204f, 36f), out _setModeBorderlessBg, out _setModeBorderlessBorder, out _setModeBorderlessText);
            _setModeBorderlessBtn.onClick.AddListener(() => OnSetDisplayMode?.Invoke(true));
            _setModeWindowBtn = CreateSegmentedButton(dispCard.transform, "ModeWindowBtn", "16:9 窗口", new Vector2(404f, -48f), new Vector2(204f, 36f), out _setModeWindowBg, out _setModeWindowBorder, out _setModeWindowText);
            _setModeWindowBtn.onClick.AddListener(() => OnSetDisplayMode?.Invoke(false));

            var resHint = CreateText(dispCard.transform, "ResHint", "支持 2K / 4K 原生缩放，无边框自动满屏", 12, new Color(0.54f, 0.78f, 0.92f), TextAnchor.MiddleLeft, FontStyle.Normal);
            SetAnchoredRect(resHint.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(624f, -48f), new Vector2(280f, 36f));

            var dispRow2Lbl = CreateText(dispCard.transform, "ResLbl", "窗口分辨率", 16, new Color(0.847f, 0.890f, 0.984f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(dispRow2Lbl.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -96f), new Vector2(140f, 34f));

            for (int i = 0; i < ResPresetLabels.Length; i++)
            {
                int idx = i;
                var rb = CreateSegmentedButton(dispCard.transform, $"ResPresetBtn_{i}", ResPresetLabels[i], new Vector2(184f + i * 144f, -96f), new Vector2(136f, 36f), out _setResBgs[i], out _setResBorders[i], out _setResTexts[i]);
                _setResTexts[i].fontSize = 13;
                _setResTexts[i].resizeTextForBestFit = true;
                _setResTexts[i].resizeTextMinSize = 10;
                _setResTexts[i].resizeTextMaxSize = 13;
                rb.onClick.AddListener(() => OnSetWindowResPreset?.Invoke(idx));
            }

            // Section 2: 音频控制 (y = -184, height = 182)
            var audCard = CreateSettingsSectionCard(_settingsGeneralPage.transform, "AudioCard", "音频控制", new Vector2(0f, -184f), new Vector2(924f, 182f));
            var audRow1Lbl = CreateText(audCard.transform, "MuteLbl", "全局音频", 16, new Color(0.86f, 0.93f, 0.99f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(audRow1Lbl.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -46f), new Vector2(140f, 34f));

            var muteBtn = CreateSegmentedButton(audCard.transform, "SetMuteToggleBtn", "音效：开启", new Vector2(184f, -46f), new Vector2(176f, 34f), out _setMuteBg, out _setMuteBorder, out _setMuteText);
            muteBtn.onClick.AddListener(() => OnToggleMute?.Invoke());

            var testBtn = CreateButton(audCard.transform, "TestAudioBtn", "测试音效", new Color(0.08f, 0.18f, 0.28f, 0.96f), new Color(0.86f, 0.96f, 1f), 14, FontStyle.Bold);
            SetAnchoredRect(testBtn.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(376f, -46f), new Vector2(132f, 34f));
            testBtn.onClick.AddListener(() => OnTestAudio?.Invoke());

            _setMasterSlider = CreateStyledSliderRow(audCard.transform, "MasterVolRow", "主音量", -92f, out _setMasterValueText);
            _setMasterSlider.onValueChanged.AddListener(v =>
            {
                _lastKnownMasterVol = Mathf.Clamp01(v);
                if (_setMasterValueText != null) _setMasterValueText.text = $"{Mathf.RoundToInt(_lastKnownMasterVol * 100f)}%";
                RefreshTitleStatusTelemetry();
                OnSetMasterVolume?.Invoke(_lastKnownMasterVol);
            });

            _setSfxSlider = CreateStyledSliderRow(audCard.transform, "SfxVolRow", "音效音量", -136f, out _setSfxValueText);
            _setSfxSlider.onValueChanged.AddListener(v =>
            {
                _lastKnownSfxVol = Mathf.Clamp01(v);
                if (_setSfxValueText != null) _setSfxValueText.text = $"{Mathf.RoundToInt(_lastKnownSfxVol * 100f)}%";
                OnSetSfxVolume?.Invoke(_lastKnownSfxVol);
            });

            // Section 3: 对战与操作 (y = -384, height = 160)
            var gpCard = CreateSettingsSectionCard(_settingsGeneralPage.transform, "GameplayCard", "对战与操作", new Vector2(0f, -384f), new Vector2(924f, 160f));
            var spdLbl = CreateText(gpCard.transform, "SpeedLbl", "默认战斗倍速", 16, new Color(0.86f, 0.93f, 0.99f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(spdLbl.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -46f), new Vector2(140f, 34f));

            for (int i = 0; i < 3; i++)
            {
                float spd = SpeedPresetValues[i];
                var sb = CreateSegmentedButton(gpCard.transform, $"SpeedPresetBtn_{i}", $"{spd:0}x 倍速", new Vector2(184f + i * 144f, -46f), new Vector2(134f, 34f), out _setSpeedBgs[i], out _setSpeedBorders[i], out _setSpeedTexts[i]);
                sb.onClick.AddListener(() => OnSetDefaultSpeed?.Invoke(spd));
            }

            var hkLbl = CreateText(gpCard.transform, "HotkeysLbl", "常用快捷键", 14, new Color(0.60f, 0.78f, 0.92f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(hkLbl.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -96f), new Vector2(120f, 34f));
            var hkBody = CreateText(
                gpCard.transform, "HotkeysBody",
                "<b>D</b> 刷新商店   ·   <b>S</b> 冻结商店   ·   <b>G</b> 购买经验升本   ·   <b>C</b> 开始战斗\n<b>M</b> 静音切换   ·   <b>F11</b> 全屏切换   ·   <b>ESC</b> 打开 / 关闭设置",
                14, new Color(0.80f, 0.90f, 0.96f), TextAnchor.MiddleLeft, FontStyle.Normal);
            hkBody.supportRichText = true;
            hkBody.lineSpacing = 1.32f;
            SetAnchoredRect(hkBody.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(162f, -88f), new Vector2(720f, 52f));

            // General Tab Footer: 恢复默认 | 返回主界面 (局内显示) | 退出游戏 | 完成
            var resetBtn = CreateTacticalButton(
                _settingsGeneralPage.transform, "SettingsResetBtn",
                new Color(0.08f, 0.14f, 0.24f, 0.94f),
                new Color(0.42f, 0.68f, 0.90f, 0.42f),
                new Color(0.48f, 0.78f, 1.00f, 1f),
                12f, out _, out _, out _);
            SetAnchoredRect(resetBtn.gameObject, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(28f, 20f), new Vector2(138f, 44f));
            var resetLbl = CreateText(resetBtn.transform, "Label", "恢复默认", 15, new Color(0.88f, 0.95f, 1f), TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(resetLbl.gameObject);
            resetBtn.onClick.AddListener(() => OnResetSettings?.Invoke());

            var retTitleBtn = CreateTacticalButton(
                _settingsGeneralPage.transform, "SettingsReturnTitleBtn",
                new Color(0.08f, 0.22f, 0.36f, 0.96f),
                new Color(0.24f, 0.80f, 1.00f, 0.52f),
                new Color(0.32f, 0.88f, 1.00f, 1f),
                12f, out _, out _, out _);
            _settingsReturnTitleBtnObj = retTitleBtn.gameObject;
            SetAnchoredRect(retTitleBtn.gameObject, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(182f, 20f), new Vector2(160f, 44f));
            var retLbl = CreateText(retTitleBtn.transform, "Label", "返回主界面", 15, new Color(0.90f, 0.97f, 1f), TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(retLbl.gameObject);
            retTitleBtn.onClick.AddListener(() =>
            {
                CloseSettingsModal();
                OnReturnToTitle?.Invoke();
            });

            var exitAppBtn = CreateTacticalButton(
                _settingsGeneralPage.transform, "SettingsExitAppBtn",
                new Color(0.36f, 0.08f, 0.14f, 0.96f),
                new Color(1.00f, 0.36f, 0.44f, 0.58f),
                new Color(1.00f, 0.44f, 0.50f, 1f),
                12f, out _, out _, out _);
            _settingsExitBtnRect = exitAppBtn.GetComponent<RectTransform>();
            SetAnchoredRect(exitAppBtn.gameObject, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(358f, 20f), new Vector2(148f, 44f));
            var exitAppLbl = CreateText(exitAppBtn.transform, "Label", "退出游戏", 15, new Color(1.00f, 0.82f, 0.84f), TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(exitAppLbl.gameObject);
            exitAppBtn.onClick.AddListener(() =>
            {
                CloseSettingsModal();
                OnExitApplication?.Invoke();
            });

            var doneBtn = CreateTacticalButton(
                _settingsGeneralPage.transform, "SettingsDoneBtn",
                new Color(0.05f, 0.40f, 0.36f, 0.97f),
                new Color(0.24f, 0.92f, 0.78f, 0.72f),
                new Color(0.32f, 1.00f, 0.84f, 1f),
                12f, out _, out _, out _);
            SetAnchoredRect(doneBtn.gameObject, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 20f), new Vector2(168f, 44f));
            var doneLbl = CreateText(doneBtn.transform, "Label", "完 成", 17, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(doneLbl.gameObject);
            doneBtn.onClick.AddListener(CloseSettingsModal);

            // ---- Tab 1 Page: 配置 API (Embedded Two-Pane Multi-AI Manager) ----
            _settingsApiPage = new GameObject("SettingsApiPage");
            _settingsApiPage.transform.SetParent(box.transform, false);
            SetAnchoredRect(_settingsApiPage, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, -68f));
            BuildPvAConfigEmbeddedTab(_settingsApiPage.transform);

            SwitchSettingsTab(0, false);
            RefreshSettingsControls();
            _settingsModal.SetActive(false);
        }

        private GameObject CreateSettingsSectionCard(Transform parent, string name, string sectionTitle, Vector2 pos, Vector2 size)
        {
            var card = CreatePanel(parent, name, new Color(0.067f, 0.110f, 0.176f, 0.92f), 10f);
            SetAnchoredRect(card, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), pos, size);
            AddGlassBorder(card, new Color(0.000f, 0.898f, 1.000f, 0.30f), 10f);

            var acc = CreateFlatPanel(card.transform, "SecAccent", new Color(0.000f, 0.898f, 1.000f, 0.95f));
            acc.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(acc, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -15f), new Vector2(4f, 16f));

            var ttl = CreateText(card.transform, "SecTitle", sectionTitle, 15, new Color(0.765f, 0.961f, 1.000f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(ttl.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -12f), new Vector2(240f, 22f));
            return card;
        }

        private Button CreateSegmentedButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, out Image bgImg, out Image borderImg, out Text labelText)
        {
            var go = CreatePanel(parent, name, new Color(0.06f, 0.14f, 0.24f, 0.36f), 14f);
            SetAnchoredRect(go, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), pos, size);
            bgImg = go.GetComponent<Image>();
            borderImg = AddGlassBorder(go, new Color(0f, 0f, 0f, 0f), 14f);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = bgImg;
            ApplyButtonStyle(btn);
            go.AddComponent<UiHoverLift>().HoverScale = 1.03f;
            labelText = CreateText(go.transform, "Label", label, 14, new Color(0.84f, 0.92f, 0.98f), TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(labelText.gameObject);
            return btn;
        }

        private Slider CreateStyledSliderRow(Transform parent, string name, string label, float yPos, out Text valueText)
        {
            var row = new GameObject(name);
            row.transform.SetParent(parent, false);
            SetAnchoredRect(row, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, yPos), new Vector2(-48f, 32f));

            var lbl = CreateText(row.transform, "Label", label, 16, new Color(0.86f, 0.93f, 0.99f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(lbl.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(140f, 28f));

            var sliderGo = new GameObject("Slider");
            sliderGo.transform.SetParent(row.transform, false);
            SetAnchoredRect(sliderGo, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(156f, 0f), new Vector2(490f, 26f));

            var bg = CreatePanel(sliderGo.transform, "Background", new Color(0.08f, 0.14f, 0.24f, 0.96f), 5f);
            SetAnchoredRect(bg, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 10f));
            AddGlassBorder(bg, new Color(0.38f, 0.62f, 0.84f, 0.34f), 5f);

            var fillArea = new GameObject("FillArea");
            fillArea.transform.SetParent(sliderGo.transform, false);
            SetAnchoredRect(fillArea, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-4f, 10f));

            var fill = CreatePanel(fillArea.transform, "Fill", new Color(0.18f, 0.90f, 0.68f, 0.96f), 5f);
            fill.GetComponent<Image>().raycastTarget = false;
            var fillRt = fill.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;

            var handleArea = new GameObject("HandleSlideArea");
            handleArea.transform.SetParent(sliderGo.transform, false);
            SetAnchoredRect(handleArea, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-22f, 22f));

            var handle = CreateFlatPanel(handleArea.transform, "Handle", Color.white);
            var hImg = handle.GetComponent<Image>();
            hImg.sprite = _circleSprite;
            SetAnchoredRect(handle, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22f, 0f));
            AddDropShadow(handle, 2f, 0.55f);

            var slider = sliderGo.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.direction = Slider.Direction.LeftToRight;
            slider.fillRect = fillRt;
            slider.handleRect = handle.GetComponent<RectTransform>();
            slider.targetGraphic = hImg;

            valueText = CreateText(row.transform, "Value", "85%", 15, new Color(0.52f, 0.98f, 0.84f), TextAnchor.MiddleRight, FontStyle.Bold);
            SetAnchoredRect(valueText.gameObject, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 0f), new Vector2(72f, 28f));

            return slider;
        }

        private void RefreshSettingsControls()
        {
            StyleSegment(_setModeBorderlessBg, _setModeBorderlessBorder, _setModeBorderlessText, _lastKnownBorderless, new Color(0.294f, 0.906f, 0.820f));
            StyleSegment(_setModeWindowBg, _setModeWindowBorder, _setModeWindowText, !_lastKnownBorderless, new Color(0.000f, 0.898f, 1.000f));

            for (int i = 0; i < _setResBgs.Length; i++)
            {
                bool active = i == _lastKnownResPreset;
                StyleSegment(_setResBgs[i], _setResBorders[i], _setResTexts[i], active, new Color(0.000f, 0.898f, 1.000f));
            }

            if (_setMuteText != null)
            {
                _setMuteText.text = _lastKnownMuted ? "音效：已静音" : "音效：开启";
                StyleSegment(_setMuteBg, _setMuteBorder, _setMuteText, !_lastKnownMuted, _lastKnownMuted ? new Color(0.92f, 0.36f, 0.40f) : new Color(0.18f, 0.90f, 0.68f));
                if (_lastKnownMuted)
                {
                    if (_setMuteBg != null) _setMuteBg.color = new Color(0.28f, 0.09f, 0.13f, 0.95f);
                    if (_setMuteBorder != null) _setMuteBorder.color = new Color(0.95f, 0.38f, 0.42f, 0.80f);
                    if (_setMuteText != null) _setMuteText.color = new Color(1.00f, 0.74f, 0.76f);
                }
            }

            if (_setMasterSlider != null) _setMasterSlider.SetValueWithoutNotify(_lastKnownMasterVol);
            if (_setMasterValueText != null) _setMasterValueText.text = $"{Mathf.RoundToInt(_lastKnownMasterVol * 100f)}%";
            if (_setSfxSlider != null) _setSfxSlider.SetValueWithoutNotify(_lastKnownSfxVol);
            if (_setSfxValueText != null) _setSfxValueText.text = $"{Mathf.RoundToInt(_lastKnownSfxVol * 100f)}%";

            for (int i = 0; i < 3; i++)
            {
                bool active = Mathf.Abs(_lastKnownDefaultSpeed - SpeedPresetValues[i]) < 0.2f;
                StyleSegment(_setSpeedBgs[i], _setSpeedBorders[i], _setSpeedTexts[i], active, new Color(0.96f, 0.78f, 0.30f));
            }
        }

        private static void StyleSegment(Image bg, Image border, Text txt, bool active, Color accent)
        {
            if (bg != null)
            {
                bg.color = active
                    ? new Color(accent.r * 0.40f, accent.g * 0.46f, accent.b * 0.52f, 0.96f)
                    : new Color(0.075f, 0.145f, 0.238f, 0.92f);
            }
            if (border != null)
            {
                border.color = active
                    ? new Color(accent.r, accent.g, accent.b, 0.36f)
                    : new Color(0f, 0f, 0f, 0f);
            }
            if (txt != null)
            {
                txt.color = active ? Color.white : new Color(0.80f, 0.88f, 0.96f);
            }
        }

        private Button CreateModalCloseButton(Transform parent, string name, Action onClick)
        {
            var go = CreatePanel(parent, name, new Color(0.14f, 0.07f, 0.10f, 0.92f), 7f);
            AddGlassBorder(go, new Color(0.92f, 0.38f, 0.44f, 0.56f), 7f);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            ApplyButtonStyle(btn);
            var txt = CreateText(go.transform, "X", "×", 22, new Color(1.00f, 0.82f, 0.84f), TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(txt.gameObject);
            btn.onClick.AddListener(() => onClick?.Invoke());
            return btn;
        }

        // ==================== Compendium Modal ====================
        private void BuildCompendiumModal(Transform parent)
        {
            _compendiumModal = CreatePanel(parent, "CompendiumModal", new Color(0.008f, 0.015f, 0.032f, 0.80f));
            StretchFull(_compendiumModal);
            var backdropBtn = _compendiumModal.AddComponent<Button>();
            backdropBtn.transition = Selectable.Transition.None;
            backdropBtn.onClick.AddListener(CloseCompendiumModal);

            var box = CreatePanel(_compendiumModal.transform, "CompendiumBox", new Color(0.024f, 0.040f, 0.074f, 0.98f), 14f);
            SetAnchoredRect(box, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1520f, 860f));
            AddSoftShadowSibling(box, new Color(0f, 0f, 0f, 0.78f), -10f);
            AddGlassBorder(box, new Color(0.30f, 0.79f, 1.00f, 0.56f), 14f);

            var topAcc = CreateFlatPanel(box.transform, "TopAccent", CompTabAccent);
            topAcc.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(topAcc, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(-36f, 3f));

            // Header
            var hTitle = CreateText(box.transform, "HeaderTitle", "图 鉴  //  COMPENDIUM", 24, new Color(0.96f, 0.86f, 0.42f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(hTitle.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -18f), new Vector2(380f, 38f));
            AddTextShadow(hTitle);

            var tabUnitsBtn = CreateSegmentedButton(box.transform, "CompTabUnitsBtn", "单位图鉴", new Vector2(586f, -18f), new Vector2(168f, 38f), out _compTabUnitsBg, out _compTabUnitsBorder, out _compTabUnitsText);
            _compTabUnitsText.fontSize = 16;
            tabUnitsBtn.onClick.AddListener(() => SwitchCompendiumTab(0));

            var tabTraitsBtn = CreateSegmentedButton(box.transform, "CompTabTraitsBtn", "盟约图鉴", new Vector2(766f, -18f), new Vector2(168f, 38f), out _compTabTraitsBg, out _compTabTraitsBorder, out _compTabTraitsText);
            _compTabTraitsText.fontSize = 16;
            tabTraitsBtn.onClick.AddListener(() => SwitchCompendiumTab(1));

            var closeBtn = CreateModalCloseButton(box.transform, "CompendiumCloseBtn", CloseCompendiumModal);
            SetAnchoredRect(closeBtn.gameObject, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -18f), new Vector2(40f, 36f));

            var hDiv = CreateFlatPanel(box.transform, "HeaderDivider", new Color(0.96f, 0.78f, 0.30f, 0.24f));
            hDiv.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(hDiv, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -68f), new Vector2(-56f, 1f));

            // Pages
            _compUnitsPage = new GameObject("CompUnitsPage");
            _compUnitsPage.transform.SetParent(box.transform, false);
            SetAnchoredRect(_compUnitsPage, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, -34f), new Vector2(-48f, -84f));
            BuildCompendiumUnitsPage(_compUnitsPage.transform);

            _compTraitsPage = new GameObject("CompTraitsPage");
            _compTraitsPage.transform.SetParent(box.transform, false);
            SetAnchoredRect(_compTraitsPage, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, -34f), new Vector2(-48f, -84f));
            BuildCompendiumTraitsPage(_compTraitsPage.transform);

            SwitchCompendiumTab(0);
            _compendiumModal.SetActive(false);
        }

        private void SwitchCompendiumTab(int tabIndex)
        {
            bool showUnits = tabIndex == 0;
            if (_compUnitsPage != null) _compUnitsPage.SetActive(showUnits);
            if (_compTraitsPage != null) _compTraitsPage.SetActive(!showUnits);
            StyleSegment(_compTabUnitsBg, _compTabUnitsBorder, _compTabUnitsText, showUnits, CompTabAccent);
            StyleSegment(_compTabTraitsBg, _compTabTraitsBorder, _compTabTraitsText, !showUnits, CompTabAccent);
            if (showUnits)
            {
                RebuildCompendiumUnitCards();
                RefreshCompendiumDetailInspector();
            }
            else
            {
                RebuildCompendiumTraitCards();
            }
        }

        private void BuildCompendiumUnitsPage(Transform root)
        {
            // Filter Bar (top 84px)
            var filterBar = CreatePanel(root, "FilterBar", CompBasePanelBg, 10f);
            SetAnchoredRect(filterBar, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(0f, 84f));
            AddGlassBorder(filterBar, new Color(0.36f, 0.60f, 0.82f, 0.24f), 10f);

            var costLbl = CreateText(filterBar.transform, "CostFilterLbl", "费用", 13, new Color(0.62f, 0.78f, 0.92f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(costLbl.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -10f), new Vector2(46f, 28f));

            string[] costLabels = { "全部", "1 费", "2 费", "3 费", "4 费", "5 费" };
            for (int c = 0; c <= 5; c++)
            {
                int cf = c;
                var cb = CreateSegmentedButton(filterBar.transform, $"CostFilter_{c}", costLabels[c], new Vector2(68f + c * 92f, -10f), new Vector2(82f, 28f), out _compCostFilterBgs[c], out _compCostFilterBorders[c], out _compCostFilterTexts[c]);
                _compCostFilterTexts[c].fontSize = 13;
                cb.onClick.AddListener(() =>
                {
                    _compCostFilter = cf;
                    RebuildCompendiumUnitCards();
                    RefreshCompendiumDetailInspector();
                });
            }

            _compUnitCountText = CreateText(filterBar.transform, "UnitCountText", "共 0 / 0 名单位", 13, new Color(0.96f, 0.84f, 0.44f), TextAnchor.MiddleRight, FontStyle.Bold);
            SetAnchoredRect(_compUnitCountText.gameObject, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -10f), new Vector2(220f, 28f));

            var facLbl = CreateText(filterBar.transform, "FacFilterLbl", "阵营", 13, new Color(0.62f, 0.78f, 0.92f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(facLbl.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -46f), new Vector2(46f, 28f));

            float fx = 68f;
            for (int f = 0; f < CompFactionNames.Length; f++)
            {
                int ff = f;
                float bw = CompFactionNames[f].Length >= 4 ? 98f : 78f;
                var fb = CreateSegmentedButton(filterBar.transform, $"FacFilter_{f}", CompFactionNames[f], new Vector2(fx, -46f), new Vector2(bw, 28f), out _compFactionFilterBgs[f], out _compFactionFilterBorders[f], out _compFactionFilterTexts[f]);
                _compFactionFilterTexts[f].fontSize = 13;
                fb.onClick.AddListener(() =>
                {
                    _compFactionFilter = ff;
                    RebuildCompendiumUnitCards();
                    RefreshCompendiumDetailInspector();
                });
                fx += bw + 10f;
            }

            // Left Scrollable Grid (836px wide)
            var leftWrap = CreatePanel(root, "UnitGridWrap", new Color(0.020f, 0.034f, 0.062f, 0.90f), 10f);
            SetAnchoredRect(leftWrap, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(0f, -48f), new Vector2(836f, -102f));
            AddGlassBorder(leftWrap, new Color(0.36f, 0.60f, 0.82f, 0.24f), 10f);

            var viewport = CreateFlatPanel(leftWrap.transform, "Viewport", new Color(1f, 1f, 1f, 0.001f));
            SetAnchoredRect(viewport, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(-8f, 0f), new Vector2(-24f, -12f));
            viewport.AddComponent<RectMask2D>();

            var content = new GameObject("Content");
            content.transform.SetParent(viewport.transform, false);
            var crt = content.AddComponent<RectTransform>();
            crt.anchorMin = new Vector2(0f, 1f);
            crt.anchorMax = new Vector2(1f, 1f);
            crt.pivot = new Vector2(0.5f, 1f);
            crt.anchoredPosition = Vector2.zero;
            crt.sizeDelta = new Vector2(0f, 0f);
            var grid = content.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(148f, 168f);
            grid.spacing = new Vector2(12f, 12f);
            grid.padding = new RectOffset(8, 8, 8, 12);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 5;
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            var csf = content.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            _compUnitGridContent = content.transform;

            var sb = CreateVerticalScrollbar(leftWrap.transform, "UnitScrollbar");
            _compUnitScrollRect = leftWrap.AddComponent<ScrollRect>();
            _compUnitScrollRect.viewport = viewport.GetComponent<RectTransform>();
            _compUnitScrollRect.content = crt;
            _compUnitScrollRect.horizontal = false;
            _compUnitScrollRect.vertical = true;
            _compUnitScrollRect.scrollSensitivity = 52f;
            _compUnitScrollRect.movementType = ScrollRect.MovementType.Clamped;
            _compUnitScrollRect.verticalScrollbar = sb;
            _compUnitScrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

            // Right Detail Inspector (620px wide)
            var detail = CreatePanel(root, "UnitDetailPane", CompBasePanelBg, 12f);
            SetAnchoredRect(detail, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(0f, -48f), new Vector2(620f, -102f));
            _compDetailBorder = AddGlassBorder(detail, new Color(0.18f, 0.90f, 0.68f, 0.45f), 12f);

            // Top identity block
            _compDetailAvatarFrame = CreatePanel(detail.transform, "DetailAvatarFrame", new Color(0.56f, 0.64f, 0.74f), 10f).GetComponent<Image>();
            SetAnchoredRect(_compDetailAvatarFrame.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -20f), new Vector2(106f, 106f));
            var avInner = CreatePanel(_compDetailAvatarFrame.transform, "InnerBg", new Color(0.04f, 0.06f, 0.11f, 1f), 8f);
            SetAnchoredRect(avInner, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-6f, -6f));
            var avGo = new GameObject("Avatar");
            avGo.transform.SetParent(avInner.transform, false);
            StretchFull(avGo);
            _compDetailAvatarImg = avGo.AddComponent<RawImage>();
            _compDetailAvatarImg.raycastTarget = false;

            _compDetailNameText = CreateText(detail.transform, "DetailName", "—", 28, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(_compDetailNameText.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(146f, -22f), new Vector2(448f, 38f));
            AddTextShadow(_compDetailNameText);

            _compDetailMetaText = CreateText(detail.transform, "DetailMeta", "—", 14, new Color(0.76f, 0.86f, 0.96f), TextAnchor.MiddleLeft, FontStyle.Normal);
            SetAnchoredRect(_compDetailMetaText.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(146f, -60f), new Vector2(448f, 22f));

            string[] starLabels = { "★ 1星", "★★ 2星", "★★★ 3星" };
            for (int s = 0; s < 3; s++)
            {
                int starVal = s + 1;
                var sbBtn = CreateSegmentedButton(detail.transform, $"StarBtn_{starVal}", starLabels[s], new Vector2(146f + s * 102f, -92f), new Vector2(94f, 30f), out _compStarBgs[s], out _compStarBorders[s], out _compStarTexts[s]);
                _compStarTexts[s].fontSize = 13;
                sbBtn.onClick.AddListener(() =>
                {
                    _compSelectedStar = starVal;
                    RefreshCompendiumDetailInspector();
                });
            }

            // Trait chips row
            var chipRow = new GameObject("DetailTraitChips");
            chipRow.transform.SetParent(detail.transform, false);
            SetAnchoredRect(chipRow, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -142f), new Vector2(-44f, 28f));
            var chipLayout = chipRow.AddComponent<HorizontalLayoutGroup>();
            chipLayout.spacing = 8f;
            chipLayout.childAlignment = TextAnchor.MiddleLeft;
            chipLayout.childControlWidth = false;
            chipLayout.childControlHeight = false;
            for (int c = 0; c < _compDetailTraitChips.Length; c++)
            {
                _compDetailTraitChips[c] = CreateTraitChip(chipRow.transform, $"DetailChip_{c}", 104f, 26f, 7f, 13);
                _compDetailTraitChips[c].Root.SetActive(false);
            }

            // 4x2 Stat Grid
            string[] statNames = { "生命值", "攻击力", "防御力", "法术抗性", "攻击距离", "攻击间隔", "移动速度", "定位特性" };
            for (int i = 0; i < 8; i++)
            {
                int col = i % 4;
                int row = i / 4;
                var tile = CreatePanel(detail.transform, $"StatTile_{i}", new Color(0.048f, 0.078f, 0.136f, 0.90f), 8f);
                SetAnchoredRect(tile, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f + col * 146f, -184f - row * 64f), new Vector2(138f, 56f));
                AddGlassBorder(tile, new Color(0.36f, 0.58f, 0.80f, 0.22f), 8f);

                var sl = CreateText(tile.transform, "Lbl", statNames[i], 11, new Color(0.58f, 0.72f, 0.86f), TextAnchor.MiddleLeft, FontStyle.Normal);
                SetAnchoredRect(sl.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(-18f, 16f));

                var sv = CreateText(tile.transform, "Val", "—", 16, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
                sv.resizeTextForBestFit = true;
                sv.resizeTextMinSize = 11;
                sv.resizeTextMaxSize = 16;
                SetAnchoredRect(sv.gameObject, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(-18f, 24f));
                _compDetailStatValues[i] = sv;
            }

            // 特质 Card (unified base color + Stronghold green text & border)
            var traitCard = CreatePanel(detail.transform, "DetailTraitCard", CompBasePanelBg, 10f);
            SetAnchoredRect(traitCard, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -322f), new Vector2(-44f, 138f));
            AddGlassBorder(traitCard, new Color(0.18f, 0.90f, 0.68f, 0.52f), 10f);
            var tHeader = CreateText(traitCard.transform, "Title", "特质", 14, new Color(0.28f, 0.96f, 0.74f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(tHeader.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(-32f, 22f));
            _compDetailTraitBodyText = CreateText(traitCard.transform, "Body", "—", 14, new Color(0.62f, 0.97f, 0.77f), TextAnchor.UpperLeft, FontStyle.Normal);
            _compDetailTraitBodyText.supportRichText = true;
            _compDetailTraitBodyText.lineSpacing = 1.24f;
            SetAnchoredRect(_compDetailTraitBodyText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -14f), new Vector2(-32f, -44f));

            // 战斗机制 Card (unified base color)
            var mechCard = CreatePanel(detail.transform, "DetailMechCard", CompBasePanelBg, 10f);
            SetAnchoredRect(mechCard, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -230f), new Vector2(-44f, -498f));
            AddGlassBorder(mechCard, new Color(0.32f, 0.76f, 0.98f, 0.34f), 10f);
            var mHeader = CreateText(mechCard.transform, "Title", "战斗机制与技能", 14, new Color(0.42f, 0.84f, 1.00f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(mHeader.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(-32f, 22f));
            _compDetailMechBodyText = CreateText(mechCard.transform, "Body", "—", 14, new Color(0.84f, 0.91f, 0.97f), TextAnchor.UpperLeft, FontStyle.Normal);
            _compDetailMechBodyText.supportRichText = true;
            _compDetailMechBodyText.lineSpacing = 1.24f;
            SetAnchoredRect(_compDetailMechBodyText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -14f), new Vector2(-32f, -44f));
        }

        private void BuildCompendiumTraitsPage(Transform root)
        {
            // Category Filter Row
            var catBar = CreatePanel(root, "TraitCatBar", CompBasePanelBg, 10f);
            SetAnchoredRect(catBar, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(0f, 48f));
            AddGlassBorder(catBar, new Color(0.36f, 0.60f, 0.82f, 0.24f), 10f);

            string[] catLabels = { "全部盟约", "阵营盟约", "战斗盟约", "经济盟约" };
            for (int i = 0; i < 4; i++)
            {
                int ci = i;
                var cb = CreateSegmentedButton(catBar.transform, $"TraitCatBtn_{i}", catLabels[i], new Vector2(16f + i * 118f, -9f), new Vector2(108f, 30f), out _compTraitCatBgs[i], out _compTraitCatBorders[i], out _compTraitCatTexts[i]);
                _compTraitCatTexts[i].fontSize = 13;
                cb.onClick.AddListener(() =>
                {
                    _compTraitCatFilter = ci;
                    RebuildCompendiumTraitCards();
                });
            }

            _compTraitCountText = CreateText(catBar.transform, "TraitCountText", "共 0 个盟约", 13, new Color(0.52f, 0.96f, 0.82f), TextAnchor.MiddleRight, FontStyle.Bold);
            SetAnchoredRect(_compTraitCountText.gameObject, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-20f, 0f), new Vector2(200f, 28f));

            // Scrollable 2-Column Card Grid
            var wrap = CreatePanel(root, "TraitGridWrap", new Color(0.020f, 0.034f, 0.062f, 0.90f), 10f);
            SetAnchoredRect(wrap, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, -30f), new Vector2(0f, -66f));
            AddGlassBorder(wrap, new Color(0.36f, 0.60f, 0.82f, 0.24f), 10f);

            var viewport = CreateFlatPanel(wrap.transform, "Viewport", new Color(1f, 1f, 1f, 0.001f));
            SetAnchoredRect(viewport, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(-8f, 0f), new Vector2(-28f, -14f));
            viewport.AddComponent<RectMask2D>();

            var content = new GameObject("Content");
            content.transform.SetParent(viewport.transform, false);
            var crt = content.AddComponent<RectTransform>();
            crt.anchorMin = new Vector2(0f, 1f);
            crt.anchorMax = new Vector2(1f, 1f);
            crt.pivot = new Vector2(0.5f, 1f);
            crt.anchoredPosition = Vector2.zero;
            crt.sizeDelta = new Vector2(0f, 0f);
            var grid = content.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(704f, 194f);
            grid.spacing = new Vector2(16f, 14f);
            grid.padding = new RectOffset(8, 8, 8, 12);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            var csf = content.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            _compTraitGridContent = content.transform;

            var sb = CreateVerticalScrollbar(wrap.transform, "TraitScrollbar");
            _compTraitScrollRect = wrap.AddComponent<ScrollRect>();
            _compTraitScrollRect.viewport = viewport.GetComponent<RectTransform>();
            _compTraitScrollRect.content = crt;
            _compTraitScrollRect.horizontal = false;
            _compTraitScrollRect.vertical = true;
            _compTraitScrollRect.scrollSensitivity = 52f;
            _compTraitScrollRect.movementType = ScrollRect.MovementType.Clamped;
            _compTraitScrollRect.verticalScrollbar = sb;
            _compTraitScrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
        }

        private Scrollbar CreateVerticalScrollbar(Transform parent, string name)
        {
            var sbGo = CreatePanel(parent, name, new Color(0.05f, 0.08f, 0.14f, 0.72f), 4f);
            SetAnchoredRect(sbGo, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-5f, 0f), new Vector2(8f, -16f));

            var slidingArea = new GameObject("SlidingArea");
            slidingArea.transform.SetParent(sbGo.transform, false);
            StretchFull(slidingArea);

            var handle = CreatePanel(slidingArea.transform, "Handle", new Color(0.32f, 0.78f, 0.92f, 0.62f), 4f);
            var hRt = handle.GetComponent<RectTransform>();
            hRt.anchorMin = Vector2.zero;
            hRt.anchorMax = Vector2.one;
            hRt.offsetMin = Vector2.zero;
            hRt.offsetMax = Vector2.zero;

            var sb = sbGo.AddComponent<Scrollbar>();
            sb.direction = Scrollbar.Direction.BottomToTop;
            sb.handleRect = hRt;
            sb.targetGraphic = handle.GetComponent<Image>();
            return sb;
        }

        private bool MatchesCompendiumUnitFilter(UnityUnitDef u)
        {
            if (u == null) return false;
            if (_compCostFilter > 0 && u.cost != _compCostFilter) return false;
            if (_compFactionFilter > 0)
            {
                if (_compFactionFilter <= 7)
                {
                    string target = CompFactionNames[_compFactionFilter];
                    bool has = false;
                    if (u.factions != null)
                    {
                        for (int i = 0; i < u.factions.Length; i++)
                        {
                            if (u.factions[i] == target) { has = true; break; }
                        }
                    }
                    if (!has) return false;
                }
                else
                {
                    bool hasEcon = false;
                    if (u.classes != null)
                    {
                        for (int i = 0; i < u.classes.Length; i++)
                        {
                            for (int e = 0; e < EconomyTraitNames.Length; e++)
                            {
                                if (u.classes[i] == EconomyTraitNames[e]) { hasEcon = true; break; }
                            }
                            if (hasEcon) break;
                        }
                    }
                    if (!hasEcon) return false;
                }
            }
            return true;
        }

        private void RebuildCompendiumUnitCards()
        {
            EnsureCompendiumUnitsLoaded();
            if (_compUnitGridContent == null) return;

            for (int c = 0; c <= 5; c++)
            {
                Color acc = c == 0 ? new Color(0.18f, 0.90f, 0.68f) : GetCostColor(c);
                StyleSegment(_compCostFilterBgs[c], _compCostFilterBorders[c], _compCostFilterTexts[c], _compCostFilter == c, acc);
            }
            for (int f = 0; f < CompFactionNames.Length; f++)
            {
                Color acc = f == 0 ? new Color(0.18f, 0.90f, 0.68f) : (f == 8 ? new Color(0.98f, 0.78f, 0.24f) : new Color(0.32f, 0.80f, 1.00f));
                var tDef = f >= 1 && f <= 7 ? StrongholdTraitCatalog.GetByName(CompFactionNames[f]) : null;
                if (tDef != null) acc = tDef.AccentColor;
                StyleSegment(_compFactionFilterBgs[f], _compFactionFilterBorders[f], _compFactionFilterTexts[f], _compFactionFilter == f, acc);
            }

            for (int i = 0; i < _compUnitCardObjects.Count; i++)
            {
                if (_compUnitCardObjects[i] != null) Destroy(_compUnitCardObjects[i]);
            }
            _compUnitCardObjects.Clear();
            _compCardBorders.Clear();
            _compCardBgs.Clear();
            _compFilteredUnits.Clear();

            for (int i = 0; i < _compendiumUnits.Count; i++)
            {
                var u = _compendiumUnits[i];
                if (MatchesCompendiumUnitFilter(u)) _compFilteredUnits.Add(u);
            }

            if (_compUnitCountText != null)
            {
                _compUnitCountText.text = $"显示 {_compFilteredUnits.Count} / {_compendiumUnits.Count} 名单位";
            }

            bool selectedStillVisible = false;
            for (int i = 0; i < _compFilteredUnits.Count; i++)
            {
                if (_compFilteredUnits[i].id == _compSelectedUnitId) { selectedStillVisible = true; break; }
            }
            if (!selectedStillVisible && _compFilteredUnits.Count > 0)
            {
                _compSelectedUnitId = _compFilteredUnits[0].id;
            }

            for (int i = 0; i < _compFilteredUnits.Count; i++)
            {
                var u = _compFilteredUnits[i];
                Color costCol = GetCostColor(u.cost);
                bool selected = u.id == _compSelectedUnitId;

                var cardGo = CreatePanel(_compUnitGridContent, $"CompCard_{u.id}",
                    selected ? new Color(0.08f, 0.16f, 0.24f, 0.98f) : CompBasePanelBg, 9f);
                var cardBg = cardGo.GetComponent<Image>();
                var cardBorder = AddGlassBorder(cardGo,
                    selected ? new Color(0.98f, 0.86f, 0.36f, 0.96f) : new Color(costCol.r, costCol.g, costCol.b, 0.56f), 9f);
                _compCardBgs[u.id] = cardBg;
                _compCardBorders[u.id] = cardBorder;

                var btn = cardGo.AddComponent<Button>();
                btn.targetGraphic = cardBg;
                ApplyButtonStyle(btn);
                int uid = u.id;
                btn.onClick.AddListener(() =>
                {
                    _compSelectedUnitId = uid;
                    RefreshCompendiumCardHighlights();
                    RefreshCompendiumDetailInspector();
                });

                // Top cost color bar
                var topBar = CreateFlatPanel(cardGo.transform, "CostBar", costCol);
                topBar.GetComponent<Image>().raycastTarget = false;
                SetAnchoredRect(topBar, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(-14f, 3f));

                // Square Avatar (106x106 prevents portrait squishing)
                var avBox = CreatePanel(cardGo.transform, "AvatarBox", new Color(0.024f, 0.038f, 0.068f, 0.95f), 7f);
                avBox.GetComponent<Image>().raycastTarget = false;
                SetAnchoredRect(avBox, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(106f, 106f));
                var avImgGo = new GameObject("Avatar");
                avImgGo.transform.SetParent(avBox.transform, false);
                SetAnchoredRect(avImgGo, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-6f, -6f));
                var avImg = avImgGo.AddComponent<RawImage>();
                var tex = GetCachedAvatar(u.avatarResource);
                avImg.texture = tex;
                avImg.enabled = tex != null;
                avImg.raycastTarget = false;

                // Cost badge (clean top-right corner)
                var costPill = CreatePanel(cardGo.transform, "CostPill", new Color(0.02f, 0.04f, 0.08f, 0.94f), 5f);
                costPill.GetComponent<Image>().raycastTarget = false;
                SetAnchoredRect(costPill, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-8f, -10f), new Vector2(34f, 20f));
                AddGlassBorder(costPill, costCol, 5f);
                var costTxt = CreateText(costPill.transform, "Val", $"{u.cost}金", 11, costCol, TextAnchor.MiddleCenter, FontStyle.Bold);
                StretchFull(costTxt.gameObject);

                // Name
                var nameTxt = CreateText(cardGo.transform, "Name", u.name, 13, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                nameTxt.resizeTextForBestFit = true;
                nameTxt.resizeTextMinSize = 10;
                nameTxt.resizeTextMaxSize = 13;
                SetAnchoredRect(nameTxt.gameObject, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 25f), new Vector2(-10f, 22f));

                // Sub trait line
                string facStr = (u.factions != null && u.factions.Length > 0) ? u.factions[0] : ((u.classes != null && u.classes.Length > 0) ? u.classes[0] : "特殊");
                string clsStr = (u.classes != null && u.classes.Length > 0) ? u.classes[0] : "";
                string subLine = (clsStr.Length > 0 && clsStr != facStr) ? $"{facStr} · {clsStr}" : facStr;
                var subTxt = CreateText(cardGo.transform, "Sub", subLine, 11, new Color(0.64f, 0.76f, 0.88f), TextAnchor.MiddleCenter, FontStyle.Normal);
                subTxt.resizeTextForBestFit = true;
                subTxt.resizeTextMinSize = 9;
                subTxt.resizeTextMaxSize = 11;
                SetAnchoredRect(subTxt.gameObject, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(-10f, 18f));

                _compUnitCardObjects.Add(cardGo);
            }

            if (_compUnitScrollRect != null) _compUnitScrollRect.verticalNormalizedPosition = 1f;
        }

        private void RefreshCompendiumCardHighlights()
        {
            for (int i = 0; i < _compFilteredUnits.Count; i++)
            {
                var u = _compFilteredUnits[i];
                bool selected = u.id == _compSelectedUnitId;
                Color costCol = GetCostColor(u.cost);
                if (_compCardBgs.TryGetValue(u.id, out var bg) && bg != null)
                    bg.color = selected ? new Color(0.08f, 0.16f, 0.24f, 0.98f) : CompBasePanelBg;
                if (_compCardBorders.TryGetValue(u.id, out var bd) && bd != null)
                    bd.color = selected ? new Color(0.98f, 0.86f, 0.36f, 0.96f) : new Color(costCol.r, costCol.g, costCol.b, 0.56f);
            }
        }

        public void SelectCompendiumUnitForPreview(int unitId, int star = 1)
        {
            _compSelectedUnitId = unitId;
            _compSelectedStar = Mathf.Clamp(star, 1, 3);
            RefreshCompendiumCardHighlights();
            RefreshCompendiumDetailInspector();
        }

        private void RefreshCompendiumDetailInspector()
        {
            UnityUnitDef d = null;
            for (int i = 0; i < _compendiumUnits.Count; i++)
            {
                if (_compendiumUnits[i].id == _compSelectedUnitId) { d = _compendiumUnits[i]; break; }
            }
            if (d == null && _compFilteredUnits.Count > 0) d = _compFilteredUnits[0];
            if (d == null && _compendiumUnits.Count > 0) d = _compendiumUnits[0];
            if (d == null || _compDetailNameText == null) return;

            int st = Mathf.Clamp(_compSelectedStar, 1, 3);
            var mult = StrongholdStarScaling.Get(st, d.cost);
            Color costCol = GetCostColor(d.cost);

            if (_compDetailBorder != null) _compDetailBorder.color = new Color(costCol.r, costCol.g, costCol.b, 0.72f);
            if (_compDetailAvatarFrame != null) _compDetailAvatarFrame.color = costCol;

            var tex = GetCachedAvatar(d.avatarResource);
            _compDetailAvatarImg.texture = tex;
            _compDetailAvatarImg.enabled = tex != null;

            _compDetailNameText.text = d.name;
            string dmgType = d.damageType == "arts" ? "法术伤害" : (d.damageType == "true" ? "真实伤害" : (d.damageType == "none" ? "无普攻" : "物理伤害"));
            _compDetailMetaText.text = $"{d.cost} 金币   ·   {Mathf.Max(1, d.pop)} 人口   ·   {dmgType}";

            for (int s = 0; s < 3; s++)
            {
                bool active = (s + 1) == st;
                Color starAcc = s == 2 ? new Color(1.00f, 0.84f, 0.24f) : (s == 1 ? new Color(0.66f, 0.88f, 1.00f) : new Color(0.66f, 0.76f, 0.86f));
                StyleSegment(_compStarBgs[s], _compStarBorders[s], _compStarTexts[s], active, starAcc);
            }

            CollectUnitTraits(d, _compTraitScratch);
            for (int c = 0; c < _compDetailTraitChips.Length; c++)
            {
                var chip = _compDetailTraitChips[c];
                if (c >= _compTraitScratch.Count)
                {
                    chip.Root.SetActive(false);
                    continue;
                }
                chip.Root.SetActive(true);
                string tName = _compTraitScratch[c];
                float chipW = tName.Length >= 4 ? 104f : (tName.Length == 3 ? 88f : 74f);
                chip.Rect.sizeDelta = new Vector2(chipW, 26f);
                StyleTraitChip(chip, tName, false);
            }

            float maxHp = d.hp * mult.Hp;
            float atk = d.atk * mult.Atk;
            float def = d.def * mult.Def;
            float shield = d.shieldHp * mult.Shield;
            string shieldStr = shield >= 1f ? $" (+{Mathf.RoundToInt(shield)})" : "";
            _compDetailStatValues[0].text = $"{Mathf.RoundToInt(maxHp)}{shieldStr}";
            _compDetailStatValues[1].text = $"{Mathf.RoundToInt(atk)}";
            _compDetailStatValues[2].text = $"{Mathf.RoundToInt(def)}";
            _compDetailStatValues[3].text = $"{Mathf.RoundToInt(d.res)}";
            _compDetailStatValues[4].text = $"{d.range:0.#} 格";
            _compDetailStatValues[5].text = $"{d.attackInterval:0.##} s";
            _compDetailStatValues[6].text = d.immovable ? "固定" : $"{d.moveSpeed:0.##}";
            _compDetailStatValues[7].text = BuildUnitRoleTags(d, d.flying || d.innateFlying, d.stealthCapable);

            string traitStr = StrongholdUnitTraitCatalog.FormatTraitSummary(d.id, st);
            _compDetailTraitBodyText.text = string.IsNullOrEmpty(traitStr)
                ? "暂无专属叠层特质，可通过所属盟约获取全局加成。"
                : traitStr;

            _compDetailMechBodyText.text = BuildCompendiumMechanicDetails(d, st);
        }

        private static string BuildCompendiumMechanicDetails(UnityUnitDef d, int star)
        {
            var mult = StrongholdStarScaling.Get(star, d.cost);
            var parts = new List<string>(6);
            if (!string.IsNullOrEmpty(d.mechTag)) parts.Add($"<color=#F6D164>{d.mechTag}</color>");
            if (d.attackMode == "fireball") parts.Add($"抛射灼燃火球，命中溅射 {d.splashRadius:0.#} 格");
            else if (d.splashRadius > 0f) parts.Add($"普攻范围溅射 {d.splashRadius:0.#} 格");
            if (d.c4Cd > 0f) parts.Add($"每 {d.c4Cd * mult.CdMult:0.#}s 锁头 C4（{d.c4AtkMult * mult.SkillMult:0.##}x 物伤并眩晕）");
            if (d.frostRingCd > 0f) parts.Add($"每 {d.frostRingCd * mult.CdMult:0.#}s 释放冰环并附加寒冷");
            if (d.frostFreezeCd > 0f) parts.Add($"每 {d.frostFreezeCd * mult.CdMult:0.#}s 冻结目标并造成 {d.frostFreezeAtkMult * mult.SkillMult:0.#}x 法伤");
            if (d.collapseCd > 0f) parts.Add($"每 {d.collapseCd * mult.CdMult:0.#}s 坍缩恐惧并铺设国度（降低敌方攻速与伤害）");
            if (d.healSkillTargets > 0) parts.Add($"技能同时治疗 {d.healSkillTargets} 名友方（+{Mathf.RoundToInt(d.healSkillAmount * mult.Heal)}）");
            if (d.regenPerSec > 0f) parts.Add($"每秒自动回复 {Mathf.RoundToInt(d.regenPerSec * mult.Heal)} 点生命");
            if (d.summonSkillCd > 0f) parts.Add($"周期召唤无畏（{d.summonHits} 次受击）");
            if (d.mirrorHits > 0) parts.Add($"自带 / 亡语生成 {d.mirrorHits} 次受击护盾");
            if (d.hasPhase2Revive) parts.Add("阵亡后触发二阶段复活并强化作战能力");
            if (d.dodgeRate > 0f) parts.Add($"物理/法术闪避率 {Mathf.RoundToInt(d.dodgeRate * 100f)}%");
            if (d.burnBuildup > 0f) parts.Add($"攻击附带灼燃损伤 +{d.burnBuildup:0}");
            if (d.corrosionPerHit > 0f) parts.Add($"攻击附带凋亡损伤 +{d.corrosionPerHit:0}");
            if (d.neuralPerHit > 0f) parts.Add($"攻击附带神经损伤 +{d.neuralPerHit:0}");
            if (d.dmgReduction > 0f) parts.Add($"常驻减伤 {Mathf.RoundToInt(d.dmgReduction * 100f)}%");
            if (d.controlImmune) parts.Add("免疫控制效果");
            return parts.Count > 0
                ? string.Join("\n", parts)
                : "标准作战干员，受星级倍率与已激活盟约加成。";
        }

        private void RebuildCompendiumTraitCards()
        {
            EnsureCompendiumUnitsLoaded();
            if (_compTraitGridContent == null) return;

            for (int i = 0; i < 4; i++)
            {
                Color acc = i == 1 ? new Color(0.96f, 0.78f, 0.30f) : (i == 2 ? new Color(0.32f, 0.80f, 1.00f) : (i == 3 ? new Color(1.00f, 0.78f, 0.22f) : new Color(0.18f, 0.90f, 0.68f)));
                StyleSegment(_compTraitCatBgs[i], _compTraitCatBorders[i], _compTraitCatTexts[i], _compTraitCatFilter == i, acc);
            }

            for (int i = 0; i < _compTraitCardObjects.Count; i++)
            {
                if (_compTraitCardObjects[i] != null) Destroy(_compTraitCardObjects[i]);
            }
            _compTraitCardObjects.Clear();

            int shown = 0;
            var all = StrongholdTraitCatalog.AllTraits;
            for (int i = 0; i < all.Length; i++)
            {
                var def = all[i];
                if (_compTraitCatFilter == 1 && !def.IsFaction) continue;
                if (_compTraitCatFilter == 2 && (def.IsFaction || def.IsEconomy)) continue;
                if (_compTraitCatFilter == 3 && !def.IsEconomy) continue;
                shown++;

                var card = CreatePanel(_compTraitGridContent, $"TraitCard_{def.Name}", CompBasePanelBg, 10f);
                AddGlassBorder(card, new Color(def.AccentColor.r, def.AccentColor.g, def.AccentColor.b, 0.46f), 10f);

                // Emblem circle
                var emb = CreateFlatPanel(card.transform, "Emblem", new Color(def.AccentColor.r * 0.26f, def.AccentColor.g * 0.26f, def.AccentColor.b * 0.28f, 0.98f));
                var embImg = emb.GetComponent<Image>();
                embImg.sprite = _circleSprite;
                embImg.raycastTarget = false;
                SetAnchoredRect(emb, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -18f), new Vector2(52f, 52f));
                var embRing = CreateFlatPanel(emb.transform, "Ring", def.AccentColor);
                var erImg = embRing.GetComponent<Image>();
                erImg.sprite = _ringSprite;
                erImg.raycastTarget = false;
                StretchFull(embRing);
                var embChar = CreateText(emb.transform, "Char", def.FirstChar, 24, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                StretchFull(embChar.gameObject);

                // Name + Category badge + Threshold pill
                var tName = CreateText(card.transform, "Name", def.Name, 20, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
                SetAnchoredRect(tName.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(84f, -18f), new Vector2(220f, 28f));

                string catStr = def.IsFaction ? "阵营盟约" : (def.IsEconomy ? "经济盟约 · 场下生效" : "战斗盟约");
                var catTag = CreateText(card.transform, "Cat", catStr, 12, def.AccentColor, TextAnchor.MiddleLeft, FontStyle.Bold);
                SetAnchoredRect(catTag.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(84f, -47f), new Vector2(240f, 20f));

                string tierStr = def.Tiers != null && def.Tiers.Length > 0 ? "激活：" + string.Join(" / ", def.Tiers) : "—";
                var tierPill = CreatePanel(card.transform, "TierPill", new Color(0.02f, 0.04f, 0.08f, 0.88f), 6f);
                SetAnchoredRect(tierPill, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -20f), new Vector2(118f, 28f));
                AddGlassBorder(tierPill, new Color(def.AccentColor.r, def.AccentColor.g, def.AccentColor.b, 0.56f), 6f);
                var tierTxt = CreateText(tierPill.transform, "Txt", tierStr, 13, def.AccentColor, TextAnchor.MiddleCenter, FontStyle.Bold);
                StretchFull(tierTxt.gameObject);

                // Description
                var descTxt = CreateText(card.transform, "Desc", def.Description, 13, new Color(0.86f, 0.92f, 0.97f), TextAnchor.UpperLeft, FontStyle.Normal);
                descTxt.lineSpacing = 1.18f;
                SetAnchoredRect(descTxt.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -76f), new Vector2(-30f, 54f));

                // Associated units strip
                var members = new List<string>(12);
                for (int u = 0; u < _compendiumUnits.Count; u++)
                {
                    var ud = _compendiumUnits[u];
                    CollectUnitTraits(ud, _compTraitScratch);
                    if (_compTraitScratch.Contains(def.Name))
                    {
                        Color cc = GetCostColor(ud.cost);
                        string hex = ColorUtility.ToHtmlStringRGB(cc);
                        members.Add($"<color=#{hex}>{ud.name}</color>");
                    }
                }
                string memText = members.Count > 0 ? $"<color=#8FA6BE>关联单位({members.Count})：</color>" + string.Join(" · ", members) : "<color=#8FA6BE>暂无关联单位</color>";
                var memTxt = CreateText(card.transform, "Members", memText, 12, Color.white, TextAnchor.UpperLeft, FontStyle.Normal);
                memTxt.supportRichText = true;
                memTxt.lineSpacing = 1.16f;
                SetAnchoredRect(memTxt.gameObject, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(-30f, 50f));

                _compTraitCardObjects.Add(card);
            }

            if (_compTraitCountText != null) _compTraitCountText.text = $"显示 {shown} / {all.Length} 个盟约";
            if (_compTraitScrollRect != null) _compTraitScrollRect.verticalNormalizedPosition = 1f;
        }
    }
}
