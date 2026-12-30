using System.Collections.Generic;
using Spine;
using Spine.Unity;
using UnityEngine;

namespace ArknightsAutoChess
{
    /// <summary>
    /// Runtime Spine 3.8 character standee with Arknights 2.5D tilt, normalized scale,
    /// ground shadow, animation auto-mapping, hit flash, freeze tint, and world HP bar.
    /// </summary>
    public class SpineUnitActor : MonoBehaviour
    {
        private static readonly Dictionary<string, SkeletonDataAsset> Cache = new Dictionary<string, SkeletonDataAsset>();
        private static Shader _spineShader;
        private static Mesh _quadMesh;
        private static Material _shadowMat;
        private static Material _barBgMat;
        private static Material _barAllyMat;
        private static Material _barEnemyMat;
        private static Material _silverRingMat;
        private static Material _goldRingMat;
        private static Texture2D _silverSingleRingTex;
        private static Texture2D _goldDoubleRingTex;
        private static Texture2D _elemDiscTex;
        private static Mesh[] _elemRingMeshes;
        private static Material _elemBgMat;
        private static Material _elemTrackMat;
        private static Material _elemFillMat;
        private static Material _elemCoreMat;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public UnityUnitDef Def { get; private set; }
        public bool IsLeftTeam { get; private set; }
        public int Star { get; private set; } = 1;
        public bool IsBenchUnit { get; private set; }
        public int BenchSlotIndex { get; set; } = -1;
        public float BaseScale { get; private set; } = 1f;
        public float MaxHp { get; private set; }
        public float Hp { get; private set; }
        public float ArenaX { get; set; }
        public float ArenaY { get; set; }
        public bool IsDead { get; private set; }
        public bool FacingRight { get; private set; }

        private SkeletonAnimation _skelAnim;
        private MeshRenderer _meshRenderer;
        private MaterialPropertyBlock _mpb;
        private Transform _visualPivot;
        private Transform _shadowTransform;
        private Transform _hpBarFill;
        private Transform _hpBarBg;
        private Transform _hpBarRoot;
        private Transform _elemGaugeRoot;
        private MeshFilter _elemFillMf;
        private MeshRenderer _elemFillMr;
        private MeshRenderer _elemCoreMr;
        private MaterialPropertyBlock _elemFillMpb;
        private MaterialPropertyBlock _elemCoreMpb;
        private int _elemLastStep = -1;
        private bool _elemBurstPulsing;
        private Color _elemBaseColor = Color.white;
        private const float NativeArknightsScale = 0.255f;
        private bool _isSummonVisual;
        private bool _hasOwnerBaseScale;
        private float _ownerWorldWidth = 0.78f;
        private float _fittedWorldWidth = 0.85f;
        private float _fittedWorldHeight = 0.96f;
        private float _baseBarHeight = 2.0f;
        private GameObject _starAuraRoot;
        private string _activeSkelResource;

        private string _idleAnim;
        private string _moveAnim;
        private string _attackAnim;
        private string _skillAnim;
        private string _dieAnim;
        private SkeletonData _cachedSkelData;

        public string ResolvedIdleAnim => _idleAnim;
        public string ResolvedMoveAnim => _moveAnim;
        public string ResolvedAttackAnim => _attackAnim;
        public string ResolvedSkillAnim => _skillAnim;
        public string ResolvedDieAnim => _dieAnim;
        public string CurrentLoopState => _currentLoopState;

        private string _currentLoopState;
        private float _actionLockTimer;
        private float _moveInterruptLockTimer;
        private float _hitFlashTimer;
        private float _freezeTimer;
        private float _dieFadeTimer = -1f;
        private float _attackTimeScale = 1f;
        private float _moveTimeScale = 1f;
        private float _mergePopTimer;
        private float _mergePopDuration = 0.34f;
        private float _mergePopAmp = 0.28f;
        private bool _mergeAbsorbing;
        private bool _externalStealthed;
        private bool _externalStunned;
        private bool _externalPoison;

        private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
        private static readonly int FreezeAmountId = Shader.PropertyToID("_FreezeAmount");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticsOnLoad()
        {
            Cache.Clear();
            _spineShader = null;
            _quadMesh = null;
            _shadowMat = null;
            _barBgMat = null;
            _barAllyMat = null;
            _barEnemyMat = null;
            _silverRingMat = null;
            _goldRingMat = null;
            _silverSingleRingTex = null;
            _goldDoubleRingTex = null;
        }

        public static void ClearAssetCache()
        {
            Cache.Clear();
        }

        private static Shader GetSpineShader()
        {
            if (_spineShader == null)
            {
                var matRef = Resources.Load<Material>("Materials/ArknightsSpineRef");
                if (matRef != null && matRef.shader != null) _spineShader = matRef.shader;
                if (_spineShader == null) _spineShader = Shader.Find("Custom/ArknightsSpineURP");
                if (_spineShader == null) _spineShader = Shader.Find("Universal Render Pipeline/Unlit");
                if (_spineShader == null) _spineShader = Shader.Find("Sprites/Default");
            }
            return _spineShader;
        }

        private static SkeletonDataAsset LoadOrCreateSkeletonData(string skelRes, string atlasRes, string[] texResList)
        {
            if (string.IsNullOrEmpty(skelRes) || string.IsNullOrEmpty(atlasRes)) return null;
            if (Cache.TryGetValue(skelRes, out var existing) && existing != null) return existing;

            var skelText = Resources.Load<TextAsset>(skelRes);
            var atlasText = Resources.Load<TextAsset>(atlasRes);
            if (skelText == null || atlasText == null)
            {
                Debug.LogWarning($"[SpineUnitActor] Missing Resources: skel={skelRes}, atlas={atlasRes}");
                return null;
            }

            var textures = new List<Texture2D>();
            if (texResList != null)
            {
                foreach (var tp in texResList)
                {
                    var tex = Resources.Load<Texture2D>(tp);
                    if (tex != null) textures.Add(tex);
                }
            }

            var atlasAsset = SpineAtlasAsset.CreateRuntimeInstance(atlasText, textures.ToArray(), GetSpineShader(), true);
            if (atlasAsset == null) return null;

            var dataAsset = SkeletonDataAsset.CreateRuntimeInstance(skelText, atlasAsset, true, 0.01f);
            if (dataAsset == null) return null;

            Cache[skelRes] = dataAsset;
            return dataAsset;
        }

        private static Material CreateTransparentUnlitMat(Color color, int renderQueue, Texture2D tex = null)
        {
            var refMat = Resources.Load<Material>("Materials/URPUnlitTransparentRef");
            Material mat;
            if (refMat != null)
            {
                mat = new Material(refMat);
            }
            else
            {
                Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
                if (unlit == null) unlit = Shader.Find("Sprites/Default");
                mat = new Material(unlit);
            }
            if (tex != null) mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", color);
            mat.color = color;
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = renderQueue;
            return mat;
        }

        private static Texture2D CreateSoftShadowTexture()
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
                    float a = Mathf.Clamp01(1f - r);
                    a = a * a * 0.78f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        private static void EnsureSharedVisualPrimitives()
        {
            if (_quadMesh != null && _shadowMat != null && _barBgMat != null && _barAllyMat != null && _barEnemyMat != null) return;

            if (_quadMesh == null)
            {
                var temp = GameObject.CreatePrimitive(PrimitiveType.Quad);
                _quadMesh = temp.GetComponent<MeshFilter>().sharedMesh;
                DestroyImmediate(temp);
            }

            Shader unlit = Resources.Load<Material>("Materials/URPUnlitOpaqueRef")?.shader;
            if (unlit == null) unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlit == null) unlit = Shader.Find("Unlit/Color");

