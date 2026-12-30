using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArknightsAutoChess
{
    /// <summary>
    /// Centralized 2D UI & arena audio manager with extensible Resources/Audio/&lt;key&gt; clip override
    /// support, studio-grade procedural synthesis fallback, pooled polyphony, per-key unscaled-time
    /// cooldown throttling, soft limiting, and mute toggling.
    /// </summary>
    public class ArenaAudioManager : MonoBehaviour
    {
        public const int SampleRate = 44100;
        private const int PoolSize = 12;
        private const string PrefKey_MasterVol = "ZCC_MasterVol";
        private const string PrefKey_SfxVol = "ZCC_SfxVol";
        private const string PrefKey_Muted = "ZCC_Muted";

        public static ArenaAudioManager Instance { get; private set; }

        public bool Muted { get; private set; }
        public float MasterVolume { get; set; } = 0.85f;
        public float SfxVolume { get; set; } = 0.90f;

        private readonly List<AudioSource> _pool = new List<AudioSource>(PoolSize);
        private int _nextPoolIndex;
        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>(24);
        private readonly Dictionary<string, float> _lastPlayTime = new Dictionary<string, float>(24);
        private bool _initialized;

        public IReadOnlyDictionary<string, AudioClip> Clips => _clips;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            InitializeIfNeeded();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void InitializeIfNeeded()
        {
            if (_initialized) return;
            _initialized = true;
            MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefKey_MasterVol, 0.85f));
            SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefKey_SfxVol, 0.90f));
            Muted = PlayerPrefs.GetInt(PrefKey_Muted, 0) != 0;
            EnsureAudioListener();
            BuildSourcePool();
            RegisterPart1Clips();
            RegisterSynthesisClips();
            RegisterRoundFlowClips();
        }

        private void EnsureAudioListener()
        {
            if (FindAnyObjectByType<AudioListener>() != null) return;
            var cam = Camera.main;
            if (cam != null) cam.gameObject.AddComponent<AudioListener>();
            else gameObject.AddComponent<AudioListener>();
        }

        private void BuildSourcePool()
        {
            if (_pool.Count > 0) return;
            var poolRoot = new GameObject("AudioSourcePool");
            poolRoot.transform.SetParent(transform, false);
            for (int i = 0; i < PoolSize; i++)
            {
                var src = poolRoot.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 0f;
                src.priority = 128;
                _pool.Add(src);
            }
        }

        private void RegisterPart1Clips()
        {
            // 1. Shop Buy (tiered 1~5 cost)
            LoadOrSynthesize("shop_buy_c1", () => SynthShopBuy(1));
            LoadOrSynthesize("shop_buy_c2", () => SynthShopBuy(2));
            LoadOrSynthesize("shop_buy_c3", () => SynthShopBuy(3));
            LoadOrSynthesize("shop_buy_c4", () => SynthShopBuy(4));
            LoadOrSynthesize("shop_buy_c5", () => SynthShopBuy(5));

            // 2. Refresh Shop + Miracle Free Refresh
            LoadOrSynthesize("shop_refresh", SynthShopRefresh);
            LoadOrSynthesize("shop_miracle_free", SynthMiracleFree);

            // 3. Freeze / Unfreeze Shop
            LoadOrSynthesize("shop_freeze", () => SynthShopFreeze(true));
            LoadOrSynthesize("shop_unfreeze", () => SynthShopFreeze(false));

            // 4. Sell Unit / Coin Clink
            LoadOrSynthesize("shop_sell_small", () => SynthShopSell(false));
            LoadOrSynthesize("shop_sell_big", () => SynthShopSell(true));

            // 5. Economy Gold Burst (远见 / 投资人 / 奇迹 / 招财 / 回合收益)
            LoadOrSynthesize("economy_gold_small", () => SynthGoldBurst(false));
            LoadOrSynthesize("economy_gold_burst", () => SynthGoldBurst(true));

            // 6. Buy XP & Level Up (升本)
            LoadOrSynthesize("shop_buy_xp", SynthBuyXp);
            LoadOrSynthesize("shop_level_up", SynthLevelUp);

            // 7. Invalid Action / Insufficient Gold / Pop Full / Bench Full
            LoadOrSynthesize("ui_error", SynthInvalidAction);
        }

        private void RegisterSynthesisClips()
        {
            LoadOrSynthesize("star_up_2", SynthStarUp2);
            LoadOrSynthesize("star_up_3", SynthStarUp3);
        }

        private void RegisterRoundFlowClips()
        {
            LoadOrSynthesize("prep_tick_warn", SynthPrepTickWarn);
            LoadOrSynthesize("prep_tick_urgent", SynthPrepTickUrgent);
            LoadOrSynthesize("prep_combat_start", SynthPrepCombatStart);
            LoadOrSynthesize("round_victory", SynthRoundVictory);
            LoadOrSynthesize("round_defeat", SynthRoundDefeat);
            LoadOrSynthesize("player_hp_loss", SynthPlayerHpLoss);
        }

        private AudioClip LoadOrSynthesize(string key, Func<AudioClip> synth)
        {
            if (_clips.TryGetValue(key, out var cached) && cached != null) return cached;
            var custom = Resources.Load<AudioClip>("Audio/" + key);
            var clip = custom != null ? custom : synth();
            _clips[key] = clip;
            return clip;
        }

        public void SetMuted(bool muted)
        {
            Muted = muted;
            PlayerPrefs.SetInt(PrefKey_Muted, muted ? 1 : 0);
            PlayerPrefs.Save();
            if (Muted)
            {
                for (int i = 0; i < _pool.Count; i++)
                {
                    if (_pool[i] != null && _pool[i].isPlaying)
                        _pool[i].Stop();
                }
            }
        }

        public void SetMasterVolume(float volume)
        {
            MasterVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(PrefKey_MasterVol, MasterVolume);
            PlayerPrefs.Save();
        }

        public void SetSfxVolume(float volume)
        {
            SfxVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(PrefKey_SfxVol, SfxVolume);
            PlayerPrefs.Save();
        }

        public void PlayTestChime()
        {
            InitializeIfNeeded();
            if (Muted) return;
            PlayClip("shop_buy_c3", 0.85f, 1.0f, 1.0f, 0.02f);
        }

        public bool ToggleMute()
        {
            SetMuted(!Muted);
            return Muted;
        }

        private void PlayClip(string key, float volume = 1f, float pitchMin = 1f, float pitchMax = 1f, float minInterval = 0.04f)
        {
            InitializeIfNeeded();
            if (Muted || !_clips.TryGetValue(key, out var clip) || clip == null) return;

            float now = Time.unscaledTime;
            if (minInterval > 0f && _lastPlayTime.TryGetValue(key, out float prev) && (now - prev) < minInterval)
                return;
            _lastPlayTime[key] = now;

            AudioSource src = AcquireSource();
            if (src == null) return;
            src.pitch = Mathf.Approximately(pitchMin, pitchMax) ? pitchMin : UnityEngine.Random.Range(pitchMin, pitchMax);
            src.volume = Mathf.Clamp01(volume * SfxVolume * MasterVolume);
            src.PlayOneShot(clip);
        }

        private AudioSource AcquireSource()
        {
            for (int i = 0; i < _pool.Count; i++)
            {
                var s = _pool[i];
                if (s != null && !s.isPlaying) return s;
            }
            if (_pool.Count == 0) return null;
            var stolen = _pool[_nextPoolIndex % _pool.Count];
            _nextPoolIndex = (_nextPoolIndex + 1) % _pool.Count;
            return stolen;
        }

        // ==================== Part 1: Shop & Economy Public API ====================

        public void PlayShopBuy(int unitCost)
        {
            int c = Mathf.Clamp(unitCost, 1, 5);
            float vol = c == 5 ? 0.92f : (0.76f + 0.03f * c);
            PlayClip($"shop_buy_c{c}", vol, 0.99f, 1.01f, 0.035f);
        }

        public void PlayShopRefresh(bool miracleTriggered, bool usedMiracleFree)
        {
            PlayClip("shop_refresh", 0.72f, 0.97f, 1.03f, 0.045f);
            if (miracleTriggered || usedMiracleFree)
                PlayMiracleFreeChime();
        }

        public void PlayMiracleFreeChime()
        {
            PlayClip("shop_miracle_free", 0.85f, 0.99f, 1.02f, 0.07f);
        }

        public void PlayShopFreeze(bool frozen)
        {
            PlayClip(frozen ? "shop_freeze" : "shop_unfreeze", 0.74f, 0.99f, 1.01f, 0.04f);
        }

        public void PlayShopSell(int goldGained)
        {
            bool big = goldGained >= 4;
            PlayClip(big ? "shop_sell_big" : "shop_sell_small", big ? 0.84f : 0.76f, 0.98f, 1.03f, 0.04f);
        }

        public void PlayGoldBurst(int goldAmount)
        {
            if (goldAmount <= 0) return;
            bool burst = goldAmount >= 6;
            PlayClip(burst ? "economy_gold_burst" : "economy_gold_small", burst ? 0.88f : 0.72f, 0.98f, 1.03f, 0.06f);
        }

        public void PlayBuyXp()
        {
            PlayClip("shop_buy_xp", 0.78f, 0.99f, 1.01f, 0.04f);
        }

        public void PlayLevelUp(int newLevel)
        {
            float pitch = 1f + 0.015f * Mathf.Clamp(newLevel - 2, 0, 8);
            PlayClip("shop_level_up", 0.92f, pitch, pitch, 0.12f);
        }

        public void PlayInvalidAction()
        {
            PlayClip("ui_error", 0.76f, 0.98f, 1.02f, 0.08f);
        }

        public void PlayStarUpgrade(int newStar, int unitCost)
        {
            int c = Mathf.Clamp(unitCost, 1, 5);
            float pitch = 0.96f + 0.025f * (c - 1);
            if (newStar >= 3)
                PlayClip("star_up_3", 0.96f, pitch, pitch, 0.15f);
            else if (newStar == 2)
                PlayClip("star_up_2", 0.88f, pitch, pitch, 0.08f);
        }

        public void PlayPrepCountdownTick(int secondsLeft)
        {
            if (secondsLeft <= 0 || secondsLeft > 10) return;
            if (secondsLeft <= 3)
            {
                float pitch = 1.0f + (3 - secondsLeft) * 0.06f;
                PlayClip("prep_tick_urgent", 0.86f, pitch, pitch, 0.20f);
            }
            else
            {
                float pitch = 0.94f + (10 - secondsLeft) * 0.015f;
                PlayClip("prep_tick_warn", 0.62f, pitch, pitch, 0.20f);
            }
        }

        public void PlayCombatStart()
        {
            PlayClip("prep_combat_start", 0.82f, 0.99f, 1.01f, 0.15f);
        }

        public void PlayRoundVictory()
        {
            PlayClip("round_victory", 0.92f, 1.0f, 1.0f, 0.25f);
        }

        public void PlayRoundDefeat()
        {
            PlayClip("round_defeat", 0.88f, 1.0f, 1.0f, 0.25f);
        }

        public void PlayPlayerHpLoss(int hpLoss)
        {
            float pitch = Mathf.Clamp(1.06f - hpLoss * 0.01f, 0.84f, 1.04f);
            float vol = Mathf.Clamp(0.82f + hpLoss * 0.008f, 0.82f, 0.96f);
            PlayClip("player_hp_loss", vol, pitch, pitch, 0.12f);
        }

        // ==================== Procedural Studio-Grade Synthesis ====================

        private static AudioClip CreateClip(string name, float durationSec, Action<float[], int> writer)
        {
            int count = Mathf.Max(1, Mathf.RoundToInt(durationSec * SampleRate));
            float[] samples = new float[count];
            writer(samples, SampleRate);

            int fadeSamples = Mathf.Min(count / 4, Mathf.RoundToInt(0.003f * SampleRate));
            for (int i = 0; i < count; i++)
            {
                float s = samples[i];
                if (float.IsNaN(s) || float.IsInfinity(s)) s = 0f;

                if (fadeSamples > 0)
                {
                    if (i < fadeSamples) s *= i / (float)fadeSamples;
                    else if (i >= count - fadeSamples) s *= (count - 1 - i) / (float)fadeSamples;
                }

                // Soft limiter prevents clipping and digital harshness
                samples[i] = (float)Math.Tanh(s * 1.15f) * 0.82f;
            }

            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static void AddTone(float[] buf, int sr, float startSec, float durSec, float freq0, float freq1, float amp, float decay, float harmonic5th = 0f)
        {
            int start = Mathf.Max(0, Mathf.RoundToInt(startSec * sr));
            int len = Mathf.RoundToInt(durSec * sr);
            int end = Mathf.Min(buf.Length, start + len);
            double phase = 0.0;
            double phase5 = 0.0;
            float invSr = 1f / sr;
            for (int i = start; i < end; i++)
            {
                float t = (i - start) * invSr;
                float u = durSec > 0f ? Mathf.Clamp01(t / durSec) : 1f;
                float freq = Mathf.Lerp(freq0, freq1, u);
                float env = Mathf.Min(1f, t / 0.0035f) * Mathf.Exp(-decay * t);
                phase += 2.0 * Math.PI * freq * invSr;
                float val = (float)Math.Sin(phase);
                if (harmonic5th > 0f)
                {
                    phase5 += 2.0 * Math.PI * freq * 1.4983 * invSr;
                    val += (float)Math.Sin(phase5) * harmonic5th;
                }
                buf[i] += val * amp * env;
            }
        }

        private static void AddCoinBell(float[] buf, int sr, float startSec, float durSec, float baseFreq, float amp)
        {
            int start = Mathf.Max(0, Mathf.RoundToInt(startSec * sr));
            int end = Mathf.Min(buf.Length, start + Mathf.RoundToInt(durSec * sr));
            float invSr = 1f / sr;
            double w1 = 2.0 * Math.PI * baseFreq;
            double w2 = w1 * 2.756;
            double w3 = w1 * 4.070;
            for (int i = start; i < end; i++)
            {
                float t = (i - start) * invSr;
                float atk = Mathf.Min(1f, t / 0.0018f);
                float p1 = (float)Math.Sin(w1 * t) * Mathf.Exp(-14f * t);
                float p2 = (float)Math.Sin(w2 * t) * Mathf.Exp(-24f * t) * 0.42f;
                float p3 = (float)Math.Sin(w3 * t) * Mathf.Exp(-34f * t) * 0.22f;
                buf[i] += (p1 + p2 + p3) * amp * atk;
            }
        }

        private static void AddFilteredClick(float[] buf, int sr, float startSec, float durSec, float amp, float lpAlpha, System.Random rng)
        {
            int start = Mathf.Max(0, Mathf.RoundToInt(startSec * sr));
            int end = Mathf.Min(buf.Length, start + Mathf.RoundToInt(durSec * sr));
            float invSr = 1f / sr;
            float lp = 0f;
            float prevLp = 0f;
            for (int i = start; i < end; i++)
            {
                float t = (i - start) * invSr;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += lpAlpha * (white - lp);
                // Mild high-pass removes muddy sub rumble on short mechanical ticks
                float hp = lp - prevLp * 0.85f;
                prevLp = lp;
                float env = Mathf.Min(1f, t / 0.0012f) * Mathf.Exp(-t * (4.5f / Mathf.Max(0.005f, durSec)));
                buf[i] += hp * amp * env;
            }
        }

        private static AudioClip SynthShopBuy(int cost)
        {
            float[] roots = { 523.25f, 587.33f, 659.25f, 783.99f, 880.00f }; // C5 D5 E5 G5 A5
            float root = roots[Mathf.Clamp(cost - 1, 0, 4)];
            float dur = cost == 5 ? 0.36f : 0.24f;
            var rng = new System.Random(100 + cost * 37);

            return CreateClip($"shop_buy_c{cost}", dur, (buf, sr) =>
            {
                // Crisp tactile card-snap transient
                AddFilteredClick(buf, sr, 0f, 0.014f, 0.38f, 0.42f, rng);
                // Two-note metallic chip-insert chime
                AddTone(buf, sr, 0.000f, 0.14f, root, root * 1.005f, 0.36f, 22f, 0.22f);
                AddTone(buf, sr, 0.042f, 0.18f, root * 1.25f, root * 1.25f, 0.32f, 16f, 0.18f);

                // Premium golden major-9th shimmering tail for 5-cost purchases
                if (cost == 5)
                {
                    AddCoinBell(buf, sr, 0.070f, 0.26f, 880.00f, 0.20f);  // A5
                    AddCoinBell(buf, sr, 0.105f, 0.25f, 1318.51f, 0.18f); // E6
                    AddCoinBell(buf, sr, 0.140f, 0.22f, 1975.53f, 0.16f); // B6
                }
            });
        }

        private static AudioClip SynthShopRefresh()
        {
            var rng = new System.Random(2026);
            return CreateClip("shop_refresh", 0.16f, (buf, sr) =>
            {
                // 3 crisp holographic card-flip micro-ticks
                AddFilteredClick(buf, sr, 0.000f, 0.024f, 0.34f, 0.48f, rng);
                AddFilteredClick(buf, sr, 0.028f, 0.026f, 0.30f, 0.56f, rng);
                AddFilteredClick(buf, sr, 0.056f, 0.032f, 0.28f, 0.64f, rng);
                // Light airy rising sweep
                AddTone(buf, sr, 0.000f, 0.14f, 680f, 1280f, 0.16f, 18f, 0f);
            });
        }

        private static AudioClip SynthMiracleFree()
        {
            return CreateClip("shop_miracle_free", 0.38f, (buf, sr) =>
            {
                // Bright crystalline ascending lucky bell arpeggio (E6 -> B6 -> E7)
                AddCoinBell(buf, sr, 0.000f, 0.30f, 1318.51f, 0.30f);
                AddCoinBell(buf, sr, 0.058f, 0.28f, 1975.53f, 0.26f);
                AddCoinBell(buf, sr, 0.118f, 0.26f, 2637.02f, 0.22f);
                AddTone(buf, sr, 0.000f, 0.34f, 659.25f, 659.25f, 0.14f, 9f, 0.18f);
            });
        }

        private static AudioClip SynthShopFreeze(bool frozen)
        {
            var rng = new System.Random(frozen ? 311 : 317);
            return CreateClip(frozen ? "shop_freeze" : "shop_unfreeze", frozen ? 0.17f : 0.15f, (buf, sr) =>
            {
                AddFilteredClick(buf, sr, 0f, 0.015f, frozen ? 0.38f : 0.28f, frozen ? 0.58f : 0.45f, rng);
                if (frozen)
                {
                    AddCoinBell(buf, sr, 0.006f, 0.13f, 880.00f, 0.24f);   // A5
                    AddCoinBell(buf, sr, 0.048f, 0.12f, 1318.51f, 0.26f);  // E6
                }
                else
                {
                    AddCoinBell(buf, sr, 0.006f, 0.11f, 1318.51f, 0.22f);  // E6
                    AddCoinBell(buf, sr, 0.044f, 0.10f, 987.77f, 0.22f);   // B5
                }
            });
        }

        private static AudioClip SynthShopSell(bool big)
        {
            return CreateClip(big ? "shop_sell_big" : "shop_sell_small", big ? 0.32f : 0.22f, (buf, sr) =>
            {
                if (big)
                {
                    AddCoinBell(buf, sr, 0.000f, 0.22f, 2240f, 0.28f);
                    AddCoinBell(buf, sr, 0.052f, 0.22f, 2680f, 0.26f);
                    AddCoinBell(buf, sr, 0.104f, 0.21f, 3160f, 0.28f);
                }
                else
                {
                    AddCoinBell(buf, sr, 0.000f, 0.20f, 2350f, 0.30f);
                    AddCoinBell(buf, sr, 0.036f, 0.16f, 3120f, 0.18f);
                }
            });
        }

        private static AudioClip SynthGoldBurst(bool burst)
        {
            return CreateClip(burst ? "economy_gold_burst" : "economy_gold_small", burst ? 0.48f : 0.24f, (buf, sr) =>
            {
                if (burst)
                {
                    float[] times = { 0.000f, 0.055f, 0.108f, 0.158f, 0.210f, 0.265f };
                    float[] freqs = { 1975f, 2217f, 2489f, 2637f, 2960f, 3322f };
                    for (int i = 0; i < times.Length; i++)
                    {
                        AddCoinBell(buf, sr, times[i], 0.20f, freqs[i], 0.22f);
                    }
                    // Warm golden harmonic undertone
                    AddTone(buf, sr, 0.000f, 0.42f, 523.25f, 523.25f, 0.14f, 7f, 0.24f);
                    AddTone(buf, sr, 0.080f, 0.36f, 783.99f, 783.99f, 0.12f, 8f, 0.15f);
                }
                else
                {
                    AddCoinBell(buf, sr, 0.000f, 0.19f, 2217f, 0.26f);
                    AddCoinBell(buf, sr, 0.062f, 0.17f, 2960f, 0.24f);
                }
            });
        }

        private static AudioClip SynthBuyXp()
        {
            return CreateClip("shop_buy_xp", 0.22f, (buf, sr) =>
            {
                // Warm sub-thump
                AddTone(buf, sr, 0f, 0.14f, 135f, 220f, 0.34f, 18f, 0f);
                // Clean rising energy synth sweep
                AddTone(buf, sr, 0f, 0.20f, 330f, 660f, 0.30f, 12f, 0.20f);
                // Soft harmonic shimmer
                AddTone(buf, sr, 0.055f, 0.16f, 990f, 1320f, 0.16f, 16f, 0f);
            });
        }

        private static AudioClip SynthLevelUp()
        {
            return CreateClip("shop_level_up", 0.56f, (buf, sr) =>
            {
                // Punchy esports rank-up sub impact
                AddTone(buf, sr, 0.000f, 0.26f, 130.81f, 98.00f, 0.36f, 10f, 0f);
                // Ascending major-7th/octave synth-brass chord (C5 -> G5 -> B5 -> C6)
                AddTone(buf, sr, 0.000f, 0.50f, 523.25f, 523.25f, 0.24f, 5.5f, 0.26f);
                AddTone(buf, sr, 0.060f, 0.46f, 783.99f, 783.99f, 0.22f, 5.8f, 0.22f);
                AddTone(buf, sr, 0.120f, 0.42f, 987.77f, 987.77f, 0.20f, 6.2f, 0.18f);
                AddTone(buf, sr, 0.185f, 0.36f, 1046.50f, 1046.50f, 0.24f, 6.0f, 0.22f);
                // Airy crown sparkle
                AddCoinBell(buf, sr, 0.190f, 0.34f, 2093.00f, 0.18f);
            });
        }

        private static AudioClip SynthInvalidAction()
        {
            return CreateClip("ui_error", 0.18f, (buf, sr) =>
            {
                // Soft low muted double-thud (zero harsh buzz)
                AddTone(buf, sr, 0.000f, 0.075f, 175f, 152f, 0.38f, 28f, 0f);
                AddTone(buf, sr, 0.072f, 0.095f, 130f, 110f, 0.40f, 26f, 0f);
            });
        }

        private static AudioClip SynthStarUp2()
        {
            var rng = new System.Random(202);
            return CreateClip("star_up_2", 0.52f, (buf, sr) =>
            {
                // Quick fusion charge swoosh (0.00..0.09s)
                AddTone(buf, sr, 0.000f, 0.095f, 360f, 740f, 0.22f, 10f, 0.18f);
                AddFilteredClick(buf, sr, 0.030f, 0.055f, 0.22f, 0.36f, rng);
                // Crisp metallic fusion lock transient at 0.085s
                AddFilteredClick(buf, sr, 0.085f, 0.018f, 0.44f, 0.58f, rng);
                // Energetic bright silver-blue 2★ ascending chord (D5 -> A5 -> D6)
                AddTone(buf, sr, 0.085f, 0.40f, 587.33f, 587.33f, 0.26f, 7.2f, 0.26f);
                AddTone(buf, sr, 0.130f, 0.36f, 880.00f, 880.00f, 0.24f, 7.5f, 0.22f);
                AddTone(buf, sr, 0.175f, 0.33f, 1174.66f, 1174.66f, 0.24f, 7.8f, 0.20f);
                // Crystal bell shimmer
                AddCoinBell(buf, sr, 0.175f, 0.32f, 1760.00f, 0.20f);
            });
        }

        private static AudioClip SynthStarUp3()
        {
            var rng = new System.Random(303);
            return CreateClip("star_up_3", 0.98f, (buf, sr) =>
            {
                // Phase A (0.00..0.17s): tense rising energy suction/charge sweep
                AddTone(buf, sr, 0.000f, 0.175f, 240f, 960f, 0.24f, 4.5f, 0.28f);
                AddTone(buf, sr, 0.020f, 0.155f, 360f, 1440f, 0.14f, 5.0f, 0f);
                AddFilteredClick(buf, sr, 0.055f, 0.105f, 0.20f, 0.32f, rng);

                // Phase B (0.165s): heavy resonant hammer/anvil sub-impact
                AddTone(buf, sr, 0.165f, 0.38f, 165f, 58f, 0.44f, 7.5f, 0f);
                AddFilteredClick(buf, sr, 0.165f, 0.022f, 0.48f, 0.52f, rng);
                AddCoinBell(buf, sr, 0.165f, 0.46f, 1174.66f, 0.22f);
                AddCoinBell(buf, sr, 0.168f, 0.36f, 2349.32f, 0.16f);

                // Phase C (0.17..0.95s): epic golden major-9th stadium fanfare chord
                AddTone(buf, sr, 0.170f, 0.76f, 523.25f, 523.25f, 0.22f, 3.8f, 0.24f);   // C5
                AddTone(buf, sr, 0.198f, 0.73f, 783.99f, 783.99f, 0.20f, 4.0f, 0.20f);   // G5
                AddTone(buf, sr, 0.226f, 0.70f, 987.77f, 987.77f, 0.18f, 4.2f, 0.18f);   // B5
                AddTone(buf, sr, 0.255f, 0.67f, 1174.66f, 1174.66f, 0.18f, 4.4f, 0.16f); // D6
                AddTone(buf, sr, 0.285f, 0.64f, 1318.51f, 1318.51f, 0.20f, 4.6f, 0.16f); // E6

                // Cascading high golden bells
                AddCoinBell(buf, sr, 0.230f, 0.44f, 1567.98f, 0.16f); // G6
                AddCoinBell(buf, sr, 0.295f, 0.42f, 1975.53f, 0.15f); // B6
                AddCoinBell(buf, sr, 0.355f, 0.40f, 2093.00f, 0.15f); // C7
                AddCoinBell(buf, sr, 0.420f, 0.38f, 2637.02f, 0.14f); // E7

                // Phase D (0.22..0.95s): subtle warm band-pass filtered arena crowd cheer swell
                int cheerStart = Mathf.RoundToInt(0.22f * sr);
                int cheerEnd = Mathf.Min(buf.Length, Mathf.RoundToInt(0.95f * sr));
                float invSr = 1f / sr;
                float lp1 = 0f, lp2 = 0f, hpPrev = 0f;
                for (int i = cheerStart; i < cheerEnd; i++)
                {
                    float t = (i - cheerStart) * invSr;
                    float u = t / 0.73f;
                    // Smooth swell peaking around t=0.20s (~0.42s absolute)
                    float env = Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI);
                    env = env * env * Mathf.Exp(-1.6f * u) * 1.45f;
                    float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                    // Gentle band-pass (~500Hz..1900Hz vocal crowd warmth, zero harsh hiss)
                    lp1 += 0.24f * (white - lp1);
                    lp2 += 0.16f * (lp1 - lp2);
                    float bp = lp2 - hpPrev * 0.90f;
                    hpPrev = lp2;
                    buf[i] += bp * env * 0.14f;
                }
            });
        }

        private static AudioClip SynthPrepTickWarn()
        {
            var rng = new System.Random(401);
            return CreateClip("prep_tick_warn", 0.13f, (buf, sr) =>
            {
                AddFilteredClick(buf, sr, 0f, 0.012f, 0.34f, 0.56f, rng);
                AddTone(buf, sr, 0.000f, 0.105f, 880.00f, 868.00f, 0.34f, 26f, 0.16f);
                AddTone(buf, sr, 0.002f, 0.080f, 1320.00f, 1320.00f, 0.12f, 34f, 0f);
            });
        }

        private static AudioClip SynthPrepTickUrgent()
        {
            var rng = new System.Random(402);
            return CreateClip("prep_tick_urgent", 0.20f, (buf, sr) =>
            {
                // Tight low sub-tick + urgent double-accent esports countdown pulse
                AddTone(buf, sr, 0.000f, 0.075f, 220f, 165f, 0.32f, 28f, 0f);
                AddFilteredClick(buf, sr, 0.000f, 0.012f, 0.38f, 0.60f, rng);
                AddTone(buf, sr, 0.000f, 0.12f, 1174.66f, 1174.66f, 0.34f, 20f, 0.20f);
                AddTone(buf, sr, 0.058f, 0.13f, 1567.98f, 1567.98f, 0.32f, 18f, 0.16f);
            });
        }

        private static AudioClip SynthPrepCombatStart()
        {
            var rng = new System.Random(403);
            return CreateClip("prep_combat_start", 0.42f, (buf, sr) =>
            {
                // Deep esports arena start horn swell
                AddTone(buf, sr, 0.000f, 0.36f, 130.81f, 261.63f, 0.38f, 6.2f, 0.30f);
                AddFilteredClick(buf, sr, 0.015f, 0.025f, 0.34f, 0.46f, rng);
                // Crisp C5 / G5 / C6 tactical ignition chime
                AddTone(buf, sr, 0.020f, 0.36f, 523.25f, 523.25f, 0.22f, 6.8f, 0.18f);
                AddTone(buf, sr, 0.052f, 0.33f, 783.99f, 783.99f, 0.20f, 7.2f, 0.16f);
                AddCoinBell(buf, sr, 0.075f, 0.32f, 1046.50f, 0.22f);
            });
        }

        private static AudioClip SynthRoundVictory()
        {
            var rng = new System.Random(404);
            return CreateClip("round_victory", 0.82f, (buf, sr) =>
            {
                // Bright metallic strike
                AddFilteredClick(buf, sr, 0f, 0.018f, 0.40f, 0.56f, rng);
                AddTone(buf, sr, 0.000f, 0.28f, 146.83f, 130.81f, 0.30f, 8.5f, 0f);
                // Ascending major triad/octave synth-brass (C5 -> E5 -> G5 -> C6 -> E6)
                AddTone(buf, sr, 0.000f, 0.68f, 523.25f, 523.25f, 0.22f, 4.2f, 0.24f);
                AddTone(buf, sr, 0.052f, 0.64f, 659.25f, 659.25f, 0.20f, 4.4f, 0.20f);
                AddTone(buf, sr, 0.105f, 0.60f, 783.99f, 783.99f, 0.20f, 4.5f, 0.18f);
                AddTone(buf, sr, 0.158f, 0.58f, 1046.50f, 1046.50f, 0.22f, 4.6f, 0.18f);
                AddTone(buf, sr, 0.210f, 0.54f, 1318.51f, 1318.51f, 0.18f, 4.8f, 0.14f);
                // Shimmering high bells
                AddCoinBell(buf, sr, 0.180f, 0.42f, 1567.98f, 0.16f); // G6
                AddCoinBell(buf, sr, 0.245f, 0.42f, 2093.00f, 0.16f); // C7
                // Brief warm filtered arena cheer swell (0.18..0.78s)
                int c0 = Mathf.RoundToInt(0.18f * sr);
                int c1 = Mathf.Min(buf.Length, Mathf.RoundToInt(0.78f * sr));
                float invSr = 1f / sr;
                float lp1 = 0f, lp2 = 0f, hpPrev = 0f;
                for (int i = c0; i < c1; i++)
                {
                    float t = (i - c0) * invSr;
                    float u = t / 0.60f;
                    float env = Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI);
                    env = env * env * Mathf.Exp(-1.4f * u) * 1.3f;
                    float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                    lp1 += 0.23f * (white - lp1);
                    lp2 += 0.15f * (lp1 - lp2);
                    float bp = lp2 - hpPrev * 0.90f;
                    hpPrev = lp2;
                    buf[i] += bp * env * 0.12f;
                }
            });
        }

        private static AudioClip SynthRoundDefeat()
        {
            return CreateClip("round_defeat", 0.78f, (buf, sr) =>
            {
                // Muted deep sub-boom
                AddTone(buf, sr, 0.000f, 0.56f, 120f, 55f, 0.42f, 4.8f, 0f);
                // Solemn descending minor-7th warm low synth pad (D4 -> C4 -> A3)
                AddTone(buf, sr, 0.000f, 0.66f, 293.66f, 290.00f, 0.26f, 4.0f, 0.22f);
                AddTone(buf, sr, 0.140f, 0.58f, 261.63f, 258.00f, 0.24f, 4.2f, 0.20f);
                AddTone(buf, sr, 0.280f, 0.48f, 220.00f, 214.00f, 0.26f, 4.4f, 0.22f);
                AddTone(buf, sr, 0.280f, 0.48f, 110.00f, 106.00f, 0.20f, 4.6f, 0f);
            });
        }

        private static AudioClip SynthPlayerHpLoss()
        {
            var rng = new System.Random(405);
            return CreateClip("player_hp_loss", 0.42f, (buf, sr) =>
            {
                // Heavy low sub-punch
                AddTone(buf, sr, 0.000f, 0.34f, 148f, 44f, 0.52f, 8.2f, 0f);
                // Sharp metallic crack transient
                AddFilteredClick(buf, sr, 0.000f, 0.032f, 0.52f, 0.54f, rng);
                AddFilteredClick(buf, sr, 0.022f, 0.026f, 0.30f, 0.40f, rng);
                // Descending crimson alarm chirp
                AddTone(buf, sr, 0.010f, 0.26f, 540f, 260f, 0.28f, 9.5f, 0.18f);
            });
        }
    }
}
