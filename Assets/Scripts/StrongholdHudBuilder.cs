using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace ArknightsAutoChess
{
    public sealed class ShopCardSnapshot
    {
        public int SlotIndex;
        public UnityUnitDef Unit;
        public bool Purchased;
        public int EffectiveCost;
        public bool IsDiscounted;
        public bool CanAffordable;
        public int OwnedTotalCopies;
        public int OwnedOneStarCount;
        public bool HasThreeStar;
    }

    public sealed class CombatStatEntry
    {
        public int Uid;
        public int UnitId;
        public string Name;
        public string AvatarResource;
        public int Team;
        public int Star;
        public bool IsDead;
        public bool IsSummon;
        public float DamageDealt;
        public float DamageTaken;
    }

    public sealed class UnitHoverInfo
    {
        public UnityUnitDef Def;
        public int Star = 1;
        public bool IsEnemy;
        public bool IsLiveCombat;
        public float CurrentHp;
        public float MaxHp;
        public float ShieldHp;
        public float Atk;
        public float Armor;
        public float Res;
        public float AttackInterval;
        public float Range;
        public float MoveSpeed;
        public bool Flying;
        public bool Stealthed;
    }

    public sealed class StrongholdUiSnapshot
    {
        public int Round;
        public int MaxRounds;
        public bool IsCombatPhase;
        public float PhaseTimeRemaining;
        public float PhaseTimeTotal;
        public int PlayerHp;
        public int MaxPlayerHp;
        public int Gold;
        public int Level;
        public int Xp;
        public int XpToNext;
        public int DeployedPop;
        public int MaxPop;
        public bool ShopFrozen;
        public int RefreshCost;
        public bool NextRefreshFree;
        public float MiracleFreeChancePct;
        public int XpBuyCost;
        public float SpeedMult;
        public int[] CostOdds;
        public bool HasSelectedUnit;
        public string SelectedUnitLabel;
        public int SelectedUnitSellValue;
        public bool IsDraggingUnit;
        public bool GameEnded;
        public bool Victory;
        public bool UncappedStacksMode;
        public int DifficultyIndex;
        public bool IsPvAMode;
        public bool IsAvAMode;
        public bool IsEightPlayerLobby;
        public string PvAOpponentLabel;
        public string AvAEndSummary;
        public string AvAWinnerLabel;
        public int LobbyFinalPlacement;
        public string StatusNotice;
        public ShopCardSnapshot[] ShopCards;
        public List<TraitStatusEntry> Traits;
    }

    public sealed class StrongholdSettingsSnapshot
    {
        public bool IsBorderless;
        public int WindowResPreset; // 0=1280x720, 1=1600x900, 2=1920x1080
        public bool IsMuted;
        public float MasterVolume;
        public float SfxVolume;
        public float DefaultSpeed; // 1f, 2f, 4f
    }

    /// <summary>
    /// Builds and updates the Arknights Stronghold Protocol (卫戍协议) HUD:
    /// top status bar + circular first-character trait badges, above-shop bench deploy counter
    /// + Freeze/Refresh controls, and bottom Level/5-Card Shop/Gold-Sell dock.
    /// </summary>
    public partial class StrongholdHudBuilder : MonoBehaviour
    {
        public event Action<int> OnBuyShopSlot;
        public event Action OnRefreshShop;
        public event Action OnToggleFreeze;
        public event Action OnBuyXp;
        public event Action OnToggleReady;
        public event Action OnToggleSpeed;
        public event Action OnToggleMute;
        public event Action OnToggleDisplayMode;
        public event Action<bool> OnSetDisplayMode;
        public event Action<int> OnSetWindowResPreset;
        public event Action<float> OnSetMasterVolume;
        public event Action<float> OnSetSfxVolume;
        public event Action<float> OnSetDefaultSpeed;
        public event Action OnTestAudio;
        public event Action OnResetSettings;
        public event Action<bool> OnSetUncappedStacksMode;
        public event Action<int> OnSetDifficulty;
        public event Action OnSellSelected;
        public event Action OnStartShowcase;
        public event Action OnQuit;
        public event Action OnStartGameFromTitle;
        public event Action OnReturnToTitle;
        public event Action OnExitApplication;

        private GameObject _gameplayHudRoot;
        private CanvasGroup _gameplayHudGroup;
        private GameObject _titleOverlay;
        private CanvasGroup _titleCanvasGroup;
        private CanvasGroup _edgeFadesGroup;
        private CanvasGroup _noticeToastGroup;
        private RectTransform _titleHeroRect;
        private RectTransform _topBarRect;
        private RectTransform _traitBarRect;
        private RectTransform _aboveShopRect;
        private RectTransform _aboveShopShadowRect;
        private RectTransform _noticeToastRect;
        private Vector2 _titleHeroRestPos;
        private Vector2 _topBarRestPos;
        private Vector2 _traitBarRestPos;
        private Vector2 _bottomDockRestPos;
        private Vector2 _aboveShopRestPos;
        private Vector2 _aboveShopShadowRestPos;
        private Vector2 _statsRestPos;
        private Vector2 _noticeToastRestPos;
        private bool _introActive;
        private float _introElapsed;
        public const float IntroTotalDuration = 1.12f;
        public bool IsIntroPlaying => _introActive;

        private Canvas _canvas;
        private Font _uiFont;
        private Sprite _circleSprite;
        private Sprite _ringSprite;
        private Sprite _whiteSprite;
        private Sprite _roundSprite;
        private Sprite _gradSprite;
        private Sprite _fadeDownSprite;
        private Sprite _fadeUpSprite;
        private Sprite _ringBorderSprite;
        private Sprite _softShadowSprite;
        private GameObject _noticeToast;
        private bool _hasNotice;

        // Top bar refs
        private Text _modeTagText;
        private Image _modeAccImg;
        private GameObject _modePillObj;
        private RectTransform _muteBtnRect;
        private Text _roundText;
        private Text _phaseText;
        private Image _phasePillBg;
        private Image _phaseDot;
        private Image _phaseBorder;
        private Text _hpText;
        private Image _hpBarFill;
        private Image _hpBarGhostFill;
        private GameObject _topHpDotObj;
        private GameObject _topHpLabelObj;
        private GameObject _topHpTrackObj;
        private GameObject _topDeployDotObj;
        private GameObject _topDeployLabelObj;
        private GameObject _topDeployTextObj;
        private Text _topAvASpectatorText;
        private Text _hpDamageFloatText;
        private Vector2 _hpTextRestPos = new Vector2(400f, 5f);
        private float _hpGhostRatio = 1f;
        private float _hpTargetRatio = 1f;
        private float _hpShakeTimer;
        private float _hpFloatTimer;
        private Color _hpRestColor = new Color(0.45f, 0.96f, 0.62f);

        private RectTransform _timerRootRect;
        private Image _timerPulseRing;
        private float _timerBounceTimer;
        private bool _timerBounceUrgent;

        // Feedback overlays (4-edge danger vignette, 10s countdown, round result banner)
        private CanvasGroup _edgeVignetteGroup;
        private float _edgeVignetteAlpha;
        private float _edgeVignetteDecay = 0.65f;

        private GameObject _countdownRoot;
        private CanvasGroup _countdownGroup;
        private Image _countdownShockRing;
        private Image _countdownScanTop;
        private Image _countdownScanBot;
        private Text _countdownNumText;
        private Text _countdownSubText;
        private float _countdownAnimTimer;
        private bool _countdownUrgent;

        private GameObject _roundBannerRoot;
        private CanvasGroup _roundBannerGroup;
        private Image _roundBannerGlow;
        private Image _roundBannerTopBar;
        private Image _roundBannerBotBar;
        private Text _roundBannerTitle;
        private Text _roundBannerSub;
        private float _roundBannerTimer;
        private float _roundBannerDuration = 2.15f;
        private Text _deployTopText;
        private Image _deployDot;
        private Text _speedText;
        private Image _speedBtnBg;
        private Image _speedBtnBorder;
        private Text _muteText;
        private Image _muteBtnBg;
        private Image _muteBtnBorder;
        private Text _readyBtnText;
        private Image _readyBtnBg;
        private Image _readyBtnBorder;
        private Image _readyAccent;
        private GameObject _readyKeycapObj;
        private Image _timerRingFill;
        private Text _timerText;
        private Text _noticeText;

        // Top circular traits
        private Transform _traitBarRoot;
        private readonly List<GameObject> _traitItems = new List<GameObject>();
        private GameObject _tooltipPanel;
        private Text _tooltipTitle;
        private Text _tooltipBody;
        private string _activeTooltipTrait;

        // Above-shop right controls
        private Image _remDot;
        private Text _remainingDeployText;
        private Text _remCountText;
        private Image _freezeBtnBg;
        private Image _freezeBtnBorder;
        private Text _freezeBtnText;
        private Image _refreshBtnBg;
        private Image _refreshBtnBorder;
        private Text _refreshBtnText;
        private Text _refreshCostText;

        // Bottom dock refs
        private RectTransform _bottomDockRect;
        private Text _levelRomanText;
        private Text _xpText;
        private Image _xpBarFill;
        private Text[] _oddsValueTexts;
        private Text _buyXpCostText;
        private Text _buyXpCostBadgeText;
        private GameObject _buyXpCostBadgeObj;
        private GameObject _buyXpKeycapObj;
        private Image _buyXpBg;
        private Image _buyXpBorder;
        private Button _buyXpBtn;
        private Text _goldText;
        private Text _incomePillText;
        private Image[] _interestPips;
        private Text _interestValText;
        private Image _sellZoneBg;
        private Image _sellZoneBorder;
        private Text _sellZoneTitleText;
        private Text _sellZoneText;
        private GameObject _sellZoneRefundBadge;
        private Text _sellZoneRefundText;
        private Button _sellZoneBtn;

        private readonly ShopCardWidgets[] _shopWidgets = new ShopCardWidgets[5];
        private GameObject _endOverlay;
        private Image _endAccentBar;
        private Text _endTitleText;
        private Text _endSubText;

        // Right-side real-time combat leaderboard
        private const int MaxStatRows = 10;
        private RectTransform _statsRootRect;
        private GameObject _statsBody;
        private Text _statsStatusText;
        private Image _statsStatusBg;
        private Text _statsCollapseText;
        private Image _tabDmgBg;
        private Image _tabDmgBorder;
        private Text _tabDmgText;
        private Image _tabTakenBg;
        private Image _tabTakenBorder;
        private Text _tabTakenText;
        private Image _teamFilterBg;
        private Image _teamFilterDot;
        private Text _teamFilterText;
        private GameObject _statsEmptyTextObj;
        private readonly StatRowWidgets[] _statRows = new StatRowWidgets[MaxStatRows];
        private readonly List<CombatStatEntry> _cachedStats = new List<CombatStatEntry>();
        private readonly List<CombatStatEntry> _sortedStats = new List<CombatStatEntry>();
        private readonly Dictionary<string, Texture2D> _avatarCache = new Dictionary<string, Texture2D>();
        private readonly Dictionary<string, TraitStatusEntry> _activeTraitsByName = new Dictionary<string, TraitStatusEntry>();
        private readonly List<string> _traitScratch = new List<string>(4);
        private bool _statsShowTaken;
        private int _statsTeamFilter;
        private bool _statsCollapsed;
        private bool _statsIsLive;
        private int _statsRound = 1;
        private bool _statsShowcase;

        // Unit hover detail tooltip (for both shop cards and 3D board/bench units)
        private RectTransform _canvasRect;
        private RectTransform _unitTooltipRect;
        private GameObject _unitTooltipRoot;
        private Image _utBorder;
        private Image _utAvatarFrame;
        private RawImage _utAvatarImg;
        private Text _utNameText;
        private Text _utStarText;
        private Text _utTeamTagText;
        private Text _utSubText;
        private TraitChipWidget[] _utTraitChips;
        private Text[] _utStatLabels;
        private Text[] _utStatValues;
        private Text _utMechBodyText;
        private int _hoveredShopSlot = -1;
        private readonly UnitHoverInfo _shopHoverInfo = new UnitHoverInfo();

        private class TraitChipWidget
        {
            public GameObject Root;
            public RectTransform Rect;
            public Image Bg;
            public Image Border;
            public Image Dot;
            public Text Label;
        }

        private class StatRowWidgets
        {
            public GameObject Root;
            public Text RankText;
            public Image AvatarFrame;
            public RawImage AvatarImg;
            public Text FallbackChar;
            public Text NameText;
            public Text ValueText;
            public Image BarFill;
        }

        private class ShopCardWidgets
        {
            public GameObject Root;
            public Button Button;
            public Image FrameBg;
            public Image HeaderBg;
            public Image TopLedBar;
            public Image AvatarFrame;
            public Image FooterBg;
            public Image GlowImg;
            public Text RomanCostText;
            public Text GoldCostText;
            public RawImage AvatarImg;
            public TraitChipWidget[] TraitChips;
            public Text NameText;
            public GameObject UpgradeBadge;
            public Text UpgradeBadgeText;
            public GameObject SoldOverlay;
            public UnityUnitDef CurrentUnit;
            public bool CurrentPurchased;
        }

        private static readonly string[] RomanNumerals = { "", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X" };

        private void Awake()
        {
            EnsureBuilt();
        }

        public void EnsureBuilt()
        {
            if (_canvas != null) return;

            EnsureEventSystem();
            EnsureSpritesAndFont();
            BuildCanvasHierarchy();
        }

        private void EnsureEventSystem()
        {
            var es = EventSystem.current;
            if (es == null) es = FindAnyObjectByType<EventSystem>();
            if (es == null)
            {
                var go = new GameObject("EventSystem");
                es = go.AddComponent<EventSystem>();
            }
            var legacy = es.GetComponent<StandaloneInputModule>();
            if (legacy != null) DestroyImmediate(legacy);
            if (es.GetComponent<InputSystemUIInputModule>() == null)
            {
                es.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        private void EnsureSpritesAndFont()
        {
            _uiFont = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "Arial" }, 24);
            if (_uiFont == null) _uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            _whiteSprite = CreateWhiteSquareSprite();
            _circleSprite = CreateDiscSprite(96, false);
            _ringSprite = CreateDiscSprite(96, true);
            _roundSprite = CreateRoundedRectSprite();
            _gradSprite = CreateVerticalGradientSprite(1.0f, 0.60f);
            _fadeDownSprite = CreateAlphaFadeSprite(true);
            _fadeUpSprite = CreateAlphaFadeSprite(false);
            _ringBorderSprite = CreateRoundedBorderSprite();
            _softShadowSprite = CreateSoftShadowSprite();
        }

        private static Sprite CreateWhiteSquareSprite()
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var cols = new Color[16];
            for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
            tex.SetPixels(cols);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
        }

        private static Sprite CreateRoundedRectSprite()
        {
            const int size = 64;
            const float radius = 10f;
            const int border = 12;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f;
                    float py = y + 0.5f;
                    float cx = Mathf.Clamp(px, radius, size - radius);
                    float cy = Mathf.Clamp(py, radius, size - radius);
                    float dx = px - cx;
                    float dy = py - cy;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) - radius;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d)));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        }

        private static Sprite CreateRoundedBorderSprite()
        {
            const int size = 64;
            const float radius = 10f;
            const float t = 1.8f;
            const int border = 12;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            float ri = radius - t;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f;
                    float py = y + 0.5f;
                    float ox = px - Mathf.Clamp(px, radius, size - radius);
                    float oy = py - Mathf.Clamp(py, radius, size - radius);
                    float dOuter = Mathf.Sqrt(ox * ox + oy * oy) - radius;
                    float ix = px - Mathf.Clamp(px, t + ri, size - t - ri);
                    float iy = py - Mathf.Clamp(py, t + ri, size - t - ri);
                    float dInner = Mathf.Sqrt(ix * ix + iy * iy) - ri;
                    float a = Mathf.Clamp01(0.5f - dOuter) * (1f - Mathf.Clamp01(0.5f - dInner));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        }

        private static Sprite CreateSoftShadowSprite()
        {
            const int size = 64;
            const float inset = 22f;
            const float rad = 6f;
            const float blur = 22f;
            const int border = 30;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f;
                    float py = y + 0.5f;
                    float cx = Mathf.Clamp(px, inset + rad, size - inset - rad);
                    float cy = Mathf.Clamp(py, inset + rad, size - inset - rad);
                    float dx = px - cx;
                    float dy = py - cy;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) - rad;
                    float a = d <= 0f ? 1f : Mathf.Pow(Mathf.Clamp01(1f - d / blur), 2f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        }

        private static Sprite CreateVerticalGradientSprite(float top, float bottom)
        {
            const int h = 64;
            var tex = new Texture2D(4, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            for (int y = 0; y < h; y++)
            {
                float v = Mathf.Lerp(bottom, top, y / (h - 1f));
                for (int x = 0; x < 4; x++) tex.SetPixel(x, y, new Color(v, v, v, 1f));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 4, h), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateAlphaFadeSprite(bool opaqueAtTop)
        {
            const int h = 64;
            var tex = new Texture2D(4, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            for (int y = 0; y < h; y++)
            {
                float t = y / (h - 1f);
                float a = opaqueAtTop ? t : 1f - t;
                a = a * a;
                for (int x = 0; x < 4; x++) tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 4, h), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateDiscSprite(int size, bool ringOnly)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha;
                    if (ringOnly)
                    {
                        float outer = Mathf.Clamp01((1.0f - r) * 14f);
                        float inner = Mathf.Clamp01((r - 0.78f) * 14f);
                        alpha = outer * inner;
                    }
                    else
                    {
                        alpha = Mathf.Clamp01((0.96f - r) * 14f);
                    }
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private void BuildCanvasHierarchy()
        {
            var canvasObj = new GameObject("StrongholdHudCanvas");
            canvasObj.transform.SetParent(transform, false);
            canvasObj.AddComponent<RectTransform>();
            _canvas = canvasObj.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 50;

            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            canvasObj.AddComponent<GraphicRaycaster>();

            var safeRoot = new GameObject("Safe16x9Root");
            safeRoot.transform.SetParent(canvasObj.transform, false);
            StretchFull(safeRoot);
            var arf = safeRoot.AddComponent<AspectRatioFitter>();
            arf.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            arf.aspectRatio = 16f / 9f;
            safeRoot.AddComponent<RectMask2D>();
            _canvasRect = safeRoot.GetComponent<RectTransform>();

            _gameplayHudRoot = new GameObject("GameplayHudRoot");
            _gameplayHudRoot.transform.SetParent(safeRoot.transform, false);
            StretchFull(_gameplayHudRoot);
            _gameplayHudGroup = _gameplayHudRoot.AddComponent<CanvasGroup>();
            _gameplayHudGroup.alpha = 1f;
            _gameplayHudGroup.blocksRaycasts = true;
            _gameplayHudGroup.interactable = true;

            BuildEdgeFades(_gameplayHudRoot.transform);
            BuildTopStatusBar(_gameplayHudRoot.transform);
            BuildTopTraitBar(_gameplayHudRoot.transform);
            BuildCombatStatsPanel(_gameplayHudRoot.transform);
            BuildPvAOpponentHud(_gameplayHudRoot.transform);
            BuildAvAGameplayHud(_gameplayHudRoot.transform);
            BuildLobby8UI(_gameplayHudRoot.transform);
            BuildTooltipPopup(_gameplayHudRoot.transform);
            BuildNoticeToast(_gameplayHudRoot.transform);
            BuildBottomShopDock(_gameplayHudRoot.transform);
            BuildAboveShopControls(_gameplayHudRoot.transform);
            BuildUnitDetailTooltip(_gameplayHudRoot.transform);
            BuildFeedbackOverlays(_gameplayHudRoot.transform);
            BuildEndGameOverlay(_gameplayHudRoot.transform);

            BuildTitleScreenOverlay(safeRoot.transform);

            AddTextShadow(_levelRomanText);
            AddTextShadow(_goldText);
            AddTextShadow(_roundText);
        }

        private void BuildEdgeFades(Transform root)
        {
            var fadesRoot = new GameObject("EdgeFadesRoot");
            fadesRoot.transform.SetParent(root, false);
            StretchFull(fadesRoot);
            _edgeFadesGroup = fadesRoot.AddComponent<CanvasGroup>();
            _edgeFadesGroup.alpha = 1f;
            _edgeFadesGroup.blocksRaycasts = false;
            _edgeFadesGroup.interactable = false;

            var topFade = CreateFlatPanel(fadesRoot.transform, "TopFade", new Color(0.01f, 0.02f, 0.04f, 0.62f));
            var tImg = topFade.GetComponent<Image>();
            tImg.sprite = _fadeDownSprite;
            tImg.raycastTarget = false;
            SetAnchoredRect(topFade, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 170f));

            var dockFade = CreateFlatPanel(fadesRoot.transform, "DockFade", new Color(0f, 0f, 0f, 0.42f));
            var dImg = dockFade.GetComponent<Image>();
            dImg.sprite = _fadeUpSprite;
            dImg.raycastTarget = false;
            SetAnchoredRect(dockFade, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 224f), new Vector2(0f, 52f));
        }

        private void BuildNoticeToast(Transform root)
        {
            _noticeToast = CreatePanel(root, "NoticeToast", new Color(0.030f, 0.046f, 0.078f, 0.74f), 9f);
            SetAnchoredRect(_noticeToast, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -154f), new Vector2(740f, 36f));
            _noticeToastRect = _noticeToast.GetComponent<RectTransform>();
            _noticeToastRestPos = _noticeToastRect.anchoredPosition;
            _noticeToastGroup = _noticeToast.AddComponent<CanvasGroup>();
            _noticeToastGroup.alpha = 1f;
            _noticeToastGroup.blocksRaycasts = false;
            _noticeToastGroup.interactable = false;
            AddGlassBorder(_noticeToast, new Color(0.28f, 0.78f, 0.98f, 0.44f), 9f);
            _noticeToast.GetComponent<Image>().raycastTarget = false;

            var accentL = CreatePanel(_noticeToast.transform, "AccentL", new Color(0.24f, 0.82f, 1.00f, 0.95f), 2f);
            SetAnchoredRect(accentL, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(3f, 16f));
            accentL.GetComponent<Image>().raycastTarget = false;

            var accentR = CreatePanel(_noticeToast.transform, "AccentR", new Color(0.24f, 0.82f, 1.00f, 0.95f), 2f);
            SetAnchoredRect(accentR, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-10f, 0f), new Vector2(3f, 16f));
            accentR.GetComponent<Image>().raycastTarget = false;

            _noticeText = CreateText(_noticeToast.transform, "NoticeText", "", 16, new Color(0.92f, 0.96f, 1f), TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(_noticeText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-48f, 0f));
            _noticeText.verticalOverflow = VerticalWrapMode.Overflow;
            AddTextShadow(_noticeText);

            _noticeToast.SetActive(false);
        }

        private void ApplyToastVisibility()
        {
            if (_noticeToast == null) return;
            bool tip = _tooltipPanel != null && _tooltipPanel.activeSelf;
            _noticeToast.SetActive(_hasNotice && !tip);
        }

        private void BuildTopStatusBar(Transform root)
        {
            var bar = CreateFlatPanel(root, "TopStatusBar", new Color(0.032f, 0.048f, 0.080f, 0.90f));
            bar.GetComponent<Image>().sprite = _gradSprite;
            var rt = bar.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, 58f);
            _topBarRect = rt;
            _topBarRestPos = rt.anchoredPosition;

            // Split dual-tone arena LED bottom hairline (Left Ice-Cyan + Right Champagne-Amber mirroring the 3D court edge!)
            var borderL = CreateFlatPanel(bar.transform, "BottomLineL", new Color(0.22f, 0.80f, 0.98f, 0.82f));
            borderL.GetComponent<Image>().raycastTarget = false;
            var brtL = borderL.GetComponent<RectTransform>();
            brtL.anchorMin = new Vector2(0f, 0f);
            brtL.anchorMax = new Vector2(0.5f, 0f);
            brtL.pivot = new Vector2(0.5f, 0f);
            brtL.offsetMin = Vector2.zero;
            brtL.offsetMax = new Vector2(0f, 2f);

            var borderR = CreateFlatPanel(bar.transform, "BottomLineR", new Color(0.90f, 0.66f, 0.24f, 0.82f));
            borderR.GetComponent<Image>().raycastTarget = false;
            var brtR = borderR.GetComponent<RectTransform>();
            brtR.anchorMin = new Vector2(0.5f, 0f);
            brtR.anchorMax = new Vector2(1f, 0f);
            brtR.pivot = new Vector2(0.5f, 0f);
            brtR.offsetMin = Vector2.zero;
            brtR.offsetMax = new Vector2(0f, 2f);

            var topHl = CreateFlatPanel(bar.transform, "TopHighlight", new Color(0.66f, 0.84f, 1f, 0.14f));
            topHl.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(topHl, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 1f));

            // Left cluster: Return to Title [ESC] + Mode Badge + Audio Mute [M]
            var quitBtn = CreateTacticalButton(
                bar.transform, "QuitBtn",
                new Color(0.10f, 0.14f, 0.22f, 0.94f),
                new Color(0.56f, 0.74f, 0.92f, 0.52f),
                new Color(0.42f, 0.84f, 1.00f, 1f),
                8f, out _, out _, out _);
            SetAnchoredRect(quitBtn.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(118f, 38f));
            var quitLbl = CreateText(quitBtn.transform, "Label", "主界面", 15, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(quitLbl.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(58f, 30f));
            var escCap = CreateKeycapBadge(quitBtn.transform, "ESC", 36f, false);
            SetAnchoredRect(escCap, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-8f, 0f), new Vector2(36f, 22f));
            quitBtn.onClick.AddListener(() => OnReturnToTitle?.Invoke());

            var modePill = CreatePanel(bar.transform, "ModeBadge", new Color(0.025f, 0.042f, 0.072f, 0.82f), 8f);
            _modePillObj = modePill;
            modePill.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(modePill, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(142f, 0f), new Vector2(154f, 34f));
            AddGlassBorder(modePill, new Color(0.56f, 0.74f, 0.92f, 0.28f), 8f);
            var modeAcc = CreatePanel(modePill.transform, "Accent", new Color(0.24f, 0.82f, 1.00f, 1f), 2f);
            modeAcc.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(modeAcc, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(7f, 0f), new Vector2(3f, 16f));
            _modeAccImg = modeAcc.GetComponent<Image>();
            _modeTagText = CreateText(modePill.transform, "ModeTag", "标准 · 困难", 15, new Color(0.18f, 0.90f, 0.68f), TextAnchor.MiddleCenter, FontStyle.Bold);
            _modeTagText.resizeTextForBestFit = true;
            _modeTagText.resizeTextMinSize = 12;
            _modeTagText.resizeTextMaxSize = 15;
            SetAnchoredRect(_modeTagText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(5f, 0f), new Vector2(-18f, 0f));

            var muteBtn = CreateTacticalButton(
                bar.transform, "MuteBtn",
                new Color(0.06f, 0.16f, 0.22f, 0.94f),
                new Color(0.32f, 0.80f, 0.86f, 0.56f),
                new Color(0.32f, 0.92f, 0.88f, 1f),
                8f, out _muteBtnBg, out _muteBtnBorder, out _);
            SetAnchoredRect(muteBtn.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(306f, 0f), new Vector2(98f, 36f));
            _muteBtnRect = muteBtn.GetComponent<RectTransform>();
            _muteText = CreateText(muteBtn.transform, "Label", "音效开", 14, new Color(0.86f, 0.96f, 0.98f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(_muteText.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(54f, 28f));
            var mCap = CreateKeycapBadge(muteBtn.transform, "M", 24f, false);
            SetAnchoredRect(mCap, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-8f, 0f), new Vector2(24f, 22f));
            muteBtn.onClick.AddListener(() => OnToggleMute?.Invoke());

            // Center Unified Tactical Telemetry Deck
            var deck = CreatePanel(bar.transform, "CenterTelemetryDeck", new Color(0.025f, 0.040f, 0.070f, 0.84f), 9f);
            deck.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(deck, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(18f, 0f), new Vector2(776f, 42f));
            AddGlassBorder(deck, new Color(0.58f, 0.76f, 0.94f, 0.22f), 9f);
            var deckSpec = CreateFlatPanel(deck.transform, "DeckTopAccent", new Color(0.24f, 0.82f, 1.00f, 0.36f));
            deckSpec.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(deckSpec, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(-32f, 1.5f));

            // Dividers between the 5 modules
            float[] divXs = { 150f, 298f, 474f, 632f };
            for (int d = 0; d < divXs.Length; d++)
            {
                var div = CreateFlatPanel(deck.transform, $"Div_{d}", new Color(1f, 1f, 1f, 0.14f));
                div.GetComponent<Image>().raycastTarget = false;
                SetAnchoredRect(div, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(divXs[d], 0f), new Vector2(1f, 24f));
            }

            // Module 1: Round (x = 8..146)
            var roundLbl = CreateText(deck.transform, "RoundLabel", "回合", 13, new Color(0.68f, 0.78f, 0.90f), TextAnchor.MiddleLeft, FontStyle.Normal);
            SetAnchoredRect(roundLbl.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(36f, 30f));
            _roundText = CreateText(deck.transform, "RoundText", "1-1", 21, Color.white, TextAnchor.MiddleRight, FontStyle.Bold);
            SetAnchoredRect(_roundText.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(48f, 0f), new Vector2(92f, 32f));

            // Module 2: Phase pill (x = 156..292)
            var phasePill = CreatePanel(deck.transform, "PhasePill", new Color(0.11f, 0.36f, 0.45f, 0.84f), 9f);
            phasePill.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(phasePill, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(160f, 0f), new Vector2(128f, 30f));
            _phaseBorder = AddGlassBorder(phasePill, new Color(0.45f, 0.88f, 1f, 0.65f), 9f);
            _phasePillBg = phasePill.GetComponent<Image>();

            var pDotObj = new GameObject("PhaseDot");
            pDotObj.transform.SetParent(phasePill.transform, false);
            SetAnchoredRect(pDotObj, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(9f, 9f));
            _phaseDot = pDotObj.AddComponent<Image>();
            _phaseDot.sprite = _circleSprite;
            _phaseDot.color = new Color(0.42f, 0.94f, 1f, 1f);
            _phaseDot.raycastTarget = false;

            _phaseText = CreateText(phasePill.transform, "PhaseText", "备战部署", 15, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(_phaseText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(8f, 0f), new Vector2(-22f, 0f));

            // Module 3: Target HP with mini fill bar (x = 304..468)
            var hpDotObj = new GameObject("HpDot");
            _topHpDotObj = hpDotObj;
            hpDotObj.transform.SetParent(deck.transform, false);
            SetAnchoredRect(hpDotObj, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(314f, 5f), new Vector2(8f, 8f));
            var hpDotImg = hpDotObj.AddComponent<Image>();
            hpDotImg.sprite = _circleSprite;
            hpDotImg.color = new Color(0.38f, 0.94f, 0.60f, 1f);
            hpDotImg.raycastTarget = false;

            var hpLbl = CreateText(deck.transform, "HpLabel", "目标生命", 13, new Color(0.72f, 0.82f, 0.92f), TextAnchor.MiddleLeft, FontStyle.Normal);
            _topHpLabelObj = hpLbl.gameObject;
            SetAnchoredRect(hpLbl.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(328f, 5f), new Vector2(68f, 22f));

            _hpText = CreateText(deck.transform, "HpText", "100", 19, new Color(0.45f, 0.96f, 0.62f), TextAnchor.MiddleRight, FontStyle.Bold);
            SetAnchoredRect(_hpText.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(400f, 5f), new Vector2(58f, 24f));

            var hpTrack = CreatePanel(deck.transform, "HpTrack", new Color(0.02f, 0.04f, 0.07f, 0.85f), 2f);
            _topHpTrackObj = hpTrack;
            hpTrack.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(hpTrack, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(314f, 6f), new Vector2(144f, 4f));
            var hpGhostObj = new GameObject("HpGhostFill");
            hpGhostObj.transform.SetParent(hpTrack.transform, false);
            var hgrt = hpGhostObj.AddComponent<RectTransform>();
            hgrt.anchorMin = Vector2.zero;
            hgrt.anchorMax = Vector2.one;
            hgrt.offsetMin = Vector2.zero;
            hgrt.offsetMax = Vector2.zero;
            _hpBarGhostFill = hpGhostObj.AddComponent<Image>();
            _hpBarGhostFill.sprite = _roundSprite;
            _hpBarGhostFill.type = Image.Type.Sliced;
            _hpBarGhostFill.pixelsPerUnitMultiplier = 8f;
            _hpBarGhostFill.color = new Color(1.0f, 0.42f, 0.46f, 0.90f);
            _hpBarGhostFill.raycastTarget = false;

            var hpFillObj = new GameObject("HpFill");
            hpFillObj.transform.SetParent(hpTrack.transform, false);
            var hfrt = hpFillObj.AddComponent<RectTransform>();
            hfrt.anchorMin = Vector2.zero;
            hfrt.anchorMax = Vector2.one;
            hfrt.offsetMin = Vector2.zero;
            hfrt.offsetMax = Vector2.zero;
            _hpBarFill = hpFillObj.AddComponent<Image>();
            _hpBarFill.sprite = _roundSprite;
            _hpBarFill.type = Image.Type.Sliced;
            _hpBarFill.pixelsPerUnitMultiplier = 8f;
            _hpBarFill.color = new Color(0.36f, 0.92f, 0.58f, 1f);
            _hpBarFill.raycastTarget = false;

            // Module 4: Deploy pop (x = 480..626)
            var depDotObj = new GameObject("DeployDot");
            _topDeployDotObj = depDotObj;
            depDotObj.transform.SetParent(deck.transform, false);
            SetAnchoredRect(depDotObj, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(490f, 0f), new Vector2(8f, 8f));
            _deployDot = depDotObj.AddComponent<Image>();
            _deployDot.sprite = _circleSprite;
            _deployDot.color = new Color(0.38f, 0.86f, 1f, 1f);
            _deployDot.raycastTarget = false;

            var depLbl = CreateText(deck.transform, "DeployLabel", "上阵", 13, new Color(0.72f, 0.82f, 0.92f), TextAnchor.MiddleLeft, FontStyle.Normal);
            _topDeployLabelObj = depLbl.gameObject;
            SetAnchoredRect(depLbl.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(504f, 0f), new Vector2(42f, 26f));

            _deployTopText = CreateText(deck.transform, "DeployTopText", "1 / 1", 19, new Color(0.42f, 0.88f, 1f), TextAnchor.MiddleRight, FontStyle.Bold);
            _topDeployTextObj = _deployTopText.gameObject;
            SetAnchoredRect(_deployTopText.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(546f, 0f), new Vector2(72f, 28f));

            _topAvASpectatorText = CreateText(deck.transform, "AvASpectatorText", "1v1 竞猜模式", 15, new Color(0.98f, 0.84f, 0.42f), TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(_topAvASpectatorText.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(314f, 0f), new Vector2(312f, 28f));
            _topAvASpectatorText.gameObject.SetActive(false);

            // Module 5: Speed Toggle (x = 640..766)
            var spdBtn = CreateTacticalButton(
                deck.transform, "SpeedBtn",
                new Color(0.14f, 0.20f, 0.28f, 0.95f),
                new Color(0.65f, 0.78f, 0.92f, 0.48f),
                new Color(0.95f, 0.80f, 0.30f, 1f),
                8f, out _speedBtnBg, out _speedBtnBorder, out _);
            SetAnchoredRect(spdBtn.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(642f, 0f), new Vector2(124f, 30f));
            _speedText = CreateText(spdBtn.transform, "Label", "▶ 1× 速", 15, new Color(0.96f, 0.86f, 0.38f), TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(_speedText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(3f, 0f), new Vector2(-12f, 0f));
            spdBtn.onClick.AddListener(() => OnToggleSpeed?.Invoke());

            // Right cluster: Ready CTA [C] + Circular Countdown Clock
            var readyBtn = CreateTacticalButton(
                bar.transform, "ReadyBtn",
                new Color(0.06f, 0.38f, 0.34f, 0.96f),
                new Color(0.28f, 0.88f, 0.76f, 0.72f),
                new Color(0.32f, 0.96f, 0.82f, 1f),
                9f, out _readyBtnBg, out _readyBtnBorder, out _readyAccent);
            SetAnchoredRect(readyBtn.gameObject, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-76f, 0f), new Vector2(172f, 40f));
            _readyBtnText = CreateText(readyBtn.transform, "Label", "开始战斗", 17, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(_readyBtnText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-10f, 0f), new Vector2(-36f, 0f));
            _readyKeycapObj = CreateKeycapBadge(readyBtn.transform, "C", 24f, false);
            SetAnchoredRect(_readyKeycapObj, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-10f, 0f), new Vector2(24f, 22f));
            readyBtn.onClick.AddListener(() => OnToggleReady?.Invoke());

            var timerPulseObj = new GameObject("TimerPulseRing");
            timerPulseObj.transform.SetParent(bar.transform, false);
            SetAnchoredRect(timerPulseObj, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-40f, 0f), new Vector2(54f, 54f));
            _timerPulseRing = timerPulseObj.AddComponent<Image>();
            _timerPulseRing.sprite = _ringSprite;
            _timerPulseRing.color = new Color(0.98f, 0.28f, 0.34f, 0f);
            _timerPulseRing.raycastTarget = false;

            var timerRoot = new GameObject("TimerRing");
            timerRoot.transform.SetParent(bar.transform, false);
            SetAnchoredRect(timerRoot, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-40f, 0f), new Vector2(48f, 48f));
            _timerRootRect = timerRoot.GetComponent<RectTransform>();

            var timerBg = timerRoot.AddComponent<Image>();
            timerBg.sprite = _circleSprite;
            timerBg.color = new Color(0.025f, 0.042f, 0.072f, 0.96f);

            var bezel = new GameObject("Bezel");
            bezel.transform.SetParent(timerRoot.transform, false);
            StretchFull(bezel);
            var bezelImg = bezel.AddComponent<Image>();
            bezelImg.sprite = _ringSprite;
            bezelImg.color = new Color(0.58f, 0.76f, 0.94f, 0.24f);
            bezelImg.raycastTarget = false;

            var ringFillObj = new GameObject("Fill");
            ringFillObj.transform.SetParent(timerRoot.transform, false);
            StretchFull(ringFillObj);
            _timerRingFill = ringFillObj.AddComponent<Image>();
            _timerRingFill.sprite = _ringSprite;
            _timerRingFill.type = Image.Type.Filled;
            _timerRingFill.fillMethod = Image.FillMethod.Radial360;
            _timerRingFill.fillOrigin = (int)Image.Origin360.Top;
            _timerRingFill.color = new Color(0.24f, 0.82f, 1.00f, 1f);
            _timerRingFill.raycastTarget = false;

            _timerText = CreateText(timerRoot.transform, "TimerText", "60", 17, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(_timerText.gameObject);
            AddTextShadow(_timerText);
        }

        private void BuildTopTraitBar(Transform root)
        {
            var bar = new GameObject("TopTraitBar");
            bar.transform.SetParent(root, false);
            var rt = bar.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -58f);
            rt.sizeDelta = new Vector2(1240f, 92f);
            _traitBarRect = rt;
            _traitBarRestPos = rt.anchoredPosition;

            var layout = bar.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.spacing = 12f;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            _traitBarRoot = bar.transform;
        }

        private void BuildTooltipPopup(Transform root)
        {
            _tooltipPanel = CreatePanel(root, "TraitTooltip", new Color(0.030f, 0.048f, 0.080f, 0.95f), 10f);
            SetAnchoredRect(_tooltipPanel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -172f), new Vector2(520f, 160f));

            AddGlassBorder(_tooltipPanel, new Color(0.26f, 0.80f, 0.98f, 0.66f), 10f);
            var ttAcc = CreateFlatPanel(_tooltipPanel.transform, "TopAccent", new Color(0.24f, 0.82f, 1.00f, 0.85f));
            ttAcc.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(ttAcc, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(-28f, 2f));

            _tooltipTitle = CreateText(_tooltipPanel.transform, "Title", "", 19, new Color(0.94f, 0.78f, 0.36f), TextAnchor.UpperLeft, FontStyle.Bold);
            SetAnchoredRect(_tooltipTitle.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(-28f, 28f));

            _tooltipBody = CreateText(_tooltipPanel.transform, "Body", "", 15, new Color(0.91f, 0.95f, 0.99f), TextAnchor.UpperLeft, FontStyle.Normal);
            SetAnchoredRect(_tooltipBody.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -16f), new Vector2(-28f, -44f));

            _tooltipPanel.SetActive(false);
        }

        private void BuildAboveShopControls(Transform root)
        {
            var holder = CreatePanel(root, "AboveShopRightControls", new Color(0.032f, 0.050f, 0.082f, 0.84f), 10f);
            SetAnchoredRect(holder, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-16f, 232f), new Vector2(368f, 88f));
            _aboveShopRect = holder.GetComponent<RectTransform>();
            _aboveShopRestPos = _aboveShopRect.anchoredPosition;
            _aboveShopShadowRect = AddSoftShadowSibling(holder, new Color(0f, 0f, 0f, 0.42f), -4f);
            _aboveShopShadowRestPos = _aboveShopShadowRect.anchoredPosition;
            AddGlassBorder(holder, new Color(0.58f, 0.76f, 0.94f, 0.22f), 10f);

            var topHl = CreateFlatPanel(holder.transform, "TopHighlight", new Color(0.24f, 0.82f, 1.00f, 0.42f));
            topHl.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(topHl, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(-24f, 1.5f));

            // Top telemetry strip: remaining deploy slots
            var remBg = CreatePanel(holder.transform, "RemainingStrip", new Color(0.02f, 0.04f, 0.08f, 0.52f), 7f);
            remBg.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(remBg, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(348f, 24f));
            AddGlassBorder(remBg, new Color(1f, 1f, 1f, 0.10f), 7f);

            var remDotObj = new GameObject("RemDot");
            remDotObj.transform.SetParent(remBg.transform, false);
            SetAnchoredRect(remDotObj, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(7f, 7f));
            _remDot = remDotObj.AddComponent<Image>();
            _remDot.sprite = _circleSprite;
            _remDot.color = new Color(0.52f, 0.62f, 0.74f, 0.85f);
            _remDot.raycastTarget = false;

            _remainingDeployText = CreateText(remBg.transform, "RemainingLabel", "剩余可部署席位", 13, new Color(0.78f, 0.86f, 0.94f), TextAnchor.MiddleLeft, FontStyle.Normal);
            SetAnchoredRect(_remainingDeployText.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(180f, 22f));

            _remCountText = CreateText(remBg.transform, "RemainingCount", "0", 15, new Color(0.88f, 0.92f, 0.98f), TextAnchor.MiddleRight, FontStyle.Bold);
            SetAnchoredRect(_remCountText.gameObject, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-12f, 0f), new Vector2(60f, 22f));

            // Freeze button [S]
            var freezeBtn = CreateTacticalButton(
                holder.transform, "FreezeBtn",
                new Color(0.06f, 0.22f, 0.34f, 0.95f),
                new Color(0.28f, 0.78f, 0.98f, 0.58f),
                new Color(0.24f, 0.84f, 1.00f, 1f),
                8f, out _freezeBtnBg, out _freezeBtnBorder, out _);
            SetAnchoredRect(freezeBtn.gameObject, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(10f, 9f), new Vector2(160f, 42f));
            _freezeBtnText = CreateText(freezeBtn.transform, "Label", "❄ 冻结", 16, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(_freezeBtnText.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(104f, 30f));
            var sCap = CreateKeycapBadge(freezeBtn.transform, "S", 24f, false);
            SetAnchoredRect(sCap, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-10f, 0f), new Vector2(24f, 22f));
            freezeBtn.onClick.AddListener(() => OnToggleFreeze?.Invoke());

            // Refresh button [D]
            var refreshBtn = CreateTacticalButton(
                holder.transform, "RefreshBtn",
                new Color(0.78f, 0.60f, 0.20f, 0.96f),
                new Color(0.96f, 0.84f, 0.46f, 0.82f),
                new Color(1.00f, 0.92f, 0.62f, 1f),
                8f, out _refreshBtnBg, out _refreshBtnBorder, out _);
            SetAnchoredRect(refreshBtn.gameObject, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-10f, 9f), new Vector2(180f, 42f));
            _refreshBtnText = CreateText(refreshBtn.transform, "Label", "↻ 刷新", 16, new Color(0.08f, 0.09f, 0.12f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(_refreshBtnText.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(72f, 30f));

            var rCostPill = CreatePanel(refreshBtn.transform, "CostPill", new Color(0.10f, 0.08f, 0.04f, 0.82f), 6f);
            rCostPill.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(rCostPill, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-40f, 0f), new Vector2(46f, 22f));
            _refreshCostText = CreateText(rCostPill.transform, "Cost", "2金", 13, new Color(1f, 0.86f, 0.34f), TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(_refreshCostText.gameObject);

            var dCap = CreateKeycapBadge(refreshBtn.transform, "D", 24f, true);
            SetAnchoredRect(dCap, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-10f, 0f), new Vector2(24f, 22f));
            refreshBtn.onClick.AddListener(() => OnRefreshShop?.Invoke());
        }

        private void BuildBottomShopDock(Transform root)
        {
            var dock = CreateFlatPanel(root, "BottomShopDock", new Color(0.030f, 0.045f, 0.076f, 0.86f));
            dock.GetComponent<Image>().sprite = _gradSprite;
            _bottomDockRect = dock.GetComponent<RectTransform>();
            _bottomDockRect.anchorMin = new Vector2(0f, 0f);
            _bottomDockRect.anchorMax = new Vector2(1f, 0f);
            _bottomDockRect.pivot = new Vector2(0.5f, 0f);
            _bottomDockRect.anchoredPosition = Vector2.zero;
            _bottomDockRect.sizeDelta = new Vector2(0f, 224f);
            _bottomDockRestPos = _bottomDockRect.anchoredPosition;

            // Split dual-tone arena LED top rail mirroring the 3D BenchSeparator directly above
            var topLineL = CreateFlatPanel(dock.transform, "DockTopBorderL", new Color(0.22f, 0.80f, 0.98f, 0.90f));
            topLineL.GetComponent<Image>().raycastTarget = false;
            var tlrt = topLineL.GetComponent<RectTransform>();
            tlrt.anchorMin = new Vector2(0f, 1f);
            tlrt.anchorMax = new Vector2(0.5f, 1f);
            tlrt.pivot = new Vector2(0.5f, 1f);
            tlrt.offsetMin = new Vector2(0f, -2.5f);
            tlrt.offsetMax = Vector2.zero;

            var topLineR = CreateFlatPanel(dock.transform, "DockTopBorderR", new Color(0.90f, 0.66f, 0.24f, 0.90f));
            topLineR.GetComponent<Image>().raycastTarget = false;
            var trrt = topLineR.GetComponent<RectTransform>();
            trrt.anchorMin = new Vector2(0.5f, 1f);
            trrt.anchorMax = new Vector2(1f, 1f);
            trrt.pivot = new Vector2(0.5f, 1f);
            trrt.offsetMin = new Vector2(0f, -2.5f);
            trrt.offsetMax = Vector2.zero;

            var dockHl = CreateFlatPanel(dock.transform, "DockHighlight", new Color(0.66f, 0.84f, 1f, 0.12f));
            dockHl.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(dockHl, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -3f), new Vector2(0f, 1f));

            // 1. Left Level / XP / Color-Coded Odds Panel
            var leftPanel = CreatePanel(dock.transform, "LevelPanel", new Color(0.040f, 0.062f, 0.098f, 0.82f), 10f);
            AddGlassBorder(leftPanel, new Color(0.58f, 0.76f, 0.94f, 0.22f), 10f);
            var leftAcc = CreateFlatPanel(leftPanel.transform, "TopAccent", new Color(0.24f, 0.82f, 1.00f, 0.56f));
            leftAcc.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(leftAcc, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(-28f, 2f));
            SetAnchoredRect(leftPanel, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(215f, 204f));
            AddSoftShadowSibling(leftPanel, new Color(0f, 0f, 0f, 0.42f), -6f);

            var lvlTick = CreatePanel(leftPanel.transform, "LvlTick", new Color(0.24f, 0.82f, 1.00f, 1f), 2f);
            lvlTick.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(lvlTick, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -12f), new Vector2(4f, 14f));

            var lvlTitle = CreateText(leftPanel.transform, "LvlTitle", "LEVEL", 13, new Color(0.68f, 0.80f, 0.94f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(lvlTitle.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -9f), new Vector2(76f, 20f));

            var lvlSub = CreateText(leftPanel.transform, "LvlSub", "等级", 12, new Color(0.55f, 0.66f, 0.80f), TextAnchor.MiddleRight, FontStyle.Normal);
            SetAnchoredRect(lvlSub.gameObject, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-14f, -9f), new Vector2(48f, 20f));

            var lvlHalo = new GameObject("LvlHalo");
            lvlHalo.transform.SetParent(leftPanel.transform, false);
            SetAnchoredRect(lvlHalo, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(62f, 62f));
            var lvlHaloImg = lvlHalo.AddComponent<Image>();
            lvlHaloImg.sprite = _ringSprite;
            lvlHaloImg.color = new Color(0.24f, 0.82f, 1.00f, 0.52f);
            lvlHaloImg.raycastTarget = false;

            _levelRomanText = CreateText(leftPanel.transform, "LvlRoman", "I", 44, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(_levelRomanText.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -25f), new Vector2(120f, 54f));

            _xpText = CreateText(leftPanel.transform, "XpText", "XP 0 / 2", 14, new Color(0.52f, 0.88f, 1f), TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(_xpText.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -79f), new Vector2(190f, 20f));

            var xpBg = CreatePanel(leftPanel.transform, "XpBarBg", new Color(0.02f, 0.04f, 0.08f, 0.92f), 5f);
            xpBg.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(xpBg, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -102f), new Vector2(186f, 10f));
            var xpFillObj = new GameObject("XpFill");
            xpFillObj.transform.SetParent(xpBg.transform, false);
            var xfrt = xpFillObj.AddComponent<RectTransform>();
            xfrt.anchorMin = Vector2.zero;
            xfrt.anchorMax = new Vector2(0.4f, 1f);
            xfrt.offsetMin = Vector2.zero;
            xfrt.offsetMax = Vector2.zero;
            _xpBarFill = xpFillObj.AddComponent<Image>();
            _xpBarFill.sprite = _roundSprite;
            _xpBarFill.type = Image.Type.Sliced;
            _xpBarFill.pixelsPerUnitMultiplier = 16f / 5f;
            _xpBarFill.color = new Color(0.24f, 0.80f, 0.98f, 1f);
            _xpBarFill.raycastTarget = false;

            var xpHl = CreateFlatPanel(xpBg.transform, "XpTopSheen", new Color(1f, 1f, 1f, 0.22f));
            xpHl.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(xpHl, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -1f), new Vector2(-8f, 1f));

            // 5 Color-coded cost odds micro-columns (1..5费)
            _oddsValueTexts = new Text[5];
            for (int c = 0; c < 5; c++)
            {
                Color cc = GetCostColor(c + 1);
                var chip = CreatePanel(leftPanel.transform, $"OddsChip_{c + 1}", new Color(0.03f, 0.05f, 0.09f, 0.72f), 5f);
                chip.GetComponent<Image>().raycastTarget = false;
                SetAnchoredRect(chip, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-76f + c * 38f, -118f), new Vector2(35f, 26f));

                var topBar = CreateFlatPanel(chip.transform, "TopAccent", cc);
                topBar.GetComponent<Image>().raycastTarget = false;
                SetAnchoredRect(topBar, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(-4f, 3f));

                var pctTxt = CreateText(chip.transform, "Pct", "0%", 11, new Color(0.90f, 0.94f, 1f), TextAnchor.MiddleCenter, FontStyle.Bold);
                SetAnchoredRect(pctTxt.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -2f), Vector2.zero);
                pctTxt.horizontalOverflow = HorizontalWrapMode.Overflow;
                _oddsValueTexts[c] = pctTxt;
            }

            // Tactical Upgrade button [G]
            _buyXpBtn = CreateTacticalButton(
                leftPanel.transform, "BuyXpBtn",
                new Color(0.10f, 0.34f, 0.48f, 0.96f),
                new Color(0.38f, 0.84f, 1.00f, 0.72f),
                new Color(0.42f, 0.92f, 1.00f, 1f),
                9f, out _buyXpBg, out _buyXpBorder, out _);
            SetAnchoredRect(_buyXpBtn.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(188f, 44f));

            _buyXpCostText = CreateText(_buyXpBtn.transform, "Label", "▲ 升级", 16, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(_buyXpCostText.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(82f, 30f));

            _buyXpCostBadgeObj = CreatePanel(_buyXpBtn.transform, "CostPill", new Color(0.05f, 0.10f, 0.16f, 0.88f), 6f);
            _buyXpCostBadgeObj.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(_buyXpCostBadgeObj, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-38f, 0f), new Vector2(46f, 22f));
            _buyXpCostBadgeText = CreateText(_buyXpCostBadgeObj.transform, "Cost", "4金", 13, new Color(0.99f, 0.82f, 0.24f), TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(_buyXpCostBadgeText.gameObject);

            _buyXpKeycapObj = CreateKeycapBadge(_buyXpBtn.transform, "G", 24f, false);
            SetAnchoredRect(_buyXpKeycapObj, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-9f, 0f), new Vector2(24f, 22f));
            _buyXpBtn.onClick.AddListener(() => OnBuyXp?.Invoke());

            // Recessed tray that the shop cards sit in (adds a depth layer)
            var tray = CreatePanel(dock.transform, "CardTray", new Color(0.015f, 0.025f, 0.048f, 0.56f), 11f);
            SetAnchoredRect(tray, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-10f, 0f), new Vector2(1348f, 216f));
            tray.GetComponent<Image>().raycastTarget = false;
            AddGlassBorder(tray, new Color(0.56f, 0.74f, 0.92f, 0.14f), 11f);

            // 2. Center 5 Shop Cards (footprint untouched)
            var cardsRow = new GameObject("ShopCardsRow");
            cardsRow.transform.SetParent(dock.transform, false);
            var rowRt = cardsRow.AddComponent<RectTransform>();
            rowRt.anchorMin = new Vector2(0.5f, 0.5f);
            rowRt.anchorMax = new Vector2(0.5f, 0.5f);
            rowRt.pivot = new Vector2(0.5f, 0.5f);
            rowRt.anchoredPosition = new Vector2(-10f, 0f);
            rowRt.sizeDelta = new Vector2(1320f, 206f);

            var hlg = cardsRow.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.spacing = 12f;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            for (int i = 0; i < 5; i++)
            {
                _shopWidgets[i] = CreateShopCardWidget(cardsRow.transform, i);
            }

            // 3. Right Economy / Interest Pips / Dynamic Sell Tactical Pad
            var rightPanel = CreatePanel(dock.transform, "GoldSellPanel", new Color(0.040f, 0.062f, 0.098f, 0.82f), 10f);
            AddGlassBorder(rightPanel, new Color(0.58f, 0.76f, 0.94f, 0.22f), 10f);
            var rightAcc = CreateFlatPanel(rightPanel.transform, "TopAccent", new Color(0.90f, 0.70f, 0.28f, 0.62f));
            rightAcc.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(rightAcc, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(-28f, 2f));
            SetAnchoredRect(rightPanel, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(246f, 204f));
            AddSoftShadowSibling(rightPanel, new Color(0f, 0f, 0f, 0.42f), -6f);

            // Gold Header Row: coin icon + gold counter + income pill
            var coinObj = new GameObject("GoldCoinIcon");
            coinObj.transform.SetParent(rightPanel.transform, false);
            SetAnchoredRect(coinObj, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -15f), new Vector2(28f, 28f));
            var coinBg = coinObj.AddComponent<Image>();
            coinBg.sprite = _circleSprite;
            coinBg.color = new Color(0.98f, 0.76f, 0.16f, 1f);
            coinBg.raycastTarget = false;
            var coinRim = new GameObject("Rim");
            coinRim.transform.SetParent(coinObj.transform, false);
            StretchFull(coinRim);
            var coinRimImg = coinRim.AddComponent<Image>();
            coinRimImg.sprite = _ringSprite;
            coinRimImg.color = new Color(1f, 0.94f, 0.58f, 1f);
            coinRimImg.raycastTarget = false;
            var coinTxt = CreateText(coinObj.transform, "G", "G", 15, new Color(0.24f, 0.14f, 0.02f), TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(coinTxt.gameObject);

            _goldText = CreateText(rightPanel.transform, "GoldText", "1", 28, new Color(1f, 0.84f, 0.24f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(_goldText.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -10f), new Vector2(96f, 38f));

            var incPill = CreatePanel(rightPanel.transform, "IncomePill", new Color(0.18f, 0.16f, 0.07f, 0.82f), 8f);
            incPill.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(incPill, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-14f, -16f), new Vector2(82f, 26f));
            AddGlassBorder(incPill, new Color(0.95f, 0.76f, 0.24f, 0.48f), 8f);
            _incomePillText = CreateText(incPill.transform, "IncomeText", "+6/回", 13, new Color(1f, 0.86f, 0.36f), TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(_incomePillText.gameObject);

            // 5 Interest Pip Indicators
            var intLbl = CreateText(rightPanel.transform, "InterestLbl", "利息", 12, new Color(0.66f, 0.76f, 0.88f), TextAnchor.MiddleLeft, FontStyle.Normal);
            SetAnchoredRect(intLbl.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -52f), new Vector2(36f, 20f));

            _interestPips = new Image[5];
            for (int p = 0; p < 5; p++)
            {
                var pip = CreatePanel(rightPanel.transform, $"InterestPip_{p}", new Color(0.18f, 0.22f, 0.28f, 0.85f), 3f);
                pip.GetComponent<Image>().raycastTarget = false;
                SetAnchoredRect(pip, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(52f + p * 28f, -57f), new Vector2(23f, 9f));
                _interestPips[p] = pip.GetComponent<Image>();
            }

            _interestValText = CreateText(rightPanel.transform, "InterestVal", "+1", 13, new Color(0.99f, 0.82f, 0.28f), TextAnchor.MiddleRight, FontStyle.Bold);
            SetAnchoredRect(_interestValText.gameObject, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-14f, -52f), new Vector2(38f, 20f));

            // Dynamic Sell Tactical Pad
            var sellGo = CreatePanel(rightPanel.transform, "SellZoneBtn", new Color(0.04f, 0.07f, 0.11f, 0.78f), 11f);
            SetAnchoredRect(sellGo, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(220f, 108f));
            _sellZoneBg = sellGo.GetComponent<Image>();
            _sellZoneBtn = sellGo.AddComponent<Button>();
            _sellZoneBtn.targetGraphic = _sellZoneBg;
            ApplyButtonStyle(_sellZoneBtn);
            sellGo.AddComponent<UiHoverLift>().HoverScale = 1.025f;
            _sellZoneBorder = AddGlassBorder(sellGo, new Color(1f, 1f, 1f, 0.16f), 11f);

            _sellZoneTitleText = CreateText(sellGo.transform, "SellTitle", "战术布阵 / 出售", 14, new Color(0.84f, 0.90f, 0.98f), TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(_sellZoneTitleText.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(204f, 24f));

            _sellZoneText = CreateText(sellGo.transform, "SellBody", "左半场 8×10 格位拖拽部署\n拖至此区或点选后出售", 13, new Color(0.68f, 0.77f, 0.88f), TextAnchor.MiddleCenter, FontStyle.Normal);
            SetAnchoredRect(_sellZoneText.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(200f, 44f));

            _sellZoneRefundBadge = CreatePanel(sellGo.transform, "RefundBadge", new Color(0.98f, 0.76f, 0.18f, 0.96f), 8f);
            _sellZoneRefundBadge.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(_sellZoneRefundBadge, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(120f, 26f));
            _sellZoneRefundText = CreateText(_sellZoneRefundBadge.transform, "RefundText", "+1 金币", 14, new Color(0.10f, 0.08f, 0.03f), TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(_sellZoneRefundText.gameObject);
            _sellZoneRefundBadge.SetActive(false);

            _sellZoneBtn.onClick.AddListener(() => OnSellSelected?.Invoke());
        }

        private ShopCardWidgets CreateShopCardWidget(Transform parent, int slotIndex)
        {
            var card = CreatePanel(parent, $"ShopCard_{slotIndex}", new Color(0f, 0f, 0f, 0f), 9f);
            var rt = card.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(246f, 204f);

            var btn = card.AddComponent<Button>();
            var cardGlow = AddSoftShadowChild(card, new Color(0.45f, 0.54f, 0.66f, 0f), 0f);
            AddSoftShadowChild(card, new Color(0f, 0f, 0f, 0.46f), -6f);
            var fill = CreatePanel(card.transform, "Fill", new Color(0.042f, 0.064f, 0.100f, 0.88f), 9f);
            StretchFull(fill);
            btn.targetGraphic = fill.GetComponent<Image>();
            ApplyButtonStyle(btn);
            var cardBorder = AddGlassBorder(fill, new Color(0.54f, 0.64f, 0.76f, 0.78f), 9f);
            var topLedBar = CreateFlatPanel(fill.transform, "TopLedBar", new Color(0.54f, 0.64f, 0.76f, 0.96f));
            topLedBar.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(topLedBar, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(-18f, 3f));
            var lift = card.AddComponent<UiHoverLift>();
            lift.HoverScale = 1.035f;
            int captured = slotIndex;
            lift.OnHoverEnter += () => HandleShopCardHoverEnter(captured);
            lift.OnHoverExit += () => HandleShopCardHoverExit(captured);
            btn.onClick.AddListener(() => OnBuyShopSlot?.Invoke(captured));

            // Inner dark background leaving slim precision border
            var inner = CreatePanel(card.transform, "Inner", new Color(0f, 0f, 0f, 0f), 8f);
            var irt = inner.GetComponent<RectTransform>();
            irt.anchorMin = Vector2.zero;
            irt.anchorMax = Vector2.one;
            irt.offsetMin = new Vector2(3f, 3f);
            irt.offsetMax = new Vector2(-3f, -3f);

            // Header bar (cost Roman + gold pill)
            var header = CreatePanel(inner.transform, "Header", new Color(0.08f, 0.12f, 0.18f, 0.88f), 6f);
            SetAnchoredRect(header, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -5f), new Vector2(-10f, 27f));

            var roman = CreateText(header.transform, "Roman", "I", 18, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(roman.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(60f, 28f));

            var goldBadge = CreatePanel(header.transform, "GoldBadge", new Color(0.07f, 0.09f, 0.12f, 0.85f), 10f);
            SetAnchoredRect(goldBadge, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-8f, 0f), new Vector2(54f, 22f));
            var goldCost = CreateText(goldBadge.transform, "GoldCost", "1 金", 14, new Color(0.99f, 0.82f, 0.22f), TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(goldCost.gameObject);

            // Portrait avatar area
            var avatarFrame = CreatePanel(inner.transform, "AvatarFrame", new Color(0.45f, 0.54f, 0.66f, 1f), 12f);
            SetAnchoredRect(avatarFrame, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(8f, -36f), new Vector2(102f, 102f));
            var avatarMask = CreatePanel(avatarFrame.transform, "AvatarMask", new Color(0.04f, 0.06f, 0.09f, 0.72f), 10f);
            var amrt = avatarMask.GetComponent<RectTransform>();
            amrt.anchorMin = Vector2.zero;
            amrt.anchorMax = Vector2.one;
            amrt.offsetMin = new Vector2(3f, 3f);
            amrt.offsetMax = new Vector2(-3f, -3f);
            avatarMask.AddComponent<Mask>().showMaskGraphic = true;
            var avatarObj = new GameObject("Avatar");
            avatarObj.transform.SetParent(avatarMask.transform, false);
            StretchFull(avatarObj);
            var rawImg = avatarObj.AddComponent<RawImage>();
            rawImg.color = Color.white;

            // Right side trait chips ONLY (max 4, stacked cleanly above UpgradeBadge)
            var chipsBox = new GameObject("TraitChipsBox");
            chipsBox.transform.SetParent(inner.transform, false);
            SetAnchoredRect(chipsBox, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(114f, -36f), new Vector2(-120f, 80f));
            var chips = new TraitChipWidget[4];
            for (int c = 0; c < 4; c++)
            {
                chips[c] = CreateTraitChip(chipsBox.transform, $"Chip_{c}", 120f, 22f, 7f, 12);
                chips[c].Root.SetActive(false);
            }

            // Upgrade hint pill (placed cleanly below Tags above Footer)
            var upBadge = CreatePanel(inner.transform, "UpgradeBadge", new Color(0.92f, 0.65f, 0.10f, 0.95f), 11f);
            SetAnchoredRect(upBadge, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-6f, -118f), new Vector2(124f, 22f));
            var upText = CreateText(upBadge.transform, "Text", "★ 升星", 13, new Color(0.08f, 0.08f, 0.10f), TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(upText.gameObject);
            upBadge.SetActive(false);

            // Footer unit name
            var footer = CreatePanel(inner.transform, "Footer", new Color(0.05f, 0.07f, 0.10f, 0.92f), 9f);
            SetAnchoredRect(footer, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(-10f, 40f));
            var nameTxt = CreateText(footer.transform, "UnitName", "", 19, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(nameTxt.gameObject);

            // Sold overlay
            var sold = CreatePanel(inner.transform, "SoldOverlay", new Color(0.03f, 0.04f, 0.06f, 0.82f), 10f);
            StretchFull(sold);
            var soldTxt = CreateText(sold.transform, "SoldText", "已招募", 22, new Color(0.55f, 0.62f, 0.72f), TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(soldTxt.gameObject);
            sold.SetActive(false);

            return new ShopCardWidgets
            {
                Root = card,
                Button = btn,
                FrameBg = cardBorder,
                HeaderBg = header.GetComponent<Image>(),
                TopLedBar = topLedBar.GetComponent<Image>(),
                AvatarFrame = avatarFrame.GetComponent<Image>(),
                FooterBg = footer.GetComponent<Image>(),
                GlowImg = cardGlow,
                RomanCostText = roman,
                GoldCostText = goldCost,
                AvatarImg = rawImg,
                TraitChips = chips,
                NameText = nameTxt,
                UpgradeBadge = upBadge,
                UpgradeBadgeText = upText,
                SoldOverlay = sold,
            };
        }

        private TraitChipWidget CreateTraitChip(Transform parent, string name, float width, float height, float dotSize, int fontSize)
        {
            var bg = CreatePanel(parent, name, new Color(0.09f, 0.12f, 0.18f, 0.62f), 7f);
            bg.GetComponent<Image>().raycastTarget = false;
            var rt = bg.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(width, height);
            var border = AddGlassBorder(bg, new Color(1f, 1f, 1f, 0.14f), 7f);

            var dotObj = new GameObject("Dot");
            dotObj.transform.SetParent(bg.transform, false);
            SetAnchoredRect(dotObj, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(5f, 0f), new Vector2(dotSize, dotSize));
            var dotImg = dotObj.AddComponent<Image>();
            dotImg.sprite = _circleSprite;
            dotImg.color = new Color(0.6f, 0.7f, 0.85f, 0.6f);
            dotImg.raycastTarget = false;

            var lbl = CreateText(bg.transform, "Label", "", fontSize, new Color(0.75f, 0.82f, 0.90f), TextAnchor.MiddleLeft, FontStyle.Normal);
            var lrt = lbl.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(dotSize + 8f, 0f);
            lrt.offsetMax = new Vector2(-4f, 0f);
            lbl.horizontalOverflow = HorizontalWrapMode.Overflow;

            return new TraitChipWidget
            {
                Root = bg,
                Rect = rt,
                Bg = bg.GetComponent<Image>(),
                Border = border,
                Dot = dotImg,
                Label = lbl,
            };
        }

        private static void CollectUnitTraits(UnityUnitDef u, List<string> dest)
        {
            dest.Clear();
            if (u == null) return;
            if (u.factions != null)
            {
                for (int i = 0; i < u.factions.Length && dest.Count < 4; i++)
                {
                    if (!string.IsNullOrEmpty(u.factions[i]) && !dest.Contains(u.factions[i])) dest.Add(u.factions[i]);
                }
            }
            if (u.classes != null)
            {
                for (int i = 0; i < u.classes.Length && dest.Count < 4; i++)
                {
                    if (!string.IsNullOrEmpty(u.classes[i]) && !dest.Contains(u.classes[i])) dest.Add(u.classes[i]);
                }
            }
            if (dest.Count == 0) dest.Add("特殊");
        }

        private void StyleTraitChip(TraitChipWidget chip, string traitName, bool showProgressOnActive)
        {
            _activeTraitsByName.TryGetValue(traitName, out var status);
            bool isActive = status != null && status.ActiveTierIndex >= 0;
            TraitDef tDef = StrongholdTraitCatalog.GetByName(traitName);

            if (isActive)
            {
                Color tierCol = GetTierRingColor(status.ActiveTierIndex, tDef != null ? tDef.AccentColor : new Color(0.95f, 0.72f, 0.24f));
                Color bg = Color.Lerp(new Color(0.10f, 0.14f, 0.20f, 1f), tierCol, 0.54f);
                bg.a = 0.94f;
                chip.Bg.color = bg;
                chip.Border.color = new Color(Mathf.Min(1f, tierCol.r + 0.18f), Mathf.Min(1f, tierCol.g + 0.18f), Mathf.Min(1f, tierCol.b + 0.18f), 0.98f);
                chip.Dot.color = Color.white;
                chip.Label.text = showProgressOnActive ? $"{traitName} {status.Count}/{status.NextThreshold}" : traitName;
                chip.Label.color = Color.white;
                chip.Label.fontStyle = FontStyle.Bold;
            }
            else
            {
                chip.Bg.color = new Color(0.09f, 0.12f, 0.18f, 0.62f);
                chip.Border.color = new Color(1f, 1f, 1f, 0.14f);
                Color accent = tDef != null ? tDef.AccentColor : new Color(0.55f, 0.65f, 0.78f);
                chip.Dot.color = new Color(accent.r, accent.g, accent.b, 0.55f);
                chip.Label.text = traitName;
                chip.Label.color = new Color(0.70f, 0.77f, 0.86f, 0.95f);
                chip.Label.fontStyle = FontStyle.Normal;
            }
        }

        private void HandleShopCardHoverEnter(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _shopWidgets.Length) return;
            var w = _shopWidgets[slotIndex];
            if (w == null || w.CurrentUnit == null || w.CurrentPurchased || !w.Root.activeSelf) return;

            var u = w.CurrentUnit;
            _shopHoverInfo.Def = u;
            _shopHoverInfo.Star = 1;
            _shopHoverInfo.IsEnemy = false;
            _shopHoverInfo.IsLiveCombat = false;
            _shopHoverInfo.CurrentHp = u.hp;
            _shopHoverInfo.MaxHp = u.hp;
            _shopHoverInfo.ShieldHp = u.shieldHp;
            _shopHoverInfo.Atk = u.attackMode == "fireball" && u.fireballAtk > 0f ? u.fireballAtk : u.atk;
            _shopHoverInfo.Armor = u.def;
            _shopHoverInfo.Res = u.res;
            _shopHoverInfo.AttackInterval = Mathf.Max(0.25f, u.attackInterval);
            _shopHoverInfo.Range = u.range;
            _shopHoverInfo.MoveSpeed = u.moveSpeed;
            _shopHoverInfo.Flying = u.flying;
            _shopHoverInfo.Stealthed = u.stealthCapable;

            var cardRt = w.Root.GetComponent<RectTransform>();
            Vector3 worldTop = cardRt.TransformPoint(new Vector3(0f, cardRt.rect.height * 0.5f, 0f));
            Vector2 screenTop = RectTransformUtility.WorldToScreenPoint(null, worldTop);

            _hoveredShopSlot = slotIndex;
            ShowUnitTooltip(_shopHoverInfo, screenTop, true);
        }

        private void HandleShopCardHoverExit(int slotIndex)
        {
            if (_hoveredShopSlot == slotIndex)
            {
                _hoveredShopSlot = -1;
                if (_unitTooltipRoot != null) _unitTooltipRoot.SetActive(false);
            }
        }

        public void ShowShopCardTooltipForTest(int slotIndex)
        {
            HandleShopCardHoverEnter(slotIndex);
        }

        private void BuildUnitDetailTooltip(Transform root)
        {
            _unitTooltipRoot = new GameObject("UnitDetailTooltip");
            _unitTooltipRoot.transform.SetParent(root, false);
            _unitTooltipRect = _unitTooltipRoot.AddComponent<RectTransform>();
            _unitTooltipRect.anchorMin = new Vector2(0.5f, 0.5f);
            _unitTooltipRect.anchorMax = new Vector2(0.5f, 0.5f);
            _unitTooltipRect.pivot = new Vector2(0.5f, 0.5f);
            _unitTooltipRect.sizeDelta = new Vector2(380f, 356f);

            AddSoftShadowChild(_unitTooltipRoot, new Color(0f, 0f, 0f, 0.52f), -8f);

            var bg = CreatePanel(_unitTooltipRoot.transform, "GlassBg", new Color(0.030f, 0.048f, 0.080f, 0.95f), 10f);
            StretchFull(bg);
            bg.GetComponent<Image>().raycastTarget = false;
            _utBorder = AddGlassBorder(bg, new Color(0.24f, 0.80f, 0.98f, 0.82f), 10f);

            var topHl = CreateFlatPanel(bg.transform, "TopHighlight", new Color(0.24f, 0.82f, 1.00f, 0.56f));
            topHl.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(topHl, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(-24f, 2f));

            // Header: Avatar + Name/Star/Team + Cost/Pop/DamageType
            _utAvatarFrame = CreatePanel(_unitTooltipRoot.transform, "AvatarFrame", new Color(0.45f, 0.54f, 0.66f, 0.95f), 10f).GetComponent<Image>();
            _utAvatarFrame.raycastTarget = false;
            SetAnchoredRect(_utAvatarFrame.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -12f), new Vector2(50f, 50f));
            var avMask = CreatePanel(_utAvatarFrame.transform, "Mask", new Color(0.04f, 0.06f, 0.09f, 0.85f), 8f);
            var amrt = avMask.GetComponent<RectTransform>();
            amrt.anchorMin = Vector2.zero;
            amrt.anchorMax = Vector2.one;
            amrt.offsetMin = new Vector2(2f, 2f);
            amrt.offsetMax = new Vector2(-2f, -2f);
            avMask.GetComponent<Image>().raycastTarget = false;
            avMask.AddComponent<Mask>().showMaskGraphic = true;
            var avObj = new GameObject("Avatar");
            avObj.transform.SetParent(avMask.transform, false);
            StretchFull(avObj);
            _utAvatarImg = avObj.AddComponent<RawImage>();
            _utAvatarImg.raycastTarget = false;

            _utNameText = CreateText(_unitTooltipRoot.transform, "UnitName", "", 18, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(_utNameText.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(70f, -10f), new Vector2(168f, 26f));
            AddTextShadow(_utNameText);

            _utStarText = CreateText(_unitTooltipRoot.transform, "StarText", "★", 15, new Color(0.95f, 0.80f, 0.30f), TextAnchor.MiddleRight, FontStyle.Bold);
            SetAnchoredRect(_utStarText.gameObject, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-12f, -10f), new Vector2(56f, 24f));

            _utTeamTagText = CreateText(_unitTooltipRoot.transform, "TeamTag", "", 12, new Color(0.98f, 0.42f, 0.44f), TextAnchor.MiddleRight, FontStyle.Bold);
            SetAnchoredRect(_utTeamTagText.gameObject, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-12f, -38f), new Vector2(68f, 20f));

            _utSubText = CreateText(_unitTooltipRoot.transform, "SubText", "", 13, new Color(0.76f, 0.85f, 0.96f), TextAnchor.MiddleLeft, FontStyle.Normal);
            SetAnchoredRect(_utSubText.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(70f, -38f), new Vector2(188f, 22f));

            // Trait Chips Row (y = -68)
            var utTraitsRow = new GameObject("TooltipTraitsRow");
            utTraitsRow.transform.SetParent(_unitTooltipRoot.transform, false);
            SetAnchoredRect(utTraitsRow, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -68f), new Vector2(-24f, 24f));
            _utTraitChips = new TraitChipWidget[4];
            for (int c = 0; c < 4; c++)
            {
                _utTraitChips[c] = CreateTraitChip(utTraitsRow.transform, $"UTChip_{c}", 74f, 22f, 6f, 12);
                _utTraitChips[c].Rect.anchorMin = new Vector2(0f, 0.5f);
                _utTraitChips[c].Rect.anchorMax = new Vector2(0f, 0.5f);
                _utTraitChips[c].Rect.pivot = new Vector2(0f, 0.5f);
                _utTraitChips[c].Rect.anchoredPosition = new Vector2(c * 79f, 0f);
            }

            // Stats Grid Tray (y = -98, height = 104)
            var statsTray = CreatePanel(_unitTooltipRoot.transform, "StatsTray", new Color(0.02f, 0.04f, 0.07f, 0.48f), 10f);
            statsTray.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(statsTray, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -98f), new Vector2(-24f, 104f));
            AddGlassBorder(statsTray, new Color(1f, 1f, 1f, 0.10f), 10f);

            _utStatLabels = new Text[8];
            _utStatValues = new Text[8];
            string[] labelNames = { "生命", "攻击", "物防", "法抗", "射程", "攻速", "移速", "特性" };
            for (int idx = 0; idx < 8; idx++)
            {
                int col = idx % 2;
                int row = idx / 2;
                float xOff = col == 0 ? 10f : 162f;
                float yOff = -8f - row * 23f;

                var lbl = CreateText(statsTray.transform, $"Lbl_{idx}", labelNames[idx], 12, new Color(0.62f, 0.72f, 0.84f), TextAnchor.MiddleLeft, FontStyle.Normal);
                SetAnchoredRect(lbl.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(xOff, yOff), new Vector2(44f, 20f));
                _utStatLabels[idx] = lbl;

                var val = CreateText(statsTray.transform, $"Val_{idx}", "-", 13, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
                SetAnchoredRect(val.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(xOff + 40f, yOff), new Vector2(106f, 20f));
                _utStatValues[idx] = val;
            }

            // Trait / Mechanic summary box (bottom = 12, height = 136) — Stronghold Protocol jade-emerald theme
            var mechBox = CreatePanel(_unitTooltipRoot.transform, "MechBox", new Color(0.03f, 0.08f, 0.06f, 0.72f), 10f);
            mechBox.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(mechBox, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(-24f, 136f));
            AddGlassBorder(mechBox, new Color(0.27f, 0.85f, 0.56f, 0.45f), 10f);

            var mechBar = CreatePanel(mechBox.transform, "Bar", new Color(0.28f, 0.87f, 0.57f, 1f), 2f);
            mechBar.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(mechBar, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(7f, 0f), new Vector2(4f, -14f));

            var mechTitle = CreateText(mechBox.transform, "MechTitle", "特质", 12, new Color(0.42f, 0.94f, 0.66f, 1f), TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(mechTitle.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(6f, -6f), new Vector2(-24f, 18f));

            _utMechBodyText = CreateText(mechBox.transform, "MechBody", "", 12, new Color(0.86f, 0.96f, 0.90f), TextAnchor.UpperLeft, FontStyle.Normal);
            _utMechBodyText.supportRichText = true;
            _utMechBodyText.lineSpacing = 1.12f;
            SetAnchoredRect(_utMechBodyText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(6f, -10f), new Vector2(-24f, -26f));

            _unitTooltipRoot.SetActive(false);
        }

        public void ShowUnitTooltip(UnitHoverInfo info, Vector2 screenPos, bool anchorAboveShopCard = false)
        {
            if (info == null || info.Def == null) return;
            EnsureBuilt();
            if (_unitTooltipRoot == null || _canvasRect == null) return;

            if (!anchorAboveShopCard) _hoveredShopSlot = -1;

            var d = info.Def;
            Color costCol = GetCostColor(d.cost);
            _utBorder.color = info.IsEnemy ? new Color(0.96f, 0.34f, 0.38f, 0.90f) : new Color(costCol.r, costCol.g, costCol.b, 0.90f);
            _utAvatarFrame.color = costCol;

            Texture2D tex = GetCachedAvatar(d.avatarResource);
            _utAvatarImg.texture = tex;
            _utAvatarImg.enabled = tex != null;

            _utNameText.text = d.name;
            int st = Mathf.Clamp(info.Star, 1, 3);
            _utStarText.text = st >= 3 ? "★★★" : (st == 2 ? "★★" : "★");
            _utStarText.color = st >= 3 ? new Color(1f, 0.84f, 0.24f) : (st == 2 ? new Color(0.84f, 0.92f, 1f) : new Color(0.72f, 0.78f, 0.86f));
            _utTeamTagText.text = info.IsEnemy ? "[敌方]" : (info.IsLiveCombat ? "[交战]" : "");
            _utTeamTagText.color = info.IsEnemy ? new Color(0.98f, 0.42f, 0.44f) : new Color(0.42f, 0.92f, 1f);

            string dmgType = d.damageType == "arts" ? "法术" : (d.damageType == "true" ? "真伤" : (d.damageType == "none" ? "无普攻" : "物理"));
            _utSubText.text = $"{d.cost} 金 · {Mathf.Max(1, d.pop)} 人口 · {dmgType}";

            CollectUnitTraits(d, _traitScratch);
            for (int c = 0; c < _utTraitChips.Length; c++)
            {
                var chip = _utTraitChips[c];
                if (c >= _traitScratch.Count)
                {
                    chip.Root.SetActive(false);
                    continue;
                }
                chip.Root.SetActive(true);
                StyleTraitChip(chip, _traitScratch[c], false);
            }

            string shieldStr = info.ShieldHp >= 1f ? $" (+{Mathf.RoundToInt(info.ShieldHp)})" : "";
            _utStatValues[0].text = info.IsLiveCombat
                ? $"{Mathf.RoundToInt(info.CurrentHp)}/{Mathf.RoundToInt(info.MaxHp)}{shieldStr}"
                : $"{Mathf.RoundToInt(info.MaxHp)}{shieldStr}";
            _utStatValues[1].text = $"{Mathf.RoundToInt(info.Atk)}";
            _utStatValues[2].text = $"{Mathf.RoundToInt(info.Armor)}";
            _utStatValues[3].text = $"{Mathf.RoundToInt(info.Res)}";
            _utStatValues[4].text = $"{info.Range:0.#} 格";
            _utStatValues[5].text = $"{info.AttackInterval:0.##} s";
            _utStatValues[6].text = d.immovable ? "固定" : $"{info.MoveSpeed:0.##}";
            _utStatValues[7].text = BuildUnitRoleTags(d, info.Flying, info.Stealthed);

            _utMechBodyText.text = BuildUnitMechanicSummary(d, st);

            _unitTooltipRoot.SetActive(true);

            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screenPos, null, out Vector2 localPt);
            float halfW = _canvasRect.rect.width * 0.5f;
            float halfH = _canvasRect.rect.height * 0.5f;
            float tw = _unitTooltipRect.sizeDelta.x;
            float th = _unitTooltipRect.sizeDelta.y;
            float minX = -halfW + 16f + tw * 0.5f;
            float maxX = halfW - 16f - tw * 0.5f;
            float minY = -halfH + 234f + th * 0.5f;
            float maxY = halfH - 64f - th * 0.5f;

            float px, py;
            if (anchorAboveShopCard)
            {
                px = Mathf.Clamp(localPt.x, minX, maxX);
                py = minY;
            }
            else
            {
                float rightCandidate = localPt.x + 28f + tw * 0.5f;
                float safeRight = halfW - 332f;
                px = (rightCandidate + tw * 0.5f <= safeRight)
                    ? rightCandidate
                    : (localPt.x - 28f - tw * 0.5f);
                px = Mathf.Clamp(px, minX, maxX);
                py = Mathf.Clamp(localPt.y + 18f, minY, maxY);
            }
            _unitTooltipRect.anchoredPosition = new Vector2(px, py);
        }

        public void HideWorldUnitTooltip()
        {
            if (_hoveredShopSlot >= 0) return;
            if (_unitTooltipRoot != null) _unitTooltipRoot.SetActive(false);
        }

        public void HideAllUnitTooltips()
        {
            _hoveredShopSlot = -1;
            if (_unitTooltipRoot != null) _unitTooltipRoot.SetActive(false);
            _activeTooltipTrait = null;
            if (_tooltipPanel != null) _tooltipPanel.SetActive(false);
            ApplyToastVisibility();
        }

        private static string BuildUnitRoleTags(UnityUnitDef d, bool flying, bool stealthed)
        {
            var tags = new List<string>(3);
            if (flying) tags.Add("飞行");
            else if (d.lowAltitude) tags.Add("浮空");
            if (stealthed) tags.Add("隐匿");
            if (d.tauntLevel > 0) tags.Add("嘲讽");
            if (d.unitCount > 1) tags.Add($"双狼×{d.unitCount}");
            if (d.multiTargetCount > 1) tags.Add($"{d.multiTargetCount}目标");
            if (tags.Count == 0) tags.Add(d.canHitAir ? "可对空" : "仅对地");
            return string.Join("·", tags);
        }

        private static string BuildUnitMechanicSummary(UnityUnitDef d, int star)
        {
            var mult = StrongholdStarScaling.Get(star, d.cost);
            var parts = new List<string>(4);
            string unitTraitStr = StrongholdUnitTraitCatalog.FormatTraitSummary(d.id, star);
            if (!string.IsNullOrEmpty(d.mechTag)) parts.Add(d.mechTag);
            if (d.attackMode == "fireball") parts.Add($"抛射灼燃火球(溅射{d.splashRadius:0.#}格)");
            else if (d.splashRadius > 0f) parts.Add($"普攻溅射{d.splashRadius:0.#}格");
            if (d.c4Cd > 0f) parts.Add($"每{d.c4Cd * mult.CdMult:0.#}s锁头C4({d.c4AtkMult * mult.SkillMult:0.##}x物伤+眩晕)");
            if (d.frostRingCd > 0f) parts.Add($"每{d.frostRingCd * mult.CdMult:0.#}s冰环附加寒冷");
            if (d.frostFreezeCd > 0f) parts.Add($"每{d.frostFreezeCd * mult.CdMult:0.#}s冻结并造成{d.frostFreezeAtkMult * mult.SkillMult:0.#}x法伤");
            if (d.collapseCd > 0f) parts.Add($"每{d.collapseCd * mult.CdMult:0.#}s坍缩恐惧并铺设国度(减攻速/减伤)");
            if (d.healSkillTargets > 0) parts.Add($"同时治疗{d.healSkillTargets}名友方(+{Mathf.RoundToInt(d.healSkillAmount * mult.Heal)})");
            if (d.regenPerSec > 0f) parts.Add($"每秒自愈{Mathf.RoundToInt(d.regenPerSec * mult.Heal)}");
            if (d.summonSkillCd > 0f) parts.Add($"周期召唤无畏({d.summonHits}次血)");
            if (d.mirrorHits > 0) parts.Add($"亡语/自带{d.mirrorHits}次护盾");
            if (d.hasPhase2Revive) parts.Add("阵亡后二阶段复活强化");
            if (d.dodgeRate > 0f) parts.Add($"闪避{Mathf.RoundToInt(d.dodgeRate * 100f)}%");
            if (d.burnBuildup > 0f) parts.Add($"附带灼燃+{d.burnBuildup:0}");
            if (d.corrosionPerHit > 0f) parts.Add($"附带凋亡+{d.corrosionPerHit:0}");
            if (d.neuralPerHit > 0f) parts.Add($"附带神经损伤+{d.neuralPerHit:0}");

            string skillLine = parts.Count > 0 ? string.Join("；", parts) : "标准作战干员，受星级倍率与盟约加成。";
            if (skillLine.Length > 84) skillLine = skillLine.Substring(0, 83) + "…";
            return string.IsNullOrEmpty(unitTraitStr) ? skillLine : $"<color=#9DF7C4>{unitTraitStr}</color>\n<color=#B6C6D8>{skillLine}</color>";
        }

        private void BuildEndGameOverlay(Transform root)
        {
            _endOverlay = CreatePanel(root, "EndGameOverlay", new Color(0.02f, 0.04f, 0.07f, 0.84f));
            StretchFull(_endOverlay);

            var box = CreatePanel(_endOverlay.transform, "Box", new Color(0.032f, 0.050f, 0.084f, 0.95f), 12f);
            SetAnchoredRect(box, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(540f, 248f));
            AddSoftShadowSibling(box, new Color(0f, 0f, 0f, 0.68f), -10f);
            AddGlassBorder(box, new Color(0.90f, 0.72f, 0.30f, 0.76f), 12f);

            var accent = CreateFlatPanel(box.transform, "EndAccentBar", new Color(0.99f, 0.80f, 0.22f, 1f));
            accent.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(accent, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(-36f, 4f));
            _endAccentBar = accent.GetComponent<Image>();

            _endTitleText = CreateText(box.transform, "EndTitle", "卫戍胜利", 36, new Color(0.99f, 0.82f, 0.24f), TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(_endTitleText.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(480f, 54f));
            AddTextShadow(_endTitleText);

            _endSubText = CreateText(box.transform, "EndSub", "", 20, new Color(0.90f, 0.95f, 1f), TextAnchor.MiddleCenter, FontStyle.Normal);
            SetAnchoredRect(_endSubText.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -8f), new Vector2(480f, 60f));

            var restartBtn = CreateTacticalButton(
                box.transform, "RestartBtn",
                new Color(0.11f, 0.52f, 0.40f, 0.98f),
                new Color(0.42f, 0.96f, 0.74f, 0.82f),
                new Color(0.46f, 1.00f, 0.78f, 1f),
                10f, out _, out _, out _);
            SetAnchoredRect(restartBtn.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-112f, 24f), new Vector2(198f, 46f));
            var rLbl = CreateText(restartBtn.transform, "Label", "再来一局", 19, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(rLbl.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-12f, 0f), new Vector2(-40f, 0f));
            var rCap = CreateKeycapBadge(restartBtn.transform, "C", 24f, false);
            SetAnchoredRect(rCap, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-12f, 0f), new Vector2(24f, 22f));
            restartBtn.onClick.AddListener(() => OnToggleReady?.Invoke());

            var titleRetBtn = CreateTacticalButton(
                box.transform, "TitleReturnBtn",
                new Color(0.10f, 0.16f, 0.25f, 0.96f),
                new Color(0.52f, 0.72f, 0.94f, 0.58f),
                new Color(0.38f, 0.82f, 1.00f, 1f),
                10f, out _, out _, out _);
            SetAnchoredRect(titleRetBtn.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(112f, 24f), new Vector2(198f, 46f));
            var trLbl = CreateText(titleRetBtn.transform, "Label", "返回主界面", 18, new Color(0.90f, 0.96f, 1f), TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(trLbl.gameObject);
            titleRetBtn.onClick.AddListener(() => OnReturnToTitle?.Invoke());

            _endOverlay.SetActive(false);
        }

        private static Sprite CreateHorizontalLeftFadeSprite()
        {
            const int w = 128;
            var tex = new Texture2D(w, 4, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            for (int x = 0; x < w; x++)
            {
                float t = 1f - x / (w - 1f); // 1 at left, 0 at right
                float a = Mathf.Clamp01(t * t * 1.15f);
                for (int y = 0; y < 4; y++) tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, 4), new Vector2(0.5f, 0.5f), 100f);
        }

        // BuildTitleScreenOverlay, SettingsModal, and CompendiumModal live in StrongholdTitleScreenUI.cs

        private static float EaseOutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            float u = 1f - t;
            return 1f - u * u * u;
        }

        private static float EaseOutQuint(float t)
        {
            t = Mathf.Clamp01(t);
            float u = 1f - t;
            return 1f - u * u * u * u * u;
        }

        private static float EaseOutBack(float t, float s = 1.22f)
        {
            t = Mathf.Clamp01(t);
            float u = t - 1f;
            return 1f + (s + 1f) * u * u * u + s * u * u;
        }

        public void BeginBattlefieldIntro()
        {
            EnsureBuilt();
            CloseAllTitleModals();
            if (_titleOverlay != null) _titleOverlay.SetActive(true);
            if (_titleCanvasGroup != null)
            {
                _titleCanvasGroup.alpha = 1f;
                _titleCanvasGroup.blocksRaycasts = false;
                _titleCanvasGroup.interactable = false;
            }
            if (_gameplayHudRoot != null) _gameplayHudRoot.SetActive(true);
            if (_gameplayHudGroup != null)
            {
                _gameplayHudGroup.alpha = 1f;
                _gameplayHudGroup.blocksRaycasts = false;
                _gameplayHudGroup.interactable = false;
            }
            _introActive = true;
            _introElapsed = 0f;
            SetIntroProgress(0f);
        }

        public void SetIntroProgress(float t)
        {
            _introElapsed = Mathf.Max(0f, t);

            // Title exit (0.00s -> 0.32s)
            if (t < 0.32f)
            {
                if (_titleOverlay != null) _titleOverlay.SetActive(true);
                float e = EaseOutCubic(t / 0.32f);
                if (_titleCanvasGroup != null) _titleCanvasGroup.alpha = 1f - e;
                if (_titleHeroRect != null) _titleHeroRect.anchoredPosition = _titleHeroRestPos + new Vector2(-96f * e, 0f);
            }
            else
            {
                if (_titleOverlay != null) _titleOverlay.SetActive(false);
                if (_titleCanvasGroup != null)
                {
                    _titleCanvasGroup.alpha = 1f;
                    _titleCanvasGroup.blocksRaycasts = true;
                    _titleCanvasGroup.interactable = true;
                }
                if (_titleHeroRect != null) _titleHeroRect.anchoredPosition = _titleHeroRestPos;
            }

            // Edge fades (0.58s -> 0.94s)
            if (_edgeFadesGroup != null) _edgeFadesGroup.alpha = EaseOutCubic((t - 0.58f) / 0.36f);

            // Flush-edge bars slide in (EaseOutQuint, zero bezel gap)
            if (_topBarRect != null)
                _topBarRect.anchoredPosition = Vector2.LerpUnclamped(_topBarRestPos + new Vector2(0f, 96f), _topBarRestPos, EaseOutQuint((t - 0.58f) / 0.36f));
            if (_bottomDockRect != null)
                _bottomDockRect.anchoredPosition = Vector2.LerpUnclamped(_bottomDockRestPos + new Vector2(0f, -268f), _bottomDockRestPos, EaseOutQuint((t - 0.62f) / 0.40f));

            // Floating modules pop in from outer edges (EaseOutBack)
            if (_traitBarRect != null)
                _traitBarRect.anchoredPosition = Vector2.LerpUnclamped(_traitBarRestPos + new Vector2(0f, 118f), _traitBarRestPos, EaseOutBack((t - 0.64f) / 0.36f, 1.22f));

            Vector2 aboveDelta = Vector2.LerpUnclamped(new Vector2(420f, 0f), Vector2.zero, EaseOutBack((t - 0.68f) / 0.38f, 1.22f));
            if (_aboveShopRect != null) _aboveShopRect.anchoredPosition = _aboveShopRestPos + aboveDelta;
            if (_aboveShopShadowRect != null) _aboveShopShadowRect.anchoredPosition = _aboveShopShadowRestPos + aboveDelta;

            if (_statsRootRect != null)
                _statsRootRect.anchoredPosition = Vector2.LerpUnclamped(_statsRestPos + new Vector2(360f, 0f), _statsRestPos, EaseOutBack((t - 0.72f) / 0.38f, 1.22f));

            if (_noticeToastRect != null)
                _noticeToastRect.anchoredPosition = Vector2.LerpUnclamped(_noticeToastRestPos + new Vector2(0f, 52f), _noticeToastRestPos, EaseOutBack((t - 0.78f) / 0.34f, 1.10f));
            if (_noticeToastGroup != null)
                _noticeToastGroup.alpha = EaseOutCubic((t - 0.78f) / 0.34f);

            if (t >= IntroTotalDuration)
            {
                if (_topBarRect != null) _topBarRect.anchoredPosition = _topBarRestPos;
                if (_bottomDockRect != null) _bottomDockRect.anchoredPosition = _bottomDockRestPos;
                if (_traitBarRect != null) _traitBarRect.anchoredPosition = _traitBarRestPos;
                if (_aboveShopRect != null) _aboveShopRect.anchoredPosition = _aboveShopRestPos;
                if (_aboveShopShadowRect != null) _aboveShopShadowRect.anchoredPosition = _aboveShopShadowRestPos;
                if (_statsRootRect != null) _statsRootRect.anchoredPosition = _statsRestPos;
                if (_noticeToastRect != null) _noticeToastRect.anchoredPosition = _noticeToastRestPos;
                if (_edgeFadesGroup != null) _edgeFadesGroup.alpha = 1f;
                if (_noticeToastGroup != null) _noticeToastGroup.alpha = 1f;
                if (_gameplayHudGroup != null)
                {
                    _gameplayHudGroup.alpha = 1f;
                    _gameplayHudGroup.interactable = true;
                    _gameplayHudGroup.blocksRaycasts = true;
                }
                _introActive = false;
            }
        }

        public void ResetIntroAnimation()
        {
            _introActive = false;
            _introElapsed = 0f;
            if (_titleCanvasGroup != null)
            {
                _titleCanvasGroup.alpha = 1f;
                _titleCanvasGroup.blocksRaycasts = true;
                _titleCanvasGroup.interactable = true;
            }
            if (_titleHeroRect != null) _titleHeroRect.anchoredPosition = _titleHeroRestPos;
            if (_gameplayHudGroup != null)
            {
                _gameplayHudGroup.alpha = 1f;
                _gameplayHudGroup.blocksRaycasts = true;
                _gameplayHudGroup.interactable = true;
            }
            if (_edgeFadesGroup != null) _edgeFadesGroup.alpha = 1f;
            if (_noticeToastGroup != null) _noticeToastGroup.alpha = 1f;
            if (_topBarRect != null) _topBarRect.anchoredPosition = _topBarRestPos;
            if (_traitBarRect != null) _traitBarRect.anchoredPosition = _traitBarRestPos;
            if (_bottomDockRect != null) _bottomDockRect.anchoredPosition = _bottomDockRestPos;
            if (_aboveShopRect != null) _aboveShopRect.anchoredPosition = _aboveShopRestPos;
            if (_aboveShopShadowRect != null) _aboveShopShadowRect.anchoredPosition = _aboveShopShadowRestPos;
            if (_statsRootRect != null) _statsRootRect.anchoredPosition = _statsRestPos;
            if (_noticeToastRect != null) _noticeToastRect.anchoredPosition = _noticeToastRestPos;
        }

        public void SetTitleScreenVisible(bool visible)
        {
            EnsureBuilt();
            ResetIntroAnimation();
            if (_titleOverlay != null) _titleOverlay.SetActive(visible);
            if (_gameplayHudRoot != null) _gameplayHudRoot.SetActive(!visible);
            if (!visible) CloseAllTitleModals();
            if (visible)
            {
                HideAllUnitTooltips();
                HidePrepCountdownEmphasis();
                RefreshTitleStatusTelemetry();
            }
        }

        public bool IsPointerOverBottomSellZone(Vector2 screenPos)
        {
            if (_bottomDockRect == null) return false;
            return RectTransformUtility.RectangleContainsScreenPoint(_bottomDockRect, screenPos, null);
        }

        public void SetDisplayMode(bool borderless)
        {
            _lastKnownBorderless = borderless;
            RefreshTitleStatusTelemetry();
        }

        public void SetAudioMuted(bool muted)
        {
            _lastKnownMuted = muted;
            if (_muteText != null)
            {
                _muteText.text = muted ? "静音" : "音效开";
                _muteText.color = muted ? new Color(1.00f, 0.72f, 0.74f) : new Color(0.86f, 0.96f, 0.98f);
            }
            if (_muteBtnBg != null)
            {
                _muteBtnBg.color = muted
                    ? new Color(0.24f, 0.08f, 0.12f, 0.94f)
                    : new Color(0.06f, 0.16f, 0.22f, 0.94f);
            }
            if (_muteBtnBorder != null)
            {
                _muteBtnBorder.color = muted
                    ? new Color(0.92f, 0.36f, 0.40f, 0.66f)
                    : new Color(0.32f, 0.80f, 0.86f, 0.56f);
            }
            RefreshTitleStatusTelemetry();
        }

        public void RefreshUI(StrongholdUiSnapshot s)
        {
            if (s == null) return;
            EnsureBuilt();

            _roundText.text = StrongholdTraitCatalog.FormatRoundLabel(s.Round);
            var activeDiff = StrongholdTraitCatalog.GetDifficulty(s.DifficultyIndex);
            string activeModePrefix = s.UncappedStacksMode ? "无上限" : "标准";
            if (_modeTagText != null)
            {
                if (s.IsAvAMode && s.IsEightPlayerLobby)
                {
                    _modeTagText.text = s.UncappedStacksMode ? "AvA · 8人无上限" : "AvA · 8人锦标";
                    _modeTagText.color = new Color(0.98f, 0.80f, 0.30f);
                }
                else if (s.IsPvAMode && s.IsEightPlayerLobby)
                {
                    _modeTagText.text = s.UncappedStacksMode ? "PvA · 8人无上限" : "PvA · 8人吃鸡";
                    _modeTagText.color = new Color(0.30f, 0.92f, 0.72f);
                }
                else if (s.IsAvAMode)
                {
                    _modeTagText.text = s.UncappedStacksMode ? "AvA · 无上限" : "AvA · 竞猜";
                    _modeTagText.color = new Color(0.98f, 0.80f, 0.30f);
                }
                else if (s.IsPvAMode)
                {
                    _modeTagText.text = s.UncappedStacksMode ? "PvA · 无上限" : "PvA · 淘汰制";
                    _modeTagText.color = new Color(0.98f, 0.54f, 0.42f);
                }
                else
                {
                    _modeTagText.text = $"{activeModePrefix} · {activeDiff.Name}";
                    _modeTagText.color = activeDiff.AccentColor;
                }
            }
            if (_modeAccImg != null)
            {
                _modeAccImg.color = s.IsAvAMode ? new Color(0.98f, 0.78f, 0.28f) : (s.IsPvAMode ? new Color(0.98f, 0.44f, 0.36f) : activeDiff.AccentColor);
            }
            bool is8P = s.IsEightPlayerLobby && (s.IsPvAMode || s.IsAvAMode);
            SetPvAHudVisible(s.IsPvAMode && !s.IsAvAMode && !is8P);
            SetAvAHudVisible(s.IsAvAMode);
            if (_avaHudRoot != null)
            {
                bool show1v1Cards = s.IsAvAMode && !is8P;
                var bCard = _avaHudRoot.transform.Find("AvABlueCard");
                var bTraits = _avaHudRoot.transform.Find("AvABlueTraitsPanel");
                var bBubble = _avaHudRoot.transform.Find("AvABlueBubble");
                var rCard = _avaHudRoot.transform.Find("AvARedCard");
                var rTraits = _avaHudRoot.transform.Find("AvARedTraitsPanel");
                var rBubble = _avaHudRoot.transform.Find("AvARedBubble");
                if (bCard != null) bCard.gameObject.SetActive(show1v1Cards);
                if (bTraits != null) bTraits.gameObject.SetActive(show1v1Cards);
                if (!show1v1Cards && bBubble != null) bBubble.gameObject.SetActive(false);
                if (rCard != null) rCard.gameObject.SetActive(show1v1Cards);
                if (rTraits != null) rTraits.gameObject.SetActive(show1v1Cards);
                if (!show1v1Cards && rBubble != null) rBubble.gameObject.SetActive(false);
            }
            SetEightPlayerLobbyVisible(is8P, s.IsAvAMode);
            if (_bottomDockRect != null) _bottomDockRect.gameObject.SetActive(!s.IsAvAMode);
            if (_aboveShopRect != null) _aboveShopRect.gameObject.SetActive(!s.IsAvAMode);
            if (_aboveShopShadowRect != null) _aboveShopShadowRect.gameObject.SetActive(!s.IsAvAMode);
            if (_traitBarRect != null) _traitBarRect.gameObject.SetActive(!s.IsAvAMode);
            if (_statsRootRect != null) _statsRootRect.gameObject.SetActive(!s.IsAvAMode && !is8P);
            bool showHumanTop = !s.IsAvAMode;
            if (_topHpDotObj != null) _topHpDotObj.SetActive(showHumanTop);
            if (_topHpLabelObj != null) _topHpLabelObj.SetActive(showHumanTop);
            if (_hpText != null) _hpText.gameObject.SetActive(showHumanTop);
            if (_topHpTrackObj != null) _topHpTrackObj.SetActive(showHumanTop);
            if (_topDeployDotObj != null) _topDeployDotObj.SetActive(showHumanTop);
            if (_topDeployLabelObj != null) _topDeployLabelObj.SetActive(showHumanTop);
            if (_topDeployTextObj != null) _topDeployTextObj.SetActive(showHumanTop);
            if (_modePillObj != null) _modePillObj.SetActive(!s.IsAvAMode);
            if (_muteBtnRect != null) _muteBtnRect.anchoredPosition = new Vector2(s.IsAvAMode ? 142f : 306f, 0f);
            if (_topAvASpectatorText != null)
            {
                _topAvASpectatorText.gameObject.SetActive(s.IsAvAMode);
                if (s.IsAvAMode)
                {
                    _topAvASpectatorText.text = s.IsEightPlayerLobby
                        ? (s.UncappedStacksMode ? "循环竞猜模式 · 无上限" : "循环竞猜模式")
                        : (s.UncappedStacksMode ? "1v1 竞猜模式 · 无上限" : "1v1 竞猜模式");
                }
            }
            _phaseText.text = s.IsCombatPhase ? "交战阶段" : "备战部署";
            if (s.IsCombatPhase)
            {
                _phasePillBg.color = new Color(0.56f, 0.14f, 0.18f, 0.88f);
                if (_phaseBorder != null) _phaseBorder.color = new Color(0.98f, 0.44f, 0.48f, 0.82f);
                if (_phaseDot != null) _phaseDot.color = new Color(1.00f, 0.42f, 0.44f, 1f);
            }
            else
            {
                _phasePillBg.color = new Color(0.09f, 0.34f, 0.44f, 0.86f);
                if (_phaseBorder != null) _phaseBorder.color = new Color(0.42f, 0.88f, 1.00f, 0.72f);
                if (_phaseDot != null) _phaseDot.color = new Color(0.42f, 0.94f, 1.00f, 1f);
            }

            _hpText.text = $"{s.PlayerHp}";
            Color hpCol = s.PlayerHp > 60
                ? new Color(0.40f, 0.96f, 0.62f)
                : (s.PlayerHp > 30 ? new Color(0.99f, 0.80f, 0.24f) : new Color(0.99f, 0.38f, 0.40f));
            _hpRestColor = hpCol;
            if (_hpShakeTimer <= 0f) _hpText.color = hpCol;
            if (_hpBarFill != null)
            {
                float hpRatio = s.MaxPlayerHp > 0 ? Mathf.Clamp01((float)s.PlayerHp / s.MaxPlayerHp) : 1f;
                _hpTargetRatio = hpRatio;
                _hpBarFill.rectTransform.anchorMax = new Vector2(hpRatio, 1f);
                _hpBarFill.color = hpCol;
                if (hpRatio > _hpGhostRatio)
                {
                    _hpGhostRatio = hpRatio;
                    if (_hpBarGhostFill != null) _hpBarGhostFill.rectTransform.anchorMax = new Vector2(_hpGhostRatio, 1f);
                }
            }

            _deployTopText.text = $"{s.DeployedPop} / {s.MaxPop}";
            bool hasOpenSlot = s.DeployedPop < s.MaxPop;
            _deployTopText.color = hasOpenSlot ? new Color(0.42f, 0.92f, 1f) : new Color(0.88f, 0.94f, 1f);
            if (_deployDot != null) _deployDot.color = hasOpenSlot ? new Color(0.36f, 0.92f, 1f, 1f) : new Color(0.55f, 0.68f, 0.82f, 0.85f);

            // Speed toggle styling (1× slate / 2× amber / 4× vivid orange)
            if (s.SpeedMult >= 3.5f)
            {
                _speedText.text = "»» 4× 速";
                _speedText.color = new Color(1.00f, 0.94f, 0.72f);
                if (_speedBtnBg != null) _speedBtnBg.color = new Color(0.76f, 0.32f, 0.10f, 0.96f);
                if (_speedBtnBorder != null) _speedBtnBorder.color = new Color(1.00f, 0.72f, 0.28f, 0.92f);
            }
            else if (s.SpeedMult >= 1.5f)
            {
                _speedText.text = "» 2× 速";
                _speedText.color = new Color(1.00f, 0.92f, 0.56f);
                if (_speedBtnBg != null) _speedBtnBg.color = new Color(0.48f, 0.34f, 0.10f, 0.95f);
                if (_speedBtnBorder != null) _speedBtnBorder.color = new Color(0.98f, 0.78f, 0.26f, 0.86f);
            }
            else
            {
                _speedText.text = "▶ 1× 速";
                _speedText.color = new Color(0.92f, 0.86f, 0.44f);
                if (_speedBtnBg != null) _speedBtnBg.color = new Color(0.14f, 0.20f, 0.28f, 0.95f);
                if (_speedBtnBorder != null) _speedBtnBorder.color = new Color(0.65f, 0.78f, 0.92f, 0.48f);
            }

            _noticeText.text = s.StatusNotice ?? "";
            _hasNotice = !string.IsNullOrEmpty(s.StatusNotice);
            ApplyToastVisibility();

            if (s.IsCombatPhase)
            {
                _readyBtnBg.color = new Color(0.20f, 0.26f, 0.34f, 0.90f);
                if (_readyBtnBorder != null) _readyBtnBorder.color = new Color(0.88f, 0.62f, 0.28f, 0.55f);
                if (_readyAccent != null) _readyAccent.color = new Color(0.96f, 0.62f, 0.22f, 0.92f);
                _readyBtnText.text = "交战中...";
                SetAnchoredRect(_readyBtnText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(4f, 0f), new Vector2(-18f, 0f));
                if (_readyKeycapObj != null) _readyKeycapObj.SetActive(false);
                UpdateTimerOnly(s.PhaseTimeRemaining, s.PhaseTimeTotal, true);
            }
            else
            {
                _readyBtnBg.color = new Color(0.06f, 0.38f, 0.34f, 0.96f);
                if (_readyBtnBorder != null) _readyBtnBorder.color = new Color(0.28f, 0.88f, 0.76f, 0.74f);
                if (_readyAccent != null) _readyAccent.color = new Color(0.32f, 0.96f, 0.82f, 1f);
                _readyBtnText.text = "开始战斗";
                SetAnchoredRect(_readyBtnText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-10f, 0f), new Vector2(-36f, 0f));
                if (_readyKeycapObj != null) _readyKeycapObj.SetActive(true);
                UpdateTimerOnly(s.PhaseTimeRemaining, s.PhaseTimeTotal, false);
            }

            int rem = Mathf.Max(0, s.MaxPop - s.DeployedPop);
            if (_remCountText != null)
            {
                _remCountText.text = $"{rem}";
                _remCountText.color = rem > 0 ? new Color(0.42f, 0.94f, 1f) : new Color(0.84f, 0.90f, 0.96f);
            }
            if (_remDot != null)
            {
                _remDot.color = rem > 0 ? new Color(0.38f, 0.92f, 1f, 1f) : new Color(0.52f, 0.62f, 0.74f, 0.75f);
            }
            _remainingDeployText.color = rem > 0 ? new Color(0.88f, 0.97f, 1f) : new Color(0.76f, 0.84f, 0.92f);

            // Freeze & Refresh dynamic states
            if (s.ShopFrozen)
            {
                _freezeBtnBg.color = new Color(0.14f, 0.56f, 0.78f, 0.98f);
                if (_freezeBtnBorder != null) _freezeBtnBorder.color = new Color(0.62f, 0.94f, 1.00f, 0.95f);
                _freezeBtnText.text = "❄ 已冻结";
            }
            else
            {
                _freezeBtnBg.color = new Color(0.09f, 0.28f, 0.40f, 0.94f);
                if (_freezeBtnBorder != null) _freezeBtnBorder.color = new Color(0.38f, 0.78f, 0.96f, 0.62f);
                _freezeBtnText.text = "❄ 冻结";
            }
            bool canAffordRefresh = s.NextRefreshFree || s.Gold >= s.RefreshCost;
            if (s.NextRefreshFree)
            {
                if (_refreshBtnBg != null) _refreshBtnBg.color = new Color(0.14f, 0.64f, 0.42f, 0.98f);
                if (_refreshBtnBorder != null) _refreshBtnBorder.color = new Color(0.62f, 1.00f, 0.78f, 0.96f);
                if (_refreshCostText != null)
                {
                    _refreshCostText.text = "FREE";
                    _refreshCostText.color = new Color(0.86f, 1.00f, 0.60f);
                }
            }
            else
            {
                if (_refreshBtnBg != null) _refreshBtnBg.color = canAffordRefresh ? new Color(0.78f, 0.60f, 0.20f, 0.96f) : new Color(0.32f, 0.26f, 0.14f, 0.85f);
                if (_refreshBtnBorder != null) _refreshBtnBorder.color = canAffordRefresh ? new Color(0.96f, 0.84f, 0.46f, 0.82f) : new Color(0.64f, 0.52f, 0.28f, 0.42f);
                if (_refreshCostText != null)
                {
                    _refreshCostText.text = s.MiracleFreeChancePct > 0f ? $"{s.RefreshCost}金·{s.MiracleFreeChancePct:0}%" : $"{s.RefreshCost}金";
                    _refreshCostText.color = canAffordRefresh ? new Color(0.98f, 0.84f, 0.38f) : new Color(1f, 0.46f, 0.44f);
                }
            }

            // Level & XP
            _levelRomanText.text = s.Level >= 1 && s.Level < RomanNumerals.Length ? RomanNumerals[s.Level] : $"{s.Level}";
            if (s.XpToNext > 0)
            {
                bool canAffordXp = s.Gold >= s.XpBuyCost;
                _xpText.text = $"XP {s.Xp} / {s.XpToNext}";
                _xpBarFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01((float)s.Xp / s.XpToNext), 1f);
                _buyXpBtn.interactable = canAffordXp;
                _buyXpCostText.text = "▲ 升级";
                if (_buyXpCostBadgeObj != null) _buyXpCostBadgeObj.SetActive(true);
                if (_buyXpCostBadgeText != null)
                {
                    _buyXpCostBadgeText.text = $"{s.XpBuyCost}金";
                    _buyXpCostBadgeText.color = canAffordXp ? new Color(0.99f, 0.82f, 0.24f) : new Color(1f, 0.46f, 0.44f);
                }
                if (_buyXpKeycapObj != null) _buyXpKeycapObj.SetActive(true);
                if (_buyXpBg != null) _buyXpBg.color = canAffordXp ? new Color(0.10f, 0.34f, 0.48f, 0.96f) : new Color(0.12f, 0.18f, 0.24f, 0.78f);
                if (_buyXpBorder != null) _buyXpBorder.color = canAffordXp ? new Color(0.38f, 0.84f, 1.00f, 0.72f) : new Color(0.42f, 0.50f, 0.60f, 0.35f);
            }
            else
            {
                _xpText.text = "已满级 MAX";
                _xpBarFill.rectTransform.anchorMax = new Vector2(1f, 1f);
                _buyXpBtn.interactable = false;
                _buyXpCostText.text = "已满级";
                if (_buyXpCostBadgeObj != null) _buyXpCostBadgeObj.SetActive(false);
                if (_buyXpKeycapObj != null) _buyXpKeycapObj.SetActive(false);
                if (_buyXpBg != null) _buyXpBg.color = new Color(0.14f, 0.20f, 0.26f, 0.70f);
                if (_buyXpBorder != null) _buyXpBorder.color = new Color(0.95f, 0.78f, 0.28f, 0.45f);
            }

            if (s.CostOdds != null && s.CostOdds.Length >= 5 && _oddsValueTexts != null)
            {
                for (int c = 0; c < 5; c++)
                {
                    int pct = s.CostOdds[c];
                    _oddsValueTexts[c].text = $"{pct}%";
                    _oddsValueTexts[c].color = pct > 0 ? new Color(0.94f, 0.97f, 1f) : new Color(0.42f, 0.48f, 0.56f);
                }
            }

            // Gold & 5 Interest Pips
            _goldText.text = $"{s.Gold}";
            int interest = Mathf.Min(5, s.Gold / 10);
            if (_incomePillText != null) _incomePillText.text = $"+{5 + interest}/回";
            if (_interestValText != null) _interestValText.text = $"+{interest}";
            if (_interestPips != null)
            {
                for (int p = 0; p < _interestPips.Length; p++)
                {
                    _interestPips[p].color = p < interest
                        ? new Color(1.00f, 0.80f, 0.20f, 1f)
                        : new Color(0.18f, 0.23f, 0.30f, 0.82f);
                }
            }

            // Dynamic Sell Tactical Pad
            if (s.HasSelectedUnit || s.IsDraggingUnit)
            {
                _sellZoneBg.color = new Color(0.46f, 0.11f, 0.15f, 0.94f);
                if (_sellZoneBorder != null) _sellZoneBorder.color = new Color(0.99f, 0.42f, 0.46f, 0.92f);
                if (_sellZoneTitleText != null)
                {
                    _sellZoneTitleText.text = s.IsDraggingUnit ? "松手立即出售" : "点击出售单位";
                    _sellZoneTitleText.color = Color.white;
                }
                _sellZoneText.text = s.SelectedUnitLabel;
                _sellZoneText.color = new Color(1f, 0.92f, 0.92f);
                SetAnchoredRect(_sellZoneText.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(200f, 26f));
                if (_sellZoneRefundBadge != null) _sellZoneRefundBadge.SetActive(true);
                if (_sellZoneRefundText != null) _sellZoneRefundText.text = $"+{s.SelectedUnitSellValue} 金币";
            }
            else
            {
                _sellZoneBg.color = new Color(0.04f, 0.07f, 0.11f, 0.78f);
                if (_sellZoneBorder != null) _sellZoneBorder.color = new Color(1f, 1f, 1f, 0.16f);
                if (_sellZoneTitleText != null)
                {
                    _sellZoneTitleText.text = "战术布阵 / 出售";
                    _sellZoneTitleText.color = new Color(0.84f, 0.90f, 0.98f);
                }
                _sellZoneText.text = "左半场 8×10 格位拖拽部署\n拖至此区或点选后出售";
                _sellZoneText.color = new Color(0.66f, 0.76f, 0.88f);
                SetAnchoredRect(_sellZoneText.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(200f, 44f));
                if (_sellZoneRefundBadge != null) _sellZoneRefundBadge.SetActive(false);
            }

            // Update active trait lookup before rendering shop cards so cards can highlight active traits
            _activeTraitsByName.Clear();
            if (s.Traits != null)
            {
                for (int i = 0; i < s.Traits.Count; i++)
                {
                    var tr = s.Traits[i];
                    if (tr != null && tr.Def != null) _activeTraitsByName[tr.Def.Name] = tr;
                }
            }

            // Refresh 5 shop cards
            for (int i = 0; i < 5; i++)
            {
                var w = _shopWidgets[i];
                var snap = (s.ShopCards != null && i < s.ShopCards.Length) ? s.ShopCards[i] : null;
                if (snap == null || snap.Unit == null)
                {
                    w.CurrentUnit = null;
                    w.CurrentPurchased = false;
                    if (_hoveredShopSlot == i)
                    {
                        _hoveredShopSlot = -1;
                        if (_unitTooltipRoot != null) _unitTooltipRoot.SetActive(false);
                    }
                    w.Root.SetActive(false);
                    continue;
                }
                w.Root.SetActive(true);
                var u = snap.Unit;
                w.CurrentUnit = u;
                w.CurrentPurchased = snap.Purchased;
                if (_hoveredShopSlot == i && snap.Purchased)
                {
                    _hoveredShopSlot = -1;
                    if (_unitTooltipRoot != null) _unitTooltipRoot.SetActive(false);
                }

                Color costCol = GetCostColor(u.cost);
                bool canBuy = snap.CanAffordable && !snap.Purchased;
                w.FrameBg.color = canBuy ? new Color(costCol.r, costCol.g, costCol.b, 0.80f) : new Color(0.38f, 0.46f, 0.56f, 0.36f);
                if (w.TopLedBar != null)
                {
                    w.TopLedBar.color = canBuy ? new Color(costCol.r, costCol.g, costCol.b, 0.96f) : new Color(0.38f, 0.46f, 0.56f, 0.40f);
                }
                var headerCol = Color.Lerp(new Color(0.06f, 0.09f, 0.14f), costCol, canBuy ? 0.30f : 0.10f);
                headerCol.a = 0.88f;
                w.HeaderBg.color = headerCol;
                w.AvatarFrame.color = canBuy ? new Color(costCol.r, costCol.g, costCol.b, 0.82f) : new Color(0.38f, 0.46f, 0.56f, 0.42f);
                var footCol = Color.Lerp(new Color(0.032f, 0.048f, 0.078f, 0.92f), costCol, canBuy ? 0.16f : 0.04f);
                footCol.a = 0.90f;
                w.FooterBg.color = footCol;
                w.GlowImg.color = canBuy ? new Color(costCol.r, costCol.g, costCol.b, 0.22f) : new Color(0f, 0f, 0f, 0f);
                w.GoldCostText.color = snap.IsDiscounted
                    ? new Color(0.26f, 0.92f, 1.00f)
                    : (snap.CanAffordable ? new Color(0.96f, 0.82f, 0.38f) : new Color(1f, 0.45f, 0.42f));
                w.RomanCostText.text = u.cost >= 1 && u.cost < RomanNumerals.Length ? RomanNumerals[u.cost] : $"{u.cost}";
                w.GoldCostText.text = $"{snap.EffectiveCost} 金";
                w.NameText.text = u.name;

                CollectUnitTraits(u, _traitScratch);
                int tCount = _traitScratch.Count;
                float chipH = tCount <= 2 ? 25f : (tCount == 3 ? 22f : 18.5f);
                float chipGap = tCount <= 2 ? 5f : (tCount == 3 ? 4f : 2f);
                float topPad = tCount <= 2 ? 4f : (tCount == 3 ? 2f : 0f);
                int chipFont = tCount <= 2 ? 13 : (tCount == 3 ? 12 : 11);

                for (int c = 0; c < w.TraitChips.Length; c++)
                {
                    var chip = w.TraitChips[c];
                    if (c >= tCount)
                    {
                        chip.Root.SetActive(false);
                        continue;
                    }
                    chip.Root.SetActive(true);
                    chip.Rect.anchorMin = new Vector2(0f, 1f);
                    chip.Rect.anchorMax = new Vector2(1f, 1f);
                    chip.Rect.pivot = new Vector2(0.5f, 1f);
                    chip.Rect.anchoredPosition = new Vector2(0f, -(topPad + c * (chipH + chipGap)));
                    chip.Rect.sizeDelta = new Vector2(0f, chipH);
                    chip.Label.fontSize = chipFont;
                    StyleTraitChip(chip, _traitScratch[c], true);
                }

                Texture2D avTex = GetCachedAvatar(u.avatarResource);
                w.AvatarImg.texture = avTex;
                w.AvatarImg.color = snap.Purchased ? new Color(0.4f, 0.4f, 0.4f, 0.5f) : Color.white;

                if (!snap.Purchased && !snap.HasThreeStar && snap.OwnedTotalCopies > 0)
                {
                    w.UpgradeBadge.SetActive(true);
                    var badgeImg = w.UpgradeBadge.GetComponent<Image>();
                    if (snap.OwnedTotalCopies >= 8)
                    {
                        if (badgeImg != null) badgeImg.color = new Color(1.00f, 0.80f, 0.16f, 0.98f);
                        w.UpgradeBadgeText.text = $"已有 {snap.OwnedTotalCopies}只·升3★";
                    }
                    else if (snap.OwnedOneStarCount >= 2)
                    {
                        if (badgeImg != null) badgeImg.color = new Color(0.95f, 0.65f, 0.12f, 0.96f);
                        w.UpgradeBadgeText.text = $"已有 {snap.OwnedTotalCopies}只·升2★";
                    }
                    else
                    {
                        if (badgeImg != null) badgeImg.color = new Color(0.32f, 0.78f, 0.96f, 0.95f);
                        w.UpgradeBadgeText.text = $"已有 {snap.OwnedTotalCopies}只";
                    }
                }
                else
                {
                    w.UpgradeBadge.SetActive(false);
                }

                w.SoldOverlay.SetActive(snap.Purchased);
                w.Button.interactable = !snap.Purchased;
            }

            RefreshTraitCircles(s.Traits);

            if (s.GameEnded)
            {
                _endOverlay.SetActive(true);
                if (s.IsAvAMode)
                {
                    _endTitleText.text = s.IsEightPlayerLobby
                        ? (s.Victory ? "循环竞猜盈利收官！" : "循环竞猜惜败")
                        : (s.Victory ? "1v1 竞猜盈利收官！" : "1v1 竞猜惜败");
                    _endTitleText.color = s.Victory ? new Color(1.00f, 0.84f, 0.26f) : new Color(0.98f, 0.44f, 0.42f);
                    if (_endAccentBar != null) _endAccentBar.color = s.Victory ? new Color(1.00f, 0.82f, 0.24f, 1f) : new Color(0.96f, 0.34f, 0.38f, 1f);
                    _endSubText.text = s.AvAEndSummary ?? $"冠军：{s.AvAWinnerLabel}";
                }
                else if (s.IsPvAMode && s.IsEightPlayerLobby)
                {
                    int rank = s.LobbyFinalPlacement > 0 ? s.LobbyFinalPlacement : (s.Victory ? 1 : 8);
                    _endTitleText.text = rank == 1 ? "8人循环赛 · 吃鸡大捷！" : (rank <= 4 ? $"第 {rank} 名 · 成功吃分！" : $"第 {rank} 名 · 遗憾出局");
                    _endTitleText.color = rank == 1 ? new Color(1.00f, 0.84f, 0.26f) : (rank <= 4 ? new Color(0.28f, 0.94f, 0.72f) : new Color(0.98f, 0.40f, 0.44f));
                    if (_endAccentBar != null) _endAccentBar.color = _endTitleText.color;
                    _endSubText.text = $"止步于 {StrongholdTraitCatalog.FormatRoundLabel(s.Round)} 回合（8人共享卡池循环赛）";
                }
                else if (s.IsPvAMode)
                {
                    string opp = string.IsNullOrEmpty(s.PvAOpponentLabel) ? "AI 对手" : s.PvAOpponentLabel;
                    _endTitleText.text = s.Victory ? "PvA 对决大捷！" : "PvA 遗憾落败";
                    _endTitleText.color = s.Victory ? new Color(1.00f, 0.84f, 0.26f) : new Color(0.98f, 0.38f, 0.42f);
                    if (_endAccentBar != null) _endAccentBar.color = s.Victory ? new Color(1.00f, 0.82f, 0.24f, 1f) : new Color(0.96f, 0.34f, 0.38f, 1f);
                    _endSubText.text = s.Victory
                        ? $"你在第 {StrongholdTraitCatalog.FormatRoundLabel(s.Round)} 回合淘汰了 {opp}！"
                        : $"你在第 {StrongholdTraitCatalog.FormatRoundLabel(s.Round)} 回合被 {opp} 淘汰。";
                }
                else
                {
                    _endTitleText.text = s.Victory ? "卫戍防线大捷 (6-8)" : "防线失守";
                    _endTitleText.color = s.Victory ? new Color(1.00f, 0.84f, 0.26f) : new Color(0.98f, 0.38f, 0.42f);
                    if (_endAccentBar != null) _endAccentBar.color = s.Victory ? new Color(1.00f, 0.82f, 0.24f, 1f) : new Color(0.96f, 0.34f, 0.38f, 1f);
                    _endSubText.text = s.Victory
                        ? $"已击退全部 6-8 强敌！（{activeDiff.Name} · {activeModePrefix}）"
                        : $"止步于 {StrongholdTraitCatalog.FormatRoundLabel(s.Round)} 回合（{activeDiff.Name} · {activeModePrefix}）";
                }
            }
            else
            {
                _endOverlay.SetActive(false);
            }
        }

        private string _lastTraitSignature = "";

        private void BuildCombatStatsPanel(Transform root)
        {
            var panel = new GameObject("CombatStatsPanel");
            panel.transform.SetParent(root, false);
            _statsRootRect = panel.AddComponent<RectTransform>();
            _statsRootRect.anchorMin = new Vector2(1f, 1f);
            _statsRootRect.anchorMax = new Vector2(1f, 1f);
            _statsRootRect.pivot = new Vector2(1f, 1f);
            _statsRootRect.anchoredPosition = new Vector2(-16f, -68f);
            _statsRootRect.sizeDelta = new Vector2(306f, 512f);
            _statsRestPos = _statsRootRect.anchoredPosition;

            AddSoftShadowChild(panel, new Color(0f, 0f, 0f, 0.36f), -6f);

            var bg = CreatePanel(panel.transform, "GlassBg", new Color(0.032f, 0.048f, 0.080f, 0.74f), 10f);
            StretchFull(bg);
            bg.GetComponent<Image>().raycastTarget = true;
            AddGlassBorder(bg, new Color(0.56f, 0.74f, 0.92f, 0.24f), 10f);

            var topHl = CreateFlatPanel(bg.transform, "TopHighlight", new Color(0.24f, 0.82f, 1.00f, 0.48f));
            topHl.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(topHl, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(-24f, 2f));

            // Header (40px)
            var header = new GameObject("Header");
            header.transform.SetParent(panel.transform, false);
            SetAnchoredRect(header, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 40f));

            var accent = CreatePanel(header.transform, "Accent", new Color(0.24f, 0.82f, 1.00f, 1f), 2f);
            accent.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(accent, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(4f, 18f));

            var title = CreateText(header.transform, "Title", "战场排行", 16, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(title.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(78f, 28f));
            AddTextShadow(title);

            var statusPill = CreatePanel(header.transform, "StatusPill", new Color(0.14f, 0.22f, 0.30f, 0.75f), 10f);
            statusPill.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(statusPill, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(102f, 0f), new Vector2(62f, 20f));
            AddGlassBorder(statusPill, new Color(1f, 1f, 1f, 0.18f), 10f);
            _statsStatusBg = statusPill.GetComponent<Image>();
            _statsStatusText = CreateText(statusPill.transform, "StatusText", "待战", 11, new Color(0.84f, 0.90f, 0.98f), TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(_statsStatusText.gameObject);

            var collapseBtn = CreateButton(header.transform, "CollapseBtn", "−", new Color(0.12f, 0.17f, 0.24f, 0.70f), new Color(0.86f, 0.92f, 1f), 16, FontStyle.Bold);
            SetAnchoredRect(collapseBtn.gameObject, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-10f, 0f), new Vector2(26f, 24f));
            _statsCollapseText = collapseBtn.GetComponentInChildren<Text>();
            collapseBtn.onClick.AddListener(ToggleStatsCollapsed);

            // Header divider
            var headerDiv = CreateFlatPanel(panel.transform, "HeaderDivider", new Color(1f, 1f, 1f, 0.12f));
            headerDiv.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(headerDiv, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(-20f, 1f));

            // Body
            _statsBody = new GameObject("StatsBody");
            _statsBody.transform.SetParent(panel.transform, false);
            var bodyRt = _statsBody.AddComponent<RectTransform>();
            bodyRt.anchorMin = Vector2.zero;
            bodyRt.anchorMax = Vector2.one;
            bodyRt.offsetMin = Vector2.zero;
            bodyRt.offsetMax = new Vector2(0f, -42f);

            // Segmented control track: 输出 / 承伤
            var segTrack = CreatePanel(_statsBody.transform, "SegTrack", new Color(0.02f, 0.04f, 0.07f, 0.56f), 8f);
            segTrack.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(segTrack, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(10f, -4f), new Vector2(214f, 30f));
            AddGlassBorder(segTrack, new Color(1f, 1f, 1f, 0.10f), 8f);

            var dmgBtn = CreateButton(segTrack.transform, "TabDamageBtn", "输出", new Color(0.90f, 0.50f, 0.12f, 0.90f), Color.white, 13, FontStyle.Bold);
            SetAnchoredRect(dmgBtn.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(2f, 0f), new Vector2(103f, 26f));
            _tabDmgBg = dmgBtn.GetComponent<Image>();
            _tabDmgBorder = dmgBtn.transform.Find("GlassBorder")?.GetComponent<Image>();
            _tabDmgText = dmgBtn.GetComponentInChildren<Text>();
            dmgBtn.onClick.AddListener(() => SetStatsMetric(false));

            var takenBtn = CreateButton(segTrack.transform, "TabTakenBtn", "承伤", new Color(0.10f, 0.14f, 0.20f, 0.40f), new Color(0.76f, 0.84f, 0.94f), 13, FontStyle.Bold);
            SetAnchoredRect(takenBtn.gameObject, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-2f, 0f), new Vector2(103f, 26f));
            _tabTakenBg = takenBtn.GetComponent<Image>();
            _tabTakenBorder = takenBtn.transform.Find("GlassBorder")?.GetComponent<Image>();
            _tabTakenText = takenBtn.GetComponentInChildren<Text>();
            takenBtn.onClick.AddListener(() => SetStatsMetric(true));

            var teamBtn = CreateButton(_statsBody.transform, "TeamFilterBtn", "", new Color(0.10f, 0.16f, 0.24f, 0.78f), new Color(0.86f, 0.92f, 1f), 12, FontStyle.Bold);
            SetAnchoredRect(teamBtn.gameObject, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-10f, -4f), new Vector2(68f, 30f));
            _teamFilterBg = teamBtn.GetComponent<Image>();
            var teamDotObj = new GameObject("TeamDot");
            teamDotObj.transform.SetParent(teamBtn.transform, false);
            SetAnchoredRect(teamDotObj, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(7f, 7f));
            _teamFilterDot = teamDotObj.AddComponent<Image>();
            _teamFilterDot.sprite = _circleSprite;
            _teamFilterDot.color = new Color(0.92f, 0.94f, 0.98f, 0.9f);
            _teamFilterDot.raycastTarget = false;
            _teamFilterText = teamBtn.GetComponentInChildren<Text>();
            SetAnchoredRect(_teamFilterText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(6f, 0f), new Vector2(-14f, 0f));
            _teamFilterText.text = "双方";
            teamBtn.onClick.AddListener(CycleStatsTeamFilter);

            // Recessed inner tray
            var tray = CreatePanel(_statsBody.transform, "StatsTray", new Color(0.02f, 0.04f, 0.07f, 0.36f), 10f);
            var trt = tray.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(10f, 10f);
            trt.offsetMax = new Vector2(-10f, -38f);
            tray.GetComponent<Image>().raycastTarget = false;
            AddGlassBorder(tray, new Color(1f, 1f, 1f, 0.10f), 10f);

            var emptyTxt = CreateText(tray.transform, "EmptyText", "开战后实时统计输出 / 承伤排行", 13, new Color(0.62f, 0.70f, 0.80f), TextAnchor.MiddleCenter, FontStyle.Normal);
            SetAnchoredRect(emptyTxt.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(256f, 64f));
            _statsEmptyTextObj = emptyTxt.gameObject;

            for (int i = 0; i < MaxStatRows; i++)
            {
                _statRows[i] = CreateStatRowWidget(tray.transform, i);
                _statRows[i].Root.SetActive(false);
            }

            RedrawCombatStats();
        }

        private StatRowWidgets CreateStatRowWidget(Transform parent, int index)
        {
            var row = new GameObject($"StatRow_{index}");
            row.transform.SetParent(parent, false);
            SetAnchoredRect(row, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f - index * 41f), new Vector2(272f, 38f));

            var rankTxt = CreateText(row.transform, "Rank", $"{index + 1}", 13, new Color(0.75f, 0.82f, 0.90f), TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(rankTxt.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(20f, 30f));

            var avatarFrame = CreatePanel(row.transform, "AvatarFrame", new Color(0.14f, 0.72f, 0.98f, 0.90f), 7f);
            avatarFrame.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(avatarFrame, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(30f, 30f));

            var avatarMask = CreatePanel(avatarFrame.transform, "AvatarMask", new Color(0.04f, 0.06f, 0.09f, 0.82f), 5f);
            var amrt = avatarMask.GetComponent<RectTransform>();
            amrt.anchorMin = Vector2.zero;
            amrt.anchorMax = Vector2.one;
            amrt.offsetMin = new Vector2(2f, 2f);
            amrt.offsetMax = new Vector2(-2f, -2f);
            avatarMask.GetComponent<Image>().raycastTarget = false;
            avatarMask.AddComponent<Mask>().showMaskGraphic = true;

            var fbChar = CreateText(avatarMask.transform, "Fallback", "", 13, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(fbChar.gameObject);

            var avatarObj = new GameObject("Avatar");
            avatarObj.transform.SetParent(avatarMask.transform, false);
            StretchFull(avatarObj);
            var rawImg = avatarObj.AddComponent<RawImage>();
            rawImg.color = Color.white;
            rawImg.raycastTarget = false;

            var nameTxt = CreateText(row.transform, "Name", "", 13, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetAnchoredRect(nameTxt.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(58f, -2f), new Vector2(144f, 20f));
            AddTextShadow(nameTxt);

            var valTxt = CreateText(row.transform, "Value", "0", 13, Color.white, TextAnchor.MiddleRight, FontStyle.Bold);
            SetAnchoredRect(valTxt.gameObject, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-2f, -2f), new Vector2(68f, 20f));
            AddTextShadow(valTxt);

            var barBg = CreatePanel(row.transform, "BarTrack", new Color(0.03f, 0.05f, 0.08f, 0.78f), 4f);
            barBg.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(barBg, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(28f, 5f), new Vector2(-60f, 8f));

            var barFill = CreatePanel(barBg.transform, "BarFill", new Color(0.14f, 0.72f, 0.98f, 1f), 4f);
            barFill.GetComponent<Image>().raycastTarget = false;
            var bfrt = barFill.GetComponent<RectTransform>();
            bfrt.anchorMin = Vector2.zero;
            bfrt.anchorMax = new Vector2(0.5f, 1f);
            bfrt.offsetMin = Vector2.zero;
            bfrt.offsetMax = Vector2.zero;

            return new StatRowWidgets
            {
                Root = row,
                RankText = rankTxt,
                AvatarFrame = avatarFrame.GetComponent<Image>(),
                AvatarImg = rawImg,
                FallbackChar = fbChar,
                NameText = nameTxt,
                ValueText = valTxt,
                BarFill = barFill.GetComponent<Image>(),
            };
        }

        public void RefreshCombatStats(List<CombatStatEntry> entries, bool isLive, int round, bool isShowcase)
        {
            EnsureBuilt();
            _cachedStats.Clear();
            if (entries != null)
            {
                for (int i = 0; i < entries.Count; i++) _cachedStats.Add(entries[i]);
            }
            _statsIsLive = isLive;
            _statsRound = round;
            _statsShowcase = isShowcase;
            RedrawCombatStats();
        }

        public void SetStatsMetric(bool showTaken)
        {
            _statsShowTaken = showTaken;
            RedrawCombatStats();
        }

        public void SetStatsTeamFilter(int filterMode)
        {
            _statsTeamFilter = ((filterMode % 3) + 3) % 3;
            RedrawCombatStats();
        }

        private void CycleStatsTeamFilter()
        {
            SetStatsTeamFilter(_statsTeamFilter + 1);
        }

        private void ToggleStatsCollapsed()
        {
            _statsCollapsed = !_statsCollapsed;
            if (_statsBody != null) _statsBody.SetActive(!_statsCollapsed);
            if (_statsRootRect != null) _statsRootRect.sizeDelta = new Vector2(306f, _statsCollapsed ? 42f : 512f);
            if (_statsCollapseText != null) _statsCollapseText.text = _statsCollapsed ? "+" : "−";
        }

        private Texture2D GetCachedAvatar(string res)
        {
            if (string.IsNullOrEmpty(res)) return null;
            if (_avatarCache.TryGetValue(res, out var cached)) return cached;
            var loaded = Resources.Load<Texture2D>(res);
            _avatarCache[res] = loaded;
            return loaded;
        }

        private void RedrawCombatStats()
        {
            if (_tabDmgBg == null || _tabTakenBg == null) return;

            // Tab styling
            _tabDmgBg.color = !_statsShowTaken ? new Color(0.74f, 0.46f, 0.14f, 0.92f) : new Color(0.04f, 0.07f, 0.11f, 0.45f);
            if (_tabDmgBorder != null) _tabDmgBorder.color = !_statsShowTaken ? new Color(0.94f, 0.76f, 0.38f, 0.80f) : new Color(0.56f, 0.74f, 0.92f, 0.08f);
            _tabDmgText.color = !_statsShowTaken ? Color.white : new Color(0.68f, 0.78f, 0.88f);
            _tabTakenBg.color = _statsShowTaken ? new Color(0.09f, 0.48f, 0.68f, 0.92f) : new Color(0.04f, 0.07f, 0.11f, 0.45f);
            if (_tabTakenBorder != null) _tabTakenBorder.color = _statsShowTaken ? new Color(0.32f, 0.84f, 1.00f, 0.84f) : new Color(0.56f, 0.74f, 0.92f, 0.08f);
            _tabTakenText.color = _statsShowTaken ? Color.white : new Color(0.68f, 0.78f, 0.88f);

            if (_teamFilterText != null)
            {
                _teamFilterText.text = _statsTeamFilter == 0 ? "双方" : (_statsTeamFilter == 1 ? "我方" : "敌方");
                _teamFilterBg.color = _statsTeamFilter == 0
                    ? new Color(0.10f, 0.16f, 0.24f, 0.78f)
                    : (_statsTeamFilter == 1 ? new Color(0.10f, 0.42f, 0.62f, 0.86f) : new Color(0.56f, 0.16f, 0.22f, 0.86f));
                if (_teamFilterDot != null)
                {
                    _teamFilterDot.color = _statsTeamFilter == 0
                        ? new Color(0.92f, 0.94f, 0.98f, 0.90f)
                        : (_statsTeamFilter == 1 ? new Color(0.38f, 0.90f, 1f, 1f) : new Color(1.00f, 0.42f, 0.46f, 1f));
                }
            }

            if (_statsStatusText != null && _statsStatusBg != null)
            {
                if (_statsIsLive)
                {
                    _statsStatusText.text = _statsShowcase ? "演练实时" : "实时";
                    _statsStatusBg.color = _statsShowcase ? new Color(0.32f, 0.26f, 0.62f, 0.86f) : new Color(0.12f, 0.52f, 0.36f, 0.86f);
                    _statsStatusText.color = Color.white;
                }
                else if (_cachedStats.Count > 0)
                {
                    _statsStatusText.text = StrongholdTraitCatalog.FormatRoundLabel(_statsRound);
                    _statsStatusBg.color = new Color(0.18f, 0.26f, 0.36f, 0.80f);
                    _statsStatusText.color = new Color(0.86f, 0.92f, 1f);
                }
                else
                {
                    _statsStatusText.text = "待战";
                    _statsStatusBg.color = new Color(0.14f, 0.20f, 0.28f, 0.68f);
                    _statsStatusText.color = new Color(0.74f, 0.82f, 0.92f);
                }
            }

            _sortedStats.Clear();
            for (int i = 0; i < _cachedStats.Count; i++)
            {
                var c = _cachedStats[i];
                if (_statsTeamFilter == 1 && c.Team != 0) continue;
                if (_statsTeamFilter == 2 && c.Team != 1) continue;
                float v = _statsShowTaken ? c.DamageTaken : c.DamageDealt;
                if (v > 0.5f) _sortedStats.Add(c);
            }

            _sortedStats.Sort((a, b) =>
            {
                float va = _statsShowTaken ? a.DamageTaken : a.DamageDealt;
                float vb = _statsShowTaken ? b.DamageTaken : b.DamageDealt;
                int cmp = vb.CompareTo(va);
                if (cmp != 0) return cmp;
                return a.Uid.CompareTo(b.Uid);
            });

            if (_statsEmptyTextObj != null) _statsEmptyTextObj.SetActive(_sortedStats.Count == 0);

            float maxVal = _sortedStats.Count > 0
                ? Mathf.Max(1f, _statsShowTaken ? _sortedStats[0].DamageTaken : _sortedStats[0].DamageDealt)
                : 1f;

            for (int i = 0; i < MaxStatRows; i++)
            {
                var row = _statRows[i];
                if (row == null) continue;
                if (i >= _sortedStats.Count)
                {
                    row.Root.SetActive(false);
                    continue;
                }

                row.Root.SetActive(true);
                var entry = _sortedStats[i];
                float val = _statsShowTaken ? entry.DamageTaken : entry.DamageDealt;
                float pct = Mathf.Clamp(val / maxVal, 0.04f, 1f);
                bool ally = entry.Team == 0;

                row.RankText.text = $"{i + 1}";
                row.RankText.color = i == 0 ? new Color(1f, 0.82f, 0.24f) : i == 1 ? new Color(0.84f, 0.90f, 0.98f) : i == 2 ? new Color(0.90f, 0.60f, 0.34f) : new Color(0.62f, 0.70f, 0.80f);

                Color teamAccent = ally ? new Color(0.18f, 0.76f, 0.98f) : new Color(0.96f, 0.34f, 0.38f);
                Color barCol = _statsShowTaken
                    ? (ally ? new Color(0.18f, 0.83f, 0.75f, 0.96f) : new Color(0.98f, 0.44f, 0.52f, 0.96f))
                    : (ally ? new Color(0.14f, 0.72f, 0.98f, 0.96f) : new Color(0.95f, 0.33f, 0.36f, 0.96f));

                float deadAlpha = entry.IsDead ? 0.65f : 1f;
                row.AvatarFrame.color = new Color(teamAccent.r, teamAccent.g, teamAccent.b, entry.IsDead ? 0.45f : 0.92f);

                Texture2D tex = GetCachedAvatar(entry.AvatarResource);
                if (tex != null)
                {
                    row.AvatarImg.enabled = true;
                    row.AvatarImg.texture = tex;
                    row.AvatarImg.color = new Color(1f, 1f, 1f, deadAlpha);
                    row.FallbackChar.text = "";
                }
                else
                {
                    row.AvatarImg.enabled = false;
                    row.AvatarImg.texture = null;
                    string fallback = !string.IsNullOrEmpty(entry.Name) ? entry.Name.Substring(0, 1) : (ally ? "我" : "敌");
                    row.FallbackChar.text = fallback;
                    row.FallbackChar.color = new Color(1f, 1f, 1f, deadAlpha);
                }

                string rawName = string.IsNullOrEmpty(entry.Name) ? "单位" : entry.Name;
                if (rawName.Length > 7) rawName = rawName.Substring(0, 7);
                string starStr = entry.Star >= 3 ? "★★★" : (entry.Star == 2 ? "★★" : "");
                string prefix = _statsTeamFilter == 0 ? (ally ? "[我] " : "[敌] ") : "";
                row.NameText.text = $"{prefix}{rawName}{starStr}";
                row.NameText.color = entry.IsDead
                    ? new Color(0.66f, 0.72f, 0.80f)
                    : (ally ? new Color(0.90f, 0.96f, 1f) : new Color(1f, 0.86f, 0.86f));

                int rounded = Mathf.RoundToInt(val);
                row.ValueText.text = rounded >= 100000 ? $"{val / 10000f:0.0}万" : $"{rounded:N0}";
                row.ValueText.color = new Color(1f, 1f, 1f, deadAlpha);

                row.BarFill.color = new Color(barCol.r, barCol.g, barCol.b, entry.IsDead ? 0.60f : 0.96f);
                var bfrt = row.BarFill.rectTransform;
                bfrt.anchorMax = new Vector2(pct, 1f);
            }
        }

        public void UpdateTimerOnly(float remaining, float total, bool isCombatElapsed = false)
        {
            if (_timerRingFill == null || _timerText == null) return;
            if (isCombatElapsed)
            {
                _timerRingFill.fillAmount = remaining >= 120f ? 1f : Mathf.Clamp01(remaining / 120f);
                _timerRingFill.color = remaining >= 120f ? new Color(0.96f, 0.20f, 0.28f, 1f) : new Color(0.96f, 0.48f, 0.22f, 1f);
                _timerText.text = $"{Mathf.FloorToInt(remaining)}s";
                _timerText.color = remaining >= 120f ? new Color(1f, 0.72f, 0.72f) : Color.white;
                return;
            }
            float t = Mathf.Max(1f, total);
            bool urgent = remaining < 10f;
            _timerRingFill.fillAmount = Mathf.Clamp01(remaining / t);
            _timerRingFill.color = urgent ? new Color(0.98f, 0.28f, 0.32f, 1f) : new Color(0.24f, 0.82f, 1.00f, 1f);
            _timerText.text = $"{Mathf.CeilToInt(Mathf.Max(0f, remaining))}";
            _timerText.color = urgent ? new Color(1f, 0.74f, 0.74f) : Color.white;
        }

        private void RefreshTraitCircles(List<TraitStatusEntry> traits)
        {
            var sb = new System.Text.StringBuilder();
            if (traits != null)
            {
                int maxShow = Mathf.Min(11, traits.Count);
                for (int i = 0; i < maxShow; i++)
                {
                    sb.Append(traits[i].Def.Name)
                      .Append(':').Append(traits[i].Count)
                      .Append(':').Append(traits[i].ActiveTierIndex)
                      .Append(':').Append(traits[i].Stacks).Append(';');
                }
            }
            string sig = sb.ToString();
            if (sig == _lastTraitSignature) return;
            _lastTraitSignature = sig;

            foreach (var go in _traitItems) Destroy(go);
            _traitItems.Clear();

            if (traits == null) return;
            int count = Mathf.Min(11, traits.Count);
            for (int i = 0; i < count; i++)
            {
                var entry = traits[i];
                var item = CreateTraitCircleBadge(_traitBarRoot, entry);
                _traitItems.Add(item);
            }
        }

        private GameObject CreateTraitCircleBadge(Transform parent, TraitStatusEntry entry)
        {
            var root = new GameObject($"TraitCircle_{entry.Def.Name}");
            root.transform.SetParent(parent, false);
            var rt = root.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(74f, 92f);

            bool active = entry.ActiveTierIndex >= 0;
            bool isMaxTier = active && entry.Def.Tiers != null && entry.Def.Tiers.Length >= 2 && entry.ActiveTierIndex >= entry.Def.Tiers.Length - 1;
            Color mintTeal = new Color(0.18f, 0.88f, 0.68f, 1.0f); // #2EE0AD

            if (active)
            {
                var glowObj = new GameObject("Glow");
                glowObj.transform.SetParent(root.transform, false);
                SetAnchoredRect(glowObj, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 3f), new Vector2(68f, 68f));
                var glowImg = glowObj.AddComponent<Image>();
                glowImg.sprite = _circleSprite;
                glowImg.raycastTarget = false;
                glowImg.color = new Color(mintTeal.r, mintTeal.g, mintTeal.b, isMaxTier ? 0.30f : 0.20f);
            }

            // Circle container (outer progress ring + narrow dark gap + inner disc)
            var circleObj = new GameObject("Circle");
            circleObj.transform.SetParent(root.transform, false);
            SetAnchoredRect(circleObj, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -2f), new Vector2(58f, 58f));

            // Outer base ring (dark charcoal)
            var baseRingObj = new GameObject("BaseRing");
            baseRingObj.transform.SetParent(circleObj.transform, false);
            StretchFull(baseRingObj);
            var baseRingImg = baseRingObj.AddComponent<Image>();
            baseRingImg.sprite = _ringSprite;
            baseRingImg.color = new Color(0.28f, 0.34f, 0.40f, 0.72f);
            baseRingImg.raycastTarget = false;

            // Outer progress arc (12 o'clock clockwise mint-teal; full 360° when active)
            var progRingObj = new GameObject("ProgressRing");
            progRingObj.transform.SetParent(circleObj.transform, false);
            StretchFull(progRingObj);
            var progRingImg = progRingObj.AddComponent<Image>();
            progRingImg.sprite = _ringSprite;
            progRingImg.type = Image.Type.Filled;
            progRingImg.fillMethod = Image.FillMethod.Radial360;
            progRingImg.fillOrigin = (int)Image.Origin360.Top;
            progRingImg.fillClockwise = true;
            progRingImg.fillAmount = active ? 1.0f : Mathf.Clamp01(entry.NextThreshold > 0 ? (float)entry.Count / entry.NextThreshold : 0f);
            progRingImg.color = mintTeal;
            progRingImg.raycastTarget = false;

            // Inner circular disc (46x46 leaves narrow dark gap to outer ring)
            var innerObj = new GameObject("InnerDisc");
            innerObj.transform.SetParent(circleObj.transform, false);
            SetAnchoredRect(innerObj, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(46f, 46f));
            var discImg = innerObj.AddComponent<Image>();
            discImg.sprite = _circleSprite;
            if (isMaxTier)
                discImg.color = new Color(0.18f, 0.86f, 0.66f, 0.96f);
            else if (active)
                discImg.color = new Color(0.06f, 0.36f, 0.30f, 0.92f);
            else
                discImg.color = new Color(0.11f, 0.15f, 0.19f, 0.86f);

            // Centered covenant glyph (inverted dark silhouette on max tier)
            var charTxt = CreateText(
                innerObj.transform, "FirstChar", entry.Def.FirstChar, 23,
                isMaxTier ? new Color(0.05f, 0.10f, 0.09f, 0.98f) : (active ? new Color(0.94f, 1.0f, 0.98f) : new Color(0.74f, 0.80f, 0.85f)),
                TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(charTxt.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), Vector2.zero);
            if (!isMaxTier) AddTextShadow(charTxt);

            // 6 o'clock stack count capsule (always visible, supports 4-5+ digit uncapped stacks)
            string stLabel = entry.Stacks >= 100000 ? $"{entry.Stacks / 10000f:0.#}万" : $"{entry.Stacks}";
            float pillW = entry.Stacks >= 10000 ? 54f : (entry.Stacks >= 1000 ? 48f : (entry.Stacks >= 100 ? 40f : (entry.Stacks >= 10 ? 32f : 24f)));
            var stPill = CreatePanel(circleObj.transform, "StackPill", new Color(0.04f, 0.07f, 0.10f, 0.90f), 6f);
            stPill.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(stPill, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 3f), new Vector2(pillW, 17f));
            Color stackCol = entry.Stacks > 0
                ? new Color(0.96f, 0.99f, 0.98f)
                : (active ? new Color(0.86f, 0.92f, 0.90f) : new Color(0.66f, 0.72f, 0.76f));
            var stTxt = CreateText(stPill.transform, "Stacks", stLabel, 13, stackCol, TextAnchor.MiddleCenter, FontStyle.Bold);
            stTxt.resizeTextForBestFit = true;
            stTxt.resizeTextMinSize = 9;
            stTxt.resizeTextMaxSize = 13;
            StretchFull(stTxt.gameObject);

            // Compact top-right unit progress mini-tag
            var cntPill = CreatePanel(circleObj.transform, "CountPill", active ? new Color(0.05f, 0.24f, 0.20f, 0.94f) : new Color(0.08f, 0.11f, 0.16f, 0.88f), 4f);
            cntPill.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(cntPill, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(5f, 3f), new Vector2(28f, 15f));
            AddGlassBorder(cntPill, active ? new Color(mintTeal.r, mintTeal.g, mintTeal.b, 0.75f) : new Color(0.54f, 0.64f, 0.74f, 0.30f), 4f);
            var cntTxt = CreateText(
                cntPill.transform, "Count", $"{entry.Count}/{entry.NextThreshold}", 10,
                active ? new Color(0.74f, 1.0f, 0.92f) : new Color(0.76f, 0.82f, 0.88f),
                TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(cntTxt.gameObject);

            // Trait name label underneath
            var label = CreateText(root.transform, "Label", entry.Def.Name, 13, active ? Color.white : new Color(0.72f, 0.78f, 0.84f), TextAnchor.UpperCenter, active ? FontStyle.Bold : FontStyle.Normal);
            SetAnchoredRect(label.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 2f), new Vector2(76f, 20f));
            AddTextShadow(label);

            var btn = root.AddComponent<Button>();
            btn.targetGraphic = discImg;
            TraitStatusEntry captured = entry;
            btn.onClick.AddListener(() => ToggleTooltip(captured));

            return root;
        }

        public void ShowTraitTooltipExternal(TraitStatusEntry entry)
        {
            if (entry == null) return;
            _activeTooltipTrait = "";
            ToggleTooltip(entry);
        }

        private void ToggleTooltip(TraitStatusEntry entry)
        {
            if (_tooltipPanel.activeSelf && _activeTooltipTrait == entry.Def.Name)
            {
                _tooltipPanel.SetActive(false);
                _activeTooltipTrait = null;
                ApplyToastVisibility();
                return;
            }
            _activeTooltipTrait = entry.Def.Name;
            string tiersStr = string.Join(" / ", entry.Def.Tiers);
            string benchNote = entry.Def.CountsBench ? " · 场下生效" : "";
            _tooltipTitle.text = $"{entry.Def.Name} ({entry.Count}人 · {tiersStr} · {entry.Stacks}层{benchNote})";
            string dyn = string.IsNullOrEmpty(entry.DynamicSummary) ? "" : (entry.DynamicSummary + "\n");
            _tooltipBody.text = dyn + entry.Def.Description;
            _tooltipPanel.SetActive(true);
            ApplyToastVisibility();
        }

        private static Color GetTierRingColor(int tierIdx, Color accent)
        {
            switch (tierIdx)
            {
                case 0: return new Color(0.84f, 0.56f, 0.28f, 1f);
                case 1: return new Color(0.24f, 0.82f, 0.98f, 1f);
                case 2: return new Color(0.82f, 0.45f, 0.99f, 1f);
                default: return Color.Lerp(new Color(1f, 0.82f, 0.22f, 1f), accent, 0.25f);
            }
        }

        private static Color GetCostColor(int cost)
        {
            switch (cost)
            {
                case 1: return new Color(0.54f, 0.64f, 0.76f); // Titanium-Silver
                case 2: return new Color(0.18f, 0.78f, 0.56f); // Tactical Emerald
                case 3: return new Color(0.20f, 0.76f, 0.98f); // Arena Ice-Cyan
                case 4: return new Color(0.66f, 0.42f, 0.98f); // Electric Violet
                default: return new Color(0.92f, 0.74f, 0.30f); // Champagne Gold
            }
        }

        private GameObject CreatePanel(Transform parent, string name, Color color, float radius = 8f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = _roundSprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 16f / Mathf.Max(2f, radius);
            img.color = color;
            return go;
        }

        private GameObject CreateFlatPanel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = _whiteSprite;
            img.color = color;
            return go;
        }

        private static void AddDropShadow(GameObject go, float distance, float alpha)
        {
            var sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, alpha);
            sh.effectDistance = new Vector2(0f, -distance);
        }

        // Soft blurred shadow placed as the first child (behind the parent's own children, in front of its fill if parent has one).
        private Image AddSoftShadowChild(GameObject go, Color color, float offsetY)
        {
            const float margin = 22f;
            var s = new GameObject("SoftShadow");
            s.transform.SetParent(go.transform, false);
            s.transform.SetAsFirstSibling();
            var rt = s.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(-margin, -margin + offsetY);
            rt.offsetMax = new Vector2(margin, margin + offsetY);
            var img = s.AddComponent<Image>();
            img.sprite = _softShadowSprite;
            img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        // Soft shadow inserted right behind an already-positioned panel (as a sibling).
        private RectTransform AddSoftShadowSibling(GameObject go, Color color, float offsetY)
        {
            const float margin = 22f;
            var rt0 = go.GetComponent<RectTransform>();
            var s = new GameObject(go.name + "_Shadow");
            s.transform.SetParent(go.transform.parent, false);
            var rt = s.AddComponent<RectTransform>();
            rt.anchorMin = rt0.anchorMin;
            rt.anchorMax = rt0.anchorMax;
            rt.pivot = rt0.pivot;
            rt.sizeDelta = rt0.sizeDelta + new Vector2(margin * 2f, margin * 2f);
            rt.anchoredPosition = rt0.anchoredPosition + new Vector2((2f * rt0.pivot.x - 1f) * margin, (2f * rt0.pivot.y - 1f) * margin + offsetY);
            var img = s.AddComponent<Image>();
            img.sprite = _softShadowSprite;
            img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = false;
            s.transform.SetSiblingIndex(go.transform.GetSiblingIndex());
            return rt;
        }

        private Image AddGlassBorder(GameObject go, Color color, float radius)
        {
            var b = new GameObject("GlassBorder");
            b.transform.SetParent(go.transform, false);
            StretchFull(b);
            var img = b.AddComponent<Image>();
            img.sprite = _ringBorderSprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 16f / Mathf.Max(2f, radius);
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static void AddOutline(GameObject go, Color color)
        {
            var ol = go.AddComponent<Outline>();
            ol.effectColor = color;
            ol.effectDistance = new Vector2(1.2f, -1.2f);
        }

        private static void AddTextShadow(Text t)
        {
            if (t == null) return;
            var sh = t.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.65f);
            sh.effectDistance = new Vector2(1f, -1.5f);
        }

        private static void ApplyButtonStyle(Button btn)
        {
            var cb = btn.colors;
            cb.normalColor = new Color(0.94f, 0.94f, 0.94f, 1f);
            cb.highlightedColor = Color.white;
            cb.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
            cb.selectedColor = new Color(0.94f, 0.94f, 0.94f, 1f);
            cb.disabledColor = new Color(0.62f, 0.62f, 0.62f, 0.85f);
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
        }

        private Text CreateText(Transform parent, string name, string content, int fontSize, Color color, TextAnchor align, FontStyle style)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var txt = go.AddComponent<Text>();
            txt.font = _uiFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.color = color;
            txt.alignment = align;
            txt.fontStyle = style;
            txt.raycastTarget = false;
            return txt;
        }

        private GameObject CreateKeycapBadge(Transform parent, string keyLabel, float width, bool darkOnLight)
        {
            Color bgCol = darkOnLight ? new Color(0.08f, 0.09f, 0.12f, 0.88f) : new Color(0.03f, 0.06f, 0.11f, 0.78f);
            Color bdCol = darkOnLight ? new Color(0.98f, 0.88f, 0.56f, 0.45f) : new Color(1f, 1f, 1f, 0.28f);
            Color txCol = darkOnLight ? new Color(0.99f, 0.90f, 0.62f, 1f) : new Color(0.88f, 0.94f, 1f, 1f);

            var cap = CreatePanel(parent, $"Keycap_{keyLabel}", bgCol, 5f);
            cap.GetComponent<Image>().raycastTarget = false;
            var rt = cap.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(width, 22f);
            AddGlassBorder(cap, bdCol, 5f);

            var txt = CreateText(cap.transform, "Key", keyLabel, 11, txCol, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(txt.gameObject);
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            return cap;
        }

        private Button CreateTacticalButton(Transform parent, string name, Color bgColor, Color borderColor, Color accentColor, float radius, out Image bgImg, out Image borderImg, out Image accentImg)
        {
            var go = CreatePanel(parent, name, bgColor, radius);
            bgImg = go.GetComponent<Image>();
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = bgImg;
            ApplyButtonStyle(btn);
            AddDropShadow(go, 3f, 0.44f);
            go.AddComponent<UiHoverLift>().HoverScale = 1.03f;

            var topHl = CreateFlatPanel(go.transform, "TopSheen", new Color(1f, 1f, 1f, 0.18f));
            topHl.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(topHl, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -1f), new Vector2(-14f, 1f));

            var acc = CreatePanel(go.transform, "LeftAccent", accentColor, 2f);
            acc.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(acc, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(4f, 0f), new Vector2(3f, 18f));
            accentImg = acc.GetComponent<Image>();

            borderImg = AddGlassBorder(go, borderColor, radius);
            return btn;
        }

        private Button CreateButton(Transform parent, string name, string label, Color bgColor, Color textColor, int fontSize, FontStyle style)
        {
            var go = CreatePanel(parent, name, bgColor, 9f);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            ApplyButtonStyle(btn);
            AddDropShadow(go, 3f, 0.40f);
            go.AddComponent<UiHoverLift>().HoverScale = 1.04f;
            AddGlassBorder(go, new Color(1f, 1f, 1f, 0.30f), 9f);
            var txt = CreateText(go.transform, "Label", label, fontSize, textColor, TextAnchor.MiddleCenter, style);
            StretchFull(txt.gameObject);
            return btn;
        }

        private void BuildFeedbackOverlays(Transform root)
        {
            // 1. Full-screen 4-edge crimson danger vignette (non-blocking)
            var edgeRoot = new GameObject("ScreenEdgeVignette");
            edgeRoot.transform.SetParent(root, false);
            StretchFull(edgeRoot);
            _edgeVignetteGroup = edgeRoot.AddComponent<CanvasGroup>();
            _edgeVignetteGroup.alpha = 0f;
            _edgeVignetteGroup.blocksRaycasts = false;
            _edgeVignetteGroup.interactable = false;

            Color vigCol = new Color(0.96f, 0.14f, 0.22f, 0.78f);
            var topE = CreateFlatPanel(edgeRoot.transform, "EdgeTop", vigCol);
            var topImg = topE.GetComponent<Image>(); topImg.sprite = _fadeDownSprite; topImg.raycastTarget = false;
            SetAnchoredRect(topE, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 84f));

            var botE = CreateFlatPanel(edgeRoot.transform, "EdgeBot", vigCol);
            var botImg = botE.GetComponent<Image>(); botImg.sprite = _fadeUpSprite; botImg.raycastTarget = false;
            SetAnchoredRect(botE, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 84f));

            var leftE = CreateFlatPanel(edgeRoot.transform, "EdgeLeft", vigCol);
            var leftImg = leftE.GetComponent<Image>(); leftImg.sprite = _fadeDownSprite; leftImg.raycastTarget = false;
            SetAnchoredRect(leftE, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(42f, 0f), new Vector2(1200f, 84f));
            leftE.GetComponent<RectTransform>().localRotation = Quaternion.Euler(0f, 0f, 90f);

            var rightE = CreateFlatPanel(edgeRoot.transform, "EdgeRight", vigCol);
            var rightImg = rightE.GetComponent<Image>(); rightImg.sprite = _fadeDownSprite; rightImg.raycastTarget = false;
            SetAnchoredRect(rightE, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-42f, 0f), new Vector2(1200f, 84f));
            rightE.GetComponent<RectTransform>().localRotation = Quaternion.Euler(0f, 0f, -90f);

            // 2. 10-second prep countdown numeral overlay (upper-center, non-blocking)
            _countdownRoot = new GameObject("PrepCountdownOverlay");
            _countdownRoot.transform.SetParent(root, false);
            SetAnchoredRect(_countdownRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -245f), new Vector2(320f, 118f));
            _countdownGroup = _countdownRoot.AddComponent<CanvasGroup>();
            _countdownGroup.alpha = 0f;
            _countdownGroup.blocksRaycasts = false;
            _countdownGroup.interactable = false;

            var cdDisc = new GameObject("BackingDisc");
            cdDisc.transform.SetParent(_countdownRoot.transform, false);
            SetAnchoredRect(cdDisc, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(138f, 138f));
            var cdDiscImg = cdDisc.AddComponent<Image>();
            cdDiscImg.sprite = _circleSprite;
            cdDiscImg.color = new Color(0.018f, 0.026f, 0.048f, 0.84f);
            cdDiscImg.raycastTarget = false;

            var cdRing = new GameObject("ShockRing");
            cdRing.transform.SetParent(_countdownRoot.transform, false);
            SetAnchoredRect(cdRing, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(110f, 110f));
            _countdownShockRing = cdRing.AddComponent<Image>();
            _countdownShockRing.sprite = _ringSprite;
            _countdownShockRing.color = new Color(0.98f, 0.28f, 0.34f, 0.90f);
            _countdownShockRing.raycastTarget = false;

            var scanTop = CreateFlatPanel(_countdownRoot.transform, "ScanTop", new Color(0.98f, 0.34f, 0.36f, 0.85f));
            _countdownScanTop = scanTop.GetComponent<Image>(); _countdownScanTop.raycastTarget = false;
            SetAnchoredRect(scanTop, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(210f, 2f));

            var scanBot = CreateFlatPanel(_countdownRoot.transform, "ScanBot", new Color(0.98f, 0.34f, 0.36f, 0.85f));
            _countdownScanBot = scanBot.GetComponent<Image>(); _countdownScanBot.raycastTarget = false;
            SetAnchoredRect(scanBot, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(210f, 2f));

            _countdownNumText = CreateText(_countdownRoot.transform, "NumText", "10", 56, new Color(1f, 0.92f, 0.72f), TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(_countdownNumText.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(180f, 70f));
            _countdownNumText.raycastTarget = false;
            AddTextShadow(_countdownNumText);

            _countdownSubText = CreateText(_countdownRoot.transform, "SubText", "备战即将结束", 13, new Color(1f, 0.76f, 0.74f), TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(_countdownSubText.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -34f), new Vector2(220f, 22f));
            _countdownSubText.raycastTarget = false;
            AddTextShadow(_countdownSubText);
            _countdownRoot.SetActive(false);

            // 3. Round victory / defeat result banner (upper-center, non-blocking)
            _roundBannerRoot = CreatePanel(root, "RoundResultBanner", new Color(0.015f, 0.024f, 0.044f, 0.94f), 12f);
            _roundBannerRoot.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(_roundBannerRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -252f), new Vector2(560f, 102f));
            _roundBannerGroup = _roundBannerRoot.AddComponent<CanvasGroup>();
            _roundBannerGroup.alpha = 0f;
            _roundBannerGroup.blocksRaycasts = false;
            _roundBannerGroup.interactable = false;

            var bGlowObj = new GameObject("BannerGlow");
            bGlowObj.transform.SetParent(_roundBannerRoot.transform, false);
            SetAnchoredRect(bGlowObj, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(360f, 92f));
            _roundBannerGlow = bGlowObj.AddComponent<Image>();
            _roundBannerGlow.sprite = _circleSprite;
            _roundBannerGlow.color = new Color(0.18f, 0.88f, 0.68f, 0.22f);
            _roundBannerGlow.raycastTarget = false;

            var bTop = CreateFlatPanel(_roundBannerRoot.transform, "TopBar", new Color(0.18f, 0.88f, 0.68f, 0.96f));
            _roundBannerTopBar = bTop.GetComponent<Image>(); _roundBannerTopBar.raycastTarget = false;
            SetAnchoredRect(bTop, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(-16f, 3f));

            var bBot = CreateFlatPanel(_roundBannerRoot.transform, "BotBar", new Color(0.96f, 0.78f, 0.30f, 0.96f));
            _roundBannerBotBar = bBot.GetComponent<Image>(); _roundBannerBotBar.raycastTarget = false;
            SetAnchoredRect(bBot, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(-16f, 3f));

            _roundBannerTitle = CreateText(_roundBannerRoot.transform, "Title", "VICTORY · 回合胜利", 30, new Color(0.96f, 0.86f, 0.42f), TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(_roundBannerTitle.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 14f), new Vector2(520f, 40f));
            _roundBannerTitle.raycastTarget = false;
            AddTextShadow(_roundBannerTitle);

            _roundBannerSub = CreateText(_roundBannerRoot.transform, "Sub", "", 15, new Color(0.88f, 0.96f, 0.94f), TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(_roundBannerSub.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -22f), new Vector2(520f, 26f));
            _roundBannerSub.raycastTarget = false;
            AddTextShadow(_roundBannerSub);
            _roundBannerRoot.SetActive(false);

            // 4. Floating HP loss text (rendered above TopTraitBar so it is never occluded)
            _hpDamageFloatText = CreateText(root, "HpDamageFloat", "-10", 26, new Color(1f, 0.28f, 0.35f, 1f), TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(_hpDamageFloatText.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(59f, -54f), new Vector2(104f, 36f));
            _hpDamageFloatText.raycastTarget = false;
            var hpOutline = _hpDamageFloatText.gameObject.AddComponent<Outline>();
            hpOutline.effectColor = new Color(0.05f, 0.01f, 0.02f, 0.95f);
            hpOutline.effectDistance = new Vector2(2f, -2f);
            AddTextShadow(_hpDamageFloatText);
            _hpDamageFloatText.gameObject.SetActive(false);
        }

        public void TriggerPrepCountdownEmphasis(int secondsLeft)
        {
            EnsureBuilt();
            _countdownUrgent = secondsLeft <= 3;
            _timerBounceTimer = 0.45f;
            _timerBounceUrgent = _countdownUrgent;

            if (_countdownRoot != null)
            {
                _countdownRoot.SetActive(true);
                _countdownAnimTimer = 0.92f;
                if (_countdownNumText != null)
                {
                    _countdownNumText.text = Mathf.Max(1, secondsLeft).ToString();
                    _countdownNumText.color = _countdownUrgent
                        ? new Color(1.00f, 0.34f, 0.38f)
                        : new Color(1.00f, 0.84f, 0.36f);
                }
                if (_countdownSubText != null)
                {
                    _countdownSubText.text = _countdownUrgent ? "即将开战！" : "备战即将结束";
                    _countdownSubText.color = _countdownUrgent
                        ? new Color(1.00f, 0.72f, 0.72f)
                        : new Color(1.00f, 0.90f, 0.68f);
                }
                Color acc = _countdownUrgent ? new Color(0.98f, 0.24f, 0.32f, 0.95f) : new Color(0.98f, 0.70f, 0.24f, 0.88f);
                if (_countdownShockRing != null) _countdownShockRing.color = acc;
                if (_countdownScanTop != null) _countdownScanTop.color = acc;
                if (_countdownScanBot != null) _countdownScanBot.color = acc;
            }

            if (_countdownUrgent)
            {
                _edgeVignetteAlpha = Mathf.Max(_edgeVignetteAlpha, 0.34f);
                _edgeVignetteDecay = 0.55f;
            }
        }

        public void HidePrepCountdownEmphasis()
        {
            _countdownAnimTimer = 0f;
            _timerBounceTimer = 0f;
            if (_countdownRoot != null) _countdownRoot.SetActive(false);
            if (_timerRootRect != null) _timerRootRect.localScale = Vector3.one;
            if (_timerPulseRing != null)
            {
                var c = _timerPulseRing.color;
                c.a = 0f;
                _timerPulseRing.color = c;
            }
        }

        public void TriggerRoundResultBanner(bool victory, int round, int goldGain, int hpLoss)
        {
            EnsureBuilt();
            HidePrepCountdownEmphasis();
            if (_roundBannerRoot == null) return;

            _roundBannerRoot.SetActive(true);
            _roundBannerDuration = 2.15f;
            _roundBannerTimer = _roundBannerDuration;
            if (victory)
            {
                if (_roundBannerTitle != null) { _roundBannerTitle.text = "VICTORY · 回合胜利"; _roundBannerTitle.color = new Color(0.98f, 0.86f, 0.36f); }
                if (_roundBannerSub != null) { _roundBannerSub.text = $"回合 {StrongholdTraitCatalog.FormatRoundLabel(round)} 获胜  ·  +{goldGain} 金币"; _roundBannerSub.color = new Color(0.76f, 1.00f, 0.90f); }
                if (_roundBannerTopBar != null) _roundBannerTopBar.color = new Color(0.18f, 0.88f, 0.68f, 0.96f);
                if (_roundBannerBotBar != null) _roundBannerBotBar.color = new Color(0.96f, 0.78f, 0.30f, 0.96f);
                if (_roundBannerGlow != null) _roundBannerGlow.color = new Color(0.18f, 0.88f, 0.68f, 0.28f);
            }
            else
            {
                if (_roundBannerTitle != null) { _roundBannerTitle.text = "DEFEAT · 防线受创"; _roundBannerTitle.color = new Color(1.00f, 0.38f, 0.44f); }
                if (_roundBannerSub != null) { _roundBannerSub.text = $"回合 {StrongholdTraitCatalog.FormatRoundLabel(round)} 失利  ·  目标生命 -{hpLoss}  ·  +{goldGain} 金币"; _roundBannerSub.color = new Color(1.00f, 0.80f, 0.80f); }
                if (_roundBannerTopBar != null) _roundBannerTopBar.color = new Color(0.96f, 0.22f, 0.30f, 0.96f);
                if (_roundBannerBotBar != null) _roundBannerBotBar.color = new Color(0.98f, 0.48f, 0.44f, 0.96f);
                if (_roundBannerGlow != null) _roundBannerGlow.color = new Color(0.96f, 0.20f, 0.28f, 0.30f);
            }
        }

        public void TriggerHpLossEffect(int hpLoss, int newHp)
        {
            EnsureBuilt();
            if (hpLoss <= 0) return;

            _edgeVignetteAlpha = Mathf.Clamp(0.45f + hpLoss * 0.018f, 0.48f, 0.80f);
            _edgeVignetteDecay = 0.72f;
            _hpShakeTimer = 0.48f;
            _hpTargetRatio = Mathf.Clamp01(newHp / 100f);

            if (_hpDamageFloatText != null)
            {
                _hpDamageFloatText.text = $"-{hpLoss}";
                _hpDamageFloatText.color = new Color(1f, 0.32f, 0.39f, 1f);
                _hpDamageFloatText.gameObject.SetActive(true);
                _hpFloatTimer = 1.10f;
            }
        }

        private void Update()
        {
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);

            // 1. 4-edge danger vignette
            if (_edgeVignetteGroup != null)
            {
                if (_edgeVignetteAlpha > 0.001f)
                {
                    _edgeVignetteAlpha = Mathf.Max(0f, _edgeVignetteAlpha - dt * _edgeVignetteDecay);
                    _edgeVignetteGroup.alpha = _edgeVignetteAlpha;
                }
                else
                {
                    _edgeVignetteGroup.alpha = 0f;
                }
            }

            // 2. Top-right TimerRing bounce & pulse ring
            if (_timerBounceTimer > 0f)
            {
                _timerBounceTimer = Mathf.Max(0f, _timerBounceTimer - dt);
                float u = 1f - (_timerBounceTimer / 0.45f);
                float amp = _timerBounceUrgent ? 0.34f : 0.18f;
                float scale = 1f + amp * Mathf.Sin(u * Mathf.PI) * Mathf.Exp(-2.2f * u);
                if (_timerRootRect != null) _timerRootRect.localScale = Vector3.one * scale;
                if (_timerPulseRing != null)
                {
                    float prScale = Mathf.Lerp(1.0f, _timerBounceUrgent ? 2.15f : 1.70f, u);
                    _timerPulseRing.rectTransform.localScale = Vector3.one * prScale;
                    Color pc = _timerBounceUrgent ? new Color(1f, 0.24f, 0.32f) : new Color(1f, 0.72f, 0.26f);
                    pc.a = (1f - u) * (_timerBounceUrgent ? 0.90f : 0.65f);
                    _timerPulseRing.color = pc;
                }
            }

            // 3. Upper-center 10s countdown overlay
            if (_countdownAnimTimer > 0f && _countdownRoot != null)
            {
                _countdownAnimTimer = Mathf.Max(0f, _countdownAnimTimer - dt);
                float u = 1f - (_countdownAnimTimer / 0.92f);
                float alpha = u < 0.05f ? (u / 0.05f) : Mathf.Clamp01(1f - Mathf.Pow((u - 0.05f) / 0.95f, 2.2f));
                if (_countdownGroup != null) _countdownGroup.alpha = alpha;
                float numScale = Mathf.Lerp(_countdownUrgent ? 1.48f : 1.24f, 0.92f, Mathf.Clamp01(u * 2.4f));
                if (_countdownNumText != null) _countdownNumText.rectTransform.localScale = Vector3.one * numScale;
                if (_countdownShockRing != null)
                {
                    _countdownShockRing.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.75f, _countdownUrgent ? 2.35f : 1.85f, u);
                    Color sc = _countdownShockRing.color;
                    sc.a = (1f - u) * (_countdownUrgent ? 0.92f : 0.62f);
                    _countdownShockRing.color = sc;
                }
                if (_countdownAnimTimer <= 0f) _countdownRoot.SetActive(false);
            }

            // 4. Round victory / defeat result banner
            if (_roundBannerTimer > 0f && _roundBannerRoot != null)
            {
                _roundBannerTimer = Mathf.Max(0f, _roundBannerTimer - dt);
                float elapsed = _roundBannerDuration - _roundBannerTimer;
                float alpha;
                float scale;
                if (elapsed < 0.08f)
                {
                    float u = elapsed / 0.08f;
                    alpha = u;
                    scale = Mathf.Lerp(0.88f, 1.02f, u);
                }
                else if (_roundBannerTimer < 0.42f)
                {
                    float u = _roundBannerTimer / 0.42f;
                    alpha = u;
                    scale = Mathf.Lerp(1.04f, 1.00f, u);
                }
                else
                {
                    alpha = 1f;
                    scale = 1.0f;
                }
                if (_roundBannerGroup != null) _roundBannerGroup.alpha = alpha;
                _roundBannerRoot.transform.localScale = Vector3.one * scale;
                if (_roundBannerTimer <= 0f) _roundBannerRoot.SetActive(false);
            }

            // 5. HP ghost trailing bar
            if (_hpBarGhostFill != null && _hpGhostRatio > _hpTargetRatio + 0.001f)
            {
                _hpGhostRatio = Mathf.MoveTowards(_hpGhostRatio, _hpTargetRatio, dt * 0.42f);
                _hpBarGhostFill.rectTransform.anchorMax = new Vector2(_hpGhostRatio, 1f);
            }

            // 6. HP text shake & crimson flash
            if (_hpShakeTimer > 0f && _hpText != null)
            {
                _hpShakeTimer = Mathf.Max(0f, _hpShakeTimer - dt);
                float frac = _hpShakeTimer / 0.48f;
                float ox = Mathf.Sin(Time.unscaledTime * 72f) * 6.5f * frac;
                float oy = Mathf.Cos(Time.unscaledTime * 54f) * 3.0f * frac;
                _hpText.rectTransform.anchoredPosition = _hpTextRestPos + new Vector2(ox, oy);
                _hpText.color = Color.Lerp(_hpRestColor, new Color(1.0f, 0.24f, 0.30f), frac);
                if (_hpShakeTimer <= 0f)
                {
                    _hpText.rectTransform.anchoredPosition = _hpTextRestPos;
                    _hpText.color = _hpRestColor;
                }
            }

            // 7. Floating -X damage text
            if (_hpFloatTimer > 0f && _hpDamageFloatText != null)
            {
                _hpFloatTimer = Mathf.Max(0f, _hpFloatTimer - dt);
                float u = 1f - (_hpFloatTimer / 1.10f);
                _hpDamageFloatText.rectTransform.anchoredPosition = new Vector2(59f, Mathf.Lerp(-54f, -106f, u));
                float a = u < 0.10f ? (u / 0.10f) : Mathf.Clamp01(1f - (u - 0.10f) / 0.90f);
                _hpDamageFloatText.color = new Color(1f, 0.28f, 0.35f, a);
                _hpDamageFloatText.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.30f, 0.96f, Mathf.Clamp01(u * 2.5f));
                if (_hpFloatTimer <= 0f) _hpDamageFloatText.gameObject.SetActive(false);
            }

            StepPvAHudAnimations(dt);
            StepAvAHudAnimations(dt);
        }

        private static void SetAnchoredRect(GameObject go, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void StretchFull(GameObject go)
        {
            var rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