            if (_shadowMat == null)
                _shadowMat = CreateTransparentUnlitMat(new Color(0.01f, 0.02f, 0.05f, 0.85f), 2600, CreateSoftShadowTexture());
            if (_barBgMat == null)
            {
                _barBgMat = new Material(unlit) { color = new Color(0.04f, 0.06f, 0.1f, 0.92f) };
                _barBgMat.renderQueue = 3200;
            }
            if (_barAllyMat == null)
            {
                _barAllyMat = new Material(unlit) { color = new Color(0.14f, 0.72f, 0.98f, 1f) };
                _barAllyMat.renderQueue = 3205;
            }
            if (_barEnemyMat == null)
            {
                _barEnemyMat = new Material(unlit) { color = new Color(0.95f, 0.28f, 0.30f, 1f) };
                _barEnemyMat.renderQueue = 3205;
            }
            if (_silverSingleRingTex == null) _silverSingleRingTex = CreateCrispStarRingTexture(false);
            if (_goldDoubleRingTex == null) _goldDoubleRingTex = CreateCrispStarRingTexture(true);
            if (_silverRingMat == null)
                _silverRingMat = CreateTransparentUnlitMat(new Color(0.86f, 0.92f, 0.98f, 1.0f), 2680, _silverSingleRingTex);
            if (_goldRingMat == null)
                _goldRingMat = CreateTransparentUnlitMat(new Color(1.00f, 0.82f, 0.16f, 1.0f), 2680, _goldDoubleRingTex);
            if (_elemDiscTex == null) _elemDiscTex = CreateCrispDiscTexture(64);
            if (_elemRingMeshes == null)
            {
                _elemRingMeshes = new Mesh[25];
                for (int i = 1; i <= 24; i++)
                    _elemRingMeshes[i] = CreateRadialRingMesh(i, 24, 0.50f, 0.28f);
            }
            if (_elemBgMat == null)
                _elemBgMat = CreateTransparentUnlitMat(new Color(0.04f, 0.06f, 0.10f, 0.90f), 3202, _elemDiscTex);
            if (_elemTrackMat == null)
            {
                _elemTrackMat = new Material(unlit) { color = new Color(0.24f, 0.30f, 0.38f, 0.50f) };
                _elemTrackMat.SetColor(BaseColorId, new Color(0.24f, 0.30f, 0.38f, 0.50f));
                _elemTrackMat.renderQueue = 3204;
            }
            if (_elemFillMat == null)
            {
                _elemFillMat = new Material(unlit) { color = Color.white };
                _elemFillMat.SetColor(BaseColorId, Color.white);
                _elemFillMat.renderQueue = 3208;
            }
            if (_elemCoreMat == null)
            {
                _elemCoreMat = new Material(unlit) { color = Color.white };
                _elemCoreMat.SetColor(BaseColorId, Color.white);
                _elemCoreMat.renderQueue = 3210;
            }
        }

