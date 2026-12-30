using System.Collections.Generic;
using UnityEngine;

namespace ArknightsAutoChess
{
    /// <summary>
    /// Semantic VFX dispatcher and ground-zone visualizer:
    /// runs procedural URP tracers/rings/slashes now, with CustomVfxPrefabs hooks ready
    /// for dropping in original PRTS video/sprite effects later.
    /// </summary>
    public class VfxManager : MonoBehaviour
    {
        public readonly Dictionary<string, GameObject> CustomVfxPrefabs = new Dictionary<string, GameObject>();

        private class ProjectileFx
        {
            public Transform Tr;
            public Vector3 StartPos;
            public Vector3 TargetPos;
            public float Progress;
            public float Speed;
            public bool Lobbed;
            public Color Color;
            public System.Action OnHit;
        }

        private class RingFx
        {
            public Transform Tr;
            public float Age;
            public float Duration;
            public float MaxRadius;
        }

        private class LineFx
        {
            public Transform Tr;
            public float Age;
            public float Duration;
        }

        private class StyledSlashFx
        {
            public Transform Tr;
            public MeshRenderer Rend;
            public MaterialPropertyBlock Mpb;
            public float Age;
            public float Duration;
            public Vector3 StartScale;
            public Vector3 EndScale;
            public Quaternion BaseRotation;
            public float SpinStartDeg;
            public float SpinEndDeg;
            public Color StartColor;
            public Color EndColor;
            public bool FaceCamera;
        }

        private class StyledBoltFx
        {
            public Transform Root;
            public MeshRenderer OuterRend;
            public MeshRenderer CoreRend;
            public MaterialPropertyBlock OuterMpb;
            public MaterialPropertyBlock CoreMpb;
            public Vector3 StartPos;
            public Vector3 TargetPos;
            public float Progress;
            public float Speed;
            public Color OuterColor;
            public Color CoreColor;
            public string StyleKey;
            public float TrailTimer;
            public bool IsThinArrow;
            public bool IsCoin;
            public bool IsDarkOrb;
            public bool IsVacuole;
            public bool IsSolarOrb;
            public Transform TrailQuad;
            public float ArrowLength;
            public float MaxTrailLength;
            public float TotalDistance;
            public System.Action OnHit;
        }

        private class EvokerFireballFx
        {
            public int Id;
            public Transform Root;
            public Transform OrbQuad;
            public MeshRenderer OrbRenderer;
            public MaterialPropertyBlock Mpb;
            public Transform GroundGlow;
            public MeshRenderer GlowRenderer;
            public MaterialPropertyBlock GlowMpb;
            public Vector3 VelocityDir;
            public int Star = 1;
            public float SizeRatio = 0.47f;
            public float Age;
            public float Phase;
            public float BaseScale = 0.54f;
            public float TargetScale = 1.00f;
            public float TrailTimer;
            public float SmokeTimer;
            public float SparkTimer;
            public bool Dissipating;
            public float DissipateTimer;
        }

        private class BillboardParticleFx
        {
            public Transform Tr;
            public MeshRenderer Rend;
            public MaterialPropertyBlock Mpb;
            public Vector3 Velocity;
            public float Gravity;
            public float Drag;
            public float Age;
            public float Duration;
            public float StartScale;
            public float EndScale;
            public Color StartColor;
            public Color EndColor;
            public float SpinSpeed;
            public float Roll;
            public float Phase;
            public bool FaceCamera = true;
            public bool UseFireballShader;
        }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int PhaseId = Shader.PropertyToID("_Phase");
        private static readonly int IntensityId = Shader.PropertyToID("_Intensity");
        private static readonly int AlphaId = Shader.PropertyToID("_Alpha");
        private static readonly int TailDirId = Shader.PropertyToID("_TailDir");

        private readonly List<ProjectileFx> _projectiles = new List<ProjectileFx>();
        private readonly List<RingFx> _rings = new List<RingFx>();
        private readonly List<LineFx> _lines = new List<LineFx>();
        private readonly List<StyledSlashFx> _styledSlashes = new List<StyledSlashFx>();
        private readonly List<StyledBoltFx> _styledBolts = new List<StyledBoltFx>();
        private readonly Dictionary<int, EvokerFireballFx> _evokerFireballs = new Dictionary<int, EvokerFireballFx>();
        private readonly List<int> _evokerRemoveScratch = new List<int>();
        private readonly List<BillboardParticleFx> _particles = new List<BillboardParticleFx>();
        private readonly List<StarMergeFx> _starMerges = new List<StarMergeFx>();

        private class StarMergeFx
        {
            public List<SpineUnitActor> Absorbed = new List<SpineUnitActor>();
            public List<Vector3> StartPositions = new List<Vector3>();
            public List<Vector3> StartScales = new List<Vector3>();
            public List<Transform> Beams = new List<Transform>();
            public List<MaterialPropertyBlock> BeamMpbs = new List<MaterialPropertyBlock>();
            public List<Renderer> BeamRends = new List<Renderer>();
            public SpineUnitActor Target;
            public Vector3 FallbackTargetPos;
            public Transform SuctionRing;
            public Renderer SuctionRingRend;
            public MaterialPropertyBlock SuctionRingMpb;
            public Transform LightPillarCore;
            public Renderer LightPillarCoreRend;
            public MaterialPropertyBlock LightPillarCoreMpb;
            public Transform LightPillarGlow;
            public Renderer LightPillarGlowRend;
            public MaterialPropertyBlock LightPillarGlowMpb;
            public int NewStar;
            public float Age;
            public float PullDuration = 0.36f;
            public float TotalDuration = 0.96f;
            public bool BurstFired;
            public float TrailTimer;
            public Color CoreColor;
            public Color AccentColor;
        }
        private readonly Dictionary<string, GameObject> _zoneMarkers = new Dictionary<string, GameObject>();
        private readonly GameObject[] _poisonBands = new GameObject[4];

        private Material _glowMat;
        private Material _ringMat;
        private Material _discMat;
        private Material _poisonMat;
        private Material _fireballMat;
        private Material _softParticleMat;
        private Material _smokeMat;
        private Material _groundGlowMat;
        private Material _slashArcMat;
        private Material _boltStreakMat;
        private Material _clawCrossMat;
        private Material _spikeBurstMat;
        private Material _thinArrowMat;
        private Material _thinTrailMat;
        private Material _tileFrameMat;
        private Material _coinMat;
        private Material _snowflakeMat;
        private Material _darkOrbMat;
        private Material _crosshairMat;
        private Material _vacuoleMat;
        private Texture2D _ringTex;
        private Texture2D _discTex;
        private Texture2D _softParticleTex;
        private Texture2D _smokeTex;
        private Texture2D _slashArcTex;
        private Texture2D _boltStreakTex;
        private Texture2D _clawCrossTex;
        private Texture2D _spikeBurstTex;
        private Texture2D _thinArrowTex;
        private Texture2D _thinTrailTex;
        private Texture2D _tileFrameTex;
        private Texture2D _coinTex;
        private Texture2D _snowflakeTex;
        private Texture2D _darkOrbTex;
        private Texture2D _crosshairTex;
        private Texture2D _vacuoleTex;
        private Mesh _sphereMesh;
        private Mesh _quadMesh;

        private static Texture2D CreateRadialTexture(bool ringOnly)
        {
            const int size = 64;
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
                    float a;
                    if (ringOnly)
                    {
                        float ring = Mathf.Clamp01(1f - Mathf.Abs(r - 0.74f) / 0.22f);
                        float glow = Mathf.Clamp01(1f - r) * 0.30f;
                        a = Mathf.Clamp01(ring + glow) * (r <= 1f ? 1f : 0f);
                    }
                    else
                    {
                        a = Mathf.Clamp01((1f - r * r) * 0.55f) * (r <= 1f ? 1f : 0f);
                    }
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateSoftGlowTexture()
        {
            const int size = 64;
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
                    float r2 = dx * dx + dy * dy;
                    float a = r2 < 1f ? Mathf.Exp(-r2 * 3.8f) * Mathf.Clamp01((1f - Mathf.Sqrt(r2)) * 4f) : 0f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateSmokePuffTexture()
        {
            const int size = 64;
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
                    float ang = Mathf.Atan2(dy, dx);
                    float wisp = 1f + 0.12f * Mathf.Sin(ang * 3f + 0.6f) + 0.08f * Mathf.Cos(ang * 5f);
                    float r = Mathf.Sqrt(dx * dx + dy * dy) * wisp;
                    float a = r < 1f ? Mathf.Pow(1f - r, 1.45f) * 0.85f : 0f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateSlashArcTexture()
        {
            const int size = 128;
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
                    float ang = Mathf.Atan2(dy, dx); // 0 along +X
                    float maxAng = 2.05f;
                    float a = 0f;
                    if (Mathf.Abs(ang) < maxAng && r < 0.96f && r > 0.20f)
                    {
                        float taper = Mathf.Pow(Mathf.Cos(ang / maxAng * (Mathf.PI * 0.5f)), 1.15f);
                        float ringR = Mathf.Lerp(0.56f, 0.72f, taper);
                        float halfW = 0.05f + 0.17f * taper;
                        float dist = Mathf.Abs(r - ringR);
                        float core = Mathf.Clamp01(1f - dist / halfW);
                        core = core * core;
                        float edgeHighlight = Mathf.Clamp01(1f - Mathf.Abs(r - (ringR + halfW * 0.25f)) / (halfW * 0.35f));
                        a = Mathf.Clamp01((core * 0.88f + edgeHighlight * 0.45f) * taper);
                    }
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateBoltStreakTexture()
        {
            const int w = 128;
            const int h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            for (int y = 0; y < h; y++)
            {
                float dy = (y - (h - 1) * 0.5f) / ((h - 1) * 0.5f);
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)(w - 1); // 0 = tail left, 1 = tip right
                    float longEnv;
                    float widthEnv;
                    if (u > 0.78f)
                    {
                        float t = (1f - u) / 0.22f;
                        longEnv = Mathf.Pow(Mathf.Clamp01(t), 0.75f);
                        widthEnv = Mathf.Lerp(0.10f, 0.82f, Mathf.Clamp01(t));
                    }
                    else
                    {
                        float t = u / 0.78f;
                        longEnv = Mathf.Pow(t, 1.35f);
                        widthEnv = Mathf.Lerp(0.14f, 0.82f, t);
                    }
                    float cross = Mathf.Clamp01(1f - Mathf.Abs(dy) / Mathf.Max(0.05f, widthEnv));
                    float sharpCore = Mathf.Pow(cross, 2.2f);
                    float softAura = Mathf.Pow(cross, 1.15f) * 0.55f;
                    float a = Mathf.Clamp01((sharpCore + softAura) * longEnv);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateClawCrossTexture()
        {
            const int size = 128;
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
                    float a = 0f;
                    if (r < 0.96f)
                    {
                        float env = Mathf.Pow(1f - r / 0.96f, 0.65f);
                        // Primary X diagonals + twin side scratches
                        float d1 = Mathf.Abs((dx - dy) * 0.7071f);
                        float d2 = Mathf.Abs((dx + dy) * 0.7071f);
                        float d3 = Mathf.Abs((dx - dy) * 0.7071f - 0.19f);
                        float s1 = Mathf.Pow(Mathf.Clamp01(1f - d1 / 0.12f), 2.1f);
                        float s2 = Mathf.Pow(Mathf.Clamp01(1f - d2 / 0.11f), 2.1f);
                        float s3 = Mathf.Pow(Mathf.Clamp01(1f - d3 / 0.08f), 2.2f) * 0.78f;
                        float centerPop = Mathf.Exp(-r * r * 14f) * 0.85f;
                        a = Mathf.Clamp01((Mathf.Max(s1, Mathf.Max(s2, s3)) + centerPop) * env);
                    }
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateSpikeBurstTexture()
        {
            const int size = 128;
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
                    float ang = Mathf.Atan2(dy, dx);
                    float spikes = Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 5f + 0.2f)), 3.2f) * 0.58f
                                 + Mathf.Pow(Mathf.Abs(Mathf.Sin(ang * 4f - 0.5f)), 4.5f) * 0.30f;
                    float maxR = 0.28f + spikes;
                    float a = 0f;
                    if (r < maxR && r < 0.98f)
                    {
                        float t = r / maxR;
                        float body = Mathf.Pow(1f - t, 1.25f);
                        float core = Mathf.Exp(-r * r * 16f) * 0.90f;
                        a = Mathf.Clamp01(body * 0.95f + core);
                    }
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateThinArrowTexture()
        {
            const int w = 128;
            const int h = 32;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            float halfH = (h - 1) * 0.5f;
            float aa = 1.25f / halfH;
            for (int y = 0; y < h; y++)
            {
                float dy = Mathf.Abs((y - halfH) / halfH);
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)(w - 1); // 0 = rear tail, 1 = sharp tip
                    float halfWidth = 0f;
                    if (u >= 0.80f && u <= 0.995f)
                    {
                        // Sharp triangular arrowhead
                        float headT = 1f - (u - 0.80f) / 0.195f;
                        halfWidth = 0.58f * Mathf.Clamp01(headT);
                    }
                    else if (u >= 0.03f && u < 0.80f)
                    {
                        // Razor-thin arrow shaft + subtle rear fletching
                        halfWidth = 0.14f;
                        if (u <= 0.16f)
                        {
                            float fletchT = 1f - (u - 0.03f) / 0.13f;
                            halfWidth = Mathf.Max(halfWidth, 0.14f + 0.28f * fletchT);
                        }
                    }
                    float a = halfWidth > 0.001f ? Mathf.Clamp01((halfWidth - dy) / aa + 0.5f) : 0f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateThinGrayTrailTexture()
        {
            const int w = 128;
            const int h = 16;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            float halfH = (h - 1) * 0.5f;
            for (int y = 0; y < h; y++)
            {
                float dy = Mathf.Abs((y - halfH) / halfH);
                float cross = Mathf.Clamp01(1f - Mathf.Max(0f, dy - 0.18f) / 0.38f);
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)(w - 1); // 0 = far tail fadeout, 1 = attaches behind arrow
                    float longFade = Mathf.Pow(u, 1.35f);
                    float a = Mathf.Clamp01(cross * longFade);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateTileFrameTexture()
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            for (int y = 0; y < size; y++)
            {
                float vy = Mathf.Min(y, size - 1 - y) / (float)(size * 0.5f);
                for (int x = 0; x < size; x++)
                {
                    float vx = Mathf.Min(x, size - 1 - x) / (float)(size * 0.5f);
                    float edgeDist = Mathf.Min(vx, vy); // 0 at outer border, 1 at center
                    float border = edgeDist < 0.14f ? Mathf.Clamp01(1f - Mathf.Abs(edgeDist - 0.055f) / 0.085f) : 0f;
                    float fill = edgeDist >= 0.05f ? 0.24f : 0f;
                    float a = Mathf.Clamp01(Mathf.Max(border * 0.96f, fill));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateAncientCoinTexture()
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float dy = (y - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float sq = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy));
                    if (r > 0.94f || sq < 0.24f)
                    {
                        float holeRim = (sq >= 0.19f && sq < 0.24f) ? 0.55f : 0f;
                        tex.SetPixel(x, y, new Color(0.28f, 0.18f, 0.04f, holeRim));
                        continue;
                    }
                    float outerEdge = Mathf.Clamp01((0.94f - r) / 0.08f);
                    float rimBoost = (r >= 0.72f && r <= 0.90f) ? 1.0f : (sq >= 0.24f && sq <= 0.34f ? 0.95f : 0.76f);
                    float sheen = 0.92f + 0.08f * Mathf.Clamp01((-dx + dy) * 0.7f);
                    float lum = Mathf.Clamp01(rimBoost * sheen);
                    // Brass-gold coin tinted smoothly so material BaseColor multiplies cleanly
                    tex.SetPixel(x, y, new Color(lum, lum * 0.93f, lum * 0.72f, outerEdge));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateSnowflakeTexture()
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float dy = (y - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 0.98f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }
                    float ang = Mathf.Atan2(dy, dx);
                    float sector = Mathf.Repeat(ang + Mathf.PI / 6f, Mathf.PI / 3f) - Mathf.PI / 6f;
                    float perp = Mathf.Abs(Mathf.Sin(sector)) * r;
                    float along = Mathf.Cos(sector) * r;

                    float arm = (along > 0.02f && along < 0.88f) ? Mathf.Clamp01(1f - perp / 0.075f) : 0f;
                    // Diagonal barbs branching outward around r ~ 0.46 and r ~ 0.66
                    float barb1Dist = Mathf.Abs((along - 0.44f) - perp * 0.95f);
                    float barb1 = (along > 0.40f && along < 0.72f && perp > 0.02f && perp < 0.28f) ? Mathf.Clamp01(1f - barb1Dist / 0.065f) : 0f;
                    float barb2Dist = Mathf.Abs((along - 0.62f) - perp * 1.05f);
                    float barb2 = (along > 0.58f && along < 0.84f && perp > 0.02f && perp < 0.22f) ? Mathf.Clamp01(1f - barb2Dist / 0.055f) : 0f;
                    // Crisp hexagonal core
                    float coreHex = along < 0.24f ? Mathf.Clamp01((0.24f - along) / 0.08f) : 0f;
                    float tipGlow = Mathf.Clamp01(1f - Mathf.Sqrt((along - 0.85f) * (along - 0.85f) + perp * perp) / 0.11f);
                    float softHalo = Mathf.Exp(-r * r * 5.2f) * 0.42f;
                    float a = Mathf.Clamp01(Mathf.Max(Mathf.Max(arm, Mathf.Max(barb1, barb2)), Mathf.Max(coreHex, tipGlow)) + softHalo * 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateDarkRimOrbTexture()
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float dy = (y - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 0.98f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }
                    if (r < 0.56f)
                    {
                        // Pitch-black opaque core regardless of BaseColor tint
                        tex.SetPixel(x, y, new Color(0.04f, 0.04f, 0.04f, 0.96f));
                    }
                    else if (r <= 0.84f)
                    {
                        float rim = 1f - Mathf.Abs(r - 0.72f) / 0.16f;
                        float lum = Mathf.Clamp01(0.35f + 0.65f * rim);
                        tex.SetPixel(x, y, new Color(lum, lum, lum, Mathf.Clamp01(0.65f + 0.35f * rim)));
                    }
                    else
                    {
                        float halo = Mathf.Clamp01((0.98f - r) / 0.14f);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, halo * halo * 0.58f));
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateCrosshairTexture()
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float dy = (y - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 0.99f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }
                    // Outer ring (0.60..0.76)
                    float ring = Mathf.Clamp01(1f - Mathf.Abs(r - 0.68f) / 0.085f);
                    // 4 bold cardinal rotor ticks (0.44..0.96 along ±X and ±Y)
                    float adx = Mathf.Abs(dx);
                    float ady = Mathf.Abs(dy);
                    float tickX = (adx >= 0.44f && adx <= 0.96f) ? Mathf.Clamp01(1f - ady / 0.11f) : 0f;
                    float tickY = (ady >= 0.44f && ady <= 0.96f) ? Mathf.Clamp01(1f - adx / 0.11f) : 0f;
                    // Inner crisp dot
                    float dot = r < 0.18f ? Mathf.Clamp01((0.18f - r) / 0.06f) : 0f;
                    // Soft fill warning glow
                    float warnFill = r < 0.62f ? 0.14f : 0f;
                    float a = Mathf.Clamp01(Mathf.Max(Mathf.Max(ring, dot), Mathf.Max(tickX, tickY)) + warnFill);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateVacuoleTexture()
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float dy = (y - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 0.95f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }
                    // Bright white-lime bullseye core
                    float core = r < 0.30f ? Mathf.Clamp01((0.30f - r) / 0.10f) : 0f;
                    // Crisp thin outer green ring
                    float ring = Mathf.Clamp01(1f - Mathf.Abs(r - 0.78f) / 0.11f);
                    // Translucent liquid body
                    float body = r < 0.78f ? 0.48f : 0f;
                    float a = Mathf.Clamp01(Mathf.Max(core, Mathf.Max(ring, body)));
                    // Keep core brighter/whiter and body slightly deeper so BaseColor tints lime-teal
                    float w = Mathf.Lerp(0.75f, 1.0f, core);
                    tex.SetPixel(x, y, new Color(Mathf.Lerp(w * 0.85f, 1f, core), 1f, Mathf.Lerp(w, 1f, core * 0.8f), a));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Material CreateTransparentMat(Shader unlit, Color color, Texture2D tex, int queue)
        {
            var refMat = Resources.Load<Material>("Materials/URPUnlitTransparentRef");
            var mat = refMat != null ? new Material(refMat) : new Material(unlit);
            if (tex != null) mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", color);
            mat.color = color;
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_Cull", 0);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = queue;
            return mat;
        }

        private void EnsureAssets()
        {
            if (_glowMat != null && _ringMat != null && _discMat != null) return;

            var unlitMatRef = Resources.Load<Material>("Materials/URPUnlitOpaqueRef");
            Shader unlit = unlitMatRef != null ? unlitMatRef.shader : null;
            if (unlit == null) unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlit == null) unlit = Shader.Find("Unlit/Color");

            if (_glowMat == null) _glowMat = new Material(unlit);
            if (_ringTex == null) _ringTex = CreateRadialTexture(true);
            if (_discTex == null) _discTex = CreateRadialTexture(false);
            if (_ringMat == null) _ringMat = CreateTransparentMat(unlit, Color.white, _ringTex, 3100);
            if (_discMat == null) _discMat = CreateTransparentMat(unlit, Color.white, _discTex, 2750);
            if (_poisonMat == null) _poisonMat = CreateTransparentMat(unlit, new Color(0.85f, 0.14f, 0.24f, 0.34f), null, 2800);
            if (_softParticleTex == null) _softParticleTex = CreateSoftGlowTexture();
            if (_smokeTex == null) _smokeTex = CreateSmokePuffTexture();
            if (_softParticleMat == null) _softParticleMat = CreateTransparentMat(unlit, Color.white, _softParticleTex, 3160);
            if (_smokeMat == null) _smokeMat = CreateTransparentMat(unlit, Color.white, _smokeTex, 3130);
            if (_groundGlowMat == null) _groundGlowMat = CreateTransparentMat(unlit, Color.white, _softParticleTex, 2780);
            if (_slashArcTex == null) _slashArcTex = CreateSlashArcTexture();
            if (_boltStreakTex == null) _boltStreakTex = CreateBoltStreakTexture();
            if (_clawCrossTex == null) _clawCrossTex = CreateClawCrossTexture();
            if (_spikeBurstTex == null) _spikeBurstTex = CreateSpikeBurstTexture();
            if (_slashArcMat == null) _slashArcMat = CreateTransparentMat(unlit, Color.white, _slashArcTex, 3155);
            if (_boltStreakMat == null) _boltStreakMat = CreateTransparentMat(unlit, Color.white, _boltStreakTex, 3165);
            if (_clawCrossMat == null) _clawCrossMat = CreateTransparentMat(unlit, Color.white, _clawCrossTex, 3170);
            if (_spikeBurstMat == null) _spikeBurstMat = CreateTransparentMat(unlit, Color.white, _spikeBurstTex, 3175);
            if (_thinArrowTex == null) _thinArrowTex = CreateThinArrowTexture();
            if (_thinTrailTex == null) _thinTrailTex = CreateThinGrayTrailTexture();
            if (_thinArrowMat == null) _thinArrowMat = CreateTransparentMat(unlit, Color.white, _thinArrowTex, 3168);
            if (_thinTrailMat == null) _thinTrailMat = CreateTransparentMat(unlit, Color.white, _thinTrailTex, 3164);
            if (_tileFrameTex == null) _tileFrameTex = CreateTileFrameTexture();
            if (_tileFrameMat == null) _tileFrameMat = CreateTransparentMat(unlit, Color.white, _tileFrameTex, 2790);
            if (_coinTex == null) _coinTex = CreateAncientCoinTexture();
            if (_coinMat == null) _coinMat = CreateTransparentMat(unlit, Color.white, _coinTex, 3168);
            if (_snowflakeTex == null) _snowflakeTex = CreateSnowflakeTexture();
            if (_snowflakeMat == null) _snowflakeMat = CreateTransparentMat(unlit, Color.white, _snowflakeTex, 3176);
            if (_darkOrbTex == null) _darkOrbTex = CreateDarkRimOrbTexture();
            if (_darkOrbMat == null) _darkOrbMat = CreateTransparentMat(unlit, Color.white, _darkOrbTex, 3169);
            if (_crosshairTex == null) _crosshairTex = CreateCrosshairTexture();
            if (_crosshairMat == null) _crosshairMat = CreateTransparentMat(unlit, Color.white, _crosshairTex, 2810);
            if (_vacuoleTex == null) _vacuoleTex = CreateVacuoleTexture();
            if (_vacuoleMat == null) _vacuoleMat = CreateTransparentMat(unlit, Color.white, _vacuoleTex, 3170);
            if (_fireballMat == null)
            {
                var refFb = Resources.Load<Material>("Materials/ArknightsFireballRef");
                if (refFb != null)
                {
                    _fireballMat = new Material(refFb);
                }
                else
                {
                    Shader fbShader = Shader.Find("Custom/ArknightsFireballURP");
                    _fireballMat = fbShader != null ? new Material(fbShader) : new Material(_glowMat);
                }
            }

            if (_sphereMesh == null)
            {
                var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                _sphereMesh = s.GetComponent<MeshFilter>().sharedMesh;
                DestroyImmediate(s);
            }
            if (_quadMesh == null)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                _quadMesh = q.GetComponent<MeshFilter>().sharedMesh;
                DestroyImmediate(q);
            }
        }

        public void SpawnEvokerFireball(int id, Vector3 worldPos, Vector3 moveDir, int star = 1)
        {
            EnsureAssets();
            if (_evokerFireballs.TryGetValue(id, out var existing))
            {
                if (existing.Root != null) Destroy(existing.Root.gameObject);
                _evokerFireballs.Remove(id);
            }

            int clampedStar = Mathf.Clamp(star, 1, 3);
            float baseScale = clampedStar == 1 ? 0.54f : (clampedStar == 2 ? 0.78f : 1.06f);
            float sizeRatio = baseScale / 1.15f;
            float starLerp = (clampedStar - 1) * 0.5f;

            Vector3 dir = moveDir.sqrMagnitude > 0.001f ? moveDir.normalized : Vector3.right;

            var root = new GameObject($"EvokerFireball_{id}");
            root.transform.SetParent(transform, false);
            root.transform.position = worldPos;

            var orb = new GameObject("OrbQuad");
            orb.transform.SetParent(root.transform, false);
            orb.transform.localPosition = Vector3.zero;
            orb.transform.localScale = Vector3.one * (baseScale * 0.35f);
            orb.AddComponent<MeshFilter>().sharedMesh = _quadMesh;
            var orbRend = orb.AddComponent<MeshRenderer>();
            orbRend.sharedMaterial = _fireballMat;

            var glow = new GameObject("GroundGlow");
            glow.transform.SetParent(root.transform, false);
            glow.transform.position = new Vector3(worldPos.x, 0.045f, worldPos.z);
            glow.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            glow.transform.localScale = Vector3.one * (baseScale * 1.40f);
            glow.AddComponent<MeshFilter>().sharedMesh = _quadMesh;
            var glowRend = glow.AddComponent<MeshRenderer>();
            glowRend.sharedMaterial = _groundGlowMat;
            var glowMpb = new MaterialPropertyBlock();
            Color gc = new Color(1.0f, 0.48f, 0.08f, 0.62f);
            glowMpb.SetColor(BaseColorId, gc);
            glowMpb.SetColor(ColorId, gc);
            glowRend.SetPropertyBlock(glowMpb);

            float phase = (id * 2.37f) % 10f;
            var mpb = new MaterialPropertyBlock();
            mpb.SetFloat(PhaseId, phase);
            mpb.SetFloat(IntensityId, 1.35f);
            mpb.SetFloat(AlphaId, 1f);
            mpb.SetVector(TailDirId, new Vector4(-1f, 0f, 0f, 0f));
            orbRend.SetPropertyBlock(mpb);

            var fb = new EvokerFireballFx
            {
                Id = id,
                Root = root.transform,
                OrbQuad = orb.transform,
                OrbRenderer = orbRend,
                Mpb = mpb,
                GroundGlow = glow.transform,
                GlowRenderer = glowRend,
                GlowMpb = glowMpb,
                VelocityDir = dir,
                Star = clampedStar,
                SizeRatio = sizeRatio,
                Age = 0f,
                Phase = phase,
                BaseScale = baseScale,
                TargetScale = 1.00f,
            };
            _evokerFireballs[id] = fb;
            UpdateFireballBillboardAndMpb(fb, 1f, 1.35f);

            // Ignition cast flare + sparks at staff tip
            SpawnBillboardParticle(
                worldPos, Vector3.zero, 0f, 0f, 0.18f,
                0.40f * sizeRatio, 1.10f * sizeRatio,
                new Color(1.0f, 0.96f, 0.68f, 0.95f), new Color(1.0f, 0.42f, 0.05f, 0f),
                _softParticleMat, true, false);
            float jitterScale = Mathf.Lerp(0.65f, 1.0f, sizeRatio);
            for (int k = 0; k < 4; k++)
            {
                Vector3 jitter = new Vector3(Random.Range(-0.22f, 0.22f), Random.Range(-0.10f, 0.24f), Random.Range(-0.22f, 0.22f)) * jitterScale;
                SpawnBillboardParticle(
                    worldPos + jitter * 0.4f, dir * 0.6f + jitter * 1.4f, 0.4f, 2.2f, 0.24f,
                    0.32f * sizeRatio, 0.07f * sizeRatio,
                    new Color(1.0f, 0.85f, 0.28f, 0.90f), new Color(0.95f, 0.28f, 0.04f, 0f),
                    _softParticleMat, true, false);
            }
            float sparkStart = 0.10f * Mathf.Lerp(0.75f, 1.05f, starLerp);
            for (int k = 0; k < 6; k++)
            {
                Vector3 v = new Vector3(Random.Range(-1.8f, 1.8f), Random.Range(0.4f, 1.9f), Random.Range(-1.8f, 1.8f)) + dir * 0.8f;
                SpawnBillboardParticle(
                    worldPos, v, -3.5f, 2.0f, Random.Range(0.24f, 0.38f),
                    sparkStart, 0.025f,
                    new Color(1.0f, 0.98f, 0.65f, 1f), new Color(1.0f, 0.40f, 0.06f, 0f),
                    _softParticleMat, true, false);
            }
        }

        public void UpdateEvokerFireball(int id, Vector3 worldPos, float visualScale, float decayMult)
        {
            if (!_evokerFireballs.TryGetValue(id, out var fb) || fb.Root == null) return;
            fb.Root.position = worldPos;
            fb.TargetScale = Mathf.Clamp(visualScale, 0.42f, 1.10f);
            if (fb.GroundGlow != null)
            {
                fb.GroundGlow.position = new Vector3(worldPos.x, 0.045f, worldPos.z);
                float gScale = fb.BaseScale * fb.TargetScale * 1.40f;
                fb.GroundGlow.localScale = new Vector3(gScale, gScale, 1f);
                if (fb.GlowRenderer != null && fb.GlowMpb != null)
                {
                    float ga = Mathf.Lerp(0.32f, 0.62f, Mathf.Clamp01((decayMult - 0.30f) / 0.70f));
                    Color gc = new Color(1.0f, 0.46f, 0.08f, ga);
                    fb.GlowMpb.SetColor(BaseColorId, gc);
                    fb.GlowMpb.SetColor(ColorId, gc);
                    fb.GlowRenderer.SetPropertyBlock(fb.GlowMpb);
                }
            }
        }

        public void DetonateEvokerFireball(int id, Vector3 blastWorldPos, float blastRadius, float visualScale, int star = 1)
        {
            EnsureAssets();
            if (_evokerFireballs.TryGetValue(id, out var fb))
            {
                if (fb.Root != null) Destroy(fb.Root.gameObject);
                _evokerFireballs.Remove(id);
            }

            int clampedStar = Mathf.Clamp(star, 1, 3);
            float starScale = clampedStar == 1 ? 0.54f : (clampedStar == 2 ? 0.78f : 1.06f);
            float starLerp = (clampedStar - 1) * 0.5f;
            float r = Mathf.Max(0.75f, blastRadius);
            float s = Mathf.Clamp(visualScale, 0.45f, 1.10f) * starScale;
            float ringFactor = Mathf.Lerp(0.72f, 1.10f, starLerp);

            // 1. Blinding white-gold flash core
            SpawnBillboardParticle(
                blastWorldPos + Vector3.up * 0.08f, Vector3.zero, 0f, 0f, 0.20f,
                0.38f * s, r * 1.20f * ringFactor,
                new Color(1.0f, 0.99f, 0.85f, 1.0f), new Color(1.0f, 0.48f, 0.08f, 0f),
                _softParticleMat, true, false);

            // 2. Fiery shockwave rings on ground
            SpawnImpactRing(blastWorldPos, new Color(1.0f, 0.56f, 0.12f), r * 1.80f * ringFactor, 0.34f);
            SpawnImpactRing(blastWorldPos, new Color(1.0f, 0.90f, 0.38f), r * 1.25f * ringFactor, 0.22f);

            // 3. Billowing turbulent flame plumes using the Fireball shader
            for (int i = 0; i < 7; i++)
            {
                float ang = (Mathf.PI * 2f * i) / 7f + Random.Range(-0.25f, 0.25f);
                float spd = Random.Range(0.9f, 2.2f) * (r / 1.4f);
                Vector3 vel = new Vector3(Mathf.Cos(ang) * spd, Random.Range(0.55f, 1.55f), Mathf.Sin(ang) * spd);
                float pScale = Random.Range(0.58f, 0.92f) * s;
                SpawnBillboardParticle(
                    blastWorldPos + vel * 0.08f, vel, 0.3f, 2.8f, Random.Range(0.32f, 0.46f),
                    pScale * 0.65f, pScale * 1.15f,
                    new Color(1f, 0.9f, 0.4f, 0.98f), new Color(0.9f, 0.2f, 0.04f, 0f),
                    _fireballMat, true, true);
            }

            // 4. Charred smoke puffs rising from the blast
            for (int i = 0; i < 6; i++)
            {
                float ang = Random.Range(0f, Mathf.PI * 2f);
                float spd = Random.Range(0.5f, 1.45f) * (r / 1.4f);
                Vector3 vel = new Vector3(Mathf.Cos(ang) * spd, Random.Range(0.75f, 1.65f), Mathf.Sin(ang) * spd);
                SpawnBillboardParticle(
                    blastWorldPos + Vector3.up * 0.05f, vel, 0.25f, 1.9f, Random.Range(0.50f, 0.72f),
                    0.34f * s, 0.92f * s,
                    new Color(0.24f, 0.12f, 0.07f, 0.62f), new Color(0.10f, 0.06f, 0.05f, 0f),
                    _smokeMat, true, false);
            }

            // 5. Radial glowing ember sparks with ballistic gravity
            float sparkMult = Mathf.Lerp(0.75f, 1.08f, starLerp);
            for (int i = 0; i < 14; i++)
            {
                float ang = Random.Range(0f, Mathf.PI * 2f);
                float spd = Random.Range(2.0f, 4.6f) * Mathf.Lerp(0.75f, 1.2f, Mathf.Clamp01(s));
                Vector3 vel = new Vector3(Mathf.Cos(ang) * spd, Random.Range(1.0f, 2.8f), Mathf.Sin(ang) * spd);
                SpawnBillboardParticle(
                    blastWorldPos, vel, -4.5f, 1.6f, Random.Range(0.38f, 0.60f),
                    Random.Range(0.08f, 0.14f) * sparkMult, 0.02f,
                    new Color(1.0f, 0.96f, 0.58f, 1f), new Color(1.0f, 0.34f, 0.04f, 0f),
                    _softParticleMat, true, false);
            }

            // 6. Scorched ember ground glow
            SpawnBillboardParticle(
                new Vector3(blastWorldPos.x, 0.048f, blastWorldPos.z), Vector3.zero, 0f, 0f, 0.62f,
                r * 1.40f * ringFactor, r * 1.65f * ringFactor,
                new Color(1.0f, 0.42f, 0.08f, 0.68f), new Color(0.65f, 0.14f, 0.02f, 0f),
                _groundGlowMat, false, false);
        }

        public void DissipateEvokerFireball(int id)
        {
            if (_evokerFireballs.TryGetValue(id, out var fb))
            {
                fb.Dissipating = true;
                fb.DissipateTimer = 0.22f;
            }
        }

        private void SpawnBillboardParticle(
            Vector3 pos, Vector3 vel, float gravity, float drag, float duration,
            float startScale, float endScale, Color startCol, Color endCol,
            Material mat, bool faceCamera, bool useFireballShader)
        {
            EnsureAssets();
            var go = new GameObject("VfxParticle");
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            if (!faceCamera) go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = Vector3.one * startScale;
            go.AddComponent<MeshFilter>().sharedMesh = _quadMesh;
            var rend = go.AddComponent<MeshRenderer>();
            rend.sharedMaterial = mat;

            float phase = Random.Range(0f, 10f);
            float roll = Random.Range(0f, 360f);
            var mpb = new MaterialPropertyBlock();
            if (useFireballShader)
            {
                mpb.SetFloat(PhaseId, phase);
                mpb.SetFloat(IntensityId, 1.25f);
                mpb.SetFloat(AlphaId, startCol.a);
                mpb.SetVector(TailDirId, new Vector4(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0f, 0f));
            }
            else
            {
                mpb.SetColor(BaseColorId, startCol);
                mpb.SetColor(ColorId, startCol);
            }
            rend.SetPropertyBlock(mpb);

            _particles.Add(new BillboardParticleFx
            {
                Tr = go.transform,
                Rend = rend,
                Mpb = mpb,
                Velocity = vel,
                Gravity = gravity,
                Drag = drag,
                Age = 0f,
                Duration = Mathf.Max(0.05f, duration),
                StartScale = startScale,
                EndScale = endScale,
                StartColor = startCol,
                EndColor = endCol,
                SpinSpeed = Random.Range(-120f, 120f),
                Roll = roll,
                Phase = phase,
                FaceCamera = faceCamera,
                UseFireballShader = useFireballShader,
            });
        }

        private void UpdateFireballBillboardAndMpb(EvokerFireballFx fb, float alpha, float intensity)
        {
            Camera cam = Camera.main;
            Vector2 tail2d = new Vector2(-1f, 0f);
            if (cam != null)
            {
                if (fb.OrbQuad != null) fb.OrbQuad.rotation = cam.transform.rotation;
                float rx = Vector3.Dot(-fb.VelocityDir, cam.transform.right);
                float ry = Vector3.Dot(-fb.VelocityDir, cam.transform.up);
                Vector2 proj = new Vector2(rx, ry);
                if (proj.sqrMagnitude > 0.0001f) tail2d = proj.normalized;
            }
            if (fb.OrbRenderer != null && fb.Mpb != null)
            {
                fb.Mpb.SetFloat(PhaseId, fb.Phase);
                fb.Mpb.SetFloat(IntensityId, intensity);
                fb.Mpb.SetFloat(AlphaId, alpha);
                fb.Mpb.SetVector(TailDirId, new Vector4(tail2d.x, tail2d.y, 0f, 0f));
                fb.OrbRenderer.SetPropertyBlock(fb.Mpb);
            }
        }

        /// <summary>
        /// Semantic skill VFX hook point: checks CustomVfxPrefabs[vfxKey] first for future
        /// original video/sprite effects, otherwise renders bespoke tactical URP bursts.
        /// </summary>
        public void PlaySkillVfx(string vfxKey, Vector3 origin, Vector3 target, float radius, Color fallbackColor, float duration = 0.45f)
        {
            EnsureAssets();
            if (!string.IsNullOrEmpty(vfxKey) && CustomVfxPrefabs.TryGetValue(vfxKey, out var prefab) && prefab != null)
            {
                var inst = Instantiate(prefab, target, Quaternion.identity, transform);
                Destroy(inst, Mathf.Max(0.4f, duration * 2f));
                return;
            }

            if (vfxKey == "crawler_thorns")
            {
                SpawnCrawlerThornsBurst(origin, radius);
                return;
            }
            if (vfxKey == "mandragora_gaze")
            {
                SpawnMandragoraGazeVfx(origin, target, radius);
                return;
            }
            if (vfxKey == "brass_mirror_ward")
            {
                SpawnBrassMirrorWardVfx(origin, radius);
                return;
            }
            if (vfxKey == "ink_spearhead_spawn")
            {
                SpawnInkSpearheadVfx(origin, radius);
                return;
            }
            if (vfxKey == "boss_skill_26")
            {
                SpawnSuiThunderVfx(origin, target, radius);
                return;
            }
            if (vfxKey == "sui_skyfall")
            {
                SpawnSuiSkyFallVfx(target, radius);
                return;
            }
            if (vfxKey == "sui_breath")
            {
                SpawnSuiDragonBreathVfx(origin, target, radius);
                return;
            }
            if (vfxKey == "feishi_summon")
            {
                SpawnFeishiSummonVfx(origin, radius);
                return;
            }
            if (vfxKey == "cold_apply")
            {
                SpawnColdStatusVfx(target, false);
                return;
            }
            if (vfxKey == "freeze_burst")
            {
                SpawnColdStatusVfx(target, true);
                return;
            }
            if (vfxKey == "mephisto_heal")
            {
                SpawnMephistoHealVfx(origin, target, radius);
                return;
            }
            if (vfxKey == "eblade_collapse")
            {
                SpawnPursuerCollapseVfx(origin, radius);
                return;
            }
            if (vfxKey == "pursuer_phase2")
            {
                SpawnPursuerPhase2Vfx(origin, radius);
                return;
            }
            if (vfxKey == "patriot_phase2")
            {
                SpawnPatriotPhase2Vfx(origin, radius);
                return;
            }
            if (vfxKey == "duqarael_amber")
            {
                SpawnDuqaraelAmberVfx(target, radius);
                return;
            }
            if (vfxKey == "duqarael_bloodmist")
            {
                SpawnDuqaraelBloodMistVfx(target, radius);
                return;
            }
            if (vfxKey == "victoria_bombard")
            {
                SpawnSelfCannonBombardVfx(target, radius);
                return;
            }
            if (vfxKey == "steam_overdrive")
            {
                SpawnSteamOverdriveVfx(origin, radius);
                return;
            }
            if (vfxKey == "ember_collapse")
            {
                SpawnEmberFormVfx(origin, false);
                return;
            }
            if (vfxKey == "ember_revive")
            {
                SpawnEmberFormVfx(origin, true);
                return;
            }
            if (vfxKey == "boss_skill_43")
            {
                SpawnEblanaDominateVfx(origin, target, radius);
                return;
            }
            if (vfxKey == "eblana_phase2")
            {
                SpawnEblanaPhase2Vfx(origin, radius);
                return;
            }
            if (vfxKey == "visitor_shield_stack")
            {
                SpawnVisitorShieldStackVfx(origin);
                return;
            }
            if (vfxKey == "reaper_neural_aura")
            {
                SpawnReaperAuraPulseVfx(origin, radius);
                return;
            }
            if (vfxKey == "vacuole_cast")
            {
                SpawnVacuoleCastVfx(origin);
                return;
            }
            if (vfxKey == "artillery_lockon")
            {
                SpawnArtilleryLockOnVfx(target, radius, duration);
                return;
            }
            if (vfxKey == "artillery_shell_impact")
            {
                SpawnArtilleryShellImpactVfx(target, radius);
                return;
            }
            if (vfxKey == "rabid_eruption")
            {
                SpawnRabidEruptionVfx(origin, target, radius);
                return;
            }
            if (vfxKey == "frostnova_ring")
            {
                SpawnFrostNovaRingVfx(origin, radius);
                return;
            }
            if (vfxKey == "frostnova_freeze")
            {
                SpawnFrostNovaFreezeVfx(target, radius);
                return;
            }
            if (vfxKey == "frostnova_phase2")
            {
                SpawnFrostNovaPhase2Vfx(origin, radius);
                return;
            }
            if (vfxKey == "boss_skill_10" || vfxKey == "talulah_corona")
            {
                SpawnTalulahFlameBurstVfx(origin, target, radius);
                return;
            }
            if (vfxKey == "boss_skill_59")
            {
                SpawnBlackSnakeFirestormVfx(origin, target, radius, false);
                return;
            }
            if (vfxKey == "blacksnake_detonate")
            {
                SpawnBlackSnakeFirestormVfx(origin, target, radius, true);
                return;
            }
            if (vfxKey == "blacksnake_phase2")
            {
                SpawnBlackSnakePhase2Vfx(origin, radius);
                return;
            }
            if (vfxKey == "steam_knight_liftoff")
            {
                SpawnSteamKnightLiftoffVfx(target, radius);
                return;
            }
            if (vfxKey == "steam_knight_phase2")
            {
                SpawnSteamKnightPhase2Vfx(origin, radius);
                return;
            }
            if (vfxKey == "kristen_starring")
            {
                SpawnKristenStarRingVfx(origin, radius);
                return;
            }
            if (vfxKey == "kristen_heatdeath")
            {
                SpawnKristenHeatDeathVfx(origin, radius);
                return;
            }
            if (vfxKey == "zizai_barrier")
            {
                SpawnZizaiBarrierVfx(origin, radius);
                return;
            }
            if (vfxKey == "zizai_cross")
            {
                SpawnZizaiCrossBlastVfx(target, radius);
                return;
            }
            if (vfxKey == "manfred_dodge")
            {
                SpawnManfredDodgeVfx(origin);
                return;
            }
            if (vfxKey == "manfred_phase2")
            {
                SpawnManfredPhase2Vfx(origin, radius);
                return;
            }
            if (vfxKey == "chong_molt")
            {
                SpawnChongMoltVfx(origin, radius);
                return;
            }
            if (vfxKey == "boss_skill_34")
            {
                SpawnQuintusTideVfx(origin, target, radius);
                return;
            }
            if (vfxKey == "quintus_tentacle")
            {
                SpawnQuintusTentacleVfx(target);
                return;
            }
            if (vfxKey == "maritus_boost")
            {
                SpawnMaritusBoostVfx(origin, target);
                return;
            }
            if (vfxKey == "maritus_predator")
            {
                SpawnMaritusPredatorVfx(target);
                return;
            }
            if (vfxKey == "harold_inspire")
            {
                SpawnHaroldInspireVfx(origin, radius);
                return;
            }
            if (vfxKey == "harold_phase2")
            {
                SpawnHaroldBarrageVfx(origin, radius, true);
                return;
            }
            if (vfxKey == "harold_barrage")
            {
                SpawnHaroldBarrageVfx(target, radius, false);
                return;
            }
            if (vfxKey == "fool_dominion")
            {
                SpawnFoolDominionVfx(origin, target, radius);
                return;
            }
            if (vfxKey == "w_c4_blast")
            {
                SpawnWC4BlastVfx(target, radius);
                return;
            }
            if (vfxKey == "sarkaz_shackle")
            {
                SpawnSarkazShackleVfx(origin, target);
                return;
            }
            if (vfxKey == "qingming_stealth")
            {
                SpawnQingmingStealthVfx(origin, radius);
                return;
            }
            if (vfxKey == "qingming_lamp")
            {
                SpawnQingmingLampVfx(origin, radius);
                return;
            }
            if (vfxKey == "brandguider_halfhp")
            {
                SpawnBrandguiderHalfHpVfx(origin, radius);
                return;
            }
            if (vfxKey == "boss_skill_17")
            {
                SpawnTheresisSwordWaveVfx(origin, target, radius);
                return;
            }
            if (vfxKey == "izumik_spawn")
            {
                SpawnIzumikSpawnVfx(origin, radius);
                return;
            }
            if (vfxKey == "boss_skill_61")
            {
                SpawnRosmontisProjectionVfx(origin, target, radius);
                return;
            }
            if (vfxKey == "rosmontis_phase2")
            {
                SpawnRosmontisPhase2Vfx(origin, radius);
                return;
            }
            if (vfxKey == "duck_bump")
            {
                SpawnDuckBumpVfx(target, radius);
                return;
            }

            if (Vector3.Distance(origin, target) > 0.25f)
            {
                SpawnLinkBeam(origin + Vector3.up * 0.45f, target + Vector3.up * 0.45f, fallbackColor, Mathf.Min(0.45f, duration));
            }
            SpawnImpactRing(target, fallbackColor, Mathf.Max(0.55f, radius * 2f), duration);
        }

        public void SpawnCrawlerThornsBurst(Vector3 centerWorldPos, float radius)
        {
            EnsureAssets();
            float r = Mathf.Max(1.0f, radius);
            Vector3 burstCenter = centerWorldPos + Vector3.up * 0.44f;
            if (Camera.main != null) burstCenter -= Camera.main.transform.forward * 0.28f;

            // Core cyan-white neural flash
            SpawnBillboardParticle(
                burstCenter, Vector3.zero, 0f, 0f, 0.22f,
                0.55f, r * 1.15f,
                new Color(0.88f, 0.99f, 1.0f, 1.0f), new Color(0.22f, 0.80f, 1.0f, 0f),
                _softParticleMat, true, false);

            // Ground neural + crimson rings
            SpawnImpactRing(centerWorldPos, new Color(0.24f, 0.86f, 1.0f), r * 2.15f, 0.38f);
            SpawnImpactRing(centerWorldPos, new Color(0.98f, 0.22f, 0.28f), r * 1.55f, 0.28f);

            // Outer coral-crimson spine eruption
            SpawnStyledQuadFx(
                _spikeBurstMat, burstCenter, Quaternion.identity, true,
                0.35f, new Vector3(r * 0.65f, r * 0.65f, 1f), new Vector3(r * 1.65f, r * 1.65f, 1f),
                -15f, 22f,
                new Color(1.0f, 0.26f, 0.30f, 0.96f), new Color(0.75f, 0.08f, 0.14f, 0f));

            // Inner electric-cyan neural starburst counter-rotated
            SpawnStyledQuadFx(
                _spikeBurstMat, burstCenter, Quaternion.identity, true,
                0.30f, new Vector3(r * 0.45f, r * 0.45f, 1f), new Vector3(r * 1.38f, r * 1.38f, 1f),
                28f, -18f,
                new Color(0.32f, 0.92f, 1.0f, 0.98f), new Color(0.10f, 0.62f, 0.98f, 0f));

            // Ground neural glow
            SpawnBillboardParticle(
                new Vector3(centerWorldPos.x, 0.048f, centerWorldPos.z), Vector3.zero, 0f, 0f, 0.55f,
                r * 1.4f, r * 1.95f,
                new Color(0.20f, 0.82f, 1.0f, 0.60f), new Color(0.08f, 0.45f, 0.78f, 0f),
                _groundGlowMat, false, false);

            // 12 radial needle sparks (alternating cyan and coral-red)
            for (int i = 0; i < 12; i++)
            {
                float ang = (Mathf.PI * 2f * i) / 12f + Random.Range(-0.14f, 0.14f);
                float spd = Random.Range(2.4f, 4.6f) * (r / 1.8f);
                Vector3 vel = new Vector3(Mathf.Cos(ang) * spd, Random.Range(0.45f, 1.65f), Mathf.Sin(ang) * spd);
                bool isCyan = (i % 2 == 0);
                Color sCol = isCyan ? new Color(0.45f, 0.96f, 1.0f, 1f) : new Color(1.0f, 0.34f, 0.36f, 1f);
                Color eCol = isCyan ? new Color(0.10f, 0.65f, 0.98f, 0f) : new Color(0.85f, 0.10f, 0.16f, 0f);
                SpawnBillboardParticle(
                    burstCenter + vel * 0.06f, vel, -3.2f, 1.8f, Random.Range(0.28f, 0.42f),
                    0.15f, 0.02f, sCol, eCol, _softParticleMat, true, false);
            }
        }

        public void SpawnMandragoraGazeVfx(Vector3 originWorldPos, Vector3 targetWorldPos, float radius)
        {
            EnsureAssets();
            float r = Mathf.Max(1.1f, radius);
            Vector3 hitCamOffset = Camera.main != null ? (-Camera.main.transform.forward * 0.34f) : new Vector3(0f, 0.16f, -0.26f);
            Vector3 originUp = originWorldPos + Vector3.up * 0.72f;
            Vector3 targetUp = targetWorldPos + Vector3.up * 0.42f + hitCamOffset;

            if (Vector3.Distance(originWorldPos, targetWorldPos) > 0.3f)
            {
                SpawnLinkBeam(originUp, targetWorldPos + Vector3.up * 0.42f, new Color(1.0f, 0.86f, 0.30f, 0.96f), 0.38f);
            }

            // Pure radiant gold & pale-gold stone rune rings (zero purple)
            SpawnImpactRing(targetWorldPos, new Color(1.0f, 0.84f, 0.24f), r * 2.1f, 0.42f);
            SpawnImpactRing(targetWorldPos, new Color(1.0f, 0.94f, 0.62f), r * 1.45f, 0.30f);

            // Vertical golden stone-pillar starburst
            SpawnStyledQuadFx(
                _spikeBurstMat, targetUp, Quaternion.identity, true,
                0.38f, new Vector3(r * 0.55f, r * 0.75f, 1f), new Vector3(r * 1.45f, r * 1.85f, 1f),
                -10f, 12f,
                new Color(1.0f, 0.90f, 0.36f, 0.98f), new Color(0.94f, 0.58f, 0.10f, 0f));
            SpawnStyledQuadFx(
                _spikeBurstMat, targetUp, Quaternion.identity, true,
                0.28f, new Vector3(r * 0.35f, r * 0.35f, 1f), new Vector3(r * 1.05f, r * 1.05f, 1f),
                20f, -15f,
                new Color(1.0f, 0.98f, 0.76f, 0.96f), new Color(1.0f, 0.76f, 0.20f, 0f));

            // Warm sandy stone-dust smoke clouds
            for (int i = 0; i < 5; i++)
            {
                float ang = (Mathf.PI * 2f * i) / 5f + Random.Range(-0.25f, 0.25f);
                Vector3 vel = new Vector3(Mathf.Cos(ang) * 1.2f, Random.Range(0.7f, 1.5f), Mathf.Sin(ang) * 1.2f);
                SpawnBillboardParticle(
                    targetWorldPos + Vector3.up * 0.15f, vel, 0.2f, 2.0f, Random.Range(0.45f, 0.65f),
                    0.42f, 0.95f,
                    new Color(0.42f, 0.36f, 0.28f, 0.66f), new Color(0.24f, 0.20f, 0.16f, 0f),
                    _smokeMat, true, false);
            }

            // 10 pure golden arcane sparks
            for (int i = 0; i < 10; i++)
            {
                float ang = (Mathf.PI * 2f * i) / 10f;
                float spd = Random.Range(1.8f, 3.8f);
                Vector3 vel = new Vector3(Mathf.Cos(ang) * spd, Random.Range(0.6f, 1.9f), Mathf.Sin(ang) * spd);
                bool pale = (i % 3 == 0);
                SpawnBillboardParticle(
                    targetUp, vel, -3.4f, 1.8f, 0.34f,
                    0.14f, 0.02f,
                    pale ? new Color(1.0f, 0.98f, 0.74f, 1f) : new Color(1.0f, 0.84f, 0.26f, 1f),
                    new Color(0.92f, 0.56f, 0.10f, 0f),
                    _softParticleMat, true, false);
            }
        }

        public void SpawnBrassMirrorWardVfx(Vector3 centerWorldPos, float radius)
        {
            EnsureAssets();
            float r = Mathf.Max(1.0f, radius);
            Vector3 centerUp = centerWorldPos + Vector3.up * 0.38f;
            SpawnImpactRing(centerWorldPos, new Color(0.96f, 0.84f, 0.46f), r * 1.95f, 0.48f);
            SpawnImpactRing(centerWorldPos, new Color(0.76f, 0.94f, 0.82f), r * 1.35f, 0.36f);
            SpawnBillboardParticle(
                centerUp, Vector3.zero, 0f, 0f, 0.28f,
                0.42f, r * 0.95f,
                new Color(1.0f, 0.94f, 0.72f, 0.92f), new Color(0.82f, 0.70f, 0.38f, 0f),
                _softParticleMat, true, false);
            for (int i = 0; i < 6; i++)
            {
                float ang = (Mathf.PI * 2f * i) / 6f;
                Vector3 vel = new Vector3(Mathf.Cos(ang) * 0.85f, Random.Range(0.4f, 1.1f), Mathf.Sin(ang) * 0.85f);
                SpawnBillboardParticle(
                    centerUp, vel, 0.1f, 2.2f, 0.42f,
                    0.28f, 0.58f,
                    new Color(0.95f, 0.90f, 0.74f, 0.52f), new Color(0.72f, 0.65f, 0.46f, 0f),
                    _smokeMat, true, false);
            }
        }

        public void SpawnInkSpearheadVfx(Vector3 centerWorldPos, float radius)
        {
            EnsureAssets();
            float r = Mathf.Max(0.9f, radius);
            Vector3 centerUp = centerWorldPos + Vector3.up * 0.42f;
            SpawnImpactRing(centerWorldPos, new Color(0.96f, 0.86f, 0.58f), r * 1.65f, 0.32f);
            SpawnStyledQuadFx(
                _spikeBurstMat, centerUp, Quaternion.identity, true,
                0.26f, new Vector3(0.45f, 0.45f, 1f), new Vector3(1.18f, 1.18f, 1f),
                -15f, 18f,
                new Color(1.0f, 0.92f, 0.72f, 0.95f), new Color(0.18f, 0.16f, 0.20f, 0f));
            for (int i = 0; i < 4; i++)
            {
                float ang = (Mathf.PI * 2f * i) / 4f + 0.4f;
                Vector3 vel = new Vector3(Mathf.Cos(ang) * 1.1f, Random.Range(0.35f, 0.95f), Mathf.Sin(ang) * 1.1f);
                SpawnBillboardParticle(
                    centerUp, vel, 0.1f, 2.1f, 0.38f,
                    0.30f, 0.66f,
                    new Color(0.22f, 0.20f, 0.24f, 0.68f), new Color(0.10f, 0.10f, 0.12f, 0f),
                    _smokeMat, true, false);
            }
        }

        public void SpawnFeishiSummonVfx(Vector3 centerWorldPos, float radius)
        {
            EnsureAssets();
            float r = Mathf.Max(0.95f, radius);
            Vector3 centerUp = centerWorldPos + Vector3.up * 0.46f;
            if (Camera.main != null) centerUp -= Camera.main.transform.forward * 0.24f;

            // Expanding warm-amber summon ring (OR-S-1) + silver-lavender inner ring
            SpawnImpactRing(centerWorldPos, new Color(0.96f, 0.78f, 0.42f, 0.92f), r * 1.65f, 0.46f);
            SpawnImpactRing(centerWorldPos, new Color(0.88f, 0.86f, 1.0f, 0.95f), r * 1.10f, 0.34f);
            // Bright white-silver / pale-lavender circular burst
            SpawnBillboardParticle(
                centerUp, Vector3.zero, 0f, 0f, 0.28f,
                0.52f, r * 1.18f,
                new Color(0.98f, 0.97f, 1.0f, 1.0f), new Color(0.80f, 0.76f, 0.96f, 0f),
                _softParticleMat, true, false);
            // Radial white streaks
            SpawnStyledQuadFx(
                _spikeBurstMat, centerUp, Quaternion.identity, true,
                0.32f, new Vector3(0.55f, 0.55f, 1f), new Vector3(1.52f, 1.52f, 1f),
                -18f, 24f,
                new Color(1.0f, 0.99f, 1.0f, 0.98f), new Color(0.78f, 0.78f, 0.95f, 0f));
            for (int i = 0; i < 4; i++)
            {
                float ang = (Mathf.PI * 2f * i) / 4f + 0.3f;
                Vector3 vel = new Vector3(Mathf.Cos(ang) * 0.95f, Random.Range(0.35f, 0.95f), Mathf.Sin(ang) * 0.95f);
                bool ink = (i % 2 == 0);
                SpawnBillboardParticle(
                    centerUp, vel, 0.12f, 2.0f, 0.42f,
                    0.28f, 0.68f,
                    ink ? new Color(0.24f, 0.20f, 0.26f, 0.62f) : new Color(0.90f, 0.90f, 0.98f, 0.70f),
                    ink ? new Color(0.12f, 0.10f, 0.14f, 0f) : new Color(0.72f, 0.74f, 0.88f, 0f),
                    _smokeMat, true, false);
            }
        }

        public void SpawnColdStatusVfx(Vector3 targetWorldPos, bool isFreeze)
        {
            EnsureAssets();
            Vector3 flakePos = targetWorldPos + Vector3.up * (isFreeze ? 1.24f : 1.18f);
            if (Camera.main != null) flakePos -= Camera.main.transform.forward * 0.28f;

            // Floating glowing 6-pointed ice-blue snowflake icon (6-9 BV1bp4y1H7Gy 01:14)
            SpawnStyledQuadFx(
                _snowflakeMat, flakePos, Quaternion.identity, true,
                isFreeze ? 0.95f : 0.85f,
                isFreeze ? new Vector3(0.50f, 0.50f, 1f) : new Vector3(0.38f, 0.38f, 1f),
                isFreeze ? new Vector3(0.82f, 0.82f, 1f) : new Vector3(0.56f, 0.56f, 1f),
                isFreeze ? -18f : -10f, isFreeze ? 28f : 15f,
                isFreeze ? new Color(0.88f, 0.98f, 1.0f, 1.0f) : new Color(0.64f, 0.93f, 1.0f, 0.98f),
                new Color(0.28f, 0.76f, 1.0f, 0f));

            if (isFreeze)
            {
                SpawnImpactRing(targetWorldPos, new Color(0.40f, 0.88f, 1.0f, 0.96f), 1.25f, 0.38f);
                SpawnImpactRing(targetWorldPos, new Color(0.92f, 0.99f, 1.0f, 0.98f), 0.82f, 0.26f);
                Vector3 bodyPos = targetWorldPos + Vector3.up * 0.48f;
                SpawnStyledQuadFx(
                    _spikeBurstMat, bodyPos, Quaternion.identity, true,
                    0.30f, new Vector3(0.52f, 0.52f, 1f), new Vector3(1.28f, 1.28f, 1f),
                    -16f, 20f,
                    new Color(0.92f, 0.99f, 1.0f, 0.98f), new Color(0.24f, 0.78f, 1.0f, 0f));
                for (int i = 0; i < 5; i++)
                {
                    Vector3 v = new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(0.3f, 1.4f), Random.Range(-1.5f, 1.5f));
                    SpawnBillboardParticle(
                        bodyPos, v, -2.8f, 1.8f, 0.32f,
                        0.13f, 0.02f,
                        new Color(0.94f, 0.99f, 1.0f, 1f), new Color(0.28f, 0.80f, 1.0f, 0f),
                        _softParticleMat, true, false);
                }
            }
            else
            {
                SpawnImpactRing(targetWorldPos, new Color(0.52f, 0.90f, 1.0f, 0.82f), 0.85f, 0.28f);
                Vector3 mistPos = targetWorldPos + Vector3.up * 0.55f;
                for (int i = 0; i < 2; i++)
                {
                    Vector3 v = new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(0.25f, 0.75f), Random.Range(-0.6f, 0.6f));
                    SpawnBillboardParticle(
                        mistPos, v, 0.1f, 2.0f, 0.38f,
                        0.28f, 0.58f,
                        new Color(0.76f, 0.95f, 1.0f, 0.62f), new Color(0.45f, 0.82f, 1.0f, 0f),
                        _smokeMat, true, false);
                }
            }
        }

        public void SpawnZoneAmbientSmoke(Vector3 worldPos, float radius, bool isBloodMist)
        {
            EnsureAssets();
            float r = Mathf.Max(0.8f, radius);
            int count = isBloodMist ? 2 : 2;
            for (int i = 0; i < count; i++)
            {
                float ang = Random.Range(0f, Mathf.PI * 2f);
                float dist = Random.Range(0f, r * 0.78f);
                Vector3 pos = worldPos + new Vector3(Mathf.Cos(ang) * dist, 0.22f, Mathf.Sin(ang) * dist);
                Vector3 vel = new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(0.45f, 0.95f), Random.Range(-0.35f, 0.35f));
                Color c0 = isBloodMist
                    ? new Color(0.78f, 0.08f, 0.14f, 0.52f)
                    : new Color(0.08f, 0.07f, 0.12f, 0.68f);
                Color c1 = isBloodMist
                    ? new Color(0.42f, 0.02f, 0.06f, 0f)
                    : new Color(0.04f, 0.04f, 0.06f, 0f);
                SpawnBillboardParticle(pos, vel, 0.08f, 1.6f, 0.95f, 0.75f, 1.38f, c0, c1, _smokeMat, true, false);
            }
        }

        public void SpawnPatriotSpearThrowVfx(Vector3 fromPos, Vector3 toPos, System.Action onHit)
        {
            EnsureAssets();
            Vector3 dir = toPos - fromPos;
            Vector3 norm = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.right;
            // Blazing muzzle burst
            SpawnBillboardParticle(
                fromPos + norm * 0.30f, norm * 0.6f, 0f, 2.0f, 0.20f,
                0.62f, 0.12f,
                new Color(1.0f, 0.95f, 0.58f, 1.0f), new Color(1.0f, 0.36f, 0.08f, 0f),
                _softParticleMat, true, false);
            SpawnStyledBolt(
                "patriot_spear", fromPos, toPos, 24.0f, 1.95f, 0.36f,
                new Color(1.0f, 0.34f, 0.10f, 0.98f), new Color(1.0f, 0.96f, 0.62f, 1.0f),
                onHit);
        }

        public void SpawnPatriotAuraPulse(Vector3 centerWorldPos)
        {
            EnsureAssets();
            Vector3 up = centerWorldPos + Vector3.up * 0.38f;
            SpawnImpactRing(centerWorldPos, new Color(0.76f, 0.08f, 0.14f, 0.92f), 2.35f, 0.58f);
            SpawnImpactRing(centerWorldPos, new Color(0.14f, 0.06f, 0.10f, 0.85f), 1.80f, 0.48f);
            SpawnStyledQuadFx(
                _spikeBurstMat, up, Quaternion.identity, true,
                0.48f, new Vector3(0.95f, 0.95f, 1f), new Vector3(2.25f, 2.25f, 1f),
                -22f, 28f,
                new Color(0.82f, 0.10f, 0.16f, 0.88f), new Color(0.08f, 0.04f, 0.06f, 0f));
        }

        public void SpawnMephistoHealVfx(Vector3 originWorldPos, Vector3 targetWorldPos, float radius)
        {
            EnsureAssets();
            float r = Mathf.Max(0.75f, radius);
            // Subtle pale-green cast glow on Mephisto
            SpawnBillboardParticle(
                originWorldPos + Vector3.up * 0.52f, Vector3.up * 0.25f, 0f, 2.0f, 0.24f,
                0.42f, 0.10f,
                new Color(0.68f, 1.0f, 0.78f, 0.85f), new Color(0.24f, 0.92f, 0.46f, 0f),
                _softParticleMat, true, false);
            // Concentric emerald / lime-green expanding ring pulses
            SpawnImpactRing(targetWorldPos, new Color(0.28f, 0.96f, 0.46f, 0.95f), r * 1.55f, 0.42f);
            SpawnImpactRing(targetWorldPos, new Color(0.76f, 1.0f, 0.80f, 0.92f), r * 1.05f, 0.30f);
            // Soft white-to-mint healing mist cloud
            Vector3 up = targetWorldPos + Vector3.up * 0.48f;
            for (int i = 0; i < 2; i++)
            {
                Vector3 v = new Vector3(Random.Range(-0.45f, 0.45f), Random.Range(0.4f, 0.95f), Random.Range(-0.45f, 0.45f));
                SpawnBillboardParticle(
                    up, v, 0.1f, 2.0f, 0.46f,
                    0.34f, 0.76f,
                    new Color(0.86f, 1.0f, 0.90f, 0.62f), new Color(0.32f, 0.95f, 0.52f, 0f),
                    _smokeMat, true, false);
            }
            for (int i = 0; i < 4; i++)
            {
                Vector3 v = new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(0.65f, 1.55f), Random.Range(-0.6f, 0.6f));
                SpawnBillboardParticle(
                    up, v, 0.05f, 1.8f, 0.42f,
                    0.12f, 0.02f,
                    new Color(0.78f, 1.0f, 0.82f, 1.0f), new Color(0.24f, 0.92f, 0.46f, 0f),
                    _softParticleMat, true, false);
            }
        }

        public void SpawnPursuerCollapseVfx(Vector3 centerWorldPos, float radius)
        {
            EnsureAssets();
            float r = Mathf.Max(1.4f, radius);
            Vector3 up = centerWorldPos + Vector3.up * 0.46f;
            if (Camera.main != null) up -= Camera.main.transform.forward * 0.25f;
            // Crimson-black radial shockwave burst
            SpawnImpactRing(centerWorldPos, new Color(0.86f, 0.08f, 0.16f, 0.98f), r * 1.95f, 0.46f);
            SpawnImpactRing(centerWorldPos, new Color(0.10f, 0.06f, 0.14f, 0.92f), r * 1.55f, 0.52f);
            // Glowing violet-purple jagged crack/starburst
            SpawnStyledQuadFx(
                _spikeBurstMat, up, Quaternion.identity, true,
                0.42f, new Vector3(0.75f, 0.75f, 1f), new Vector3(r * 1.25f, r * 1.25f, 1f),
                -20f, 24f,
                new Color(0.72f, 0.28f, 1.0f, 0.98f), new Color(0.28f, 0.06f, 0.44f, 0f));
            for (int i = 0; i < 5; i++)
            {
                float ang = (Mathf.PI * 2f * i) / 5f + 0.2f;
                Vector3 vel = new Vector3(Mathf.Cos(ang) * 1.6f, Random.Range(0.35f, 1.05f), Mathf.Sin(ang) * 1.6f);
                SpawnBillboardParticle(
                    up, vel, 0.1f, 1.9f, 0.65f,
                    0.55f, 1.15f,
                    new Color(0.10f, 0.07f, 0.14f, 0.80f), new Color(0.04f, 0.03f, 0.06f, 0f),
                    _smokeMat, true, false);
            }
        }

        public void SpawnPursuerPhase2Vfx(Vector3 centerWorldPos, float radius)
        {
            EnsureAssets();
            float r = Mathf.Max(1.6f, radius);
            Vector3 up = centerWorldPos + Vector3.up * 0.55f;
            // Bright white-silver radial flash burst
            SpawnBillboardParticle(
                up, Vector3.zero, 0f, 0f, 0.36f,
                0.95f, r * 1.55f,
                new Color(0.98f, 0.99f, 1.0f, 1.0f), new Color(0.72f, 0.62f, 0.95f, 0f),
                _softParticleMat, true, false);
            SpawnStyledQuadFx(
                _spikeBurstMat, up, Quaternion.identity, true,
                0.40f, new Vector3(0.85f, 0.85f, 1f), new Vector3(r * 1.35f, r * 1.35f, 1f),
                -15f, 25f,
                new Color(0.98f, 0.98f, 1.0f, 1.0f), new Color(0.56f, 0.20f, 0.85f, 0f));
            // Dark crimson & faint cyan-violet concentric rings
            SpawnImpactRing(centerWorldPos, new Color(0.86f, 0.10f, 0.22f, 0.96f), r * 1.95f, 0.58f);
            SpawnImpactRing(centerWorldPos, new Color(0.56f, 0.72f, 1.0f, 0.92f), r * 1.35f, 0.44f);
        }

        public void SpawnPatriotPhase2Vfx(Vector3 centerWorldPos, float radius)
        {
            EnsureAssets();
            float r = Mathf.Max(2.0f, radius);
            Vector3 up = centerWorldPos + Vector3.up * 0.60f;
            if (Camera.main != null) up -= Camera.main.transform.forward * 0.25f;
            // Blinding fiery golden-white & bright orange horizontal awakening shockwave
            SpawnStyledQuadFx(
                _boltStreakMat, up, Quaternion.Euler(52f, 0f, 0f), false,
                0.42f, new Vector3(1.8f, 0.45f, 1f), new Vector3(4.6f, 0.95f, 1f),
                0f, 0f,
                new Color(1.0f, 0.96f, 0.66f, 1.0f), new Color(1.0f, 0.34f, 0.08f, 0f));
            SpawnBillboardParticle(
                up, Vector3.zero, 0f, 0f, 0.34f,
                1.05f, r * 1.65f,
                new Color(1.0f, 0.98f, 0.78f, 1.0f), new Color(1.0f, 0.42f, 0.08f, 0f),
                _softParticleMat, true, false);
            SpawnImpactRing(centerWorldPos, new Color(1.0f, 0.80f, 0.24f, 1.0f), r * 2.1f, 0.56f);
            SpawnImpactRing(centerWorldPos, new Color(0.92f, 0.14f, 0.12f, 0.96f), r * 1.55f, 0.46f);
            // Swirling dark crimson-black radial shards
            SpawnStyledQuadFx(
                _spikeBurstMat, up, Quaternion.identity, true,
                0.48f, new Vector3(0.90f, 0.90f, 1f), new Vector3(r * 1.45f, r * 1.45f, 1f),
                -24f, 30f,
                new Color(0.96f, 0.28f, 0.12f, 0.98f), new Color(0.14f, 0.04f, 0.06f, 0f));
            for (int i = 0; i < 10; i++)
            {
                float ang = Random.Range(0f, Mathf.PI * 2f);
                float spd = Random.Range(1.4f, 3.4f);
                Vector3 v = new Vector3(Mathf.Cos(ang) * spd, Random.Range(0.4f, 2.2f), Mathf.Sin(ang) * spd);
                bool gold = (i % 2 == 0);
                SpawnBillboardParticle(
                    up, v, -3.4f, 1.7f, 0.38f,
                    0.16f, 0.02f,
                    gold ? new Color(1.0f, 0.94f, 0.46f, 1f) : new Color(0.96f, 0.24f, 0.12f, 1f),
                    new Color(0.55f, 0.06f, 0.04f, 0f),
                    _softParticleMat, true, false);
            }
        }

        public void SpawnDuqaraelAmberVfx(Vector3 targetWorldPos, float radius)
        {
            EnsureAssets();
            Vector3 up = targetWorldPos + Vector3.up * 0.56f;
            SpawnImpactRing(targetWorldPos, new Color(0.84f, 0.08f, 0.16f, 0.96f), Mathf.Max(0.9f, radius), 0.52f);
            // Floating black-core crimson-glowing crystalline orb
            SpawnStyledQuadFx(
                _darkOrbMat, up, Quaternion.identity, true,
                0.65f, new Vector3(0.55f, 0.55f, 1f), new Vector3(0.88f, 0.88f, 1f),
                -15f, 45f,
                new Color(0.94f, 0.12f, 0.20f, 1.0f), new Color(0.72f, 0.04f, 0.12f, 0f));
            for (int i = 0; i < 3; i++)
            {
                Vector3 v = new Vector3(Random.Range(-0.7f, 0.7f), Random.Range(0.3f, 0.95f), Random.Range(-0.7f, 0.7f));
                SpawnBillboardParticle(
                    up, v, 0.1f, 1.8f, 0.52f,
                    0.28f, 0.62f,
                    new Color(0.74f, 0.06f, 0.14f, 0.62f), new Color(0.28f, 0.02f, 0.06f, 0f),
                    _smokeMat, true, false);
            }
        }

        public void SpawnDuqaraelBloodMistVfx(Vector3 targetWorldPos, float radius)
        {
            EnsureAssets();
            float r = Mathf.Max(1.6f, radius);
            Vector3 up = targetWorldPos + Vector3.up * 0.45f;
            SpawnImpactRing(targetWorldPos, new Color(0.86f, 0.08f, 0.14f, 0.96f), r * 1.95f, 0.56f);
            SpawnImpactRing(targetWorldPos, new Color(0.44f, 0.02f, 0.08f, 0.90f), r * 1.35f, 0.46f);
            SpawnStyledQuadFx(
                _spikeBurstMat, up, Quaternion.identity, true,
                0.38f, new Vector3(0.72f, 0.72f, 1f), new Vector3(r * 1.15f, r * 1.15f, 1f),
                -18f, 22f,
                new Color(0.96f, 0.16f, 0.22f, 0.95f), new Color(0.40f, 0.02f, 0.08f, 0f));
            for (int i = 0; i < 6; i++)
            {
                float ang = (Mathf.PI * 2f * i) / 6f + 0.15f;
                Vector3 vel = new Vector3(Mathf.Cos(ang) * 1.45f, Random.Range(0.25f, 0.85f), Mathf.Sin(ang) * 1.45f);
                SpawnBillboardParticle(
                    up, vel, 0.08f, 1.7f, 0.72f,
                    0.62f, 1.32f,
                    new Color(0.82f, 0.08f, 0.16f, 0.68f), new Color(0.36f, 0.02f, 0.06f, 0f),
                    _smokeMat, true, false);
            }
        }

        public void SpawnSelfCannonBombardVfx(Vector3 targetWorldPos, float radius)
        {
            EnsureAssets();
            float r = Mathf.Max(1.2f, radius);
            Vector3 up = targetWorldPos + Vector3.up * 0.48f;
            if (Camera.main != null) up -= Camera.main.transform.forward * 0.24f;
            // High-angle descending bright white-core glowing violet-magenta artillery streak
            SpawnStyledQuadFx(
                _boltStreakMat, up + Vector3.up * 1.45f, Quaternion.identity, true,
                0.24f, new Vector3(3.2f, 0.42f, 1f), new Vector3(2.4f, 0.12f, 1f),
                -82f, -82f,
                new Color(1.0f, 0.90f, 1.0f, 1.0f), new Color(0.86f, 0.24f, 0.96f, 0f));
            // Concentric violet/pink shock rings
            SpawnImpactRing(targetWorldPos, new Color(0.88f, 0.28f, 0.98f, 0.96f), r * 1.45f, 0.36f);
            SpawnImpactRing(targetWorldPos, new Color(1.0f, 0.80f, 0.98f, 0.96f), r * 0.88f, 0.24f);
            SpawnStyledQuadFx(
                _spikeBurstMat, up, Quaternion.identity, true,
                0.30f, new Vector3(0.58f, 0.58f, 1f), new Vector3(r * 1.05f, r * 1.05f, 1f),
                -18f, 22f,
                new Color(1.0f, 0.88f, 1.0f, 1.0f), new Color(0.82f, 0.18f, 0.94f, 0f));
            for (int i = 0; i < 3; i++)
            {
                Vector3 v = new Vector3(Random.Range(-0.9f, 0.9f), Random.Range(0.4f, 1.15f), Random.Range(-0.9f, 0.9f));
                SpawnBillboardParticle(
                    up, v, 0.12f, 2.0f, 0.46f,
                    0.36f, 0.84f,
                    new Color(0.76f, 0.52f, 0.88f, 0.62f), new Color(0.28f, 0.12f, 0.38f, 0f),
                    _smokeMat, true, false);
            }
            for (int i = 0; i < 7; i++)
            {
                bool whitePink = (i % 2 == 0);
                Vector3 v = new Vector3(Random.Range(-1.9f, 1.9f), Random.Range(0.4f, 2.0f), Random.Range(-1.9f, 1.9f));
                SpawnBillboardParticle(
                    up, v, -3.6f, 1.8f, 0.28f,
                    0.14f, 0.02f,
                    whitePink ? new Color(1.0f, 0.86f, 1.0f, 1f) : new Color(0.86f, 0.26f, 1.0f, 1f),
                    new Color(0.52f, 0.08f, 0.72f, 0f),
                    _softParticleMat, true, false);
            }
        }

        public void SpawnSteamOverdriveVfx(Vector3 centerWorldPos, float radius)
        {
            EnsureAssets();
            float r = Mathf.Max(1.2f, radius);
            Vector3 up = centerWorldPos + Vector3.up * 0.52f;
            // Glowing translucent fiery orange-amber overdrive dome burst
            SpawnBillboardParticle(
                up, Vector3.zero, 0f, 0f, 0.52f,
                0.78f, r * 1.45f,
                new Color(1.0f, 0.64f, 0.20f, 0.72f), new Color(0.96f, 0.26f, 0.06f, 0f),
                _softParticleMat, true, false);
            SpawnImpactRing(centerWorldPos, new Color(1.0f, 0.54f, 0.14f, 0.96f), 1.65f, 0.44f);
            SpawnImpactRing(centerWorldPos, new Color(1.0f, 0.84f, 0.36f, 0.96f), 1.10f, 0.32f);
            for (int i = 0; i < 4; i++)
            {
                bool hot = (i % 2 == 0);
                Vector3 v = new Vector3(Random.Range(-0.85f, 0.85f), Random.Range(0.55f, 1.35f), Random.Range(-0.85f, 0.85f));
                SpawnBillboardParticle(
                    up, v, 0.15f, 1.8f, 0.58f,
                    0.34f, 0.82f,
                    hot ? new Color(1.0f, 0.44f, 0.12f, 0.68f) : new Color(0.92f, 0.90f, 0.88f, 0.62f),
                    new Color(0.24f, 0.18f, 0.16f, 0f),
                    _smokeMat, true, false);
            }
            for (int i = 0; i < 6; i++)
            {
                Vector3 v = new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(0.5f, 1.8f), Random.Range(-1.5f, 1.5f));
                SpawnBillboardParticle(
                    up, v, -2.6f, 1.8f, 0.34f,
                    0.13f, 0.02f,
                    new Color(1.0f, 0.88f, 0.52f, 1f), new Color(0.98f, 0.34f, 0.08f, 0f),
                    _softParticleMat, true, false);
            }
        }

        public void SpawnEmberFormVfx(Vector3 centerWorldPos, bool isRevive)
        {
            EnsureAssets();
            Vector3 up = centerWorldPos + Vector3.up * 0.46f;
            if (!isRevive)
            {
                // Smoldering dark-charcoal/violet ember pile burst (FC-EX-8 05:28-05:29)
                SpawnImpactRing(centerWorldPos, new Color(0.76f, 0.22f, 0.92f, 0.92f), 0.95f, 0.42f);
                for (int i = 0; i < 4; i++)
                {
                    Vector3 v = new Vector3(Random.Range(-0.7f, 0.7f), Random.Range(0.35f, 0.95f), Random.Range(-0.7f, 0.7f));
                    SpawnBillboardParticle(
                        up, v, 0.10f, 1.9f, 0.62f,
                        0.36f, 0.82f,
                        new Color(0.18f, 0.12f, 0.24f, 0.78f), new Color(0.06f, 0.04f, 0.08f, 0f),
                        _smokeMat, true, false);
                }
                for (int i = 0; i < 6; i++)
                {
                    Vector3 v = new Vector3(Random.Range(-1.0f, 1.0f), Random.Range(0.4f, 1.45f), Random.Range(-1.0f, 1.0f));
                    SpawnBillboardParticle(
                        up, v, -1.6f, 1.8f, 0.46f,
                        0.12f, 0.02f,
                        new Color(0.92f, 0.36f, 1.0f, 1f), new Color(0.44f, 0.08f, 0.64f, 0f),
                        _softParticleMat, true, false);
                }
            }
            else
            {
                // Bright violet-white flame flare revive burst (FC-EX-8 05:30-05:31)
                SpawnBillboardParticle(
                    up, Vector3.zero, 0f, 0f, 0.30f,
                    0.58f, 1.38f,
                    new Color(0.96f, 0.84f, 1.0f, 0.98f), new Color(0.72f, 0.22f, 0.98f, 0f),
                    _softParticleMat, true, false);
                SpawnImpactRing(centerWorldPos, new Color(0.84f, 0.30f, 1.0f, 0.98f), 1.45f, 0.40f);
                SpawnImpactRing(centerWorldPos, new Color(1.0f, 0.78f, 1.0f, 0.96f), 0.95f, 0.28f);
                SpawnStyledQuadFx(
                    _spikeBurstMat, up, Quaternion.identity, true,
                    0.34f, new Vector3(0.55f, 0.55f, 1f), new Vector3(1.38f, 1.38f, 1f),
                    -16f, 22f,
                    new Color(0.98f, 0.86f, 1.0f, 1.0f), new Color(0.68f, 0.16f, 0.96f, 0f));
                for (int i = 0; i < 7; i++)
                {
                    Vector3 v = new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(0.4f, 1.8f), Random.Range(-1.6f, 1.6f));
                    SpawnBillboardParticle(
                        up, v, -3.0f, 1.8f, 0.32f,
                        0.13f, 0.02f,
                        new Color(0.96f, 0.62f, 1.0f, 1f), new Color(0.52f, 0.10f, 0.82f, 0f),
                        _softParticleMat, true, false);
                }
            }
        }

        public void SpawnEblanaDominateVfx(Vector3 originWorldPos, Vector3 targetWorldPos, float radius)
        {
            EnsureAssets();
            float r = Mathf.Max(1.6f, radius);
            // Thin lavender-violet circular aura ring at origin (FC-EX-8 05:06, 05:25)
            SpawnImpactRing(originWorldPos, new Color(0.84f, 0.66f, 1.0f, 0.94f), r * 1.15f, 0.52f);
            Vector3 tgtUp = targetWorldPos + Vector3.up * 0.50f;
            if (Camera.main != null) tgtUp -= Camera.main.transform.forward * 0.24f;
            // Swirling dark blue-violet & silver-black vortex barrier
            SpawnStyledQuadFx(
                _darkOrbMat, tgtUp, Quaternion.identity, true,
                0.56f, new Vector3(0.65f, 0.65f, 1f), new Vector3(r * 0.92f, r * 0.92f, 1f),
                -25f, 65f,
                new Color(0.52f, 0.38f, 1.0f, 0.96f), new Color(0.24f, 0.12f, 0.56f, 0f));
            SpawnStyledQuadFx(
                _slashArcMat, tgtUp, Quaternion.identity, true,
                0.48f, new Vector3(0.85f, 0.85f, 1f), new Vector3(r * 1.15f, r * 1.15f, 1f),
                -55f, 80f,
                new Color(0.86f, 0.22f, 0.76f, 0.94f), new Color(0.28f, 0.08f, 0.44f, 0f));
            SpawnStyledQuadFx(
                _spikeBurstMat, tgtUp, Quaternion.identity, true,
                0.38f, new Vector3(0.62f, 0.62f, 1f), new Vector3(r * 1.08f, r * 1.08f, 1f),
                -18f, 24f,
                new Color(0.96f, 0.46f, 0.94f, 0.96f), new Color(0.46f, 0.10f, 0.68f, 0f));
            for (int i = 0; i < 5; i++)
            {
                float ang = (Mathf.PI * 2f * i) / 5f + 0.2f;
                Vector3 vel = new Vector3(Mathf.Cos(ang) * 1.3f, Random.Range(0.35f, 1.05f), Mathf.Sin(ang) * 1.3f);
                SpawnBillboardParticle(
                    tgtUp, vel, 0.12f, 1.8f, 0.64f,
                    0.48f, 1.05f,
                    new Color(0.54f, 0.14f, 0.68f, 0.68f), new Color(0.14f, 0.04f, 0.26f, 0f),
                    _smokeMat, true, false);
            }
        }

        public void SpawnEblanaPhase2Vfx(Vector3 centerWorldPos, float radius)
        {
            EnsureAssets();
            float r = Mathf.Max(2.0f, radius);
            Vector3 up = centerWorldPos + Vector3.up * 0.58f;
            if (Camera.main != null) up -= Camera.main.transform.forward * 0.26f;
            // Expanding smoky white-silver / pale-cyan spherical shockwave (FC-EX-8 05:31-05:32)
            SpawnBillboardParticle(
                up, Vector3.zero, 0f, 0f, 0.42f,
                1.0f, r * 1.75f,
                new Color(0.94f, 0.97f, 1.0f, 0.96f), new Color(0.48f, 0.68f, 1.0f, 0f),
                _softParticleMat, true, false);
            SpawnImpactRing(centerWorldPos, new Color(0.86f, 0.94f, 1.0f, 0.98f), r * 2.2f, 0.56f);
            SpawnImpactRing(centerWorldPos, new Color(0.54f, 0.30f, 1.0f, 0.96f), r * 1.55f, 0.44f);
            // Bright swirling electric-violet & dark magenta-crimson flame vortex burst
            SpawnStyledQuadFx(
                _slashArcMat, up, Quaternion.identity, true,
                0.48f, new Vector3(0.95f, 0.95f, 1f), new Vector3(r * 1.48f, r * 1.48f, 1f),
                -60f, 95f,
                new Color(0.60f, 0.38f, 1.0f, 0.98f), new Color(0.28f, 0.08f, 0.62f, 0f));
            SpawnStyledQuadFx(
                _spikeBurstMat, up, Quaternion.identity, true,
                0.44f, new Vector3(0.85f, 0.85f, 1f), new Vector3(r * 1.38f, r * 1.38f, 1f),
                -22f, 28f,
                new Color(0.96f, 0.78f, 1.0f, 1.0f), new Color(0.42f, 0.16f, 0.92f, 0f));
            for (int i = 0; i < 5; i++)
            {
                float ang = (Mathf.PI * 2f * i) / 5f + 0.3f;
                Vector3 vel = new Vector3(Mathf.Cos(ang) * 1.6f, Random.Range(0.4f, 1.15f), Mathf.Sin(ang) * 1.6f);
                SpawnBillboardParticle(
                    up, vel, 0.10f, 1.8f, 0.68f,
                    0.54f, 1.18f,
                    new Color(0.42f, 0.10f, 0.56f, 0.72f), new Color(0.12f, 0.04f, 0.22f, 0f),
                    _smokeMat, true, false);
            }
            for (int i = 0; i < 10; i++)
            {
                float ang = Random.Range(0f, Mathf.PI * 2f);
                float spd = Random.Range(1.4f, 3.3f);
                Vector3 v = new Vector3(Mathf.Cos(ang) * spd, Random.Range(0.4f, 2.1f), Mathf.Sin(ang) * spd);
                bool paleBlue = (i % 2 == 0);
                SpawnBillboardParticle(
                    up, v, -3.2f, 1.7f, 0.38f,
                    0.15f, 0.02f,
                    paleBlue ? new Color(0.86f, 0.94f, 1.0f, 1f) : new Color(0.68f, 0.32f, 1.0f, 1f),
                    new Color(0.32f, 0.08f, 0.74f, 0f),
                    _softParticleMat, true, false);
            }
        }

        public void SpawnVisitorShieldStackVfx(Vector3 centerWorldPos)
        {
            EnsureAssets();
            Vector3 up = centerWorldPos + Vector3.up * 0.48f;
            SpawnImpactRing(centerWorldPos, new Color(0.62f, 0.92f, 1.0f, 0.92f), 0.90f, 0.36f);
            SpawnBillboardParticle(
                up, Vector3.zero, 0f, 0f, 0.34f,
                0.56f, 0.96f,
                new Color(0.76f, 0.96f, 1.0f, 0.56f), new Color(0.42f, 0.80f, 0.98f, 0f),
                _softParticleMat, true, false);
        }

        public void SpawnReaperAuraPulseVfx(Vector3 centerWorldPos, float radius)
        {
            EnsureAssets();
            SpawnImpactRing(centerWorldPos, new Color(0.34f, 0.94f, 0.92f, 0.82f), Mathf.Max(1.0f, radius * 1.35f), 0.65f);
        }

        public void SpawnVacuoleCastVfx(Vector3 centerWorldPos)
        {
            EnsureAssets();
            Vector3 up = centerWorldPos + Vector3.up * 0.55f;
            // Coiling dark violet-purple tentacle/slime invuln aura (SV-EX-5 01:58)
            SpawnImpactRing(centerWorldPos, new Color(0.32f, 0.94f, 0.68f, 0.94f), 1.65f, 0.48f);
            SpawnStyledQuadFx(
                _darkOrbMat, up, Quaternion.identity, true,
                0.55f, new Vector3(0.75f, 0.75f, 1f), new Vector3(1.45f, 1.45f, 1f),
                -20f, 65f,
                new Color(0.56f, 0.24f, 0.90f, 0.96f), new Color(0.22f, 0.08f, 0.42f, 0f));
            for (int i = 0; i < 4; i++)
            {
                Vector3 v = new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(0.25f, 0.95f), Random.Range(-0.8f, 0.8f));
                SpawnBillboardParticle(
                    up, v, 0.08f, 1.9f, 0.52f,
                    0.38f, 0.86f,
                    new Color(0.34f, 0.14f, 0.48f, 0.72f), new Color(0.12f, 0.04f, 0.22f, 0f),
                    _smokeMat, true, false);
            }
        }

        public void SpawnArtilleryLockOnVfx(Vector3 targetWorldPos, float radius, float duration)
        {
            EnsureAssets();
            float dur = Mathf.Max(0.45f, duration);
            float r = Mathf.Max(0.9f, radius);
            // Flat ground crimson-red 4-rotor crosshair (R8-8 01:31-01:32)
            SpawnStyledQuadFx(
                _crosshairMat, targetWorldPos + Vector3.up * 0.08f, Quaternion.Euler(90f, 0f, 0f), false,
                dur, new Vector3(r * 1.45f, r * 1.45f, 1f), new Vector3(r * 1.10f, r * 1.10f, 1f),
                0f, 45f,
                new Color(0.98f, 0.16f, 0.18f, 0.98f), new Color(1.0f, 0.44f, 0.12f, 0.92f));
            // Thin bright crimson-red vertical laser targeting beam descending from the sky
            SpawnStyledQuadFx(
                _boltStreakMat, targetWorldPos + Vector3.up * 2.35f, Quaternion.identity, true,
                dur * 0.95f, new Vector3(4.6f, 0.16f, 1f), new Vector3(4.6f, 0.09f, 1f),
                -90f, -90f,
                new Color(1.0f, 0.22f, 0.24f, 0.96f), new Color(1.0f, 0.48f, 0.18f, 0f));
        }

        public void SpawnArtilleryShellImpactVfx(Vector3 targetWorldPos, float radius)
        {
            EnsureAssets();
            float r = Mathf.Max(1.1f, radius);
            Vector3 up = targetWorldPos + Vector3.up * 0.46f;
            if (Camera.main != null) up -= Camera.main.transform.forward * 0.24f;
            // Fiery orange-amber fireball + crimson shockwave ring (R8-8 01:32)
            SpawnBillboardParticle(
                up, Vector3.zero, 0f, 0f, 0.34f,
                0.78f, r * 1.42f,
                new Color(1.0f, 0.92f, 0.56f, 1.0f), new Color(0.98f, 0.30f, 0.06f, 0f),
                _softParticleMat, true, false);
            SpawnImpactRing(targetWorldPos, new Color(0.94f, 0.18f, 0.16f, 0.98f), r * 1.75f, 0.40f);
            SpawnImpactRing(targetWorldPos, new Color(1.0f, 0.72f, 0.20f, 0.96f), r * 1.15f, 0.28f);
            SpawnStyledQuadFx(
                _spikeBurstMat, up, Quaternion.identity, true,
                0.32f, new Vector3(0.58f, 0.58f, 1f), new Vector3(r * 1.25f, r * 1.25f, 1f),
                -18f, 22f,
                new Color(1.0f, 0.86f, 0.36f, 1.0f), new Color(0.94f, 0.22f, 0.08f, 0f));
            for (int i = 0; i < 4; i++)
            {
                Vector3 v = new Vector3(Random.Range(-1.0f, 1.0f), Random.Range(0.4f, 1.25f), Random.Range(-1.0f, 1.0f));
                SpawnBillboardParticle(
                    up, v, 0.12f, 1.9f, 0.52f,
                    0.38f, 0.88f,
                    new Color(0.24f, 0.14f, 0.12f, 0.74f), new Color(0.08f, 0.06f, 0.06f, 0f),
                    _smokeMat, true, false);
            }
            for (int i = 0; i < 8; i++)
            {
                bool gold = (i % 2 == 0);
                Vector3 v = new Vector3(Random.Range(-2.0f, 2.0f), Random.Range(0.5f, 2.1f), Random.Range(-2.0f, 2.0f));
                SpawnBillboardParticle(
                    up, v, -3.6f, 1.8f, 0.32f,
                    0.14f, 0.02f,
                    gold ? new Color(1.0f, 0.90f, 0.42f, 1f) : new Color(0.98f, 0.30f, 0.08f, 1f),
                    new Color(0.66f, 0.10f, 0.04f, 0f),
                    _softParticleMat, true, false);
            }
        }

        public void SpawnRabidEruptionVfx(Vector3 originWorldPos, Vector3 targetWorldPos, float radius)
        {
            EnsureAssets();
            float r = Mathf.Max(1.2f, radius);
            // Glowing red-black channel orb at origin (H16-4 06:00-06:03)
            SpawnStyledQuadFx(
                _darkOrbMat, originWorldPos + Vector3.up * 0.75f, Quaternion.identity, true,
                0.38f, new Vector3(0.48f, 0.48f, 1f), new Vector3(0.92f, 0.92f, 1f),
                0f, 45f,
                new Color(0.96f, 0.12f, 0.18f, 0.98f), new Color(0.38f, 0.02f, 0.06f, 0f));
            Vector3 up = targetWorldPos + Vector3.up * 0.46f;
            if (Camera.main != null) up -= Camera.main.transform.forward * 0.24f;
            // Bright white-crimson radial ground-eruption bursts with dark crimson-black shards
            SpawnImpactRing(targetWorldPos, new Color(0.98f, 0.18f, 0.24f, 0.98f), r * 1.65f, 0.40f);
            SpawnImpactRing(targetWorldPos, new Color(0.14f, 0.04f, 0.08f, 0.92f), r * 1.25f, 0.44f);
            SpawnStyledQuadFx(
                _spikeBurstMat, up, Quaternion.identity, true,
                0.36f, new Vector3(0.62f, 0.62f, 1f), new Vector3(r * 1.32f, r * 1.32f, 1f),
                -20f, 24f,
                new Color(1.0f, 0.86f, 0.88f, 1.0f), new Color(0.76f, 0.06f, 0.12f, 0f));
            for (int i = 0; i < 4; i++)
            {
                Vector3 v = new Vector3(Random.Range(-0.9f, 0.9f), Random.Range(0.45f, 1.25f), Random.Range(-0.9f, 0.9f));
                SpawnBillboardParticle(
                    up, v, 0.10f, 1.9f, 0.50f,
                    0.36f, 0.84f,
                    new Color(0.22f, 0.06f, 0.10f, 0.78f), new Color(0.06f, 0.02f, 0.04f, 0f),
                    _smokeMat, true, false);
            }
            for (int i = 0; i < 7; i++)
            {
                bool white = (i % 2 == 0);
                Vector3 v = new Vector3(Random.Range(-1.8f, 1.8f), Random.Range(0.4f, 1.9f), Random.Range(-1.8f, 1.8f));
                SpawnBillboardParticle(
                    up, v, -3.5f, 1.8f, 0.30f,
                    0.13f, 0.02f,
                    white ? new Color(1.0f, 0.88f, 0.90f, 1f) : new Color(0.92f, 0.12f, 0.18f, 1f),
                    new Color(0.42f, 0.02f, 0.06f, 0f),
                    _softParticleMat, true, false);
            }
        }

        public void SpawnFrostNovaRingVfx(Vector3 centerWorldPos, float radius)
        {
            EnsureAssets();
            float r = Mathf.Max(1.6f, radius);
            Vector3 up = centerWorldPos + Vector3.up * 0.48f;
            if (Camera.main != null) up -= Camera.main.transform.forward * 0.24f;
            // Swirling black-grey & icy-white vortex aura (6-16 01:00-01:05)
            SpawnImpactRing(centerWorldPos, new Color(0.48f, 0.92f, 1.0f, 0.96f), r * 1.95f, 0.48f);
            SpawnImpactRing(centerWorldPos, new Color(0.18f, 0.24f, 0.32f, 0.92f), r * 1.50f, 0.52f);
            SpawnStyledQuadFx(
                _slashArcMat, up, Quaternion.identity, true,
                0.46f, new Vector3(0.95f, 0.95f, 1f), new Vector3(r * 1.38f, r * 1.38f, 1f),
                -55f, 85f,
                new Color(0.84f, 0.98f, 1.0f, 0.96f), new Color(0.18f, 0.24f, 0.32f, 0f));
            SpawnStyledQuadFx(
                _spikeBurstMat, up, Quaternion.identity, true,
                0.42f, new Vector3(0.75f, 0.75f, 1f), new Vector3(r * 1.32f, r * 1.32f, 1f),
                -18f, 22f,
                new Color(0.92f, 0.99f, 1.0f, 0.98f), new Color(0.20f, 0.26f, 0.34f, 0f));
            SpawnStyledQuadFx(
                _snowflakeMat, up + Vector3.up * 0.72f, Quaternion.identity, true,
                0.85f, new Vector3(0.55f, 0.55f, 1f), new Vector3(0.95f, 0.95f, 1f),
                -15f, 25f,
                new Color(0.88f, 0.98f, 1.0f, 1.0f), new Color(0.32f, 0.80f, 1.0f, 0f));
        }

        public void SpawnFrostNovaFreezeVfx(Vector3 targetWorldPos, float radius)
        {
            EnsureAssets();
            Vector3 up = targetWorldPos + Vector3.up * 0.62f;
            if (Camera.main != null) up -= Camera.main.transform.forward * 0.24f;
            // Tall translucent cyan-blue crystal ice block/frame burst (6-16 00:43, 01:05)
            SpawnStyledQuadFx(
                _tileFrameMat, up, Quaternion.identity, true,
                0.78f, new Vector3(0.86f, 1.32f, 1f), new Vector3(1.02f, 1.48f, 1f),
                0f, 0f,
                new Color(0.46f, 0.90f, 1.0f, 0.92f), new Color(0.22f, 0.72f, 0.98f, 0f));
            SpawnImpactRing(targetWorldPos, new Color(0.48f, 0.92f, 1.0f, 0.96f), Mathf.Max(1.0f, radius * 1.25f), 0.44f);
            SpawnStyledQuadFx(
                _spikeBurstMat, up, Quaternion.identity, true,
                0.38f, new Vector3(0.58f, 0.58f, 1f), new Vector3(1.42f, 1.42f, 1f),
                -16f, 20f,
                new Color(0.94f, 0.99f, 1.0f, 1.0f), new Color(0.28f, 0.78f, 1.0f, 0f));
            SpawnStyledQuadFx(
                _snowflakeMat, targetWorldPos + Vector3.up * 1.35f, Quaternion.identity, true,
                0.95f, new Vector3(0.52f, 0.52f, 1f), new Vector3(0.86f, 0.86f, 1f),
                -18f, 30f,
                new Color(0.92f, 0.99f, 1.0f, 1.0f), new Color(0.28f, 0.80f, 1.0f, 0f));
        }

        public void SpawnFrostNovaPhase2Vfx(Vector3 centerWorldPos, float radius)
        {
            EnsureAssets();
            float r = Mathf.Max(2.0f, radius);
            Vector3 up = centerWorldPos + Vector3.up * 0.56f;
            SpawnBillboardParticle(
                up, Vector3.zero, 0f, 0f, 0.42f,
                0.95f, r * 1.65f,
                new Color(0.92f, 0.99f, 1.0f, 0.96f), new Color(0.18f, 0.28f, 0.38f, 0f),
                _softParticleMat, true, false);
            SpawnImpactRing(centerWorldPos, new Color(0.62f, 0.96f, 1.0f, 0.98f), r * 2.15f, 0.56f);
            SpawnImpactRing(centerWorldPos, new Color(0.12f, 0.16f, 0.24f, 0.94f), r * 1.60f, 0.60f);
            SpawnStyledQuadFx(
                _spikeBurstMat, up, Quaternion.identity, true,
                0.48f, new Vector3(0.88f, 0.88f, 1f), new Vector3(r * 1.45f, r * 1.45f, 1f),
                -22f, 28f,
                new Color(0.94f, 0.99f, 1.0f, 1.0f), new Color(0.16f, 0.22f, 0.30f, 0f));
            for (int i = 0; i < 10; i++)
            {
                float ang = Random.Range(0f, Mathf.PI * 2f);
                float spd = Random.Range(1.4f, 3.2f);
                Vector3 v = new Vector3(Mathf.Cos(ang) * spd, Random.Range(0.4f, 2.0f), Mathf.Sin(ang) * spd);
                bool dark = (i % 2 == 1);
                SpawnBillboardParticle(
                    up, v, -3.2f, 1.7f, 0.38f,
                    0.15f, 0.02f,
                    dark ? new Color(0.22f, 0.28f, 0.36f, 1f) : new Color(0.90f, 0.99f, 1.0f, 1f),
                    new Color(0.16f, 0.56f, 0.82f, 0f),
                    _softParticleMat, true, false);
            }
        }

        public void SpawnTalulahFlameBurstVfx(Vector3 originWorldPos, Vector3 targetWorldPos, float radius)
        {
            EnsureAssets();
            float r = Mathf.Max(1.6f, radius);
            Vector3 up = targetWorldPos + Vector3.up * 0.50f;
            if (Camera.main != null) up -= Camera.main.transform.forward * 0.24f;
            // Bright white-hot core & fiery orange-gold circular detonation ring (JT8-2 02:56, 03:05)
            SpawnBillboardParticle(
                up, Vector3.zero, 0f, 0f, 0.38f,
                0.88f, r * 1.48f,
                new Color(1.0f, 0.98f, 0.78f, 1.0f), new Color(1.0f, 0.42f, 0.08f, 0f),
                _softParticleMat, true, false);
            SpawnImpactRing(targetWorldPos, new Color(1.0f, 0.76f, 0.20f, 0.98f), r * 1.95f, 0.46f);
            SpawnImpactRing(targetWorldPos, new Color(0.98f, 0.28f, 0.08f, 0.96f), r * 1.38f, 0.36f);
            SpawnStyledQuadFx(
                _spikeBurstMat, up, Quaternion.identity, true,
                0.38f, new Vector3(0.72f, 0.72f, 1f), new Vector3(r * 1.28f, r * 1.28f, 1f),
                -18f, 22f,
                new Color(1.0f, 0.96f, 0.62f, 1.0f), new Color(0.98f, 0.30f, 0.06f, 0f));
            for (int i = 0; i < 5; i++)
            {
                Vector3 v = new Vector3(Random.Range(-1.1f, 1.1f), Random.Range(0.45f, 1.35f), Random.Range(-1.1f, 1.1f));
                bool smoke = (i % 2 == 1);
                SpawnBillboardParticle(
                    up, v, 0.14f, 1.8f, 0.54f,
                    0.38f, 0.88f,
                    smoke ? new Color(0.32f, 0.10f, 0.08f, 0.68f) : new Color(1.0f, 0.46f, 0.10f, 0.72f),
                    new Color(0.14f, 0.04f, 0.03f, 0f),
                    _smokeMat, true, false);
            }
            for (int i = 0; i < 8; i++)
            {
                Vector3 v = new Vector3(Random.Range(-1.9f, 1.9f), Random.Range(0.4f, 2.0f), Random.Range(-1.9f, 1.9f));
                SpawnBillboardParticle(
                    up, v, -3.4f, 1.8f, 0.34f,
                    0.14f, 0.02f,
                    new Color(1.0f, 0.92f, 0.44f, 1f), new Color(0.96f, 0.24f, 0.06f, 0f),
                    _softParticleMat, true, false);
            }
        }

        public void SpawnBlackSnakeFirestormVfx(Vector3 originWorldPos, Vector3 targetWorldPos, float radius, bool isDetonate)
        {
            EnsureAssets();
            float r = Mathf.Max(1.6f, radius);
            Vector3 up = targetWorldPos + Vector3.up * 0.50f;
            if (isDetonate)
            {
                // 灼息引爆 (JT8-3 02:37, 02:40): pale white-silver smoke pulse + blazing orange-red-white eruption
                SpawnImpactRing(targetWorldPos, new Color(0.94f, 0.96f, 0.98f, 0.92f), r * 2.05f, 0.42f);
                SpawnTalulahFlameBurstVfx(originWorldPos, targetWorldPos, r);
                for (int i = 0; i < 3; i++)
                {
                    Vector3 v = new Vector3(Random.Range(-1.1f, 1.1f), Random.Range(0.35f, 1.0f), Random.Range(-1.1f, 1.1f));
                    SpawnBillboardParticle(
                        up, v, 0.12f, 1.9f, 0.50f,
                        0.42f, 0.95f,
                        new Color(0.92f, 0.94f, 0.96f, 0.64f), new Color(0.54f, 0.52f, 0.54f, 0f),
                        _smokeMat, true, false);
                }
                return;
            }
            // 不息恶火 (JT8-3 02:50): 3 diagonal blazing orange-gold firestorm streaks
            for (int i = -1; i <= 1; i++)
            {
                Vector3 offset = new Vector3(i * 0.95f, 0.65f + Mathf.Abs(i) * 0.25f, i * 0.35f);
                SpawnStyledQuadFx(
                    _boltStreakMat, up + offset, Quaternion.identity, true,
                    0.36f, new Vector3(3.4f, 0.42f, 1f), new Vector3(4.2f, 0.18f, 1f),
                    -24f, -24f,
                    new Color(1.0f, 0.92f, 0.50f, 1.0f), new Color(0.98f, 0.28f, 0.06f, 0f));
            }
            SpawnTalulahFlameBurstVfx(originWorldPos, targetWorldPos, r);
        }

        public void SpawnBlackSnakePhase2Vfx(Vector3 centerWorldPos, float radius)
        {
            EnsureAssets();
            float r = Mathf.Max(2.0f, radius);
            Vector3 up = centerWorldPos + Vector3.up * 0.56f;
            // Dark black-crimson shadow tendrils + fiery orange-red eruptions (JT8-3 03:36)
            SpawnImpactRing(centerWorldPos, new Color(0.14f, 0.04f, 0.08f, 0.96f), r * 2.15f, 0.58f);
            SpawnImpactRing(centerWorldPos, new Color(1.0f, 0.34f, 0.08f, 0.98f), r * 1.65f, 0.48f);
            SpawnStyledQuadFx(
                _slashArcMat, up, Quaternion.identity, true,
                0.48f, new Vector3(0.95f, 0.95f, 1f), new Vector3(r * 1.48f, r * 1.48f, 1f),
                -58f, 88f,
                new Color(0.96f, 0.18f, 0.12f, 0.98f), new Color(0.12f, 0.02f, 0.04f, 0f));
            for (int i = 0; i < 6; i++)
            {
                float ang = (Mathf.PI * 2f * i) / 6f;
                Vector3 v = new Vector3(Mathf.Cos(ang) * 1.6f, Random.Range(0.4f, 1.25f), Mathf.Sin(ang) * 1.6f);
                bool dark = (i % 2 == 0);
                SpawnBillboardParticle(
                    up, v, 0.12f, 1.8f, 0.68f,
                    0.50f, 1.15f,
                    dark ? new Color(0.14f, 0.04f, 0.06f, 0.86f) : new Color(1.0f, 0.42f, 0.08f, 0.78f),
                    new Color(0.06f, 0.02f, 0.02f, 0f),
                    _smokeMat, true, false);
            }
        }

        public void SpawnSteamKnightLiftoffVfx(Vector3 targetWorldPos, float radius)
        {
            EnsureAssets();
            float r = Mathf.Max(1.8f, radius);
            Vector3 up = targetWorldPos + Vector3.up * 0.48f;
            // Tall blinding golden-white vertical impact pillar (11-20 03:37)
            SpawnStyledQuadFx(
                _boltStreakMat, targetWorldPos + Vector3.up * 2.25f, Quaternion.identity, true,
                0.44f, new Vector3(4.8f, 0.95f, 1f), new Vector3(4.8f, 0.25f, 1f),
                -90f, -90f,
                new Color(1.0f, 0.97f, 0.78f, 1.0f), new Color(1.0f, 0.76f, 0.28f, 0f));
            // Pale-gold circular shockwave ring + dense white steam cloud
            SpawnImpactRing(targetWorldPos, new Color(1.0f, 0.90f, 0.56f, 0.98f), r * 2.05f, 0.48f);
            for (int i = 0; i < 6; i++)
            {
                float ang = (Mathf.PI * 2f * i) / 6f + 0.25f;
                Vector3 v = new Vector3(Mathf.Cos(ang) * 1.45f, Random.Range(0.4f, 1.2f), Mathf.Sin(ang) * 1.45f);
                SpawnBillboardParticle(
                    up, v, 0.12f, 1.8f, 0.62f,
                    0.50f, 1.15f,
                    new Color(0.94f, 0.94f, 0.92f, 0.76f), new Color(0.72f, 0.72f, 0.74f, 0f),
                    _smokeMat, true, false);
            }
            for (int i = 0; i < 8; i++)
            {
                bool blue = (i % 3 == 0);
                Vector3 v = new Vector3(Random.Range(-2.0f, 2.0f), Random.Range(0.4f, 2.0f), Random.Range(-2.0f, 2.0f));
                SpawnBillboardParticle(
                    up, v, -3.5f, 1.8f, 0.34f,
                    0.14f, 0.02f,
                    blue ? new Color(0.46f, 0.84f, 1.0f, 1f) : new Color(1.0f, 0.92f, 0.56f, 1f),
                    new Color(0.84f, 0.56f, 0.14f, 0f),
                    _softParticleMat, true, false);
            }
        }

        public void SpawnSteamKnightPhase2Vfx(Vector3 centerWorldPos, float radius)
        {
            EnsureAssets();
            float r = Mathf.Max(2.0f, radius);
            Vector3 up = centerWorldPos + Vector3.up * 0.58f;
            // Blazing deep crimson-red & dark-purple core burst + bright pale-gold ring + red/blue sparks (11-20 02:59-03:16)
            SpawnBillboardParticle(
                up, Vector3.zero, 0f, 0f, 0.44f,
                1.0f, r * 1.58f,
                new Color(0.98f, 0.18f, 0.24f, 0.98f), new Color(0.28f, 0.06f, 0.32f, 0f),
                _softParticleMat, true, false);
            SpawnImpactRing(centerWorldPos, new Color(1.0f, 0.90f, 0.56f, 0.98f), r * 2.15f, 0.58f);
            SpawnImpactRing(centerWorldPos, new Color(0.88f, 0.12f, 0.18f, 0.96f), r * 1.50f, 0.46f);
            SpawnStyledQuadFx(
                _spikeBurstMat, up, Quaternion.identity, true,
                0.46f, new Vector3(0.85f, 0.85f, 1f), new Vector3(r * 1.42f, r * 1.42f, 1f),
                -20f, 26f,
                new Color(1.0f, 0.28f, 0.24f, 1.0f), new Color(0.32f, 0.06f, 0.36f, 0f));
            for (int i = 0; i < 10; i++)
            {
                float ang = Random.Range(0f, Mathf.PI * 2f);
                float spd = Random.Range(1.5f, 3.3f);
                Vector3 v = new Vector3(Mathf.Cos(ang) * spd, Random.Range(0.4f, 2.1f), Mathf.Sin(ang) * spd);
                bool blue = (i % 2 == 1);
                SpawnBillboardParticle(
                    up, v, -3.4f, 1.7f, 0.38f,
                    0.15f, 0.02f,
                    blue ? new Color(0.38f, 0.82f, 1.0f, 1f) : new Color(1.0f, 0.28f, 0.20f, 1f),
                    new Color(0.42f, 0.06f, 0.12f, 0f),
                    _softParticleMat, true, false);
            }
        }

        public void SpawnKristenStarRingVfx(Vector3 centerWorldPos, float radius)
        {
            EnsureAssets();
            float r = Mathf.Max(1.8f, radius);
            // Warm golden-amber radial ring pulse + golden planetary arc + golden astronomical crosshair (CW-10 01:57, 02:56-03:07)
            SpawnImpactRing(centerWorldPos, new Color(1.0f, 0.78f, 0.26f, 0.94f), r * 1.85f, 0.54f);
            SpawnStyledQuadFx(
                _crosshairMat, centerWorldPos + Vector3.up * 0.08f, Quaternion.Euler(90f, 0f, 0f), false,
                0.72f, new Vector3(r * 1.38f, r * 1.38f, 1f), new Vector3(r * 1.62f, r * 1.62f, 1f),
                0f, 36f,
                new Color(1.0f, 0.82f, 0.32f, 0.88f), new Color(1.0f, 0.62f, 0.14f, 0f));
            SpawnStyledQuadFx(
                _slashArcMat, centerWorldPos + Vector3.up * 0.55f, Quaternion.identity, true,
                0.48f, new Vector3(r * 0.85f, r * 0.85f, 1f), new Vector3(r * 1.35f, r * 1.35f, 1f),
                -40f, 55f,
                new Color(1.0f, 0.88f, 0.44f, 0.90f), new Color(1.0f, 0.54f, 0.12f, 0f));
        }

        public void SpawnKristenHeatDeathVfx(Vector3 centerWorldPos, float radius)
        {
            EnsureAssets();
            float r = Mathf.Max(2.6f, radius);
            Vector3 up = centerWorldPos + Vector3.up * 0.60f;
            // Blazing golden-white & cosmic-amber planetary nova shockwave
            SpawnBillboardParticle(
                up, Vector3.zero, 0f, 0f, 0.48f,
                1.25f, r * 2.1f,
                new Color(1.0f, 0.98f, 0.80f, 1.0f), new Color(1.0f, 0.52f, 0.10f, 0f),
                _softParticleMat, true, false);
            SpawnImpactRing(centerWorldPos, new Color(1.0f, 0.94f, 0.62f, 1.0f), r * 2.65f, 0.62f);
            SpawnImpactRing(centerWorldPos, new Color(1.0f, 0.58f, 0.12f, 0.96f), r * 1.95f, 0.50f);
            SpawnStyledQuadFx(
                _crosshairMat, centerWorldPos + Vector3.up * 0.08f, Quaternion.Euler(90f, 0f, 0f), false,
                0.85f, new Vector3(r * 1.65f, r * 1.65f, 1f), new Vector3(r * 2.25f, r * 2.25f, 1f),
                0f, 60f,
                new Color(1.0f, 0.88f, 0.36f, 0.98f), new Color(1.0f, 0.48f, 0.08f, 0f));
            SpawnStyledQuadFx(
                _spikeBurstMat, up, Quaternion.identity, true,
                0.50f, new Vector3(1.0f, 1.0f, 1f), new Vector3(r * 1.55f, r * 1.55f, 1f),
                -22f, 30f,
                new Color(1.0f, 0.96f, 0.66f, 1.0f), new Color(1.0f, 0.48f, 0.08f, 0f));
            for (int i = 0; i < 12; i++)
            {
                float ang = (Mathf.PI * 2f * i) / 12f;
                float spd = Random.Range(1.8f, 3.8f);
                Vector3 v = new Vector3(Mathf.Cos(ang) * spd, Random.Range(0.5f, 2.2f), Mathf.Sin(ang) * spd);
                SpawnBillboardParticle(
                    up, v, -3.2f, 1.6f, 0.42f,
                    0.16f, 0.02f,
                    new Color(1.0f, 0.94f, 0.54f, 1f), new Color(1.0f, 0.44f, 0.08f, 0f),
                    _softParticleMat, true, false);
            }
        }

        public void SpawnZizaiBarrierVfx(Vector3 centerWorldPos, float radius)
        {
            EnsureAssets();
            float r = Mathf.Max(1.2f, radius);
            // Glowing cyan-blue & crimson-red concentric circular barrier (WR-10 02:25-02:35)
            SpawnImpactRing(centerWorldPos, new Color(0.28f, 0.84f, 1.0f, 0.96f), r * 1.65f, 0.58f);
            SpawnImpactRing(centerWorldPos, new Color(0.96f, 0.18f, 0.24f, 0.94f), r * 1.25f, 0.52f);
            SpawnBillboardParticle(
                centerWorldPos + Vector3.up * 0.54f, Vector3.zero, 0f, 0f, 0.42f,
                0.70f, r * 1.35f,
                new Color(0.46f, 0.88f, 1.0f, 0.58f), new Color(0.94f, 0.18f, 0.22f, 0f),
                _softParticleMat, true, false);
        }

        public void SpawnZizaiCrossBlastVfx(Vector3 targetWorldPos, float radius)
        {
            EnsureAssets();
            // Orthogonal crimson-red translucent cross-lane warning & blast tiles (WR-10 02:11)
            Vector2Int[] offsets = {
                Vector2Int.zero,
                new Vector2Int(-1, 0), new Vector2Int(1, 0),
                new Vector2Int(-2, 0), new Vector2Int(2, 0),
                new Vector2Int(0, -1), new Vector2Int(0, 1),
                new Vector2Int(0, -2), new Vector2Int(0, 2)
            };
            for (int i = 0; i < offsets.Length; i++)
            {
                Vector3 tilePos = targetWorldPos + new Vector3(offsets[i].x, 0.08f, offsets[i].y);
                SpawnStyledQuadFx(
                    _tileFrameMat, tilePos, Quaternion.Euler(90f, 0f, 0f), false,
                    0.56f, new Vector3(0.92f, 0.92f, 1f), new Vector3(1.06f, 1.06f, 1f),
                    0f, 0f,
                    new Color(0.98f, 0.18f, 0.22f, 0.94f), new Color(0.76f, 0.06f, 0.10f, 0f));
            }
            Vector3 up = targetWorldPos + Vector3.up * 0.38f;
            SpawnStyledQuadFx(
                _boltStreakMat, up, Quaternion.Euler(90f, 0f, 0f), false,
                0.38f, new Vector3(5.2f, 0.56f, 1f), new Vector3(5.8f, 0.20f, 1f),
                0f, 0f,
                new Color(1.0f, 0.30f, 0.26f, 0.98f), new Color(0.18f, 0.04f, 0.06f, 0f));
            SpawnStyledQuadFx(
                _boltStreakMat, up, Quaternion.Euler(90f, 0f, 0f), false,
                0.38f, new Vector3(5.2f, 0.56f, 1f), new Vector3(5.8f, 0.20f, 1f),
                90f, 90f,
                new Color(1.0f, 0.30f, 0.26f, 0.98f), new Color(0.18f, 0.04f, 0.06f, 0f));
        }

        public void SpawnManfredDodgeVfx(Vector3 centerWorldPos)
        {
            EnsureAssets();
            Vector3 up = centerWorldPos + Vector3.up * 0.50f;
            SpawnStyledQuadFx(
                _spikeBurstMat, up, Quaternion.identity, true,
                0.24f, new Vector3(0.45f, 0.45f, 1f), new Vector3(0.96f, 0.96f, 1f),
                -20f, 25f,
                new Color(0.94f, 0.14f, 0.20f, 0.96f), new Color(0.14f, 0.04f, 0.08f, 0f));
            for (int i = 0; i < 3; i++)
            {
                Vector3 v = new Vector3(Random.Range(-0.9f, 0.9f), Random.Range(0.25f, 0.95f), Random.Range(-0.9f, 0.9f));
                SpawnBillboardParticle(
                    up, v, 0.10f, 2.0f, 0.38f,
                    0.30f, 0.68f,
                    new Color(0.18f, 0.04f, 0.08f, 0.78f), new Color(0.06f, 0.02f, 0.04f, 0f),
                    _smokeMat, true, false);
            }
        }

        public void SpawnManfredPhase2Vfx(Vector3 centerWorldPos, float radius)
        {
            EnsureAssets();
            float r = Mathf.Max(1.8f, radius);
            Vector3 up = centerWorldPos + Vector3.up * 0.55f;
            SpawnBillboardParticle(
                up, Vector3.zero, 0f, 0f, 0.40f,
                0.90f, r * 1.55f,
                new Color(0.92f, 0.12f, 0.18f, 0.92f), new Color(0.16f, 0.02f, 0.06f, 0f),
                _softParticleMat, true, false);
            SpawnImpactRing(centerWorldPos, new Color(0.92f, 0.12f, 0.18f, 0.98f), r * 2.05f, 0.52f);
            SpawnImpactRing(centerWorldPos, new Color(0.10f, 0.06f, 0.10f, 0.94f), r * 1.48f, 0.58f);
            for (int i = 0; i < 4; i++)
            {
                float ang = (Mathf.PI * 2f * i) / 4f + 0.3f;
                Vector3 v = new Vector3(Mathf.Cos(ang) * 1.3f, Random.Range(0.35f, 1.05f), Mathf.Sin(ang) * 1.3f);
                SpawnBillboardParticle(
                    up, v, 0.10f, 1.9f, 0.58f,
                    0.42f, 0.92f,
                    new Color(0.10f, 0.06f, 0.10f, 0.80f), new Color(0.04f, 0.02f, 0.04f, 0f),
                    _smokeMat, true, false);
            }
        }

        public void SpawnChongMoltVfx(Vector3 centerWorldPos, float radius)
        {
            EnsureAssets();
            float r = Mathf.Max(1.6f, radius);
            Vector3 up = centerWorldPos + Vector3.up * 0.52f;
            // Crimson-red radial ink shockwave + scattering ivory ribbon shards (HS-9 02:58-03:00)
            SpawnImpactRing(centerWorldPos, new Color(0.92f, 0.14f, 0.20f, 0.98f), r * 1.95f, 0.48f);
            SpawnImpactRing(centerWorldPos, new Color(0.12f, 0.08f, 0.10f, 0.94f), r * 1.45f, 0.52f);
            SpawnStyledQuadFx(
                _spikeBurstMat, up, Quaternion.identity, true,
                0.38f, new Vector3(0.68f, 0.68f, 1f), new Vector3(r * 1.35f, r * 1.35f, 1f),
                -18f, 26f,
                new Color(0.98f, 0.94f, 0.82f, 1.0f), new Color(0.76f, 0.10f, 0.14f, 0f));
            for (int i = 0; i < 8; i++)
            {
                float ang = (Mathf.PI * 2f * i) / 8f;
                Vector3 v = new Vector3(Mathf.Cos(ang) * 1.65f, Random.Range(0.4f, 1.6f), Mathf.Sin(ang) * 1.65f);
                bool ivory = (i % 2 == 0);
                SpawnBillboardParticle(
                    up, v, -2.6f, 1.8f, 0.42f,
                    ivory ? 0.22f : 0.34f, ivory ? 0.04f : 0.72f,
                    ivory ? new Color(0.98f, 0.94f, 0.82f, 0.96f) : new Color(0.14f, 0.10f, 0.12f, 0.78f),
                    new Color(0.08f, 0.04f, 0.06f, 0f),
                    ivory ? _softParticleMat : _smokeMat, true, false);
            }
        }

        public void SpawnQuintusTideVfx(Vector3 originWorldPos, Vector3 targetWorldPos, float radius)
        {
            EnsureAssets();
            float r = Mathf.Max(2.0f, radius);
            // Red warning tiles + violet-blue & cyan-white foaming tidal wave (SV-9 01:07-01:11, 01:40)
            for (int i = -1; i <= 1; i++)
            {
                SpawnStyledQuadFx(
                    _tileFrameMat, targetWorldPos + new Vector3(i * 1.05f, 0.08f, 0f), Quaternion.Euler(90f, 0f, 0f), false,
                    0.46f, new Vector3(0.96f, 1.55f, 1f), new Vector3(1.06f, 1.70f, 1f),
                    0f, 0f,
                    new Color(0.96f, 0.18f, 0.22f, 0.84f), new Color(0.46f, 0.14f, 0.68f, 0f));
            }
            Vector3 up = targetWorldPos + Vector3.up * 0.48f;
            SpawnImpactRing(targetWorldPos, new Color(0.32f, 0.86f, 1.0f, 0.96f), r * 2.0f, 0.50f);
            SpawnImpactRing(targetWorldPos, new Color(0.44f, 0.28f, 0.92f, 0.92f), r * 1.50f, 0.44f);
            SpawnStyledQuadFx(
                _slashArcMat, up, Quaternion.identity, true,
                0.44f, new Vector3(1.2f, 0.95f, 1f), new Vector3(r * 1.55f, r * 1.25f, 1f),
                -22f, 22f,
                new Color(0.48f, 0.78f, 1.0f, 0.96f), new Color(0.36f, 0.20f, 0.82f, 0f));
            for (int i = 0; i < 6; i++)
            {
                float ang = (Mathf.PI * 2f * i) / 6f;
                Vector3 v = new Vector3(Mathf.Cos(ang) * 1.6f, Random.Range(0.35f, 1.05f), Mathf.Sin(ang) * 1.6f);
                SpawnBillboardParticle(
                    up, v, 0.10f, 1.8f, 0.56f,
                    0.46f, 1.05f,
                    new Color(0.76f, 0.96f, 1.0f, 0.72f), new Color(0.28f, 0.42f, 0.88f, 0f),
                    _smokeMat, true, false);
            }
        }

        public void SpawnQuintusTentacleVfx(Vector3 targetWorldPos)
        {
            EnsureAssets();
            Vector3 up = targetWorldPos + Vector3.up * 0.44f;
            SpawnImpactRing(targetWorldPos, new Color(0.28f, 0.78f, 0.98f, 0.94f), 1.38f, 0.46f);
            SpawnImpactRing(targetWorldPos, new Color(0.14f, 0.10f, 0.28f, 0.90f), 1.02f, 0.40f);
            for (int i = 0; i < 3; i++)
            {
                Vector3 v = new Vector3(Random.Range(-0.7f, 0.7f), Random.Range(0.45f, 1.25f), Random.Range(-0.7f, 0.7f));
                SpawnBillboardParticle(
                    up, v, 0.12f, 2.0f, 0.48f,
                    0.34f, 0.74f,
                    new Color(0.14f, 0.16f, 0.34f, 0.78f), new Color(0.06f, 0.06f, 0.16f, 0f),
                    _smokeMat, true, false);
            }
        }

        public void SpawnMaritusBoostVfx(Vector3 originWorldPos, Vector3 targetWorldPos)
        {
            EnsureAssets();
            // Thin pale ice-blue/silvery-white tether beam + translucent pale-blue/violet aura shell (BP-8 02:10, 02:27, 02:36)
            SpawnLinkBeam(originWorldPos + Vector3.up * 0.60f, targetWorldPos + Vector3.up * 0.50f, new Color(0.76f, 0.94f, 1.0f, 0.94f), 0.58f);
            SpawnImpactRing(targetWorldPos, new Color(0.68f, 0.88f, 1.0f, 0.92f), 1.18f, 0.48f);
            SpawnBillboardParticle(
                targetWorldPos + Vector3.up * 0.52f, Vector3.zero, 0f, 0f, 0.46f,
                0.76f, 1.32f,
                new Color(0.76f, 0.92f, 1.0f, 0.58f), new Color(0.56f, 0.44f, 0.96f, 0f),
                _softParticleMat, true, false);
            for (int i = 0; i < 4; i++)
            {
                bool crimson = (i % 2 == 0);
                Vector3 v = new Vector3(Random.Range(-0.9f, 0.9f), Random.Range(0.45f, 1.35f), Random.Range(-0.9f, 0.9f));
                SpawnBillboardParticle(
                    targetWorldPos + Vector3.up * 0.45f, v, -1.8f, 1.8f, 0.34f,
                    0.12f, 0.02f,
                    crimson ? new Color(1.0f, 0.62f, 0.68f, 1f) : new Color(0.92f, 0.98f, 1.0f, 1f),
                    new Color(0.54f, 0.72f, 0.96f, 0f),
                    _softParticleMat, true, false);
            }
        }

        public void SpawnMaritusPredatorVfx(Vector3 targetWorldPos)
        {
            EnsureAssets();
            Vector3 up = targetWorldPos + Vector3.up * 0.46f;
            SpawnImpactRing(targetWorldPos, new Color(0.64f, 0.84f, 1.0f, 0.90f), 1.25f, 0.44f);
            for (int i = 0; i < 4; i++)
            {
                Vector3 v = new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(0.35f, 1.0f), Random.Range(-0.8f, 0.8f));
                SpawnBillboardParticle(
                    up, v, 0.10f, 1.9f, 0.54f,
                    0.38f, 0.86f,
                    new Color(0.34f, 0.24f, 0.62f, 0.74f), new Color(0.12f, 0.08f, 0.26f, 0f),
                    _smokeMat, true, false);
            }
        }

        public void SpawnHaroldInspireVfx(Vector3 centerWorldPos, float radius)
        {
            EnsureAssets();
            float r = Mathf.Max(1.4f, radius);
            SpawnImpactRing(centerWorldPos, new Color(0.98f, 0.24f, 0.22f, 0.94f), r * 1.65f, 0.48f);
            SpawnImpactRing(centerWorldPos, new Color(1.0f, 0.82f, 0.28f, 0.92f), r * 1.15f, 0.36f);
            SpawnStyledQuadFx(
                _spikeBurstMat, centerWorldPos + Vector3.up * 0.95f, Quaternion.identity, true,
                0.38f, new Vector3(0.45f, 0.58f, 1f), new Vector3(0.88f, 1.12f, 1f),
                0f, 0f,
                new Color(1.0f, 0.28f, 0.22f, 0.98f), new Color(1.0f, 0.76f, 0.24f, 0f));
        }

        public void SpawnHaroldBarrageVfx(Vector3 targetWorldPos, float radius, bool isPhase2)
        {
            EnsureAssets();
            float r = Mathf.Max(1.4f, radius);
            Vector3 up = targetWorldPos + Vector3.up * 0.52f;
            // Golden-amber gear crosshair reticle (RS-8 03:46-03:56)
            SpawnStyledQuadFx(
                _crosshairMat, targetWorldPos + Vector3.up * 0.08f, Quaternion.Euler(90f, 0f, 0f), false,
                0.68f, new Vector3(r * 1.38f, r * 1.38f, 1f), new Vector3(r * 1.05f, r * 1.05f, 1f),
                0f, 45f,
                new Color(1.0f, 0.78f, 0.26f, 0.96f), new Color(0.96f, 0.22f, 0.18f, 0f));
            SpawnImpactRing(targetWorldPos, new Color(0.98f, 0.22f, 0.18f, 0.98f), r * 1.85f, 0.44f);
            SpawnImpactRing(targetWorldPos, new Color(1.0f, 0.92f, 0.54f, 0.96f), r * 1.25f, 0.32f);
            SpawnStyledQuadFx(
                _spikeBurstMat, up, Quaternion.identity, true,
                0.38f, new Vector3(0.62f, 0.62f, 1f), new Vector3(r * (isPhase2 ? 1.45f : 1.28f), r * (isPhase2 ? 1.45f : 1.28f), 1f),
                -18f, 22f,
                new Color(1.0f, 0.94f, 0.66f, 1.0f), new Color(0.96f, 0.18f, 0.16f, 0f));
            for (int i = 0; i < 8; i++)
            {
                bool gold = (i % 2 == 0);
                Vector3 v = new Vector3(Random.Range(-1.9f, 1.9f), Random.Range(0.4f, 2.0f), Random.Range(-1.9f, 1.9f));
                SpawnBillboardParticle(
                    up, v, -3.5f, 1.8f, 0.32f,
                    0.14f, 0.02f,
                    gold ? new Color(1.0f, 0.92f, 0.48f, 1f) : new Color(0.98f, 0.24f, 0.18f, 1f),
                    new Color(0.62f, 0.08f, 0.06f, 0f),
                    _softParticleMat, true, false);
            }
        }

        public void SpawnFoolDominionVfx(Vector3 originWorldPos, Vector3 targetWorldPos, float radius)
        {
            EnsureAssets();
            // Crimson-red veined floor tiles + glowing purple Fear burst + dark charcoal smoke (16-16 02:16, 03:22, 06:03)
            Vector2Int[] offsets = {
                Vector2Int.zero, new Vector2Int(-1, 0), new Vector2Int(1, 0), new Vector2Int(0, -1), new Vector2Int(0, 1)
            };
            for (int i = 0; i < offsets.Length; i++)
            {
                SpawnStyledQuadFx(
                    _tileFrameMat, targetWorldPos + new Vector3(offsets[i].x, 0.08f, offsets[i].y), Quaternion.Euler(90f, 0f, 0f), false,
                    0.68f, new Vector3(0.92f, 0.92f, 1f), new Vector3(1.10f, 1.10f, 1f),
                    0f, 0f,
                    new Color(0.86f, 0.10f, 0.16f, 0.90f), new Color(0.28f, 0.02f, 0.06f, 0f));
            }
            SpawnImpactRing(targetWorldPos, new Color(0.86f, 0.12f, 0.20f, 0.96f), Mathf.Max(1.6f, radius * 1.4f), 0.54f);
            SpawnStyledQuadFx(
                _spikeBurstMat, targetWorldPos + Vector3.up * 1.05f, Quaternion.identity, true,
                0.56f, new Vector3(0.55f, 0.55f, 1f), new Vector3(1.22f, 1.22f, 1f),
                -14f, 18f,
                new Color(0.76f, 0.24f, 1.0f, 0.98f), new Color(0.32f, 0.06f, 0.52f, 0f));
            for (int i = 0; i < 5; i++)
            {
                float ang = (Mathf.PI * 2f * i) / 5f + 0.2f;
                Vector3 v = new Vector3(Mathf.Cos(ang) * 1.25f, Random.Range(0.45f, 1.2f), Mathf.Sin(ang) * 1.25f);
                SpawnBillboardParticle(
                    targetWorldPos + Vector3.up * 0.44f, v, 0.12f, 1.8f, 0.66f,
                    0.48f, 1.08f,
                    new Color(0.10f, 0.08f, 0.10f, 0.82f), new Color(0.04f, 0.03f, 0.05f, 0f),
                    _smokeMat, true, false);
            }
        }

        public void SpawnWC4BlastVfx(Vector3 targetWorldPos, float radius)
        {
            EnsureAssets();
            float r = Mathf.Max(1.2f, radius);
            Vector3 up = targetWorldPos + Vector3.up * 0.50f;
            if (Camera.main != null) up -= Camera.main.transform.forward * 0.24f;
            // Massive fiery orange-yellow & crimson-red C4 fireball explosion (1-12 02:43-02:44)
            SpawnBillboardParticle(
                up, Vector3.zero, 0f, 0f, 0.36f,
                0.85f, r * 1.65f,
                new Color(1.0f, 0.94f, 0.56f, 1.0f), new Color(0.98f, 0.24f, 0.08f, 0f),
                _softParticleMat, true, false);
            SpawnImpactRing(targetWorldPos, new Color(1.0f, 0.62f, 0.14f, 0.98f), r * 1.95f, 0.44f);
            SpawnImpactRing(targetWorldPos, new Color(0.96f, 0.18f, 0.14f, 0.96f), r * 1.38f, 0.34f);
            SpawnStyledQuadFx(
                _spikeBurstMat, up, Quaternion.identity, true,
                0.34f, new Vector3(0.64f, 0.64f, 1f), new Vector3(r * 1.42f, r * 1.42f, 1f),
                -18f, 22f,
                new Color(1.0f, 0.92f, 0.48f, 1.0f), new Color(0.96f, 0.20f, 0.08f, 0f));
            for (int i = 0; i < 4; i++)
            {
                Vector3 v = new Vector3(Random.Range(-1.0f, 1.0f), Random.Range(0.4f, 1.2f), Random.Range(-1.0f, 1.0f));
                SpawnBillboardParticle(
                    up, v, 0.12f, 1.9f, 0.52f,
                    0.38f, 0.88f,
                    new Color(0.28f, 0.10f, 0.08f, 0.76f), new Color(0.08f, 0.04f, 0.04f, 0f),
                    _smokeMat, true, false);
            }
            for (int i = 0; i < 9; i++)
            {
                bool gold = (i % 2 == 0);
                Vector3 v = new Vector3(Random.Range(-2.1f, 2.1f), Random.Range(0.45f, 2.2f), Random.Range(-2.1f, 2.1f));
                SpawnBillboardParticle(
                    up, v, -3.6f, 1.8f, 0.32f,
                    0.14f, 0.02f,
                    gold ? new Color(1.0f, 0.92f, 0.44f, 1f) : new Color(0.98f, 0.26f, 0.10f, 1f),
                    new Color(0.64f, 0.08f, 0.04f, 0f),
                    _softParticleMat, true, false);
            }
        }

        public void SpawnSarkazShackleVfx(Vector3 originWorldPos, Vector3 targetWorldPos)
        {
            EnsureAssets();
            // Long dark-crimson blood-red tether beam + dual glowing crimson-pink shackle bands (4-9 01:20-01:22)
            SpawnLinkBeam(originWorldPos + Vector3.up * 0.55f, targetWorldPos + Vector3.up * 0.50f, new Color(0.90f, 0.10f, 0.24f, 0.96f), 0.78f);
            SpawnImpactRing(targetWorldPos, new Color(0.92f, 0.14f, 0.28f, 0.96f), 1.12f, 0.56f);
            Vector3 up = targetWorldPos + Vector3.up * 0.52f;
            if (Camera.main != null) up -= Camera.main.transform.forward * 0.24f;
            SpawnStyledQuadFx(
                _boltStreakMat, up + Vector3.up * 0.12f, Quaternion.identity, true,
                0.68f, new Vector3(1.18f, 0.20f, 1f), new Vector3(1.02f, 0.14f, 1f),
                6f, -6f,
                new Color(1.0f, 0.34f, 0.56f, 0.96f), new Color(0.76f, 0.08f, 0.24f, 0f));
            SpawnStyledQuadFx(
                _boltStreakMat, up - Vector3.up * 0.12f, Quaternion.identity, true,
                0.68f, new Vector3(1.18f, 0.20f, 1f), new Vector3(1.02f, 0.14f, 1f),
                -6f, 6f,
                new Color(1.0f, 0.34f, 0.56f, 0.96f), new Color(0.76f, 0.08f, 0.24f, 0f));
        }

        public void SpawnQingmingStealthVfx(Vector3 centerWorldPos, float radius)
        {
            EnsureAssets();
            float r = Mathf.Max(1.2f, radius);
            SpawnImpactRing(centerWorldPos, new Color(0.88f, 0.80f, 0.52f, 0.88f), r * 1.45f, 0.52f);
            SpawnImpactRing(centerWorldPos, new Color(0.18f, 0.16f, 0.20f, 0.78f), r * 1.10f, 0.46f);
            for (int i = 0; i < 3; i++)
            {
                Vector3 v = new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(0.3f, 0.9f), Random.Range(-0.8f, 0.8f));
                SpawnBillboardParticle(
                    centerWorldPos + Vector3.up * 0.42f, v, 0.08f, 1.9f, 0.48f,
                    0.34f, 0.74f,
                    new Color(0.24f, 0.22f, 0.20f, 0.62f), new Color(0.86f, 0.78f, 0.52f, 0f),
                    _smokeMat, true, false);
            }
        }

        public void SpawnQingmingLampVfx(Vector3 centerWorldPos, float radius)
        {
            EnsureAssets();
            Vector3 up = centerWorldPos + Vector3.up * 0.54f;
            // Billowing pale white-silver & warm gold ink smoke + spinning golden-black copper lamp orb (IW-8 01:27, 01:44)
            SpawnImpactRing(centerWorldPos, new Color(0.98f, 0.84f, 0.40f, 0.96f), Mathf.Max(1.1f, radius), 0.54f);
            SpawnStyledQuadFx(
                _darkOrbMat, up, Quaternion.identity, true,
                0.68f, new Vector3(0.58f, 0.58f, 1f), new Vector3(0.96f, 0.96f, 1f),
                0f, 95f,
                new Color(1.0f, 0.86f, 0.36f, 1.0f), new Color(0.86f, 0.62f, 0.16f, 0f));
            for (int i = 0; i < 5; i++)
            {
                bool gold = (i % 2 == 0);
                Vector3 v = new Vector3(Random.Range(-1.0f, 1.0f), Random.Range(0.35f, 1.15f), Random.Range(-1.0f, 1.0f));
                SpawnBillboardParticle(
                    up, v, 0.12f, 1.8f, 0.58f,
                    0.38f, 0.88f,
                    gold ? new Color(0.98f, 0.88f, 0.56f, 0.72f) : new Color(0.90f, 0.92f, 0.94f, 0.66f),
                    new Color(0.32f, 0.28f, 0.24f, 0f),
                    _smokeMat, true, false);
            }
        }

        public void SpawnBrandguiderHalfHpVfx(Vector3 centerWorldPos, float radius)
        {
            EnsureAssets();
            float r = Mathf.Max(1.6f, radius);
            Vector3 up = centerWorldPos + Vector3.up * 0.52f;
            // Crimson core flash + deep cobalt-blue misty aura dome + Nethersea Brand ring (SN-8 02:38-02:41)
            SpawnBillboardParticle(
                up, Vector3.zero, 0f, 0f, 0.56f,
                0.88f, r * 1.62f,
                new Color(0.20f, 0.44f, 0.98f, 0.72f), new Color(0.08f, 0.18f, 0.56f, 0f),
                _softParticleMat, true, false);
            SpawnImpactRing(centerWorldPos, new Color(0.22f, 0.74f, 1.0f, 0.96f), r * 1.95f, 0.54f);
            SpawnImpactRing(centerWorldPos, new Color(0.94f, 0.16f, 0.22f, 0.96f), r * 1.30f, 0.36f);
            SpawnStyledQuadFx(
                _spikeBurstMat, up, Quaternion.identity, true,
                0.34f, new Vector3(0.58f, 0.58f, 1f), new Vector3(1.38f, 1.38f, 1f),
                -18f, 22f,
                new Color(0.98f, 0.24f, 0.28f, 1.0f), new Color(0.26f, 0.78f, 1.0f, 0f));
            for (int i = 0; i < 4; i++)
            {
                Vector3 v = new Vector3(Random.Range(-0.9f, 0.9f), Random.Range(0.3f, 1.0f), Random.Range(-0.9f, 0.9f));
                SpawnBillboardParticle(
                    up, v, 0.10f, 1.9f, 0.56f,
                    0.40f, 0.88f,
                    new Color(0.14f, 0.30f, 0.76f, 0.74f), new Color(0.06f, 0.12f, 0.32f, 0f),
                    _smokeMat, true, false);
            }
            for (int i = 0; i < 6; i++)
            {
                bool cyan = (i % 2 == 0);
                Vector3 v = new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(0.35f, 1.7f), Random.Range(-1.6f, 1.6f));
                SpawnBillboardParticle(
                    up, v, -3.2f, 1.8f, 0.30f,
                    0.13f, 0.02f,
                    cyan ? new Color(0.46f, 0.92f, 1.0f, 1f) : new Color(1.0f, 0.26f, 0.30f, 1f),
                    new Color(0.12f, 0.28f, 0.68f, 0f),
                    _softParticleMat, true, false);
            }
        }

        public void SpawnTheresisSwordWaveVfx(Vector3 originWorldPos, Vector3 targetWorldPos, float radius)
        {
            EnsureAssets();
            float r = Mathf.Max(2.0f, radius);
            Vector3 up = originWorldPos + Vector3.up * 0.52f;
            Vector3 tgtUp = targetWorldPos + Vector3.up * 0.52f;
            Vector3 delta = targetWorldPos - originWorldPos;
            delta.y = 0f;
            float yaw = delta.sqrMagnitude > 0.01f ? Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg : 90f;

            // #17 特雷西斯 剑浪 (朝谒 BV1LE421P7jM 04:01-04:09): dark crimson-black radial vortex dome + wide shockwave
            SpawnBillboardParticle(
                up, Vector3.zero, 0f, 0f, 0.42f,
                1.0f, r * 1.45f,
                new Color(0.12f, 0.01f, 0.03f, 0.88f), new Color(0.04f, 0.0f, 0.02f, 0f),
                _softParticleMat, true, false);
            SpawnImpactRing(originWorldPos, new Color(0.92f, 0.12f, 0.18f, 0.98f), r * 1.75f, 0.46f);
            SpawnImpactRing(targetWorldPos, new Color(0.24f, 0.02f, 0.05f, 0.95f), r * 1.40f, 0.40f);
            SpawnStyledQuadFx(
                _spikeBurstMat, up, Quaternion.identity, true,
                0.38f, new Vector3(0.95f, 0.95f, 1f), new Vector3(2.60f, 2.60f, 1f),
                -22f, 18f,
                new Color(0.10f, 0.01f, 0.03f, 0.96f), new Color(0.72f, 0.04f, 0.10f, 0f));
            SpawnStyledQuadFx(
                _boltStreakMat, Vector3.Lerp(up, tgtUp, 0.5f), Quaternion.Euler(52f, yaw - 90f, 0f), false,
                0.34f, new Vector3(3.6f, 0.62f, 1f), new Vector3(4.8f, 0.72f, 1f),
                0f, 0f,
                new Color(0.98f, 0.18f, 0.22f, 1.0f), new Color(0.18f, 0.01f, 0.03f, 0f));
            SpawnStyledQuadFx(
                _boltStreakMat, Vector3.Lerp(up, tgtUp, 0.5f) + Vector3.up * 0.04f, Quaternion.Euler(52f, yaw - 90f, 0f), false,
                0.28f, new Vector3(3.2f, 0.28f, 1f), new Vector3(4.4f, 0.34f, 1f),
                0f, 0f,
                new Color(1.0f, 0.88f, 0.88f, 0.98f), new Color(0.95f, 0.18f, 0.22f, 0f));
            SpawnBillboardParticle(
                up, Vector3.zero, 0f, 0f, 0.24f,
                0.65f, 1.55f,
                new Color(1.0f, 0.92f, 0.90f, 1.0f), new Color(0.92f, 0.10f, 0.14f, 0f),
                _softParticleMat, true, false);
            for (int i = 0; i < 6; i++)
            {
                Vector3 v = new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(0.25f, 1.3f), Random.Range(-1.6f, 1.6f));
                SpawnBillboardParticle(
                    up, v, 0.08f, 1.8f, 0.48f,
                    0.36f, 0.88f,
                    new Color(0.22f, 0.02f, 0.05f, 0.78f), new Color(0.06f, 0.0f, 0.02f, 0f),
                    _smokeMat, true, false);
            }
            for (int i = 0; i < 10; i++)
            {
                bool whiteHot = (i % 3 == 0);
                Vector3 v = new Vector3(Random.Range(-2.6f, 2.6f), Random.Range(0.4f, 2.2f), Random.Range(-2.6f, 2.6f));
                SpawnBillboardParticle(
                    up, v, -3.6f, 1.7f, 0.34f,
                    0.15f, 0.02f,
                    whiteHot ? new Color(1.0f, 0.86f, 0.86f, 1f) : new Color(0.98f, 0.14f, 0.20f, 1f),
                    new Color(0.32f, 0.01f, 0.04f, 0f),
                    _softParticleMat, true, false);
            }
        }

        public void SpawnIzumikSpawnVfx(Vector3 centerWorldPos, float radius)
        {
            EnsureAssets();
            float r = Mathf.Max(2.2f, radius);
            Vector3 up = centerWorldPos + Vector3.up * 0.52f;
            // #36 伊祖米克 (人之光辉 BV1Z14y1f7vR 06:14, 06:24-06:32): cyan-gold equatorial halo + map-wide pulse
            SpawnImpactRing(centerWorldPos, new Color(0.55f, 0.94f, 1.0f, 0.96f), r * 2.8f, 0.62f);
            SpawnImpactRing(centerWorldPos, new Color(1.0f, 0.90f, 0.52f, 0.95f), r * 1.35f, 0.44f);
            SpawnStyledQuadFx(
                _ringMat, centerWorldPos + Vector3.up * 0.50f, Quaternion.Euler(78f, 0f, 0f), false,
                0.50f, new Vector3(1.1f, 1.1f, 1f), new Vector3(r * 1.55f, r * 1.55f, 1f),
                0f, 90f,
                new Color(0.55f, 0.96f, 1.0f, 0.95f), new Color(1.0f, 0.88f, 0.44f, 0f));
            SpawnBillboardParticle(
                up, Vector3.zero, 0f, 0f, 0.34f,
                0.70f, 2.05f,
                new Color(0.92f, 0.99f, 1.0f, 1.0f), new Color(0.32f, 0.86f, 1.0f, 0f),
                _softParticleMat, true, false);
            SpawnStyledQuadFx(
                _spikeBurstMat, up, Quaternion.identity, true,
                0.38f, new Vector3(0.68f, 0.68f, 1f), new Vector3(1.88f, 1.88f, 1f),
                -20f, 24f,
                new Color(0.86f, 0.99f, 1.0f, 0.98f), new Color(0.30f, 0.82f, 1.0f, 0f));
            for (int i = 0; i < 12; i++)
            {
                float ang = (Mathf.PI * 2f * i) / 12f;
                float spd = Random.Range(1.8f, 3.8f);
                bool gold = (i % 3 == 0);
                Vector3 v = new Vector3(Mathf.Cos(ang) * spd, Random.Range(0.45f, 1.8f), Mathf.Sin(ang) * spd);
                SpawnBillboardParticle(
                    up, v, -2.6f, 1.8f, 0.42f,
                    0.15f, 0.02f,
                    gold ? new Color(1.0f, 0.92f, 0.56f, 1f) : new Color(0.62f, 0.96f, 1.0f, 1f),
                    new Color(0.20f, 0.72f, 0.98f, 0f),
                    _softParticleMat, true, false);
            }
        }

        public void SpawnRosmontisProjectionVfx(Vector3 originWorldPos, Vector3 targetWorldPos, float radius)
        {
            EnsureAssets();
            float r = Mathf.Max(1.8f, radius);
            Vector3 up = originWorldPos + Vector3.up * 0.52f;
            Vector3 tgtUp = targetWorldPos + Vector3.up * 1.15f;
            // #61 迷迭香 投射 (VEC-C BV1FTjxzaEKg 02:56, 03:11): ice-blue psionic dome + spinning rings + vertical pillar
            SpawnBillboardParticle(
                up, Vector3.zero, 0f, 0f, 0.50f,
                0.85f, r * 1.50f,
                new Color(0.72f, 0.92f, 1.0f, 0.68f), new Color(0.32f, 0.68f, 0.94f, 0f),
                _softParticleMat, true, false);
            SpawnImpactRing(originWorldPos, new Color(0.72f, 0.94f, 1.0f, 0.95f), r * 1.85f, 0.54f);
            SpawnImpactRing(targetWorldPos, new Color(0.84f, 0.96f, 1.0f, 0.98f), r * 1.40f, 0.46f);
            SpawnStyledQuadFx(
                _slashArcMat, targetWorldPos + Vector3.up * 0.14f, Quaternion.Euler(90f, 0f, 0f), false,
                0.48f, new Vector3(1.1f, 1.1f, 1f), new Vector3(r * 1.65f, r * 1.65f, 1f),
                -40f, 110f,
                new Color(0.74f, 0.94f, 1.0f, 0.92f), new Color(0.38f, 0.72f, 0.95f, 0f));
            // Strictly vertical tactical pillar slam (-90f with faceCamera: true)
            SpawnStyledQuadFx(
                _boltStreakMat, tgtUp, Quaternion.identity, true,
                0.38f, new Vector3(2.8f, 0.64f, 1f), new Vector3(3.1f, 0.52f, 1f),
                -90f, -90f,
                new Color(0.82f, 0.95f, 1.0f, 0.98f), new Color(0.34f, 0.68f, 0.92f, 0f));
            SpawnStyledQuadFx(
                _spikeBurstMat, targetWorldPos + Vector3.up * 0.44f, Quaternion.identity, true,
                0.34f, new Vector3(0.58f, 0.58f, 1f), new Vector3(1.56f, 1.56f, 1f),
                -16f, 20f,
                new Color(0.95f, 0.99f, 1.0f, 1.0f), new Color(0.46f, 0.84f, 1.0f, 0f));
        }

        public void SpawnRosmontisPhase2Vfx(Vector3 centerWorldPos, float radius)
        {
            EnsureAssets();
            float r = Mathf.Max(1.8f, radius);
            Vector3 up = centerWorldPos + Vector3.up * 1.20f;
            Vector3 hitUp = centerWorldPos + Vector3.up * 0.48f;
            // #61 迷迭香 P2 红怒 (VEC-C BV1FTjxzaEKg 03:20): crimson-black vertical pillar + white-cyan & crimson ripples
            SpawnImpactRing(centerWorldPos, new Color(0.98f, 0.16f, 0.24f, 0.98f), r * 1.95f, 0.56f);
            SpawnImpactRing(centerWorldPos, new Color(0.76f, 0.96f, 1.0f, 0.96f), r * 1.45f, 0.44f);
            // Strictly vertical crimson-black pillar shockwave (-90f with faceCamera: true)
            SpawnStyledQuadFx(
                _boltStreakMat, up, Quaternion.identity, true,
                0.42f, new Vector3(3.1f, 0.72f, 1f), new Vector3(3.5f, 0.58f, 1f),
                -90f, -90f,
                new Color(0.96f, 0.12f, 0.20f, 1.0f), new Color(0.16f, 0.02f, 0.04f, 0f));
            SpawnStyledQuadFx(
                _boltStreakMat, up, Quaternion.identity, true,
                0.34f, new Vector3(2.9f, 0.28f, 1f), new Vector3(3.2f, 0.18f, 1f),
                -90f, -90f,
                new Color(1.0f, 0.92f, 0.94f, 0.96f), new Color(0.98f, 0.18f, 0.26f, 0f));
            SpawnStyledQuadFx(
                _spikeBurstMat, hitUp, Quaternion.identity, true,
                0.36f, new Vector3(0.66f, 0.66f, 1f), new Vector3(1.75f, 1.75f, 1f),
                -18f, 22f,
                new Color(1.0f, 0.86f, 0.88f, 1.0f), new Color(0.92f, 0.14f, 0.22f, 0f));
            for (int i = 0; i < 10; i++)
            {
                bool cyan = (i % 2 == 0);
                Vector3 v = new Vector3(Random.Range(-2.2f, 2.2f), Random.Range(0.45f, 2.2f), Random.Range(-2.2f, 2.2f));
                SpawnBillboardParticle(
                    hitUp, v, -3.4f, 1.8f, 0.40f,
                    0.14f, 0.02f,
                    cyan ? new Color(0.64f, 0.96f, 1.0f, 1f) : new Color(0.98f, 0.20f, 0.26f, 1f),
                    new Color(0.24f, 0.04f, 0.08f, 0f),
                    _softParticleMat, true, false);
            }
        }

        public void SpawnDuckBumpVfx(Vector3 centerWorldPos, float radius)
        {
            EnsureAssets();
            Vector3 up = centerWorldPos + Vector3.up * 0.72f;
            // #62 鸭爵: floating golden coin glint + warm sparkle ring + 4 golden sparkles
            SpawnImpactRing(centerWorldPos, new Color(1.0f, 0.86f, 0.30f, 0.95f), Mathf.Max(0.85f, radius), 0.34f);
            SpawnStyledQuadFx(
                _coinMat, up, Quaternion.identity, true,
                0.42f, new Vector3(0.36f, 0.36f, 1f), new Vector3(0.50f, 0.50f, 1f),
                0f, 120f,
                new Color(1.0f, 0.94f, 0.56f, 1.0f), new Color(1.0f, 0.78f, 0.16f, 0f));
            for (int i = 0; i < 4; i++)
            {
                float ang = (Mathf.PI * 2f * i) / 4f + 0.4f;
                Vector3 v = new Vector3(Mathf.Cos(ang) * 0.95f, Random.Range(0.7f, 1.35f), Mathf.Sin(ang) * 0.95f);
                SpawnBillboardParticle(
                    up, v, -2.4f, 1.8f, 0.34f,
                    0.12f, 0.02f,
                    new Color(1.0f, 0.96f, 0.58f, 1f), new Color(0.98f, 0.72f, 0.14f, 0f),
                    _softParticleMat, true, false);
            }
        }

        public void SpawnSuiThunderVfx(Vector3 originWorldPos, Vector3 centerWorldPos, float radius)
        {
            EnsureAssets();

            // Exact 5-tile cross (center + left/right/up/down 1-tile neighbors)
            Vector3[] crossOffsets =
            {
                Vector3.zero,
                new Vector3(-1f, 0f, 0f),
                new Vector3(1f, 0f, 0f),
                new Vector3(0f, 0f, 1f),
                new Vector3(0f, 0f, -1f),
            };

            for (int s = 0; s < crossOffsets.Length; s++)
            {
                Vector3 groundPos = new Vector3(centerWorldPos.x + crossOffsets[s].x, 0f, centerWorldPos.z + crossOffsets[s].z);
                if (groundPos.x < 0.1f || groundPos.x > ArknightsArenaBuilder.ArenaWidth - 0.1f ||
                    groundPos.z < 0.1f || groundPos.z > ArknightsArenaBuilder.ArenaHeight - 0.1f)
                {
                    continue;
                }

                // Crisp golden grid-tile highlight showing exact 5-tile cross AoE
                SpawnStyledQuadFx(
                    _tileFrameMat, new Vector3(groundPos.x, 0.048f, groundPos.z), Quaternion.Euler(90f, 0f, 0f), false,
                    0.78f, new Vector3(0.94f, 0.94f, 1f), new Vector3(0.96f, 0.96f, 1f),
                    0f, 0f,
                    s == 0 ? new Color(1.0f, 0.92f, 0.42f, 0.88f) : new Color(1.0f, 0.80f, 0.24f, 0.72f),
                    new Color(0.95f, 0.64f, 0.12f, 0f));

                float colHeight = s == 0 ? 4.4f : 3.5f;
                float colWidth = s == 0 ? 0.54f : 0.36f;
                Vector3 colCenter = groundPos + Vector3.up * (colHeight * 0.45f);
                // Outer warm-gold sky lightning column
                SpawnStyledQuadFx(
                    _boltStreakMat, colCenter, Quaternion.identity, true,
                    0.34f, new Vector3(colHeight, colWidth, 1f), new Vector3(colHeight * 1.04f, colWidth * 0.32f, 1f),
                    -90f, -90f,
                    new Color(1.0f, 0.84f, 0.32f, 0.98f), new Color(0.95f, 0.46f, 0.12f, 0f));
                // Inner incandescent white lightning core
                SpawnStyledQuadFx(
                    _boltStreakMat, colCenter + Vector3.up * 0.02f, Quaternion.identity, true,
                    0.26f, new Vector3(colHeight * 0.95f, colWidth * 0.45f, 1f), new Vector3(colHeight, colWidth * 0.16f, 1f),
                    -90f, -90f,
                    new Color(1.0f, 0.99f, 0.88f, 1.0f), new Color(1.0f, 0.92f, 0.54f, 0f));

                SpawnBillboardParticle(
                    groundPos + Vector3.up * 0.18f, Vector3.zero, 0f, 0f, 0.22f,
                    0.45f, s == 0 ? 1.15f : 0.82f,
                    new Color(1.0f, 0.99f, 0.85f, 0.95f), new Color(1.0f, 0.72f, 0.20f, 0f),
                    _softParticleMat, true, false);
            }

            // 12 golden-white lightning sparks + dark ink wisps
            for (int i = 0; i < 12; i++)
            {
                float ang = (Mathf.PI * 2f * i) / 12f + Random.Range(-0.15f, 0.15f);
                float spd = Random.Range(2.0f, 4.2f);
                Vector3 vel = new Vector3(Mathf.Cos(ang) * spd, Random.Range(0.7f, 2.2f), Mathf.Sin(ang) * spd);
                SpawnBillboardParticle(
                    centerWorldPos + Vector3.up * 0.28f, vel, -4.0f, 1.6f, Random.Range(0.24f, 0.38f),
                    0.14f, 0.02f,
                    new Color(1.0f, 0.98f, 0.72f, 1f), new Color(1.0f, 0.58f, 0.14f, 0f),
                    _softParticleMat, true, false);
            }
            for (int i = 0; i < 4; i++)
            {
                float ang = Random.Range(0f, Mathf.PI * 2f);
                Vector3 vel = new Vector3(Mathf.Cos(ang) * 1.1f, Random.Range(0.5f, 1.4f), Mathf.Sin(ang) * 1.1f);
                SpawnBillboardParticle(
                    centerWorldPos + Vector3.up * 0.1f, vel, 0.15f, 1.8f, 0.48f,
                    0.35f, 0.82f,
                    new Color(0.16f, 0.14f, 0.18f, 0.65f), new Color(0.08f, 0.08f, 0.10f, 0f),
                    _smokeMat, true, false);
            }
        }

        public void SpawnSuiSkyFallVfx(Vector3 targetWorldPos, float radius)
        {
            EnsureAssets();
            float r = Mathf.Max(1.0f, radius);
            Vector3 fromSky = targetWorldPos + new Vector3(-0.35f, 4.6f, 0.25f);
            Vector3 hitPos = targetWorldPos + Vector3.up * 0.28f;
            SpawnStyledBolt(
                "sui_skyfall_blade", fromSky, hitPos, 24f, 2.15f, 0.38f,
                new Color(0.12f, 0.10f, 0.14f, 0.95f), new Color(1.0f, 0.88f, 0.42f, 1.0f),
                null);
        }

        public void SpawnSuiDragonBreathVfx(Vector3 originWorldPos, Vector3 targetWorldPos, float radius)
        {
            EnsureAssets();
            float r = Mathf.Max(1.8f, radius);
            Vector3 mouthPos = originWorldPos + Vector3.up * 1.15f;
            Vector3 breathCenter = targetWorldPos + Vector3.up * 0.48f;
            if (Camera.main != null) breathCenter -= Camera.main.transform.forward * 0.30f;

            // Blinding golden flare flash at mouth + sweeping 5-row breath corridor
            SpawnBillboardParticle(
                mouthPos, Vector3.zero, 0f, 0f, 0.32f,
                0.75f, 2.35f,
                new Color(1.0f, 0.98f, 0.78f, 1.0f), new Color(1.0f, 0.56f, 0.12f, 0f),
                _softParticleMat, true, false);
            Vector3 sweepDir = (targetWorldPos - originWorldPos);
            sweepDir.y = 0f;
            sweepDir = sweepDir.sqrMagnitude > 0.01f ? sweepDir.normalized : Vector3.right;
            for (int row = -2; row <= 2; row++)
            {
                Vector3 rowOff = new Vector3(0f, 0f, row * 1.0f);
                SpawnBillboardParticle(
                    mouthPos + rowOff * 0.35f, sweepDir * Random.Range(4.8f, 6.4f), 0f, 1.4f, 0.52f,
                    0.70f, 1.35f,
                    new Color(1.0f, 0.94f, 0.52f, 0.92f), new Color(0.95f, 0.30f, 0.06f, 0f),
                    _fireballMat, true, true);
            }

            // Huge golden & crimson starburst + expanding rings
            SpawnImpactRing(targetWorldPos, new Color(1.0f, 0.84f, 0.28f), r * 2.1f, 0.45f);
            SpawnImpactRing(targetWorldPos, new Color(1.0f, 0.40f, 0.12f), r * 1.45f, 0.32f);
            SpawnStyledQuadFx(
                _spikeBurstMat, breathCenter, Quaternion.identity, true,
                0.38f, new Vector3(r * 0.7f, r * 0.7f, 1f), new Vector3(r * 1.85f, r * 1.85f, 1f),
                -18f, 24f,
                new Color(1.0f, 0.88f, 0.38f, 0.98f), new Color(0.96f, 0.28f, 0.06f, 0f));

            // 16 ember sparks
            for (int i = 0; i < 16; i++)
            {
                float ang = (Mathf.PI * 2f * i) / 16f;
                float spd = Random.Range(2.4f, 5.2f);
                Vector3 vel = new Vector3(Mathf.Cos(ang) * spd, Random.Range(0.8f, 2.6f), Mathf.Sin(ang) * spd);
                SpawnBillboardParticle(
                    breathCenter, vel, -4.2f, 1.6f, Random.Range(0.30f, 0.50f),
                    0.16f, 0.02f,
                    new Color(1.0f, 0.98f, 0.66f, 1f), new Color(1.0f, 0.36f, 0.06f, 0f),
                    _softParticleMat, true, false);
            }
        }

        private void SpawnStyledQuadFx(
            Material mat, Vector3 pos, Quaternion baseRot, bool faceCamera,
            float duration, Vector3 startScale, Vector3 endScale,
            float spinStartDeg, float spinEndDeg, Color startCol, Color endCol)
        {
            EnsureAssets();
            var go = new GameObject("StyledSlashVFX");
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            go.transform.rotation = baseRot * Quaternion.Euler(0f, 0f, spinStartDeg);
            go.transform.localScale = startScale;
            go.AddComponent<MeshFilter>().sharedMesh = _quadMesh;
            var rend = go.AddComponent<MeshRenderer>();
            rend.sharedMaterial = mat;
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor(BaseColorId, startCol);
            mpb.SetColor(ColorId, startCol);
            rend.SetPropertyBlock(mpb);

            _styledSlashes.Add(new StyledSlashFx
            {
                Tr = go.transform,
                Rend = rend,
                Mpb = mpb,
                Age = 0f,
                Duration = Mathf.Max(0.06f, duration),
                StartScale = startScale,
                EndScale = endScale,
                BaseRotation = baseRot,
                SpinStartDeg = spinStartDeg,
                SpinEndDeg = spinEndDeg,
                StartColor = startCol,
                EndColor = endCol,
                FaceCamera = faceCamera,
            });
        }

        private void SpawnStyledBolt(
            string styleKey, Vector3 fromPos, Vector3 toPos, float speed,
            float length, float width, Color outerCol, Color coreCol, System.Action onHit)
        {
            EnsureAssets();
            Vector3 dir = toPos - fromPos;
            float dist = Mathf.Max(0.35f, dir.magnitude);
            Vector3 norm = dir.sqrMagnitude > 0.0001f ? dir / dist : Vector3.right;
            float yaw = Mathf.Atan2(norm.x, norm.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Asin(Mathf.Clamp(norm.y, -0.98f, 0.98f)) * Mathf.Rad2Deg;

            var root = new GameObject($"StyledBolt_{styleKey}");
            root.transform.SetParent(transform, false);
            root.transform.position = fromPos;
            bool nearVertical = Mathf.Abs(norm.y) > 0.80f;
            if (nearVertical && Camera.main != null)
            {
                float rollDeg = norm.y < 0f ? -90f : 90f;
                root.transform.rotation = Camera.main.transform.rotation * Quaternion.Euler(0f, 0f, rollDeg);
            }
            else
            {
                // Align local +X (bolt length axis in texture) with norm
                root.transform.rotation = Quaternion.Euler(0f, yaw - 90f, -pitch);
            }

            // Parallel layered Outer + Core quads so inner core is always visible above outer ribbon from tactical camera
            Quaternion planeRot = (nearVertical && Camera.main != null) ? Quaternion.identity : Quaternion.Euler(55f, 0f, 0f);
            var outerGo = new GameObject("OuterStreak");
            outerGo.transform.SetParent(root.transform, false);
            outerGo.transform.localRotation = planeRot;
            outerGo.transform.localScale = new Vector3(length, width, 1f);
            outerGo.AddComponent<MeshFilter>().sharedMesh = _quadMesh;
            var outerRend = outerGo.AddComponent<MeshRenderer>();
            outerRend.sharedMaterial = _boltStreakMat;
            var outerMpb = new MaterialPropertyBlock();
            outerMpb.SetColor(BaseColorId, outerCol);
            outerMpb.SetColor(ColorId, outerCol);
            outerRend.SetPropertyBlock(outerMpb);

            var coreGo = new GameObject("CoreStreak");
            coreGo.transform.SetParent(root.transform, false);
            coreGo.transform.localPosition = (nearVertical && Camera.main != null) ? new Vector3(0f, 0f, -0.025f) : new Vector3(0f, 0.025f, -0.025f);
            coreGo.transform.localRotation = planeRot;
            coreGo.transform.localScale = new Vector3(length * 0.88f, width * 0.50f, 1f);
            coreGo.AddComponent<MeshFilter>().sharedMesh = _quadMesh;
            var coreRend = coreGo.AddComponent<MeshRenderer>();
            coreRend.sharedMaterial = _boltStreakMat;
            coreRend.sortingOrder = 2;
            var coreMpb = new MaterialPropertyBlock();
            coreMpb.SetColor(BaseColorId, coreCol);
            coreMpb.SetColor(ColorId, coreCol);
            coreRend.SetPropertyBlock(coreMpb);

            _styledBolts.Add(new StyledBoltFx
            {
                Root = root.transform,
                OuterRend = outerRend,
                CoreRend = coreRend,
                OuterMpb = outerMpb,
                CoreMpb = coreMpb,
                StartPos = fromPos,
                TargetPos = toPos,
                Progress = 0f,
                Speed = speed / dist,
                OuterColor = outerCol,
                CoreColor = coreCol,
                StyleKey = styleKey,
                TrailTimer = 0f,
                OnHit = onHit,
            });
        }

        private void SpawnThinArrowBolt(
            string styleKey, Vector3 fromPos, Vector3 toPos, float speed,
            Color arrowCol, Color trailGrayCol, System.Action onHit)
        {
            EnsureAssets();
            Vector3 dir = toPos - fromPos;
            float dist = Mathf.Max(0.35f, dir.magnitude);
            Vector3 norm = dir.sqrMagnitude > 0.0001f ? dir / dist : Vector3.right;
            float yaw = Mathf.Atan2(norm.x, norm.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Asin(Mathf.Clamp(norm.y, -0.98f, 0.98f)) * Mathf.Rad2Deg;

            var root = new GameObject($"ThinArrow_{styleKey}");
            root.transform.SetParent(transform, false);
            root.transform.position = fromPos;
            root.transform.rotation = Quaternion.Euler(0f, yaw - 90f, -pitch);

            const float arrowLen = 0.78f;
            const float arrowWid = 0.105f;
            const float maxTrailLen = 1.65f;

            var trailGo = new GameObject("ThinGrayTrail");
            trailGo.transform.SetParent(root.transform, false);
            trailGo.transform.localPosition = new Vector3(-arrowLen * 0.35f, -0.005f, 0f);
            trailGo.transform.localRotation = Quaternion.Euler(55f, 0f, 0f);
            trailGo.transform.localScale = new Vector3(0.02f, 0.042f, 1f);
            trailGo.AddComponent<MeshFilter>().sharedMesh = _quadMesh;
            var trailRend = trailGo.AddComponent<MeshRenderer>();
            trailRend.sharedMaterial = _thinTrailMat;
            var trailMpb = new MaterialPropertyBlock();
            trailMpb.SetColor(BaseColorId, trailGrayCol);
            trailMpb.SetColor(ColorId, trailGrayCol);
            trailRend.SetPropertyBlock(trailMpb);

            var arrowGo = new GameObject("ArrowBody");
            arrowGo.transform.SetParent(root.transform, false);
            arrowGo.transform.localRotation = Quaternion.Euler(55f, 0f, 0f);
            arrowGo.transform.localScale = new Vector3(arrowLen, arrowWid, 1f);
            arrowGo.AddComponent<MeshFilter>().sharedMesh = _quadMesh;
            var arrowRend = arrowGo.AddComponent<MeshRenderer>();
            arrowRend.sharedMaterial = _thinArrowMat;
            arrowRend.sortingOrder = 2;
            var arrowMpb = new MaterialPropertyBlock();
            arrowMpb.SetColor(BaseColorId, arrowCol);
            arrowMpb.SetColor(ColorId, arrowCol);
            arrowRend.SetPropertyBlock(arrowMpb);

            _styledBolts.Add(new StyledBoltFx
            {
                Root = root.transform,
                OuterRend = trailRend,
                CoreRend = arrowRend,
                OuterMpb = trailMpb,
                CoreMpb = arrowMpb,
                StartPos = fromPos,
                TargetPos = toPos,
                Progress = 0f,
                Speed = speed / dist,
                OuterColor = trailGrayCol,
                CoreColor = arrowCol,
                StyleKey = styleKey,
                TrailTimer = 0f,
                IsThinArrow = true,
                TrailQuad = trailGo.transform,
                ArrowLength = arrowLen,
                MaxTrailLength = maxTrailLen,
                TotalDistance = dist,
                OnHit = onHit,
            });
        }

        private void SpawnCoinBolt(
            string styleKey, Vector3 fromPos, Vector3 toPos, float speed, System.Action onHit)
        {
            EnsureAssets();
            Vector3 dir = toPos - fromPos;
            float dist = Mathf.Max(0.35f, dir.magnitude);

            var root = new GameObject($"CoinBolt_{styleKey}");
            root.transform.SetParent(transform, false);
            root.transform.position = fromPos;
            if (Camera.main != null) root.transform.rotation = Camera.main.transform.rotation;

            var glowGo = new GameObject("CoinGlow");
            glowGo.transform.SetParent(root.transform, false);
            glowGo.transform.localScale = new Vector3(0.78f, 0.78f, 1f);
            glowGo.AddComponent<MeshFilter>().sharedMesh = _quadMesh;
            var glowRend = glowGo.AddComponent<MeshRenderer>();
            glowRend.sharedMaterial = _softParticleMat;
            Color glowCol = new Color(1.0f, 0.74f, 0.16f, 0.85f);
            var glowMpb = new MaterialPropertyBlock();
            glowMpb.SetColor(BaseColorId, glowCol);
            glowMpb.SetColor(ColorId, glowCol);
            glowRend.SetPropertyBlock(glowMpb);

            var coinGo = new GameObject("CoinBody");
            coinGo.transform.SetParent(root.transform, false);
            coinGo.transform.localPosition = new Vector3(0f, 0f, -0.02f);
            coinGo.transform.localScale = new Vector3(0.54f, 0.54f, 1f);
            coinGo.AddComponent<MeshFilter>().sharedMesh = _quadMesh;
            var coinRend = coinGo.AddComponent<MeshRenderer>();
            coinRend.sharedMaterial = _coinMat;
            coinRend.sortingOrder = 2;
            Color coinCol = new Color(1.0f, 0.86f, 0.32f, 1.0f);
            var coinMpb = new MaterialPropertyBlock();
            coinMpb.SetColor(BaseColorId, coinCol);
            coinMpb.SetColor(ColorId, coinCol);
            coinRend.SetPropertyBlock(coinMpb);

            _styledBolts.Add(new StyledBoltFx
            {
                Root = root.transform,
                OuterRend = glowRend,
                CoreRend = coinRend,
                OuterMpb = glowMpb,
                CoreMpb = coinMpb,
                StartPos = fromPos,
                TargetPos = toPos,
                Progress = 0f,
                Speed = speed / dist,
                OuterColor = glowCol,
                CoreColor = coinCol,
                StyleKey = styleKey,
                TrailTimer = 0f,
                IsCoin = true,
                TotalDistance = dist,
                OnHit = onHit,
            });
        }

        private void SpawnOrbBolt(
            string styleKey, Vector3 fromPos, Vector3 toPos, float speed, float orbScale, Color rimColor, System.Action onHit)
        {
            EnsureAssets();
            Vector3 dir = toPos - fromPos;
            float dist = Mathf.Max(0.35f, dir.magnitude);

            var root = new GameObject($"OrbBolt_{styleKey}");
            root.transform.SetParent(transform, false);
            root.transform.position = fromPos;
            if (Camera.main != null) root.transform.rotation = Camera.main.transform.rotation;

            var glowGo = new GameObject("OrbGlow");
            glowGo.transform.SetParent(root.transform, false);
            glowGo.transform.localScale = new Vector3(orbScale * 1.45f, orbScale * 1.45f, 1f);
            glowGo.AddComponent<MeshFilter>().sharedMesh = _quadMesh;
            var glowRend = glowGo.AddComponent<MeshRenderer>();
            glowRend.sharedMaterial = _softParticleMat;
            Color glowCol = rimColor;
            glowCol.a = 0.65f;
            var glowMpb = new MaterialPropertyBlock();
            glowMpb.SetColor(BaseColorId, glowCol);
            glowMpb.SetColor(ColorId, glowCol);
            glowRend.SetPropertyBlock(glowMpb);

            var orbGo = new GameObject("OrbCore");
            orbGo.transform.SetParent(root.transform, false);
            orbGo.transform.localPosition = new Vector3(0f, 0f, -0.02f);
            orbGo.transform.localScale = new Vector3(orbScale, orbScale, 1f);
            orbGo.AddComponent<MeshFilter>().sharedMesh = _quadMesh;
            var orbRend = orbGo.AddComponent<MeshRenderer>();
            orbRend.sharedMaterial = _darkOrbMat;
            orbRend.sortingOrder = 2;
            var orbMpb = new MaterialPropertyBlock();
            orbMpb.SetColor(BaseColorId, rimColor);
            orbMpb.SetColor(ColorId, rimColor);
            orbRend.SetPropertyBlock(orbMpb);

            _styledBolts.Add(new StyledBoltFx
            {
                Root = root.transform,
                OuterRend = glowRend,
                CoreRend = orbRend,
                OuterMpb = glowMpb,
                CoreMpb = orbMpb,
                StartPos = fromPos,
                TargetPos = toPos,
                Progress = 0f,
                Speed = speed / dist,
                OuterColor = glowCol,
                CoreColor = rimColor,
                StyleKey = styleKey,
                TrailTimer = 0f,
                IsDarkOrb = true,
                TotalDistance = dist,
                OnHit = onHit,
            });
        }

        public void SpawnVacuoleOrb(Vector3 fromPos, Vector3 toPos, System.Action onHit)
        {
            EnsureAssets();
            Vector3 dir = toPos - fromPos;
            float dist = Mathf.Max(0.35f, dir.magnitude);

            var root = new GameObject("VacuoleOrb");
            root.transform.SetParent(transform, false);
            root.transform.position = fromPos;
            if (Camera.main != null) root.transform.rotation = Camera.main.transform.rotation;

            var glowGo = new GameObject("VacuoleGlow");
            glowGo.transform.SetParent(root.transform, false);
            glowGo.transform.localScale = new Vector3(0.80f, 0.80f, 1f);
            glowGo.AddComponent<MeshFilter>().sharedMesh = _quadMesh;
            var glowRend = glowGo.AddComponent<MeshRenderer>();
            glowRend.sharedMaterial = _softParticleMat;
            Color glowCol = new Color(0.28f, 0.94f, 0.66f, 0.72f);
            var glowMpb = new MaterialPropertyBlock();
            glowMpb.SetColor(BaseColorId, glowCol);
            glowMpb.SetColor(ColorId, glowCol);
            glowRend.SetPropertyBlock(glowMpb);

            var orbGo = new GameObject("VacuoleBody");
            orbGo.transform.SetParent(root.transform, false);
            orbGo.transform.localPosition = new Vector3(0f, 0f, -0.02f);
            orbGo.transform.localScale = new Vector3(0.54f, 0.54f, 1f);
            orbGo.AddComponent<MeshFilter>().sharedMesh = _quadMesh;
            var orbRend = orbGo.AddComponent<MeshRenderer>();
            orbRend.sharedMaterial = _vacuoleMat;
            orbRend.sortingOrder = 2;
            Color coreCol = new Color(0.36f, 0.98f, 0.68f, 1.0f);
            var orbMpb = new MaterialPropertyBlock();
            orbMpb.SetColor(BaseColorId, coreCol);
            orbMpb.SetColor(ColorId, coreCol);
            orbRend.SetPropertyBlock(orbMpb);

            _styledBolts.Add(new StyledBoltFx
            {
                Root = root.transform,
                OuterRend = glowRend,
                CoreRend = orbRend,
                OuterMpb = glowMpb,
                CoreMpb = orbMpb,
                StartPos = fromPos,
                TargetPos = toPos,
                Progress = 0f,
                Speed = 13.5f / dist,
                OuterColor = glowCol,
                CoreColor = coreCol,
                StyleKey = "vacuole_orb",
                TrailTimer = 0f,
                IsVacuole = true,
                TotalDistance = dist,
                OnHit = onHit,
            });
        }

        private void SpawnSolarOrbBolt(
            string styleKey, Vector3 fromPos, Vector3 toPos, float speed, float orbScale,
            Color outerCol, Color coreCol, System.Action onHit)
        {
            EnsureAssets();
            Vector3 dir = toPos - fromPos;
            float dist = Mathf.Max(0.35f, dir.magnitude);

            var root = new GameObject($"SolarOrb_{styleKey}");
            root.transform.SetParent(transform, false);
            root.transform.position = fromPos;
            if (Camera.main != null) root.transform.rotation = Camera.main.transform.rotation;

            var outerGo = new GameObject("SolarHalo");
            outerGo.transform.SetParent(root.transform, false);
            outerGo.transform.localScale = new Vector3(orbScale * 1.55f, orbScale * 1.55f, 1f);
            outerGo.AddComponent<MeshFilter>().sharedMesh = _quadMesh;
            var outerRend = outerGo.AddComponent<MeshRenderer>();
            outerRend.sharedMaterial = _softParticleMat;
            var outerMpb = new MaterialPropertyBlock();
            outerMpb.SetColor(BaseColorId, outerCol);
            outerMpb.SetColor(ColorId, outerCol);
            outerRend.SetPropertyBlock(outerMpb);

            var coreGo = new GameObject("SolarCore");
            coreGo.transform.SetParent(root.transform, false);
            coreGo.transform.localPosition = new Vector3(0f, 0f, -0.02f);
            coreGo.transform.localScale = new Vector3(orbScale * 0.78f, orbScale * 0.78f, 1f);
            coreGo.AddComponent<MeshFilter>().sharedMesh = _quadMesh;
            var coreRend = coreGo.AddComponent<MeshRenderer>();
            coreRend.sharedMaterial = _softParticleMat;
            coreRend.sortingOrder = 2;
            var coreMpb = new MaterialPropertyBlock();
            coreMpb.SetColor(BaseColorId, coreCol);
            coreMpb.SetColor(ColorId, coreCol);
            coreRend.SetPropertyBlock(coreMpb);

            _styledBolts.Add(new StyledBoltFx
            {
                Root = root.transform,
                OuterRend = outerRend,
                CoreRend = coreRend,
                OuterMpb = outerMpb,
                CoreMpb = coreMpb,
                StartPos = fromPos,
                TargetPos = toPos,
                Progress = 0f,
                Speed = speed / dist,
                OuterColor = outerCol,
                CoreColor = coreCol,
                StyleKey = styleKey,
                TrailTimer = 0f,
                IsSolarOrb = true,
                TotalDistance = dist,
                OnHit = onHit,
            });
        }

        private void SpawnStyledBoltImpact(StyledBoltFx b)
        {
            Vector3 dir = b.TargetPos - b.StartPos;
            Vector3 norm = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector3.right;
            float yaw = Mathf.Atan2(norm.x, norm.z) * Mathf.Rad2Deg;

            if (b.StyleKey == "sarkaz_sniper")
            {
                // #12 萨卡兹雇佣狙击手: crisp small impact spark on hit
                SpawnImpactRing(b.TargetPos, new Color(0.84f, 0.84f, 0.88f), 0.42f, 0.14f);
                for (int i = 0; i < 3; i++)
                {
                    Vector3 v = (-norm * Random.Range(0.5f, 1.4f)) + new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(0.2f, 1.0f), Random.Range(-0.8f, 0.8f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, -3.5f, 2.0f, 0.16f,
                        0.07f, 0.015f,
                        new Color(0.95f, 0.90f, 0.82f, 0.9f), new Color(0.65f, 0.65f, 0.68f, 0f),
                        _softParticleMat, true, false);
                }
            }
            else if (b.StyleKey == "ursus_bolt")
            {
                // #53 乌萨斯突袭弩手: clean crisp arrow hit spark
                SpawnImpactRing(b.TargetPos, new Color(0.88f, 0.88f, 0.82f), 0.40f, 0.14f);
                for (int i = 0; i < 3; i++)
                {
                    Vector3 v = (-norm * Random.Range(0.5f, 1.3f)) + new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(0.2f, 0.9f), Random.Range(-0.8f, 0.8f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, -3.2f, 2.0f, 0.16f,
                        0.07f, 0.015f,
                        new Color(0.96f, 0.94f, 0.86f, 0.9f), new Color(0.66f, 0.68f, 0.72f, 0f),
                        _softParticleMat, true, false);
                }
            }
            else if (b.StyleKey == "visitor_snipe")
            {
                // #45 访问团强攻手: clean crisp arrow puncture spark
                SpawnImpactRing(b.TargetPos, new Color(0.86f, 0.90f, 0.94f), 0.42f, 0.14f);
                for (int i = 0; i < 3; i++)
                {
                    Vector3 v = (-norm * Random.Range(0.5f, 1.4f)) + new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(0.15f, 0.9f), Random.Range(-0.8f, 0.8f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, -2.8f, 2.0f, 0.16f,
                        0.07f, 0.015f,
                        new Color(0.94f, 0.96f, 1.0f, 0.9f), new Color(0.66f, 0.68f, 0.72f, 0f),
                        _softParticleMat, true, false);
                }
            }
            else if (b.StyleKey == "seaborn_impaler")
            {
                // #28 富营养的穿刺者: electric-cyan through-piercing streak + crimson/cyan spike splash
                SpawnImpactRing(b.TargetPos, new Color(0.28f, 0.92f, 1.0f), 0.92f, 0.24f);
                SpawnImpactRing(b.TargetPos, new Color(0.94f, 0.18f, 0.26f), 0.65f, 0.18f);
                // Through-pierce lance flash extending past target
                SpawnStyledQuadFx(
                    _boltStreakMat, b.TargetPos + norm * 0.42f, Quaternion.Euler(48f, yaw - 90f, 0f), false,
                    0.18f, new Vector3(1.55f, 0.24f, 1f), new Vector3(2.25f, 0.05f, 1f),
                    0f, 0f,
                    new Color(0.42f, 0.96f, 1.0f, 1.0f), new Color(0.18f, 0.72f, 1.0f, 0f));
                // Crimson-coral splash burst at impact point
                SpawnStyledQuadFx(
                    _spikeBurstMat, b.TargetPos, Quaternion.identity, true,
                    0.22f, new Vector3(0.42f, 0.42f, 1f), new Vector3(1.12f, 1.12f, 1f),
                    -20f, 15f,
                    new Color(0.98f, 0.22f, 0.30f, 0.95f), new Color(0.24f, 0.86f, 1.0f, 0f));
                for (int i = 0; i < 8; i++)
                {
                    bool isCyan = (i % 2 == 0);
                    Vector3 v = (norm * Random.Range(1.0f, 2.6f)) + new Vector3(Random.Range(-1.4f, 1.4f), Random.Range(0.2f, 1.5f), Random.Range(-1.4f, 1.4f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, -3.2f, 1.8f, 0.26f,
                        0.12f, 0.02f,
                        isCyan ? new Color(0.35f, 0.96f, 1.0f, 1f) : new Color(0.98f, 0.26f, 0.32f, 1f),
                        isCyan ? new Color(0.10f, 0.65f, 0.95f, 0f) : new Color(0.75f, 0.08f, 0.14f, 0f),
                        _softParticleMat, true, false);
                }
            }
            else if (b.StyleKey == "sui_lance")
            {
                // #26 岁相 (iwex8.mp4): molten-gold & crimson calligraphic cross-flare impact
                SpawnImpactRing(b.TargetPos, new Color(1.0f, 0.82f, 0.28f), 1.25f, 0.26f);
                SpawnImpactRing(b.TargetPos, new Color(1.0f, 0.38f, 0.14f), 0.88f, 0.20f);
                SpawnStyledQuadFx(
                    _spikeBurstMat, b.TargetPos, Quaternion.identity, true,
                    0.24f, new Vector3(0.55f, 0.55f, 1f), new Vector3(1.38f, 1.38f, 1f),
                    -14f, 16f,
                    new Color(1.0f, 0.94f, 0.58f, 1.0f), new Color(0.96f, 0.32f, 0.08f, 0f));
                for (int i = 0; i < 8; i++)
                {
                    Vector3 v = (-norm * Random.Range(0.7f, 2.2f)) + new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(0.3f, 1.8f), Random.Range(-1.6f, 1.6f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, -3.5f, 1.8f, 0.28f,
                        0.14f, 0.02f,
                        new Color(1.0f, 0.96f, 0.62f, 1f), new Color(0.98f, 0.38f, 0.08f, 0f),
                        _softParticleMat, true, false);
                }
            }
            else if (b.StyleKey == "sui_skyfall_blade")
            {
                // #26 岁相 天坠: golden-ink starburst + ink wisps on impact
                SpawnImpactRing(b.TargetPos, new Color(1.0f, 0.84f, 0.30f), 1.55f, 0.30f);
                SpawnStyledQuadFx(
                    _spikeBurstMat, b.TargetPos + Vector3.up * 0.20f, Quaternion.identity, true,
                    0.28f, new Vector3(0.60f, 0.60f, 1f), new Vector3(1.55f, 1.55f, 1f),
                    -12f, 20f,
                    new Color(1.0f, 0.90f, 0.42f, 0.98f), new Color(0.20f, 0.14f, 0.10f, 0f));
                for (int i = 0; i < 4; i++)
                {
                    Vector3 v = new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(0.4f, 1.3f), Random.Range(-1.2f, 1.2f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, 0.1f, 2.0f, 0.38f,
                        0.32f, 0.72f,
                        new Color(0.16f, 0.14f, 0.16f, 0.72f), new Color(0.08f, 0.08f, 0.10f, 0f),
                        _smokeMat, true, false);
                }
                for (int i = 0; i < 6; i++)
                {
                    Vector3 v = new Vector3(Random.Range(-1.8f, 1.8f), Random.Range(0.4f, 1.9f), Random.Range(-1.8f, 1.8f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, -3.5f, 1.8f, 0.26f,
                        0.13f, 0.02f,
                        new Color(1.0f, 0.95f, 0.56f, 1f), new Color(0.95f, 0.48f, 0.10f, 0f),
                        _softParticleMat, true, false);
                }
            }
            else if (b.StyleKey == "reunion_crossbow")
            {
                // #2 整合弩兵 (3-1 BV1qB4y1Y73E): crisp small warm orange-red / dark-crimson impact spark
                SpawnImpactRing(b.TargetPos, new Color(0.96f, 0.42f, 0.18f), 0.42f, 0.15f);
                for (int i = 0; i < 4; i++)
                {
                    bool crimson = (i % 2 == 1);
                    Vector3 v = (-norm * Random.Range(0.5f, 1.4f)) + new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(0.2f, 1.0f), Random.Range(-0.8f, 0.8f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, -3.2f, 2.0f, 0.17f,
                        0.08f, 0.015f,
                        crimson ? new Color(0.88f, 0.20f, 0.18f, 0.95f) : new Color(1.0f, 0.62f, 0.28f, 0.95f),
                        new Color(0.58f, 0.14f, 0.12f, 0f),
                        _softParticleMat, true, false);
                }
            }
            else if (b.StyleKey == "yeti_frost")
            {
                // #4 雪怪小队术师 (6-9 BV1bp4y1H7Gy): bright white-cyan frost flash + soft frost mist
                SpawnImpactRing(b.TargetPos, new Color(0.46f, 0.90f, 1.0f), 0.84f, 0.22f);
                SpawnStyledQuadFx(
                    _spikeBurstMat, b.TargetPos, Quaternion.identity, true,
                    0.22f, new Vector3(0.42f, 0.42f, 1f), new Vector3(0.96f, 0.96f, 1f),
                    -16f, 18f,
                    new Color(0.95f, 0.99f, 1.0f, 1.0f), new Color(0.28f, 0.82f, 1.0f, 0f));
                for (int i = 0; i < 2; i++)
                {
                    Vector3 v = new Vector3(Random.Range(-0.7f, 0.7f), Random.Range(0.2f, 0.75f), Random.Range(-0.7f, 0.7f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, 0.1f, 2.0f, 0.34f,
                        0.28f, 0.60f,
                        new Color(0.82f, 0.96f, 1.0f, 0.62f), new Color(0.46f, 0.84f, 1.0f, 0f),
                        _smokeMat, true, false);
                }
                for (int i = 0; i < 5; i++)
                {
                    Vector3 v = (-norm * Random.Range(0.5f, 1.5f)) + new Vector3(Random.Range(-1.1f, 1.1f), Random.Range(0.2f, 1.2f), Random.Range(-1.1f, 1.1f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, -2.8f, 1.9f, 0.24f,
                        0.12f, 0.02f,
                        new Color(0.94f, 0.99f, 1.0f, 1f), new Color(0.28f, 0.80f, 1.0f, 0f),
                        _softParticleMat, true, false);
                }
            }
            else if (b.StyleKey == "feishi_arts")
            {
                // #19 废食 (OR-S-1 BV1qKPyeHEYq): pale white-cyan starburst + brief crimson-pink & cyan rings
                SpawnImpactRing(b.TargetPos, new Color(0.96f, 0.42f, 0.56f), 0.72f, 0.20f);
                SpawnImpactRing(b.TargetPos, new Color(0.86f, 0.97f, 1.0f), 0.48f, 0.16f);
                SpawnStyledQuadFx(
                    _spikeBurstMat, b.TargetPos, Quaternion.identity, true,
                    0.22f, new Vector3(0.40f, 0.40f, 1f), new Vector3(0.98f, 0.98f, 1f),
                    -14f, 20f,
                    new Color(0.98f, 0.99f, 1.0f, 1.0f), new Color(0.68f, 0.90f, 0.98f, 0f));
                for (int i = 0; i < 5; i++)
                {
                    bool pink = (i % 2 == 1);
                    Vector3 v = (-norm * Random.Range(0.5f, 1.5f)) + new Vector3(Random.Range(-1.1f, 1.1f), Random.Range(0.2f, 1.2f), Random.Range(-1.1f, 1.1f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, -3.0f, 1.9f, 0.23f,
                        0.11f, 0.02f,
                        pink ? new Color(0.98f, 0.52f, 0.64f, 0.96f) : new Color(0.90f, 0.98f, 1.0f, 1f),
                        pink ? new Color(0.75f, 0.22f, 0.36f, 0f) : new Color(0.58f, 0.84f, 0.96f, 0f),
                        _softParticleMat, true, false);
                }
            }
            else if (b.StyleKey == "zhaocai_coin")
            {
                // #22 招财 (OR-S-2 BV1BPPyeXEEU/?p=3 02:55, 03:03): heavy white-gold/orange coin impact + dark ink smoke
                SpawnImpactRing(b.TargetPos, new Color(1.0f, 0.78f, 0.22f), 1.28f, 0.28f);
                SpawnImpactRing(b.TargetPos, new Color(1.0f, 0.44f, 0.14f), 0.85f, 0.20f);
                SpawnStyledQuadFx(
                    _spikeBurstMat, b.TargetPos, Quaternion.identity, true,
                    0.26f, new Vector3(0.55f, 0.55f, 1f), new Vector3(1.45f, 1.45f, 1f),
                    -18f, 22f,
                    new Color(1.0f, 0.96f, 0.62f, 1.0f), new Color(0.98f, 0.42f, 0.08f, 0f));
                for (int i = 0; i < 3; i++)
                {
                    Vector3 v = new Vector3(Random.Range(-1.0f, 1.0f), Random.Range(0.35f, 1.1f), Random.Range(-1.0f, 1.0f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, 0.12f, 2.0f, 0.38f,
                        0.32f, 0.72f,
                        new Color(0.16f, 0.14f, 0.15f, 0.68f), new Color(0.08f, 0.07f, 0.08f, 0f),
                        _smokeMat, true, false);
                }
                for (int i = 0; i < 8; i++)
                {
                    bool hotOrange = (i % 2 == 1);
                    Vector3 v = (-norm * Random.Range(0.6f, 2.0f)) + new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(0.3f, 1.8f), Random.Range(-1.5f, 1.5f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, -3.5f, 1.8f, 0.28f,
                        0.14f, 0.02f,
                        hotOrange ? new Color(1.0f, 0.56f, 0.16f, 1f) : new Color(1.0f, 0.94f, 0.48f, 1f),
                        new Color(0.92f, 0.30f, 0.06f, 0f),
                        _softParticleMat, true, false);
                }
            }
            else if (b.StyleKey == "zhaocai_bite")
            {
                // #22 招财 non-coin strike: crimson-red & warm gold jaw-lunge burst
                SpawnImpactRing(b.TargetPos, new Color(0.94f, 0.20f, 0.18f), 0.96f, 0.22f);
                SpawnImpactRing(b.TargetPos, new Color(1.0f, 0.80f, 0.28f), 0.66f, 0.18f);
                SpawnStyledQuadFx(
                    _clawCrossMat, b.TargetPos, Quaternion.identity, true,
                    0.22f, new Vector3(0.88f, 0.88f, 1f), new Vector3(1.32f, 1.32f, 1f),
                    -16f, 14f,
                    new Color(1.0f, 0.32f, 0.22f, 1.0f), new Color(1.0f, 0.78f, 0.22f, 0f));
                for (int i = 0; i < 6; i++)
                {
                    bool gold = (i % 2 == 0);
                    Vector3 v = new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(0.25f, 1.4f), Random.Range(-1.5f, 1.5f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, -3.4f, 1.9f, 0.24f,
                        0.12f, 0.02f,
                        gold ? new Color(1.0f, 0.88f, 0.34f, 1f) : new Color(0.96f, 0.24f, 0.20f, 1f),
                        new Color(0.75f, 0.12f, 0.08f, 0f),
                        _softParticleMat, true, false);
                }
            }
            else if (b.StyleKey == "ursus_vanguard")
            {
                // #54 帝国前锋精锐 (WD-8 01:53): warm orange-red / white-gold spear thrust spark
                SpawnImpactRing(b.TargetPos, new Color(1.0f, 0.48f, 0.16f), 0.78f, 0.18f);
                SpawnStyledQuadFx(
                    _spikeBurstMat, b.TargetPos, Quaternion.identity, true,
                    0.18f, new Vector3(0.42f, 0.42f, 1f), new Vector3(0.92f, 0.92f, 1f),
                    -10f, 14f,
                    new Color(1.0f, 0.92f, 0.56f, 1.0f), new Color(0.98f, 0.30f, 0.10f, 0f));
                for (int i = 0; i < 5; i++)
                {
                    Vector3 v = (-norm * Random.Range(0.5f, 1.5f)) + new Vector3(Random.Range(-1.0f, 1.0f), Random.Range(0.2f, 1.1f), Random.Range(-1.0f, 1.0f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, -3.2f, 2.0f, 0.20f,
                        0.10f, 0.02f,
                        new Color(1.0f, 0.86f, 0.42f, 1f), new Color(0.94f, 0.24f, 0.08f, 0f),
                        _softParticleMat, true, false);
                }
            }
            else if (b.StyleKey == "ursus_caster")
            {
                // #55 乌萨斯着铠术师 (WD-8 02:22-02:24): dark violet-purple / black impact puff
                SpawnImpactRing(b.TargetPos, new Color(0.62f, 0.22f, 0.98f), 0.78f, 0.22f);
                for (int i = 0; i < 2; i++)
                {
                    Vector3 v = new Vector3(Random.Range(-0.7f, 0.7f), Random.Range(0.25f, 0.85f), Random.Range(-0.7f, 0.7f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, 0.08f, 2.0f, 0.36f,
                        0.30f, 0.68f,
                        new Color(0.18f, 0.08f, 0.28f, 0.76f), new Color(0.06f, 0.03f, 0.10f, 0f),
                        _smokeMat, true, false);
                }
                for (int i = 0; i < 5; i++)
                {
                    Vector3 v = (-norm * Random.Range(0.5f, 1.4f)) + new Vector3(Random.Range(-1.0f, 1.0f), Random.Range(0.2f, 1.1f), Random.Range(-1.0f, 1.0f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, -3.0f, 1.9f, 0.22f,
                        0.11f, 0.02f,
                        new Color(0.78f, 0.38f, 1.0f, 1f), new Color(0.32f, 0.08f, 0.56f, 0f),
                        _softParticleMat, true, false);
                }
            }
            else if (b.StyleKey == "pursuer_slash")
            {
                // #56 皇帝的内卫 (WD-8 01:04-01:08): smoky charcoal-silver slash + crimson void splash
                SpawnImpactRing(b.TargetPos, new Color(0.84f, 0.10f, 0.18f), 1.08f, 0.26f);
                SpawnStyledQuadFx(
                    _slashArcMat, b.TargetPos, Quaternion.identity, true,
                    0.24f, new Vector3(1.05f, 1.05f, 1f), new Vector3(1.52f, 1.52f, 1f),
                    -32f, 26f,
                    new Color(0.88f, 0.90f, 0.96f, 0.96f), new Color(0.18f, 0.16f, 0.20f, 0f));
                SpawnStyledQuadFx(
                    _spikeBurstMat, b.TargetPos, Quaternion.identity, true,
                    0.24f, new Vector3(0.48f, 0.48f, 1f), new Vector3(1.18f, 1.18f, 1f),
                    -16f, 18f,
                    new Color(0.92f, 0.14f, 0.22f, 0.98f), new Color(0.12f, 0.04f, 0.06f, 0f));
                for (int i = 0; i < 3; i++)
                {
                    Vector3 v = new Vector3(Random.Range(-0.9f, 0.9f), Random.Range(0.3f, 1.0f), Random.Range(-0.9f, 0.9f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, 0.08f, 2.0f, 0.40f,
                        0.32f, 0.72f,
                        new Color(0.12f, 0.09f, 0.14f, 0.74f), new Color(0.04f, 0.03f, 0.06f, 0f),
                        _smokeMat, true, false);
                }
            }
            else if (b.StyleKey == "faust_bolt")
            {
                // #6 浮士德 normal arrow: crisp warm amber hit spark
                SpawnImpactRing(b.TargetPos, new Color(1.0f, 0.72f, 0.28f), 0.44f, 0.15f);
                for (int i = 0; i < 4; i++)
                {
                    Vector3 v = (-norm * Random.Range(0.5f, 1.4f)) + new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(0.2f, 1.0f), Random.Range(-0.8f, 0.8f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, -3.2f, 2.0f, 0.17f,
                        0.08f, 0.015f,
                        new Color(1.0f, 0.82f, 0.36f, 0.95f), new Color(0.84f, 0.42f, 0.10f, 0f),
                        _softParticleMat, true, false);
                }
            }
            else if (b.StyleKey == "faust_purple")
            {
                // #6 浮士德 紫箭 (5-10 03:13-03:14): bright violet-purple/magenta heavy burst
                SpawnImpactRing(b.TargetPos, new Color(0.76f, 0.20f, 1.0f), 1.25f, 0.28f);
                SpawnImpactRing(b.TargetPos, new Color(0.96f, 0.74f, 1.0f), 0.82f, 0.20f);
                SpawnStyledQuadFx(
                    _spikeBurstMat, b.TargetPos, Quaternion.identity, true,
                    0.26f, new Vector3(0.55f, 0.55f, 1f), new Vector3(1.42f, 1.42f, 1f),
                    -18f, 22f,
                    new Color(0.94f, 0.58f, 1.0f, 1.0f), new Color(0.52f, 0.08f, 0.86f, 0f));
                for (int i = 0; i < 2; i++)
                {
                    Vector3 v = new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(0.25f, 0.9f), Random.Range(-0.8f, 0.8f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, 0.08f, 2.0f, 0.38f,
                        0.32f, 0.72f,
                        new Color(0.28f, 0.08f, 0.42f, 0.72f), new Color(0.10f, 0.03f, 0.18f, 0f),
                        _smokeMat, true, false);
                }
                for (int i = 0; i < 8; i++)
                {
                    bool pale = (i % 2 == 0);
                    Vector3 v = (-norm * Random.Range(0.6f, 2.1f)) + new Vector3(Random.Range(-1.4f, 1.4f), Random.Range(0.3f, 1.6f), Random.Range(-1.4f, 1.4f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, -3.4f, 1.8f, 0.27f,
                        0.13f, 0.02f,
                        pale ? new Color(0.96f, 0.82f, 1.0f, 1f) : new Color(0.76f, 0.22f, 1.0f, 1f),
                        new Color(0.38f, 0.06f, 0.68f, 0f),
                        _softParticleMat, true, false);
                }
            }
            else if (b.StyleKey == "patriot_spear")
            {
                // #8 爱国者 投矛 (14-20 03:15-03:16): blazing white-gold & fiery crimson spear burst
                SpawnImpactRing(b.TargetPos, new Color(1.0f, 0.82f, 0.24f), 1.45f, 0.32f);
                SpawnImpactRing(b.TargetPos, new Color(0.96f, 0.20f, 0.12f), 0.95f, 0.22f);
                SpawnStyledQuadFx(
                    _boltStreakMat, b.TargetPos + norm * 0.28f, Quaternion.Euler(48f, yaw - 90f, 0f), false,
                    0.22f, new Vector3(1.65f, 0.36f, 1f), new Vector3(2.45f, 0.10f, 1f),
                    0f, 0f,
                    new Color(1.0f, 0.96f, 0.66f, 1.0f), new Color(1.0f, 0.32f, 0.08f, 0f));
                SpawnStyledQuadFx(
                    _spikeBurstMat, b.TargetPos, Quaternion.identity, true,
                    0.28f, new Vector3(0.60f, 0.60f, 1f), new Vector3(1.55f, 1.55f, 1f),
                    -16f, 20f,
                    new Color(1.0f, 0.96f, 0.62f, 1.0f), new Color(0.96f, 0.26f, 0.08f, 0f));
                for (int i = 0; i < 9; i++)
                {
                    bool gold = (i % 2 == 0);
                    Vector3 v = (-norm * Random.Range(0.7f, 2.3f)) + new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(0.3f, 1.9f), Random.Range(-1.6f, 1.6f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, -3.6f, 1.8f, 0.30f,
                        0.15f, 0.02f,
                        gold ? new Color(1.0f, 0.96f, 0.56f, 1f) : new Color(0.98f, 0.28f, 0.10f, 1f),
                        new Color(0.72f, 0.10f, 0.04f, 0f),
                        _softParticleMat, true, false);
                }
            }
            else if (b.StyleKey == "duqarael_blood")
            {
                // #15 杜卡雷 (14-20 02:08-02:10): wide dark blood-red swirling ring/vortex + crimson smoke
                SpawnImpactRing(b.TargetPos, new Color(0.88f, 0.08f, 0.16f), 1.18f, 0.30f);
                SpawnImpactRing(b.TargetPos, new Color(0.32f, 0.02f, 0.06f), 0.76f, 0.24f);
                SpawnStyledQuadFx(
                    _slashArcMat, b.TargetPos, Quaternion.identity, true,
                    0.28f, new Vector3(0.95f, 0.95f, 1f), new Vector3(1.48f, 1.48f, 1f),
                    -45f, 55f,
                    new Color(0.92f, 0.10f, 0.18f, 0.96f), new Color(0.28f, 0.02f, 0.06f, 0f));
                for (int i = 0; i < 3; i++)
                {
                    Vector3 v = new Vector3(Random.Range(-0.9f, 0.9f), Random.Range(0.25f, 0.95f), Random.Range(-0.9f, 0.9f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, 0.08f, 1.9f, 0.44f,
                        0.32f, 0.74f,
                        new Color(0.68f, 0.06f, 0.12f, 0.70f), new Color(0.22f, 0.02f, 0.04f, 0f),
                        _smokeMat, true, false);
                }
                for (int i = 0; i < 6; i++)
                {
                    Vector3 v = new Vector3(Random.Range(-1.4f, 1.4f), Random.Range(0.25f, 1.4f), Random.Range(-1.4f, 1.4f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, -3.2f, 1.9f, 0.26f,
                        0.12f, 0.02f,
                        new Color(0.96f, 0.14f, 0.22f, 1f), new Color(0.36f, 0.02f, 0.06f, 0f),
                        _softParticleMat, true, false);
                }
            }
            else if (b.StyleKey == "self_cannon_shot")
            {
                // #48 伦蒂尼姆城防自行炮 (11-11 01:58-01:59): violet-magenta & bright white-pink burst
                SpawnImpactRing(b.TargetPos, new Color(0.88f, 0.28f, 0.98f), 1.08f, 0.24f);
                SpawnImpactRing(b.TargetPos, new Color(1.0f, 0.84f, 1.0f), 0.72f, 0.18f);
                SpawnStyledQuadFx(
                    _spikeBurstMat, b.TargetPos, Quaternion.identity, true,
                    0.24f, new Vector3(0.48f, 0.48f, 1f), new Vector3(1.22f, 1.22f, 1f),
                    -16f, 20f,
                    new Color(1.0f, 0.88f, 1.0f, 1.0f), new Color(0.84f, 0.20f, 0.96f, 0f));
                for (int i = 0; i < 6; i++)
                {
                    bool whitePink = (i % 2 == 0);
                    Vector3 v = (-norm * Random.Range(0.5f, 1.6f)) + new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(0.25f, 1.4f), Random.Range(-1.2f, 1.2f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, -3.4f, 1.9f, 0.24f,
                        0.12f, 0.02f,
                        whitePink ? new Color(1.0f, 0.88f, 1.0f, 1f) : new Color(0.86f, 0.26f, 1.0f, 1f),
                        new Color(0.52f, 0.08f, 0.72f, 0f),
                        _softParticleMat, true, false);
                }
            }
            else if (b.StyleKey == "eblana_flame")
            {
                // #43 “领袖” P1 (FC-EX-8 05:06, 05:25): crimson-purple necromantic flame burst
                SpawnImpactRing(b.TargetPos, new Color(0.88f, 0.18f, 0.76f), 1.15f, 0.26f);
                SpawnStyledQuadFx(
                    _spikeBurstMat, b.TargetPos, Quaternion.identity, true,
                    0.26f, new Vector3(0.52f, 0.52f, 1f), new Vector3(1.32f, 1.32f, 1f),
                    -18f, 22f,
                    new Color(1.0f, 0.74f, 0.98f, 1.0f), new Color(0.76f, 0.10f, 0.68f, 0f));
                for (int i = 0; i < 2; i++)
                {
                    Vector3 v = new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(0.25f, 0.9f), Random.Range(-0.8f, 0.8f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, 0.08f, 2.0f, 0.40f,
                        0.32f, 0.72f,
                        new Color(0.42f, 0.10f, 0.48f, 0.72f), new Color(0.14f, 0.04f, 0.20f, 0f),
                        _smokeMat, true, false);
                }
                for (int i = 0; i < 6; i++)
                {
                    Vector3 v = new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(0.3f, 1.5f), Random.Range(-1.5f, 1.5f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, -3.2f, 1.9f, 0.26f,
                        0.12f, 0.02f,
                        new Color(0.98f, 0.48f, 0.92f, 1f), new Color(0.52f, 0.08f, 0.54f, 0f),
                        _softParticleMat, true, false);
                }
            }
            else if (b.StyleKey == "eblana_flame_p2")
            {
                // #43 “领袖” P2 (FC-EX-8 06:20-06:25): electric blue-violet & pale-cyan flame burst
                SpawnImpactRing(b.TargetPos, new Color(0.48f, 0.36f, 1.0f), 1.24f, 0.28f);
                SpawnImpactRing(b.TargetPos, new Color(0.86f, 0.94f, 1.0f), 0.80f, 0.20f);
                SpawnStyledQuadFx(
                    _spikeBurstMat, b.TargetPos, Quaternion.identity, true,
                    0.26f, new Vector3(0.54f, 0.54f, 1f), new Vector3(1.38f, 1.38f, 1f),
                    -18f, 24f,
                    new Color(0.90f, 0.94f, 1.0f, 1.0f), new Color(0.42f, 0.20f, 0.96f, 0f));
                for (int i = 0; i < 7; i++)
                {
                    bool pale = (i % 2 == 0);
                    Vector3 v = new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(0.3f, 1.6f), Random.Range(-1.6f, 1.6f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, -3.2f, 1.9f, 0.28f,
                        0.13f, 0.02f,
                        pale ? new Color(0.88f, 0.95f, 1.0f, 1f) : new Color(0.56f, 0.34f, 1.0f, 1f),
                        new Color(0.24f, 0.08f, 0.72f, 0f),
                        _softParticleMat, true, false);
                }
            }
            else if (b.StyleKey == "visitor_caster")
            {
                // #47 访问团术师 (RS-7 02:00): bright white-cyan starburst splash + blue-violet Arts ring/arc
                SpawnImpactRing(b.TargetPos, new Color(0.46f, 0.44f, 1.0f), 1.45f, 0.28f);
                SpawnStyledQuadFx(
                    _slashArcMat, b.TargetPos, Quaternion.identity, true,
                    0.24f, new Vector3(0.88f, 0.88f, 1f), new Vector3(1.38f, 1.38f, 1f),
                    -36f, 36f,
                    new Color(0.54f, 0.48f, 1.0f, 0.92f), new Color(0.28f, 0.64f, 1.0f, 0f));
                SpawnStyledQuadFx(
                    _spikeBurstMat, b.TargetPos, Quaternion.identity, true,
                    0.24f, new Vector3(0.50f, 0.50f, 1f), new Vector3(1.32f, 1.32f, 1f),
                    -16f, 20f,
                    new Color(0.92f, 0.99f, 1.0f, 1.0f), new Color(0.42f, 0.46f, 1.0f, 0f));
                for (int i = 0; i < 6; i++)
                {
                    bool cyan = (i % 2 == 0);
                    Vector3 v = new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(0.25f, 1.4f), Random.Range(-1.5f, 1.5f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, -3.2f, 1.9f, 0.25f,
                        0.12f, 0.02f,
                        cyan ? new Color(0.76f, 0.96f, 1.0f, 1f) : new Color(0.54f, 0.46f, 1.0f, 1f),
                        new Color(0.28f, 0.26f, 0.82f, 0f),
                        _softParticleMat, true, false);
                }
            }
            else if (b.StyleKey == "first_to_talk")
            {
                // #33 首言者 normal (SV-EX-5 01:47, 01:51-01:53): pale teal-white splash + dark-purple wisps
                SpawnImpactRing(b.TargetPos, new Color(0.42f, 0.84f, 0.96f), 0.86f, 0.24f);
                SpawnStyledQuadFx(
                    _spikeBurstMat, b.TargetPos, Quaternion.identity, true,
                    0.22f, new Vector3(0.46f, 0.46f, 1f), new Vector3(1.06f, 1.06f, 1f),
                    -14f, 18f,
                    new Color(0.84f, 0.98f, 1.0f, 0.98f), new Color(0.42f, 0.34f, 0.88f, 0f));
                for (int i = 0; i < 2; i++)
                {
                    Vector3 v = new Vector3(Random.Range(-0.7f, 0.7f), Random.Range(0.25f, 0.85f), Random.Range(-0.7f, 0.7f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, 0.08f, 2.0f, 0.36f,
                        0.28f, 0.64f,
                        new Color(0.32f, 0.16f, 0.46f, 0.70f), new Color(0.12f, 0.06f, 0.20f, 0f),
                        _smokeMat, true, false);
                }
                for (int i = 0; i < 5; i++)
                {
                    Vector3 v = new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(0.25f, 1.2f), Random.Range(-1.2f, 1.2f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, -3.0f, 1.9f, 0.24f,
                        0.11f, 0.02f,
                        new Color(0.76f, 0.98f, 1.0f, 1f), new Color(0.38f, 0.30f, 0.84f, 0f),
                        _softParticleMat, true, false);
                }
            }
            else if (b.StyleKey == "vacuole_orb")
            {
                // #33 首言者 侵蚀液泡 (SV-EX-5 01:59-02:00): pale-gold cream cloud splash + green-gold bullseye marker
                SpawnImpactRing(b.TargetPos, new Color(0.96f, 0.92f, 0.62f), 1.38f, 0.38f);
                SpawnBillboardParticle(
                    b.TargetPos, Vector3.zero, 0f, 0f, 0.34f,
                    0.75f, 1.55f,
                    new Color(1.0f, 0.96f, 0.78f, 0.88f), new Color(0.84f, 0.78f, 0.50f, 0f),
                    _softParticleMat, true, false);
                SpawnStyledQuadFx(
                    _vacuoleMat, b.TargetPos + Vector3.up * 0.55f, Quaternion.identity, true,
                    0.68f, new Vector3(0.56f, 0.56f, 1f), new Vector3(0.92f, 0.92f, 1f),
                    -10f, 25f,
                    new Color(0.78f, 0.98f, 0.44f, 0.96f), new Color(0.38f, 0.86f, 0.46f, 0f));
                for (int i = 0; i < 4; i++)
                {
                    Vector3 v = new Vector3(Random.Range(-1.0f, 1.0f), Random.Range(0.3f, 1.0f), Random.Range(-1.0f, 1.0f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, 0.08f, 1.9f, 0.48f,
                        0.40f, 0.92f,
                        new Color(0.98f, 0.94f, 0.74f, 0.72f), new Color(0.80f, 0.72f, 0.44f, 0f),
                        _smokeMat, true, false);
                }
                for (int i = 0; i < 6; i++)
                {
                    Vector3 v = new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(0.3f, 1.5f), Random.Range(-1.5f, 1.5f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, -2.8f, 1.8f, 0.32f,
                        0.12f, 0.02f,
                        new Color(0.82f, 1.0f, 0.52f, 1f), new Color(0.32f, 0.82f, 0.46f, 0f),
                        _softParticleMat, true, false);
                }
            }
            else if (b.StyleKey == "frostnova_shard")
            {
                // #9 霜星 (6-16 00:53, 00:57): pale-cyan / slate-black ice shard burst
                SpawnImpactRing(b.TargetPos, new Color(0.56f, 0.94f, 1.0f), 0.92f, 0.24f);
                SpawnStyledQuadFx(
                    _spikeBurstMat, b.TargetPos, Quaternion.identity, true,
                    0.24f, new Vector3(0.46f, 0.46f, 1f), new Vector3(1.12f, 1.12f, 1f),
                    -16f, 20f,
                    new Color(0.92f, 0.99f, 1.0f, 1.0f), new Color(0.18f, 0.26f, 0.34f, 0f));
                for (int i = 0; i < 2; i++)
                {
                    Vector3 v = new Vector3(Random.Range(-0.7f, 0.7f), Random.Range(0.2f, 0.8f), Random.Range(-0.7f, 0.7f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, 0.1f, 2.0f, 0.36f,
                        0.28f, 0.62f,
                        new Color(0.80f, 0.96f, 1.0f, 0.60f), new Color(0.34f, 0.72f, 0.92f, 0f),
                        _smokeMat, true, false);
                }
                for (int i = 0; i < 5; i++)
                {
                    bool dark = (i % 2 == 1);
                    Vector3 v = new Vector3(Random.Range(-1.4f, 1.4f), Random.Range(0.25f, 1.3f), Random.Range(-1.4f, 1.4f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, -3.0f, 1.9f, 0.24f,
                        0.12f, 0.02f,
                        dark ? new Color(0.22f, 0.28f, 0.36f, 1f) : new Color(0.88f, 0.98f, 1.0f, 1f),
                        new Color(0.16f, 0.56f, 0.82f, 0f),
                        _softParticleMat, true, false);
                }
            }
            else if (b.StyleKey == "talulah_flame" || b.StyleKey == "blacksnake_wave")
            {
                // #10 塔露拉 & #59 黑蛇 flame streak impact
                SpawnImpactRing(b.TargetPos, new Color(1.0f, 0.58f, 0.14f), 1.18f, 0.26f);
                SpawnStyledQuadFx(
                    _spikeBurstMat, b.TargetPos, Quaternion.identity, true,
                    0.26f, new Vector3(0.52f, 0.52f, 1f), new Vector3(1.32f, 1.32f, 1f),
                    -16f, 20f,
                    new Color(1.0f, 0.96f, 0.62f, 1.0f), new Color(0.98f, 0.28f, 0.06f, 0f));
                for (int i = 0; i < 2; i++)
                {
                    Vector3 v = new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(0.3f, 0.95f), Random.Range(-0.8f, 0.8f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, 0.12f, 1.9f, 0.40f,
                        0.30f, 0.68f,
                        new Color(0.98f, 0.44f, 0.10f, 0.68f), new Color(0.24f, 0.06f, 0.04f, 0f),
                        _smokeMat, true, false);
                }
                for (int i = 0; i < 6; i++)
                {
                    Vector3 v = new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(0.3f, 1.6f), Random.Range(-1.6f, 1.6f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, -3.4f, 1.8f, 0.28f,
                        0.13f, 0.02f,
                        new Color(1.0f, 0.90f, 0.42f, 1f), new Color(0.96f, 0.24f, 0.06f, 0f),
                        _softParticleMat, true, false);
                }
            }
            else if (b.StyleKey == "kristen_solar")
            {
                // #63 克丽斯腾 (CW-10 02:39, 02:58): bright orange-amber solar flare starburst
                SpawnImpactRing(b.TargetPos, new Color(1.0f, 0.78f, 0.24f), 1.15f, 0.26f);
                SpawnImpactRing(b.TargetPos, new Color(1.0f, 0.44f, 0.10f), 0.74f, 0.18f);
                SpawnStyledQuadFx(
                    _spikeBurstMat, b.TargetPos, Quaternion.identity, true,
                    0.26f, new Vector3(0.52f, 0.52f, 1f), new Vector3(1.30f, 1.30f, 1f),
                    -18f, 22f,
                    new Color(1.0f, 0.96f, 0.64f, 1.0f), new Color(1.0f, 0.48f, 0.08f, 0f));
                for (int i = 0; i < 6; i++)
                {
                    Vector3 v = new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(0.3f, 1.6f), Random.Range(-1.5f, 1.5f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, -3.2f, 1.8f, 0.28f,
                        0.13f, 0.02f,
                        new Color(1.0f, 0.94f, 0.52f, 1f), new Color(0.98f, 0.42f, 0.06f, 0f),
                        _softParticleMat, true, false);
                }
            }
            else if (b.StyleKey == "zizai_ink")
            {
                // #24 自在 (WR-10 02:14, 02:29): black-blue ink splash & pale-cyan crescent arc
                SpawnImpactRing(b.TargetPos, new Color(0.28f, 0.88f, 0.88f), 1.02f, 0.26f);
                SpawnStyledQuadFx(
                    _slashArcMat, b.TargetPos, Quaternion.identity, true,
                    0.24f, new Vector3(0.90f, 0.90f, 1f), new Vector3(1.36f, 1.36f, 1f),
                    -36f, 36f,
                    new Color(0.58f, 0.96f, 0.96f, 0.94f), new Color(0.08f, 0.14f, 0.22f, 0f));
                for (int i = 0; i < 3; i++)
                {
                    Vector3 v = new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(0.25f, 0.9f), Random.Range(-0.8f, 0.8f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, 0.08f, 2.0f, 0.42f,
                        0.32f, 0.72f,
                        new Color(0.10f, 0.16f, 0.24f, 0.78f), new Color(0.04f, 0.06f, 0.10f, 0f),
                        _smokeMat, true, false);
                }
                for (int i = 0; i < 5; i++)
                {
                    Vector3 v = new Vector3(Random.Range(-1.4f, 1.4f), Random.Range(0.25f, 1.3f), Random.Range(-1.4f, 1.4f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, -3.0f, 1.9f, 0.24f,
                        0.12f, 0.02f,
                        new Color(0.46f, 0.96f, 0.94f, 1f), new Color(0.10f, 0.24f, 0.36f, 0f),
                        _softParticleMat, true, false);
                }
            }
            else if (b.StyleKey == "manfred_p1")
            {
                SpawnImpactRing(b.TargetPos, new Color(0.86f, 0.10f, 0.18f), 0.96f, 0.22f);
                SpawnStyledQuadFx(
                    _spikeBurstMat, b.TargetPos, Quaternion.identity, true,
                    0.22f, new Vector3(0.45f, 0.45f, 1f), new Vector3(1.08f, 1.08f, 1f),
                    -14f, 18f,
                    new Color(1.0f, 0.84f, 0.86f, 1.0f), new Color(0.82f, 0.08f, 0.14f, 0f));
            }
            else if (b.StyleKey == "manfred_p2")
            {
                SpawnImpactRing(b.TargetPos, new Color(0.92f, 0.96f, 1.0f), 1.24f, 0.26f);
                SpawnStyledQuadFx(
                    _spikeBurstMat, b.TargetPos, Quaternion.identity, true,
                    0.26f, new Vector3(0.55f, 0.55f, 1f), new Vector3(1.42f, 1.42f, 1f),
                    -18f, 22f,
                    new Color(0.98f, 0.99f, 1.0f, 1.0f), new Color(0.14f, 0.08f, 0.14f, 0f));
                for (int i = 0; i < 3; i++)
                {
                    Vector3 v = new Vector3(Random.Range(-0.9f, 0.9f), Random.Range(0.25f, 0.95f), Random.Range(-0.9f, 0.9f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, 0.08f, 2.0f, 0.42f,
                        0.32f, 0.72f,
                        new Color(0.10f, 0.06f, 0.10f, 0.82f), new Color(0.04f, 0.02f, 0.04f, 0f),
                        _smokeMat, true, false);
                }
            }
            else if (b.StyleKey == "quintus_beam")
            {
                // #34 盐风主教 (SV-9 01:07, 01:40): spiky pale-blue/white electric nerve sparks
                SpawnImpactRing(b.TargetPos, new Color(0.46f, 0.88f, 1.0f), 1.08f, 0.24f);
                SpawnImpactRing(b.TargetPos, new Color(1.0f, 0.82f, 0.34f), 0.70f, 0.18f);
                SpawnStyledQuadFx(
                    _spikeBurstMat, b.TargetPos, Quaternion.identity, true,
                    0.24f, new Vector3(0.50f, 0.50f, 1f), new Vector3(1.24f, 1.24f, 1f),
                    -16f, 20f,
                    new Color(0.92f, 0.99f, 1.0f, 1.0f), new Color(1.0f, 0.72f, 0.24f, 0f));
                for (int i = 0; i < 6; i++)
                {
                    bool cyan = (i % 2 == 0);
                    Vector3 v = new Vector3(Random.Range(-1.4f, 1.4f), Random.Range(0.25f, 1.4f), Random.Range(-1.4f, 1.4f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, -3.0f, 1.9f, 0.26f,
                        0.12f, 0.02f,
                        cyan ? new Color(0.84f, 0.98f, 1.0f, 1f) : new Color(1.0f, 0.84f, 0.36f, 1f),
                        new Color(0.24f, 0.62f, 0.92f, 0f),
                        _softParticleMat, true, false);
                }
            }
            else if (b.StyleKey == "harold_arts")
            {
                // #51 哈洛德 (RS-8 02:50, 03:27): electric white-gold & ice-blue Arts burst
                SpawnImpactRing(b.TargetPos, new Color(0.48f, 0.88f, 1.0f), 0.98f, 0.22f);
                SpawnStyledQuadFx(
                    _spikeBurstMat, b.TargetPos, Quaternion.identity, true,
                    0.22f, new Vector3(0.46f, 0.46f, 1f), new Vector3(1.14f, 1.14f, 1f),
                    -14f, 18f,
                    new Color(1.0f, 0.96f, 0.76f, 1.0f), new Color(0.42f, 0.84f, 1.0f, 0f));
            }
            else if (b.StyleKey == "last_fool_void")
            {
                // #60 最后的圣愚 (16-16 03:58-03:59): crimson-white / crimson-violet burst + dark smoke
                SpawnImpactRing(b.TargetPos, new Color(0.94f, 0.16f, 0.24f), 1.28f, 0.28f);
                SpawnImpactRing(b.TargetPos, new Color(0.68f, 0.22f, 0.96f), 0.82f, 0.22f);
                SpawnStyledQuadFx(
                    _spikeBurstMat, b.TargetPos, Quaternion.identity, true,
                    0.26f, new Vector3(0.56f, 0.56f, 1f), new Vector3(1.42f, 1.42f, 1f),
                    -18f, 22f,
                    new Color(1.0f, 0.82f, 0.88f, 1.0f), new Color(0.76f, 0.12f, 0.36f, 0f));
                for (int i = 0; i < 3; i++)
                {
                    Vector3 v = new Vector3(Random.Range(-0.9f, 0.9f), Random.Range(0.25f, 0.95f), Random.Range(-0.9f, 0.9f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, 0.08f, 1.9f, 0.44f,
                        0.34f, 0.76f,
                        new Color(0.14f, 0.06f, 0.12f, 0.78f), new Color(0.06f, 0.02f, 0.06f, 0f),
                        _smokeMat, true, false);
                }
                for (int i = 0; i < 7; i++)
                {
                    bool violet = (i % 2 == 1);
                    Vector3 v = new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(0.3f, 1.6f), Random.Range(-1.6f, 1.6f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, -3.2f, 1.9f, 0.28f,
                        0.13f, 0.02f,
                        violet ? new Color(0.84f, 0.40f, 1.0f, 1f) : new Color(0.98f, 0.24f, 0.30f, 1f),
                        new Color(0.38f, 0.04f, 0.14f, 0f),
                        _softParticleMat, true, false);
                }
            }
            else if (b.StyleKey == "w_shot")
            {
                SpawnImpactRing(b.TargetPos, new Color(1.0f, 0.34f, 0.14f), 0.88f, 0.20f);
                SpawnStyledQuadFx(
                    _spikeBurstMat, b.TargetPos, Quaternion.identity, true,
                    0.20f, new Vector3(0.42f, 0.42f, 1f), new Vector3(0.98f, 0.98f, 1f),
                    -14f, 18f,
                    new Color(1.0f, 0.88f, 0.46f, 1.0f), new Color(0.96f, 0.20f, 0.10f, 0f));
                for (int i = 0; i < 5; i++)
                {
                    Vector3 v = new Vector3(Random.Range(-1.3f, 1.3f), Random.Range(0.25f, 1.3f), Random.Range(-1.3f, 1.3f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, -3.2f, 1.9f, 0.22f,
                        0.11f, 0.02f,
                        new Color(1.0f, 0.62f, 0.22f, 1f), new Color(0.84f, 0.14f, 0.08f, 0f),
                        _softParticleMat, true, false);
                }
            }
            else if (b.StyleKey == "sarkaz_caster")
            {
                SpawnImpactRing(b.TargetPos, new Color(0.92f, 0.16f, 0.34f), 0.82f, 0.20f);
                SpawnStyledQuadFx(
                    _spikeBurstMat, b.TargetPos, Quaternion.identity, true,
                    0.20f, new Vector3(0.40f, 0.40f, 1f), new Vector3(0.92f, 0.92f, 1f),
                    -14f, 18f,
                    new Color(1.0f, 0.68f, 0.78f, 1.0f), new Color(0.84f, 0.10f, 0.24f, 0f));
            }
            else if (b.StyleKey == "grudgebearer_arts")
            {
                SpawnImpactRing(b.TargetPos, new Color(0.98f, 0.22f, 0.46f), 1.18f, 0.26f);
                SpawnImpactRing(b.TargetPos, new Color(1.0f, 0.88f, 0.92f), 0.74f, 0.18f);
                SpawnStyledQuadFx(
                    _spikeBurstMat, b.TargetPos, Quaternion.identity, true,
                    0.26f, new Vector3(0.54f, 0.54f, 1f), new Vector3(1.36f, 1.36f, 1f),
                    -18f, 22f,
                    new Color(1.0f, 0.94f, 0.96f, 1.0f), new Color(0.94f, 0.16f, 0.38f, 0f));
                for (int i = 0; i < 6; i++)
                {
                    Vector3 v = new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(0.3f, 1.5f), Random.Range(-1.5f, 1.5f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, -3.2f, 1.9f, 0.26f,
                        0.12f, 0.02f,
                        new Color(1.0f, 0.48f, 0.58f, 1f), new Color(0.76f, 0.08f, 0.22f, 0f),
                        _softParticleMat, true, false);
                }
            }
            else if (b.StyleKey == "broodmother_egg")
            {
                // #30 投嗣育母 (巢穴 BV1Ue4y1B7R2 01:20-01:23): pale-cyan & navy fluid splash + crimson-black tendrils
                SpawnImpactRing(b.TargetPos, new Color(0.42f, 0.88f, 1.0f), 0.96f, 0.24f);
                SpawnImpactRing(b.TargetPos, new Color(0.28f, 0.12f, 0.42f), 0.66f, 0.20f);
                SpawnStyledQuadFx(
                    _spikeBurstMat, b.TargetPos, Quaternion.identity, true,
                    0.26f, new Vector3(0.44f, 0.44f, 1f), new Vector3(1.16f, 1.16f, 1f),
                    -16f, 20f,
                    new Color(0.26f, 0.04f, 0.12f, 0.96f), new Color(0.42f, 0.86f, 1.0f, 0f));
                for (int i = 0; i < 6; i++)
                {
                    bool cyan = (i % 2 == 0);
                    Vector3 v = new Vector3(Random.Range(-1.3f, 1.3f), Random.Range(0.25f, 1.3f), Random.Range(-1.3f, 1.3f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, -3.0f, 1.9f, 0.26f,
                        0.12f, 0.02f,
                        cyan ? new Color(0.56f, 0.92f, 1.0f, 0.95f) : new Color(0.56f, 0.16f, 0.34f, 0.95f),
                        new Color(0.18f, 0.06f, 0.24f, 0f),
                        _softParticleMat, true, false);
                }
            }
            else if (b.StyleKey == "skimmer_corrode")
            {
                // #32 掠海漂移体 (人之光辉 BV1Z14y1f7vR 06:48-06:53): pale cyan-blue & dark crimson corrosive splash
                SpawnImpactRing(b.TargetPos, new Color(0.52f, 0.92f, 1.0f), 0.94f, 0.22f);
                SpawnImpactRing(b.TargetPos, new Color(0.76f, 0.12f, 0.22f), 0.64f, 0.18f);
                SpawnStyledQuadFx(
                    _spikeBurstMat, b.TargetPos, Quaternion.identity, true,
                    0.24f, new Vector3(0.42f, 0.42f, 1f), new Vector3(1.10f, 1.10f, 1f),
                    -14f, 18f,
                    new Color(0.72f, 0.96f, 1.0f, 0.98f), new Color(0.68f, 0.10f, 0.20f, 0f));
                for (int i = 0; i < 6; i++)
                {
                    bool cyan = (i % 2 == 0);
                    Vector3 v = new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(0.25f, 1.25f), Random.Range(-1.2f, 1.2f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, -3.0f, 1.9f, 0.25f,
                        0.11f, 0.02f,
                        cyan ? new Color(0.58f, 0.94f, 1.0f, 1f) : new Color(0.84f, 0.16f, 0.26f, 1f),
                        new Color(0.22f, 0.04f, 0.10f, 0f),
                        _softParticleMat, true, false);
                }
            }
            else if (b.StyleKey == "izumik_beam")
            {
                // #36 伊祖米克 (人之光辉 BV1Z14y1f7vR 05:48-05:49): white-cyan radial impact flash
                SpawnImpactRing(b.TargetPos, new Color(0.48f, 0.92f, 1.0f), 1.18f, 0.24f);
                SpawnBillboardParticle(
                    b.TargetPos, Vector3.zero, 0f, 0f, 0.22f,
                    0.50f, 1.25f,
                    new Color(0.92f, 0.99f, 1.0f, 1.0f), new Color(0.36f, 0.80f, 1.0f, 0f),
                    _softParticleMat, true, false);
                SpawnStyledQuadFx(
                    _spikeBurstMat, b.TargetPos, Quaternion.identity, true,
                    0.24f, new Vector3(0.52f, 0.52f, 1f), new Vector3(1.32f, 1.32f, 1f),
                    -16f, 20f,
                    new Color(0.88f, 0.98f, 1.0f, 1.0f), new Color(0.54f, 0.46f, 0.98f, 0f));
                for (int i = 0; i < 6; i++)
                {
                    Vector3 v = new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(0.25f, 1.5f), Random.Range(-1.5f, 1.5f));
                    SpawnBillboardParticle(
                        b.TargetPos, v, -3.0f, 1.9f, 0.24f,
                        0.11f, 0.02f,
                        new Color(0.68f, 0.96f, 1.0f, 1f), new Color(0.38f, 0.42f, 0.96f, 0f),
                        _softParticleMat, true, false);
                }
            }
        }

        public void SpawnUnitNormalAttackVfx(
            int unitId, Vector3 fromPos, Vector3 toPos, bool isRanged, bool facingRight,
            Color fallbackColor, bool brokeStealth, System.Action onHit, bool empowered = false)
        {
            EnsureAssets();

            // Concealment-break mist shimmer (e.g., #45 访问团强攻手 firing first shot out of stealth)
            if (brokeStealth)
            {
                SpawnImpactRing(fromPos - Vector3.up * 0.40f, new Color(0.76f, 0.92f, 1.0f), 1.15f, 0.28f);
                for (int i = 0; i < 4; i++)
                {
                    Vector3 v = new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(0.35f, 0.95f), Random.Range(-0.8f, 0.8f));
                    SpawnBillboardParticle(
                        fromPos, v, 0.1f, 2.0f, 0.32f,
                        0.32f, 0.68f,
                        new Color(0.78f, 0.90f, 1.0f, 0.55f), new Color(0.60f, 0.80f, 0.95f, 0f),
                        _smokeMat, true, false);
                }
            }

            Vector3 delta = toPos - fromPos;
            Vector3 norm = delta.sqrMagnitude > 0.0001f ? delta.normalized : (facingRight ? Vector3.right : Vector3.left);
            float yaw = Mathf.Atan2(norm.x, norm.z) * Mathf.Rad2Deg;
            Vector3 hitCamOffset = Camera.main != null ? (-Camera.main.transform.forward * 0.34f) : new Vector3(0f, 0.16f, -0.26f);
            Vector3 meleePos = toPos + hitCamOffset;

            switch (unitId)
            {
                case 1: // #1 宿主流浪者 (7-2 BV1dV411p7de): dark-crimson blade slash + possessed wisps
                {
                    // Attacker blade-edge windup glint
                    SpawnBillboardParticle(
                        fromPos + norm * 0.20f, norm * 0.5f, 0f, 2.2f, 0.15f,
                        0.32f, 0.07f,
                        new Color(0.98f, 0.24f, 0.52f, 0.95f), new Color(0.68f, 0.06f, 0.20f, 0f),
                        _softParticleMat, true, false);
                    SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(0.88f, 0.14f, 0.24f), 1.02f, 0.24f);
                    float flip = facingRight ? 0f : 180f;
                    // Primary wide dark-crimson / blood-red curved crescent slash arc
                    SpawnStyledQuadFx(
                        _slashArcMat, meleePos + norm * 0.04f, Quaternion.Euler(58f, yaw - 90f, 0f), false,
                        0.23f, new Vector3(1.18f, 1.18f, 1f), new Vector3(1.62f, 1.62f, 1f),
                        facingRight ? -46f : 46f, facingRight ? 36f : -36f,
                        new Color(0.94f, 0.16f, 0.26f, 1.0f), new Color(0.54f, 0.06f, 0.14f, 0f));
                    // Camera-facing bright magenta-crimson highlight arc
                    SpawnStyledQuadFx(
                        _slashArcMat, meleePos, Quaternion.identity, true,
                        0.20f, new Vector3(0.95f, 0.95f, 1f), new Vector3(1.32f, 1.32f, 1f),
                        flip - 28f, flip + 24f,
                        new Color(1.0f, 0.30f, 0.48f, 0.95f), new Color(0.72f, 0.08f, 0.22f, 0f));
                    // Contact starburst
                    SpawnStyledQuadFx(
                        _spikeBurstMat, meleePos, Quaternion.identity, true,
                        0.20f, new Vector3(0.42f, 0.42f, 1f), new Vector3(0.96f, 0.96f, 1f),
                        -14f, 16f,
                        new Color(1.0f, 0.56f, 0.40f, 0.98f), new Color(0.86f, 0.12f, 0.20f, 0f));
                    for (int i = 0; i < 5; i++)
                    {
                        Vector3 v = new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(0.3f, 1.5f), Random.Range(-1.6f, 1.6f));
                        SpawnBillboardParticle(
                            meleePos, v, -3.4f, 1.9f, 0.23f,
                            0.12f, 0.02f,
                            new Color(1.0f, 0.46f, 0.28f, 1f), new Color(0.84f, 0.10f, 0.18f, 0f),
                            _softParticleMat, true, false);
                    }
                    // Rising dark-crimson/purple possessed wisps
                    for (int i = 0; i < 2; i++)
                    {
                        Vector3 v = new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(0.55f, 1.15f), Random.Range(-0.5f, 0.5f));
                        SpawnBillboardParticle(
                            fromPos, v, 0.15f, 2.0f, 0.42f,
                            0.24f, 0.52f,
                            new Color(0.48f, 0.10f, 0.28f, 0.60f), new Color(0.24f, 0.04f, 0.14f, 0f),
                            _smokeMat, true, false);
                    }
                    return;
                }

                case 2: // #2 整合弩兵 (3-1 BV1qB4y1Y73E): muzzle flash + razor-thin arrow with thin gray trail
                {
                    SpawnBillboardParticle(
                        fromPos + norm * 0.22f, norm * 0.45f, 0f, 2.5f, 0.12f,
                        0.24f, 0.05f,
                        new Color(1.0f, 0.94f, 0.80f, 0.98f), new Color(1.0f, 0.52f, 0.24f, 0f),
                        _softParticleMat, true, false);
                    SpawnThinArrowBolt(
                        "reunion_crossbow", fromPos, toPos, 18.8f,
                        new Color(0.96f, 0.74f, 0.56f, 1.0f),
                        new Color(0.66f, 0.68f, 0.72f, 0.78f),
                        onHit);
                    return;
                }

                case 4: // #4 雪怪小队术师 (6-9 BV1bp4y1H7Gy): cyan cast arc + frost mist + elongated ice-shard lance
                {
                    Vector3 castPos = fromPos + norm * 0.22f;
                    // Thin pale-cyan / ice-blue curved crescent cast arc
                    SpawnStyledQuadFx(
                        _slashArcMat, castPos, Quaternion.Euler(52f, yaw - 90f, 0f), false,
                        0.18f, new Vector3(0.62f, 0.62f, 1f), new Vector3(0.96f, 0.96f, 1f),
                        -22f, 18f,
                        new Color(0.68f, 0.95f, 1.0f, 0.96f), new Color(0.28f, 0.82f, 1.0f, 0f));
                    SpawnBillboardParticle(
                        castPos, norm * 0.5f, 0f, 2.2f, 0.15f,
                        0.32f, 0.07f,
                        new Color(0.94f, 0.99f, 1.0f, 0.98f), new Color(0.32f, 0.86f, 1.0f, 0f),
                        _softParticleMat, true, false);
                    for (int i = 0; i < 2; i++)
                    {
                        Vector3 v = norm * 0.35f + new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0.2f, 0.6f), Random.Range(-0.4f, 0.4f));
                        SpawnBillboardParticle(
                            castPos, v, 0.08f, 2.0f, 0.30f,
                            0.24f, 0.50f,
                            new Color(0.84f, 0.97f, 1.0f, 0.58f), new Color(0.46f, 0.84f, 1.0f, 0f),
                            _smokeMat, true, false);
                    }
                    SpawnStyledBolt(
                        "yeti_frost", fromPos, toPos, 18.0f, 1.12f, 0.22f,
                        new Color(0.32f, 0.84f, 1.0f, 0.94f), new Color(0.96f, 0.99f, 1.0f, 1.0f),
                        onHit);
                    return;
                }

                case 19: // #19 废食 (OR-S-1 BV1qKPyeHEYq): crimson-pink pulse + slender white-cyan Arts streak
                {
                    SpawnBillboardParticle(
                        fromPos + norm * 0.18f, norm * 0.4f, 0f, 2.4f, 0.14f,
                        0.30f, 0.07f,
                        new Color(1.0f, 0.90f, 0.94f, 0.98f), new Color(0.96f, 0.34f, 0.52f, 0f),
                        _softParticleMat, true, false);
                    SpawnStyledBolt(
                        "feishi_arts", fromPos, toPos, 19.5f, 1.15f, 0.19f,
                        new Color(0.76f, 0.92f, 0.98f, 0.92f), new Color(0.98f, 0.99f, 1.0f, 1.0f),
                        onHit);
                    return;
                }

                case 22: // #22 招财 (OR-S-2 BV1BPPyeXEEU/?p=3): ranged golden coin spit / melee crimson-gold jaw lunge
                {
                    if (empowered)
                    {
                        SpawnBillboardParticle(
                            fromPos + norm * 0.22f, norm * 0.5f, 0f, 2.2f, 0.18f,
                            0.48f, 0.12f,
                            new Color(1.0f, 0.95f, 0.58f, 0.98f), new Color(0.98f, 0.62f, 0.10f, 0f),
                            _softParticleMat, true, false);
                        SpawnCoinBolt("zhaocai_coin", fromPos, toPos, 17.5f, onHit);
                        return;
                    }
                    if (!isRanged || Vector3.Distance(fromPos, toPos) <= 1.65f)
                    {
                        SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(0.94f, 0.20f, 0.18f), 0.96f, 0.22f);
                        SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(1.0f, 0.80f, 0.28f), 0.66f, 0.18f);
                        SpawnStyledQuadFx(
                            _clawCrossMat, meleePos, Quaternion.identity, true,
                            0.22f, new Vector3(0.88f, 0.88f, 1f), new Vector3(1.32f, 1.32f, 1f),
                            facingRight ? -16f : 16f, facingRight ? 14f : -14f,
                            new Color(1.0f, 0.32f, 0.22f, 1.0f), new Color(1.0f, 0.78f, 0.22f, 0f));
                        for (int i = 0; i < 6; i++)
                        {
                            bool gold = (i % 2 == 0);
                            Vector3 v = new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(0.25f, 1.4f), Random.Range(-1.5f, 1.5f));
                            SpawnBillboardParticle(
                                meleePos, v, -3.4f, 1.9f, 0.24f,
                                0.12f, 0.02f,
                                gold ? new Color(1.0f, 0.88f, 0.34f, 1f) : new Color(0.96f, 0.24f, 0.20f, 1f),
                                new Color(0.75f, 0.12f, 0.08f, 0f),
                                _softParticleMat, true, false);
                        }
                        if (isRanged && onHit != null) onHit.Invoke();
                        return;
                    }
                    SpawnStyledBolt(
                        "zhaocai_bite", fromPos, toPos, 21.0f, 0.85f, 0.18f,
                        new Color(0.94f, 0.24f, 0.18f, 0.95f), new Color(1.0f, 0.86f, 0.36f, 1.0f),
                        onHit);
                    return;
                }

                case 54: // #54 帝国前锋精锐 (WD-8 01:53): orange-red to golden-yellow halberd thrust
                {
                    SpawnBillboardParticle(
                        fromPos + norm * 0.20f, norm * 0.5f, 0f, 2.2f, 0.15f,
                        0.32f, 0.07f,
                        new Color(1.0f, 0.36f, 0.18f, 0.95f), new Color(0.72f, 0.08f, 0.06f, 0f),
                        _softParticleMat, true, false);
                    if (!isRanged || Vector3.Distance(fromPos, toPos) <= 1.65f)
                    {
                        SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(1.0f, 0.48f, 0.16f), 0.86f, 0.20f);
                        SpawnStyledQuadFx(
                            _boltStreakMat, meleePos - norm * 0.14f, Quaternion.Euler(50f, yaw - 90f, 0f), false,
                            0.20f, new Vector3(0.95f, 0.24f, 1f), new Vector3(1.45f, 0.14f, 1f),
                            0f, 0f,
                            new Color(1.0f, 0.92f, 0.56f, 1.0f), new Color(0.98f, 0.30f, 0.10f, 0f));
                        SpawnStyledQuadFx(
                            _spikeBurstMat, meleePos, Quaternion.identity, true,
                            0.18f, new Vector3(0.42f, 0.42f, 1f), new Vector3(0.92f, 0.92f, 1f),
                            -10f, 14f,
                            new Color(1.0f, 0.94f, 0.62f, 1.0f), new Color(0.98f, 0.32f, 0.10f, 0f));
                        for (int i = 0; i < 5; i++)
                        {
                            Vector3 v = (norm * Random.Range(0.4f, 1.4f)) + new Vector3(Random.Range(-1.0f, 1.0f), Random.Range(0.2f, 1.1f), Random.Range(-1.0f, 1.0f));
                            SpawnBillboardParticle(
                                meleePos, v, -3.2f, 2.0f, 0.20f,
                                0.10f, 0.02f,
                                new Color(1.0f, 0.88f, 0.42f, 1f), new Color(0.94f, 0.24f, 0.08f, 0f),
                                _softParticleMat, true, false);
                        }
                        if (isRanged && onHit != null) onHit.Invoke();
                        return;
                    }
                    SpawnStyledBolt(
                        "ursus_vanguard", fromPos, toPos, 20.0f, 1.15f, 0.22f,
                        new Color(0.98f, 0.32f, 0.14f, 0.96f), new Color(1.0f, 0.92f, 0.56f, 1.0f),
                        onHit);
                    return;
                }

                case 55: // #55 乌萨斯着铠术师 (WD-8 01:33, 02:22-02:24): black-core glowing violet orb
                {
                    SpawnBillboardParticle(
                        fromPos + norm * 0.22f, norm * 0.35f, 0f, 2.2f, 0.16f,
                        0.36f, 0.08f,
                        new Color(0.72f, 0.28f, 1.0f, 0.96f), new Color(0.22f, 0.04f, 0.38f, 0f),
                        _softParticleMat, true, false);
                    SpawnOrbBolt("ursus_caster", fromPos, toPos, 15.5f, 0.44f, new Color(0.68f, 0.24f, 1.0f, 1.0f), onHit);
                    return;
                }

                case 56: // #56 皇帝的内卫 (WD-8 01:04-01:08): void-rift windup + smoky silver blade & crimson splash
                {
                    // Dark black void-rift sphere rimmed in crimson-red
                    SpawnStyledQuadFx(
                        _darkOrbMat, fromPos + norm * 0.16f, Quaternion.identity, true,
                        0.18f, new Vector3(0.36f, 0.36f, 1f), new Vector3(0.62f, 0.62f, 1f),
                        0f, 35f,
                        new Color(0.92f, 0.12f, 0.20f, 0.98f), new Color(0.45f, 0.04f, 0.10f, 0f));
                    if (!isRanged || Vector3.Distance(fromPos, toPos) <= 1.75f)
                    {
                        float flip = facingRight ? 0f : 180f;
                        SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(0.84f, 0.10f, 0.18f), 1.15f, 0.26f);
                        SpawnStyledQuadFx(
                            _slashArcMat, meleePos + norm * 0.04f, Quaternion.Euler(58f, yaw - 90f, 0f), false,
                            0.24f, new Vector3(1.22f, 1.22f, 1f), new Vector3(1.70f, 1.70f, 1f),
                            facingRight ? -46f : 46f, facingRight ? 36f : -36f,
                            new Color(0.88f, 0.90f, 0.95f, 0.96f), new Color(0.20f, 0.18f, 0.22f, 0f));
                        SpawnStyledQuadFx(
                            _slashArcMat, meleePos, Quaternion.identity, true,
                            0.22f, new Vector3(1.02f, 1.02f, 1f), new Vector3(1.42f, 1.42f, 1f),
                            flip - 28f, flip + 24f,
                            new Color(0.96f, 0.16f, 0.24f, 0.95f), new Color(0.24f, 0.04f, 0.08f, 0f));
                        SpawnStyledQuadFx(
                            _spikeBurstMat, meleePos, Quaternion.identity, true,
                            0.22f, new Vector3(0.48f, 0.48f, 1f), new Vector3(1.16f, 1.16f, 1f),
                            -14f, 18f,
                            new Color(0.92f, 0.14f, 0.20f, 0.98f), new Color(0.10f, 0.04f, 0.06f, 0f));
                        for (int i = 0; i < 3; i++)
                        {
                            Vector3 v = new Vector3(Random.Range(-0.9f, 0.9f), Random.Range(0.3f, 1.0f), Random.Range(-0.9f, 0.9f));
                            SpawnBillboardParticle(
                                meleePos, v, 0.08f, 2.0f, 0.40f,
                                0.32f, 0.72f,
                                new Color(0.12f, 0.09f, 0.14f, 0.74f), new Color(0.04f, 0.03f, 0.06f, 0f),
                                _smokeMat, true, false);
                        }
                        if (isRanged && onHit != null) onHit.Invoke();
                        return;
                    }
                    SpawnStyledBolt(
                        "pursuer_slash", fromPos, toPos, 20.5f, 1.35f, 0.28f,
                        new Color(0.78f, 0.10f, 0.18f, 0.96f), new Color(0.90f, 0.92f, 0.96f, 1.0f),
                        onHit);
                    return;
                }

                case 6: // #6 浮士德 (5-10 01:17 normal thin arrow / 03:13-03:14 empowered purple crit bolt)
                {
                    if (!empowered)
                    {
                        SpawnThinArrowBolt(
                            "faust_bolt", fromPos, toPos, 22.0f,
                            new Color(1.0f, 0.78f, 0.34f, 1.0f),
                            new Color(0.66f, 0.68f, 0.72f, 0.78f),
                            onHit);
                        return;
                    }
                    SpawnBillboardParticle(
                        fromPos + norm * 0.25f, norm * 0.55f, 0f, 2.2f, 0.18f,
                        0.50f, 0.10f,
                        new Color(0.96f, 0.80f, 1.0f, 1.0f), new Color(0.64f, 0.14f, 0.94f, 0f),
                        _softParticleMat, true, false);
                    SpawnStyledBolt(
                        "faust_purple", fromPos, toPos, 23.0f, 1.68f, 0.34f,
                        new Color(0.72f, 0.18f, 0.98f, 0.98f), new Color(0.96f, 0.84f, 1.0f, 1.0f),
                        onHit);
                    return;
                }

                case 8: // #8 爱国者 (14-20 02:56-02:58): fiery amber-orange & crimson halberd cleave
                {
                    SpawnBillboardParticle(
                        fromPos + norm * 0.20f, norm * 0.45f, 0f, 2.2f, 0.18f,
                        0.46f, 0.10f,
                        new Color(1.0f, 0.82f, 0.32f, 0.98f), new Color(0.94f, 0.24f, 0.08f, 0f),
                        _softParticleMat, true, false);
                    float flip = facingRight ? 0f : 180f;
                    SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(1.0f, 0.54f, 0.14f), 1.32f, 0.26f);
                    SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(0.96f, 0.22f, 0.12f), 0.92f, 0.20f);
                    SpawnStyledQuadFx(
                        _slashArcMat, meleePos + norm * 0.06f, Quaternion.Euler(58f, yaw - 90f, 0f), false,
                        0.24f, new Vector3(1.38f, 1.38f, 1f), new Vector3(1.92f, 1.92f, 1f),
                        facingRight ? -50f : 50f, facingRight ? 40f : -40f,
                        new Color(1.0f, 0.86f, 0.38f, 1.0f), new Color(0.96f, 0.24f, 0.08f, 0f));
                    SpawnStyledQuadFx(
                        _slashArcMat, meleePos, Quaternion.identity, true,
                        0.20f, new Vector3(1.12f, 1.12f, 1f), new Vector3(1.56f, 1.56f, 1f),
                        flip - 30f, flip + 26f,
                        new Color(1.0f, 0.40f, 0.14f, 0.95f), new Color(0.72f, 0.10f, 0.06f, 0f));
                    SpawnStyledQuadFx(
                        _spikeBurstMat, meleePos, Quaternion.identity, true,
                        0.22f, new Vector3(0.55f, 0.55f, 1f), new Vector3(1.32f, 1.32f, 1f),
                        -14f, 18f,
                        new Color(1.0f, 0.96f, 0.62f, 1.0f), new Color(0.98f, 0.32f, 0.08f, 0f));
                    for (int i = 0; i < 7; i++)
                    {
                        bool gold = (i % 2 == 0);
                        Vector3 v = new Vector3(Random.Range(-1.8f, 1.8f), Random.Range(0.35f, 1.8f), Random.Range(-1.8f, 1.8f));
                        SpawnBillboardParticle(
                            meleePos, v, -3.6f, 1.8f, 0.26f,
                            0.14f, 0.02f,
                            gold ? new Color(1.0f, 0.92f, 0.44f, 1f) : new Color(0.98f, 0.30f, 0.10f, 1f),
                            new Color(0.75f, 0.10f, 0.04f, 0f),
                            _softParticleMat, true, false);
                    }
                    return;
                }

                case 15: // #15 杜卡雷 (14-20 02:08-02:10): crimson-black concentric sigil orb
                {
                    SpawnStyledQuadFx(
                        _darkOrbMat, fromPos + norm * 0.22f, Quaternion.identity, true,
                        0.20f, new Vector3(0.42f, 0.42f, 1f), new Vector3(0.72f, 0.72f, 1f),
                        0f, 40f,
                        new Color(0.94f, 0.12f, 0.20f, 0.98f), new Color(0.36f, 0.02f, 0.06f, 0f));
                    SpawnOrbBolt("duqarael_blood", fromPos, toPos, 17.5f, 0.54f, new Color(0.92f, 0.10f, 0.18f, 1.0f), onHit);
                    return;
                }

                case 48: // #48 伦蒂尼姆城防自行炮 (11-11 01:58-01:59): violet-magenta beam/mortar shot
                {
                    Vector3 muzzlePos = fromPos + norm * 0.28f;
                    SpawnBillboardParticle(
                        muzzlePos, norm * 0.45f, 0f, 2.2f, 0.16f,
                        0.40f, 0.09f,
                        new Color(1.0f, 0.88f, 1.0f, 0.98f), new Color(0.84f, 0.26f, 0.98f, 0f),
                        _softParticleMat, true, false);
                    SpawnBillboardParticle(
                        muzzlePos, Vector3.up * 0.35f, 0.1f, 2.0f, 0.32f,
                        0.26f, 0.56f,
                        new Color(0.82f, 0.70f, 0.90f, 0.58f), new Color(0.36f, 0.24f, 0.44f, 0f),
                        _smokeMat, true, false);
                    SpawnStyledBolt(
                        "self_cannon_shot", fromPos, toPos, 21.0f, 1.48f, 0.28f,
                        new Color(0.84f, 0.28f, 0.96f, 0.96f), new Color(1.0f, 0.94f, 1.0f, 1.0f),
                        onHit);
                    return;
                }

                case 49: // #49 蒸汽战车 (11-11 01:55-01:59): metallic ram / overdrive fiery red-orange steam ram
                {
                    if (!empowered)
                    {
                        SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(0.95f, 0.76f, 0.38f), 0.92f, 0.22f);
                        SpawnStyledQuadFx(
                            _spikeBurstMat, meleePos, Quaternion.identity, true,
                            0.20f, new Vector3(0.46f, 0.46f, 1f), new Vector3(1.02f, 1.02f, 1f),
                            -12f, 16f,
                            new Color(1.0f, 0.92f, 0.66f, 0.96f), new Color(0.86f, 0.56f, 0.18f, 0f));
                        for (int i = 0; i < 2; i++)
                        {
                            Vector3 v = new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(0.35f, 0.95f), Random.Range(-0.6f, 0.6f));
                            SpawnBillboardParticle(
                                fromPos, v, 0.12f, 2.0f, 0.36f,
                                0.24f, 0.54f,
                                new Color(0.90f, 0.90f, 0.92f, 0.58f), new Color(0.60f, 0.60f, 0.64f, 0f),
                                _smokeMat, true, false);
                        }
                        for (int i = 0; i < 4; i++)
                        {
                            Vector3 v = new Vector3(Random.Range(-1.4f, 1.4f), Random.Range(0.25f, 1.3f), Random.Range(-1.4f, 1.4f));
                            SpawnBillboardParticle(
                                meleePos, v, -3.2f, 2.0f, 0.20f,
                                0.10f, 0.02f,
                                new Color(1.0f, 0.88f, 0.52f, 1f), new Color(0.84f, 0.48f, 0.12f, 0f),
                                _softParticleMat, true, false);
                        }
                        return;
                    }
                    // Overdrive empowered ram
                    float flip = facingRight ? 0f : 180f;
                    SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(1.0f, 0.42f, 0.12f), 1.34f, 0.26f);
                    SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(1.0f, 0.78f, 0.26f), 0.92f, 0.20f);
                    SpawnStyledQuadFx(
                        _slashArcMat, meleePos, Quaternion.identity, true,
                        0.22f, new Vector3(1.12f, 1.12f, 1f), new Vector3(1.58f, 1.58f, 1f),
                        flip - 30f, flip + 26f,
                        new Color(1.0f, 0.46f, 0.12f, 0.98f), new Color(0.84f, 0.14f, 0.04f, 0f));
                    for (int i = 0; i < 3; i++)
                    {
                        bool hot = (i % 2 == 0);
                        Vector3 v = new Vector3(Random.Range(-0.85f, 0.85f), Random.Range(0.45f, 1.25f), Random.Range(-0.85f, 0.85f));
                        SpawnBillboardParticle(
                            fromPos, v, 0.14f, 1.9f, 0.46f,
                            0.30f, 0.72f,
                            hot ? new Color(1.0f, 0.38f, 0.10f, 0.66f) : new Color(0.24f, 0.18f, 0.16f, 0.64f),
                            new Color(0.10f, 0.08f, 0.08f, 0f),
                            _smokeMat, true, false);
                    }
                    for (int i = 0; i < 7; i++)
                    {
                        Vector3 v = new Vector3(Random.Range(-1.7f, 1.7f), Random.Range(0.35f, 1.7f), Random.Range(-1.7f, 1.7f));
                        SpawnBillboardParticle(
                            meleePos, v, -3.5f, 1.8f, 0.26f,
                            0.13f, 0.02f,
                            new Color(1.0f, 0.82f, 0.34f, 1f), new Color(0.96f, 0.24f, 0.06f, 0f),
                            _softParticleMat, true, false);
                    }
                    return;
                }

                case 39: // #39 深池伙友影刃 (9-18 02:13-02:19): bold royal-violet / deep-purple crescent slash
                {
                    float flip = facingRight ? 0f : 180f;
                    SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(0.60f, 0.20f, 1.0f), 1.08f, 0.24f);
                    SpawnStyledQuadFx(
                        _slashArcMat, meleePos + norm * 0.04f, Quaternion.Euler(58f, yaw - 90f, 0f), false,
                        0.23f, new Vector3(1.15f, 1.15f, 1f), new Vector3(1.58f, 1.58f, 1f),
                        facingRight ? -46f : 46f, facingRight ? 36f : -36f,
                        new Color(0.64f, 0.22f, 1.0f, 1.0f), new Color(0.32f, 0.08f, 0.72f, 0f));
                    SpawnStyledQuadFx(
                        _slashArcMat, meleePos, Quaternion.identity, true,
                        0.20f, new Vector3(0.92f, 0.92f, 1f), new Vector3(1.28f, 1.28f, 1f),
                        flip - 26f, flip + 24f,
                        new Color(0.98f, 0.76f, 1.0f, 0.96f), new Color(0.62f, 0.18f, 0.98f, 0f));
                    SpawnStyledQuadFx(
                        _spikeBurstMat, meleePos, Quaternion.identity, true,
                        0.20f, new Vector3(0.42f, 0.42f, 1f), new Vector3(0.95f, 0.95f, 1f),
                        -12f, 16f,
                        new Color(0.96f, 0.84f, 1.0f, 0.96f), new Color(0.56f, 0.16f, 0.94f, 0f));
                    for (int i = 0; i < 5; i++)
                    {
                        bool white = (i % 2 == 0);
                        Vector3 v = new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(0.25f, 1.4f), Random.Range(-1.5f, 1.5f));
                        SpawnBillboardParticle(
                            meleePos, v, -3.4f, 1.9f, 0.23f,
                            0.12f, 0.02f,
                            white ? new Color(0.96f, 0.86f, 1.0f, 1f) : new Color(0.64f, 0.24f, 1.0f, 1f),
                            new Color(0.34f, 0.08f, 0.72f, 0f),
                            _softParticleMat, true, false);
                    }
                    return;
                }

                case 40: // #40 深池伙友卫队 (9-18 02:19-02:20): refraction shimmer + white-orange-violet halberd strike
                {
                    float flip = facingRight ? 0f : 180f;
                    SpawnBillboardParticle(
                        fromPos + norm * 0.16f, Vector3.up * 0.2f, 0f, 2.0f, 0.18f,
                        0.38f, 0.10f,
                        new Color(0.62f, 0.18f, 0.56f, 0.72f), new Color(0.28f, 0.08f, 0.42f, 0f),
                        _softParticleMat, true, false);
                    SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(0.76f, 0.36f, 0.96f), 0.98f, 0.22f);
                    SpawnStyledQuadFx(
                        _slashArcMat, meleePos, Quaternion.identity, true,
                        0.20f, new Vector3(0.92f, 0.92f, 1f), new Vector3(1.32f, 1.32f, 1f),
                        flip - 26f, flip + 22f,
                        new Color(1.0f, 0.76f, 0.48f, 0.96f), new Color(0.76f, 0.32f, 0.94f, 0f));
                    SpawnStyledQuadFx(
                        _spikeBurstMat, meleePos, Quaternion.identity, true,
                        0.20f, new Vector3(0.46f, 0.46f, 1f), new Vector3(1.06f, 1.06f, 1f),
                        -12f, 16f,
                        new Color(1.0f, 0.96f, 0.88f, 1.0f), new Color(0.98f, 0.42f, 0.18f, 0f));
                    for (int i = 0; i < 5; i++)
                    {
                        bool violet = (i % 2 == 1);
                        Vector3 v = new Vector3(Random.Range(-1.4f, 1.4f), Random.Range(0.25f, 1.3f), Random.Range(-1.4f, 1.4f));
                        SpawnBillboardParticle(
                            meleePos, v, -3.2f, 1.9f, 0.22f,
                            0.11f, 0.02f,
                            violet ? new Color(0.84f, 0.56f, 1.0f, 1f) : new Color(1.0f, 0.68f, 0.28f, 1f),
                            new Color(0.56f, 0.16f, 0.42f, 0f),
                            _softParticleMat, true, false);
                    }
                    return;
                }

                case 41: // #41 深池逐火精锐护卫 (FC-EX-8 04:41, 05:21-05:23): blazing violet-magenta flame greatsword slash
                {
                    float flip = facingRight ? 0f : 180f;
                    SpawnBillboardParticle(
                        fromPos + norm * 0.18f, norm * 0.45f, 0f, 2.2f, 0.16f,
                        0.40f, 0.08f,
                        new Color(0.96f, 0.36f, 0.96f, 0.96f), new Color(0.58f, 0.08f, 0.78f, 0f),
                        _softParticleMat, true, false);
                    SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(0.86f, 0.22f, 0.98f), 1.24f, 0.26f);
                    SpawnStyledQuadFx(
                        _slashArcMat, meleePos + norm * 0.05f, Quaternion.Euler(58f, yaw - 90f, 0f), false,
                        0.25f, new Vector3(1.28f, 1.28f, 1f), new Vector3(1.76f, 1.76f, 1f),
                        facingRight ? -48f : 48f, facingRight ? 38f : -38f,
                        new Color(0.90f, 0.26f, 1.0f, 1.0f), new Color(0.48f, 0.08f, 0.72f, 0f));
                    SpawnStyledQuadFx(
                        _slashArcMat, meleePos, Quaternion.identity, true,
                        0.22f, new Vector3(1.04f, 1.04f, 1f), new Vector3(1.44f, 1.44f, 1f),
                        flip - 30f, flip + 26f,
                        new Color(1.0f, 0.62f, 0.96f, 0.95f), new Color(0.76f, 0.16f, 0.92f, 0f));
                    for (int i = 0; i < 2; i++)
                    {
                        Vector3 v = new Vector3(Random.Range(-0.7f, 0.7f), Random.Range(0.4f, 1.05f), Random.Range(-0.7f, 0.7f));
                        SpawnBillboardParticle(
                            meleePos, v, 0.12f, 2.0f, 0.40f,
                            0.28f, 0.62f,
                            new Color(0.74f, 0.18f, 0.78f, 0.62f), new Color(0.24f, 0.06f, 0.34f, 0f),
                            _smokeMat, true, false);
                    }
                    for (int i = 0; i < 6; i++)
                    {
                        Vector3 v = new Vector3(Random.Range(-1.7f, 1.7f), Random.Range(0.35f, 1.7f), Random.Range(-1.7f, 1.7f));
                        SpawnBillboardParticle(
                            meleePos, v, -3.4f, 1.8f, 0.26f,
                            0.13f, 0.02f,
                            new Color(0.98f, 0.48f, 1.0f, 1f), new Color(0.58f, 0.10f, 0.84f, 0f),
                            _softParticleMat, true, false);
                    }
                    return;
                }

                case 43: // #43 “领袖” Eblana (FC-EX-8 05:06, 06:20-06:25): P1 crimson-purple / P2 electric blue-violet flame lance
                {
                    if (!empowered)
                    {
                        SpawnImpactRing(fromPos - Vector3.up * 0.40f, new Color(0.84f, 0.64f, 1.0f, 0.86f), 0.92f, 0.24f);
                        SpawnStyledBolt(
                            "eblana_flame", fromPos, toPos, 19.0f, 1.42f, 0.28f,
                            new Color(0.86f, 0.16f, 0.72f, 0.96f), new Color(1.0f, 0.86f, 1.0f, 1.0f),
                            onHit);
                        return;
                    }
                    SpawnBillboardParticle(
                        fromPos + norm * 0.22f, norm * 0.45f, 0f, 2.2f, 0.18f,
                        0.48f, 0.10f,
                        new Color(0.88f, 0.94f, 1.0f, 1.0f), new Color(0.46f, 0.34f, 1.0f, 0f),
                        _softParticleMat, true, false);
                    SpawnStyledBolt(
                        "eblana_flame_p2", fromPos, toPos, 20.5f, 1.62f, 0.30f,
                        new Color(0.46f, 0.34f, 1.0f, 0.98f), new Color(0.88f, 0.94f, 1.0f, 1.0f),
                        onHit);
                    return;
                }

                case 46: // #46 访问团持盾者 (RS-7 01:36, 02:01-02:02): shield glint + compact white-yellow/blue hit
                {
                    SpawnBillboardParticle(
                        fromPos + Vector3.up * 0.1f, Vector3.zero, 0f, 2.0f, 0.18f,
                        0.36f, 0.10f,
                        new Color(0.72f, 0.94f, 1.0f, 0.74f), new Color(0.44f, 0.82f, 0.98f, 0f),
                        _softParticleMat, true, false);
                    SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(0.78f, 0.92f, 1.0f), 0.72f, 0.18f);
                    SpawnStyledQuadFx(
                        _spikeBurstMat, meleePos, Quaternion.identity, true,
                        0.18f, new Vector3(0.36f, 0.36f, 1f), new Vector3(0.82f, 0.82f, 1f),
                        -10f, 14f,
                        new Color(1.0f, 0.96f, 0.78f, 0.98f), new Color(0.62f, 0.88f, 1.0f, 0f));
                    for (int i = 0; i < 4; i++)
                    {
                        bool yellow = (i % 2 == 0);
                        Vector3 v = new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(0.2f, 1.1f), Random.Range(-1.2f, 1.2f));
                        SpawnBillboardParticle(
                            meleePos, v, -3.2f, 2.0f, 0.19f,
                            0.09f, 0.02f,
                            yellow ? new Color(1.0f, 0.94f, 0.62f, 1f) : new Color(0.72f, 0.92f, 1.0f, 1f),
                            new Color(0.48f, 0.76f, 0.94f, 0f),
                            _softParticleMat, true, false);
                    }
                    return;
                }

                case 47: // #47 访问团术师 (RS-7 01:41, 02:00-02:03): pale-cyan muzzle + violet-blue splash bolt
                {
                    SpawnBillboardParticle(
                        fromPos + norm * 0.24f, norm * 0.4f, 0f, 2.2f, 0.15f,
                        0.34f, 0.08f,
                        new Color(0.92f, 0.99f, 1.0f, 0.98f), new Color(0.46f, 0.44f, 1.0f, 0f),
                        _softParticleMat, true, false);
                    SpawnStyledBolt(
                        "visitor_caster", fromPos, toPos, 19.5f, 1.18f, 0.22f,
                        new Color(0.46f, 0.44f, 1.0f, 0.96f), new Color(0.84f, 0.98f, 1.0f, 1.0f),
                        onHit);
                    return;
                }

                case 29: // #29 富营养的收割者 (SV-EX-5 02:01-02:03): sharp cyan-white scythe crescent slash
                {
                    float flip = facingRight ? 0f : 180f;
                    SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(0.36f, 0.94f, 0.96f), 0.92f, 0.22f);
                    SpawnStyledQuadFx(
                        _slashArcMat, meleePos + norm * 0.04f, Quaternion.Euler(58f, yaw - 90f, 0f), false,
                        0.21f, new Vector3(1.12f, 1.12f, 1f), new Vector3(1.54f, 1.54f, 1f),
                        facingRight ? -46f : 46f, facingRight ? 36f : -36f,
                        new Color(0.46f, 0.96f, 0.98f, 1.0f), new Color(0.18f, 0.68f, 0.86f, 0f));
                    SpawnStyledQuadFx(
                        _slashArcMat, meleePos, Quaternion.identity, true,
                        0.18f, new Vector3(0.90f, 0.90f, 1f), new Vector3(1.24f, 1.24f, 1f),
                        flip - 26f, flip + 22f,
                        new Color(0.94f, 1.0f, 1.0f, 0.96f), new Color(0.32f, 0.90f, 0.96f, 0f));
                    SpawnStyledQuadFx(
                        _spikeBurstMat, meleePos, Quaternion.identity, true,
                        0.18f, new Vector3(0.40f, 0.40f, 1f), new Vector3(0.88f, 0.88f, 1f),
                        -12f, 16f,
                        new Color(0.92f, 1.0f, 1.0f, 0.96f), new Color(0.28f, 0.86f, 0.94f, 0f));
                    for (int i = 0; i < 5; i++)
                    {
                        Vector3 v = new Vector3(Random.Range(-1.4f, 1.4f), Random.Range(0.25f, 1.3f), Random.Range(-1.4f, 1.4f));
                        SpawnBillboardParticle(
                            meleePos, v, -3.2f, 1.9f, 0.22f,
                            0.11f, 0.02f,
                            new Color(0.84f, 1.0f, 1.0f, 1f), new Color(0.26f, 0.82f, 0.92f, 0f),
                            _softParticleMat, true, false);
                    }
                    return;
                }

                case 33: // #33 首言者 (SV-EX-5 01:47, 01:51-01:53): cyan-purple neural orb
                {
                    SpawnOrbBolt("first_to_talk", fromPos, toPos, 16.5f, 0.46f, new Color(0.44f, 0.82f, 0.96f, 1.0f), onHit);
                    return;
                }

                case 57: // #57 帝国炮火中枢先兆者 (R8-8 01:31-01:32): crimson lock-on crosshair + vertical laser
                {
                    SpawnArtilleryLockOnVfx(toPos - Vector3.up * 0.45f, 1.2f, 0.85f);
                    if (isRanged && onHit != null) onHit.Invoke();
                    return;
                }

                case 58: // #58 狂躁异质裂兽 (H16-4 04:16, 04:23, 05:20): massive twin crimson-black claw slashes
                {
                    float flip = facingRight ? 0f : 180f;
                    SpawnBillboardParticle(
                        fromPos + norm * 0.20f, Vector3.up * 0.25f, 0f, 2.0f, 0.20f,
                        0.52f, 0.14f,
                        new Color(0.96f, 0.14f, 0.18f, 0.92f), new Color(0.22f, 0.02f, 0.04f, 0f),
                        _softParticleMat, true, false);
                    SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(0.92f, 0.12f, 0.18f), 1.42f, 0.28f);
                    SpawnStyledQuadFx(
                        _clawCrossMat, meleePos, Quaternion.identity, true,
                        0.26f, new Vector3(1.22f, 1.22f, 1f), new Vector3(1.72f, 1.72f, 1f),
                        facingRight ? -18f : 18f, facingRight ? 12f : -12f,
                        new Color(0.96f, 0.16f, 0.20f, 1.0f), new Color(0.14f, 0.02f, 0.04f, 0f));
                    SpawnStyledQuadFx(
                        _slashArcMat, meleePos + norm * 0.05f, Quaternion.Euler(58f, yaw - 90f, 0f), false,
                        0.25f, new Vector3(1.35f, 1.35f, 1f), new Vector3(1.88f, 1.88f, 1f),
                        facingRight ? -50f : 50f, facingRight ? 38f : -38f,
                        new Color(0.26f, 0.04f, 0.06f, 0.96f), new Color(0.88f, 0.10f, 0.16f, 0f));
                    SpawnStyledQuadFx(
                        _spikeBurstMat, meleePos, Quaternion.identity, true,
                        0.20f, new Vector3(0.50f, 0.50f, 1f), new Vector3(1.18f, 1.18f, 1f),
                        flip - 14f, flip + 16f,
                        new Color(1.0f, 0.88f, 0.90f, 0.98f), new Color(0.90f, 0.10f, 0.16f, 0f));
                    for (int i = 0; i < 3; i++)
                    {
                        Vector3 v = new Vector3(Random.Range(-0.9f, 0.9f), Random.Range(0.3f, 1.0f), Random.Range(-0.9f, 0.9f));
                        SpawnBillboardParticle(
                            meleePos, v, 0.08f, 2.0f, 0.42f,
                            0.34f, 0.76f,
                            new Color(0.18f, 0.04f, 0.06f, 0.76f), new Color(0.06f, 0.02f, 0.03f, 0f),
                            _smokeMat, true, false);
                    }
                    for (int i = 0; i < 7; i++)
                    {
                        bool white = (i % 2 == 0);
                        Vector3 v = new Vector3(Random.Range(-1.8f, 1.8f), Random.Range(0.3f, 1.7f), Random.Range(-1.8f, 1.8f));
                        SpawnBillboardParticle(
                            meleePos, v, -3.5f, 1.8f, 0.26f,
                            0.13f, 0.02f,
                            white ? new Color(1.0f, 0.86f, 0.88f, 1f) : new Color(0.94f, 0.14f, 0.20f, 1f),
                            new Color(0.45f, 0.02f, 0.06f, 0f),
                            _softParticleMat, true, false);
                    }
                    return;
                }

                case 9: // #9 霜星 (6-16 00:53, 00:57): dark slate/charcoal ice spear with pale-cyan rim
                {
                    SpawnBillboardParticle(
                        fromPos + norm * 0.20f, norm * 0.35f, 0.08f, 2.0f, 0.28f,
                        0.26f, 0.54f,
                        new Color(0.80f, 0.96f, 1.0f, 0.62f), new Color(0.36f, 0.78f, 0.96f, 0f),
                        _smokeMat, true, false);
                    SpawnStyledBolt(
                        "frostnova_shard", fromPos, toPos, 19.0f, 1.32f, 0.25f,
                        new Color(0.18f, 0.24f, 0.30f, 0.96f), new Color(0.76f, 0.96f, 1.0f, 1.0f),
                        onHit);
                    return;
                }

                case 10: // #10 塔露拉 (JT8-2 02:37-02:53): melee blazing white-gold sword / ranged flame streak
                {
                    if (!isRanged || Vector3.Distance(fromPos, toPos) <= 1.35f)
                    {
                        float flip = facingRight ? 0f : 180f;
                        SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(1.0f, 0.64f, 0.14f), 1.28f, 0.24f);
                        SpawnStyledQuadFx(
                            _slashArcMat, meleePos + norm * 0.05f, Quaternion.Euler(58f, yaw - 90f, 0f), false,
                            0.24f, new Vector3(1.28f, 1.28f, 1f), new Vector3(1.78f, 1.78f, 1f),
                            facingRight ? -48f : 48f, facingRight ? 38f : -38f,
                            new Color(1.0f, 0.96f, 0.72f, 1.0f), new Color(1.0f, 0.38f, 0.08f, 0f));
                        SpawnStyledQuadFx(
                            _slashArcMat, meleePos, Quaternion.identity, true,
                            0.20f, new Vector3(1.02f, 1.02f, 1f), new Vector3(1.42f, 1.42f, 1f),
                            flip - 28f, flip + 24f,
                            new Color(1.0f, 0.56f, 0.12f, 0.96f), new Color(0.84f, 0.14f, 0.04f, 0f));
                        SpawnStyledQuadFx(
                            _spikeBurstMat, meleePos, Quaternion.identity, true,
                            0.22f, new Vector3(0.52f, 0.52f, 1f), new Vector3(1.24f, 1.24f, 1f),
                            -14f, 18f,
                            new Color(1.0f, 0.98f, 0.74f, 1.0f), new Color(0.98f, 0.38f, 0.08f, 0f));
                        for (int i = 0; i < 6; i++)
                        {
                            Vector3 v = new Vector3(Random.Range(-1.7f, 1.7f), Random.Range(0.3f, 1.7f), Random.Range(-1.7f, 1.7f));
                            SpawnBillboardParticle(
                                meleePos, v, -3.5f, 1.8f, 0.26f,
                                0.13f, 0.02f,
                                new Color(1.0f, 0.92f, 0.44f, 1f), new Color(0.96f, 0.24f, 0.06f, 0f),
                                _softParticleMat, true, false);
                        }
                        if (isRanged && onHit != null) onHit.Invoke();
                        return;
                    }
                    SpawnStyledBolt(
                        "talulah_flame", fromPos, toPos, 19.5f, 1.48f, 0.28f,
                        new Color(1.0f, 0.36f, 0.08f, 0.96f), new Color(1.0f, 0.96f, 0.64f, 1.0f),
                        onHit);
                    return;
                }

                case 59: // #59 不死的黑蛇 (JT8-3 02:31): fiery orange-red flame-wave slash
                {
                    if (!isRanged || Vector3.Distance(fromPos, toPos) <= 1.65f)
                    {
                        float flip = facingRight ? 0f : 180f;
                        SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(0.98f, 0.32f, 0.08f), 1.32f, 0.26f);
                        SpawnStyledQuadFx(
                            _slashArcMat, meleePos + norm * 0.05f, Quaternion.Euler(58f, yaw - 90f, 0f), false,
                            0.25f, new Vector3(1.32f, 1.32f, 1f), new Vector3(1.84f, 1.84f, 1f),
                            facingRight ? -50f : 50f, facingRight ? 38f : -38f,
                            new Color(1.0f, 0.42f, 0.10f, 1.0f), new Color(0.66f, 0.08f, 0.04f, 0f));
                        SpawnStyledQuadFx(
                            _slashArcMat, meleePos, Quaternion.identity, true,
                            0.22f, new Vector3(1.06f, 1.06f, 1f), new Vector3(1.46f, 1.46f, 1f),
                            flip - 28f, flip + 24f,
                            new Color(1.0f, 0.88f, 0.40f, 0.95f), new Color(0.92f, 0.22f, 0.06f, 0f));
                        for (int i = 0; i < 6; i++)
                        {
                            Vector3 v = new Vector3(Random.Range(-1.7f, 1.7f), Random.Range(0.3f, 1.7f), Random.Range(-1.7f, 1.7f));
                            SpawnBillboardParticle(
                                meleePos, v, -3.5f, 1.8f, 0.26f,
                                0.13f, 0.02f,
                                new Color(1.0f, 0.82f, 0.34f, 1f), new Color(0.88f, 0.16f, 0.04f, 0f),
                                _softParticleMat, true, false);
                        }
                        if (isRanged && onHit != null) onHit.Invoke();
                        return;
                    }
                    SpawnStyledBolt(
                        "blacksnake_wave", fromPos, toPos, 19.5f, 1.52f, 0.30f,
                        new Color(0.96f, 0.24f, 0.08f, 0.98f), new Color(1.0f, 0.92f, 0.56f, 1.0f),
                        onHit);
                    return;
                }

                case 50: // #50 最后的蒸汽骑士 (11-20 02:22, 02:43, 03:11): heavy pale-gold pilebunker shockwave
                {
                    float flip = facingRight ? 0f : 180f;
                    SpawnImpactRing(toPos - Vector3.up * 0.42f, empowered ? new Color(0.96f, 0.18f, 0.20f) : new Color(1.0f, 0.90f, 0.58f), 1.48f, 0.28f);
                    SpawnStyledQuadFx(
                        _slashArcMat, meleePos, Quaternion.identity, true,
                        0.24f, new Vector3(1.18f, 1.18f, 1f), new Vector3(1.68f, 1.68f, 1f),
                        flip - 30f, flip + 26f,
                        empowered ? new Color(1.0f, 0.34f, 0.22f, 0.98f) : new Color(1.0f, 0.94f, 0.72f, 0.96f),
                        empowered ? new Color(0.42f, 0.08f, 0.28f, 0f) : new Color(0.86f, 0.72f, 0.42f, 0f));
                    SpawnStyledQuadFx(
                        _spikeBurstMat, meleePos, Quaternion.identity, true,
                        0.22f, new Vector3(0.56f, 0.56f, 1f), new Vector3(1.36f, 1.36f, 1f),
                        -14f, 18f,
                        new Color(1.0f, 0.96f, 0.76f, 1.0f), empowered ? new Color(0.96f, 0.18f, 0.18f, 0f) : new Color(0.92f, 0.72f, 0.32f, 0f));
                    for (int i = 0; i < 3; i++)
                    {
                        Vector3 v = new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(0.4f, 1.1f), Random.Range(-0.8f, 0.8f));
                        SpawnBillboardParticle(
                            meleePos, v, 0.12f, 2.0f, 0.42f,
                            0.30f, 0.68f,
                            new Color(0.92f, 0.92f, 0.94f, 0.62f), new Color(0.60f, 0.60f, 0.64f, 0f),
                            _smokeMat, true, false);
                    }
                    if (empowered)
                    {
                        for (int i = 0; i < 5; i++)
                        {
                            bool blue = (i % 2 == 0);
                            Vector3 v = new Vector3(Random.Range(-1.7f, 1.7f), Random.Range(0.35f, 1.7f), Random.Range(-1.7f, 1.7f));
                            SpawnBillboardParticle(
                                meleePos, v, -3.4f, 1.8f, 0.28f,
                                0.13f, 0.02f,
                                blue ? new Color(0.42f, 0.86f, 1.0f, 1f) : new Color(1.0f, 0.26f, 0.20f, 1f),
                                new Color(0.28f, 0.10f, 0.34f, 0f),
                                _softParticleMat, true, false);
                        }
                    }
                    return;
                }

                case 63: // #63 克丽斯腾 (CW-10 02:39, 02:58): glowing fiery orange-gold solar orb
                {
                    SpawnBillboardParticle(
                        fromPos + norm * 0.24f, norm * 0.4f, 0f, 2.2f, 0.16f,
                        0.40f, 0.09f,
                        new Color(1.0f, 0.94f, 0.62f, 0.98f), new Color(1.0f, 0.50f, 0.10f, 0f),
                        _softParticleMat, true, false);
                    SpawnSolarOrbBolt(
                        "kristen_solar", fromPos, toPos, 17.5f, 0.48f,
                        new Color(1.0f, 0.54f, 0.10f, 0.92f), new Color(1.0f, 0.95f, 0.68f, 1.0f),
                        onHit);
                    return;
                }

                case 24: // #24 自在 (WR-10 01:43, 02:14, 02:29): teal-jade & black-ink dragon orb
                {
                    SpawnBillboardParticle(
                        fromPos + norm * 0.18f, Vector3.up * 0.25f, 0.10f, 2.0f, 0.30f,
                        0.28f, 0.58f,
                        new Color(0.18f, 0.68f, 0.68f, 0.66f), new Color(0.06f, 0.12f, 0.16f, 0f),
                        _smokeMat, true, false);
                    SpawnOrbBolt("zizai_ink", fromPos, toPos, 17.5f, 0.50f, new Color(0.28f, 0.88f, 0.86f, 1.0f), onHit);
                    return;
                }

                case 16: // #16 曼弗雷德 (10-17 01:34, 02:27): P1 crimson hand strike / P2 ink-black dash
                {
                    if (!empowered)
                    {
                        SpawnStyledQuadFx(
                            _darkOrbMat, fromPos + norm * 0.20f, Quaternion.identity, true,
                            0.18f, new Vector3(0.36f, 0.36f, 1f), new Vector3(0.60f, 0.60f, 1f),
                            0f, 35f,
                            new Color(0.94f, 0.14f, 0.20f, 0.98f), new Color(0.40f, 0.02f, 0.06f, 0f));
                        SpawnStyledBolt(
                            "manfred_p1", fromPos, toPos, 20.5f, 1.25f, 0.24f,
                            new Color(0.86f, 0.10f, 0.18f, 0.96f), new Color(1.0f, 0.84f, 0.86f, 1.0f),
                            onHit);
                        return;
                    }
                    SpawnStyledBolt(
                        "manfred_p2", fromPos, toPos, 23.0f, 1.65f, 0.30f,
                        new Color(0.10f, 0.06f, 0.10f, 0.98f), new Color(0.96f, 0.98f, 1.0f, 1.0f),
                        onHit);
                    return;
                }

                case 25: // #25 祟 (HS-9 02:15, 03:45): P1 gold-ink / P2 twin crimson-gold arcs
                {
                    float flip = facingRight ? 0f : 180f;
                    if (!empowered)
                    {
                        SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(0.98f, 0.78f, 0.28f), 1.32f, 0.26f);
                        SpawnStyledQuadFx(
                            _slashArcMat, meleePos, Quaternion.identity, true,
                            0.24f, new Vector3(1.18f, 1.18f, 1f), new Vector3(1.66f, 1.66f, 1f),
                            flip - 30f, flip + 26f,
                            new Color(1.0f, 0.84f, 0.34f, 0.98f), new Color(0.14f, 0.10f, 0.12f, 0f));
                        for (int i = 0; i < 3; i++)
                        {
                            Vector3 v = new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(0.3f, 1.0f), Random.Range(-0.8f, 0.8f));
                            SpawnBillboardParticle(
                                meleePos, v, 0.08f, 2.0f, 0.40f,
                                0.32f, 0.70f,
                                new Color(0.14f, 0.10f, 0.12f, 0.78f), new Color(0.06f, 0.04f, 0.06f, 0f),
                                _smokeMat, true, false);
                        }
                        return;
                    }
                    SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(0.94f, 0.16f, 0.20f), 1.48f, 0.28f);
                    SpawnStyledQuadFx(
                        _slashArcMat, meleePos + norm * 0.05f, Quaternion.Euler(58f, yaw - 90f, 0f), false,
                        0.26f, new Vector3(1.32f, 1.32f, 1f), new Vector3(1.88f, 1.88f, 1f),
                        facingRight ? -52f : 52f, facingRight ? 40f : -40f,
                        new Color(1.0f, 0.82f, 0.32f, 1.0f), new Color(0.92f, 0.14f, 0.18f, 0f));
                    SpawnStyledQuadFx(
                        _slashArcMat, meleePos, Quaternion.identity, true,
                        0.22f, new Vector3(1.12f, 1.12f, 1f), new Vector3(1.56f, 1.56f, 1f),
                        flip - 34f, flip + 28f,
                        new Color(0.96f, 0.20f, 0.24f, 0.96f), new Color(0.12f, 0.06f, 0.08f, 0f));
                    SpawnStyledQuadFx(
                        _spikeBurstMat, meleePos, Quaternion.identity, true,
                        0.22f, new Vector3(0.55f, 0.55f, 1f), new Vector3(1.32f, 1.32f, 1f),
                        -14f, 18f,
                        new Color(1.0f, 0.94f, 0.58f, 1.0f), new Color(0.90f, 0.14f, 0.18f, 0f));
                    return;
                }

                case 34: // #34 盐风主教 (SV-9 01:07, 01:40): golden-amber & pale-blue neural beam
                {
                    SpawnBillboardParticle(
                        fromPos + norm * 0.25f, norm * 0.45f, 0f, 2.2f, 0.16f,
                        0.42f, 0.09f,
                        new Color(0.88f, 0.98f, 1.0f, 0.98f), new Color(1.0f, 0.78f, 0.28f, 0f),
                        _softParticleMat, true, false);
                    SpawnStyledBolt(
                        "quintus_beam", fromPos, toPos, 22.0f, 1.65f, 0.28f,
                        new Color(1.0f, 0.78f, 0.28f, 0.96f), new Color(0.84f, 0.96f, 1.0f, 1.0f),
                        onHit);
                    return;
                }

                case 51: // #51 哈洛德 (RS-8 02:50, 03:27, 03:46): electric white-gold & ice-blue strike/shot
                {
                    if (!isRanged || Vector3.Distance(fromPos, toPos) <= 1.35f)
                    {
                        float flip = facingRight ? 0f : 180f;
                        SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(0.48f, 0.88f, 1.0f), 1.02f, 0.22f);
                        SpawnStyledQuadFx(
                            _slashArcMat, meleePos, Quaternion.identity, true,
                            0.20f, new Vector3(0.98f, 0.98f, 1f), new Vector3(1.38f, 1.38f, 1f),
                            flip - 26f, flip + 24f,
                            new Color(1.0f, 0.96f, 0.76f, 0.98f), new Color(0.44f, 0.84f, 1.0f, 0f));
                        if (isRanged && onHit != null) onHit.Invoke();
                        return;
                    }
                    SpawnStyledBolt(
                        "harold_arts", fromPos, toPos, 20.5f, 1.35f, 0.24f,
                        new Color(0.46f, 0.86f, 1.0f, 0.96f), new Color(1.0f, 0.96f, 0.78f, 1.0f),
                        onHit);
                    return;
                }

                case 60: // #60 最后的圣愚 (16-16 03:58-03:59, 05:49): pitch-black crimson-rimmed void sphere
                {
                    SpawnBillboardParticle(
                        fromPos + norm * 0.24f, norm * 0.4f, 0f, 2.2f, 0.16f,
                        0.40f, 0.09f,
                        new Color(1.0f, 0.28f, 0.32f, 0.98f), new Color(0.48f, 0.04f, 0.10f, 0f),
                        _softParticleMat, true, false);
                    SpawnOrbBolt("last_fool_void", fromPos, toPos, 17.0f, 0.56f, new Color(0.94f, 0.14f, 0.22f, 1.0f), onHit);
                    return;
                }

                case 3: // #3 复仇者 (5-3 02:06-02:12): white-gold blade / below-50% HP ignited crimson-orange flame blade
                {
                    float flip = facingRight ? 0f : 180f;
                    if (!empowered)
                    {
                        SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(0.98f, 0.90f, 0.64f), 0.92f, 0.20f);
                        SpawnStyledQuadFx(
                            _slashArcMat, meleePos, Quaternion.identity, true,
                            0.20f, new Vector3(0.96f, 0.96f, 1f), new Vector3(1.36f, 1.36f, 1f),
                            flip - 26f, flip + 24f,
                            new Color(1.0f, 0.98f, 0.88f, 0.96f), new Color(0.92f, 0.78f, 0.44f, 0f));
                        return;
                    }
                    SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(1.0f, 0.38f, 0.10f), 1.36f, 0.26f);
                    SpawnStyledQuadFx(
                        _slashArcMat, meleePos + norm * 0.05f, Quaternion.Euler(58f, yaw - 90f, 0f), false,
                        0.25f, new Vector3(1.28f, 1.28f, 1f), new Vector3(1.78f, 1.78f, 1f),
                        facingRight ? -50f : 50f, facingRight ? 38f : -38f,
                        new Color(1.0f, 0.42f, 0.10f, 1.0f), new Color(0.84f, 0.12f, 0.04f, 0f));
                    SpawnStyledQuadFx(
                        _slashArcMat, meleePos, Quaternion.identity, true,
                        0.22f, new Vector3(1.04f, 1.04f, 1f), new Vector3(1.46f, 1.46f, 1f),
                        flip - 30f, flip + 26f,
                        new Color(1.0f, 0.88f, 0.34f, 0.98f), new Color(0.96f, 0.22f, 0.06f, 0f));
                    for (int i = 0; i < 7; i++)
                    {
                        bool gold = (i % 2 == 0);
                        Vector3 v = new Vector3(Random.Range(-1.7f, 1.7f), Random.Range(0.35f, 1.8f), Random.Range(-1.7f, 1.7f));
                        SpawnBillboardParticle(
                            meleePos, v, -3.4f, 1.8f, 0.28f,
                            0.13f, 0.02f,
                            gold ? new Color(1.0f, 0.92f, 0.40f, 1f) : new Color(1.0f, 0.34f, 0.08f, 1f),
                            new Color(0.76f, 0.08f, 0.04f, 0f),
                            _softParticleMat, true, false);
                    }
                    return;
                }

                case 7: // #7 W (1-12 02:39-02:42): crimson-red white-core shot
                {
                    SpawnBillboardParticle(
                        fromPos + norm * 0.24f, norm * 0.45f, 0f, 2.2f, 0.15f,
                        0.38f, 0.08f,
                        new Color(1.0f, 0.56f, 0.22f, 0.98f), new Color(0.94f, 0.16f, 0.12f, 0f),
                        _softParticleMat, true, false);
                    SpawnStyledBolt(
                        "w_shot", fromPos, toPos, 21.0f, 1.18f, 0.22f,
                        new Color(0.96f, 0.18f, 0.16f, 0.98f), new Color(1.0f, 0.94f, 0.86f, 1.0f),
                        onHit);
                    return;
                }

                case 13: // #13 萨卡兹术师 (4-9 01:50-02:05): dark crimson-black staff glow + crimson Arts bolt
                {
                    SpawnBillboardParticle(
                        fromPos + norm * 0.22f, norm * 0.35f, 0f, 2.2f, 0.15f,
                        0.34f, 0.08f,
                        new Color(0.92f, 0.14f, 0.26f, 0.96f), new Color(0.24f, 0.04f, 0.08f, 0f),
                        _softParticleMat, true, false);
                    SpawnStyledBolt(
                        "sarkaz_caster", fromPos, toPos, 18.5f, 1.15f, 0.22f,
                        new Color(0.86f, 0.10f, 0.22f, 0.96f), new Color(1.0f, 0.78f, 0.84f, 1.0f),
                        onHit);
                    return;
                }

                case 14: // #14 萨卡兹恶咒者 (DM-EX-5 01:07-01:10): crimson-pink / white-core dual Arts lance
                {
                    SpawnBillboardParticle(
                        fromPos + norm * 0.24f, norm * 0.4f, 0f, 2.2f, 0.18f,
                        0.46f, 0.10f,
                        new Color(1.0f, 0.42f, 0.18f, 0.96f), new Color(0.86f, 0.10f, 0.28f, 0f),
                        _softParticleMat, true, false);
                    SpawnStyledBolt(
                        "grudgebearer_arts", fromPos, toPos, 19.5f, 1.38f, 0.26f,
                        new Color(0.96f, 0.18f, 0.42f, 0.98f), new Color(1.0f, 0.94f, 0.96f, 1.0f),
                        onHit);
                    return;
                }

                case 20: // #20 果腹 (OR-7 14:58-15:00): crisp curved crimson-red melee slash
                {
                    float flip = facingRight ? 0f : 180f;
                    SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(0.90f, 0.16f, 0.20f), 0.92f, 0.20f);
                    SpawnStyledQuadFx(
                        _slashArcMat, meleePos, Quaternion.identity, true,
                        0.20f, new Vector3(0.96f, 0.96f, 1f), new Vector3(1.36f, 1.36f, 1f),
                        flip - 26f, flip + 22f,
                        new Color(0.94f, 0.16f, 0.22f, 0.96f), new Color(0.52f, 0.06f, 0.10f, 0f));
                    SpawnStyledQuadFx(
                        _spikeBurstMat, meleePos, Quaternion.identity, true,
                        0.18f, new Vector3(0.38f, 0.38f, 1f), new Vector3(0.82f, 0.82f, 1f),
                        -12f, 14f,
                        new Color(1.0f, 0.86f, 0.88f, 0.98f), new Color(0.90f, 0.14f, 0.18f, 0f));
                    return;
                }

                case 23: // #23 清明 (IW-8 01:44-01:45): golden-white & warm amber Arts flash
                {
                    SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(1.0f, 0.78f, 0.28f), 1.02f, 0.22f);
                    SpawnStyledQuadFx(
                        _spikeBurstMat, meleePos, Quaternion.identity, true,
                        0.22f, new Vector3(0.46f, 0.46f, 1f), new Vector3(1.12f, 1.12f, 1f),
                        -14f, 18f,
                        new Color(1.0f, 0.96f, 0.72f, 1.0f), new Color(0.94f, 0.62f, 0.14f, 0f));
                    for (int i = 0; i < 2; i++)
                    {
                        Vector3 v = new Vector3(Random.Range(-0.7f, 0.7f), Random.Range(0.3f, 0.85f), Random.Range(-0.7f, 0.7f));
                        SpawnBillboardParticle(
                            meleePos, v, 0.08f, 2.0f, 0.36f,
                            0.26f, 0.56f,
                            new Color(0.88f, 0.74f, 0.40f, 0.64f), new Color(0.24f, 0.18f, 0.14f, 0f),
                            _smokeMat, true, false);
                    }
                    return;
                }

                case 31: // #31 引痕者 (SN-8 02:21, 02:38-02:41): violet-blue/ice-blue crescent melee arc
                {
                    float flip = facingRight ? 0f : 180f;
                    SpawnImpactRing(toPos - Vector3.up * 0.42f, empowered ? new Color(0.22f, 0.56f, 1.0f) : new Color(0.48f, 0.74f, 1.0f), 1.08f, 0.24f);
                    SpawnStyledQuadFx(
                        _slashArcMat, meleePos + norm * 0.04f, Quaternion.Euler(58f, yaw - 90f, 0f), false,
                        0.23f, new Vector3(1.12f, 1.12f, 1f), new Vector3(1.56f, 1.56f, 1f),
                        facingRight ? -46f : 46f, facingRight ? 36f : -36f,
                        new Color(0.56f, 0.62f, 1.0f, 0.96f), new Color(0.24f, 0.76f, 1.0f, 0f));
                    SpawnStyledQuadFx(
                        _slashArcMat, meleePos, Quaternion.identity, true,
                        0.20f, new Vector3(0.92f, 0.92f, 1f), new Vector3(1.28f, 1.28f, 1f),
                        flip - 26f, flip + 22f,
                        new Color(0.84f, 0.96f, 1.0f, 0.94f), new Color(0.42f, 0.52f, 0.98f, 0f));
                    if (empowered)
                    {
                        SpawnBillboardParticle(
                            fromPos, Vector3.up * 0.35f, 0.08f, 2.0f, 0.42f,
                            0.42f, 0.86f,
                            new Color(0.16f, 0.34f, 0.84f, 0.68f), new Color(0.06f, 0.14f, 0.38f, 0f),
                            _smokeMat, true, false);
                    }
                    return;
                }

                case 17: // #17 特雷西斯 (朝谒 BV1LE421P7jM 02:36-02:38): wide pitch-black & dark-crimson crescent slash
                {
                    float flip = facingRight ? 0f : 180f;
                    SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(0.86f, 0.08f, 0.16f), 1.32f, 0.28f);
                    SpawnStyledQuadFx(
                        _slashArcMat, meleePos + norm * 0.05f, Quaternion.Euler(58f, yaw - 90f, 0f), false,
                        0.26f, new Vector3(1.52f, 1.52f, 1f), new Vector3(2.12f, 2.12f, 1f),
                        facingRight ? -50f : 50f, facingRight ? 38f : -38f,
                        new Color(0.10f, 0.01f, 0.03f, 0.98f), new Color(0.68f, 0.04f, 0.10f, 0f));
                    SpawnStyledQuadFx(
                        _slashArcMat, meleePos, Quaternion.identity, true,
                        0.22f, new Vector3(1.24f, 1.24f, 1f), new Vector3(1.74f, 1.74f, 1f),
                        flip - 30f, flip + 24f,
                        new Color(0.96f, 0.16f, 0.22f, 0.96f), new Color(0.24f, 0.01f, 0.04f, 0f));
                    SpawnStyledQuadFx(
                        _spikeBurstMat, meleePos, Quaternion.identity, true,
                        0.22f, new Vector3(0.46f, 0.46f, 1f), new Vector3(1.16f, 1.16f, 1f),
                        -14f, 18f,
                        new Color(1.0f, 0.90f, 0.90f, 1.0f), new Color(0.94f, 0.14f, 0.20f, 0f));
                    for (int i = 0; i < 6; i++)
                    {
                        bool whiteHot = (i % 3 == 0);
                        Vector3 v = new Vector3(Random.Range(-1.7f, 1.7f), Random.Range(0.35f, 1.7f), Random.Range(-1.7f, 1.7f));
                        SpawnBillboardParticle(
                            meleePos, v, -3.5f, 1.8f, 0.28f,
                            0.13f, 0.02f,
                            whiteHot ? new Color(1.0f, 0.92f, 0.90f, 1f) : new Color(0.96f, 0.14f, 0.20f, 1f),
                            new Color(0.30f, 0.02f, 0.05f, 0f),
                            _softParticleMat, true, false);
                    }
                    return;
                }

                case 30: // #30 投嗣育母 (巢穴 BV1Ue4y1B7R2 01:20-01:23): parabolic cyan-blue biological egg orb
                {
                    SpawnOrbBolt(
                        "broodmother_egg", fromPos, toPos, 13.5f, 0.42f,
                        new Color(0.46f, 0.88f, 1.0f, 0.96f), onHit);
                    return;
                }

                case 32: // #32 掠海漂移体 (人之光辉 BV1Z14y1f7vR 06:48-06:53): orange-amber wing glint + corrosive globule
                {
                    SpawnBillboardParticle(
                        fromPos + norm * 0.18f, Vector3.zero, 0f, 0f, 0.16f,
                        0.32f, 0.06f,
                        new Color(1.0f, 0.72f, 0.28f, 0.95f), new Color(0.96f, 0.42f, 0.08f, 0f),
                        _softParticleMat, true, false);
                    SpawnSolarOrbBolt(
                        "skimmer_corrode", fromPos, toPos, 17.5f, 0.40f,
                        new Color(0.44f, 0.88f, 1.0f, 0.84f),
                        new Color(0.88f, 0.99f, 1.0f, 1.0f),
                        onHit);
                    return;
                }

                case 36: // #36 伊祖米克 (人之光辉 BV1Z14y1f7vR 04:49, 05:48-05:49): halo glint + electric cyan-violet beam
                {
                    SpawnImpactRing(fromPos - Vector3.up * 0.40f, new Color(0.62f, 0.95f, 1.0f, 0.85f), 0.92f, 0.22f);
                    SpawnStyledBolt(
                        "izumik_beam", fromPos, toPos, 21.5f, 1.55f, 0.28f,
                        new Color(0.56f, 0.52f, 1.0f, 0.96f),
                        new Color(0.76f, 0.98f, 1.0f, 1.0f),
                        onHit);
                    return;
                }

                case 61: // #61 迷迭香 (VEC-C BV1FTjxzaEKg 02:56, 03:20): strictly vertical tactical pillar slam (-90f)
                {
                    Vector3 pillarPos = toPos + Vector3.up * 0.88f;
                    if (empowered)
                    {
                        SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(0.96f, 0.14f, 0.22f), 1.42f, 0.30f);
                        SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(0.76f, 0.96f, 1.0f), 1.06f, 0.24f);
                        SpawnStyledQuadFx(
                            _boltStreakMat, pillarPos, Quaternion.identity, true,
                            0.30f, new Vector3(2.8f, 0.56f, 1f), new Vector3(3.0f, 0.46f, 1f),
                            -90f, -90f,
                            new Color(0.96f, 0.14f, 0.22f, 1.0f), new Color(0.16f, 0.02f, 0.04f, 0f));
                        SpawnStyledQuadFx(
                            _boltStreakMat, pillarPos, Quaternion.identity, true,
                            0.24f, new Vector3(2.6f, 0.22f, 1f), new Vector3(2.8f, 0.14f, 1f),
                            -90f, -90f,
                            new Color(1.0f, 0.92f, 0.94f, 0.96f), new Color(0.96f, 0.16f, 0.24f, 0f));
                        SpawnStyledQuadFx(
                            _spikeBurstMat, meleePos, Quaternion.identity, true,
                            0.26f, new Vector3(0.54f, 0.54f, 1f), new Vector3(1.38f, 1.38f, 1f),
                            -14f, 18f,
                            new Color(0.84f, 0.98f, 1.0f, 0.98f), new Color(0.96f, 0.16f, 0.22f, 0f));
                    }
                    else
                    {
                        SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(0.98f, 0.42f, 0.78f), 1.24f, 0.26f);
                        SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(1.0f, 0.92f, 0.96f), 0.88f, 0.20f);
                        SpawnStyledQuadFx(
                            _boltStreakMat, pillarPos, Quaternion.identity, true,
                            0.28f, new Vector3(2.8f, 0.56f, 1f), new Vector3(3.0f, 0.44f, 1f),
                            -90f, -90f,
                            new Color(0.42f, 0.40f, 0.46f, 0.96f), new Color(0.82f, 0.16f, 0.34f, 0f));
                        SpawnStyledQuadFx(
                            _spikeBurstMat, meleePos, Quaternion.identity, true,
                            0.24f, new Vector3(0.50f, 0.50f, 1f), new Vector3(1.26f, 1.26f, 1f),
                            -14f, 18f,
                            new Color(1.0f, 0.94f, 0.98f, 1.0f), new Color(0.96f, 0.34f, 0.74f, 0f));
                    }
                    return;
                }

                case 64: // #64 流泪小子 (BV17M4y147ch 00:13-00:14): rapid pale-gold jab + bright yellow stun spark burst
                {
                    SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(1.0f, 0.90f, 0.26f), 0.85f, 0.22f);
                    SpawnStyledQuadFx(
                        _boltStreakMat, Vector3.Lerp(fromPos, meleePos, 0.58f), Quaternion.Euler(50f, yaw - 90f, 0f), false,
                        0.16f, new Vector3(1.28f, 0.20f, 1f), new Vector3(1.62f, 0.08f, 1f),
                        0f, 0f,
                        new Color(1.0f, 0.96f, 0.72f, 1.0f), new Color(1.0f, 0.78f, 0.18f, 0f));
                    SpawnStyledQuadFx(
                        _spikeBurstMat, meleePos, Quaternion.identity, true,
                        0.22f, new Vector3(0.46f, 0.46f, 1f), new Vector3(1.10f, 1.10f, 1f),
                        -12f, 16f,
                        new Color(1.0f, 0.98f, 0.80f, 1.0f), new Color(1.0f, 0.82f, 0.16f, 0f));
                    for (int i = 0; i < 5; i++)
                    {
                        Vector3 v = new Vector3(Random.Range(-1.4f, 1.4f), Random.Range(0.3f, 1.4f), Random.Range(-1.4f, 1.4f));
                        SpawnBillboardParticle(
                            meleePos, v, -3.2f, 1.8f, 0.24f,
                            0.11f, 0.02f,
                            new Color(1.0f, 0.94f, 0.46f, 1f), new Color(1.0f, 0.72f, 0.10f, 0f),
                            _softParticleMat, true, false);
                    }
                    return;
                }

                case 65: // #65 高普尼克 (BV1gYBCBPEcA 06:29, 09:40): massive golden-teal haymaker + white-gray dust cloud
                {
                    float flip = facingRight ? 0f : 180f;
                    SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(0.86f, 0.98f, 1.0f), 1.65f, 0.34f);
                    SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(1.0f, 0.86f, 0.34f), 1.18f, 0.26f);
                    SpawnStyledQuadFx(
                        _slashArcMat, meleePos + norm * 0.05f, Quaternion.Euler(58f, yaw - 90f, 0f), false,
                        0.28f, new Vector3(1.36f, 1.36f, 1f), new Vector3(1.92f, 1.92f, 1f),
                        facingRight ? -48f : 48f, facingRight ? 38f : -38f,
                        new Color(0.88f, 0.98f, 0.92f, 0.98f), new Color(0.98f, 0.82f, 0.32f, 0f));
                    SpawnStyledQuadFx(
                        _slashArcMat, meleePos, Quaternion.identity, true,
                        0.24f, new Vector3(1.12f, 1.12f, 1f), new Vector3(1.58f, 1.58f, 1f),
                        flip - 26f, flip + 24f,
                        new Color(1.0f, 0.96f, 0.72f, 0.96f), new Color(0.56f, 0.96f, 0.96f, 0f));
                    SpawnBillboardParticle(
                        meleePos, Vector3.zero, 0f, 0f, 0.24f,
                        0.68f, 1.68f,
                        new Color(0.96f, 1.0f, 1.0f, 1.0f), new Color(1.0f, 0.86f, 0.36f, 0f),
                        _softParticleMat, true, false);
                    for (int i = 0; i < 4; i++)
                    {
                        Vector3 v = new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(0.25f, 1.1f), Random.Range(-1.2f, 1.2f));
                        SpawnBillboardParticle(
                            meleePos, v, 0.08f, 1.7f, 0.56f,
                            0.52f, 1.18f,
                            new Color(0.90f, 0.92f, 0.94f, 0.76f), new Color(0.76f, 0.80f, 0.84f, 0f),
                            _smokeMat, true, false);
                    }
                    for (int i = 0; i < 8; i++)
                    {
                        bool gold = (i % 2 == 0);
                        Vector3 v = new Vector3(Random.Range(-2.0f, 2.0f), Random.Range(0.4f, 1.9f), Random.Range(-2.0f, 2.0f));
                        SpawnBillboardParticle(
                            meleePos, v, -3.5f, 1.8f, 0.32f,
                            0.14f, 0.02f,
                            gold ? new Color(1.0f, 0.92f, 0.42f, 1f) : new Color(0.68f, 0.98f, 1.0f, 1f),
                            new Color(0.86f, 0.76f, 0.32f, 0f),
                            _softParticleMat, true, false);
                    }
                    return;
                }

                case 11: // #11 萨卡兹大剑手 (12-14.mp4): heavy broad silver-white / pale-gold greatsword cleave
                {
                    SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(0.95f, 0.92f, 0.78f), 1.15f, 0.26f);
                    float flip = facingRight ? 0f : 180f;
                    // Primary wide crescent greatsword cleave arc clearly in front of target standee
                    SpawnStyledQuadFx(
                        _slashArcMat, meleePos + norm * 0.05f, Quaternion.Euler(58f, yaw - 90f, 0f), false,
                        0.26f, new Vector3(1.35f, 1.35f, 1f), new Vector3(1.88f, 1.88f, 1f),
                        facingRight ? -48f : 48f, facingRight ? 36f : -36f,
                        new Color(1.0f, 0.99f, 0.94f, 1.0f), new Color(0.92f, 0.82f, 0.52f, 0f));
                    // Secondary crisp pale-gold crescent glint facing camera
                    SpawnStyledQuadFx(
                        _slashArcMat, meleePos, Quaternion.identity, true,
                        0.22f, new Vector3(1.18f, 1.18f, 1f), new Vector3(1.62f, 1.62f, 1f),
                        flip - 30f, flip + 24f,
                        new Color(1.0f, 0.92f, 0.65f, 0.95f), new Color(0.96f, 0.76f, 0.35f, 0f));
                    for (int i = 0; i < 6; i++)
                    {
                        Vector3 v = new Vector3(Random.Range(-1.8f, 1.8f), Random.Range(0.4f, 1.8f), Random.Range(-1.8f, 1.8f));
                        SpawnBillboardParticle(
                            meleePos, v, -3.8f, 1.8f, 0.26f,
                            0.14f, 0.02f,
                            new Color(1.0f, 0.96f, 0.78f, 1f), new Color(0.92f, 0.78f, 0.42f, 0f),
                            _softParticleMat, true, false);
                    }
                    return;
                }

                case 12: // #12 萨卡兹雇佣狙击手 (12-14.mp4): razor-thin crossbow arrow with thin gray trail
                {
                    SpawnThinArrowBolt(
                        "sarkaz_sniper", fromPos, toPos, 18.5f,
                        new Color(0.88f, 0.84f, 0.82f, 1.0f),
                        new Color(0.66f, 0.68f, 0.72f, 0.78f),
                        onHit);
                    return;
                }

                case 52: // #52 乌萨斯裂兽 (16-3.mp4): rapid savage twin-claw / fang golden-white X-flash
                {
                    SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(1.0f, 0.88f, 0.45f), 0.90f, 0.21f);
                    SpawnStyledQuadFx(
                        _clawCrossMat, meleePos, Quaternion.identity, true,
                        0.22f, new Vector3(0.92f, 0.92f, 1f), new Vector3(1.38f, 1.38f, 1f),
                        facingRight ? -18f : 18f, facingRight ? 10f : -10f,
                        new Color(1.0f, 0.97f, 0.68f, 1.0f), new Color(1.0f, 0.74f, 0.22f, 0f));
                    for (int i = 0; i < 5; i++)
                    {
                        Vector3 v = new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(0.25f, 1.4f), Random.Range(-1.5f, 1.5f));
                        SpawnBillboardParticle(
                            meleePos, v, -3.5f, 2.0f, 0.22f,
                            0.12f, 0.02f,
                            new Color(1.0f, 0.96f, 0.70f, 1f), new Color(0.98f, 0.68f, 0.18f, 0f),
                            _softParticleMat, true, false);
                    }
                    return;
                }

                case 53: // #53 乌萨斯突袭弩手 (16-3.mp4): razor-thin crossbow arrow with thin gray trail
                {
                    SpawnThinArrowBolt(
                        "ursus_bolt", fromPos, toPos, 19.0f,
                        new Color(0.92f, 0.90f, 0.84f, 1.0f),
                        new Color(0.66f, 0.68f, 0.72f, 0.78f),
                        onHit);
                    return;
                }

                case 44: // #44 访问团新兵 (rs-2.mp4): tight directional silver-steel bayonet thrust + compact parry glint
                {
                    SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(0.88f, 0.94f, 1.0f), 0.82f, 0.21f);
                    // Tight forward bayonet thrust streak clearly in front of standee
                    SpawnStyledQuadFx(
                        _boltStreakMat, meleePos - norm * 0.14f, Quaternion.Euler(50f, yaw - 90f, 0f), false,
                        0.20f, new Vector3(0.92f, 0.26f, 1f), new Vector3(1.38f, 0.14f, 1f),
                        0f, 0f,
                        new Color(0.96f, 0.98f, 1.0f, 1.0f), new Color(0.72f, 0.84f, 0.96f, 0f));
                    // Compact bayonet arc
                    SpawnStyledQuadFx(
                        _slashArcMat, meleePos, Quaternion.identity, true,
                        0.20f, new Vector3(0.78f, 0.78f, 1f), new Vector3(1.12f, 1.12f, 1f),
                        facingRight ? -24f : 156f, facingRight ? 18f : 198f,
                        new Color(0.96f, 0.98f, 1.0f, 0.95f), new Color(0.78f, 0.86f, 0.94f, 0f));
                    for (int i = 0; i < 4; i++)
                    {
                        Vector3 v = (norm * Random.Range(0.4f, 1.4f)) + new Vector3(Random.Range(-1.0f, 1.0f), Random.Range(0.2f, 1.1f), Random.Range(-1.0f, 1.0f));
                        SpawnBillboardParticle(
                            meleePos, v, -3.2f, 2.0f, 0.22f,
                            0.11f, 0.02f,
                            new Color(0.96f, 0.98f, 1.0f, 1f), new Color(0.70f, 0.82f, 0.92f, 0f),
                            _softParticleMat, true, false);
                    }
                    return;
                }

                case 45: // #45 访问团强攻手 (rs-2.mp4): razor-thin long-range arrow with thin gray trail
                {
                    SpawnThinArrowBolt(
                        "visitor_snipe", fromPos, toPos, 20.5f,
                        new Color(0.90f, 0.93f, 0.96f, 1.0f),
                        new Color(0.66f, 0.68f, 0.72f, 0.78f),
                        onHit);
                    return;
                }

                case 27: // #27 富营养的爬行者: subtle cyan-crimson spine pop on melee contact
                {
                    SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(0.28f, 0.86f, 1.0f), 0.75f, 0.20f);
                    SpawnStyledQuadFx(
                        _spikeBurstMat, toPos, Quaternion.identity, true,
                        0.20f, new Vector3(0.45f, 0.45f, 1f), new Vector3(0.92f, 0.92f, 1f),
                        -12f, 16f,
                        new Color(0.32f, 0.90f, 1.0f, 0.92f), new Color(0.95f, 0.24f, 0.30f, 0f));
                    return;
                }

                case 28: // #28 富营养的穿刺者 (SVex3.mp4): super-fast electric-cyan & crimson piercing lance
                {
                    SpawnBillboardParticle(
                        fromPos + norm * 0.25f, norm * 0.6f, 0f, 2.2f, 0.14f,
                        0.36f, 0.08f,
                        new Color(0.34f, 0.94f, 1.0f, 0.96f), new Color(0.94f, 0.20f, 0.28f, 0f),
                        _softParticleMat, true, false);
                    SpawnStyledBolt(
                        "seaborn_impaler", fromPos, toPos, 21.5f, 1.52f, 0.27f,
                        new Color(0.92f, 0.16f, 0.24f, 0.95f), new Color(0.32f, 0.95f, 1.0f, 1.0f),
                        onHit);
                    return;
                }

                case 38: // #38 深池侦察兵 (9-19.mp4): crisp dark-violet / magenta shadow-dagger slash
                {
                    SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(0.72f, 0.32f, 1.0f), 0.95f, 0.22f);
                    float flip = facingRight ? 0f : 180f;
                    SpawnStyledQuadFx(
                        _slashArcMat, meleePos + norm * 0.04f, Quaternion.Euler(58f, yaw - 90f, 0f), false,
                        0.21f, new Vector3(1.05f, 1.05f, 1f), new Vector3(1.48f, 1.48f, 1f),
                        facingRight ? -42f : 42f, facingRight ? 34f : -34f,
                        new Color(0.84f, 0.46f, 1.0f, 1.0f), new Color(0.46f, 0.14f, 0.85f, 0f));
                    SpawnStyledQuadFx(
                        _slashArcMat, meleePos, Quaternion.identity, true,
                        0.18f, new Vector3(0.85f, 0.85f, 1f), new Vector3(1.22f, 1.22f, 1f),
                        flip - 26f, flip + 22f,
                        new Color(0.98f, 0.78f, 1.0f, 0.92f), new Color(0.72f, 0.26f, 0.98f, 0f));
                    for (int i = 0; i < 5; i++)
                    {
                        Vector3 v = new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(0.3f, 1.5f), Random.Range(-1.5f, 1.5f));
                        SpawnBillboardParticle(
                            meleePos, v, -3.5f, 2.0f, 0.23f,
                            0.12f, 0.02f,
                            new Color(0.90f, 0.54f, 1.0f, 1f), new Color(0.55f, 0.16f, 0.88f, 0f),
                            _softParticleMat, true, false);
                    }
                    return;
                }

                case 42: // #42 蔓德拉 (9-19.mp4): pure radiant gold stone-arts strike + sandy stone dust puffs
                {
                    SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(1.0f, 0.84f, 0.24f), 1.25f, 0.28f);
                    SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(1.0f, 0.94f, 0.62f), 0.85f, 0.22f);
                    SpawnStyledQuadFx(
                        _spikeBurstMat, meleePos, Quaternion.identity, true,
                        0.26f, new Vector3(0.72f, 0.72f, 1f), new Vector3(1.42f, 1.42f, 1f),
                        -14f, 18f,
                        new Color(1.0f, 0.88f, 0.34f, 0.98f), new Color(0.92f, 0.56f, 0.08f, 0f));
                    SpawnStyledQuadFx(
                        _slashArcMat, meleePos, Quaternion.identity, true,
                        0.22f, new Vector3(0.95f, 0.95f, 1f), new Vector3(1.45f, 1.45f, 1f),
                        facingRight ? -32f : 148f, facingRight ? 28f : 208f,
                        new Color(1.0f, 0.96f, 0.66f, 0.95f), new Color(0.96f, 0.68f, 0.16f, 0f));
                    for (int i = 0; i < 4; i++)
                    {
                        Vector3 v = new Vector3(Random.Range(-1.0f, 1.0f), Random.Range(0.4f, 1.2f), Random.Range(-1.0f, 1.0f));
                        SpawnBillboardParticle(
                            toPos, v, 0.15f, 2.0f, 0.38f,
                            0.30f, 0.68f,
                            new Color(0.42f, 0.36f, 0.28f, 0.66f), new Color(0.24f, 0.20f, 0.16f, 0f),
                            _smokeMat, true, false);
                    }
                    for (int i = 0; i < 6; i++)
                    {
                        Vector3 v = new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(0.4f, 1.7f), Random.Range(-1.6f, 1.6f));
                        bool pale = (i % 2 == 0);
                        SpawnBillboardParticle(
                            meleePos, v, -3.5f, 1.9f, 0.26f,
                            0.13f, 0.02f,
                            pale ? new Color(1.0f, 0.98f, 0.72f, 1f) : new Color(1.0f, 0.84f, 0.26f, 1f),
                            new Color(0.92f, 0.54f, 0.10f, 0f),
                            _softParticleMat, true, false);
                    }
                    return;
                }

                case 18: // #18 言省 (iwex6.mp4): warm pale-ivory & antique-bronze ink-scroll arc
                {
                    SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(0.82f, 0.92f, 0.78f), 0.90f, 0.22f);
                    float flip = facingRight ? 0f : 180f;
                    SpawnStyledQuadFx(
                        _slashArcMat, meleePos, Quaternion.identity, true,
                        0.20f, new Vector3(0.88f, 0.88f, 1f), new Vector3(1.28f, 1.28f, 1f),
                        flip - 28f, flip + 26f,
                        new Color(0.98f, 0.92f, 0.70f, 0.95f), new Color(0.76f, 0.68f, 0.44f, 0f));
                    for (int i = 0; i < 4; i++)
                    {
                        Vector3 v = new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(0.25f, 1.2f), Random.Range(-1.2f, 1.2f));
                        SpawnBillboardParticle(
                            meleePos, v, -3.2f, 2.0f, 0.22f,
                            0.11f, 0.02f,
                            new Color(0.98f, 0.92f, 0.68f, 1f), new Color(0.74f, 0.64f, 0.36f, 0f),
                            _softParticleMat, true, false);
                    }
                    return;
                }

                case 21: // #21 新硎 (iwex6.mp4): 4-stack 断刃 blazing amber-gold & fiery crimson-ink halberd cleave
                {
                    float s0 = empowered ? 1.55f : 1.15f;
                    float s1 = empowered ? 2.15f : 1.55f;
                    float dur = empowered ? 0.28f : 0.22f;
                    SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(1.0f, 0.78f, 0.24f), empowered ? 1.45f : 1.05f, 0.26f);
                    if (empowered) SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(0.98f, 0.32f, 0.14f), 0.98f, 0.20f);
                    float flip = facingRight ? 0f : 180f;
                    // Primary molten-gold sweeping halberd cleave
                    SpawnStyledQuadFx(
                        _slashArcMat, meleePos + norm * 0.06f, Quaternion.Euler(58f, yaw - 90f, 0f), false,
                        dur, new Vector3(s0, s0, 1f), new Vector3(s1, s1, 1f),
                        facingRight ? -52f : 52f, facingRight ? 40f : -40f,
                        new Color(1.0f, 0.92f, 0.44f, 1.0f), new Color(0.98f, 0.34f, 0.12f, 0f));
                    // Secondary crimson-amber edge glint
                    SpawnStyledQuadFx(
                        _slashArcMat, meleePos, Quaternion.identity, true,
                        dur * 0.85f, new Vector3(s0 * 0.82f, s0 * 0.82f, 1f), new Vector3(s1 * 0.85f, s1 * 0.85f, 1f),
                        flip - 34f, flip + 26f,
                        empowered ? new Color(1.0f, 0.44f, 0.16f, 0.95f) : new Color(1.0f, 0.84f, 0.38f, 0.88f),
                        new Color(0.75f, 0.18f, 0.06f, 0f));
                    if (empowered)
                    {
                        for (int i = 0; i < 3; i++)
                        {
                            Vector3 v = new Vector3(Random.Range(-0.9f, 0.9f), Random.Range(0.4f, 1.1f), Random.Range(-0.9f, 0.9f));
                            SpawnBillboardParticle(
                                toPos, v, 0.1f, 2.2f, 0.34f,
                                0.28f, 0.62f,
                                new Color(0.18f, 0.14f, 0.14f, 0.62f), new Color(0.10f, 0.08f, 0.08f, 0f),
                                _smokeMat, true, false);
                        }
                    }
                    int sparks = empowered ? 8 : 5;
                    for (int i = 0; i < sparks; i++)
                    {
                        Vector3 v = new Vector3(Random.Range(-1.9f, 1.9f), Random.Range(0.4f, 1.9f), Random.Range(-1.9f, 1.9f));
                        bool hotRed = empowered && (i % 2 == 1);
                        SpawnBillboardParticle(
                            meleePos, v, -3.8f, 1.8f, 0.26f,
                            empowered ? 0.15f : 0.11f, 0.02f,
                            hotRed ? new Color(1.0f, 0.48f, 0.18f, 1f) : new Color(1.0f, 0.94f, 0.50f, 1f),
                            new Color(0.95f, 0.28f, 0.06f, 0f),
                            _softParticleMat, true, false);
                    }
                    return;
                }

                case 921: // #921 铁矛头: sleek pale-ivory & dark-ink calligraphic dart thrust
                {
                    SpawnImpactRing(toPos - Vector3.up * 0.42f, new Color(0.94f, 0.88f, 0.66f), 0.72f, 0.18f);
                    SpawnStyledQuadFx(
                        _boltStreakMat, meleePos - norm * 0.12f, Quaternion.Euler(50f, yaw - 90f, 0f), false,
                        0.18f, new Vector3(0.85f, 0.22f, 1f), new Vector3(1.28f, 0.10f, 1f),
                        0f, 0f,
                        new Color(0.98f, 0.94f, 0.76f, 1.0f), new Color(0.24f, 0.20f, 0.22f, 0f));
                    return;
                }

                case 26: // #26 岁相 (iwex8.mp4): blazing molten-gold & crimson calligraphic energy lance
                {
                    SpawnBillboardParticle(
                        fromPos + norm * 0.35f, norm * 0.7f, 0f, 2.2f, 0.18f,
                        0.55f, 0.12f,
                        new Color(1.0f, 0.95f, 0.62f, 0.98f), new Color(0.98f, 0.36f, 0.10f, 0f),
                        _softParticleMat, true, false);
                    SpawnStyledBolt(
                        "sui_lance", fromPos, toPos, 19.5f, 1.65f, 0.32f,
                        new Color(1.0f, 0.38f, 0.12f, 0.96f), new Color(1.0f, 0.96f, 0.68f, 1.0f),
                        onHit);
                    return;
                }
            }

            if (isRanged)
            {
                SpawnRangedShot(fromPos, toPos, fallbackColor, false, onHit);
            }
            else
            {
                SpawnSlashEffect(toPos, facingRight, fallbackColor);
            }
        }

        public void SpawnRangedShot(Vector3 from, Vector3 to, Color color, bool lobbed, System.Action onHit)
        {
            EnsureAssets();
            var go = new GameObject("ProjectileVFX");
            go.transform.SetParent(transform, false);
            go.transform.position = from;
            go.transform.localScale = lobbed ? new Vector3(0.24f, 0.24f, 0.24f) : new Vector3(0.18f, 0.13f, 0.38f);
            go.AddComponent<MeshFilter>().sharedMesh = _sphereMesh;
            var mat = new Material(_glowMat) { color = color * 1.4f };
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;

            float dist = Mathf.Max(0.5f, Vector3.Distance(from, to));
            _projectiles.Add(new ProjectileFx
            {
                Tr = go.transform,
                StartPos = from,
                TargetPos = to,
                Progress = 0f,
                Speed = (lobbed ? 8.5f : 14f) / dist,
                Lobbed = lobbed,
                Color = color,
                OnHit = onHit,
            });
        }

        public void SpawnImpactRing(Vector3 pos, Color color, float maxRadius = 1.6f, float duration = 0.28f)
        {
            EnsureAssets();
            var go = new GameObject("ImpactRingVFX");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(pos.x, 0.05f, pos.z);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = Vector3.one * 0.20f;
            go.AddComponent<MeshFilter>().sharedMesh = _quadMesh;
            var mat = new Material(_ringMat);
            var ringCol = new Color(color.r, color.g, color.b, 0.85f);
            mat.SetColor("_BaseColor", ringCol);
            mat.color = ringCol;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;

            _rings.Add(new RingFx
            {
                Tr = go.transform,
                Age = 0f,
                Duration = Mathf.Max(0.08f, duration),
                MaxRadius = Mathf.Max(0.35f, maxRadius),
            });
        }

        public void SpawnSlashEffect(Vector3 targetPos, bool facingRight, Color color)
        {
            EnsureAssets();
            SpawnImpactRing(targetPos, color, 0.72f, 0.20f);
            Vector3 hitCamOffset = Camera.main != null
                ? (-Camera.main.transform.forward * 0.30f)
                : new Vector3(0f, 0.14f, -0.24f);
            Vector3 pos = targetPos + hitCamOffset;
            float flip = facingRight ? 0f : 180f;
            SpawnStyledQuadFx(
                _slashArcMat, pos, Quaternion.Euler(0f, flip, 0f), true,
                0.18f, new Vector3(0.58f, 0.58f, 1f), new Vector3(0.96f, 0.96f, 1f),
                facingRight ? -42f : 42f, facingRight ? 38f : -38f,
                new Color(color.r, color.g, color.b, 0.94f), new Color(color.r, color.g, color.b, 0f));
            SpawnBillboardParticle(
                pos, Vector3.zero, 0f, 0f, 0.14f,
                0.18f, 0.46f,
                new Color(1f, 0.97f, 0.86f, 0.85f), new Color(color.r, color.g, color.b, 0f),
                _softParticleMat, true, false);
        }

        public void SpawnLinkBeam(Vector3 startWorld, Vector3 endWorld, Color color, float duration = 0.45f)
        {
            EnsureAssets();
            Vector3 mid = (startWorld + endWorld) * 0.5f;
            float len = Mathf.Max(0.15f, Vector3.Distance(startWorld, endWorld));
            var go = new GameObject("LinkBeamVFX");
            go.transform.SetParent(transform, false);
            go.transform.position = mid;
            go.transform.LookAt(endWorld);
            go.transform.Rotate(90f, 0f, 0f);
            go.transform.localScale = new Vector3(0.08f, len, 1f);
            go.AddComponent<MeshFilter>().sharedMesh = _quadMesh;
            var mat = new Material(_glowMat) { color = color };
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;

            _lines.Add(new LineFx { Tr = go.transform, Age = 0f, Duration = Mathf.Max(0.08f, duration) });
        }

        public void SyncZoneMarker(string id, Vector3 worldPos, float radius, Color color, bool ringOnly = false)
        {
            EnsureAssets();
            if (!_zoneMarkers.TryGetValue(id, out var go) || go == null)
            {
                go = new GameObject($"Zone_{id}");
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = _quadMesh;
                var mat = new Material(ringOnly ? _ringMat : _discMat);
                mat.SetColor("_BaseColor", color);
                mat.color = color;
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;
                _zoneMarkers[id] = go;
            }
            go.SetActive(true);
            go.transform.position = new Vector3(worldPos.x, 0.04f, worldPos.z);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            float diam = Mathf.Max(0.5f, radius * 2f);
            go.transform.localScale = new Vector3(diam, diam, 1f);
            var r = go.GetComponent<MeshRenderer>();
            if (r != null && r.sharedMaterial != null)
            {
                r.sharedMaterial.SetColor("_BaseColor", color);
                r.sharedMaterial.color = color;
            }
        }

        public void ClearAllZones()
        {
            foreach (var kv in _zoneMarkers)
            {
                if (kv.Value != null) Destroy(kv.Value);
            }
            _zoneMarkers.Clear();
            UpdatePoisonOverlay(0f, ArknightsArenaBuilder.ArenaWidth, 0f, ArknightsArenaBuilder.ArenaHeight, false);
        }

        public void ClearTemporaryVfx()
        {
            foreach (var p in _projectiles) if (p.Tr != null) Destroy(p.Tr.gameObject);
            _projectiles.Clear();
            foreach (var r in _rings) if (r.Tr != null) Destroy(r.Tr.gameObject);
            _rings.Clear();
            foreach (var l in _lines) if (l.Tr != null) Destroy(l.Tr.gameObject);
            _lines.Clear();
            foreach (var s in _styledSlashes) if (s.Tr != null) Destroy(s.Tr.gameObject);
            _styledSlashes.Clear();
            foreach (var b in _styledBolts) if (b.Root != null) Destroy(b.Root.gameObject);
            _styledBolts.Clear();
            foreach (var kv in _evokerFireballs) if (kv.Value.Root != null) Destroy(kv.Value.Root.gameObject);
            _evokerFireballs.Clear();
            foreach (var pt in _particles) if (pt.Tr != null) Destroy(pt.Tr.gameObject);
            _particles.Clear();
            foreach (var sm in _starMerges) DestroyStarMergeFx(sm);
            _starMerges.Clear();
            ClearAllZones();
        }

        private void DestroyStarMergeFx(StarMergeFx sm)
        {
            if (sm == null) return;
            foreach (var a in sm.Absorbed) if (a != null) Destroy(a.gameObject);
            sm.Absorbed.Clear();
            foreach (var b in sm.Beams) if (b != null) Destroy(b.gameObject);
            sm.Beams.Clear();
            if (sm.SuctionRing != null) Destroy(sm.SuctionRing.gameObject);
            if (sm.LightPillarCore != null) Destroy(sm.LightPillarCore.gameObject);
            if (sm.LightPillarGlow != null) Destroy(sm.LightPillarGlow.gameObject);
        }

        public void SpawnStarMergeVfx(List<SpineUnitActor> absorbedActors, SpineUnitActor targetActor, int newStar)
        {
            EnsureAssets();
            Vector3 dst = targetActor != null ? targetActor.transform.position : Vector3.zero;
            bool isGold = newStar >= 3;
            Color coreCol = isGold ? new Color(1.00f, 0.96f, 0.78f, 1f) : new Color(0.84f, 0.99f, 1.00f, 1f);
            Color accCol = isGold ? new Color(1.00f, 0.78f, 0.16f, 1f) : new Color(0.24f, 0.88f, 1.00f, 1f);

            var fx = new StarMergeFx
            {
                Target = targetActor,
                FallbackTargetPos = dst,
                NewStar = newStar,
                CoreColor = coreCol,
                AccentColor = accCol,
                PullDuration = 0.36f,
                TotalDuration = 0.98f,
            };

            if (absorbedActors != null)
            {
                foreach (var a in absorbedActors)
                {
                    if (a == null) continue;
                    a.PrepareForMergeAbsorption();
                    fx.Absorbed.Add(a);
                    fx.StartPositions.Add(a.transform.position);
                    fx.StartScales.Add(a.transform.localScale);

                    var beamGo = new GameObject("MergeBeam");
                    beamGo.transform.SetParent(transform, false);
                    beamGo.AddComponent<MeshFilter>().sharedMesh = _quadMesh;
                    var br = beamGo.AddComponent<MeshRenderer>();
                    br.sharedMaterial = _softParticleMat;
                    var mpb = new MaterialPropertyBlock();
                    mpb.SetColor(BaseColorId, accCol);
                    mpb.SetColor(ColorId, accCol);
                    br.SetPropertyBlock(mpb);
                    fx.Beams.Add(beamGo.transform);
                    fx.BeamRends.Add(br);
                    fx.BeamMpbs.Add(mpb);
                }
            }

            // Contracting ground vortex ring
            var ringGo = new GameObject("MergeSuctionRing");
            ringGo.transform.SetParent(transform, false);
            ringGo.transform.position = dst + new Vector3(0f, 0.06f, 0f);
            ringGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            float startR = isGold ? 3.4f : 2.6f;
            ringGo.transform.localScale = new Vector3(startR, startR, 1f);
            ringGo.AddComponent<MeshFilter>().sharedMesh = _quadMesh;
            var rr = ringGo.AddComponent<MeshRenderer>();
            rr.sharedMaterial = _ringMat;
            var rmpb = new MaterialPropertyBlock();
            rmpb.SetColor(BaseColorId, accCol);
            rmpb.SetColor(ColorId, accCol);
            rr.SetPropertyBlock(rmpb);
            fx.SuctionRing = ringGo.transform;
            fx.SuctionRingRend = rr;
            fx.SuctionRingMpb = rmpb;

            _starMerges.Add(fx);
        }

        public void UpdatePoisonOverlay(float minArenaX, float maxArenaX, float minArenaY, float maxArenaY, bool active)
        {
            EnsureAssets();
            if (!active)
            {
                for (int i = 0; i < 4; i++)
                {
                    if (_poisonBands[i] != null) _poisonBands[i].SetActive(false);
                }
                return;
            }

            float w = ArknightsArenaBuilder.ArenaWidth;
            float h = ArknightsArenaBuilder.ArenaHeight;
            minArenaX = Mathf.Clamp(minArenaX, 0f, w);
            maxArenaX = Mathf.Clamp(maxArenaX, minArenaX, w);
            minArenaY = Mathf.Clamp(minArenaY, 0f, h);
            maxArenaY = Mathf.Clamp(maxArenaY, minArenaY, h);

            // Convert arenaY bounds to worldZ: worldZ = h - arenaY
            float zMin = h - maxArenaY;
            float zMax = h - minArenaY;

            // Left strip: x in [0..minArenaX], full Z
            PlacePoisonBand(0, minArenaX * 0.5f, h * 0.5f, minArenaX, h);
            // Right strip: x in [maxArenaX..w], full Z
            PlacePoisonBand(1, (maxArenaX + w) * 0.5f, h * 0.5f, w - maxArenaX, h);
            // Top/Far strip: z in [zMax..h], center X span
            float centerW = Mathf.Max(0f, maxArenaX - minArenaX);
            float centerX = (minArenaX + maxArenaX) * 0.5f;
            PlacePoisonBand(2, centerX, (zMax + h) * 0.5f, centerW, h - zMax);
            // Bottom/Near strip: z in [0..zMin], center X span
            PlacePoisonBand(3, centerX, zMin * 0.5f, centerW, zMin);
        }

        private void PlacePoisonBand(int idx, float cx, float cz, float width, float depth)
        {
            if (width <= 0.02f || depth <= 0.02f)
            {
                if (_poisonBands[idx] != null) _poisonBands[idx].SetActive(false);
                return;
            }
            if (_poisonBands[idx] == null)
            {
                var go = new GameObject($"PoisonBand_{idx}");
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = _quadMesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = _poisonMat;
                _poisonBands[idx] = go;
            }
            var band = _poisonBands[idx];
            band.SetActive(true);
            band.transform.position = new Vector3(cx, 0.055f, cz);
            band.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            band.transform.localScale = new Vector3(width, depth, 1f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                var p = _projectiles[i];
                p.Progress += dt * p.Speed;
                if (p.Progress >= 1f)
                {
                    if (p.OnHit != null) p.OnHit.Invoke();
                    SpawnImpactRing(p.TargetPos, p.Color, p.Lobbed ? 1.15f : 0.65f, 0.24f);
                    if (p.Tr != null) Destroy(p.Tr.gameObject);
                    _projectiles.RemoveAt(i);
                }
                else if (p.Tr != null)
                {
                    Vector3 pos = Vector3.Lerp(p.StartPos, p.TargetPos, p.Progress);
                    if (p.Lobbed) pos.y += Mathf.Sin(p.Progress * Mathf.PI) * 1.7f;
                    p.Tr.position = pos;
                    Vector3 dir = p.TargetPos - p.StartPos;
                    if (dir.sqrMagnitude > 0.01f) p.Tr.rotation = Quaternion.LookRotation(dir);
                }
            }

            for (int i = _rings.Count - 1; i >= 0; i--)
            {
                var r = _rings[i];
                r.Age += dt;
                float t = Mathf.Clamp01(r.Age / r.Duration);
                if (t >= 1f)
                {
                    if (r.Tr != null) Destroy(r.Tr.gameObject);
                    _rings.RemoveAt(i);
                }
                else if (r.Tr != null)
                {
                    float s = Mathf.Lerp(0.20f, r.MaxRadius, t);
                    r.Tr.localScale = new Vector3(s, r.Tr.localScale.y > 0.1f && r.Tr.rotation.eulerAngles.x < 45f ? 0.11f * (1f - t) : s, 1f);
                }
            }

            for (int i = _lines.Count - 1; i >= 0; i--)
            {
                var l = _lines[i];
                l.Age += dt;
                if (l.Age >= l.Duration)
                {
                    if (l.Tr != null) Destroy(l.Tr.gameObject);
                    _lines.RemoveAt(i);
                }
                else if (l.Tr != null)
                {
                    float w = Mathf.Lerp(0.09f, 0.015f, l.Age / l.Duration);
                    l.Tr.localScale = new Vector3(w, l.Tr.localScale.y, 1f);
                }
            }

            Camera camRef = Camera.main;

            // Update styled per-unit ranged bolts
            for (int i = _styledBolts.Count - 1; i >= 0; i--)
            {
                var b = _styledBolts[i];
                b.Progress += dt * b.Speed;
                if (b.Progress >= 1f || b.Root == null)
                {
                    if (b.OnHit != null) b.OnHit.Invoke();
                    SpawnStyledBoltImpact(b);
                    if (b.Root != null) Destroy(b.Root.gameObject);
                    _styledBolts.RemoveAt(i);
                    continue;
                }

                Vector3 pos = Vector3.Lerp(b.StartPos, b.TargetPos, b.Progress);
                if (b.StyleKey == "broodmother_egg")
                    pos.y += Mathf.Sin(b.Progress * Mathf.PI) * 0.90f;
                b.Root.position = pos;
                if (b.IsSolarOrb)
                {
                    if (camRef != null)
                        b.Root.rotation = camRef.transform.rotation;
                    b.TrailTimer += dt;
                    if (b.TrailTimer >= 0.024f)
                    {
                        b.TrailTimer = 0f;
                        SpawnBillboardParticle(
                            pos + new Vector3(Random.Range(-0.07f, 0.07f), Random.Range(-0.06f, 0.06f), Random.Range(-0.07f, 0.07f)),
                            Vector3.up * 0.26f, 0f, 2.6f, 0.20f,
                            0.24f, 0.04f,
                            new Color(1.0f, 0.84f, 0.30f, 0.86f), new Color(1.0f, 0.44f, 0.08f, 0f),
                            _softParticleMat, true, false);
                    }
                    continue;
                }
                if (b.IsVacuole)
                {
                    Vector3 arcPos = pos;
                    arcPos.y += Mathf.Sin(b.Progress * Mathf.PI) * 0.85f;
                    b.Root.position = arcPos;
                    if (camRef != null)
                        b.Root.rotation = camRef.transform.rotation * Quaternion.Euler(0f, 0f, b.Progress * 180f);
                    b.TrailTimer += dt;
                    if (b.TrailTimer >= 0.030f)
                    {
                        b.TrailTimer = 0f;
                        SpawnBillboardParticle(
                            arcPos + new Vector3(Random.Range(-0.07f, 0.07f), Random.Range(-0.05f, 0.05f), Random.Range(-0.07f, 0.07f)),
                            Vector3.down * 0.35f, -1.2f, 1.6f, 0.26f,
                            0.16f, 0.03f,
                            new Color(0.46f, 1.0f, 0.72f, 0.85f), new Color(0.22f, 0.78f, 0.56f, 0f),
                            _softParticleMat, true, false);
                    }
                    continue;
                }
                if (b.IsDarkOrb)
                {
                    if (camRef != null)
                        b.Root.rotation = camRef.transform.rotation * Quaternion.Euler(0f, 0f, b.Progress * 260f);
                    b.TrailTimer += dt;
                    if (b.TrailTimer >= 0.026f)
                    {
                        b.TrailTimer = 0f;
                        Color c0 = b.CoreColor;
                        c0.a = 0.55f;
                        Color c1 = new Color(0.06f, 0.03f, 0.08f, 0f);
                        SpawnBillboardParticle(
                            pos + new Vector3(Random.Range(-0.08f, 0.08f), Random.Range(-0.06f, 0.06f), Random.Range(-0.08f, 0.08f)),
                            Vector3.up * 0.24f, 0f, 2.2f, 0.28f,
                            0.28f, 0.52f,
                            c0, c1,
                            _smokeMat, true, false);
                    }
                    continue;
                }
                if (b.IsCoin)
                {
                    if (camRef != null)
                        b.Root.rotation = camRef.transform.rotation * Quaternion.Euler(0f, 0f, b.Progress * -420f);
                    b.TrailTimer += dt;
                    if (b.TrailTimer >= 0.022f)
                    {
                        b.TrailTimer = 0f;
                        SpawnBillboardParticle(
                            pos + new Vector3(Random.Range(-0.08f, 0.08f), Random.Range(-0.06f, 0.06f), Random.Range(-0.08f, 0.08f)),
                            Vector3.up * 0.28f, 0f, 2.8f, 0.18f,
                            0.20f, 0.04f,
                            new Color(1.0f, 0.86f, 0.28f, 0.82f), new Color(0.98f, 0.56f, 0.10f, 0f),
                            _softParticleMat, true, false);
                    }
                    continue;
                }
                if (b.IsThinArrow)
                {
                    if (b.TrailQuad != null)
                    {
                        float flown = b.TotalDistance * b.Progress;
                        float trailLen = Mathf.Min(b.MaxTrailLength, flown);
                        b.TrailQuad.localScale = new Vector3(Mathf.Max(0.02f, trailLen), 0.042f, 1f);
                        b.TrailQuad.localPosition = new Vector3(-trailLen * 0.5f - b.ArrowLength * 0.34f, -0.005f, 0f);
                    }
                    continue;
                }
                b.TrailTimer += dt;
                if (b.TrailTimer >= 0.024f)
                {
                    b.TrailTimer = 0f;
                    Color trailStart = b.OuterColor;
                    trailStart.a = 0.72f;
                    Color trailEnd = b.OuterColor;
                    trailEnd.a = 0f;
                    SpawnBillboardParticle(
                        pos + new Vector3(Random.Range(-0.06f, 0.06f), Random.Range(-0.05f, 0.05f), Random.Range(-0.06f, 0.06f)),
                        Vector3.up * 0.25f, 0f, 3.0f, 0.16f,
                        b.StyleKey == "seaborn_impaler" ? 0.24f : (b.StyleKey == "faust_purple" || b.StyleKey == "patriot_spear" ? 0.30f : 0.17f), 0.03f,
                        trailStart, trailEnd,
                        _softParticleMat, true, false);
                    if (b.StyleKey == "faust_purple")
                    {
                        SpawnBillboardParticle(
                            pos + new Vector3(Random.Range(-0.07f, 0.07f), Random.Range(-0.06f, 0.06f), Random.Range(-0.07f, 0.07f)),
                            Vector3.up * 0.18f, 0f, 2.2f, 0.28f,
                            0.28f, 0.56f,
                            new Color(0.42f, 0.08f, 0.68f, 0.58f), new Color(0.14f, 0.02f, 0.26f, 0f),
                            _smokeMat, true, false);
                    }
                }
            }

            // Update styled melee slashes & spike bursts
            for (int i = _styledSlashes.Count - 1; i >= 0; i--)
            {
                var s = _styledSlashes[i];
                s.Age += dt;
                float t = Mathf.Clamp01(s.Age / s.Duration);
                if (t >= 1f || s.Tr == null)
                {
                    if (s.Tr != null) Destroy(s.Tr.gameObject);
                    _styledSlashes.RemoveAt(i);
                    continue;
                }

                float easeOut = 1f - (1f - t) * (1f - t);
                s.Tr.localScale = Vector3.Lerp(s.StartScale, s.EndScale, easeOut);
                float spinDeg = Mathf.Lerp(s.SpinStartDeg, s.SpinEndDeg, easeOut);
                if (s.FaceCamera && camRef != null)
                {
                    s.Tr.rotation = camRef.transform.rotation * Quaternion.Euler(0f, 0f, spinDeg);
                }
                else
                {
                    s.Tr.rotation = s.BaseRotation * Quaternion.Euler(0f, 0f, spinDeg);
                }

                Color c = Color.Lerp(s.StartColor, s.EndColor, t);
                if (s.Rend != null && s.Mpb != null)
                {
                    s.Mpb.SetColor(BaseColorId, c);
                    s.Mpb.SetColor(ColorId, c);
                    s.Rend.SetPropertyBlock(s.Mpb);
                }
            }

            // Update gliding Evoker fireballs + emit flame wisps, smoke puffs, and ember sparks
            _evokerRemoveScratch.Clear();
            Camera mainCam = Camera.main;
            foreach (var kv in _evokerFireballs)
            {
                var fb = kv.Value;
                if (fb.Root == null)
                {
                    _evokerRemoveScratch.Add(kv.Key);
                    continue;
                }
                fb.Age += dt;

                if (fb.Dissipating)
                {
                    fb.DissipateTimer -= dt;
                    float frac = Mathf.Clamp01(fb.DissipateTimer / 0.22f);
                    float dScale = fb.BaseScale * fb.TargetScale * frac;
                    if (fb.OrbQuad != null) fb.OrbQuad.localScale = Vector3.one * dScale;
                    UpdateFireballBillboardAndMpb(fb, frac, 0.9f * frac);
                    if (fb.DissipateTimer <= 0f)
                    {
                        Destroy(fb.Root.gameObject);
                        _evokerRemoveScratch.Add(kv.Key);
                    }
                    continue;
                }

                // Pop-in curve over first 0.18s: 0.35 -> 1.12 -> 1.0
                float pop = fb.Age < 0.08f
                    ? Mathf.Lerp(0.35f, 1.12f, fb.Age / 0.08f)
                    : (fb.Age < 0.18f ? Mathf.Lerp(1.12f, 1.0f, (fb.Age - 0.08f) / 0.10f) : 1.0f);
                float pulse = 1.0f + 0.04f * Mathf.Sin(fb.Age * 22f + fb.Phase);
                float orbScale = fb.BaseScale * fb.TargetScale * pop * pulse;
                if (fb.OrbQuad != null) fb.OrbQuad.localScale = Vector3.one * orbScale;

                float decayIntensity = Mathf.Lerp(0.95f, 1.35f, Mathf.Clamp01((fb.TargetScale - 0.48f) / 0.52f));
                UpdateFireballBillboardAndMpb(fb, 1f, decayIntensity);

                float scaleRatio = fb.SizeRatio * fb.TargetScale;
                Vector3 pos = fb.Root.position;
                Vector3 back = -fb.VelocityDir;

                fb.TrailTimer += dt;
                if (fb.TrailTimer >= 0.036f)
                {
                    fb.TrailTimer = 0f;
                    Vector3 perp = new Vector3(-fb.VelocityDir.z, 0f, fb.VelocityDir.x);
                    Vector3 offset = back * (0.20f * scaleRatio) + perp * Random.Range(-0.14f, 0.14f) * scaleRatio + Vector3.up * Random.Range(-0.08f, 0.12f) * scaleRatio;
                    SpawnBillboardParticle(
                        pos + offset,
                        back * 0.75f + Vector3.up * Random.Range(0.15f, 0.55f),
                        0.2f, 2.2f, 0.25f,
                        0.42f * scaleRatio, 0.06f * scaleRatio,
                        new Color(1.0f, 0.82f, 0.22f, 0.88f), new Color(0.90f, 0.18f, 0.02f, 0f),
                        _softParticleMat, true, false);
                }

                fb.SmokeTimer += dt;
                if (fb.SmokeTimer >= 0.066f)
                {
                    fb.SmokeTimer = 0f;
                    Vector3 offset = back * (0.26f * scaleRatio) + Vector3.up * Random.Range(0.02f, 0.16f) * scaleRatio;
                    SpawnBillboardParticle(
                        pos + offset,
                        back * 0.45f + Vector3.up * Random.Range(0.28f, 0.68f),
                        0.15f, 1.6f, 0.42f,
                        0.26f * scaleRatio, 0.58f * scaleRatio,
                        new Color(0.24f, 0.13f, 0.08f, 0.48f), new Color(0.10f, 0.06f, 0.05f, 0f),
                        _smokeMat, true, false);
                }

                fb.SparkTimer += dt;
                if (fb.SparkTimer >= 0.045f)
                {
                    fb.SparkTimer = 0f;
                    Vector3 sv = back * Random.Range(0.6f, 1.6f) + new Vector3(Random.Range(-0.7f, 0.7f), Random.Range(0.3f, 1.2f), Random.Range(-0.7f, 0.7f));
                    SpawnBillboardParticle(
                        pos + back * (0.12f * scaleRatio), sv, -2.6f, 1.5f, 0.34f,
                        0.09f * Mathf.Lerp(0.75f, 1.10f, (fb.Star - 1) * 0.5f) * fb.TargetScale, 0.02f,
                        new Color(1.0f, 0.96f, 0.62f, 1f), new Color(1.0f, 0.36f, 0.04f, 0f),
                        _softParticleMat, true, false);
                }
            }
            for (int i = 0; i < _evokerRemoveScratch.Count; i++) _evokerFireballs.Remove(_evokerRemoveScratch[i]);

            // Update billboard particles
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                var pt = _particles[i];
                pt.Age += dt;
                if (pt.Age >= pt.Duration || pt.Tr == null)
                {
                    if (pt.Tr != null) Destroy(pt.Tr.gameObject);
                    _particles.RemoveAt(i);
                    continue;
                }

                float t = Mathf.Clamp01(pt.Age / pt.Duration);
                if (pt.Drag > 0f) pt.Velocity *= Mathf.Clamp01(1f - pt.Drag * dt);
                pt.Velocity.y += pt.Gravity * dt;
                pt.Tr.position += pt.Velocity * dt;
                pt.Roll += pt.SpinSpeed * dt;

                if (pt.FaceCamera && mainCam != null)
                {
                    pt.Tr.rotation = mainCam.transform.rotation * Quaternion.Euler(0f, 0f, pt.Roll);
                }

                float sc = Mathf.Lerp(pt.StartScale, pt.EndScale, t);
                pt.Tr.localScale = new Vector3(sc, sc, 1f);

                Color c = Color.Lerp(pt.StartColor, pt.EndColor, t);
                if (pt.UseFireballShader)
                {
                    pt.Mpb.SetFloat(AlphaId, c.a);
                    pt.Mpb.SetFloat(IntensityId, Mathf.Lerp(1.35f, 0.65f, t));
                }
                else
                {
                    pt.Mpb.SetColor(BaseColorId, c);
                    pt.Mpb.SetColor(ColorId, c);
                }
                if (pt.Rend != null) pt.Rend.SetPropertyBlock(pt.Mpb);
            }

            // Update 3-into-1 star merge suction + radiant light-pillar bursts
            for (int i = _starMerges.Count - 1; i >= 0; i--)
            {
                var sm = _starMerges[i];
                sm.Age += dt;
                Vector3 dst = sm.Target != null ? sm.Target.transform.position : sm.FallbackTargetPos;
                sm.FallbackTargetPos = dst;
                bool isGold = sm.NewStar >= 3;

                if (!sm.BurstFired)
                {
                    float u = Mathf.Clamp01(sm.Age / Mathf.Max(0.05f, sm.PullDuration));
                    float pull = u * u * (2.2f - 1.2f * u);
                    sm.TrailTimer -= dt;
                    bool emitTrail = sm.TrailTimer <= 0f;
                    if (emitTrail) sm.TrailTimer = 0.024f;

                    for (int k = 0; k < sm.Absorbed.Count; k++)
                    {
                        var a = sm.Absorbed[k];
                        if (a == null) continue;
                        Vector3 start = sm.StartPositions[k];
                        Vector3 toDst = dst - start;
                        Vector3 perp = new Vector3(-toDst.z, 0f, toDst.x);
                        if (perp.sqrMagnitude > 0.001f) perp.Normalize();
                        float sideSign = (k % 2 == 0) ? 1f : -1f;
                        Vector3 pos = Vector3.Lerp(start, dst + Vector3.up * 0.25f, pull);
                        pos += perp * (Mathf.Sin(u * Mathf.PI) * 0.42f * sideSign);
                        pos.y += Mathf.Sin(u * Mathf.PI) * 0.68f;
                        a.transform.position = pos;
                        a.transform.localScale = sm.StartScales[k] * Mathf.Lerp(1f, 0.16f, u * u);
                        Color glowTint = Color.Lerp(Color.white, sm.CoreColor, 0.45f + 0.55f * u);
                        glowTint.a = Mathf.Clamp01(1f - u * 0.25f);
                        a.SetMergeAbsorbTint(glowTint, Mathf.Lerp(0.15f, 1.0f, u));

                        if (k < sm.Beams.Count && sm.Beams[k] != null)
                        {
                            Vector3 p0 = pos + Vector3.up * 0.30f;
                            Vector3 p1 = dst + Vector3.up * 0.30f;
                            Vector3 mid = (p0 + p1) * 0.5f;
                            Vector3 diff = p1 - p0;
                            float len = Mathf.Max(0.05f, diff.magnitude);
                            sm.Beams[k].position = mid;
                            if (mainCam != null)
                            {
                                Vector3 camDir = (mainCam.transform.position - mid).normalized;
                                Vector3 upAxis = Vector3.Cross(diff.normalized, camDir).normalized;
                                sm.Beams[k].rotation = Quaternion.LookRotation(camDir, upAxis);
                            }
                            sm.Beams[k].localScale = new Vector3(len * 1.12f, Mathf.Lerp(0.18f, 0.46f, u), 1f);
                            Color bc = Color.Lerp(sm.AccentColor, sm.CoreColor, u);
                            bc.a = 0.85f;
                            sm.BeamMpbs[k].SetColor(BaseColorId, bc);
                            sm.BeamMpbs[k].SetColor(ColorId, bc);
                            sm.BeamRends[k].SetPropertyBlock(sm.BeamMpbs[k]);
                        }

                        if (emitTrail)
                        {
                            SpawnBillboardParticle(
                                pos + new Vector3(Random.Range(-0.10f, 0.10f), Random.Range(0.08f, 0.38f), Random.Range(-0.10f, 0.10f)),
                                Vector3.up * 0.45f, 0f, 2.0f, 0.28f,
                                isGold ? 0.36f : 0.28f, 0.04f,
                                sm.CoreColor, new Color(sm.AccentColor.r, sm.AccentColor.g, sm.AccentColor.b, 0f),
                                _softParticleMat, true, false);
                        }
                    }

                    if (sm.SuctionRing != null)
                    {
                        float startR = isGold ? 3.4f : 2.6f;
                        float curR = Mathf.Lerp(startR, 0.28f, pull);
                        sm.SuctionRing.position = dst + new Vector3(0f, 0.06f, 0f);
                        sm.SuctionRing.rotation = Quaternion.Euler(90f, sm.Age * 420f, 0f);
                        sm.SuctionRing.localScale = new Vector3(curR, curR, 1f);
                        Color rc = Color.Lerp(sm.AccentColor, sm.CoreColor, u * 0.7f);
                        rc.a = Mathf.Lerp(0.65f, 1.0f, u);
                        sm.SuctionRingMpb.SetColor(BaseColorId, rc);
                        sm.SuctionRingMpb.SetColor(ColorId, rc);
                        sm.SuctionRingRend.SetPropertyBlock(sm.SuctionRingMpb);
                    }

                    if (sm.Age >= sm.PullDuration)
                    {
                        sm.BurstFired = true;
                        foreach (var a in sm.Absorbed) if (a != null) Destroy(a.gameObject);
                        sm.Absorbed.Clear();
                        foreach (var b in sm.Beams) if (b != null) Destroy(b.gameObject);
                        sm.Beams.Clear();
                        if (sm.SuctionRing != null) { Destroy(sm.SuctionRing.gameObject); sm.SuctionRing = null; }

                        if (sm.Target != null) sm.Target.TriggerMergeBurstPop(sm.NewStar);

                        // Tall radiant light pillar (glow + crisp white core)
                        float pillarH = isGold ? 7.2f : 5.4f;
                        float pillarW = isGold ? 1.65f : 1.15f;

                        var glowGo = new GameObject("MergePillarGlow");
                        glowGo.transform.SetParent(transform, false);
                        glowGo.transform.position = dst + new Vector3(0f, pillarH * 0.48f, 0f);
                        glowGo.transform.localScale = new Vector3(pillarW * 1.45f, pillarH, 1f);
                        glowGo.AddComponent<MeshFilter>().sharedMesh = _quadMesh;
                        var gr = glowGo.AddComponent<MeshRenderer>();
                        gr.sharedMaterial = _softParticleMat;
                        var gmpb = new MaterialPropertyBlock();
                        Color gc = new Color(sm.AccentColor.r, sm.AccentColor.g, sm.AccentColor.b, 0.92f);
                        gmpb.SetColor(BaseColorId, gc);
                        gmpb.SetColor(ColorId, gc);
                        gr.SetPropertyBlock(gmpb);
                        sm.LightPillarGlow = glowGo.transform;
                        sm.LightPillarGlowRend = gr;
                        sm.LightPillarGlowMpb = gmpb;

                        var coreGo = new GameObject("MergePillarCore");
                        coreGo.transform.SetParent(transform, false);
                        coreGo.transform.position = dst + new Vector3(0f, pillarH * 0.46f, 0f);
                        coreGo.transform.localScale = new Vector3(pillarW * 0.65f, pillarH * 0.96f, 1f);
                        coreGo.AddComponent<MeshFilter>().sharedMesh = _quadMesh;
                        var cr = coreGo.AddComponent<MeshRenderer>();
                        cr.sharedMaterial = _softParticleMat;
                        var cmpb = new MaterialPropertyBlock();
                        cmpb.SetColor(BaseColorId, sm.CoreColor);
                        cmpb.SetColor(ColorId, sm.CoreColor);
                        cr.SetPropertyBlock(cmpb);
                        sm.LightPillarCore = coreGo.transform;
                        sm.LightPillarCoreRend = cr;
                        sm.LightPillarCoreMpb = cmpb;

                        // Double expanding ground shockwave rings
                        SpawnImpactRing(dst + Vector3.up * 0.05f, sm.AccentColor, isGold ? 4.2f : 3.0f, 0.52f);
                        SpawnImpactRing(dst + Vector3.up * 0.07f, sm.CoreColor, isGold ? 2.8f : 2.0f, 0.36f);

                        // Radiant starburst particles + rising motes
                        int count = isGold ? 38 : 24;
                        for (int p = 0; p < count; p++)
                        {
                            float ang = (p / (float)count) * Mathf.PI * 2f + Random.Range(-0.18f, 0.18f);
                            float spd = Random.Range(1.4f, isGold ? 4.4f : 3.3f);
                            Vector3 vel = new Vector3(Mathf.Cos(ang) * spd, Random.Range(1.2f, isGold ? 4.8f : 3.4f), Mathf.Sin(ang) * spd);
                            SpawnBillboardParticle(
                                dst + new Vector3(0f, 0.35f, 0f), vel, -1.8f, 2.2f, Random.Range(0.36f, 0.62f),
                                isGold ? 0.32f : 0.24f, 0.02f,
                                sm.CoreColor, new Color(sm.AccentColor.r, sm.AccentColor.g, sm.AccentColor.b, 0f),
                                _softParticleMat, true, false);
                        }
                    }
                }
                else
                {
                    float bt = Mathf.Clamp01((sm.Age - sm.PullDuration) / Mathf.Max(0.05f, sm.TotalDuration - sm.PullDuration));
                    float alpha = Mathf.Pow(1f - bt, 1.5f);
                    float pillarH = isGold ? 7.2f : 5.4f;
                    float pillarW = isGold ? 1.65f : 1.15f;

                    if (sm.LightPillarGlow != null)
                    {
                        if (mainCam != null) sm.LightPillarGlow.rotation = Quaternion.Euler(0f, mainCam.transform.eulerAngles.y, 0f);
                        float gw = pillarW * Mathf.Lerp(1.6f, 0.18f, bt);
                        sm.LightPillarGlow.position = dst + new Vector3(0f, pillarH * 0.48f, 0f);
                        sm.LightPillarGlow.localScale = new Vector3(gw, pillarH, 1f);
                        Color gc = new Color(sm.AccentColor.r, sm.AccentColor.g, sm.AccentColor.b, 0.88f * alpha);
                        sm.LightPillarGlowMpb.SetColor(BaseColorId, gc);
                        sm.LightPillarGlowMpb.SetColor(ColorId, gc);
                        sm.LightPillarGlowRend.SetPropertyBlock(sm.LightPillarGlowMpb);
                    }
                    if (sm.LightPillarCore != null)
                    {
                        if (mainCam != null) sm.LightPillarCore.rotation = Quaternion.Euler(0f, mainCam.transform.eulerAngles.y, 0f);
                        float cw = pillarW * Mathf.Lerp(0.75f, 0.06f, bt);
                        sm.LightPillarCore.position = dst + new Vector3(0f, pillarH * 0.46f, 0f);
                        sm.LightPillarCore.localScale = new Vector3(cw, pillarH * 0.96f, 1f);
                        Color cc = new Color(sm.CoreColor.r, sm.CoreColor.g, sm.CoreColor.b, alpha);
                        sm.LightPillarCoreMpb.SetColor(BaseColorId, cc);
                        sm.LightPillarCoreMpb.SetColor(ColorId, cc);
                        sm.LightPillarCoreRend.SetPropertyBlock(sm.LightPillarCoreMpb);
                    }

                    if (sm.Age >= sm.TotalDuration)
                    {
                        DestroyStarMergeFx(sm);
                        _starMerges.RemoveAt(i);
                    }
                }
            }
        }
    }
}
