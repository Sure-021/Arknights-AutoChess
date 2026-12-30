using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ArknightsAutoChess
{
    /// <summary>
    /// Full 5-state sci-fi tactile UI micro-interaction controller (Stitch SPEC-09):
    /// Idle (1.00x) -> Hover (120ms, 1.03x + soft glow bloom) -> Press Down (60ms, 0.96x + cyan scan sweep)
    /// -> Release (180ms OutBack spring overshoot) -> Reject Shake (240ms +/-6px damped jitter + crimson flash).
    /// Also supports staggered holo-deal entrance (shop refresh / result rows) with zero per-frame allocations.
    /// </summary>
    public class UiHoverLift : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        public float HoverScale = 1.035f;
        public float PressScale = 0.955f;
        public float Speed = 18f;
        public bool EnableScanSweep = true;
        public Color SweepColor = new Color(0.45f, 0.96f, 1.00f, 0.18f);

        public event System.Action OnHoverEnter;
        public event System.Action OnHoverExit;

        private bool _hover;
        private bool _pressed;
        private RectTransform _rt;
        private Button _btn;
        private Image _targetImg;
        private CanvasGroup _cg;

        // Release spring overshoot (180ms OutBack)
        private float _releaseTimer;
        private const float ReleaseDuration = 0.18f;

        // Reject shake (240ms +/-6px damped jitter + red tint flash)
        private float _rejectTimer;
        private const float RejectDuration = 0.24f;
        private Vector2 _rejectBasePos;
        private bool _rejectHasBasePos;
        private Color _rejectBaseCol;
        private bool _rejectHasBaseCol;

        // Holographic scanline sweep on click/press (220ms)
        private RectTransform _sweepRt;
        private Image _sweepImg;
        private float _sweepTimer;
        private const float SweepDuration = 0.22f;

        // Staggered holo-deal entrance (shop refresh / result items)
        private float _dealDelay;
        private float _dealTimer;
        private float _dealDuration;
        private bool _dealActive;
        private Vector2 _dealRestPos;
        private Vector2 _dealStartOffset;

        private void Awake()
        {
            _rt = GetComponent<RectTransform>();
            _btn = GetComponent<Button>();
            _targetImg = GetComponent<Image>();
        }

        private void OnEnable()
        {
            _hover = false;
            _pressed = false;
            _releaseTimer = 0f;
            _rejectTimer = 0f;
            _sweepTimer = 0f;
            if (_sweepImg != null) _sweepImg.gameObject.SetActive(false);
            if (!_dealActive) transform.localScale = Vector3.one;
        }

        private void OnDisable()
        {
            if (_hover)
            {
                _hover = false;
                OnHoverExit?.Invoke();
            }
            _pressed = false;
            if (_rejectHasBasePos && _rt != null)
            {
                _rt.anchoredPosition = _rejectBasePos;
                _rejectHasBasePos = false;
            }
            if (_rejectHasBaseCol && _targetImg != null)
            {
                _targetImg.color = _rejectBaseCol;
                _rejectHasBaseCol = false;
            }
            if (_dealActive && _rt != null)
            {
                _rt.anchoredPosition = _dealRestPos;
                if (_cg != null) _cg.alpha = 1f;
                _dealActive = false;
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hover = true;
            OnHoverEnter?.Invoke();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hover = false;
            _pressed = false;
            OnHoverExit?.Invoke();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_btn != null && !_btn.interactable)
            {
                TriggerRejectShake();
                return;
            }
            _pressed = true;
            if (EnableScanSweep) TriggerScanSweep();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_pressed)
            {
                _pressed = false;
                _releaseTimer = ReleaseDuration;
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_btn != null && !_btn.interactable)
            {
                TriggerRejectShake();
            }
        }

        public void TriggerScanSweep()
        {
            if (_rt == null) _rt = GetComponent<RectTransform>();
            if (_rt == null) return;
            EnsureSweepGraphic();
            if (_sweepImg == null) return;
            _sweepTimer = SweepDuration;
            _sweepImg.gameObject.SetActive(true);
            _sweepImg.color = SweepColor;
        }

        public void TriggerRejectShake()
        {
            if (_rt == null) _rt = GetComponent<RectTransform>();
            if (_rt == null) return;
            if (!_rejectHasBasePos)
            {
                _rejectBasePos = _rt.anchoredPosition;
                _rejectHasBasePos = true;
            }
            if (_targetImg == null) _targetImg = GetComponent<Image>();
            if (_targetImg != null && !_rejectHasBaseCol)
            {
                _rejectBaseCol = _targetImg.color;
                _rejectHasBaseCol = true;
            }
            _rejectTimer = RejectDuration;
        }

        /// <summary>Staggered entrance (e.g. +35ms per shop card on refresh, or 60ms per result block).</summary>
        public void PlayStaggeredDeal(float delay, float duration = 0.22f, float offsetY = -18f)
        {
            if (_rt == null) _rt = GetComponent<RectTransform>();
            if (_rt == null) return;
            if (_cg == null)
            {
                _cg = GetComponent<CanvasGroup>();
                if (_cg == null) _cg = gameObject.AddComponent<CanvasGroup>();
            }
            if (_dealActive)
            {
                _rt.anchoredPosition = _dealRestPos;
            }
            _dealRestPos = _rt.anchoredPosition;
            _dealStartOffset = new Vector2(0f, offsetY);
            _dealDelay = Mathf.Max(0f, delay);
            _dealDuration = Mathf.Max(0.08f, duration);
            _dealTimer = 0f;
            _dealActive = true;
            _cg.alpha = 0f;
            _rt.anchoredPosition = _dealRestPos + _dealStartOffset;
            transform.localScale = Vector3.one * 0.94f;
        }

        private void EnsureSweepGraphic()
        {
            if (_sweepImg != null) return;
            var maskGo = new GameObject("HoloScanMask");
            maskGo.transform.SetParent(transform, false);
            var mrt = maskGo.AddComponent<RectTransform>();
            mrt.anchorMin = Vector2.zero;
            mrt.anchorMax = Vector2.one;
            mrt.offsetMin = Vector2.zero;
            mrt.offsetMax = Vector2.zero;
            maskGo.AddComponent<RectMask2D>();

            var go = new GameObject("HoloScanSweep");
            go.transform.SetParent(maskGo.transform, false);
            _sweepRt = go.AddComponent<RectTransform>();
            _sweepRt.anchorMin = new Vector2(0f, 0f);
            _sweepRt.anchorMax = new Vector2(0f, 1f);
            _sweepRt.pivot = new Vector2(0.5f, 0.5f);
            _sweepRt.offsetMin = new Vector2(0f, 0f);
            _sweepRt.offsetMax = new Vector2(0f, 0f);
            _sweepRt.sizeDelta = new Vector2(24f, 0f);
            _sweepRt.anchoredPosition = Vector2.zero;
            _sweepImg = go.AddComponent<Image>();
            _sweepImg.color = SweepColor;
            _sweepImg.raycastTarget = false;
            go.SetActive(false);
        }

        private void Update()
        {
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);

            // 1. Staggered holo-deal entrance
            if (_dealActive && _rt != null)
            {
                if (_dealDelay > 0f)
                {
                    _dealDelay -= dt;
                    return;
                }
                _dealTimer += dt;
                float u = Mathf.Clamp01(_dealTimer / _dealDuration);
                float ease = 1f - Mathf.Pow(1f - u, 3f);
                _rt.anchoredPosition = Vector2.LerpUnclamped(_dealRestPos + _dealStartOffset, _dealRestPos, ease);
                if (_cg != null) _cg.alpha = ease;
                transform.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, ease);
                if (u >= 1f)
                {
                    _dealActive = false;
                    _rt.anchoredPosition = _dealRestPos;
                    if (_cg != null) _cg.alpha = 1f;
                    transform.localScale = Vector3.one;
                }
                return;
            }

            // 2. Target scale: Press (60ms fast) -> Release Overshoot (180ms OutBack) -> Hover (120ms) -> Idle
            float target = _pressed ? PressScale : (_hover ? HoverScale : 1f);
            if (_releaseTimer > 0f && !_pressed)
            {
                _releaseTimer = Mathf.Max(0f, _releaseTimer - dt);
                float u = 1f - (_releaseTimer / ReleaseDuration);
                float overshoot = Mathf.Sin(u * Mathf.PI) * 0.055f * (1f - u * 0.4f);
                target += overshoot;
            }
            float spd = _pressed ? 34f : Speed;
            float cur = transform.localScale.x;
            float next = Mathf.Lerp(cur, target, Mathf.Clamp01(dt * spd));
            transform.localScale = new Vector3(next, next, 1f);

            // 3. Reject horizontal jitter (+/-6px damped, 240ms) + subtle crimson flash
            if (_rejectTimer > 0f && _rt != null)
            {
                _rejectTimer = Mathf.Max(0f, _rejectTimer - dt);
                float frac = _rejectTimer / RejectDuration;
                float jitter = Mathf.Sin((1f - frac) * Mathf.PI * 6f) * 6f * frac;
                _rt.anchoredPosition = _rejectBasePos + new Vector2(jitter, 0f);
                if (_targetImg != null && _rejectHasBaseCol)
                {
                    _targetImg.color = Color.Lerp(_rejectBaseCol, new Color(0.95f, 0.22f, 0.30f, Mathf.Max(0.45f, _rejectBaseCol.a)), frac * 0.65f);
                }
                if (_rejectTimer <= 0f)
                {
                    _rt.anchoredPosition = _rejectBasePos;
                    _rejectHasBasePos = false;
                    if (_targetImg != null && _rejectHasBaseCol)
                    {
                        _targetImg.color = _rejectBaseCol;
                        _rejectHasBaseCol = false;
                    }
                }
            }

            // 4. Holographic scanline sweep left -> right (strictly masked inside bounds)
            if (_sweepTimer > 0f && _sweepRt != null && _sweepImg != null && _rt != null)
            {
                _sweepTimer = Mathf.Max(0f, _sweepTimer - dt);
                float u = 1f - (_sweepTimer / SweepDuration);
                float w = Mathf.Max(40f, _rt.rect.width);
                float sweepW = Mathf.Clamp(w * 0.16f, 16f, 34f);
                _sweepRt.sizeDelta = new Vector2(sweepW, 0f);
                _sweepRt.anchoredPosition = new Vector2(Mathf.Lerp(-sweepW * 0.5f, w + sweepW * 0.5f, u), 0f);
                float a = Mathf.Sin(u * Mathf.PI) * SweepColor.a;
                _sweepImg.color = new Color(SweepColor.r, SweepColor.g, SweepColor.b, a);
                if (_sweepTimer <= 0f) _sweepImg.gameObject.SetActive(false);
            }
        }
    }

    /// <summary>
    /// Reusable spring pop & expanding luminous shockwave ring for circular trait orb stack surges,
    /// floating gold deltas, and milestone accents (Stitch SPEC-09).
    /// </summary>
    public class UiOrbSurgeEffect : MonoBehaviour
    {
        private float _popTimer;
        private float _popDuration = 0.26f;
        private float _peakScale = 1.35f;

        private RectTransform _ringRt;
        private Image _ringImg;
        private float _ringTimer;
        private float _ringDuration = 0.32f;
        private Color _ringColor = new Color(0.000f, 0.898f, 1.000f, 0.85f);

        public void TriggerPop(float peakScale = 1.35f, float duration = 0.26f)
        {
            _peakScale = peakScale;
            _popDuration = Mathf.Max(0.10f, duration);
            _popTimer = _popDuration;
        }

        public void TriggerShockRing(Sprite ringSprite, Color color, float baseSize = 58f, float duration = 0.32f)
        {
            if (ringSprite == null) return;
            if (_ringImg == null)
            {
                var go = new GameObject("SurgeShockRing");
                go.transform.SetParent(transform, false);
                _ringRt = go.AddComponent<RectTransform>();
                _ringRt.anchorMin = new Vector2(0.5f, 0.5f);
                _ringRt.anchorMax = new Vector2(0.5f, 0.5f);
                _ringRt.pivot = new Vector2(0.5f, 0.5f);
                _ringRt.anchoredPosition = Vector2.zero;
                _ringRt.sizeDelta = new Vector2(baseSize, baseSize);
                _ringImg = go.AddComponent<Image>();
                _ringImg.sprite = ringSprite;
                _ringImg.raycastTarget = false;
            }
            _ringColor = color;
            _ringDuration = Mathf.Max(0.12f, duration);
            _ringTimer = _ringDuration;
            _ringImg.gameObject.SetActive(true);
            _ringRt.localScale = Vector3.one;
            _ringImg.color = color;
        }

        private void Update()
        {
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            if (_popTimer > 0f)
            {
                _popTimer = Mathf.Max(0f, _popTimer - dt);
                float u = 1f - (_popTimer / _popDuration);
                float s = Mathf.Lerp(_peakScale, 1f, 1f - Mathf.Pow(1f - u, 3f));
                transform.localScale = Vector3.one * s;
                if (_popTimer <= 0f) transform.localScale = Vector3.one;
            }
            if (_ringTimer > 0f && _ringRt != null && _ringImg != null)
            {
                _ringTimer = Mathf.Max(0f, _ringTimer - dt);
                float u = 1f - (_ringTimer / _ringDuration);
                float ease = 1f - Mathf.Pow(1f - u, 2.5f);
                _ringRt.localScale = Vector3.one * Mathf.Lerp(1.0f, 1.85f, ease);
                _ringImg.color = new Color(_ringColor.r, _ringColor.g, _ringColor.b, (1f - u) * _ringColor.a);
                if (_ringTimer <= 0f) _ringImg.gameObject.SetActive(false);
            }
        }
    }
}
