using System.Collections.Generic;
using UnityEngine;

namespace ArknightsAutoChess
{
    /// <summary>
    /// Animates the Living Esports Arena stage elements at runtime:
    /// - Perimeter LED ribbon shader scroll speed, Boss alert pulse, and golden celebration wave
    /// - 4 soft volumetric floodlight cones tinted dynamically by stage phase
    /// - Center holographic tactical floor reticle rotation & glow
    /// - Subtle spectator ambient shimmer dots
    /// - 8 breathing bench-slot LED status strips for active economy/bench engines
    /// </summary>
    public class ArenaStageDirector : MonoBehaviour
    {
        public static ArenaStageDirector Instance { get; private set; }

        public List<Material> LedRibbonMaterials = new List<Material>();
        public List<Material> BeamMaterials = new List<Material>();
        public List<float> BeamBaseOpacities = new List<float>();
        public Transform CenterHoloRingTransform;
        public Material CenterHoloRingMat;
        public Material[] BenchSlotLedMats = new Material[ArknightsArenaBuilder.BenchSlotCount];
        public List<Material> SpectatorGlowMats = new List<Material>();
        public List<Material> CourtEdgeCyanMats = new List<Material>();
        public List<Material> CourtEdgeAmberMats = new List<Material>();

        private static readonly int ScrollOffsetId = Shader.PropertyToID("_ScrollOffset");
        private static readonly int BossAlertId = Shader.PropertyToID("_BossAlert");
        private static readonly int GoldWaveAmountId = Shader.PropertyToID("_GoldWaveAmount");
        private static readonly int GoldWaveCenterId = Shader.PropertyToID("_GoldWaveCenter");
        private static readonly int BeamColorId = Shader.PropertyToID("_BeamColor");
        private static readonly int BeamOpacityId = Shader.PropertyToID("_Opacity");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private bool _isCombat;
        private bool _isBoss;
        private bool _isPoison;

        private float _scrollOffset;
        private float _scrollSpeed = 0.22f;
        private float _bossAlert;
        private float _defeatPulseTimer;
        private const float DefeatPulseDuration = 1.45f;

        private bool _goldWaveActive;
        private float _goldWaveTimer;
        private const float GoldWaveDuration = 2.2f;
        private float _goldWavePhaseOverride = -1f;

        private readonly Color[] _benchTargetColors = new Color[ArknightsArenaBuilder.BenchSlotCount];
        private readonly bool[] _benchPulsing = new bool[ArknightsArenaBuilder.BenchSlotCount];
        private bool _benchInitialized;

        private static readonly Color BeamPrepCol = new Color(0.62f, 0.86f, 1.00f, 1.0f);
        private static readonly Color BeamBossCol = new Color(1.00f, 0.34f, 0.30f, 1.0f);
        private static readonly Color BeamGoldCol = new Color(1.00f, 0.86f, 0.42f, 1.0f);

        private static readonly Color HoloCyanCol = new Color(0.28f, 0.82f, 1.00f, 0.26f);
        private static readonly Color HoloBossCol = new Color(1.00f, 0.28f, 0.30f, 0.34f);
        private static readonly Color HoloGoldCol = new Color(1.00f, 0.82f, 0.28f, 0.38f);

        private void Awake()
        {
            Instance = this;
            InitBenchDefaults();
        }