        private static Texture2D CreateCrispDiscTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            float half = (size - 1) * 0.5f;
            float aa = 1.6f / half;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((0.96f - r) / aa + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Mesh CreateRadialRingMesh(int filledSteps, int totalSteps, float outerR, float innerR)
        {
            int segs = Mathf.Clamp(filledSteps, 1, totalSteps);
            var verts = new Vector3[(segs + 1) * 2];
            var tris = new int[segs * 6];
            for (int i = 0; i <= segs; i++)
            {
                float ang = Mathf.PI * 0.5f - (i / (float)totalSteps) * Mathf.PI * 2f;
                float c = Mathf.Cos(ang);
                float s = Mathf.Sin(ang);
                verts[i * 2] = new Vector3(c * innerR, s * innerR, 0f);
                verts[i * 2 + 1] = new Vector3(c * outerR, s * outerR, 0f);
            }
            for (int i = 0; i < segs; i++)
            {
                int i0 = i * 2;
                int o0 = i * 2 + 1;
                int i1 = (i + 1) * 2;
                int o1 = (i + 1) * 2 + 1;
                // Winding faces -Z toward camera
                int t = i * 6;
                tris[t] = i0; tris[t + 1] = o0; tris[t + 2] = o1;
                tris[t + 3] = i0; tris[t + 4] = o1; tris[t + 5] = i1;
            }
            var m = new Mesh { name = $"ElemRing_{filledSteps}_{totalSteps}" };
            m.vertices = verts;
            m.triangles = tris;
            m.RecalculateBounds();
            return m;
        }

        private static Texture2D CreateCrispStarRingTexture(bool doubleRing)
        {
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                anisoLevel = 8,
            };
            float half = (size - 1) * 0.5f;
            float aa = 1.35f / half;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a;
                    if (!doubleRing)
                    {
                        a = Mathf.Clamp01((0.026f - Mathf.Abs(r - 0.88f)) / aa + 0.5f);
                    }
                    else
                    {
                        float outer = Mathf.Clamp01((0.023f - Mathf.Abs(r - 0.92f)) / aa + 0.5f);
                        float inner = Mathf.Clamp01((0.023f - Mathf.Abs(r - 0.74f)) / aa + 0.5f);
                        a = Mathf.Max(outer, inner);
                    }
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        public void InitializeSummon(UnitySummonDef summonDef, UnityUnitDef syntheticDef, bool isLeftTeam, float startX, float startY)
        {
            if (summonDef != null && !string.IsNullOrEmpty(summonDef.skelResource))
            {
                syntheticDef.skelResource = summonDef.skelResource;
                syntheticDef.atlasResource = summonDef.atlasResource;
                syntheticDef.textureResources = summonDef.textureResources;
            }
            Initialize(syntheticDef, isLeftTeam, startX, startY);
        }

        private float GetTargetHeight()
        {
            if (Def != null && Def.id == 930) return 0.44f;
            return (Def.footprintW >= 3 || Def.footprintH >= 3) ? 2.05f : 0.96f;
        }

        private float GetStarScaleMult()
        {
            if (Def != null && Def.id == 930)
                return Star == 1 ? 1.00f : (Star == 2 ? 1.40f : 1.88f);
            return Star == 1 ? 1f : (Star == 2 ? 1.12f : 1.24f);
        }

        private float GetShadowScale()
        {
            if (Def != null && Def.id == 930)
                return 0.44f * Mathf.Lerp(1f, GetStarScaleMult(), 0.75f);
            return Mathf.Clamp(_fittedWorldWidth * 0.72f, 0.58f, 2.65f) * Mathf.Lerp(1f, GetStarScaleMult(), 0.45f);
        }

        private float GetHpBarWidth()
        {
            if (_hasOwnerBaseScale) return _ownerWorldWidth;
            if (Def != null && Def.id == 930)
                return Star == 1 ? 0.52f : (Star == 2 ? 0.64f : 0.76f);
            return Mathf.Clamp(_fittedWorldWidth * 0.68f, 0.64f, 1.85f);
        }

        private float GetAuraRadius()
        {
            return Mathf.Clamp(_fittedWorldWidth * 0.44f, 0.42f, 1.25f) * (Star >= 3 ? 1.06f : 1.0f);
        }

        public void Initialize(UnityUnitDef def, bool isLeftTeam, float startX, float startY)
        {
            Def = def;
            IsLeftTeam = isLeftTeam;
            MaxHp = Mathf.Max(1f, def.hp);
            Hp = MaxHp;
            ArenaX = startX;
            ArenaY = startY;
            FacingRight = isLeftTeam;

            EnsureSharedVisualPrimitives();
            _mpb = new MaterialPropertyBlock();

            // Ground shadow
            var shadowObj = new GameObject("Shadow");
            shadowObj.transform.SetParent(transform, false);
            shadowObj.transform.localPosition = new Vector3(0f, 0.015f, 0f);
            shadowObj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            float footprintScale = GetShadowScale();
            shadowObj.transform.localScale = new Vector3(footprintScale, footprintScale * 0.65f, 1f);
            shadowObj.AddComponent<MeshFilter>().sharedMesh = _quadMesh;
            shadowObj.AddComponent<MeshRenderer>().sharedMaterial = _shadowMat;
            _shadowTransform = shadowObj.transform;

            // Visual standee pivot (tilted backward toward 3D perspective camera)
            var pivotObj = new GameObject("VisualPivot");
            pivotObj.transform.SetParent(transform, false);
            pivotObj.transform.localPosition = new Vector3(0f, def.flying ? 0.38f : 0.01f, 0f);
            pivotObj.transform.localRotation = Quaternion.Euler(26f, 0f, 0f);
            _visualPivot = pivotObj.transform;

            var dataAsset = LoadOrCreateSkeletonData(def.skelResource, def.atlasResource, def.textureResources);
            _activeSkelResource = def.skelResource;
            float targetHeight = GetTargetHeight();
            float barHeight = targetHeight + 0.16f;

            if (dataAsset != null)
            {
                _skelAnim = SkeletonAnimation.NewSkeletonAnimationGameObject(dataAsset);
                _skelAnim.transform.SetParent(_visualPivot, false);
                _skelAnim.transform.localPosition = Vector3.zero;
                _skelAnim.transform.localRotation = Quaternion.identity;

                ApplySkeletonDataSetup(dataAsset, targetHeight, out barHeight);
            }
            else
            {
                // Clean fallback quad if a model is missing
                var fb = new GameObject("FallbackSprite");
                fb.transform.SetParent(_visualPivot, false);
                float fbSize = (Def != null && Def.id >= 900) ? 0.50f : 0.78f;
                fb.transform.localPosition = new Vector3(0f, fbSize * 0.58f, 0f);
                fb.transform.localScale = new Vector3(fbSize, fbSize, 1f);
                fb.AddComponent<MeshFilter>().sharedMesh = _quadMesh;
                var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                mat.color = isLeftTeam ? new Color(0.2f, 0.7f, 1f) : new Color(0.95f, 0.3f, 0.3f);
                fb.AddComponent<MeshRenderer>().sharedMaterial = mat;
            }

            _baseBarHeight = barHeight;
            if (_shadowTransform != null)
            {
                float fittedShadow = GetShadowScale();
                _shadowTransform.localScale = new Vector3(fittedShadow, fittedShadow * 0.65f, 1f);
            }
            CreateWorldHpBar(barHeight);
            SyncTransform();
        }

        public void SwapSkeletonResources(string skelRes, string atlasRes, string[] texResList)
        {
            if (string.IsNullOrEmpty(skelRes) || skelRes == _activeSkelResource) return;
            var dataAsset = LoadOrCreateSkeletonData(skelRes, atlasRes, texResList);
            if (dataAsset == null || _skelAnim == null) return;

            _activeSkelResource = skelRes;
            _skelAnim.skeletonDataAsset = dataAsset;
            _skelAnim.Initialize(true);

            float targetHeight = GetTargetHeight();
            ApplySkeletonDataSetup(dataAsset, targetHeight, out float barHeight);
            _baseBarHeight = barHeight;
            SetStar(Star);
        }

        private void ApplySkeletonDataSetup(SkeletonDataAsset dataAsset, float targetHeight, out float barHeight)
        {
            var skelData = dataAsset.GetSkeletonData(true);
            _meshRenderer = _skelAnim.GetComponent<MeshRenderer>();
            ResolveAnimations(skelData, false);
            if (_skelAnim.AnimationState != null && _skelAnim.AnimationState.Data != null)
            {
                _skelAnim.AnimationState.Data.DefaultMix = 0.12f;
            }
            SetFacing(FacingRight);
            _currentLoopState = "";
            PlayIdle();
            _skelAnim.Update(0.05f);
            _skelAnim.LateUpdate();

            var mf = _skelAnim.GetComponent<MeshFilter>();
            if (skelData != null && (mf == null || mf.sharedMesh == null || mf.sharedMesh.vertexCount == 0 || mf.sharedMesh.bounds.size.y < 0.12f))
            {
                // Bosses with form-split skeletons (e.g. #59 enemy_1515_bsnake) may have empty bare "Idle"
                string[] fallbacks = { "Idle_A", "A_Idle", "C1_Idle", "Idle_1", "Idle_a", "Idle_01", "Default", "Relax", "Start", "Move_A", "A_Move", "Attack_A", "A_Attack" };
                var names = new List<string>();
                foreach (var a in skelData.Animations) names.Add(a.Name);
                foreach (var fb in fallbacks)
                {
                    string match = PickAnimStrict(names, new[] { fb }, null, null);
                    if (!string.IsNullOrEmpty(match) && match != _idleAnim)
                    {
                        _idleAnim = match;
                        _currentLoopState = "";
                        _skelAnim.AnimationState.SetAnimation(0, _idleAnim, true);
                        _skelAnim.Update(0.1f);
                        _skelAnim.LateUpdate();
                        if (mf != null && mf.sharedMesh != null && mf.sharedMesh.vertexCount > 0 && mf.sharedMesh.bounds.size.y >= 0.12f)
                        {
                            ResolveDependentAnimations(names, _idleAnim);
                            break;
                        }
                    }
                }
            }

            float rawW = (mf != null && mf.sharedMesh != null && mf.sharedMesh.bounds.size.x > 0.25f)
                ? mf.sharedMesh.bounds.size.x
                : (skelData != null && skelData.Width > 0.2f ? skelData.Width : 2.0f);
            float rawH = (mf != null && mf.sharedMesh != null && mf.sharedMesh.bounds.size.y > 0.25f)
                ? mf.sharedMesh.bounds.size.y
                : (skelData != null && skelData.Height > 0.2f ? skelData.Height : 2.0f);
            if (rawW <= 0.25f) rawW = rawH;

            float normScale;
            if (Def != null && Def.id < 900)
            {
                bool isGiant = Def.footprintW >= 3 || Def.footprintH >= 3;
                if (isGiant)
                {
                    normScale = Mathf.Min(NativeArknightsScale, 3.45f / rawH, 4.10f / Mathf.Max(0.5f, rawW));
                    normScale = Mathf.Clamp(normScale, 0.08f, 0.50f);
                }
                else
                {
                    normScale = Mathf.Clamp(NativeArknightsScale, 0.55f / rawH, 2.35f / rawH);
                    normScale = Mathf.Clamp(normScale, 0.08f, 0.60f);
                }
            }
            else
            {
                normScale = Mathf.Clamp(targetHeight / rawH, 0.08f, 1.05f);
            }

            BaseScale = normScale;
            _fittedWorldWidth = Mathf.Clamp(rawW * normScale, 0.55f, 4.10f);
            _fittedWorldHeight = Mathf.Clamp(rawH * normScale, 0.55f, 3.55f);
            _skelAnim.transform.localScale = Vector3.one * (normScale * GetStarScaleMult());

            float topY = (mf != null && mf.sharedMesh != null && mf.sharedMesh.bounds.size.y > 0.25f)
                ? mf.sharedMesh.bounds.max.y * normScale
                : rawH * normScale;
            barHeight = Mathf.Clamp(topY + 0.16f, 0.85f, 3.8f);
        }

        public bool HasValidSkeletonMesh()
        {
            if (_skelAnim == null) return false;
            var mf = _skelAnim.GetComponent<MeshFilter>();
            return mf != null && mf.sharedMesh != null && mf.sharedMesh.vertexCount > 0 && mf.sharedMesh.bounds.size.y > 0.08f;
        }

        private Vector3 GetHpBarLocalPos()
        {
            if (Def != null && Def.id == 930)
            {
                float orbZ = Star == 1 ? -0.24f : (Star == 2 ? -0.29f : -0.35f);
                return new Vector3(0f, 0.09f, orbZ);
            }
            bool isBossFootprint = Def != null && (Def.footprintW >= 3 || Def.footprintH >= 3);
            float zOff = (isBossFootprint ? -0.78f : (_fittedWorldWidth > 1.35f ? -0.46f : -0.34f)) - (Star - 1) * 0.03f;
            float yOff = (Def != null && Def.flying) ? 0.14f : 0.09f;
            return new Vector3(0f, yOff, zOff);
        }

        private void CreateWorldHpBar(float yOffset)
        {
            float w = GetHpBarWidth();
            var root = new GameObject("HpBar");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = GetHpBarLocalPos();
            root.transform.localRotation = Quaternion.Euler(42f, 0f, 0f);
            _hpBarRoot = root.transform;

            var bg = new GameObject("Bg");
            bg.transform.SetParent(root.transform, false);
            bg.transform.localScale = new Vector3(w + 0.05f, 0.10f, 1f);
            bg.AddComponent<MeshFilter>().sharedMesh = _quadMesh;
            bg.AddComponent<MeshRenderer>().sharedMaterial = _barBgMat;
            _hpBarBg = bg.transform;

            var fill = new GameObject("Fill");
            fill.transform.SetParent(root.transform, false);
            fill.transform.localPosition = new Vector3(0f, 0f, -0.012f);
            fill.transform.localScale = new Vector3(w, 0.065f, 1f);
            fill.AddComponent<MeshFilter>().sharedMesh = _quadMesh;
            fill.AddComponent<MeshRenderer>().sharedMaterial = IsLeftTeam ? _barAllyMat : _barEnemyMat;
            _hpBarFill = fill.transform;

            // Arknights-style circular Elemental Buildup Gauge beside left end of HP bar
            var eg = new GameObject("ElemGauge");
            eg.transform.SetParent(root.transform, false);
            _elemGaugeRoot = eg.transform;

            var egBg = new GameObject("BgDisc");
            egBg.transform.SetParent(eg.transform, false);
            egBg.transform.localPosition = Vector3.zero;
            egBg.transform.localScale = new Vector3(1.16f, 1.16f, 1f);
            egBg.AddComponent<MeshFilter>().sharedMesh = _quadMesh;
            egBg.AddComponent<MeshRenderer>().sharedMaterial = _elemBgMat;

            var egTrk = new GameObject("TrackRing");
            egTrk.transform.SetParent(eg.transform, false);
            egTrk.transform.localPosition = new Vector3(0f, 0f, -0.008f);
            egTrk.AddComponent<MeshFilter>().sharedMesh = _elemRingMeshes[24];
            egTrk.AddComponent<MeshRenderer>().sharedMaterial = _elemTrackMat;

            var egFill = new GameObject("FillRing");
            egFill.transform.SetParent(eg.transform, false);
            egFill.transform.localPosition = new Vector3(0f, 0f, -0.016f);
            _elemFillMf = egFill.AddComponent<MeshFilter>();
            _elemFillMf.sharedMesh = _elemRingMeshes[24];
            _elemFillMr = egFill.AddComponent<MeshRenderer>();
            _elemFillMr.sharedMaterial = _elemFillMat;
            _elemFillMpb = new MaterialPropertyBlock();

            var egCore = new GameObject("CoreDiamond");
            egCore.transform.SetParent(eg.transform, false);
            egCore.transform.localPosition = new Vector3(0f, 0f, -0.024f);
            egCore.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            egCore.transform.localScale = new Vector3(0.32f, 0.32f, 1f);
            egCore.AddComponent<MeshFilter>().sharedMesh = _quadMesh;
            _elemCoreMr = egCore.AddComponent<MeshRenderer>();
            _elemCoreMr.sharedMaterial = _elemCoreMat;
            _elemCoreMpb = new MaterialPropertyBlock();

            LayoutElemGauge();
            _elemGaugeRoot.gameObject.SetActive(false);
        }

        private void LayoutElemGauge()
        {
            if (_elemGaugeRoot == null) return;
            bool isBigBoss = Def != null && (Def.footprintW >= 3 || Def.footprintH >= 3);
            float fullW = GetHpBarWidth();
            float s = isBigBoss ? 0.36f : 0.26f;
            float xOff = -(fullW * 0.5f + (isBigBoss ? 0.25f : 0.18f));
            _elemGaugeRoot.localPosition = new Vector3(xOff, 0.01f, -0.018f);
            _elemGaugeRoot.localScale = Vector3.one * s;
        }

        public void SyncElementalGauge(int elemTypeIdx, float fillRatio, bool isBurstActive)
        {
            if (_elemGaugeRoot == null) return;
            if (elemTypeIdx < 0 || fillRatio <= 0.005f || IsDead)
            {
                if (_elemGaugeRoot.gameObject.activeSelf) _elemGaugeRoot.gameObject.SetActive(false);
                _elemBurstPulsing = false;
                return;
            }
            if (!_elemGaugeRoot.gameObject.activeSelf) _elemGaugeRoot.gameObject.SetActive(true);

            int step = Mathf.Clamp(Mathf.CeilToInt(Mathf.Clamp01(fillRatio) * 24f), 1, 24);
            if (step != _elemLastStep && _elemFillMf != null && _elemRingMeshes != null)
            {
                _elemLastStep = step;
                _elemFillMf.sharedMesh = _elemRingMeshes[step];
            }

            Color col;
            switch (elemTypeIdx)
            {
                case 0: // 神经 (Neural)
                    col = isBurstActive ? new Color(0.66f, 0.42f, 1.00f, 1f) : new Color(0.32f, 0.78f, 1.00f, 1f);
                    break;
                case 1: // 灼燃 (Burn)
                    col = isBurstActive ? new Color(1.00f, 0.22f, 0.30f, 1f) : new Color(1.00f, 0.46f, 0.18f, 1f);
                    break;
                case 2: // 侵蚀 (Corrosion)
                    col = isBurstActive ? new Color(0.76f, 1.00f, 0.24f, 1f) : new Color(0.62f, 0.92f, 0.16f, 1f);
                    break;
                default: // 凋亡 (Necrosis)
                    col = isBurstActive ? new Color(1.00f, 0.36f, 0.92f, 1f) : new Color(0.84f, 0.28f, 0.96f, 1f);
                    break;
            }
            _elemBaseColor = col;
            _elemBurstPulsing = isBurstActive;

            if (_elemFillMr != null && _elemFillMpb != null)
            {
                _elemFillMpb.SetColor(BaseColorId, col);
                _elemFillMpb.SetColor(ColorId, col);
                _elemFillMr.SetPropertyBlock(_elemFillMpb);
            }
            if (_elemCoreMr != null && _elemCoreMpb != null && !isBurstActive)
            {
                Color coreCol = Color.Lerp(col, Color.white, 0.28f);
                _elemCoreMpb.SetColor(BaseColorId, coreCol);
                _elemCoreMpb.SetColor(ColorId, coreCol);
                _elemCoreMr.SetPropertyBlock(_elemCoreMpb);
            }
        }

        private void ResolveAnimations(SkeletonData data, bool preferPhase2 = false)
        {
            if (data == null) return;
            _cachedSkelData = data;
            var names = new List<string>(data.Animations.Count);
            foreach (var anim in data.Animations) names.Add(anim.Name);

            string[] idleExcludes = { "Die", "Dead", "Reborn", "Revive", "Attack", "Skill", "End", "Begin", "Start", "1to2", "Leave", "Pull" };
            string[] idleExact = preferPhase2
                ? new[] { "B_Idle", "C2_Idle", "C2_Idle_1", "C_Idle", "Idle_B", "Idle_b", "Idle_2", "Idle_02", "Idle2", "Idle", "A_Idle", "C1_Idle", "Idle_A", "Idle_a", "Idle_1", "Idle_01", "Idle1", "Relax", "Stand", "Sleep" }
                : new[] { "Idle", "A_Idle", "C1_Idle", "Idle_A", "Idle_a", "Idle_1", "Idle_01", "Idle1", "Relax", "Stand", "Sleep" };
            _idleAnim = PickAnimStrict(names, idleExact, new[] { "Idle", "Relax", "Stand", "Sleep" }, idleExcludes);
            if (string.IsNullOrEmpty(_idleAnim))
            {
                _idleAnim = PickAnimStrict(names, new[] { "Default", "A_Default", "C1_Default", "Default_A", "Default_a", "Default_01" }, new[] { "Default" }, null);
            }
            if (string.IsNullOrEmpty(_idleAnim) && names.Count > 0) _idleAnim = names[0];

            ResolveDependentAnimations(names, _idleAnim);
        }

        private void ResolveDependentAnimations(List<string> names, string refIdle)
        {
            string prefix = "";
            string suffix = "";
            if (!string.IsNullOrEmpty(refIdle))
            {
                string[] knownPrefixes = { "C1_", "C2_", "A_", "B_", "C_" };
                foreach (var p in knownPrefixes)
                {
                    if (refIdle.StartsWith(p, System.StringComparison.OrdinalIgnoreCase)) { prefix = p; break; }
                }
                string[] knownSuffixes = { "_01", "_02", "_A", "_B", "_a", "_b", "_1", "_2" };
                foreach (var s in knownSuffixes)
                {
                    if (refIdle.EndsWith(s, System.StringComparison.OrdinalIgnoreCase)) { suffix = s; break; }
                }
            }

            // Move animation (鸭爵 #62 prefers crisp Run cycle)
            var moveExact = new List<string>(24);
            if (Def != null && Def.id == 62)
            {
                moveExact.Add("Run");
            }
            if (!string.IsNullOrEmpty(prefix))
            {
                moveExact.Add(prefix + "Move");
                moveExact.Add(prefix + "Move_1");
                moveExact.Add(prefix + "Move_Loop");
                moveExact.Add(prefix + "Run");
            }
            if (!string.IsNullOrEmpty(suffix))
            {
                moveExact.Add("Move" + suffix);
                moveExact.Add("Run" + suffix);
                moveExact.Add("Move_Loop" + suffix);
            }
            moveExact.AddRange(new[] { "Move", "Move_Loop", "Run_Loop", "Run", "Walk", "Walk_Loop", "Move1", "Move_1", "Move_A", "Move_a", "Move_01", "A_Move", "C1_Move", "C2_Move_1", "C_Move", "Skill_Move" });
            _moveAnim = PickAnimStrict(
                names,
                moveExact.ToArray(),
                new[] { "Move_Loop", "Run_Loop", "Move", "Run", "Walk", "Crawl", "Swim", "Dash" },
                new[] { "Begin", "End", "Start", "Die", "Revive", "Fly_Up", "Butterfly", "Leave" });
            if (string.IsNullOrEmpty(_moveAnim)) _moveAnim = _idleAnim;

            // Attack animation
            var atkExact = new List<string>(28);
            if (!string.IsNullOrEmpty(prefix))
            {
                atkExact.Add(prefix + "Attack");
                atkExact.Add(prefix + "Attack_1");
                atkExact.Add(prefix + "Attack_2");
                atkExact.Add(prefix + "Combat");
                atkExact.Add(prefix + "Skill_1");
                atkExact.Add(prefix + "Skill_Attack");
            }
            if (!string.IsNullOrEmpty(suffix))
            {
                atkExact.Add("Attack" + suffix);
                atkExact.Add("Combat" + suffix);
                atkExact.Add("Skill_1" + suffix);
                atkExact.Add("Skill" + suffix);
            }
            atkExact.AddRange(new[] { "Attack", "Attack_1", "Attack_01", "Attack01", "Attack_A", "Attack_a", "A_Attack", "C1_Attack", "C2_Attack_1", "C_Attack", "Attack_2", "Attack_1_Loop", "Skill_Attack", "Combat", "Combat_a", "Skill", "Skill_1", "Skill_01", "A_Skill_1", "B_Skill_1_Loop", "B_Skill_2" });
            _attackAnim = PickAnimStrict(
                names,
                atkExact.ToArray(),
                new[] { "Attack", "Combat", "Skill" },
                new[] { "Idle", "End", "Die", "Move", "Leave", "Pull", "Start", "Begin" });
            if (string.IsNullOrEmpty(_attackAnim))
            {
                _attackAnim = PickAnimStrict(names, null, new[] { "Attack", "Skill" }, new[] { "Idle", "Die", "Leave" });
            }
            if (string.IsNullOrEmpty(_attackAnim)) _attackAnim = _idleAnim;

            // Skill animation
            var skillExact = new List<string>(20);
            if (!string.IsNullOrEmpty(prefix))
            {
                skillExact.Add(prefix + "Skill");
                skillExact.Add(prefix + "Skill_1");
                skillExact.Add(prefix + "Skill_2");
                skillExact.Add(prefix + "Skill_1_Loop");
            }
            if (!string.IsNullOrEmpty(suffix))
            {
                skillExact.Add("Skill" + suffix);
                skillExact.Add("Skill_1" + suffix);
                skillExact.Add("Skill_1_Attack" + suffix);
            }
            skillExact.AddRange(new[] { "Skill", "Skill_1", "Skill_01", "Skill_2", "Skill_1_Loop", "Skill_02_Loop", "Skill_11", "A_Skill_1", "B_Skill_2", "C1_Skill_2", "C_Skill_Attack" });
            _skillAnim = PickAnimStrict(
                names,
                skillExact.ToArray(),
                new[] { "Skill" },
                new[] { "Idle", "Move", "End", "Die", "Leave" });
            if (string.IsNullOrEmpty(_skillAnim)) _skillAnim = _attackAnim;

            // Die animation
            var dieExact = new List<string>(16);
            if (!string.IsNullOrEmpty(prefix))
            {
                dieExact.Add(prefix + "Die");
                dieExact.Add(prefix + "Die_1");
            }
            if (!string.IsNullOrEmpty(suffix))
            {
                dieExact.Add("Die" + suffix);
            }
            dieExact.AddRange(new[] { "Die", "Death", "Die_A", "Die_a", "Die_1", "Die_01", "A_Die", "C1_Die", "C2_Die_1", "A_Die_Begin" });
            _dieAnim = PickAnimStrict(
                names,
                dieExact.ToArray(),
                new[] { "Die", "Death" },
                new[] { "Idle", "End", "Loop" });
            if (string.IsNullOrEmpty(_dieAnim)) _dieAnim = _idleAnim;
        }

        public void SwitchToPhase2Animations()
        {
            if (_cachedSkelData == null || _skelAnim == null || IsDead) return;
            ResolveAnimations(_cachedSkelData, true);
            _currentLoopState = "";
            if (!string.IsNullOrEmpty(_idleAnim))
            {
                _skelAnim.AnimationState.SetAnimation(0, _idleAnim, true);
                _currentLoopState = "idle";
            }
        }

        private static string PickAnimStrict(List<string> available, string[] exactCandidates, string[] containsCandidates, string[] excludeSubstrings)
        {
            if (exactCandidates != null)
            {
                foreach (var c in exactCandidates)
                {
                    if (string.IsNullOrEmpty(c)) continue;
                    foreach (var a in available)
                    {
                        if (string.Equals(a, c, System.StringComparison.OrdinalIgnoreCase)) return a;
                    }
                }
            }
            if (containsCandidates != null)
            {
                foreach (var c in containsCandidates)
                {
                    if (string.IsNullOrEmpty(c)) continue;
                    foreach (var a in available)
                    {
                        if (a.IndexOf(c, System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                        bool excluded = false;
                        if (excludeSubstrings != null)
                        {
                            foreach (var ex in excludeSubstrings)
                            {
                                if (a.IndexOf(ex, System.StringComparison.OrdinalIgnoreCase) >= 0)
                                {
                                    excluded = true;
                                    break;
                                }
                            }
                        }
                        if (!excluded) return a;
                    }
                }
            }
            return null;
        }

        public void SyncTransform()
        {
            if (IsBenchUnit)
            {
                transform.position = ArknightsArenaBuilder.BenchSlotToWorld(BenchSlotIndex);
                if (_meshRenderer != null)
                {
                    _meshRenderer.sortingOrder = 220 + BenchSlotIndex + (Def.flying ? 500 : 0);
                }
                return;
            }

            transform.position = ArknightsArenaBuilder.ArenaToWorld(ArenaX, ArenaY, 0f);
            if (_meshRenderer != null)
            {
                _meshRenderer.sortingOrder = Mathf.RoundToInt(ArenaY * 10f) + (Def.flying ? 500 : 0);
            }
        }

        public void SetWorldPositionOverride(Vector3 worldPos)
        {
            transform.position = worldPos;
            if (_meshRenderer != null)
            {
                _meshRenderer.sortingOrder = 950;
            }
        }

        public void SetBenchMode(bool isBench, int slotIndex, Vector3 worldPos)
        {
            IsBenchUnit = isBench;
            BenchSlotIndex = slotIndex;
            if (isBench)
            {
                SetFacing(true);
                _actionLockTimer = 0f;
                _currentLoopState = "";
                PlayIdle();
                transform.position = worldPos;
                if (_meshRenderer != null)
                {
                    _meshRenderer.sortingOrder = 220 + Mathf.Max(0, slotIndex) + (Def.flying ? 500 : 0);
                }
            }
            else
            {
                SyncTransform();
            }
            if (_hpBarRoot != null) _hpBarRoot.gameObject.SetActive(!IsDead);
        }

        public void SetStar(int star)
        {
            Star = Mathf.Clamp(star, 1, 3);
            var mult = StrongholdStarScaling.Get(Star, Def.cost);
            MaxHp = Mathf.Max(1f, Def.hp * mult.Hp);
            Hp = MaxHp;
            float starScaleMult = GetStarScaleMult();
            if (_skelAnim != null)
            {
                _skelAnim.transform.localScale = Vector3.one * (BaseScale * starScaleMult);
            }
            if (_shadowTransform != null)
            {
                float footprintScale = GetShadowScale();
                _shadowTransform.localScale = new Vector3(footprintScale, footprintScale * 0.65f, 1f);
            }
            if (_hpBarRoot != null)
            {
                _hpBarRoot.localPosition = GetHpBarLocalPos();
                _hpBarRoot.localRotation = Quaternion.Euler(42f, 0f, 0f);
            }
            if (_hpBarBg != null)
            {
                _hpBarBg.localScale = new Vector3(GetHpBarWidth() + 0.05f, 0.10f, 1f);
            }
            if (_hpBarFill != null)
            {
                float fullW = GetHpBarWidth();
                _hpBarFill.localScale = new Vector3(fullW, 0.065f, 1f);
                _hpBarFill.localPosition = new Vector3(0f, 0f, -0.012f);
            }
            LayoutElemGauge();
            RebuildStarAuraVisual();
        }

        public void SetSummonVisualStar(int ownerStar)
        {
            _isSummonVisual = true;
            Star = Mathf.Clamp(ownerStar, 1, 3);
            if (_skelAnim != null)
            {
                _skelAnim.transform.localScale = Vector3.one * (BaseScale * GetStarScaleMult());
            }
            if (_shadowTransform != null)
            {
                float footprintScale = GetShadowScale();
                _shadowTransform.localScale = new Vector3(footprintScale, footprintScale * 0.65f, 1f);
            }
            float fullW = GetHpBarWidth();
            if (_hpBarRoot != null)
            {
                _hpBarRoot.localPosition = GetHpBarLocalPos();
                _hpBarRoot.localRotation = Quaternion.Euler(42f, 0f, 0f);
            }
            if (_hpBarBg != null)
            {
                _hpBarBg.localScale = new Vector3(fullW + 0.05f, 0.10f, 1f);
            }
            if (_hpBarFill != null)
            {
                float ratio = MaxHp > 0f ? Mathf.Clamp01(Hp / MaxHp) : 1f;
                if (Hp > 0f) ratio = Mathf.Max(0.04f, ratio);
                _hpBarFill.localScale = new Vector3(Mathf.Max(0.001f, fullW * ratio), 0.065f, 1f);
                _hpBarFill.localPosition = new Vector3(-fullW * (1f - ratio) * 0.5f, 0f, -0.012f);
            }
            LayoutElemGauge();
            if (_starAuraRoot != null)
            {
                Destroy(_starAuraRoot);
                _starAuraRoot = null;
            }
        }

        public void InheritOwnerScale(SpineUnitActor ownerActor, int ownerStar)
        {
            if (ownerActor == null || ownerActor.BaseScale <= 0.005f) return;
            if (Def != null && Def.id == 930)
            {
                SetSummonVisualStar(ownerStar);
                return;
            }

            _isSummonVisual = true;
            _hasOwnerBaseScale = true;
            Star = Mathf.Clamp(ownerStar, 1, 3);
            BaseScale = ownerActor.BaseScale;
            float starMult = GetStarScaleMult();
            float appliedScale = BaseScale * starMult;

            // 921 铁矛头 / 923 铜灯盘 / 918 黄铜镜 have tiny raw Spine bounds at 1:1 owner scale;
            // normalize those detached props to a crisp readable ~45-52% of owner height.
            if (Def != null && (Def.id == 921 || Def.id == 923 || Def.id == 918))
            {
                float propScaleMult = Def.id == 921 ? 2.6f : (Def.id == 923 ? 3.4f : 2.9f);
                BaseScale = ownerActor.BaseScale * propScaleMult;
                appliedScale = BaseScale * starMult;
            }

            float worldW = 0.62f;
            if (_skelAnim != null)
            {
                _skelAnim.transform.localScale = Vector3.one * appliedScale;
                _skelAnim.Update(0.15f);
                _skelAnim.LateUpdate();
                var mf = _skelAnim.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null && mf.sharedMesh.bounds.size.x > 0.05f)
                {
                    worldW = Mathf.Clamp(mf.sharedMesh.bounds.size.x * appliedScale, 0.34f, 1.40f);
                }
            }

            if (_shadowTransform != null)
            {
                float sh = Mathf.Clamp(worldW * 0.95f, 0.34f, 1.10f);
                _shadowTransform.localScale = new Vector3(sh, sh * 0.65f, 1f);
            }

            _ownerWorldWidth = Mathf.Clamp(worldW * 0.95f, 0.42f, 0.82f);
            float fullW = GetHpBarWidth();
            if (_hpBarRoot != null)
            {
                _hpBarRoot.localPosition = GetHpBarLocalPos();
                _hpBarRoot.localRotation = Quaternion.Euler(42f, 0f, 0f);
            }
            if (_hpBarBg != null)
            {
                _hpBarBg.localScale = new Vector3(fullW + 0.05f, 0.10f, 1f);
            }
            if (_hpBarFill != null)
            {
                float ratio = MaxHp > 0f ? Mathf.Clamp01(Hp / MaxHp) : 1f;
                if (Hp > 0f) ratio = Mathf.Max(0.04f, ratio);
                _hpBarFill.localScale = new Vector3(Mathf.Max(0.001f, fullW * ratio), 0.065f, 1f);
                _hpBarFill.localPosition = new Vector3(-fullW * (1f - ratio) * 0.5f, 0f, -0.012f);
            }
            LayoutElemGauge();
            if (_starAuraRoot != null)
            {
                Destroy(_starAuraRoot);
                _starAuraRoot = null;
            }
        }

        private void RebuildStarAuraVisual()
        {
            if (_starAuraRoot != null)
            {
                Destroy(_starAuraRoot);
                _starAuraRoot = null;
            }
            if (_isSummonVisual || Star < 2 || IsDead) return;

            EnsureSharedVisualPrimitives();
            bool isGold = Star >= 3;
            Material ringMat = isGold ? _goldRingMat : _silverRingMat;

            _starAuraRoot = new GameObject($"StarAura_{Star}");
            _starAuraRoot.transform.SetParent(transform, false);

            float radius = GetAuraRadius();
            var ring = new GameObject("GroundHalo");
            ring.transform.SetParent(_starAuraRoot.transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.026f, 0f);
            ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ring.transform.localScale = new Vector3(radius * 2.0f, radius * 2.0f, 1f);
            ring.AddComponent<MeshFilter>().sharedMesh = _quadMesh;
            ring.AddComponent<MeshRenderer>().sharedMaterial = ringMat;
        }

        public void ResetForPrep(float arenaX, float arenaY)
        {
            gameObject.SetActive(true);
            IsDead = false;
            _dieFadeTimer = -1f;
            _actionLockTimer = 0f;
            _moveInterruptLockTimer = 0f;
            _hitFlashTimer = 0f;
            _freezeTimer = 0f;
            _externalStealthed = false;
            _externalStunned = false;
            _externalPoison = false;
            _attackTimeScale = 1f;
            _moveTimeScale = 1f;
            _mergePopTimer = 0f;
            _mergeAbsorbing = false;
            _currentLoopState = "";
            Hp = MaxHp;
            ArenaX = arenaX;
            ArenaY = arenaY;

            if (_shadowTransform != null)
            {
                float footprintScale = GetShadowScale();
                _shadowTransform.localScale = new Vector3(footprintScale, footprintScale * 0.65f, 1f);
            }
            if (_hpBarRoot != null) _hpBarRoot.gameObject.SetActive(true);
            if (_elemGaugeRoot != null) _elemGaugeRoot.gameObject.SetActive(false);
            _elemBurstPulsing = false;
            _elemLastStep = -1;
            if (_hpBarFill != null)
            {
                float fullW = GetHpBarWidth();
                _hpBarFill.localScale = new Vector3(fullW, 0.065f, 1f);
                _hpBarFill.localPosition = new Vector3(0f, 0f, -0.012f);
            }
            SetFacing(IsLeftTeam);
            PlayIdle();
            RebuildStarAuraVisual();
            SyncTransform();
        }

        public void SetFacing(bool right)
        {
            FacingRight = right;
            if (_skelAnim != null && _skelAnim.Skeleton != null)
            {
                _skelAnim.Skeleton.ScaleX = right ? 1f : -1f;
            }
        }

        public void PlayIdle()
        {
            if (IsDead || _actionLockTimer > 0f || _skelAnim == null || string.IsNullOrEmpty(_idleAnim)) return;
            if (_currentLoopState == "idle") return;
            _currentLoopState = "idle";
            _skelAnim.AnimationState.SetAnimation(0, _idleAnim, true);
        }

        public void PlayMove(float speedScale = 1f)
        {
            if (IsDead || _moveInterruptLockTimer > 0f || _skelAnim == null || string.IsNullOrEmpty(_moveAnim)) return;
            _moveTimeScale = _moveAnim == _idleAnim ? 1f : Mathf.Clamp(speedScale, 0.85f, 1.85f);
            if (_currentLoopState == "move") return;
            _actionLockTimer = 0f;
            _currentLoopState = "move";
            _skelAnim.AnimationState.SetAnimation(0, _moveAnim, true);
        }

        public void PlayAttack(float speedMult = 1f)
        {
            if (IsDead || _skelAnim == null || string.IsNullOrEmpty(_attackAnim)) return;
            _currentLoopState = "attack";
            _attackTimeScale = Mathf.Clamp(speedMult, 0.35f, 3.0f);
            var entry = _skelAnim.AnimationState.SetAnimation(0, _attackAnim, false);
            float dur = entry != null ? entry.Animation.Duration / _attackTimeScale : 0.6f;
            _actionLockTimer = Mathf.Clamp(dur * 0.85f, 0.2f, 1.3f);
            _moveInterruptLockTimer = Mathf.Clamp(dur * 0.30f, 0.14f, 0.34f);
            if (!string.IsNullOrEmpty(_idleAnim))
            {
                _skelAnim.AnimationState.AddAnimation(0, _idleAnim, true, 0f);
            }
        }

        public void PlaySkill(float speedMult = 1f)
        {
            if (IsDead || _skelAnim == null) return;
            string anim = !string.IsNullOrEmpty(_skillAnim) ? _skillAnim : _attackAnim;
            if (string.IsNullOrEmpty(anim)) return;
            _currentLoopState = "skill";
            _attackTimeScale = Mathf.Clamp(speedMult, 0.5f, 2.5f);
            var entry = _skelAnim.AnimationState.SetAnimation(0, anim, false);
            float dur = entry != null ? entry.Animation.Duration / _attackTimeScale : 0.7f;
            _actionLockTimer = Mathf.Clamp(dur * 0.85f, 0.25f, 1.4f);
            _moveInterruptLockTimer = Mathf.Clamp(dur * 0.30f, 0.14f, 0.34f);
            if (!string.IsNullOrEmpty(_idleAnim))
            {
                _skelAnim.AnimationState.AddAnimation(0, _idleAnim, true, 0f);
            }
        }

        public void TriggerHitFlash()
        {
            if (!IsDead) _hitFlashTimer = 0.09f;
        }

        public void SyncVisualState(float hp, float maxHp, float shield, bool isHitCount, bool stealthed, bool frozen, bool stunned, bool inPoison)
        {
            MaxHp = Mathf.Max(1f, maxHp);
            Hp = Mathf.Clamp(hp, 0f, MaxHp);
            _externalStealthed = stealthed;
            _externalStunned = stunned;
            _externalPoison = inPoison;
            if (frozen) _freezeTimer = Mathf.Max(_freezeTimer, 0.08f);

            if (_hpBarFill != null)
            {
                float ratio = Mathf.Clamp01((Hp + Mathf.Max(0f, shield) * 0.25f) / MaxHp);
                if (Hp > 0f) ratio = Mathf.Max(0.04f, ratio);
                float fullW = GetHpBarWidth();
                _hpBarFill.localScale = new Vector3(Mathf.Max(0.001f, fullW * ratio), 0.065f, 1f);
                _hpBarFill.localPosition = new Vector3(-fullW * (1f - ratio) * 0.5f, 0f, -0.012f);
            }
        }

        public void PrepareForMergeAbsorption()
        {
            IsDead = true;
            _mergeAbsorbing = true;
            _actionLockTimer = 999f;
            _moveInterruptLockTimer = 999f;
            _dieFadeTimer = -1f;
            if (_hpBarRoot != null) _hpBarRoot.gameObject.SetActive(false);
            if (_elemGaugeRoot != null) _elemGaugeRoot.gameObject.SetActive(false);
            if (_starAuraRoot != null) _starAuraRoot.SetActive(false);
            if (_shadowTransform != null) _shadowTransform.gameObject.SetActive(false);
        }

        public void SetMergeAbsorbTint(Color col, float flashAmount)
        {
            if (_meshRenderer == null || _mpb == null) return;
            _meshRenderer.GetPropertyBlock(_mpb);
            _mpb.SetColor(ColorId, col);
            _mpb.SetFloat(FlashAmountId, flashAmount);
            _meshRenderer.SetPropertyBlock(_mpb);
        }

        public void TriggerMergeBurstPop(int newStar)
        {
            _mergePopDuration = newStar >= 3 ? 0.42f : 0.34f;
            _mergePopTimer = _mergePopDuration;
            _mergePopAmp = newStar >= 3 ? 0.36f : 0.26f;
            _hitFlashTimer = newStar >= 3 ? 0.18f : 0.12f;
        }

        public void PlayDie()
        {
            if (IsDead) return;
            IsDead = true;
            _actionLockTimer = 999f;
            _dieFadeTimer = 1.25f;
            if (_hpBarRoot != null) _hpBarRoot.gameObject.SetActive(false);
            if (_elemGaugeRoot != null) _elemGaugeRoot.gameObject.SetActive(false);
            _elemBurstPulsing = false;
            if (_starAuraRoot != null) _starAuraRoot.SetActive(false);
            if (_skelAnim != null && !string.IsNullOrEmpty(_dieAnim))
            {
                _skelAnim.timeScale = 1f;
                _skelAnim.AnimationState.SetAnimation(0, _dieAnim, false);
            }
        }

        public void TakeDamage(float dmg)
        {
            if (IsDead) return;
            Hp = Mathf.Max(0f, Hp - dmg);
            _hitFlashTimer = 0.09f;
            if (_hpBarFill != null)
            {
                float ratio = Mathf.Clamp01(Hp / MaxHp);
                if (Hp > 0f) ratio = Mathf.Max(0.04f, ratio);
                float fullW = GetHpBarWidth();
                _hpBarFill.localScale = new Vector3(Mathf.Max(0.001f, fullW * ratio), 0.065f, 1f);
                _hpBarFill.localPosition = new Vector3(-fullW * (1f - ratio) * 0.5f, 0f, -0.012f);
            }
            if (Hp <= 0f)
            {
                PlayDie();
            }
        }

        public void SetFrozen(float duration)
        {
            _freezeTimer = Mathf.Max(_freezeTimer, duration);
        }

        public Vector3 GetCenterWorldPos()
        {
            float lift = Def.flying ? 0.82f : 0.50f;
            return transform.position + new Vector3(0f, lift, 0f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_moveInterruptLockTimer > 0f && !IsDead)
            {
                _moveInterruptLockTimer = Mathf.Max(0f, _moveInterruptLockTimer - dt);
            }
            if (_actionLockTimer > 0f && !IsDead)
            {
                _actionLockTimer -= dt;
                if (_actionLockTimer <= 0f)
                {
                    _currentLoopState = "";
                    _attackTimeScale = 1f;
                }
            }

            if (_hitFlashTimer > 0f) _hitFlashTimer = Mathf.Max(0f, _hitFlashTimer - dt);
            if (_freezeTimer > 0f) _freezeTimer = Mathf.Max(0f, _freezeTimer - dt);
            if (_mergePopTimer > 0f && _skelAnim != null)
            {
                _mergePopTimer = Mathf.Max(0f, _mergePopTimer - dt);
                float u = 1f - (_mergePopTimer / Mathf.Max(0.01f, _mergePopDuration));
                float bounce = 1f + _mergePopAmp * Mathf.Sin(u * Mathf.PI) * Mathf.Exp(-1.6f * u);
                _skelAnim.transform.localScale = Vector3.one * (BaseScale * GetStarScaleMult() * bounce);
                if (_mergePopTimer <= 0f)
                {
                    _skelAnim.transform.localScale = Vector3.one * (BaseScale * GetStarScaleMult());
                }
            }

            if (_elemGaugeRoot != null && _elemGaugeRoot.gameObject.activeSelf && _elemBurstPulsing)
            {
                bool isBigBoss = Def != null && (Def.footprintW >= 3 || Def.footprintH >= 3);
                float baseS = isBigBoss ? 0.36f : 0.26f;
                float pulse = 1f + 0.14f * Mathf.Sin(Time.unscaledTime * 10f);
                _elemGaugeRoot.localScale = Vector3.one * (baseS * pulse);
                if (_elemCoreMr != null && _elemCoreMpb != null)
                {
                    float flash = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 14f);
                    Color c = Color.Lerp(_elemBaseColor, Color.white, 0.25f + 0.55f * flash);
                    _elemCoreMpb.SetColor(BaseColorId, c);
                    _elemCoreMpb.SetColor(ColorId, c);
                    _elemCoreMr.SetPropertyBlock(_elemCoreMpb);
                }
            }

            if (_skelAnim != null)
            {
                bool controlPaused = _freezeTimer > 0f || _externalStunned;
                _skelAnim.timeScale = IsDead ? 1f : (controlPaused ? 0f : (_actionLockTimer > 0f ? _attackTimeScale : (_currentLoopState == "move" ? _moveTimeScale : 1f)));
            }

            if (_meshRenderer != null && _mpb != null && !_mergeAbsorbing)
            {
                _meshRenderer.GetPropertyBlock(_mpb);
                _mpb.SetFloat(FlashAmountId, _hitFlashTimer > 0f ? (_hitFlashTimer / 0.09f) : 0f);
                _mpb.SetFloat(FreezeAmountId, _freezeTimer > 0f ? 1f : 0f);
                if (IsDead && _dieFadeTimer > 0f)
                {
                    float alpha = Mathf.Clamp01(_dieFadeTimer / 1.25f);
                    _mpb.SetColor(ColorId, new Color(1f, 1f, 1f, alpha));
                }
                else if (_externalStealthed)
                {
                    _mpb.SetColor(ColorId, new Color(0.78f, 0.90f, 1f, 0.45f));
                }
                else if (_externalPoison)
                {
                    _mpb.SetColor(ColorId, new Color(1f, 0.65f, 0.65f, 1f));
                }
                else
                {
                    _mpb.SetColor(ColorId, Color.white);
                }
                _meshRenderer.SetPropertyBlock(_mpb);
            }

            if (IsDead && _dieFadeTimer > 0f)
            {
                _dieFadeTimer -= dt;
                if (_shadowTransform != null)
                {
                    _shadowTransform.localScale *= Mathf.Clamp01(1f - dt * 1.4f);
                }
                if (_dieFadeTimer <= 0f)
                {
                    gameObject.SetActive(false);
                }
            }
        }
    }
}