        private void OnEnable()
        {
            Instance = this;
            InitBenchDefaults();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void InitBenchDefaults()
        {
            if (_benchInitialized) return;
            _benchInitialized = true;
            Color defCol = new Color(0.20f, 0.48f, 0.66f, 1f);
            for (int i = 0; i < _benchTargetColors.Length; i++)
            {
                _benchTargetColors[i] = defCol;
                _benchPulsing[i] = false;
            }
        }

        public void SetArenaState(bool isCombat, bool isBoss, bool isPoison = false)
        {
            _isCombat = isCombat;
            _isBoss = isBoss;
            _isPoison = isPoison;
        }

        public void TriggerGoldCelebrationWave()
        {
            _goldWavePhaseOverride = -1f;
            _goldWaveActive = true;
            _goldWaveTimer = 0f;
        }

        public void TriggerDefeatAlertPulse()
        {
            _defeatPulseTimer = DefeatPulseDuration;
        }

        public void UpdateBenchSlotStates(Color[] colors, bool[] pulsing)
        {
            InitBenchDefaults();
            if (colors == null || pulsing == null) return;
            int n = Mathf.Min(_benchTargetColors.Length, Mathf.Min(colors.Length, pulsing.Length));
            for (int i = 0; i < n; i++)
            {
                _benchTargetColors[i] = colors[i];
                _benchPulsing[i] = pulsing[i];
            }
        }

        public void DebugForceState(bool isCombat, bool isBoss, bool triggerGoldWave, float goldWavePhaseOverride = -1f)
        {
            _isCombat = isCombat;
            _isBoss = isBoss;
            _isPoison = false;
            _bossAlert = isBoss ? 1f : 0f;
            if (triggerGoldWave)
            {
                _goldWaveActive = true;
                _goldWaveTimer = 0f;
                _goldWavePhaseOverride = goldWavePhaseOverride;
            }
            else
            {
                _goldWaveActive = false;
                _goldWavePhaseOverride = -1f;
            }
            ApplyVisuals(0.016f);
        }

        private void Update()
        {
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            ApplyVisuals(dt);
        }

        private void ApplyVisuals(float dt)
        {
            float targetSpeed = (_isBoss || _isPoison) ? 1.15f : (_isCombat ? 0.80f : 0.22f);
            _scrollSpeed = Mathf.Lerp(_scrollSpeed, targetSpeed, dt * 3.5f);
            _scrollOffset += dt * _scrollSpeed;

            float targetBoss = (_isBoss || _isPoison) ? 1f : 0f;
            _bossAlert = Mathf.MoveTowards(_bossAlert, targetBoss, dt * 2.2f);
            _defeatPulseTimer = Mathf.Max(0f, _defeatPulseTimer - dt);
            float defeatAmt = _defeatPulseTimer > 0f ? Mathf.Sin((_defeatPulseTimer / DefeatPulseDuration) * Mathf.PI) : 0f;
            float alertFactor = Mathf.Clamp01(Mathf.Max(_bossAlert, defeatAmt));

            float waveAmt = 0f;
            float waveCenter = -0.5f;
            if (_goldWaveActive)
            {
                if (_goldWavePhaseOverride >= 0f)
                {
                    waveAmt = 1.0f;
                    waveCenter = _goldWavePhaseOverride;
                }
                else
                {
                    _goldWaveTimer += dt;
                    float t = Mathf.Clamp01(_goldWaveTimer / GoldWaveDuration);
                    waveCenter = Mathf.Lerp(-0.25f, 1.25f, t);
                    waveAmt = Mathf.Sin(t * Mathf.PI);
                    if (_goldWaveTimer >= GoldWaveDuration) _goldWaveActive = false;
                }
            }

            // 1. Update 3 perimeter LED ribbons with staggered wave phase so the golden ripple sweeps around
            for (int i = 0; i < LedRibbonMaterials.Count; i++)
            {
                var mat = LedRibbonMaterials[i];
                if (mat == null) continue;
                mat.SetFloat(ScrollOffsetId, _scrollOffset);
                mat.SetFloat(BossAlertId, alertFactor);
                mat.SetFloat(GoldWaveAmountId, waveAmt);
                float phaseShift = (i == 0) ? -0.10f : (i == 1 ? 0.0f : 0.10f);
                mat.SetFloat(GoldWaveCenterId, waveCenter + phaseShift);
            }

            // 2. Update 4 volumetric floodlight cones
            Color beamCol = Color.Lerp(BeamPrepCol, BeamBossCol, alertFactor);
            if (waveAmt > 0.01f) beamCol = Color.Lerp(beamCol, BeamGoldCol, waveAmt * 0.65f);
            float beamPulse = 1f + (alertFactor * 0.18f * Mathf.Sin(Time.unscaledTime * 5.2f)) + waveAmt * 0.25f;
            for (int i = 0; i < BeamMaterials.Count; i++)
            {
                var bm = BeamMaterials[i];
                if (bm == null) continue;
                float baseOp = i < BeamBaseOpacities.Count ? BeamBaseOpacities[i] : 0.10f;
                bm.SetColor(BeamColorId, beamCol);
                bm.SetFloat(BeamOpacityId, Mathf.Clamp(baseOp * beamPulse, 0.02f, 0.22f));
            }

            // 3. Rotate & breathe center holographic floor reticle
            if (CenterHoloRingTransform != null)
            {
                float rotDegPerSec = _isBoss ? 48f : (_isCombat ? 28f : 12f);
                CenterHoloRingTransform.Rotate(0f, 0f, rotDegPerSec * dt, Space.Self);
            }
            if (CenterHoloRingMat != null)
            {
                Color hc = Color.Lerp(HoloCyanCol, HoloBossCol, alertFactor);
                if (waveAmt > 0.01f) hc = Color.Lerp(hc, HoloGoldCol, waveAmt * 0.78f);
                float breathe = 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * (_isBoss ? 4.5f : 1.8f));
                hc.a *= breathe;
                CenterHoloRingMat.SetColor(BaseColorId, hc);
                CenterHoloRingMat.color = hc;
            }

            // 4. Subtle spectator crowd ambient shimmer + golden wave ripple
            float now = Time.unscaledTime;
            for (int i = 0; i < SpectatorGlowMats.Count; i++)
            {
                var sm = SpectatorGlowMats[i];
                if (sm == null) continue;
                float shimmer = 0.55f + 0.45f * Mathf.Sin(now * (1.6f + i * 0.35f) + i * 1.4f);
                Color baseCol = Color.Lerp(
                    new Color(0.50f, 0.85f, 1.25f, 1f),
                    new Color(1.35f, 0.34f, 0.34f, 1f),
                    alertFactor);
                if (waveAmt > 0.01f)
                {
                    float gFactor = waveAmt * (0.65f + 0.35f * Mathf.Sin(now * 8f + i));
                    baseCol = Color.Lerp(baseCol, new Color(1.85f, 1.42f, 0.45f, 1f), gFactor);
                }
                Color finalCol = baseCol * (0.48f + 0.65f * shimmer);
                sm.SetColor(BaseColorId, finalCol);
                sm.color = finalCol;
            }

            // 5. Breathing LED strips on the 8 bench staging slots
            if (BenchSlotLedMats != null)
            {
                for (int i = 0; i < BenchSlotLedMats.Length; i++)
                {
                    var lm = BenchSlotLedMats[i];
                    if (lm == null) continue;
                    Color tc = i < _benchTargetColors.Length ? _benchTargetColors[i] : new Color(0.20f, 0.48f, 0.66f, 1f);
                    bool pulse = i < _benchPulsing.Length && _benchPulsing[i];
                    float mult = pulse ? (0.72f + 0.58f * (0.5f + 0.5f * Mathf.Sin(now * 3.6f + i * 0.6f))) : 1.0f;
                    Color outCol = tc * mult;
                    outCol.a = 1f;
                    lm.SetColor(BaseColorId, outCol);
                    lm.color = outCol;
                }
            }

            // 6. Subtle pulse on court edge LEDs during boss alert or gold celebration wave
            if (CourtEdgeCyanMats.Count > 0 || CourtEdgeAmberMats.Count > 0)
            {
                float edgePulse = 1f + (alertFactor * 0.25f * Mathf.Sin(now * 5.6f)) + waveAmt * 0.45f;
                Color cCyan = Color.Lerp(new Color(0.32f, 1.32f, 1.85f), new Color(1.65f, 0.30f, 0.28f), alertFactor * 0.65f);
                if (waveAmt > 0.01f) cCyan = Color.Lerp(cCyan, new Color(1.80f, 1.38f, 0.36f), waveAmt * 0.8f);
                cCyan *= edgePulse;
                cCyan.a = 1f;
                for (int i = 0; i < CourtEdgeCyanMats.Count; i++)
                {
                    var m = CourtEdgeCyanMats[i];
                    if (m == null) continue;
                    m.SetColor(BaseColorId, cCyan);
                    m.color = cCyan;
                }

                Color cAmb = Color.Lerp(new Color(1.68f, 0.90f, 0.28f), new Color(1.68f, 0.24f, 0.24f), alertFactor * 0.65f);
                if (waveAmt > 0.01f) cAmb = Color.Lerp(cAmb, new Color(1.85f, 1.46f, 0.42f), waveAmt * 0.8f);
                cAmb *= edgePulse;
                cAmb.a = 1f;
                for (int i = 0; i < CourtEdgeAmberMats.Count; i++)
                {
                    var m = CourtEdgeAmberMats[i];
                    if (m == null) continue;
                    m.SetColor(BaseColorId, cAmb);
                    m.color = cAmb;
                }
            }
        }
    }
}
