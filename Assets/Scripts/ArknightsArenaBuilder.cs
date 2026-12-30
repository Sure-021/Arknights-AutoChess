using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ArknightsAutoChess
{
    /// <summary>
    /// Procedurally constructs the 16x10 Arknights 2.5D URP Modern Tactical Esports Arena,
    /// high-tech 8-slot Bench staging deck above the shop dock, stepped spectator stands,
    /// perimeter LED ribbon boards, cantilevered floodlight towers, broadcast booths, and lighting.
    /// </summary>
    public class ArknightsArenaBuilder : MonoBehaviour
    {
        public const float ArenaWidth = 16f;
        public const float ArenaHeight = 10f;
        public const int BenchSlotCount = 8;
        public const float BenchZ = -1.425f;
        public const float BenchStartX = 2.05f;
        public const float BenchSpacing = 1.70f;

        public static Vector3 ArenaToWorld(float arenaX, float arenaY, float height = 0f)
        {
            return new Vector3(arenaX, height, ArenaHeight - arenaY);
        }

        public static Vector3 BenchSlotToWorld(int slotIndex)
        {
            int idx = Mathf.Clamp(slotIndex, 0, BenchSlotCount - 1);
            return new Vector3(BenchStartX + idx * BenchSpacing, 0.04f, BenchZ);
        }

        public static bool TryWorldToAllyTile(Vector3 worldPos, out float arenaX, out float arenaY)
        {
            arenaX = worldPos.x;
            arenaY = ArenaHeight - worldPos.z;
            if (worldPos.x >= 0f && worldPos.x <= ArenaWidth * 0.5f && worldPos.z >= 0f && worldPos.z <= ArenaHeight)
            {
                int col = Mathf.Clamp(Mathf.FloorToInt(worldPos.x), 0, Mathf.RoundToInt(ArenaWidth * 0.5f) - 1);
                int row = Mathf.Clamp(Mathf.FloorToInt(ArenaHeight - worldPos.z), 0, Mathf.RoundToInt(ArenaHeight) - 1);
                arenaX = col + 0.5f;
                arenaY = row + 0.5f;
                return true;
            }
            return false;
        }

        public static int TryWorldToBenchSlot(Vector3 worldPos)
        {
            if (worldPos.z < -2.75f || worldPos.z > -0.15f) return -1;
            int best = -1;
            float bestDist = 1.25f;
            for (int i = 0; i < BenchSlotCount; i++)
            {
                float dx = Mathf.Abs(worldPos.x - (BenchStartX + i * BenchSpacing));
                if (dx < bestDist)
                {
                    bestDist = dx;
                    best = i;
                }
            }
            return best;
        }

        public static void BuildArenaInScene()
        {
            var oldRoot = GameObject.Find("ArknightsArena");
            if (oldRoot != null) DestroyImmediate(oldRoot);

            var root = new GameObject("ArknightsArena");
            var director = root.AddComponent<ArenaStageDirector>();
            var unlitMatRef = Resources.Load<Material>("Materials/URPUnlitOpaqueRef");
            Shader unlit = unlitMatRef != null ? unlitMatRef.shader : null;
            if (unlit == null) unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlit == null) unlit = Shader.Find("Unlit/Color");

            var litMatRef = Resources.Load<Material>("Materials/URPLitRef");
            Shader lit = litMatRef != null ? litMatRef.shader : null;
            if (lit == null) lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) lit = unlit;

            var battleTex = Resources.Load<Texture2D>("Arena/modern_arena_battlefield");
            if (battleTex != null) { battleTex.wrapMode = TextureWrapMode.Clamp; battleTex.anisoLevel = 8; }
            var surroundTex = Resources.Load<Texture2D>("Arena/modern_arena_surround");
            if (surroundTex != null) { surroundTex.wrapMode = TextureWrapMode.Clamp; surroundTex.anisoLevel = 8; }

            Texture2D concreteGrain = CreateSubtleGrainTexture(64, 0.045f, 202, false);
            Texture2D brushedMetalGrain = CreateSubtleGrainTexture(64, 0.055f, 303, true);

            // Far horizon deep stadium slate base so viewport corners never show harsh void
            var horizon = GameObject.CreatePrimitive(PrimitiveType.Quad);
            horizon.name = "ArenaHorizonBase";
            horizon.transform.SetParent(root.transform, false);
            horizon.transform.position = new Vector3(ArenaWidth * 0.5f, -0.19f, 4.0f);
            horizon.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            horizon.transform.localScale = new Vector3(72f, 52f, 1f);
            DestroyImmediate(horizon.GetComponent<Collider>());
            horizon.GetComponent<Renderer>().sharedMaterial = CreateOpaqueTextureMat(unlitMatRef, unlit, null, new Color(0.06f, 0.08f, 0.12f));

            // Indoor stadium concrete concourse & technical apron floor
            var surround = GameObject.CreatePrimitive(PrimitiveType.Quad);
            surround.name = "ArenaSurroundFloor";
            surround.transform.SetParent(root.transform, false);
            surround.transform.position = new Vector3(ArenaWidth * 0.5f, -0.11f, 7.5f);
            surround.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            surround.transform.localScale = new Vector3(54f, 38f, 1f);
            DestroyImmediate(surround.GetComponent<Collider>());
            surround.GetComponent<Renderer>().sharedMaterial = CreateOpaqueTextureMat(
                unlitMatRef, unlit, surroundTex,
                surroundTex != null ? new Color(0.86f, 0.90f, 0.96f) : new Color(0.11f, 0.14f, 0.19f));

            // Raised stepped anodized gunmetal stage plinth covering combat court + front bench bay
            Material plinthMat = CreateLitColorMat(litMatRef, lit, new Color(0.12f, 0.15f, 0.20f), 0.28f, brushedMetalGrain, 4f, metallic: 0.42f);
            var outer = GameObject.CreatePrimitive(PrimitiveType.Cube);
            outer.name = "OuterPlatform";
            outer.transform.SetParent(root.transform, false);
            outer.transform.position = new Vector3(ArenaWidth * 0.5f, -0.09f, 4.10f);
            outer.transform.localScale = new Vector3(ArenaWidth + 1.00f, 0.16f, 13.4f);
            DestroyImmediate(outer.GetComponent<Collider>());
            outer.GetComponent<Renderer>().sharedMaterial = plinthMat;

            // Main 16x10 Modern Tactical Esports floor (kept readable medium-dark slate!)
            var floor = GameObject.CreatePrimitive(PrimitiveType.Quad);
            floor.name = "BattleFloor";
            floor.transform.SetParent(root.transform, false);
            floor.transform.position = new Vector3(ArenaWidth * 0.5f, 0f, ArenaHeight * 0.5f);
            floor.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            floor.transform.localScale = new Vector3(ArenaWidth, ArenaHeight, 1f);
            floor.GetComponent<Renderer>().sharedMaterial = CreateOpaqueTextureMat(
                unlitMatRef, unlit, battleTex,
                battleTex != null ? new Color(0.90f, 0.93f, 0.97f) : new Color(0.19f, 0.24f, 0.31f));

            // Crisp beveled brushed-aluminum perimeter curbs around the 16x10 court
            Material aluCurbMat = CreateLitColorMat(litMatRef, lit, new Color(0.49f, 0.55f, 0.62f), 0.45f, brushedMetalGrain, 6f, metallic: 0.55f);
            CreateLineStrip(root.transform, "ArenaCurbTop", new Vector3(ArenaWidth * 0.5f, 0.028f, ArenaHeight + 0.13f), new Vector3(ArenaWidth + 0.54f, 0.064f, 0.26f), aluCurbMat);
            CreateLineStrip(root.transform, "ArenaCurbBot", new Vector3(ArenaWidth * 0.5f, 0.028f, -0.11f), new Vector3(ArenaWidth + 0.54f, 0.064f, 0.22f), aluCurbMat);
            CreateLineStrip(root.transform, "ArenaCurbLeft", new Vector3(-0.13f, 0.028f, ArenaHeight * 0.5f), new Vector3(0.26f, 0.064f, ArenaHeight + 0.50f), aluCurbMat);
            CreateLineStrip(root.transform, "ArenaCurbRight", new Vector3(ArenaWidth + 0.13f, 0.028f, ArenaHeight * 0.5f), new Vector3(0.26f, 0.064f, ArenaHeight + 0.50f), aluCurbMat);

            // Recessed razor-thin HDR LED edge accents: cool cyan (left ally side) & warm amber (right enemy side)
            Material ledCyanMat = CreateHdrUnlitMat(unlitMatRef, unlit, new Color(0.32f, 1.32f, 1.85f, 1f));
            Material ledAmberMat = CreateHdrUnlitMat(unlitMatRef, unlit, new Color(1.68f, 0.90f, 0.28f, 1f));
            Material ledSilverMat = CreateHdrUnlitMat(unlitMatRef, unlit, new Color(0.95f, 1.02f, 1.12f, 1f));

            CreateLineStrip(root.transform, "LedEdgeTopL", new Vector3(ArenaWidth * 0.25f, 0.063f, ArenaHeight + 0.04f), new Vector3(ArenaWidth * 0.5f - 0.12f, 0.008f, 0.036f), ledCyanMat);
            CreateLineStrip(root.transform, "LedEdgeTopR", new Vector3(ArenaWidth * 0.75f, 0.063f, ArenaHeight + 0.04f), new Vector3(ArenaWidth * 0.5f - 0.12f, 0.008f, 0.036f), ledAmberMat);
            CreateLineStrip(root.transform, "LedEdgeBotL", new Vector3(ArenaWidth * 0.25f, 0.063f, -0.04f), new Vector3(ArenaWidth * 0.5f - 0.12f, 0.008f, 0.036f), ledCyanMat);
            CreateLineStrip(root.transform, "LedEdgeBotR", new Vector3(ArenaWidth * 0.75f, 0.063f, -0.04f), new Vector3(ArenaWidth * 0.5f - 0.12f, 0.008f, 0.036f), ledAmberMat);
            CreateLineStrip(root.transform, "LedEdgeLeft", new Vector3(-0.04f, 0.063f, ArenaHeight * 0.5f), new Vector3(0.036f, 0.008f, ArenaHeight - 0.08f), ledCyanMat);
            CreateLineStrip(root.transform, "LedEdgeRight", new Vector3(ArenaWidth + 0.04f, 0.063f, ArenaHeight * 0.5f), new Vector3(0.036f, 0.008f, ArenaHeight - 0.08f), ledAmberMat);
            director.CourtEdgeCyanMats.Add(ledCyanMat);
            director.CourtEdgeAmberMats.Add(ledAmberMat);

            // Subtle alternating 16x10 tactical cell sheen so every 1x1 tile reads clearly with zero noise
            var tilesRoot = new GameObject("TacticalTileSheen");
            tilesRoot.transform.SetParent(root.transform, false);
            Material tileSheenMat = CreateTransparentLineMat(unlit, new Color(0.76f, 0.87f, 0.98f, 0.045f), 2510);
            int cols = Mathf.RoundToInt(ArenaWidth);
            int rows = Mathf.RoundToInt(ArenaHeight);
            for (int x = 0; x < cols; x++)
            {
                for (int z = 0; z < rows; z++)
                {
                    if (((x + z) & 1) != 0) continue;
                    var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    q.name = $"Tile_{x}_{z}";
                    q.transform.SetParent(tilesRoot.transform, false);
                    q.transform.position = new Vector3(x + 0.5f, 0.003f, z + 0.5f);
                    q.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                    q.transform.localScale = new Vector3(0.98f, 0.98f, 1f);
                    DestroyImmediate(q.GetComponent<Collider>());
                    q.GetComponent<Renderer>().sharedMaterial = tileSheenMat;
                }
            }

            // Crisp translucent tactical grid lines (16x10)
            var gridContainer = new GameObject("GridLines");
            gridContainer.transform.SetParent(root.transform, false);
            Material gridMat = CreateTransparentLineMat(unlit, new Color(0.72f, 0.83f, 0.94f, 0.14f), 2520);
            Material centerMat = CreateTransparentLineMat(unlit, new Color(0.22f, 0.74f, 0.97f, 0.42f), 2525);
            Material borderMat = CreateTransparentLineMat(unlit, new Color(0.80f, 0.85f, 0.91f, 0.50f), 2525);

            int halfCols = cols / 2;
            for (int x = 0; x <= cols; x++)
            {
                bool isCenter = x == halfCols;
                bool isBorder = x == 0 || x == cols;
                float thick = isCenter ? 0.042f : isBorder ? 0.055f : 0.015f;
                Material m = isCenter ? centerMat : isBorder ? borderMat : gridMat;
                CreateLineStrip(gridContainer.transform, $"GridX_{x}", new Vector3(x, isCenter ? 0.009f : 0.006f, ArenaHeight * 0.5f), new Vector3(thick, 0.008f, ArenaHeight), m);
            }
            for (int z = 0; z <= rows; z++)
            {
                bool isBorder = z == 0 || z == rows;
                float thick = isBorder ? 0.055f : 0.015f;
                Material m = isBorder ? borderMat : gridMat;
                CreateLineStrip(gridContainer.transform, $"GridZ_{z}", new Vector3(ArenaWidth * 0.5f, 0.006f, z), new Vector3(ArenaWidth, 0.008f, thick), m);
            }

            // Minimalist silver-white center tactical chevrons at mid-court
            CreateLineStrip(gridContainer.transform, "CenterMarkerTop", new Vector3(halfCols, 0.012f, ArenaHeight - 0.18f), new Vector3(0.32f, 0.006f, 0.05f), ledSilverMat);
            CreateLineStrip(gridContainer.transform, "CenterMarkerBot", new Vector3(halfCols, 0.012f, 0.18f), new Vector3(0.32f, 0.006f, 0.05f), ledSilverMat);
            CreateLineStrip(gridContainer.transform, "CenterTickL", new Vector3(halfCols - 0.22f, 0.011f, ArenaHeight * 0.5f), new Vector3(0.03f, 0.005f, 0.55f), centerMat);
            CreateLineStrip(gridContainer.transform, "CenterTickR", new Vector3(halfCols + 0.22f, 0.011f, ArenaHeight * 0.5f), new Vector3(0.03f, 0.005f, 0.55f), centerMat);

            // Animated center holographic tactical reticle ring on the court floor
            BuildCenterHoloRing(root.transform, unlit, director);

            // Front High-Tech Tactical Staging Bench Bay ("待战区")
            BuildBenchArea(root.transform, litMatRef, lit, unlit, unlitMatRef, brushedMetalGrain, director);

            // Modern Esports Stadium Outer Architecture: apron, stands, glass rails, animated LED ribbons, volumetric beams, dust motes
            BuildOuterDecorations(root.transform, litMatRef, lit, unlit, unlitMatRef, concreteGrain, brushedMetalGrain, director);

            // Perspective 2.5D Stronghold Protocol camera framing (unchanged angle/FOV so HUD & drag stay exact)
            var cam = Camera.main;
            if (cam == null)
            {
                var camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                cam = camObj.AddComponent<Camera>();
            }
            cam.orthographic = false;
            cam.fieldOfView = 46f;
            cam.backgroundColor = new Color(0.06f, 0.09f, 0.13f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.transform.position = new Vector3(ArenaWidth * 0.5f, 15.4f, -9.1f);
            cam.transform.LookAt(new Vector3(ArenaWidth * 0.5f, 0f, 2.55f));
            var camData = cam.GetUniversalAdditionalCameraData();
            if (camData != null)
            {
                camData.renderPostProcessing = true;
                camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            }

            // Global URP post-processing (ACES tonemapping, crisp Bloom for LED strips/floods, steel/ivory split toning)
            BuildPostProcessingVolume(root.transform);

            // Main overhead cool-white arena floodlight
            var dirLight = Object.FindAnyObjectByType<Light>();
            if (dirLight != null)
            {
                dirLight.transform.rotation = Quaternion.Euler(56f, -24f, 0f);
                dirLight.intensity = 1.24f;
                dirLight.color = new Color(0.93f, 0.97f, 1.00f);
            }

            // Secondary non-shadow-casting cool rim/fill light for crisp architectural separation
            var fillObj = new GameObject("ArenaFillLight");
            fillObj.transform.SetParent(root.transform, false);
            var fillLight = fillObj.AddComponent<Light>();
            fillLight.type = LightType.Directional;
            fillLight.transform.rotation = Quaternion.Euler(42f, 145f, 0f);
            fillLight.intensity = 0.34f;
            fillLight.color = new Color(0.64f, 0.80f, 1.00f);
            fillLight.shadows = LightShadows.None;

            RenderSettings.ambientLight = new Color(0.24f, 0.30f, 0.38f);
        }

        private static void BuildPostProcessingVolume(Transform root)
        {
            var volObj = new GameObject("PostProcessVolume");
            volObj.transform.SetParent(root, false);
            var vol = volObj.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1f;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();

            var tm = profile.Add<Tonemapping>(true);
            tm.mode.Override(TonemappingMode.ACES);

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.08f);
            bloom.intensity.Override(0.36f);
            bloom.scatter.Override(0.64f);
            bloom.highQualityFiltering.Override(true);

            var ca = profile.Add<ColorAdjustments>(true);
            ca.postExposure.Override(0.10f);
            ca.contrast.Override(9f);
            ca.saturation.Override(-4f);

            var st = profile.Add<SplitToning>(true);
            st.shadows.Override(new Color(0.62f, 0.78f, 0.96f, 1f));
            st.highlights.Override(new Color(1.00f, 0.96f, 0.90f, 1f));
            st.balance.Override(-8f);

            var vig = profile.Add<Vignette>(true);
            vig.color.Override(new Color(0.02f, 0.04f, 0.08f, 1f));
            vig.intensity.Override(0.20f);
            vig.smoothness.Override(0.45f);

            vol.sharedProfile = profile;
        }

        private static Material CreateOpaqueTextureMat(Material unlitRef, Shader fallbackShader, Texture2D tex, Color tint)
        {
            var mat = unlitRef != null ? new Material(unlitRef) : new Material(fallbackShader);
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                mat.mainTexture = tex;
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            mat.color = tint;
            return mat;
        }

        private static Material CreateTransparentLineMat(Shader fallbackShader, Color color, int queue)
        {
            var refMat = Resources.Load<Material>("Materials/URPUnlitTransparentRef");
            var mat = refMat != null ? new Material(refMat) : new Material(fallbackShader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            mat.color = color;
            mat.SetFloat("_Surface", 1f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = queue;
            return mat;
        }

        private static void BuildBenchArea(Transform root, Material litMatRef, Shader lit, Shader unlit, Material unlitMatRef, Texture2D brushedGrain, ArenaStageDirector director)
        {
            var benchRoot = new GameObject("BenchArea");
            benchRoot.transform.SetParent(root, false);

            Material titaniumMat = CreateLitColorMat(litMatRef, lit, new Color(0.22f, 0.27f, 0.34f), 0.36f, brushedGrain, 4f, metallic: 0.48f);
            Material aluFrameMat = CreateLitColorMat(litMatRef, lit, new Color(0.32f, 0.38f, 0.46f), 0.42f, brushedGrain, 3f, metallic: 0.52f);
            Material deckSlabMat = CreateLitColorMat(litMatRef, lit, new Color(0.11f, 0.14f, 0.19f), 0.24f, brushedGrain, 5f, metallic: 0.30f);
            Material carbonPadMat = CreateLitColorMat(litMatRef, lit, new Color(0.07f, 0.09f, 0.13f), 0.16f, null, 1f, metallic: 0.22f);
            Material brushedGoldMat = CreateHdrUnlitMat(unlitMatRef, unlit, new Color(1.06f, 0.84f, 0.30f));
            Material ledCyanMat = CreateHdrUnlitMat(unlitMatRef, unlit, new Color(0.28f, 1.25f, 1.78f));
            Material ledAmberMat = CreateHdrUnlitMat(unlitMatRef, unlit, new Color(1.52f, 0.92f, 0.24f));
            Material innerCyanMat = CreateTransparentLineMat(unlit, new Color(0.26f, 0.84f, 1.00f, 0.34f), 2530);
            Material holoGlassMat = CreateTransparentLineMat(unlit, new Color(0.18f, 0.72f, 0.98f, 0.52f), 2540);

            // Stepped titanium-slate parapet divider separating combat court from bench bay
            CreateLineStrip(benchRoot.transform, "BenchSeparator", new Vector3(ArenaWidth * 0.5f, 0.042f, -0.31f), new Vector3(ArenaWidth + 0.54f, 0.084f, 0.24f), titaniumMat);
            CreateLineStrip(benchRoot.transform, "BenchLedTrimL", new Vector3(ArenaWidth * 0.25f, 0.088f, -0.31f), new Vector3(ArenaWidth * 0.5f - 0.18f, 0.012f, 0.038f), ledCyanMat);
            CreateLineStrip(benchRoot.transform, "BenchLedTrimR", new Vector3(ArenaWidth * 0.75f, 0.088f, -0.31f), new Vector3(ArenaWidth * 0.5f - 0.18f, 0.012f, 0.038f), ledAmberMat);

            // Beveled metallic corner pylons
            CreateLineStrip(benchRoot.transform, "BenchPillarL", new Vector3(-0.14f, 0.075f, -0.31f), new Vector3(0.30f, 0.15f, 0.30f), aluFrameMat);
            CreateLineStrip(benchRoot.transform, "BenchPillarR", new Vector3(ArenaWidth + 0.14f, 0.075f, -0.31f), new Vector3(0.30f, 0.15f, 0.30f), aluFrameMat);

            // Cantilevered dark gunmetal deck slab + brushed aluminum outer curbs
            CreateLineStrip(benchRoot.transform, "BenchDeckBase", new Vector3(ArenaWidth * 0.5f, -0.015f, BenchZ), new Vector3(ArenaWidth + 0.54f, 0.06f, 2.04f), deckSlabMat);
            CreateLineStrip(benchRoot.transform, "BenchCurbFront", new Vector3(ArenaWidth * 0.5f, 0.026f, BenchZ - 0.98f), new Vector3(ArenaWidth + 0.56f, 0.054f, 0.14f), aluFrameMat);
            CreateLineStrip(benchRoot.transform, "BenchCurbL", new Vector3(-0.18f, 0.026f, BenchZ), new Vector3(0.16f, 0.054f, 2.08f), aluFrameMat);
            CreateLineStrip(benchRoot.transform, "BenchCurbR", new Vector3(ArenaWidth + 0.18f, 0.026f, BenchZ), new Vector3(0.16f, 0.054f, 2.08f), aluFrameMat);
            CreateLineStrip(benchRoot.transform, "BenchFrontLed", new Vector3(ArenaWidth * 0.5f, 0.056f, BenchZ - 0.98f), new Vector3(ArenaWidth - 0.30f, 0.008f, 0.026f), ledCyanMat);

            // 2 Flanking Tactical Control Terminals / Holographic Status Pylons (replaces grass planters)
            float[] termXs = { 0.62f, ArenaWidth - 0.62f };
            for (int t = 0; t < termXs.Length; t++)
            {
                float tx = termXs[t];
                float inward = t == 0 ? 1f : -1f;
                var trm = new GameObject($"TacticalTerminal_{t}").transform;
                trm.SetParent(benchRoot.transform, false);

                CreateLineStrip(trm, "Base", new Vector3(tx, 0.06f, BenchZ), new Vector3(0.86f, 0.09f, 1.18f), titaniumMat);
                CreateLineStrip(trm, "Pedestal", new Vector3(tx, 0.24f, BenchZ + 0.08f), new Vector3(0.54f, 0.32f, 0.68f), aluFrameMat);
                CreateBox(trm, "ScreenBezel", new Vector3(tx + inward * 0.04f, 0.44f, BenchZ + 0.04f), new Vector3(0.62f, 0.06f, 0.86f), deckSlabMat, Quaternion.Euler(22f, 0f, -inward * 12f));
                CreateBox(trm, "HoloScreen", new Vector3(tx + inward * 0.04f, 0.475f, BenchZ + 0.04f), new Vector3(0.50f, 0.015f, 0.72f), holoGlassMat, Quaternion.Euler(22f, 0f, -inward * 12f));
                CreateLineStrip(trm, "StatusLedA", new Vector3(tx - inward * 0.24f, 0.26f, BenchZ - 0.29f), new Vector3(0.06f, 0.18f, 0.02f), ledCyanMat);
                CreateLineStrip(trm, "StatusLedB", new Vector3(tx - inward * 0.14f, 0.22f, BenchZ - 0.29f), new Vector3(0.06f, 0.12f, 0.02f), ledAmberMat);
            }

            // 8 Sculpted high-tech staging pads (beveled aluminum frame, carbon-slate center, cyan inner line, gold corner brackets)
            const float brkLen = 0.26f;
            const float brkThick = 0.034f;
            const float halfX = 0.72f;
            const float halfZ = 0.59f;

            for (int i = 0; i < BenchSlotCount; i++)
            {
                float sx = BenchStartX + i * BenchSpacing;

                CreateLineStrip(benchRoot.transform, $"BenchBase_{i}", new Vector3(sx, 0.024f, BenchZ), new Vector3(1.48f, 0.026f, 1.22f), aluFrameMat);
                CreateLineStrip(benchRoot.transform, $"BenchPad_{i}", new Vector3(sx, 0.032f, BenchZ), new Vector3(1.36f, 0.034f, 1.10f), carbonPadMat);

                CreateLineStrip(benchRoot.transform, $"PadInnerTop_{i}", new Vector3(sx, 0.050f, BenchZ + 0.54f), new Vector3(1.35f, 0.006f, 0.018f), innerCyanMat);
                CreateLineStrip(benchRoot.transform, $"PadInnerBot_{i}", new Vector3(sx, 0.050f, BenchZ - 0.54f), new Vector3(1.35f, 0.006f, 0.018f), innerCyanMat);
                CreateLineStrip(benchRoot.transform, $"PadInnerL_{i}", new Vector3(sx - 0.67f, 0.050f, BenchZ), new Vector3(0.018f, 0.006f, 1.09f), innerCyanMat);
                CreateLineStrip(benchRoot.transform, $"PadInnerR_{i}", new Vector3(sx + 0.67f, 0.050f, BenchZ), new Vector3(0.018f, 0.006f, 1.09f), innerCyanMat);

                // Controllable front-edge LED status strip (breathes for active bench-engine units)
                Material slotLedMat = CreateHdrUnlitMat(unlitMatRef, unlit, new Color(0.20f, 0.54f, 0.72f));
                if (director != null && i < director.BenchSlotLedMats.Length) director.BenchSlotLedMats[i] = slotLedMat;
                CreateLineStrip(benchRoot.transform, $"PadFrontLed_{i}", new Vector3(sx, 0.051f, BenchZ - 0.59f), new Vector3(0.62f, 0.009f, 0.034f), slotLedMat);

                // 4 Brushed-gold corner L-brackets
                CreateLineStrip(benchRoot.transform, $"PadBrkTLH_{i}", new Vector3(sx - halfX + brkLen * 0.5f, 0.052f, BenchZ + halfZ), new Vector3(brkLen, 0.008f, brkThick), brushedGoldMat);
                CreateLineStrip(benchRoot.transform, $"PadBrkTLV_{i}", new Vector3(sx - halfX, 0.052f, BenchZ + halfZ - brkLen * 0.5f), new Vector3(brkThick, 0.008f, brkLen), brushedGoldMat);
                CreateLineStrip(benchRoot.transform, $"PadBrkTRH_{i}", new Vector3(sx + halfX - brkLen * 0.5f, 0.052f, BenchZ + halfZ), new Vector3(brkLen, 0.008f, brkThick), brushedGoldMat);
                CreateLineStrip(benchRoot.transform, $"PadBrkTRV_{i}", new Vector3(sx + halfX, 0.052f, BenchZ + halfZ - brkLen * 0.5f), new Vector3(brkThick, 0.008f, brkLen), brushedGoldMat);
                CreateLineStrip(benchRoot.transform, $"PadBrkBLH_{i}", new Vector3(sx - halfX + brkLen * 0.5f, 0.052f, BenchZ - halfZ), new Vector3(brkLen, 0.008f, brkThick), brushedGoldMat);
                CreateLineStrip(benchRoot.transform, $"PadBrkBLV_{i}", new Vector3(sx - halfX, 0.052f, BenchZ - halfZ + brkLen * 0.5f), new Vector3(brkThick, 0.008f, brkLen), brushedGoldMat);
                CreateLineStrip(benchRoot.transform, $"PadBrkBRH_{i}", new Vector3(sx + halfX - brkLen * 0.5f, 0.052f, BenchZ - halfZ), new Vector3(brkLen, 0.008f, brkThick), brushedGoldMat);
                CreateLineStrip(benchRoot.transform, $"PadBrkBRV_{i}", new Vector3(sx + halfX, 0.052f, BenchZ - halfZ + brkLen * 0.5f), new Vector3(brkThick, 0.008f, brkLen), brushedGoldMat);
            }
        }

        private static void BuildOuterDecorations(
            Transform root, Material litMatRef, Shader lit, Shader unlit, Material unlitMatRef,
            Texture2D concreteGrain, Texture2D brushedGrain, ArenaStageDirector director)
        {
            var deco = new GameObject("OuterDecorations").transform;
            deco.SetParent(root, false);

            // Architectural materials palette
            Material apronMat = CreateLitColorMat(litMatRef, lit, new Color(0.14f, 0.17f, 0.22f), 0.16f, concreteGrain, 6f, metallic: 0.15f);
            Material concRiserMat = CreateLitColorMat(litMatRef, lit, new Color(0.18f, 0.22f, 0.28f), 0.12f, concreteGrain, 5f, metallic: 0.10f);
            Material treadDarkMat = CreateLitColorMat(litMatRef, lit, new Color(0.11f, 0.14f, 0.19f), 0.10f, concreteGrain, 4f, metallic: 0.12f);
            Material steelDarkMat = CreateLitColorMat(litMatRef, lit, new Color(0.16f, 0.20f, 0.26f), 0.44f, brushedGrain, 4f, metallic: 0.65f);
            Material steelLightMat = CreateLitColorMat(litMatRef, lit, new Color(0.46f, 0.52f, 0.60f), 0.52f, brushedGrain, 4f, metallic: 0.68f);
            Material seatNavyMat = CreateLitColorMat(litMatRef, lit, new Color(0.12f, 0.17f, 0.26f), 0.22f, null, 1f, metallic: 0.08f);
            Material seatAccentMat = CreateLitColorMat(litMatRef, lit, new Color(0.16f, 0.28f, 0.38f), 0.24f, null, 1f, metallic: 0.10f);
            Material caseBodyMat = CreateLitColorMat(litMatRef, lit, new Color(0.10f, 0.13f, 0.17f), 0.32f, brushedGrain, 2f, metallic: 0.50f);

            Material glassRailMat = CreateTransparentLineMat(unlit, new Color(0.55f, 0.78f, 0.96f, 0.20f), 2550);
            Material boothGlassMat = CreateTransparentLineMat(unlit, new Color(0.52f, 0.76f, 0.96f, 0.10f), 2600);

            Material ledCyan = CreateHdrUnlitMat(unlitMatRef, unlit, new Color(0.24f, 1.25f, 1.85f));
            Material ledCyanSoft = CreateHdrUnlitMat(unlitMatRef, unlit, new Color(0.16f, 0.78f, 1.18f));
            Material ledAmber = CreateHdrUnlitMat(unlitMatRef, unlit, new Color(1.62f, 0.90f, 0.22f));
            Material ledWhite = CreateHdrUnlitMat(unlitMatRef, unlit, new Color(1.85f, 1.92f, 2.05f));
            Material boothWarmGlow = CreateHdrUnlitMat(unlitMatRef, unlit, new Color(1.45f, 1.08f, 0.58f));
            Material boardBlackMat = CreateLitColorMat(litMatRef, lit, new Color(0.05f, 0.06f, 0.09f), 0.28f, null, 1f, metallic: 0.35f);

            // 1. Technical concrete apron walkways, cable trays & steel safety bollards (pulled inward with LED ribbons)
            var apronRoot = new GameObject("TechnicalApron").transform;
            apronRoot.SetParent(deco, false);
            float walkY = -0.095f;
            float[] sideWalkXs = { -0.88f, ArenaWidth + 0.88f };
            for (int s = 0; s < sideWalkXs.Length; s++)
            {
                float wx = sideWalkXs[s];
                float dir = s == 0 ? -1f : 1f;
                string tag = s == 0 ? "L" : "R";
                Material sideLed = s == 0 ? ledCyanSoft : ledAmber;

                CreateLineStrip(apronRoot, $"Apron_{tag}", new Vector3(wx, walkY, 4.10f), new Vector3(0.90f, 0.045f, 13.7f), apronMat);
                CreateLineStrip(apronRoot, $"CableTray_{tag}", new Vector3(wx + dir * 0.20f, walkY + 0.025f, 4.10f), new Vector3(0.18f, 0.012f, 13.2f), steelDarkMat);
                CreateLineStrip(apronRoot, $"GuideStrip_{tag}", new Vector3(wx - dir * 0.22f, walkY + 0.026f, 4.05f), new Vector3(0.032f, 0.006f, 12.50f), sideLed);

                for (float jz = -2.0f; jz <= 10.2f; jz += 1.6f)
                {
                    CreateLineStrip(apronRoot, $"ApronJoint_{tag}_{jz:F0}", new Vector3(wx, walkY + 0.024f, jz), new Vector3(0.86f, 0.005f, 0.04f), steelDarkMat);
                }

                // Steel safety bollards kept clear of both the tilted LED ribbon and front guide strip
                float[] bollardZs = { -2.15f, -0.55f, 9.55f };
                for (int b = 0; b < bollardZs.Length; b++)
                {
                    float bx = wx + dir * 0.02f;
                    CreateCylinder(apronRoot, $"Bollard_{tag}_{b}", new Vector3(bx, 0.18f, bollardZs[b]), new Vector3(0.085f, 0.24f, 0.085f), steelDarkMat);
                    CreateCylinder(apronRoot, $"BollardRing_{tag}_{b}", new Vector3(bx, 0.36f, bollardZs[b]), new Vector3(0.092f, 0.018f, 0.092f), sideLed);
                }
            }
            // Continuous chamfered back apron walkway & 45° mitered floor guide strips
            CreateLineStrip(apronRoot, "Apron_Back", new Vector3(ArenaWidth * 0.5f, walkY - 0.002f, 11.15f), new Vector3(24.2f, 0.045f, 1.55f), apronMat);
            CreateLineStrip(apronRoot, "GuideStrip_BackL", new Vector3(3.835f, walkY + 0.026f, 10.65f), new Vector3(8.29f, 0.006f, 0.032f), ledCyanSoft);
            CreateLineStrip(apronRoot, "GuideStrip_BackR", new Vector3(12.165f, walkY + 0.026f, 10.65f), new Vector3(8.29f, 0.006f, 0.032f), ledAmber);
            CreateBox(apronRoot, "GuideStrip_CornerL", new Vector3(-0.485f, walkY + 0.026f, 10.475f), new Vector3(0.032f, 0.006f, 0.52f), ledCyanSoft, Quaternion.Euler(0f, 45f, 0f));
            CreateBox(apronRoot, "GuideStrip_CornerR", new Vector3(ArenaWidth + 0.485f, walkY + 0.026f, 10.475f), new Vector3(0.032f, 0.006f, 0.52f), ledAmber, Quaternion.Euler(0f, -45f, 0f));

            // Low front-corner apron link curbs bridging bench deck curbs to front pylons & stand edges
            CreateLineStrip(apronRoot, "FrontApronLink_L", new Vector3(-0.80f, 0.01f, -2.35f), new Vector3(1.12f, 0.08f, 0.22f), steelDarkMat);
            CreateLineStrip(apronRoot, "FrontApronLink_R", new Vector3(ArenaWidth + 0.80f, 0.01f, -2.35f), new Vector3(1.12f, 0.08f, 0.22f), steelDarkMat);
            CreateLineStrip(apronRoot, "FrontApronLed_L", new Vector3(-0.80f, 0.054f, -2.35f), new Vector3(1.00f, 0.012f, 0.032f), ledCyanSoft);
            CreateLineStrip(apronRoot, "FrontApronLed_R", new Vector3(ArenaWidth + 0.80f, 0.054f, -2.35f), new Vector3(1.00f, 0.012f, 0.032f), ledAmber);

            // 2. Dynamic Shader-Driven Perimeter LED Ribbon Boards (sides pulled inward 0.86m to x = -1.20 / ArenaWidth + 1.20)
            var ledRoot = new GameObject("PerimeterLedRibbons").transform;
            ledRoot.SetParent(deco, false);
            var ledRefMat = Resources.Load<Material>("Materials/ArenaLedRibbonRef");
            Shader ledShader = ledRefMat != null ? ledRefMat.shader : Shader.Find("Custom/ArenaLedRibbonURP");
            if (ledShader == null) ledShader = unlit;

            BuildLedRibbonStrip(ledRoot, "LedRibbon_L", new Vector3(-1.20f, 0.17f, 4.275f), 11.95f, 0.42f, 90f, boardBlackMat, steelLightMat, ledRefMat, ledShader, director);
            BuildLedRibbonStrip(ledRoot, "LedRibbon_R", new Vector3(ArenaWidth + 1.20f, 0.17f, 4.275f), 11.95f, 0.42f, -90f, boardBlackMat, steelLightMat, ledRefMat, ledShader, director);
            BuildLedRibbonStrip(ledRoot, "LedRibbon_Back", new Vector3(ArenaWidth * 0.5f, 0.17f, 11.35f), 16.20f, 0.42f, 180f, boardBlackMat, steelLightMat, ledRefMat, ledShader, director);
            BuildLedRibbonStrip(ledRoot, "LedRibbon_Corner_L", new Vector3(-0.65f, 0.17f, 10.80f), 1.64f, 0.42f, 135f, boardBlackMat, steelLightMat, ledRefMat, ledShader, director);
            BuildLedRibbonStrip(ledRoot, "LedRibbon_Corner_R", new Vector3(ArenaWidth + 0.65f, 0.17f, 10.80f), 1.64f, 0.42f, -135f, boardBlackMat, steelLightMat, ledRefMat, ledShader, director);

            // Slim brushed-steel vertical corner joiner mullions tucked slightly behind screen face
            Vector3[] ribbonJoints =
            {
                new Vector3(-1.25f, 0.17f, 10.21f),
                new Vector3(-0.06f, 0.17f, 11.40f),
                new Vector3(ArenaWidth + 0.06f, 0.17f, 11.40f),
                new Vector3(ArenaWidth + 1.25f, 0.17f, 10.21f),
            };
            for (int rj = 0; rj < ribbonJoints.Length; rj++)
            {
                CreateLineStrip(ledRoot, $"LedCornerMullion_{rj}", ribbonJoints[rj], new Vector3(0.13f, 0.45f, 0.13f), steelLightMat);
            }

            // 3. Mercedes-Benz Arena Inspired 3-Deck Curved Bowl (Lower Navy/Teal -> Cantilevered Suite/Club Ring -> Smoked Bronze/Charcoal Upper)
            var standsRoot = new GameObject("SpectatorStands").transform;
            standsRoot.SetParent(deco, false);

            const int TierCount = 8;
            const float TierDepth = 0.68f;
            const float LowerStepY = 0.34f;
            const float UpperStepY = 0.38f;
            const float Tier0TopY = 0.24f;
            const float DeckJumpY = 0.42f; // Cantilevered Suite/Club belt vertical jump between Lower (t=0..3) and Upper (t=4..7)
            const float SeatScale = 0.64f;
            const float SeatPitch = 0.37f;
            const float SideEdgeOffset = 2.19f;
            const float CornerCenterX = -0.19f;
            const float CornerCenterZ = 10.15f;
            const float CornerR0 = 2.00f; // Exact tangency to Left x=-2.19 and Back z=12.15
            const float Tan15 = 0.26794919f;
            const float Cos15 = 0.96592583f;
            const float EmbVomHalfClear = 0.58f;

            float GetTierTopY(int tier)
            {
                return tier < 4
                    ? Tier0TopY + tier * LowerStepY
                    : Tier0TopY + 3 * LowerStepY + DeckJumpY + (tier - 3) * UpperStepY;
            }

            // 3-facet circular corner vertices along 180°, 150°, 120°, 90° (k = 0..3)
            Vector2 GetCornerL(float r, int k)
            {
                float R = CornerR0 + r;
                float rad = (180f - k * 30f) * Mathf.Deg2Rad;
                return new Vector2(CornerCenterX + R * Mathf.Cos(rad), CornerCenterZ + R * Mathf.Sin(rad));
            }
            Vector2 GetCornerR(float r, int k)
            {
                Vector2 p = GetCornerL(r, k);
                return new Vector2(ArenaWidth - p.x, p.y);
            }

            Texture2D fabricGrain = CreateSubtleGrainTexture(64, 0.035f, 404, false);
            Material seatFrameMat = CreateLitColorMat(litMatRef, lit, new Color(0.10f, 0.13f, 0.18f), 0.46f, brushedGrain, 3f, metallic: 0.72f);
            Material seatTrimAluMat = CreateLitColorMat(litMatRef, lit, new Color(0.58f, 0.65f, 0.74f), 0.62f, brushedGrain, 2f, metallic: 0.78f);
            Material seatTrimGoldMat = CreateLitColorMat(litMatRef, lit, new Color(0.76f, 0.62f, 0.28f), 0.58f, brushedGrain, 2f, metallic: 0.74f);
            Material seatNavyFab = CreateLitColorMat(litMatRef, lit, new Color(0.14f, 0.21f, 0.33f), 0.14f, fabricGrain, 4f, metallic: 0.04f);
            Material seatTealFab = CreateLitColorMat(litMatRef, lit, new Color(0.18f, 0.35f, 0.48f), 0.14f, fabricGrain, 4f, metallic: 0.04f);
            Material seatCharcoalFab = CreateLitColorMat(litMatRef, lit, new Color(0.17f, 0.20f, 0.27f), 0.14f, fabricGrain, 4f, metallic: 0.04f);
            Material seatVipFab = CreateLitColorMat(litMatRef, lit, new Color(0.22f, 0.30f, 0.46f), 0.16f, fabricGrain, 4f, metallic: 0.06f);
            Material seatUpperBronzeFab = CreateLitColorMat(litMatRef, lit, new Color(0.40f, 0.28f, 0.19f), 0.15f, fabricGrain, 4f, metallic: 0.06f);
            Material seatShadowMat = CreateTransparentLineMat(unlit, new Color(0.02f, 0.03f, 0.05f, 0.42f), 2515);
            Material stairTreadMat = CreateLitColorMat(litMatRef, lit, new Color(0.26f, 0.31f, 0.39f), 0.18f, concreteGrain, 6f, metallic: 0.14f);
            Material stairLedCyan = CreateHdrUnlitMat(unlitMatRef, unlit, new Color(0.45f, 1.15f, 1.48f));
            Material stairLedAmber = CreateHdrUnlitMat(unlitMatRef, unlit, new Color(1.48f, 1.05f, 0.48f));

            // Mid-Bowl Cantilevered Suite / Club Ring Materials
            Material suiteGlassDarkMat = CreateTransparentLineMat(unlit, new Color(0.08f, 0.13f, 0.20f, 0.72f), 2555);
            Material suiteInteriorBackMat = CreateLitColorMat(litMatRef, lit, new Color(0.04f, 0.05f, 0.08f), 0.12f, null, 1f, metallic: 0.15f);
            Material suiteWarmCoveMat = CreateHdrUnlitMat(unlitMatRef, unlit, new Color(1.35f, 0.96f, 0.48f));

            Mesh seatMesh = CreateErgonomicStadiumSeatMesh();
            Material[] matsNavy = { seatFrameMat, seatNavyFab, seatTrimAluMat };
            Material[] matsTeal = { seatFrameMat, seatTealFab, seatTrimAluMat };
            Material[] matsCharcoal = { seatFrameMat, seatCharcoalFab, seatTrimAluMat };
            Material[] matsVip = { seatFrameMat, seatVipFab, seatTrimGoldMat };
            Material[] matsUpperBronze = { seatFrameMat, seatUpperBronzeFab, seatTrimGoldMat };

            var navyMatrices = new System.Collections.Generic.List<Matrix4x4>(1024);
            var tealMatrices = new System.Collections.Generic.List<Matrix4x4>(384);
            var charcoalMatrices = new System.Collections.Generic.List<Matrix4x4>(768);
            var vipMatrices = new System.Collections.Generic.List<Matrix4x4>(64);
            var upperBronzeMatrices = new System.Collections.Generic.List<Matrix4x4>(768);

            float[] bayStarts = { -1.55f, 3.08f, 7.72f };
            float[] aisleZs = { 2.60f, 7.25f };
            Vector3 seatScaleVec = Vector3.one * SeatScale;

            // Concentric curved glass balustrades (3-facet circular corners R = CornerR0 - 0.20 = 1.80m)
            CreateLineStrip(standsRoot, "GlassRail_L", new Vector3(-1.99f, 0.20f, 4.20f), new Vector3(0.042f, 0.34f, 11.90f), glassRailMat);
            CreateLineStrip(standsRoot, "HandRail_L", new Vector3(-1.99f, 0.38f, 4.20f), new Vector3(0.065f, 0.04f, 11.94f), steelLightMat);
            CreateLineStrip(standsRoot, "GlassRail_R", new Vector3(ArenaWidth + 1.99f, 0.20f, 4.20f), new Vector3(0.042f, 0.34f, 11.90f), glassRailMat);
            CreateLineStrip(standsRoot, "HandRail_R", new Vector3(ArenaWidth + 1.99f, 0.38f, 4.20f), new Vector3(0.065f, 0.04f, 11.94f), steelLightMat);
            CreateLineStrip(standsRoot, "BackGlassRail", new Vector3(ArenaWidth * 0.5f, 0.20f, 11.95f), new Vector3(16.38f, 0.34f, 0.042f), glassRailMat);
            CreateLineStrip(standsRoot, "BackHandRail", new Vector3(ArenaWidth * 0.5f, 0.38f, 11.95f), new Vector3(16.38f, 0.04f, 0.065f), steelLightMat);

            for (int w = 0; w < 3; w++)
            {
                Vector2 gLA = GetCornerL(-0.20f, w);
                Vector2 gLB = GetCornerL(-0.20f, w + 1);
                Vector2 gLu = (gLB - gLA).normalized;
                float gLLen = Vector2.Distance(gLA, gLB);
                Vector2 gLMid = (gLA + gLB) * 0.5f;
                Quaternion gLRot = Quaternion.Euler(0f, -Mathf.Atan2(gLu.y, gLu.x) * Mathf.Rad2Deg, 0f);
                CreateBox(standsRoot, $"GlassRail_CornerL_{w}", new Vector3(gLMid.x, 0.20f, gLMid.y), new Vector3(gLLen, 0.34f, 0.042f), glassRailMat, gLRot);
                CreateBox(standsRoot, $"HandRail_CornerL_{w}", new Vector3(gLMid.x, 0.38f, gLMid.y), new Vector3(gLLen + 0.04f, 0.04f, 0.065f), steelLightMat, gLRot);

                Vector2 gRA = GetCornerR(-0.20f, w + 1);
                Vector2 gRB = GetCornerR(-0.20f, w);
                Vector2 gRu = (gRB - gRA).normalized;
                float gRLen = Vector2.Distance(gRA, gRB);
                Vector2 gRMid = (gRA + gRB) * 0.5f;
                Quaternion gRRot = Quaternion.Euler(0f, -Mathf.Atan2(gRu.y, gRu.x) * Mathf.Rad2Deg, 0f);
                CreateBox(standsRoot, $"GlassRail_CornerR_{w}", new Vector3(gRMid.x, 0.20f, gRMid.y), new Vector3(gRLen, 0.34f, 0.042f), glassRailMat, gRRot);
                CreateBox(standsRoot, $"HandRail_CornerR_{w}", new Vector3(gRMid.x, 0.38f, gRMid.y), new Vector3(gRLen + 0.04f, 0.04f, 0.065f), steelLightMat, gRRot);
            }

            // Slender structural glass-clamp posts spaced along front straight, back & curved corners
            for (float pz = -1.65f; pz <= 9.5f; pz += 1.75f)
            {
                CreateLineStrip(standsRoot, $"RailClamp_L_{pz:F1}", new Vector3(-1.99f, 0.20f, pz), new Vector3(0.056f, 0.36f, 0.042f), steelDarkMat);
                CreateLineStrip(standsRoot, $"RailClamp_R_{pz:F1}", new Vector3(ArenaWidth + 1.99f, 0.20f, pz), new Vector3(0.056f, 0.36f, 0.042f), steelDarkMat);
            }
            for (float px = 0.9f; px <= ArenaWidth - 0.8f; px += 2.05f)
            {
                CreateLineStrip(standsRoot, $"BackRailClamp_{px:F1}", new Vector3(px, 0.20f, 11.95f), new Vector3(0.042f, 0.36f, 0.056f), steelDarkMat);
            }
            for (int k = 0; k < 4; k++)
            {
                Vector2 pCL = GetCornerL(-0.20f, k);
                Vector2 pCR = GetCornerR(-0.20f, k);
                CreateLineStrip(standsRoot, $"CornerRailPost_L_{k}", new Vector3(pCL.x, 0.20f, pCL.y), new Vector3(0.055f, 0.38f, 0.055f), steelDarkMat);
                CreateLineStrip(standsRoot, $"CornerRailPost_R_{k}", new Vector3(pCR.x, 0.20f, pCR.y), new Vector3(0.055f, 0.38f, 0.055f), steelDarkMat);
            }

            // 9 Flush Trapezoidal Riser Segments per Tier across all 8 Tiers (3-facet curved corners, zero overlap / zero z-fighting!)
            Quaternion backSeatRot = Quaternion.Euler(0f, 90f, 0f);
            const float StairWidth = 0.54f;
            const float CheekOff = StairWidth * 0.5f + 0.025f;
            float cornerInset15 = CheekOff / Cos15;

            for (int t = 0; t < TierCount; t++)
            {
                float r0 = t * TierDepth;
                float r1 = (t + 1) * TierDepth;
                float rMid = r0 + 0.40f;
                float topY = GetTierTopY(t);
                Material riserMat = t % 2 == 0 ? concRiserMat : treadDarkMat;

                Vector2 L0_0 = GetCornerL(r0, 0), L1_0 = GetCornerL(r0, 1), L2_0 = GetCornerL(r0, 2), L3_0 = GetCornerL(r0, 3);
                Vector2 L0_1 = GetCornerL(r1, 0), L1_1 = GetCornerL(r1, 1), L2_1 = GetCornerL(r1, 2), L3_1 = GetCornerL(r1, 3);
                Vector2 R0_0 = GetCornerR(r0, 0), R1_0 = GetCornerR(r0, 1), R2_0 = GetCornerR(r0, 2), R3_0 = GetCornerR(r0, 3);
                Vector2 R0_1 = GetCornerR(r1, 0), R1_1 = GetCornerR(r1, 1), R2_1 = GetCornerR(r1, 2), R3_1 = GetCornerR(r1, 3);

                CreateTrapezoidPrism(standsRoot, $"Riser_L_{t}", new Vector2(-SideEdgeOffset - r0, -2.00f), L0_0, L0_1, new Vector2(-SideEdgeOffset - r1, -2.00f), -0.14f, topY, riserMat);
                CreateTrapezoidPrism(standsRoot, $"Riser_CornerL0_{t}", L0_0, L1_0, L1_1, L0_1, -0.14f, topY, riserMat);
                CreateTrapezoidPrism(standsRoot, $"Riser_CornerL1_{t}", L1_0, L2_0, L2_1, L1_1, -0.14f, topY, riserMat);
                CreateTrapezoidPrism(standsRoot, $"Riser_CornerL2_{t}", L2_0, L3_0, L3_1, L2_1, -0.14f, topY, riserMat);
                CreateTrapezoidPrism(standsRoot, $"Riser_Back_{t}", L3_0, R3_0, R3_1, L3_1, -0.14f, topY, riserMat);
                CreateTrapezoidPrism(standsRoot, $"Riser_CornerR2_{t}", R3_0, R2_0, R2_1, R3_1, -0.14f, topY, riserMat);
                CreateTrapezoidPrism(standsRoot, $"Riser_CornerR1_{t}", R2_0, R1_0, R1_1, R2_1, -0.14f, topY, riserMat);
                CreateTrapezoidPrism(standsRoot, $"Riser_CornerR0_{t}", R1_0, R0_0, R0_1, R1_1, -0.14f, topY, riserMat);
                CreateTrapezoidPrism(standsRoot, $"Riser_R_{t}", R0_0, new Vector2(ArenaWidth + SideEdgeOffset + r0, -2.00f), new Vector2(ArenaWidth + SideEdgeOffset + r1, -2.00f), R0_1, -0.14f, topY, riserMat);

                // Under-step LED accents broken cleanly at stair cheeks (Tier 4 uses the Cantilevered Suite/Club Fascia Belt instead!)
                if (t != 4)
                {
                    Material ledL = t == 5 ? ledCyan : ledCyanSoft;
                    Material ledR = ledAmber;

                    // Segmented straight-side StepLeds (Bay 0, Bay 1, Bay 2 stopping flush at stair cheeks)
                    float[] segMins = { -1.70f, aisleZs[0] + CheekOff, aisleZs[1] + CheekOff };
                    float[] segMaxs = { aisleZs[0] - CheekOff, aisleZs[1] - CheekOff, CornerCenterZ - CheekOff };
                    for (int sg = 0; sg < 3; sg++)
                    {
                        float sLen = segMaxs[sg] - segMins[sg];
                        if (sLen <= 0.15f) continue;
                        float sMid = (segMins[sg] + segMaxs[sg]) * 0.5f;
                        CreateLineStrip(standsRoot, $"StepLed_L_{t}_{sg}", new Vector3(L0_0.x + 0.005f, topY - 0.04f, sMid), new Vector3(0.020f, 0.026f, sLen), ledL);
                        CreateLineStrip(standsRoot, $"StepLed_R_{t}_{sg}", new Vector3(R0_0.x - 0.005f, topY - 0.04f, sMid), new Vector3(0.020f, 0.026f, sLen), ledR);
                    }

                    // 3 Curved Corner wedge StepLeds
                    for (int w = 0; w < 3; w++)
                    {
                        Vector2 pLA = GetCornerL(r0, w);
                        Vector2 pLB = GetCornerL(r0, w + 1);
                        Vector2 uL = (pLB - pLA).normalized;
                        Vector2 inL = new Vector2(uL.y, -uL.x);
                        float trimLA = (w == 0) ? cornerInset15 : 0f;
                        float trimLB = (w == 2) ? cornerInset15 : 0f;
                        float lLen = Vector2.Distance(pLA, pLB) - trimLA - trimLB;
                        if (lLen > 0.12f)
                        {
                            Vector2 midL = pLA + uL * (trimLA + lLen * 0.5f) + inL * 0.005f;
                            Quaternion rotL = Quaternion.Euler(0f, -Mathf.Atan2(uL.y, uL.x) * Mathf.Rad2Deg, 0f);
                            CreateBox(standsRoot, $"StepLed_CornerL{w}_{t}", new Vector3(midL.x, topY - 0.04f, midL.y), new Vector3(lLen, 0.026f, 0.020f), ledL, rotL);
                        }

                        Vector2 pRA = GetCornerR(r0, w + 1);
                        Vector2 pRB = GetCornerR(r0, w);
                        Vector2 uR = (pRB - pRA).normalized;
                        Vector2 inR = new Vector2(uR.y, -uR.x);
                        float trimRA = (w == 2) ? cornerInset15 : 0f;
                        float trimRB = (w == 0) ? cornerInset15 : 0f;
                        float rLen = Vector2.Distance(pRA, pRB) - trimRA - trimRB;
                        if (rLen > 0.12f)
                        {
                            Vector2 midR = pRA + uR * (trimRA + rLen * 0.5f) + inR * 0.005f;
                            Quaternion rotR = Quaternion.Euler(0f, -Mathf.Atan2(uR.y, uR.x) * Mathf.Rad2Deg, 0f);
                            CreateBox(standsRoot, $"StepLed_CornerR{w}_{t}", new Vector3(midR.x, topY - 0.04f, midR.y), new Vector3(rLen, 0.026f, 0.020f), ledR, rotR);
                        }
                    }

                    // Back-side LED outer flank wings (center stays dark matte behind top trait badges!)
                    if (t < 7)
                    {
                        float ledZ = L3_0.y - 0.005f;
                        float backInnerInset = 0.48f * 0.5f + 0.025f;
                        float blMin = L3_0.x + CheekOff;
                        float blMax = 2.00f - backInnerInset;
                        if (blMax > blMin + 0.15f)
                        {
                            CreateLineStrip(standsRoot, $"BackStepLedL_{t}", new Vector3((blMin + blMax) * 0.5f, topY - 0.04f, ledZ), new Vector3(blMax - blMin, 0.026f, 0.020f), ledL);
                        }
                        float brMin = 14.00f + backInnerInset;
                        float brMax = R3_0.x - CheekOff;
                        if (brMax > brMin + 0.15f)
                        {
                            CreateLineStrip(standsRoot, $"BackStepLedR_{t}", new Vector3((brMin + brMax) * 0.5f, topY - 0.04f, ledZ), new Vector3(brMax - brMin, 0.026f, 0.020f), ledR);
                        }
                    }
                }

                // Mid-Bowl Cantilevered Suite / Club Ring Belt on Tier 4 (separating Lower Navy/Teal Bowl & Upper Bronze/Charcoal Deck!)
                if (t == 4)
                {
                    float lowerY = GetTierTopY(3);
                    float backFlankInset = 0.48f * 0.5f + 0.03f;

                    // Left straight bays (Bay 1 skips upper glass balustrade so Presidium diagonal struts anchor cleanly)
                    BuildSuiteRingSegment(standsRoot, "SuiteRing_L_0", new Vector2(L0_0.x, -1.65f), new Vector2(L0_0.x, aisleZs[0] - CheekOff), lowerY, topY, steelLightMat, ledCyanSoft, suiteGlassDarkMat, suiteInteriorBackMat, steelDarkMat, suiteWarmCoveMat, glassRailMat, steelLightMat, true, true);
                    BuildSuiteRingSegment(standsRoot, "SuiteRing_L_1", new Vector2(L0_0.x, aisleZs[0] + CheekOff), new Vector2(L0_0.x, aisleZs[1] - CheekOff), lowerY, topY, steelLightMat, ledCyanSoft, suiteGlassDarkMat, suiteInteriorBackMat, steelDarkMat, suiteWarmCoveMat, glassRailMat, steelLightMat, true, false);
                    BuildSuiteRingSegment(standsRoot, "SuiteRing_L_2", new Vector2(L0_0.x, aisleZs[1] + CheekOff), new Vector2(L0_0.x, CornerCenterZ - CheekOff), lowerY, topY, steelLightMat, ledCyanSoft, suiteGlassDarkMat, suiteInteriorBackMat, steelDarkMat, suiteWarmCoveMat, glassRailMat, steelLightMat, true, true);

                    // Right straight bays (clockwise along x = R0_0.x descending in Z)
                    BuildSuiteRingSegment(standsRoot, "SuiteRing_R_2", new Vector2(R0_0.x, CornerCenterZ - CheekOff), new Vector2(R0_0.x, aisleZs[1] + CheekOff), lowerY, topY, steelLightMat, ledAmber, suiteGlassDarkMat, suiteInteriorBackMat, steelDarkMat, suiteWarmCoveMat, glassRailMat, steelLightMat, true, true);
                    BuildSuiteRingSegment(standsRoot, "SuiteRing_R_1", new Vector2(R0_0.x, aisleZs[1] - CheekOff), new Vector2(R0_0.x, aisleZs[0] + CheekOff), lowerY, topY, steelLightMat, ledAmber, suiteGlassDarkMat, suiteInteriorBackMat, steelDarkMat, suiteWarmCoveMat, glassRailMat, steelLightMat, true, false);
                    BuildSuiteRingSegment(standsRoot, "SuiteRing_R_0", new Vector2(R0_0.x, aisleZs[0] - CheekOff), new Vector2(R0_0.x, -1.65f), lowerY, topY, steelLightMat, ledAmber, suiteGlassDarkMat, suiteInteriorBackMat, steelDarkMat, suiteWarmCoveMat, glassRailMat, steelLightMat, true, true);

                    // 3 Curved Corner Suite Ring wedges per side
                    for (int w = 0; w < 3; w++)
                    {
                        Vector2 pLA = GetCornerL(r0, w);
                        Vector2 pLB = GetCornerL(r0, w + 1);
                        Vector2 uL = (pLB - pLA).normalized;
                        float trimLA = (w == 0) ? cornerInset15 : 0f;
                        float trimLB = (w == 2) ? cornerInset15 : 0f;
                        BuildSuiteRingSegment(standsRoot, $"SuiteRing_CornerL_{w}", pLA + uL * trimLA, pLB - uL * trimLB, lowerY, topY, steelLightMat, ledCyanSoft, suiteGlassDarkMat, suiteInteriorBackMat, steelDarkMat, suiteWarmCoveMat, glassRailMat, steelLightMat, true, true);

                        Vector2 pRA = GetCornerR(r0, w + 1);
                        Vector2 pRB = GetCornerR(r0, w);
                        Vector2 uR = (pRB - pRA).normalized;
                        float trimRA = (w == 2) ? cornerInset15 : 0f;
                        float trimRB = (w == 0) ? cornerInset15 : 0f;
                        BuildSuiteRingSegment(standsRoot, $"SuiteRing_CornerR_{w}", pRA + uR * trimRA, pRB - uR * trimRB, lowerY, topY, steelLightMat, ledAmber, suiteGlassDarkMat, suiteInteriorBackMat, steelDarkMat, suiteWarmCoveMat, glassRailMat, steelLightMat, true, true);
                    }

                    // Back Outer Flanks (lit) + Back Center Bays (calm dark matte, zero LED glare behind top trait badges!)
                    BuildSuiteRingSegment(standsRoot, "SuiteRing_BackFlankL", new Vector2(L3_0.x + CheekOff, L3_0.y), new Vector2(2.00f - backFlankInset, L3_0.y), lowerY, topY, steelLightMat, ledCyanSoft, suiteGlassDarkMat, suiteInteriorBackMat, steelDarkMat, suiteWarmCoveMat, glassRailMat, steelLightMat, true, true);
                    BuildSuiteRingSegment(standsRoot, "SuiteRing_BackCenterL", new Vector2(2.00f + backFlankInset, L3_0.y), new Vector2(ArenaWidth * 0.5f - backFlankInset, L3_0.y), lowerY, topY, steelDarkMat, null, suiteGlassDarkMat, suiteInteriorBackMat, steelDarkMat, suiteWarmCoveMat, glassRailMat, steelDarkMat, false, true);
                    BuildSuiteRingSegment(standsRoot, "SuiteRing_BackCenterR", new Vector2(ArenaWidth * 0.5f + backFlankInset, L3_0.y), new Vector2(14.00f - backFlankInset, L3_0.y), lowerY, topY, steelDarkMat, null, suiteGlassDarkMat, suiteInteriorBackMat, steelDarkMat, suiteWarmCoveMat, glassRailMat, steelDarkMat, false, true);
                    BuildSuiteRingSegment(standsRoot, "SuiteRing_BackFlankR", new Vector2(14.00f + backFlankInset, L3_0.y), new Vector2(R3_0.x - CheekOff, L3_0.y), lowerY, topY, steelLightMat, ledAmber, suiteGlassDarkMat, suiteInteriorBackMat, steelDarkMat, suiteWarmCoveMat, glassRailMat, steelLightMat, true, true);
                }

                bool hasEmbVom = (t == 5 || t == 6);

                // 1) Left & Right Straight Seating Bays (with split rails & seat cutouts for embedded Vomitories on t=5..6)
                for (int side = 0; side < 2; side++)
                {
                    float dir = side == 0 ? -1f : 1f;
                    float edgeX = side == 0 ? -SideEdgeOffset : ArenaWidth + SideEdgeOffset;
                    float tx = edgeX + dir * (r0 + TierDepth * 0.5f);
                    string tag = side == 0 ? "L" : "R";
                    Quaternion seatRot = Quaternion.Euler(0f, side == 0 ? 0f : 180f, 0f);

                    for (int bay = 0; bay < bayStarts.Length; bay++)
                    {
                        if (bay == 1 && t >= 3) continue; // Overhung by Presidium/VIP command suite

                        float zMin = bayStarts[bay];
                        float zMax = bay == 0 ? 2.12f : (bay == 1 ? 6.77f : (CornerCenterZ - 0.54f));
                        if (zMax < zMin + 0.25f) continue;

                        bool bayHasCut = hasEmbVom && (bay == 0 || bay == 2);
                        float cutCenter = bay == 0 ? 0.45f : 8.65f;

                        // Split SeatRail & SeatShadow cleanly around embedded Vomitory cutout
                        if (bayHasCut)
                        {
                            float cA = cutCenter - EmbVomHalfClear + 0.14f;
                            float cB = cutCenter + EmbVomHalfClear - 0.14f;
                            float[,] subRanges = { { zMin - 0.15f, cA }, { cB, zMax + 0.15f } };
                            for (int sr = 0; sr < 2; sr++)
                            {
                                float sLen = subRanges[sr, 1] - subRanges[sr, 0];
                                if (sLen <= 0.18f) continue;
                                float sMid = (subRanges[sr, 0] + subRanges[sr, 1]) * 0.5f;
                                CreateLineStrip(standsRoot, $"SeatRail_{tag}_{t}_{bay}_{sr}", new Vector3(tx + dir * 0.08f, topY + 0.025f, sMid), new Vector3(0.09f, 0.04f, sLen), seatFrameMat);
                                var sh = GameObject.CreatePrimitive(PrimitiveType.Quad);
                                sh.name = $"SeatShadow_{tag}_{t}_{bay}_{sr}";
                                sh.transform.SetParent(standsRoot, false);
                                sh.transform.position = new Vector3(tx + dir * 0.06f, topY + 0.003f, sMid);
                                sh.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                                sh.transform.localScale = new Vector3(0.44f, sLen + 0.06f, 1f);
                                DestroyImmediate(sh.GetComponent<Collider>());
                                var shRend = sh.GetComponent<Renderer>();
                                shRend.sharedMaterial = seatShadowMat;
                                shRend.shadowCastingMode = ShadowCastingMode.Off;
                            }
                        }
                        else
                        {
                            float bayLen = zMax - zMin + 0.30f;
                            float bayMidZ = (zMin + zMax) * 0.5f;
                            CreateLineStrip(standsRoot, $"SeatRail_{tag}_{t}_{bay}", new Vector3(tx + dir * 0.08f, topY + 0.025f, bayMidZ), new Vector3(0.09f, 0.04f, bayLen), seatFrameMat);
                            var sh = GameObject.CreatePrimitive(PrimitiveType.Quad);
                            sh.name = $"SeatShadow_{tag}_{t}_{bay}";
                            sh.transform.SetParent(standsRoot, false);
                            sh.transform.position = new Vector3(tx + dir * 0.06f, topY + 0.003f, bayMidZ);
                            sh.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                            sh.transform.localScale = new Vector3(0.44f, bayLen + 0.08f, 1f);
                            DestroyImmediate(sh.GetComponent<Collider>());
                            var shRend = sh.GetComponent<Renderer>();
                            shRend.sharedMaterial = seatShadowMat;
                            shRend.shadowCastingMode = ShadowCastingMode.Off;
                        }

                        int seatIdx = 0;
                        for (float sz = zMin; sz <= zMax + 0.01f; sz += SeatPitch)
                        {
                            if (bayHasCut && Mathf.Abs(sz - cutCenter) < EmbVomHalfClear) { seatIdx++; continue; }
                            Matrix4x4 mat = Matrix4x4.TRS(new Vector3(tx + dir * 0.06f, topY, sz), seatRot, seatScaleVec);
                            if (bay == 1 && (t == 0 || t == 1)) vipMatrices.Add(mat);
                            else if (t <= 3)
                            {
                                if ((t == 1 || t == 2) && (seatIdx % 2 == 0)) tealMatrices.Add(mat);
                                else navyMatrices.Add(mat);
                            }
                            else if (t <= 6) upperBronzeMatrices.Add(mat);
                            else charcoalMatrices.Add(mat);
                            seatIdx++;
                        }
                    }
                }

                // 2) 3-Facet Curved Corner Seating Wedges (each wedge rotates smoothly to face arena center!)
                for (int side = 0; side < 2; side++)
                {
                    bool isLeft = side == 0;
                    string cTag = isLeft ? "CornerL" : "CornerR";

                    for (int w = 0; w < 3; w++)
                    {
                        Vector2 pA = isLeft ? GetCornerL(rMid, w) : GetCornerR(rMid, w + 1);
                        Vector2 pB = isLeft ? GetCornerL(rMid, w + 1) : GetCornerR(rMid, w);
                        Vector2 u = (pB - pA).normalized;
                        Vector2 inward = new Vector2(u.y, -u.x);
                        float chord = Vector2.Distance(pA, pB);

                        float marginA = isLeft ? (w == 0 ? 0.54f : 0.14f) : (w == 2 ? 0.54f : 0.14f);
                        float marginB = isLeft ? (w == 2 ? 0.54f : 0.14f) : (w == 0 ? 0.54f : 0.14f);
                        float usable = chord - marginA - marginB;
                        if (usable < 0.25f) continue;

                        int cCount = Mathf.Max(1, Mathf.FloorToInt(usable / SeatPitch) + 1);
                        float spanUsed = (cCount - 1) * SeatPitch;
                        float startOff = marginA + (usable - spanUsed) * 0.5f;

                        float barYaw = -Mathf.Atan2(u.y, u.x) * Mathf.Rad2Deg;
                        float seatYaw = -Mathf.Atan2(inward.y, inward.x) * Mathf.Rad2Deg;
                        Quaternion barRot = Quaternion.Euler(0f, barYaw, 0f);
                        Quaternion shRot = Quaternion.Euler(90f, barYaw, 0f);
                        Quaternion seatRot = Quaternion.Euler(0f, seatYaw, 0f);

                        bool wedgeHasCut = hasEmbVom && (w == 1);
                        float cutDist = chord * 0.5f;

                        if (wedgeHasCut)
                        {
                            float d0 = startOff - 0.14f;
                            float d1 = cutDist - EmbVomHalfClear + 0.14f;
                            float d2 = cutDist + EmbVomHalfClear - 0.14f;
                            float d3 = startOff + spanUsed + 0.14f;
                            float[,] subRanges = { { d0, d1 }, { d2, d3 } };
                            for (int sr = 0; sr < 2; sr++)
                            {
                                float sLen = subRanges[sr, 1] - subRanges[sr, 0];
                                if (sLen <= 0.16f) continue;
                                float sMidDist = (subRanges[sr, 0] + subRanges[sr, 1]) * 0.5f;
                                Vector2 subMid = pA + u * sMidDist;
                                CreateBox(standsRoot, $"SeatRail_{cTag}_{w}_{t}_{sr}", new Vector3(subMid.x - inward.x * 0.02f, topY + 0.025f, subMid.y - inward.y * 0.02f), new Vector3(sLen, 0.04f, 0.09f), seatFrameMat, barRot);
                                var sh = GameObject.CreatePrimitive(PrimitiveType.Quad);
                                sh.name = $"SeatShadow_{cTag}_{w}_{t}_{sr}";
                                sh.transform.SetParent(standsRoot, false);
                                sh.transform.position = new Vector3(subMid.x, topY + 0.003f, subMid.y);
                                sh.transform.rotation = shRot;
                                sh.transform.localScale = new Vector3(sLen + 0.06f, 0.44f, 1f);
                                DestroyImmediate(sh.GetComponent<Collider>());
                                var shRend = sh.GetComponent<Renderer>();
                                shRend.sharedMaterial = seatShadowMat;
                                shRend.shadowCastingMode = ShadowCastingMode.Off;
                            }
                        }
                        else
                        {
                            Vector2 mid = pA + u * (startOff + spanUsed * 0.5f);
                            float railLen = spanUsed + 0.28f;
                            CreateBox(standsRoot, $"SeatRail_{cTag}_{w}_{t}", new Vector3(mid.x - inward.x * 0.02f, topY + 0.025f, mid.y - inward.y * 0.02f), new Vector3(railLen, 0.04f, 0.09f), seatFrameMat, barRot);
                            var sh = GameObject.CreatePrimitive(PrimitiveType.Quad);
                            sh.name = $"SeatShadow_{cTag}_{w}_{t}";
                            sh.transform.SetParent(standsRoot, false);
                            sh.transform.position = new Vector3(mid.x, topY + 0.003f, mid.y);
                            sh.transform.rotation = shRot;
                            sh.transform.localScale = new Vector3(railLen + 0.06f, 0.44f, 1f);
                            DestroyImmediate(sh.GetComponent<Collider>());
                            var shRend = sh.GetComponent<Renderer>();
                            shRend.sharedMaterial = seatShadowMat;
                            shRend.shadowCastingMode = ShadowCastingMode.Off;
                        }

                        for (int ci = 0; ci < cCount; ci++)
                        {
                            float d = startOff + ci * SeatPitch;
                            if (wedgeHasCut && Mathf.Abs(d - cutDist) < EmbVomHalfClear) continue;
                            Vector2 pos = pA + u * d;
                            Matrix4x4 mat = Matrix4x4.TRS(new Vector3(pos.x, topY, pos.y), seatRot, seatScaleVec);
                            if (t <= 3)
                            {
                                if ((t == 1 || t == 2) && (ci % 2 == 0)) tealMatrices.Add(mat);
                                else navyMatrices.Add(mat);
                            }
                            else if (t <= 6) upperBronzeMatrices.Add(mat);
                            else charcoalMatrices.Add(mat);
                        }
                    }
                }

                // 3) Full Opposite / Back Straight Seating across ALL 8 Tiers (4 symmetric bays + embedded Vomitory cutouts on CenterL/R t=5..6)
                {
                    float bz = 12.15f + r0 + TierDepth * 0.5f;
                    float[] backMins = { CornerCenterX + 0.54f, 2.45f, 8.45f, 14.45f };
                    float[] backMaxs = { 1.55f, 7.55f, 13.55f, ArenaWidth - CornerCenterX - 0.54f };
                    string[] backTags = { "FlankL", "CenterL", "CenterR", "FlankR" };

                    for (int b = 0; b < 4; b++)
                    {
                        float xMin = backMins[b];
                        float xMax = backMaxs[b];
                        if (xMax < xMin + 0.25f) continue;

                        float span = xMax - xMin;
                        int bCount = Mathf.Max(1, Mathf.FloorToInt(span / SeatPitch) + 1);
                        float usedSpan = (bCount - 1) * SeatPitch;
                        float startX = xMin + (span - usedSpan) * 0.5f;
                        float rowMidX = (xMin + xMax) * 0.5f;
                        bool isCenterBay = (b == 1 || b == 2);
                        bool backHasCut = hasEmbVom && isCenterBay;
                        float cutX = (b == 1) ? 5.00f : 11.00f;

                        if (backHasCut)
                        {
                            float[,] subRanges = { { startX - 0.16f, cutX - EmbVomHalfClear + 0.14f }, { cutX + EmbVomHalfClear - 0.14f, startX + usedSpan + 0.16f } };
                            for (int sr = 0; sr < 2; sr++)
                            {
                                float sLen = subRanges[sr, 1] - subRanges[sr, 0];
                                if (sLen <= 0.16f) continue;
                                float sMid = (subRanges[sr, 0] + subRanges[sr, 1]) * 0.5f;
                                CreateLineStrip(standsRoot, $"SeatRail_Back_{t}_{backTags[b]}_{sr}", new Vector3(sMid, topY + 0.025f, bz + 0.08f), new Vector3(sLen, 0.04f, 0.09f), seatFrameMat);
                                var sh = GameObject.CreatePrimitive(PrimitiveType.Quad);
                                sh.name = $"SeatShadow_Back_{t}_{backTags[b]}_{sr}";
                                sh.transform.SetParent(standsRoot, false);
                                sh.transform.position = new Vector3(sMid, topY + 0.003f, bz + 0.06f);
                                sh.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                                sh.transform.localScale = new Vector3(sLen + 0.06f, 0.44f, 1f);
                                DestroyImmediate(sh.GetComponent<Collider>());
                                var shRend = sh.GetComponent<Renderer>();
                                shRend.sharedMaterial = seatShadowMat;
                                shRend.shadowCastingMode = ShadowCastingMode.Off;
                            }
                        }
                        else
                        {
                            float rowLen = usedSpan + 0.32f;
                            CreateLineStrip(standsRoot, $"SeatRail_Back_{t}_{backTags[b]}", new Vector3(rowMidX, topY + 0.025f, bz + 0.08f), new Vector3(rowLen, 0.04f, 0.09f), seatFrameMat);
                            var sh = GameObject.CreatePrimitive(PrimitiveType.Quad);
                            sh.name = $"SeatShadow_Back_{t}_{backTags[b]}";
                            sh.transform.SetParent(standsRoot, false);
                            sh.transform.position = new Vector3(rowMidX, topY + 0.003f, bz + 0.06f);
                            sh.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                            sh.transform.localScale = new Vector3(rowLen + 0.08f, 0.44f, 1f);
                            DestroyImmediate(sh.GetComponent<Collider>());
                            var shRend = sh.GetComponent<Renderer>();
                            shRend.sharedMaterial = seatShadowMat;
                            shRend.shadowCastingMode = ShadowCastingMode.Off;
                        }

                        for (int si = 0; si < bCount; si++)
                        {
                            float sx = startX + si * SeatPitch;
                            if (backHasCut && Mathf.Abs(sx - cutX) < EmbVomHalfClear) continue;
                            Matrix4x4 mat = Matrix4x4.TRS(new Vector3(sx, topY, bz + 0.06f), backSeatRot, seatScaleVec);
                            if (isCenterBay)
                            {
                                // Lower stays Navy/Teal, Tier 4 gets a subtle warm Bronze Club front row, upper t>=5 stays calm dark Charcoal behind top trait badges
                                if (t <= 2)
                                {
                                    if (t == 1 && (si % 2 == 0)) tealMatrices.Add(mat);
                                    else navyMatrices.Add(mat);
                                }
                                else if (t == 3) navyMatrices.Add(mat);
                                else if (t == 4) upperBronzeMatrices.Add(mat);
                                else charcoalMatrices.Add(mat);
                            }
                            else
                            {
                                if (t <= 3)
                                {
                                    if ((t == 1 || t == 2) && (si % 2 == 0)) tealMatrices.Add(mat);
                                    else navyMatrices.Add(mat);
                                }
                                else if (t <= 6) upperBronzeMatrices.Add(mat);
                                else charcoalMatrices.Add(mat);
                            }
                        }
                    }
                }
            }

            // 11 Authentic Mercedes-Benz Arena Radial Staircases (2-slope Lower & Upper Bowl with stepped deck-jump cheek!)
            var stairsRoot = new GameObject("RadialStaircases").transform;
            stairsRoot.SetParent(standsRoot, false);
            float rOuter = TierCount * TierDepth;

            for (int a = 0; a < aisleZs.Length; a++)
            {
                float az = aisleZs[a];
                BuildRadialStairFlight(stairsRoot, $"Stair_L_{a}", new Vector2(-SideEdgeOffset, az), new Vector2(-SideEdgeOffset - rOuter, az), 0.54f, TierCount, Tier0TopY, LowerStepY, DeckJumpY, UpperStepY, stairTreadMat, treadDarkMat, steelDarkMat, stairLedCyan, steelLightMat, seatFrameMat, true, 0f, 0f, ledCyanSoft);
                BuildRadialStairFlight(stairsRoot, $"Stair_R_{a}", new Vector2(ArenaWidth + SideEdgeOffset, az), new Vector2(ArenaWidth + SideEdgeOffset + rOuter, az), 0.54f, TierCount, Tier0TopY, LowerStepY, DeckJumpY, UpperStepY, stairTreadMat, treadDarkMat, steelDarkMat, stairLedAmber, steelLightMat, seatFrameMat, true, 0f, 0f, ledAmber);
            }

            // 4 Curved-Corner Transition Flights along exact tangency rays (x = -0.19/16.19, z = 10.15)
            BuildRadialStairFlight(stairsRoot, "Stair_CornerLA", new Vector2(-SideEdgeOffset, CornerCenterZ), new Vector2(-SideEdgeOffset - rOuter, CornerCenterZ), 0.54f, TierCount, Tier0TopY, LowerStepY, DeckJumpY, UpperStepY, stairTreadMat, treadDarkMat, steelDarkMat, stairLedCyan, steelLightMat, seatFrameMat, true, Tan15, 0f, ledCyanSoft);
            BuildRadialStairFlight(stairsRoot, "Stair_CornerLB", new Vector2(CornerCenterX, 12.15f), new Vector2(CornerCenterX, 12.15f + rOuter), 0.54f, TierCount, Tier0TopY, LowerStepY, DeckJumpY, UpperStepY, stairTreadMat, treadDarkMat, steelDarkMat, stairLedCyan, steelLightMat, seatFrameMat, true, 0f, Tan15, ledCyanSoft);
            BuildRadialStairFlight(stairsRoot, "Stair_CornerRB", new Vector2(ArenaWidth - CornerCenterX, 12.15f), new Vector2(ArenaWidth - CornerCenterX, 12.15f + rOuter), 0.54f, TierCount, Tier0TopY, LowerStepY, DeckJumpY, UpperStepY, stairTreadMat, treadDarkMat, steelDarkMat, stairLedAmber, steelLightMat, seatFrameMat, true, Tan15, 0f, ledAmber);
            BuildRadialStairFlight(stairsRoot, "Stair_CornerRA", new Vector2(ArenaWidth + SideEdgeOffset, CornerCenterZ), new Vector2(ArenaWidth + SideEdgeOffset + rOuter, CornerCenterZ), 0.54f, TierCount, Tier0TopY, LowerStepY, DeckJumpY, UpperStepY, stairTreadMat, treadDarkMat, steelDarkMat, stairLedAmber, steelLightMat, seatFrameMat, true, 0f, Tan15, ledAmber);

            // 3 Subtle Back Flights (muted non-emissive edge trim so top HUD stays distraction-free)
            BuildRadialStairFlight(stairsRoot, "Stair_BackL", new Vector2(2.00f, 12.15f), new Vector2(2.00f, 12.15f + rOuter), 0.48f, TierCount, Tier0TopY, LowerStepY, DeckJumpY, UpperStepY, stairTreadMat, treadDarkMat, steelDarkMat, steelLightMat, steelLightMat, seatFrameMat, true, 0f, 0f, null);
            BuildRadialStairFlight(stairsRoot, "Stair_BackCenter", new Vector2(ArenaWidth * 0.5f, 12.15f), new Vector2(ArenaWidth * 0.5f, 12.15f + rOuter), 0.48f, TierCount, Tier0TopY, LowerStepY, DeckJumpY, UpperStepY, stairTreadMat, treadDarkMat, steelDarkMat, steelLightMat, steelLightMat, seatFrameMat, true, 0f, 0f, null);
            BuildRadialStairFlight(stairsRoot, "Stair_BackR", new Vector2(14.00f, 12.15f), new Vector2(14.00f, 12.15f + rOuter), 0.48f, TierCount, Tier0TopY, LowerStepY, DeckJumpY, UpperStepY, stairTreadMat, treadDarkMat, steelDarkMat, steelLightMat, steelLightMat, seatFrameMat, true, 0f, 0f, null);

            // Courtside Technical Desks, VIP Folding Seats & Back Broadcast Camera Pods (adds 16 VIP seats into vipMatrices!)
            BuildCourtsideZone(deco, steelDarkMat, steelLightMat, boardBlackMat, seatTrimGoldMat, ledCyanSoft, ledAmber, vipMatrices);

            // Build the 5 GPU-friendly combined meshes containing all stadium & courtside seats
            BuildCombinedSeatMesh(standsRoot, "CombinedSeats_Navy", seatMesh, navyMatrices, matsNavy);
            BuildCombinedSeatMesh(standsRoot, "CombinedSeats_Teal", seatMesh, tealMatrices, matsTeal);
            BuildCombinedSeatMesh(standsRoot, "CombinedSeats_Charcoal", seatMesh, charcoalMatrices, matsCharcoal);
            BuildCombinedSeatMesh(standsRoot, "CombinedSeats_Vip", seatMesh, vipMatrices, matsVip);
            BuildCombinedSeatMesh(standsRoot, "CombinedSeats_UpperBronze", seatMesh, upperBronzeMatrices, matsUpperBronze);

            // 9-Segment Curved Outer Perimeter Bowl Rim Wall & Coping hugging Tier 7 (y: -0.14 -> 4.08, coping -> 4.14)
            float rWall = rOuter + 0.44f;
            Vector2 L0_o = GetCornerL(rOuter, 0), L1_o = GetCornerL(rOuter, 1), L2_o = GetCornerL(rOuter, 2), L3_o = GetCornerL(rOuter, 3);
            Vector2 R0_o = GetCornerR(rOuter, 0), R1_o = GetCornerR(rOuter, 1), R2_o = GetCornerR(rOuter, 2), R3_o = GetCornerR(rOuter, 3);
            Vector2 L0_w = GetCornerL(rWall, 0), L1_w = GetCornerL(rWall, 1), L2_w = GetCornerL(rWall, 2), L3_w = GetCornerL(rWall, 3);
            Vector2 R0_w = GetCornerR(rWall, 0), R1_w = GetCornerR(rWall, 1), R2_w = GetCornerR(rWall, 2), R3_w = GetCornerR(rWall, 3);

            CreateTrapezoidPrism(standsRoot, "OuterRimWall_L", new Vector2(-SideEdgeOffset - rOuter, -2.00f), L0_o, L0_w, new Vector2(-SideEdgeOffset - rWall, -2.00f), -0.14f, 4.08f, steelDarkMat);
            CreateTrapezoidPrism(standsRoot, "OuterRimWall_CornerL0", L0_o, L1_o, L1_w, L0_w, -0.14f, 4.08f, steelDarkMat);
            CreateTrapezoidPrism(standsRoot, "OuterRimWall_CornerL1", L1_o, L2_o, L2_w, L1_w, -0.14f, 4.08f, steelDarkMat);
            CreateTrapezoidPrism(standsRoot, "OuterRimWall_CornerL2", L2_o, L3_o, L3_w, L2_w, -0.14f, 4.08f, steelDarkMat);
            CreateTrapezoidPrism(standsRoot, "BackWallFascia", L3_o, R3_o, R3_w, L3_w, -0.14f, 4.08f, steelDarkMat);
            CreateTrapezoidPrism(standsRoot, "OuterRimWall_CornerR2", R3_o, R2_o, R2_w, R3_w, -0.14f, 4.08f, steelDarkMat);
            CreateTrapezoidPrism(standsRoot, "OuterRimWall_CornerR1", R2_o, R1_o, R1_w, R2_w, -0.14f, 4.08f, steelDarkMat);
            CreateTrapezoidPrism(standsRoot, "OuterRimWall_CornerR0", R1_o, R0_o, R0_w, R1_w, -0.14f, 4.08f, steelDarkMat);
            CreateTrapezoidPrism(standsRoot, "OuterRimWall_R", R0_o, new Vector2(ArenaWidth + SideEdgeOffset + rOuter, -2.00f), new Vector2(ArenaWidth + SideEdgeOffset + rWall, -2.00f), R0_w, -0.14f, 4.08f, steelDarkMat);

            CreateTrapezoidPrism(standsRoot, "OuterRimCap_L", new Vector2(-SideEdgeOffset - rOuter, -2.00f), L0_o, L0_w, new Vector2(-SideEdgeOffset - rWall, -2.00f), 4.08f, 4.14f, steelLightMat);
            CreateTrapezoidPrism(standsRoot, "OuterRimCap_CornerL0", L0_o, L1_o, L1_w, L0_w, 4.08f, 4.14f, steelLightMat);
            CreateTrapezoidPrism(standsRoot, "OuterRimCap_CornerL1", L1_o, L2_o, L2_w, L1_w, 4.08f, 4.14f, steelLightMat);
            CreateTrapezoidPrism(standsRoot, "OuterRimCap_CornerL2", L2_o, L3_o, L3_w, L2_w, 4.08f, 4.14f, steelLightMat);
            CreateTrapezoidPrism(standsRoot, "BackWallCoping", L3_o, R3_o, R3_w, L3_w, 4.08f, 4.14f, steelDarkMat);
            CreateTrapezoidPrism(standsRoot, "OuterRimCap_CornerR2", R3_o, R2_o, R2_w, R3_w, 4.08f, 4.14f, steelLightMat);
            CreateTrapezoidPrism(standsRoot, "OuterRimCap_CornerR1", R2_o, R1_o, R1_w, R2_w, 4.08f, 4.14f, steelLightMat);
            CreateTrapezoidPrism(standsRoot, "OuterRimCap_CornerR0", R1_o, R0_o, R0_w, R1_w, 4.08f, 4.14f, steelLightMat);
            CreateTrapezoidPrism(standsRoot, "OuterRimCap_R", R0_o, new Vector2(ArenaWidth + SideEdgeOffset + rOuter, -2.00f), new Vector2(ArenaWidth + SideEdgeOffset + rWall, -2.00f), R0_w, 4.08f, 4.14f, steelLightMat);

            // Subtle crowd shimmer light dots aligned across all 8 tiers & curved corner Wedge 1
            BuildSpectatorShimmer(standsRoot, unlitMatRef, unlit, director, TierCount, TierDepth, LowerStepY, DeckJumpY, UpperStepY, Tier0TopY, aisleZs, SideEdgeOffset, CornerCenterX, CornerCenterZ, CornerR0);

            // Vomitory Portals: 8 Embedded Mid-Upper-Bowl Cutout Vomitories (cutting Tiers 5..6) + 11 Outer-Rim Stair Exit Portals
            var vomRoot = new GameObject("VomitoryPortals").transform;
            vomRoot.SetParent(standsRoot, false);
            Material vomVoidMat = CreateLitColorMat(litMatRef, lit, new Color(0.015f, 0.020f, 0.030f), 0.04f, null, 1f, metallic: 0.0f);
            Material vomWarmSoffit = CreateHdrUnlitMat(unlitMatRef, unlit, new Color(1.45f, 1.04f, 0.52f));
            Material vomDimSoffit = CreateLitColorMat(litMatRef, lit, new Color(0.28f, 0.24f, 0.18f), 0.25f, null, 1f, metallic: 0.0f);
            float vomBaseY = GetTierTopY(TierCount - 1);
            float embY = GetTierTopY(5);
            float embR = 5 * TierDepth;
            float embDepth = 2 * TierDepth;

            // 8 Embedded Mid-Upper-Bowl Vomitories (iconic Mercedes-Benz Arena recessed U-framed cutouts)
            BuildEmbeddedVomitory(vomRoot, "EmbVom_L_0", new Vector3(-SideEdgeOffset - embR, embY, 0.45f), 90f, 0.80f, embDepth, steelDarkMat, steelLightMat, vomVoidMat, glassRailMat, vomWarmSoffit, ledCyanSoft);
            BuildEmbeddedVomitory(vomRoot, "EmbVom_L_2", new Vector3(-SideEdgeOffset - embR, embY, 8.65f), 90f, 0.80f, embDepth, steelDarkMat, steelLightMat, vomVoidMat, glassRailMat, vomWarmSoffit, ledCyanSoft);
            BuildEmbeddedVomitory(vomRoot, "EmbVom_R_0", new Vector3(ArenaWidth + SideEdgeOffset + embR, embY, 0.45f), -90f, 0.80f, embDepth, steelDarkMat, steelLightMat, vomVoidMat, glassRailMat, vomWarmSoffit, ledAmber);
            BuildEmbeddedVomitory(vomRoot, "EmbVom_R_2", new Vector3(ArenaWidth + SideEdgeOffset + embR, embY, 8.65f), -90f, 0.80f, embDepth, steelDarkMat, steelLightMat, vomVoidMat, glassRailMat, vomWarmSoffit, ledAmber);

            Vector2 embCLMid = (GetCornerL(embR, 1) + GetCornerL(embR, 2)) * 0.5f;
            Vector2 embCRMid = (GetCornerR(embR, 1) + GetCornerR(embR, 2)) * 0.5f;
            BuildEmbeddedVomitory(vomRoot, "EmbVom_CornerL", new Vector3(embCLMid.x, embY, embCLMid.y), 135f, 0.80f, embDepth, steelDarkMat, steelLightMat, vomVoidMat, glassRailMat, vomWarmSoffit, ledCyanSoft);
            BuildEmbeddedVomitory(vomRoot, "EmbVom_CornerR", new Vector3(embCRMid.x, embY, embCRMid.y), -135f, 0.80f, embDepth, steelDarkMat, steelLightMat, vomVoidMat, glassRailMat, vomWarmSoffit, ledAmber);

            // Back Center embedded Vomitories (muted dark trim & dim soffit so top trait badges remain crisp)
            BuildEmbeddedVomitory(vomRoot, "EmbVom_BackL", new Vector3(5.00f, embY, 12.15f + embR), 180f, 0.80f, embDepth, steelDarkMat, steelDarkMat, vomVoidMat, glassRailMat, vomDimSoffit, steelLightMat);
            BuildEmbeddedVomitory(vomRoot, "EmbVom_BackR", new Vector3(11.00f, embY, 12.15f + embR), 180f, 0.80f, embDepth, steelDarkMat, steelDarkMat, vomVoidMat, glassRailMat, vomDimSoffit, steelLightMat);

            // 11 Outer-Rim Stair Exit Portals aligned to all radial staircase landings
            for (int a = 0; a < aisleZs.Length; a++)
            {
                BuildVomitoryPortal(vomRoot, $"Vom_L_{a}", new Vector3(-SideEdgeOffset - rOuter + 0.05f, vomBaseY, aisleZs[a]), 90f, steelDarkMat, steelLightMat, vomVoidMat, vomWarmSoffit, ledCyanSoft);
                BuildVomitoryPortal(vomRoot, $"Vom_R_{a}", new Vector3(ArenaWidth + SideEdgeOffset + rOuter - 0.05f, vomBaseY, aisleZs[a]), -90f, steelDarkMat, steelLightMat, vomVoidMat, vomWarmSoffit, ledAmber);
            }
            BuildVomitoryPortal(vomRoot, "Vom_CornerLA", new Vector3(-SideEdgeOffset - rOuter + 0.05f, vomBaseY, CornerCenterZ), 90f, steelDarkMat, steelLightMat, vomVoidMat, vomWarmSoffit, ledCyanSoft);
            BuildVomitoryPortal(vomRoot, "Vom_CornerLB", new Vector3(CornerCenterX, vomBaseY, 12.15f + rOuter - 0.05f), 180f, steelDarkMat, steelLightMat, vomVoidMat, vomWarmSoffit, ledCyanSoft);
            BuildVomitoryPortal(vomRoot, "Vom_CornerRB", new Vector3(ArenaWidth - CornerCenterX, vomBaseY, 12.15f + rOuter - 0.05f), 180f, steelDarkMat, steelLightMat, vomVoidMat, vomWarmSoffit, ledAmber);
            BuildVomitoryPortal(vomRoot, "Vom_CornerRA", new Vector3(ArenaWidth + SideEdgeOffset + rOuter - 0.05f, vomBaseY, CornerCenterZ), -90f, steelDarkMat, steelLightMat, vomVoidMat, vomWarmSoffit, ledAmber);

            float backVomZ = 12.15f + rOuter - 0.05f;
            BuildVomitoryPortal(vomRoot, "Vom_BackL", new Vector3(2.00f, vomBaseY, backVomZ), 180f, steelDarkMat, steelLightMat, vomVoidMat, vomDimSoffit, steelLightMat);
            BuildVomitoryPortal(vomRoot, "Vom_BackCenter", new Vector3(ArenaWidth * 0.5f, vomBaseY, backVomZ), 180f, steelDarkMat, steelLightMat, vomVoidMat, vomDimSoffit, steelLightMat);
            BuildVomitoryPortal(vomRoot, "Vom_BackR", new Vector3(14.00f, vomBaseY, backVomZ), 180f, steelDarkMat, steelLightMat, vomVoidMat, vomDimSoffit, steelLightMat);

            // 4. Architectural Luxury Presidium / VIP Command Suites & Midfield Front-Row VIP Terraces
            BuildPresidiumVipBoxes(
                deco, litMatRef, lit, unlit, unlitMatRef,
                brushedGrain, concRiserMat, steelDarkMat, steelLightMat,
                boothGlassMat, ledRefMat, ledShader,
                seatMesh, seatFrameMat, seatTrimGoldMat, director);

            // 5. Four Corner Cantilevered Stadium Floodlight Pylons (rear towers shifted inward with upper-rim corner!)
            var towerRoot = new GameObject("StadiumFloodlightTowers").transform;
            towerRoot.SetParent(deco, false);
            var rearTowers = new (float x, float z, float yaw)[]
            {
                (-6.18f, 16.14f, -45f),
                (ArenaWidth + 6.18f, 16.14f, 45f),
            };
            for (int i = 0; i < rearTowers.Length; i++)
            {
                var rt = rearTowers[i];
                var tObj = new GameObject($"FloodTowerRear_{i}").transform;
                tObj.SetParent(towerRoot, false);
                tObj.position = new Vector3(rt.x, 2.88f, rt.z);
                tObj.rotation = Quaternion.Euler(0f, rt.yaw, 0f);

                // Elevated concrete/steel upper-rim podium column dropping cleanly behind Tier 7
                CreateLocalBox(tObj, "PodiumPier", new Vector3(0f, -1.44f, 0f), new Vector3(1.12f, 3.06f, 1.12f), steelDarkMat);
                CreateLocalBox(tObj, "Footing", new Vector3(0f, 0.22f, 0f), new Vector3(1.06f, 0.36f, 1.06f), concRiserMat);
                CreateLocalBox(tObj, "MastL", new Vector3(-0.22f, 1.72f, 0f), new Vector3(0.16f, 3.05f, 0.22f), steelDarkMat);
                CreateLocalBox(tObj, "MastR", new Vector3(0.22f, 1.72f, 0f), new Vector3(0.16f, 3.05f, 0.22f), steelDarkMat);
                CreateLocalBox(tObj, "Brace0", new Vector3(0f, 1.02f, 0f), new Vector3(0.60f, 0.10f, 0.16f), steelLightMat);
                CreateLocalBox(tObj, "Brace1", new Vector3(0f, 1.98f, 0f), new Vector3(0.60f, 0.10f, 0.16f), steelLightMat);
                CreateLocalBox(tObj, "Brace2", new Vector3(0f, 2.92f, 0f), new Vector3(0.60f, 0.10f, 0.16f), steelLightMat);
                CreateLocalBox(tObj, "VertLed", new Vector3(0f, 1.65f, -0.13f), new Vector3(0.05f, 2.60f, 0.03f), i == 0 ? ledCyan : ledAmber);

                // Cantilevered floodlight head housing + 2x3 HDR cool-white LED panels aimed inward over the corner bowl
                CreateLocalBox(tObj, "HeadArm", new Vector3(0f, 3.12f, -0.38f), new Vector3(0.28f, 0.18f, 0.96f), steelDarkMat);
                CreateLocalBox(tObj, "HeadHousing", new Vector3(0f, 3.15f, -0.84f), new Vector3(1.65f, 0.52f, 0.26f), steelDarkMat, Quaternion.Euler(28f, 0f, 0f));
                for (int row = 0; row < 2; row++)
                {
                    for (int col = 0; col < 3; col++)
                    {
                        float px = -0.46f + col * 0.46f;
                        float py = -0.11f + row * 0.22f;
                        Vector3 localOff = Quaternion.Euler(28f, 0f, 0f) * new Vector3(px, py, -0.145f);
                        CreateLocalBox(tObj, $"Lamp_{row}_{col}", new Vector3(0f, 3.15f, -0.84f) + localOff, new Vector3(0.36f, 0.14f, 0.03f), ledWhite, Quaternion.Euler(28f, 0f, 0f));
                    }
                }
            }

            // Sleek low front-corner stadium uplight pylons (trimmed scale to match denser stadium)
            Material capSoftMat = CreateHdrUnlitMat(unlitMatRef, unlit, new Color(1.05f, 1.12f, 1.24f));
            var frontPylons = new (float x, float z, Material accent)[]
            {
                (-1.36f, -2.35f, ledCyanSoft),
                (ArenaWidth + 1.36f, -2.35f, ledAmber),
            };
            for (int i = 0; i < frontPylons.Length; i++)
            {
                var fp = frontPylons[i];
                var pObj = new GameObject($"UplightPylonFront_{i}").transform;
                pObj.SetParent(towerRoot, false);
                pObj.position = new Vector3(fp.x, -0.09f, fp.z);

                CreateLocalBox(pObj, "Base", new Vector3(0f, 0.10f, 0f), new Vector3(0.54f, 0.20f, 0.54f), concRiserMat);
                CreateLocalBox(pObj, "Column", new Vector3(0f, 0.72f, 0f), new Vector3(0.24f, 1.18f, 0.24f), steelDarkMat);
                CreateLocalBox(pObj, "StripL", new Vector3(-0.13f, 0.74f, 0f), new Vector3(0.024f, 0.96f, 0.05f), fp.accent);
                CreateLocalBox(pObj, "StripR", new Vector3(0.13f, 0.74f, 0f), new Vector3(0.024f, 0.96f, 0.05f), fp.accent);
                CreateLocalBox(pObj, "CapLamp", new Vector3(0f, 1.32f, 0f), new Vector3(0.34f, 0.07f, 0.34f), capSoftMat);
            }

            // 6. Scaled-down grounded aluminum technical flight cases & equipment pods in front sideline bays
            var equipRoot = new GameObject("TechnicalFlightCases").transform;
            equipRoot.SetParent(deco, false);
            for (int side = 0; side < 2; side++)
            {
                float ex = side == 0 ? -1.62f : ArenaWidth + 1.62f;
                float sgn = side == 0 ? -1f : 1f;
                Material stripe = side == 0 ? ledCyan : ledAmber;

                CreateBox(equipRoot, $"FlightCaseBig_{side}", new Vector3(ex, 0.17f, -0.35f), new Vector3(0.42f, 0.50f, 0.92f), caseBodyMat, Quaternion.Euler(0f, sgn * 8f, 0f));
                CreateBox(equipRoot, $"FlightCaseTrim_{side}", new Vector3(ex, 0.32f, -0.35f), new Vector3(0.45f, 0.036f, 0.95f), steelLightMat, Quaternion.Euler(0f, sgn * 8f, 0f));
                CreateBox(equipRoot, $"FlightCaseStripe_{side}", new Vector3(ex, 0.20f, -0.35f), new Vector3(0.44f, 0.044f, 0.44f), stripe, Quaternion.Euler(0f, sgn * 8f, 0f));

                CreateBox(equipRoot, $"FlightCaseSmall_{side}", new Vector3(ex + sgn * 0.14f, 0.08f, -1.25f), new Vector3(0.44f, 0.32f, 0.52f), caseBodyMat, Quaternion.Euler(0f, -sgn * 14f, 0f));
                CreateBox(equipRoot, $"FlightCaseSmallTrim_{side}", new Vector3(ex + sgn * 0.14f, 0.18f, -1.25f), new Vector3(0.47f, 0.032f, 0.55f), steelLightMat, Quaternion.Euler(0f, -sgn * 14f, 0f));
            }

            // 7. Four soft volumetric floodlight cones + subtle indoor dust motes
            BuildVolumetricBeams(deco, unlit, director);
            BuildArenaDustMotes(deco, unlit);
        }

        private static void BuildPresidiumVipBoxes(
            Transform parent, Material litMatRef, Shader lit, Shader unlit, Material unlitMatRef,
            Texture2D brushedGrain, Material concRiserMat, Material steelDarkMat, Material steelLightMat,
            Material boothGlassMat, Material ledRefMat, Shader ledShader,
            Mesh seatMesh, Material seatFrameMat, Material seatTrimGoldMat, ArenaStageDirector director)
        {
            var boothRoot = new GameObject("BroadcastBooths").transform;
            boothRoot.SetParent(parent, false);

            // Bespoke architectural luxury palette
            Material obsidianSlabMat = CreateLitColorMat(litMatRef, lit, new Color(0.07f, 0.09f, 0.12f), 0.42f, brushedGrain, 3f, metallic: 0.62f);
            Material walnutSlatMat = CreateLitColorMat(litMatRef, lit, new Color(0.44f, 0.28f, 0.16f), 0.26f, brushedGrain, 6f, metallic: 0.05f);
            Material acousticWallMat = CreateLitColorMat(litMatRef, lit, new Color(0.11f, 0.11f, 0.13f), 0.08f, null, 1f, metallic: 0.05f);
            Material carpetSlateMat = CreateLitColorMat(litMatRef, lit, new Color(0.15f, 0.13f, 0.15f), 0.10f, null, 1f, metallic: 0.04f);
            Material deskSlateMat = CreateLitColorMat(litMatRef, lit, new Color(0.14f, 0.15f, 0.19f), 0.56f, brushedGrain, 4f, metallic: 0.35f);
            Material leatherEspressoMat = CreateLitColorMat(litMatRef, lit, new Color(0.36f, 0.21f, 0.13f), 0.32f, null, 1f, metallic: 0.08f);
            Material screenBezelMat = CreateLitColorMat(litMatRef, lit, new Color(0.05f, 0.06f, 0.08f), 0.55f, null, 1f, metallic: 0.60f);

            Material frostedDividerMat = CreateTransparentLineMat(unlit, new Color(0.68f, 0.80f, 0.92f, 0.20f), 2560);
            Material warmCoveMat = CreateHdrUnlitMat(unlitMatRef, unlit, new Color(1.65f, 1.18f, 0.62f));
            Material warmDownlightMat = CreateHdrUnlitMat(unlitMatRef, unlit, new Color(1.55f, 1.24f, 0.82f));
            Material tallyCyanMat = CreateHdrUnlitMat(unlitMatRef, unlit, new Color(0.28f, 1.35f, 1.95f));
            Material tallyRedMat = CreateHdrUnlitMat(unlitMatRef, unlit, new Color(1.85f, 0.26f, 0.22f));

            Material[] execChairMats = { seatFrameMat, leatherEspressoMat, seatTrimGoldMat };

            // Helper to spawn a live shader-driven telemetry wall panel (front face oriented along local normal)
            void CreateTelemetryPanel(Transform host, string name, Vector3 localPos, Vector3 size, Quaternion localRot, float aspect)
            {
                // Recessed metallic bezel frame
                CreateLocalBox(host, name + "_Bezel", localPos + localRot * new Vector3(0f, 0f, 0.02f), new Vector3(size.x + 0.06f, size.y + 0.06f, 0.04f), screenBezelMat, localRot);

                Material screenMat = ledRefMat != null ? new Material(ledRefMat) : new Material(ledShader);
                screenMat.SetFloat("_AspectScale", aspect);
                screenMat.SetFloat("_ScrollOffset", 0f);
                screenMat.SetFloat("_BossAlert", 0f);
                screenMat.SetFloat("_GoldWaveAmount", 0f);
                screenMat.SetFloat("_Intensity", 0.85f);
                if (director != null) director.LedRibbonMaterials.Add(screenMat);

                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = name;
                q.transform.SetParent(host, false);
                q.transform.localPosition = localPos;
                q.transform.localRotation = localRot;
                q.transform.localScale = new Vector3(size.x, size.y, 1f);
                DestroyImmediate(q.GetComponent<Collider>());
                q.GetComponent<Renderer>().sharedMaterial = screenMat;
            }

            // Build both Left Hero Presidium (side == 0) and symmetrical Right VIP Suite (side == 1)
            for (int side = 0; side < 2; side++)
            {
                bool isLeft = side == 0;
                string tag = isLeft ? "L" : "R";
                float bx = isLeft ? -5.44f : ArenaWidth + 5.44f;
                float bz = 4.92f;
                float dir = isLeft ? -1f : 1f;

                // Re-anchored cleanly above 3-deck bowl Tier 4 (topY = 2.06), clear of Suite Belt & stair aisles
                var suite = new GameObject(isLeft ? "PresidiumSuite_L" : "VipSuite_R").transform;
                suite.SetParent(boothRoot, false);
                suite.position = new Vector3(bx, 2.84f, bz);
                suite.rotation = Quaternion.Euler(0f, isLeft ? 0f : 180f, 0f);
                // Local frame: +X faces toward the arena court; y = 0.10 is interior floor top surface

                // Side-specific HDR accent LED (Left cyan / Right amber), registered into ArenaStageDirector
                Material accentLedMat = CreateHdrUnlitMat(unlitMatRef, unlit, isLeft ? new Color(0.24f, 1.25f, 1.85f) : new Color(1.62f, 0.90f, 0.22f));
                if (director != null)
                {
                    if (isLeft) director.CourtEdgeCyanMats.Add(accentLedMat);
                    else director.CourtEdgeAmberMats.Add(accentLedMat);
                }

                // 1. Exterior Architectural Shell, Cantilever Slab, Gold Pinstripe & Structural Struts
                CreateLocalBox(suite, "FloorSlab", new Vector3(0.0f, 0.0f, 0.0f), new Vector3(2.35f, 0.20f, 3.84f), obsidianSlabMat);
                CreateLocalBox(suite, "LowerFascia", new Vector3(1.12f, -0.05f, 0.0f), new Vector3(0.14f, 0.12f, 3.86f), steelLightMat);
                CreateLocalBox(suite, "GoldPinstripe_Front", new Vector3(1.185f, 0.05f, 0.0f), new Vector3(0.025f, 0.028f, 3.86f), seatTrimGoldMat);
                CreateLocalBox(suite, "GoldPinstripe_S", new Vector3(0.0f, 0.05f, -1.93f), new Vector3(2.36f, 0.028f, 0.025f), seatTrimGoldMat);
                CreateLocalBox(suite, "GoldPinstripe_N", new Vector3(0.0f, 0.05f, 1.93f), new Vector3(2.36f, 0.028f, 0.025f), seatTrimGoldMat);
                CreateLocalBox(suite, "SlabAccentLed_Front", new Vector3(1.19f, -0.02f, 0.0f), new Vector3(0.022f, 0.028f, 3.78f), accentLedMat);

                // Side structural shear walls with horizontal brushed-steel architectural fins & warm slit accents
                CreateLocalBox(suite, "SideWall_S", new Vector3(-0.08f, 0.75f, -1.80f), new Vector3(2.04f, 1.30f, 0.15f), obsidianSlabMat);
                CreateLocalBox(suite, "SideWall_N", new Vector3(-0.08f, 0.75f, 1.80f), new Vector3(2.04f, 1.30f, 0.15f), obsidianSlabMat);
                CreateLocalBox(suite, "SideTrim_S", new Vector3(0.94f, 0.75f, -1.80f), new Vector3(0.06f, 1.30f, 0.17f), steelLightMat);
                CreateLocalBox(suite, "SideTrim_N", new Vector3(0.94f, 0.75f, 1.80f), new Vector3(0.06f, 1.30f, 0.17f), steelLightMat);
                float[] finYs = { 0.42f, 0.75f, 1.08f };
                for (int f = 0; f < finYs.Length; f++)
                {
                    CreateLocalBox(suite, $"SideFin_S_{f}", new Vector3(-0.08f, finYs[f], -1.89f), new Vector3(1.82f, 0.030f, 0.030f), f == 1 ? seatTrimGoldMat : steelLightMat);
                    CreateLocalBox(suite, $"SideFin_N_{f}", new Vector3(-0.08f, finYs[f], 1.89f), new Vector3(1.82f, 0.030f, 0.030f), f == 1 ? seatTrimGoldMat : steelLightMat);
                }
                CreateLocalBox(suite, "SideSlotLed_S", new Vector3(0.64f, 0.75f, -1.886f), new Vector3(0.030f, 1.02f, 0.022f), accentLedMat);
                CreateLocalBox(suite, "SideSlotLed_N", new Vector3(0.64f, 0.75f, 1.886f), new Vector3(0.030f, 1.02f, 0.022f), accentLedMat);

                // 3 Angled brushed-steel diagonal support struts anchored cleanly to Tier 4 (topY = 2.06 -> local y = -0.78)
                float[] strutZs = { -1.24f, 0.0f, 1.24f };
                for (int s = 0; s < strutZs.Length; s++)
                {
                    float sz = strutZs[s];
                    Vector3 pTop = new Vector3(0.82f, -0.09f, sz);
                    Vector3 pBot = new Vector3(0.20f, -0.78f, sz);
                    Vector3 mid = (pTop + pBot) * 0.5f;
                    float len = Vector3.Distance(pTop, pBot);
                    float angZ = Mathf.Atan2(pTop.y - pBot.y, pTop.x - pBot.x) * Mathf.Rad2Deg;
                    CreateLocalBox(suite, $"SupportStrut_{s}", mid, new Vector3(len, 0.08f, 0.10f), steelLightMat, Quaternion.Euler(0f, 0f, angZ));
                    CreateLocalBox(suite, $"StrutFoot_{s}", new Vector3(pBot.x, pBot.y + 0.025f, sz), new Vector3(0.22f, 0.05f, 0.20f), steelDarkMat);
                }

                // Recessed warm soffit downlights under the front cantilever slab
                float[] soffitZs = { -1.20f, -0.40f, 0.40f, 1.20f };
                for (int d = 0; d < soffitZs.Length; d++)
                {
                    CreateLocalBox(suite, $"SoffitLight_{d}", new Vector3(0.88f, -0.105f, soffitZs[d]), new Vector3(0.20f, 0.02f, 0.11f), warmDownlightMat);
                }

                // 2. Panoramic Tinted Glass, Anodized Mullions & Cantilevered Viewing Parapet
                CreateLocalBox(suite, "FrontGlass", new Vector3(0.86f, 0.74f, 0.0f), new Vector3(0.026f, 1.24f, 3.44f), boothGlassMat);
                CreateLocalBox(suite, "WindowFrame_Bot", new Vector3(0.86f, 0.13f, 0.0f), new Vector3(0.085f, 0.055f, 3.48f), steelDarkMat);
                CreateLocalBox(suite, "WindowFrame_Top", new Vector3(0.86f, 1.36f, 0.0f), new Vector3(0.085f, 0.055f, 3.48f), steelDarkMat);
                float[] mullionZs = { -0.86f, 0.0f, 0.86f };
                for (int m = 0; m < mullionZs.Length; m++)
                {
                    CreateLocalBox(suite, $"Mullion_{m}", new Vector3(0.86f, 0.74f, mullionZs[m]), new Vector3(0.056f, 1.26f, 0.048f), steelDarkMat);
                }

                // Exterior cantilevered viewing ledge glass parapet + champagne-gold handrail
                CreateLocalBox(suite, "BalconyGlass", new Vector3(1.14f, 0.25f, 0.0f), new Vector3(0.022f, 0.28f, 3.72f), boothGlassMat);
                CreateLocalBox(suite, "BalconyHandrail", new Vector3(1.14f, 0.405f, 0.0f), new Vector3(0.048f, 0.028f, 3.78f), seatTrimGoldMat);
                CreateLocalBox(suite, "BalconyPost_S", new Vector3(1.14f, 0.25f, -1.85f), new Vector3(0.048f, 0.32f, 0.048f), steelDarkMat);
                CreateLocalBox(suite, "BalconyPost_N", new Vector3(1.14f, 0.25f, 1.85f), new Vector3(0.048f, 0.32f, 0.048f), steelDarkMat);

                // 3. Stepped Wing Roof, Accent Edge LED, PTZ Broadcast Cameras & Telemetry Antennas
                CreateLocalBox(suite, "RoofLower", new Vector3(0.10f, 1.44f, 0.0f), new Vector3(2.66f, 0.14f, 4.02f), obsidianSlabMat);
                CreateLocalBox(suite, "RoofUpperWing", new Vector3(-0.08f, 1.55f, 0.0f), new Vector3(2.06f, 0.09f, 3.38f), steelDarkMat);
                CreateLocalBox(suite, "RoofEaveTrim", new Vector3(1.42f, 1.44f, 0.0f), new Vector3(0.05f, 0.16f, 4.04f), steelLightMat);
                CreateLocalBox(suite, "RoofGoldLine", new Vector3(1.445f, 1.50f, 0.0f), new Vector3(0.024f, 0.024f, 4.04f), seatTrimGoldMat);
                CreateLocalBox(suite, "RoofAccentLed", new Vector3(1.45f, 1.41f, 0.0f), new Vector3(0.030f, 0.040f, 3.92f), accentLedMat);

                // 2 compact PTZ broadcast cameras mounted beneath front roof eaves
                float[] camZs = { -1.18f, 1.18f };
                for (int c = 0; c < camZs.Length; c++)
                {
                    float cz = camZs[c];
                    CreateLocalBox(suite, $"PtzBracket_{c}", new Vector3(1.24f, 1.35f, cz), new Vector3(0.09f, 0.065f, 0.075f), steelDarkMat);
                    var lens = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    lens.name = $"PtzLens_{c}";
                    lens.transform.SetParent(suite, false);
                    lens.transform.localPosition = new Vector3(1.31f, 1.29f, cz);
                    lens.transform.localRotation = Quaternion.Euler(0f, 0f, -68f);
                    lens.transform.localScale = new Vector3(0.068f, 0.082f, 0.068f);
                    DestroyImmediate(lens.GetComponent<Collider>());
                    lens.GetComponent<Renderer>().sharedMaterial = screenBezelMat;
                    CreateLocalBox(suite, $"PtzTally_{c}", new Vector3(1.34f, 1.31f, cz + (c == 0 ? 0.035f : -0.035f)), new Vector3(0.022f, 0.022f, 0.022f), c == 0 ? tallyCyanMat : tallyRedMat);
                }

                // 2 rear roof telemetry antenna blades
                float[] antZs = { -1.28f, 1.28f };
                for (int a = 0; a < antZs.Length; a++)
                {
                    CreateLocalBox(suite, $"AntennaBase_{a}", new Vector3(-0.92f, 1.56f, antZs[a]), new Vector3(0.12f, 0.07f, 0.12f), steelDarkMat);
                    CreateLocalBox(suite, $"AntennaBlade_{a}", new Vector3(-0.96f, 1.76f, antZs[a]), new Vector3(0.028f, 0.38f, 0.07f), steelLightMat, Quaternion.Euler(0f, 0f, 12f));
                }

                // 4. Warm Luxury Interior: Walnut Slats, Indirect Cove, Carpet, 3-Panel Telemetry Wall, Desk & 3 Chairs
                CreateLocalBox(suite, "BackAcousticWall", new Vector3(-0.98f, 0.74f, 0.0f), new Vector3(0.12f, 1.28f, 3.52f), acousticWallMat);
                for (int w = 0; w < 9; w++)
                {
                    float wz = -1.52f + w * 0.38f;
                    CreateLocalBox(suite, $"WalnutSlat_{w}", new Vector3(-0.905f, 0.74f, wz), new Vector3(0.042f, 1.16f, 0.11f), walnutSlatMat);
                }
                // Indirect warm amber cove light strips along top & bottom of back wall
                CreateLocalBox(suite, "BackCoveTop", new Vector3(-0.89f, 1.32f, 0.0f), new Vector3(0.038f, 0.030f, 3.38f), warmCoveMat);
                CreateLocalBox(suite, "BackCoveBot", new Vector3(-0.89f, 0.14f, 0.0f), new Vector3(0.038f, 0.024f, 3.38f), warmCoveMat);

                // Interior warm slate carpet with champagne-gold perimeter inlay (resting cleanly at y = 0.105)
                CreateLocalBox(suite, "InteriorCarpet", new Vector3(-0.08f, 0.104f, 0.0f), new Vector3(1.78f, 0.012f, 3.44f), carpetSlateMat);
                CreateLocalBox(suite, "CarpetGold_Front", new Vector3(0.72f, 0.112f, 0.0f), new Vector3(0.024f, 0.008f, 3.30f), seatTrimGoldMat);
                CreateLocalBox(suite, "CarpetGold_Back", new Vector3(-0.84f, 0.112f, 0.0f), new Vector3(0.024f, 0.008f, 3.30f), seatTrimGoldMat);
                CreateLocalBox(suite, "CarpetGold_S", new Vector3(-0.06f, 0.112f, -1.63f), new Vector3(1.56f, 0.008f, 0.024f), seatTrimGoldMat);
                CreateLocalBox(suite, "CarpetGold_N", new Vector3(-0.06f, 0.112f, 1.63f), new Vector3(1.56f, 0.008f, 0.024f), seatTrimGoldMat);

                // 3-Panel Panoramic Live Broadcast Wall Display (driven live by ArenaStageDirector!)
                CreateTelemetryPanel(suite, "WallScreen_Center", new Vector3(-0.84f, 0.84f, 0.0f), new Vector3(1.42f, 0.52f), Quaternion.Euler(0f, -90f, 0f), 2.3f);
                CreateTelemetryPanel(suite, "WallScreen_S", new Vector3(-0.72f, 0.84f, -1.12f), new Vector3(0.58f, 0.46f), Quaternion.Euler(0f, -114f, 0f), 1.2f);
                CreateTelemetryPanel(suite, "WallScreen_N", new Vector3(-0.72f, 0.84f, 1.12f), new Vector3(0.58f, 0.46f), Quaternion.Euler(0f, -66f, 0f), 1.2f);

                // Cantilevered Obsidian-Slate Presidium Desk + Slim Gold Modesty Accent + Warm Under-Desk Glow
                CreateLocalBox(suite, "DeskTop", new Vector3(0.36f, 0.46f, 0.0f), new Vector3(0.48f, 0.048f, 2.78f), deskSlateMat);
                CreateLocalBox(suite, "DeskModesty", new Vector3(0.56f, 0.33f, 0.0f), new Vector3(0.044f, 0.24f, 2.72f), obsidianSlabMat);
                CreateLocalBox(suite, "DeskGoldTrim_Top", new Vector3(0.59f, 0.465f, 0.0f), new Vector3(0.020f, 0.022f, 2.80f), seatTrimGoldMat);
                CreateLocalBox(suite, "DeskGoldTrim_Bot", new Vector3(0.59f, 0.21f, 0.0f), new Vector3(0.020f, 0.022f, 2.80f), seatTrimGoldMat);
                CreateLocalBox(suite, "DeskUnderGlow", new Vector3(0.54f, 0.18f, 0.0f), new Vector3(0.030f, 0.022f, 2.58f), warmCoveMat);
                CreateLocalBox(suite, "DeskLeg_S", new Vector3(0.36f, 0.28f, -1.32f), new Vector3(0.38f, 0.34f, 0.06f), steelLightMat);
                CreateLocalBox(suite, "DeskLeg_N", new Vector3(0.36f, 0.28f, 1.32f), new Vector3(0.38f, 0.34f, 0.06f), steelLightMat);

                // 3 Dual-Monitor Broadcast Consoles + Gooseneck Microphones + 3 Executive Leather Chairs
                float[] seatZs = { -0.90f, 0.0f, 0.90f };
                for (int i = 0; i < seatZs.Length; i++)
                {
                    float sz = seatZs[i];

                    // Dual angled sleek broadcast monitors facing seated VIP (-X) with subtle accent screen glow
                    CreateLocalBox(suite, $"MonStand_{i}", new Vector3(0.46f, 0.53f, sz), new Vector3(0.036f, 0.11f, 0.07f), steelDarkMat);
                    CreateLocalBox(suite, $"MonL_{i}", new Vector3(0.44f, 0.60f, sz - 0.13f), new Vector3(0.020f, 0.15f, 0.23f), screenBezelMat, Quaternion.Euler(0f, 10f, 0f));
                    CreateLocalBox(suite, $"MonR_{i}", new Vector3(0.44f, 0.60f, sz + 0.13f), new Vector3(0.020f, 0.15f, 0.23f), screenBezelMat, Quaternion.Euler(0f, -10f, 0f));
                    CreateLocalBox(suite, $"MonGlowL_{i}", new Vector3(0.427f, 0.60f, sz - 0.13f), new Vector3(0.008f, 0.12f, 0.20f), accentLedMat, Quaternion.Euler(0f, 10f, 0f));
                    CreateLocalBox(suite, $"MonGlowR_{i}", new Vector3(0.427f, 0.60f, sz + 0.13f), new Vector3(0.008f, 0.12f, 0.20f), accentLedMat, Quaternion.Euler(0f, -10f, 0f));

                    // Slim gooseneck desk microphone
                    CreateLocalBox(suite, $"MicBase_{i}", new Vector3(0.29f, 0.495f, sz + 0.22f), new Vector3(0.048f, 0.020f, 0.048f), steelDarkMat);
                    CreateLocalBox(suite, $"MicStem_{i}", new Vector3(0.26f, 0.55f, sz + 0.21f), new Vector3(0.012f, 0.11f, 0.012f), seatFrameMat, Quaternion.Euler(0f, 0f, 22f));
                    CreateLocalBox(suite, $"MicTip_{i}", new Vector3(0.235f, 0.60f, sz + 0.21f), new Vector3(0.022f, 0.022f, 0.022f), seatTrimGoldMat);

                    // Executive Cognac-Espresso Leather Chair with Champagne-Gold Trim (scaled cleanly to 0.94f)
                    var chair = new GameObject($"ExecChair_{tag}_{i}");
                    chair.transform.SetParent(suite, false);
                    chair.transform.localPosition = new Vector3(-0.22f, 0.14f, sz);
                    chair.transform.localRotation = Quaternion.identity;
                    chair.transform.localScale = Vector3.one * 0.94f;
                    var mf = chair.AddComponent<MeshFilter>();
                    mf.sharedMesh = seatMesh;
                    var mr = chair.AddComponent<MeshRenderer>();
                    mr.sharedMaterials = execChairMats;
                    mr.shadowCastingMode = ShadowCastingMode.On;
                    mr.receiveShadows = true;
                }

                // 3 Recessed Ceiling Linear Warm-LED Light Baffles + 1 Low-Range Warm Interior PointLight (No Shadows)
                float[] baffleZs = { -0.96f, 0.0f, 0.96f };
                for (int b = 0; b < baffleZs.Length; b++)
                {
                    CreateLocalBox(suite, $"CeilingBaffle_{b}", new Vector3(0.04f, 1.35f, baffleZs[b]), new Vector3(0.88f, 0.030f, 0.08f), warmDownlightMat);
                }

                var ptGo = new GameObject($"VipInteriorLight_{tag}");
                ptGo.transform.SetParent(suite, false);
                ptGo.transform.localPosition = new Vector3(0.04f, 1.15f, 0.0f);
                var pt = ptGo.AddComponent<Light>();
                pt.type = LightType.Point;
                pt.color = new Color(1.0f, 0.85f, 0.60f);
                pt.range = 4.2f;
                pt.intensity = 2.4f;
                pt.shadows = LightShadows.None;

                // 5. Midfield 2-Row Front VIP Terrace Enclosure (Bay 1, Tiers 0–1 directly beneath the Presidium Suite)
                float edgeX = isLeft ? -2.19f : ArenaWidth + 2.19f;
                float t0X = edgeX + dir * 0.34f;
                float t1X = edgeX + dir * 1.02f;
                float[] wingZs = { 2.90f, 6.95f };
                for (int w = 0; w < wingZs.Length; w++)
                {
                    float wz = wingZs[w];
                    string wName = w == 0 ? "S" : "N";
                    // Tier 0 stepped glass divider + gold rail
                    CreateLineStrip(boothRoot, $"VipTerraceGlass0_{tag}_{wName}", new Vector3(t0X, 0.38f, wz), new Vector3(0.64f, 0.28f, 0.028f), frostedDividerMat);
                    CreateLineStrip(boothRoot, $"VipTerraceTopRail0_{tag}_{wName}", new Vector3(t0X, 0.535f, wz), new Vector3(0.68f, 0.026f, 0.050f), seatTrimGoldMat);
                    CreateLineStrip(boothRoot, $"VipTerracePost0_{tag}_{wName}", new Vector3(edgeX + dir * 0.04f, 0.38f, wz), new Vector3(0.042f, 0.30f, 0.042f), seatFrameMat);
                    // Tier 1 stepped glass divider + gold rail
                    CreateLineStrip(boothRoot, $"VipTerraceGlass1_{tag}_{wName}", new Vector3(t1X, 0.72f, wz), new Vector3(0.64f, 0.28f, 0.028f), frostedDividerMat);
                    CreateLineStrip(boothRoot, $"VipTerraceTopRail1_{tag}_{wName}", new Vector3(t1X, 0.875f, wz), new Vector3(0.68f, 0.026f, 0.050f), seatTrimGoldMat);
                    CreateLineStrip(boothRoot, $"VipTerracePost1_{tag}_{wName}", new Vector3(edgeX + dir * 0.68f, 0.72f, wz), new Vector3(0.042f, 0.30f, 0.042f), seatFrameMat);
                }
                // Champagne-gold front terrace ledge trim spanning Bay 1 Tier 0
                float frontLedgeX = edgeX + dir * 0.02f;
                CreateLineStrip(boothRoot, $"VipTerraceFrontGold_{tag}", new Vector3(frontLedgeX, 0.258f, 4.925f), new Vector3(0.040f, 0.032f, 4.10f), seatTrimGoldMat);
            }
        }

        private static void BuildLedRibbonStrip(
            Transform parent, string name, Vector3 centerPos, float length, float height,
            float yawDeg, Material boardMat, Material frameMat,
            Material ledRefMat, Shader ledShader, ArenaStageDirector director)
        {
            var grp = new GameObject(name).transform;
            grp.SetParent(parent, false);
            grp.position = centerPos;
            grp.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            Quaternion tilt = Quaternion.Euler(14f, 0f, 0f);
            CreateLocalBox(grp, "Housing", new Vector3(0f, 0f, 0f), new Vector3(length, height, 0.14f), boardMat, tilt);
            CreateLocalBox(grp, "TopRail", new Vector3(0f, height * 0.52f, 0f), new Vector3(length + 0.08f, 0.05f, 0.18f), frameMat, tilt);
            CreateLocalBox(grp, "BotRail", new Vector3(0f, -height * 0.52f, 0f), new Vector3(length + 0.08f, 0.06f, 0.20f), frameMat, tilt);

            // Continuous shader-driven LED screen surface (scrolling chevrons, telemetry bars, Boss alert & gold wave)
            Material screenMat = ledRefMat != null ? new Material(ledRefMat) : new Material(ledShader);
            screenMat.SetFloat("_AspectScale", length / 1.8f);
            screenMat.SetFloat("_ScrollOffset", 0f);
            screenMat.SetFloat("_BossAlert", 0f);
            screenMat.SetFloat("_GoldWaveAmount", 0f);
            screenMat.SetFloat("_Intensity", 1.25f);
            if (director != null) director.LedRibbonMaterials.Add(screenMat);

            var screen = GameObject.CreatePrimitive(PrimitiveType.Quad);
            screen.name = "LedScreen";
            screen.transform.SetParent(grp, false);
            screen.transform.localPosition = new Vector3(0f, 0f, 0.074f);
            screen.transform.localRotation = tilt * Quaternion.Euler(0f, 180f, 0f);
            screen.transform.localScale = new Vector3(length - 0.16f, height - 0.06f, 1f);
            DestroyImmediate(screen.GetComponent<Collider>());
            screen.GetComponent<Renderer>().sharedMaterial = screenMat;
        }

        private static Mesh CreateVolumetricConeMesh(int segments, float topRadius, float bottomRadius, float length)
        {
            var mesh = new Mesh();
            mesh.name = "VolumetricBeamCone";
            int vertCount = (segments + 1) * 2;
            var verts = new Vector3[vertCount];
            var norms = new Vector3[vertCount];
            var uvs = new Vector2[vertCount];
            var tris = new int[segments * 6];

            for (int i = 0; i <= segments; i++)
            {
                float u = (float)i / segments;
                float ang = u * Mathf.PI * 2f;
                float cx = Mathf.Cos(ang);
                float cz = Mathf.Sin(ang);
                verts[i * 2] = new Vector3(cx * topRadius, 0f, cz * topRadius);
                verts[i * 2 + 1] = new Vector3(cx * bottomRadius, -length, cz * bottomRadius);
                Vector3 n = new Vector3(cx, (bottomRadius - topRadius) / Mathf.Max(0.01f, length), cz).normalized;
                norms[i * 2] = n;
                norms[i * 2 + 1] = n;
                uvs[i * 2] = new Vector2(u, 0f);
                uvs[i * 2 + 1] = new Vector2(u, 1f);
            }

            int ti = 0;
            for (int i = 0; i < segments; i++)
            {
                int a = i * 2;
                int b = a + 1;
                int c = a + 2;
                int d = a + 3;
                tris[ti++] = a;
                tris[ti++] = c;
                tris[ti++] = b;
                tris[ti++] = c;
                tris[ti++] = d;
                tris[ti++] = b;
            }
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void BuildVolumetricBeams(Transform parent, Shader fallbackUnlit, ArenaStageDirector director)
        {
            var beamRef = Resources.Load<Material>("Materials/ArenaVolumetricBeamRef");
            Shader beamShader = beamRef != null ? beamRef.shader : Shader.Find("Custom/ArenaVolumetricBeamURP");
            if (beamShader == null) beamShader = fallbackUnlit;

            var beamsRoot = new GameObject("VolumetricLightBeams").transform;
            beamsRoot.SetParent(parent, false);

            var rearMesh = CreateVolumetricConeMesh(28, 0.34f, 2.85f, 10.2f);
            var frontMesh = CreateVolumetricConeMesh(24, 0.22f, 1.55f, 5.2f);

            var configs = new (string name, Vector3 origin, Vector3 target, Mesh mesh, float opacity)[]
            {
                ("Beam_RearL",  new Vector3(-4.35f, 5.35f, 14.31f), new Vector3(3.4f, 0f, 5.8f), rearMesh, 0.115f),
                ("Beam_RearR",  new Vector3(ArenaWidth + 4.35f, 5.35f, 14.31f), new Vector3(ArenaWidth - 3.4f, 0f, 5.8f), rearMesh, 0.115f),
                ("Beam_FrontL", new Vector3(-1.26f, 1.28f, -2.25f), new Vector3(2.2f, 0.3f, 2.1f), frontMesh, 0.068f),
                ("Beam_FrontR", new Vector3(ArenaWidth + 1.26f, 1.28f, -2.25f), new Vector3(ArenaWidth - 2.2f, 0.3f, 2.1f), frontMesh, 0.068f),
            };

            for (int i = 0; i < configs.Length; i++)
            {
                var cfg = configs[i];
                var go = new GameObject(cfg.name);
                go.transform.SetParent(beamsRoot, false);
                go.transform.position = cfg.origin;
                Vector3 dir = (cfg.target - cfg.origin).normalized;
                go.transform.rotation = Quaternion.FromToRotation(Vector3.down, dir);

                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = cfg.mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;

                Material bm = beamRef != null ? new Material(beamRef) : new Material(beamShader);
                bm.SetColor("_BeamColor", new Color(0.62f, 0.86f, 1.00f, 1.0f));
                bm.SetFloat("_Opacity", cfg.opacity);
                bm.SetFloat("_NoiseSpeed", 0.35f + i * 0.06f);
                mr.sharedMaterial = bm;

                if (director != null)
                {
                    director.BeamMaterials.Add(bm);
                    director.BeamBaseOpacities.Add(cfg.opacity);
                }
            }
        }

        private static void BuildArenaDustMotes(Transform parent, Shader fallbackUnlit)
        {
            var go = new GameObject("ArenaDustMotes");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(ArenaWidth * 0.5f, 2.8f, ArenaHeight * 0.5f);

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 11f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.13f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.75f, 0.90f, 1f, 0.14f), new Color(1f, 0.96f, 0.85f, 0.22f));
            main.maxParticles = 55;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.useUnscaledTime = true;

            var emission = ps.emission;
            emission.rateOverTime = 7f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(18f, 3.8f, 10.5f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);
            vel.y = new ParticleSystem.MinMaxCurve(0.03f, 0.12f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.06f, 0.06f);

            // Soft circular dust texture
            const int sz = 32;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float c = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float r = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                    float a = r < 1f ? Mathf.Pow(1f - r, 2.2f) : 0f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();

            var refTrans = Resources.Load<Material>("Materials/URPUnlitTransparentRef");
            var mat = refTrans != null ? new Material(refTrans) : new Material(fallbackUnlit);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            mat.mainTexture = tex;
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Surface", 1f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.One);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = 3100;

            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = mat;
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;
        }

        private static void BuildCenterHoloRing(Transform root, Shader fallbackUnlit, ArenaStageDirector director)
        {
            const int sz = 256;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            float half = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    float deg = (ang * Mathf.Rad2Deg + 360f) % 360f;

                    float a = 0f;
                    // Outer segmented tactical arc ring (4 quadrant gaps)
                    float qMod = deg % 90f;
                    if (qMod > 12f && qMod < 78f)
                    {
                        float dOuter = Mathf.Abs(r - 0.88f);
                        if (dOuter < 0.024f) a = Mathf.Max(a, 1f - dOuter / 0.024f);
                    }
                    // Inner thin dashed ring
                    float dashMod = deg % 30f;
                    if (dashMod > 6f && dashMod < 22f)
                    {
                        float dInner = Mathf.Abs(r - 0.68f);
                        if (dInner < 0.015f) a = Mathf.Max(a, (1f - dInner / 0.015f) * 0.72f);
                    }
                    // 4 crisp cardinal ticks
                    if (qMod < 3.2f || qMod > 86.8f)
                    {
                        if (r > 0.74f && r < 0.96f) a = Mathf.Max(a, 0.85f);
                    }
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();

            var refTrans = Resources.Load<Material>("Materials/URPUnlitTransparentRef");
            var mat = refTrans != null ? new Material(refTrans) : new Material(fallbackUnlit);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            mat.mainTexture = tex;
            Color col = new Color(0.28f, 0.82f, 1.00f, 0.26f);
            mat.SetColor("_BaseColor", col);
            mat.color = col;
            mat.SetFloat("_Surface", 1f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.One);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = 2528;

            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "CenterHoloRing";
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(ArenaWidth * 0.5f, 0.008f, ArenaHeight * 0.5f);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = new Vector3(2.95f, 2.95f, 1f);
            DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = mat;

            if (director != null)
            {
                director.CenterHoloRingTransform = go.transform;
                director.CenterHoloRingMat = mat;
            }
        }

        private static void BuildSpectatorShimmer(
            Transform standsRoot, Material unlitMatRef, Shader unlit, ArenaStageDirector director,
            int tierCount, float tierDepth, float lowerStepY, float deckJumpY, float upperStepY, float tier0TopY,
            float[] aisleZs, float sideEdgeOffset, float cornerCenterX, float cornerCenterZ, float cornerR0)
        {
            var grpMats = new Material[4];
            for (int g = 0; g < 4; g++)
            {
                grpMats[g] = CreateHdrUnlitMat(unlitMatRef, unlit, new Color(0.55f, 0.85f, 1.25f, 1f));
                if (director != null) director.SpectatorGlowMats.Add(grpMats[g]);
            }

            // Aligned low-profile ambient shimmer markers along tier front lips, aisles & curved corner Wedge 1 (135°)
            var shimmerRoot = new GameObject("SpectatorShimmer").transform;
            shimmerRoot.SetParent(standsRoot, false);
            float[] lipZs = { -1.65f, 2.22f, 2.94f, 6.88f, 7.60f };
            float cos135 = -0.70710678f;
            float sin135 = 0.70710678f;
            for (int side = 0; side < 2; side++)
            {
                float dir = side == 0 ? -1f : 1f;
                float edgeX = side == 0 ? -sideEdgeOffset : ArenaWidth + sideEdgeOffset;
                for (int tier = 0; tier < tierCount; tier++)
                {
                    float r0 = tier * tierDepth;
                    float tx = edgeX + dir * (r0 + tierDepth * 0.5f);
                    float topY = tier < 4
                        ? tier0TopY + tier * lowerStepY
                        : tier0TopY + 3 * lowerStepY + deckJumpY + (tier - 3) * upperStepY;
                    for (int k = 0; k < lipZs.Length; k++)
                    {
                        int grpIdx = (tier + k + side) % 4;
                        CreateLineStrip(shimmerRoot, $"TierMarker_{side}_{tier}_{k}", new Vector3(tx - dir * (tierDepth * 0.5f - 0.005f), topY + 0.012f, lipZs[k]), new Vector3(0.020f, 0.018f, 0.11f), grpMats[grpIdx]);
                    }
                    for (int a = 0; a < aisleZs.Length; a++)
                    {
                        int grpIdx = (tier + a + 2) % 4;
                        CreateLineStrip(shimmerRoot, $"AisleNode_{side}_{tier}_{a}", new Vector3(tx - dir * 0.14f, topY + 0.010f, aisleZs[a]), new Vector3(0.06f, 0.012f, 0.032f), grpMats[grpIdx]);
                    }

                    // Curved corner Wedge 1 (135°) tier shimmer node
                    float R = (cornerR0 + r0) * 0.96592583f;
                    float cmx = cornerCenterX + R * cos135;
                    float cmz = cornerCenterZ + R * sin135;
                    float cx = side == 0 ? cmx : (ArenaWidth - cmx);
                    int cGrp = (tier + side + 1) % 4;
                    CreateBox(shimmerRoot, $"CornerMarker_{side}_{tier}", new Vector3(cx, topY + 0.012f, cmz), new Vector3(0.11f, 0.018f, 0.022f), grpMats[cGrp], Quaternion.Euler(0f, side == 0 ? -45f : 45f, 0f));
                }
            }
        }

        private static void CreateTrapezoidPrism(
            Transform parent, string name, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3,
            float yBot, float yTop, Material mat)
        {
            Vector3 b0 = new Vector3(p0.x, yBot, p0.y);
            Vector3 b1 = new Vector3(p1.x, yBot, p1.y);
            Vector3 b2 = new Vector3(p2.x, yBot, p2.y);
            Vector3 b3 = new Vector3(p3.x, yBot, p3.y);
            Vector3 t0 = new Vector3(p0.x, yTop, p0.y);
            Vector3 t1 = new Vector3(p1.x, yTop, p1.y);
            Vector3 t2 = new Vector3(p2.x, yTop, p2.y);
            Vector3 t3 = new Vector3(p3.x, yTop, p3.y);
            Vector3 center = (b0 + b1 + b2 + b3 + t0 + t1 + t2 + t3) * 0.125f;

            var verts = new System.Collections.Generic.List<Vector3>(24);
            var norms = new System.Collections.Generic.List<Vector3>(24);
            var uvs = new System.Collections.Generic.List<Vector2>(24);
            var tris = new System.Collections.Generic.List<int>(36);

            void AddQuad(Vector3 v0, Vector3 v1, Vector3 v2, Vector3 v3)
            {
                Vector3 fc = (v0 + v1 + v2 + v3) * 0.25f;
                Vector3 n = Vector3.Cross(v1 - v0, v2 - v0);
                if (n.sqrMagnitude < 1e-8f) n = Vector3.Cross(v2 - v0, v3 - v0);
                n.Normalize();
                if (Vector3.Dot(n, fc - center) < 0f)
                {
                    Vector3 tmp = v1; v1 = v3; v3 = tmp;
                    n = -n;
                }
                int idx = verts.Count;
                verts.Add(v0); verts.Add(v1); verts.Add(v2); verts.Add(v3);
                norms.Add(n); norms.Add(n); norms.Add(n); norms.Add(n);
                uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(1f, 0f));
                uvs.Add(new Vector2(1f, 1f)); uvs.Add(new Vector2(0f, 1f));
                tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
                tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 3);
            }

            AddQuad(t0, t1, t2, t3); // Top
            AddQuad(b3, b2, b1, b0); // Bottom
            AddQuad(b0, b1, t1, t0); // Side 0-1
            AddQuad(b1, b2, t2, t1); // Side 1-2
            AddQuad(b2, b3, t3, t2); // Side 2-3
            AddQuad(b3, b0, t0, t3); // Side 3-0

            var mesh = new Mesh();
            mesh.name = name + "_Mesh";
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.On;
            mr.receiveShadows = true;
        }

        private static void BuildRadialStairFlight(
            Transform parent, string name, Vector2 startXZ, Vector2 endXZ, float width,
            int tierCount, float tier0TopY, float lowerStepY, float deckJumpY, float upperStepY,
            Material treadMat, Material riserMat, Material trimMat,
            Material stepLedMat, Material railMat, Material postMat, bool addHandrail,
            float miterTanNeg = 0f, float miterTanPos = 0f, Material cheekLedMat = null)
        {
            var grp = new GameObject(name).transform;
            grp.SetParent(parent, false);

            Vector2 delta = endXZ - startXZ;
            float totalLen = delta.magnitude;
            if (totalLen < 0.1f) return;
            Vector2 fwd = delta / totalLen;
            Vector2 side = new Vector2(-fwd.y, fwd.x);
            float yawDeg = -Mathf.Atan2(fwd.y, fwd.x) * Mathf.Rad2Deg;
            Quaternion yawRot = Quaternion.Euler(0f, yawDeg, 0f);

            float TierTopY(int tier)
            {
                return tier < 4
                    ? tier0TopY + tier * lowerStepY
                    : tier0TopY + 3 * lowerStepY + deckJumpY + (tier - 3) * upperStepY;
            }

            float tierLen = totalLen / tierCount;
            const float treadThick = 0.024f;

            for (int t = 0; t < tierCount; t++)
            {
                float topY = TierTopY(t);
                float prevY = t == 0 ? 0f : TierTopY(t - 1);
                int stepsPerTier = (t == 4) ? 4 : 3;
                float subLen = tierLen / stepsPerTier;

                if (t == 0)
                {
                    Vector2 c0 = startXZ + fwd * (0.5f * subLen);
                    float bodyH0 = (topY + 0.14f) - treadThick;
                    CreateBox(grp, "StepBody_0", new Vector3(c0.x, -0.14f + bodyH0 * 0.5f, c0.y), new Vector3(subLen + 0.01f, bodyH0, width), riserMat, yawRot);
                    CreateBox(grp, "StepTread_0", new Vector3(c0.x, topY + 0.012f - treadThick * 0.5f, c0.y), new Vector3(subLen + 0.02f, treadThick, width + 0.02f), treadMat, yawRot);
                    Vector2 lip0 = startXZ + fwd * 0.015f;
                    CreateBox(grp, "StepLed_0", new Vector3(lip0.x, topY + 0.015f, lip0.y), new Vector3(0.018f, 0.012f, width - 0.08f), stepLedMat, yawRot);
                    continue;
                }

                for (int s = 0; s < stepsPerTier; s++)
                {
                    int idx = t * 10 + s;
                    float stepTopY = prevY + (topY - prevY) * ((s + 1f) / stepsPerTier);
                    float dStart = t * tierLen + (s - (stepsPerTier - 1)) * subLen;
                    float dist = dStart + subLen * 0.5f;
                    Vector2 c = startXZ + fwd * dist;

                    float bodyH = (stepTopY + 0.14f) - treadThick;
                    if (bodyH > 0.01f)
                    {
                        CreateBox(grp, $"StepBody_{idx}", new Vector3(c.x, -0.14f + bodyH * 0.5f, c.y), new Vector3(subLen + 0.008f, bodyH, width), riserMat, yawRot);
                    }
                    CreateBox(grp, $"StepTread_{idx}", new Vector3(c.x, stepTopY + 0.012f - treadThick * 0.5f, c.y), new Vector3(subLen + 0.016f, treadThick, width + 0.02f), treadMat, yawRot);
                    Vector2 lip = startXZ + fwd * (dStart + 0.012f);
                    CreateBox(grp, $"StepLed_{idx}", new Vector3(lip.x, stepTopY + 0.015f, lip.y), new Vector3(0.018f, 0.012f, width - 0.08f), stepLedMat, yawRot);
                }
            }

            // Clean top exit landing finishing flush against the outer rim wall on Tier 7
            {
                float topY = TierTopY(tierCount - 1);
                float subLen3 = tierLen / 3f;
                float landStart = (tierCount - 1) * tierLen + subLen3;
                float landLen = tierLen - subLen3;
                Vector2 cTop = startXZ + fwd * (landStart + landLen * 0.5f);
                float bodyHTop = (topY + 0.14f) - treadThick;
                CreateBox(grp, "StepBody_TopLanding", new Vector3(cTop.x, -0.14f + bodyHTop * 0.5f, cTop.y), new Vector3(landLen + 0.01f, bodyHTop, width), riserMat, yawRot);
                CreateBox(grp, "StepTread_TopLanding", new Vector3(cTop.x, topY + 0.012f - treadThick * 0.5f, cTop.y), new Vector3(landLen + 0.02f, treadThick, width + 0.02f), treadMat, yawRot);
            }

            // 2-slope angled steel side cheek curbs + paired parallel glowing cheek guide rails matching Lower (0..3) & Upper (4..7) Bowls
            float cheekOff = width * 0.5f + 0.025f;
            float yL0 = TierTopY(0) - 0.04f;
            float yL3 = TierTopY(3) - 0.04f;
            float yU4 = TierTopY(4) - 0.04f;
            float yU7 = TierTopY(tierCount - 1) - 0.04f;

            void AddCheekSeg(string segTag, int cSign, float sA, float yA, float sB, float yB)
            {
                float hRun = sB - sA;
                float vRise = yB - yA;
                float slopeLen = Mathf.Sqrt(hRun * hRun + vRise * vRise);
                float slopeDeg = Mathf.Atan2(vRise, hRun) * Mathf.Rad2Deg;
                Quaternion rot = Quaternion.Euler(0f, yawDeg, slopeDeg);
                Vector2 pos = startXZ + fwd * ((sA + sB) * 0.5f) + side * (cSign * cheekOff);
                float ym = (yA + yB) * 0.5f;
                CreateBox(grp, $"CheekCurb_{segTag}", new Vector3(pos.x, ym - 0.04f, pos.y), new Vector3(slopeLen + 0.10f, 0.075f, 0.036f), trimMat, rot);
                if (cheekLedMat != null)
                {
                    CreateBox(grp, $"CheekLed_{segTag}", new Vector3(pos.x, ym, pos.y), new Vector3(slopeLen + 0.02f, 0.026f, 0.024f), cheekLedMat, rot);
                }
            }

            for (int cSign = -1; cSign <= 1; cSign += 2)
            {
                float mTan = cSign < 0 ? miterTanNeg : miterTanPos;
                float off = -cheekOff * mTan;
                string sName = cSign < 0 ? "L" : "R";

                AddCheekSeg($"Low_{sName}", cSign, 0f * tierLen + off, yL0, 3f * tierLen + off, yL3);
                AddCheekSeg($"Mid_{sName}", cSign, 3f * tierLen + off, yL3, 4f * tierLen + off, yU4);
                AddCheekSeg($"Up_{sName}", cSign, 4f * tierLen + off, yU4, (tierCount - 1) * tierLen + off, yU7);

                if (cheekLedMat != null)
                {
                    int[] rowStanchions = { 0, 2, 4, 6 };
                    for (int ri = 0; ri < rowStanchions.Length; ri++)
                    {
                        int rt = rowStanchions[ri];
                        if (rt >= tierCount) continue;
                        float sRow = rt * tierLen + 0.12f + off;
                        float yRow = TierTopY(rt);
                        Vector2 pSt = startXZ + fwd * sRow + side * (cSign * (cheekOff + 0.036f));
                        CreateBox(grp, $"RowStanchion_{sName}_{rt}", new Vector3(pSt.x, yRow + 0.07f, pSt.y), new Vector3(0.042f, 0.14f, 0.042f), trimMat, yawRot);
                        CreateBox(grp, $"RowPip_{sName}_{rt}", new Vector3(pSt.x, yRow + 0.145f, pSt.y), new Vector3(0.028f, 0.020f, 0.028f), cheekLedMat, yawRot);
                    }
                }
            }

            if (addHandrail)
            {
                Vector2 rBot = startXZ + fwd * 0.14f;
                Vector2 rTop = endXZ - fwd * 0.14f;
                float ryBot = TierTopY(0) * 0.5f + 0.36f;
                float ryTop = TierTopY(tierCount - 1) + 0.38f;
                float rHoriz = Vector2.Distance(rBot, rTop);
                float rSlopeLen = Mathf.Sqrt(rHoriz * rHoriz + (ryTop - ryBot) * (ryTop - ryBot));
                float rSlopeDeg = Mathf.Atan2(ryTop - ryBot, rHoriz) * Mathf.Rad2Deg;
                Vector2 rMid = (rBot + rTop) * 0.5f;
                float rMidY = (ryBot + ryTop) * 0.5f;
                CreateBox(grp, "CenterHandrail", new Vector3(rMid.x, rMidY, rMid.y), new Vector3(rSlopeLen, 0.034f, 0.034f), railMat, Quaternion.Euler(0f, yawDeg, rSlopeDeg));

                float[] postTs = { 0.05f, 0.36f, 0.68f, 0.96f };
                for (int p = 0; p < postTs.Length; p++)
                {
                    float pt = postTs[p];
                    Vector2 pXZ = Vector2.Lerp(rBot, rTop, pt);
                    float pTopY = Mathf.Lerp(ryBot, ryTop, pt);
                    CreateCylinder(grp, $"HandrailPost_{p}", new Vector3(pXZ.x, pTopY - 0.19f, pXZ.y), new Vector3(0.028f, 0.19f, 0.028f), postMat);
                }
            }
        }

        private static void BuildSuiteRingSegment(
            Transform parent, string name, Vector2 pA, Vector2 pB, float lowerY, float upperY,
            Material fasciaMat, Material ledMat, Material glassMat, Material backMat,
            Material mullionMat, Material warmCoveMat, Material glassRailMat, Material handrailMat,
            bool withWarmGlow, bool withTopBalustrade)
        {
            float len = Vector2.Distance(pA, pB);
            if (len < 0.22f) return;
            Vector2 u = (pB - pA).normalized;
            Vector2 inward = new Vector2(u.y, -u.x);
            Vector2 mid = (pA + pB) * 0.5f;
            float yawDeg = -Mathf.Atan2(u.y, u.x) * Mathf.Rad2Deg;
            Quaternion rot = Quaternion.Euler(0f, yawDeg, 0f);

            float fasciaH = 0.27f;
            float fasciaBotY = upperY - fasciaH;
            float winH = Mathf.Max(0.20f, fasciaBotY - lowerY);
            float winMidY = lowerY + winH * 0.5f;

            // Recessed Suite interior dark backing
            Vector2 pBack = mid - inward * 0.04f;
            CreateBox(parent, $"{name}_Back", new Vector3(pBack.x, winMidY, pBack.y), new Vector3(len + 0.02f, winH, 0.04f), backMat, rot);
            // Tinted panoramic suite glass band
            Vector2 pGlass = mid + inward * 0.01f;
            CreateBox(parent, $"{name}_Glass", new Vector3(pGlass.x, winMidY, pGlass.y), new Vector3(len, winH - 0.02f, 0.024f), glassMat, rot);
            // Warm interior ceiling cove glow strip tucked behind glass
            if (withWarmGlow && warmCoveMat != null)
            {
                Vector2 pCove = mid - inward * 0.01f;
                CreateBox(parent, $"{name}_Cove", new Vector3(pCove.x, fasciaBotY - 0.04f, pCove.y), new Vector3(Mathf.Max(0.10f, len - 0.14f), 0.026f, 0.020f), warmCoveMat, rot);
            }
            // Vertical brushed-steel mullions spaced ~0.95m
            int mullCount = Mathf.Max(2, Mathf.RoundToInt(len / 0.95f) + 1);
            for (int m = 0; m < mullCount; m++)
            {
                float frac = mullCount == 1 ? 0.5f : (float)m / (mullCount - 1);
                Vector2 pm = Vector2.Lerp(pA, pB, frac) + inward * 0.022f;
                CreateBox(parent, $"{name}_Mullion_{m}", new Vector3(pm.x, winMidY, pm.y), new Vector3(0.038f, winH, 0.040f), mullionMat, rot);
            }
            // Cantilevered architectural fascia beam overhanging +0.10m inward
            Vector2 pFascia = mid + inward * 0.05f;
            CreateBox(parent, $"{name}_Fascia", new Vector3(pFascia.x, fasciaBotY + fasciaH * 0.5f + 0.005f, pFascia.y), new Vector3(len + 0.04f, fasciaH + 0.01f, 0.14f), fasciaMat, rot);
            if (ledMat != null)
            {
                Vector2 pLed = mid + inward * 0.125f;
                CreateBox(parent, $"{name}_Led", new Vector3(pLed.x, upperY - 0.13f, pLed.y), new Vector3(Mathf.Max(0.10f, len - 0.04f), 0.034f, 0.018f), ledMat, rot);
            }
            // Upper-Deck front glass balustrade + cap handrail
            if (withTopBalustrade)
            {
                Vector2 pRail = mid + inward * 0.08f;
                CreateBox(parent, $"{name}_TopGlass", new Vector3(pRail.x, upperY + 0.09f, pRail.y), new Vector3(len, 0.16f, 0.026f), glassRailMat, rot);
                CreateBox(parent, $"{name}_TopCap", new Vector3(pRail.x, upperY + 0.18f, pRail.y), new Vector3(len + 0.04f, 0.024f, 0.046f), handrailMat, rot);
            }
        }

        private static void BuildEmbeddedVomitory(
            Transform parent, string name, Vector3 frontCenterPos, float yawDeg, float width, float depth,
            Material frameMat, Material trimMat, Material voidMat, Material glassMat,
            Material soffitMat, Material accentMat)
        {
            var grp = new GameObject(name).transform;
            grp.SetParent(parent, false);
            grp.position = frontCenterPos;
            grp.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            // Local +Z faces inward toward court; y=0 rests at Tier 5 front edge; extends to local z = -depth (Tier 7 front edge)

            float halfW = width * 0.5f;
            float wallT = 0.09f;
            float wallH = 0.58f;

            // Sunken dark chute / stairwell backing tilted subtly back to hide concrete risers with zero z-fighting
            CreateLocalBox(grp, "VoidFloor", new Vector3(0f, 0.04f, -depth * 0.5f), new Vector3(width - 0.06f, 0.04f, depth - 0.04f), voidMat);
            CreateLocalBox(grp, "VoidBack", new Vector3(0f, 0.36f, -depth + 0.08f), new Vector3(width - 0.04f, 0.68f, 0.10f), voidMat);
            CreateLocalBox(grp, "VoidSlope", new Vector3(0f, 0.24f, -depth * 0.48f), new Vector3(width - 0.08f, 0.14f, depth * 0.96f), voidMat, Quaternion.Euler(16f, 0f, 0f));

            // Concrete retaining side walls
            CreateLocalBox(grp, "WallL", new Vector3(-halfW + wallT * 0.5f, wallH * 0.5f, -depth * 0.5f), new Vector3(wallT, wallH, depth), frameMat);
            CreateLocalBox(grp, "WallR", new Vector3(halfW - wallT * 0.5f, wallH * 0.5f, -depth * 0.5f), new Vector3(wallT, wallH, depth), frameMat);
            CreateLocalBox(grp, "RearLintel", new Vector3(0f, 0.66f, -depth + 0.10f), new Vector3(width + 0.06f, 0.14f, 0.18f), frameMat);

            // Soft recessed soffit glow & section bar inside portal rear
            CreateLocalBox(grp, "SoffitGlow", new Vector3(0f, 0.58f, -depth + 0.16f), new Vector3(width - 0.22f, 0.024f, 0.04f), soffitMat);
            CreateLocalBox(grp, "HeaderLed", new Vector3(0f, 0.66f, -depth + 0.198f), new Vector3(width - 0.20f, 0.036f, 0.018f), accentMat);

            // Iconic Mercedes-Benz U-shaped brushed-titanium guardrail + frosted glass surround
            float railY = wallH + 0.07f;
            float capY = wallH + 0.145f;
            CreateLocalBox(grp, "GlassL", new Vector3(-halfW + wallT * 0.5f, railY, -depth * 0.5f), new Vector3(0.026f, 0.14f, depth), glassMat);
            CreateLocalBox(grp, "GlassR", new Vector3(halfW - wallT * 0.5f, railY, -depth * 0.5f), new Vector3(0.026f, 0.14f, depth), glassMat);
            CreateLocalBox(grp, "RailCapL", new Vector3(-halfW + wallT * 0.5f, capY, -depth * 0.5f), new Vector3(0.052f, 0.026f, depth + 0.04f), trimMat);
            CreateLocalBox(grp, "RailCapR", new Vector3(halfW - wallT * 0.5f, capY, -depth * 0.5f), new Vector3(0.052f, 0.026f, depth + 0.04f), trimMat);
            CreateLocalBox(grp, "RailCapBack", new Vector3(0f, 0.745f, -depth + 0.10f), new Vector3(width + 0.08f, 0.028f, 0.20f), trimMat);
        }

        private static void BuildCourtsideZone(
            Transform deco, Material steelDarkMat, Material steelLightMat, Material deskTopMat,
            Material goldMat, Material ledCyanSoft, Material ledAmber,
            System.Collections.Generic.List<Matrix4x4> vipMatrices)
        {
            var csRoot = new GameObject("CourtsideZone").transform;
            csRoot.SetParent(deco, false);
            Vector3 csSeatScale = Vector3.one * 0.56f;

            // Left & Right midfield broadcast/technical desks + courtside folding VIP seats (Bay 0 & Bay 2)
            float[] vipBay0Zs = { 0.45f, 0.90f, 1.35f, 1.80f };
            float[] vipBay2Zs = { 7.90f, 8.35f, 8.80f, 9.25f };

            for (int side = 0; side < 2; side++)
            {
                bool isLeft = side == 0;
                string tag = isLeft ? "L" : "R";
                float x = isLeft ? -1.64f : ArenaWidth + 1.64f;
                float dir = isLeft ? 1f : -1f; // faces toward court
                Quaternion seatRot = Quaternion.Euler(0f, isLeft ? 0f : 180f, 0f);
                Material accent = isLeft ? ledCyanSoft : ledAmber;

                // Technical / Broadcast Desk (z = 4.92, length 2.60m)
                CreateLineStrip(csRoot, $"TechDeskBody_{tag}", new Vector3(x, 0.05f, 4.92f), new Vector3(0.38f, 0.24f, 2.60f), steelDarkMat);
                CreateLineStrip(csRoot, $"TechDeskTop_{tag}", new Vector3(x, 0.185f, 4.92f), new Vector3(0.44f, 0.036f, 2.66f), deskTopMat);
                CreateLineStrip(csRoot, $"TechDeskTrim_{tag}", new Vector3(x + dir * 0.222f, 0.185f, 4.92f), new Vector3(0.016f, 0.022f, 2.66f), goldMat);
                CreateLineStrip(csRoot, $"TechDeskLed_{tag}", new Vector3(x + dir * 0.198f, 0.06f, 4.92f), new Vector3(0.014f, 0.024f, 2.46f), accent);

                float[] opZs = { 4.10f, 4.92f, 5.74f };
                for (int o = 0; o < opZs.Length; o++)
                {
                    float oz = opZs[o];
                    CreateLineStrip(csRoot, $"TechMon_{tag}_{o}", new Vector3(x + dir * 0.09f, 0.265f, oz), new Vector3(0.026f, 0.13f, 0.28f), steelDarkMat);
                    CreateLineStrip(csRoot, $"TechMonGlow_{tag}_{o}", new Vector3(x + dir * 0.072f, 0.265f, oz), new Vector3(0.008f, 0.10f, 0.24f), accent);
                    CreateLineStrip(csRoot, $"TechChair_{tag}_{o}", new Vector3(x - dir * 0.22f, 0.08f, oz), new Vector3(0.20f, 0.20f, 0.22f), steelDarkMat);
                }

                // Low matte-black VIP plinths & 8 courtside folding VIP seats per side (batched into CombinedSeats_Vip!)
                CreateLineStrip(csRoot, $"VipPlinth0_{tag}", new Vector3(x, -0.045f, 1.125f), new Vector3(0.42f, 0.05f, 1.85f), steelDarkMat);
                CreateLineStrip(csRoot, $"VipPlinth2_{tag}", new Vector3(x, -0.045f, 8.575f), new Vector3(0.42f, 0.05f, 1.85f), steelDarkMat);
                for (int i = 0; i < vipBay0Zs.Length; i++)
                {
                    vipMatrices.Add(Matrix4x4.TRS(new Vector3(x, -0.02f, vipBay0Zs[i]), seatRot, csSeatScale));
                }
                for (int i = 0; i < vipBay2Zs.Length; i++)
                {
                    vipMatrices.Add(Matrix4x4.TRS(new Vector3(x, -0.02f, vipBay2Zs[i]), seatRot, csSeatScale));
                }
            }

            // 2 Back-Line Broadcast Camera Pods in corridor z = 11.66
            float[] podXs = { 4.50f, 11.50f };
            for (int p = 0; p < podXs.Length; p++)
            {
                float px = podXs[p];
                CreateLineStrip(csRoot, $"CamPodBase_{p}", new Vector3(px, -0.045f, 11.66f), new Vector3(0.32f, 0.05f, 0.28f), steelDarkMat);
                CreateCylinder(csRoot, $"CamPodStem_{p}", new Vector3(px, 0.14f, 11.66f), new Vector3(0.055f, 0.18f, 0.055f), steelLightMat);
                CreateLineStrip(csRoot, $"CamPodHead_{p}", new Vector3(px, 0.34f, 11.64f), new Vector3(0.14f, 0.11f, 0.20f), steelDarkMat);
                CreateLineStrip(csRoot, $"CamPodLens_{p}", new Vector3(px, 0.34f, 11.51f), new Vector3(0.06f, 0.06f, 0.08f), deskTopMat);
            }
        }

        private static void BuildVomitoryPortal(
            Transform parent, string name, Vector3 basePos, float yawDeg,
            Material frameMat, Material trimMat, Material voidMat,
            Material warmSoffitMat, Material headerLedMat)
        {
            var grp = new GameObject(name).transform;
            grp.SetParent(parent, false);
            grp.position = basePos;
            grp.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            // Local +Z faces inward toward the arena court; y=0 rests flush on Tier 7 landing

            // Deep matte-black concourse tunnel void
            CreateLocalBox(grp, "Void", new Vector3(0f, 0.34f, 0.00f), new Vector3(0.64f, 0.68f, 0.12f), voidMat);
            // Brushed-steel surround jambs + lintel arch
            CreateLocalBox(grp, "JambL", new Vector3(-0.38f, 0.40f, 0.03f), new Vector3(0.12f, 0.80f, 0.16f), frameMat);
            CreateLocalBox(grp, "JambR", new Vector3(0.38f, 0.40f, 0.03f), new Vector3(0.12f, 0.80f, 0.16f), frameMat);
            CreateLocalBox(grp, "Lintel", new Vector3(0f, 0.74f, 0.04f), new Vector3(0.88f, 0.14f, 0.18f), frameMat);
            CreateLocalBox(grp, "LintelTrim", new Vector3(0f, 0.815f, 0.05f), new Vector3(0.92f, 0.028f, 0.20f), trimMat);
            // Warm indirect concourse soffit light bar inside the tunnel ceiling
            CreateLocalBox(grp, "SoffitGlow", new Vector3(0f, 0.65f, 0.06f), new Vector3(0.54f, 0.024f, 0.04f), warmSoffitMat);
            // Illuminated section-number header sign bar facing the arena bowl
            CreateLocalBox(grp, "SectionSignLed", new Vector3(0f, 0.74f, 0.136f), new Vector3(0.58f, 0.042f, 0.018f), headerLedMat);
        }

        private static void BuildCombinedSeatMesh(
            Transform parent, string name, Mesh seatMesh,
            System.Collections.Generic.List<Matrix4x4> matrices, Material[] materials)
        {
            if (matrices == null || matrices.Count == 0) return;

            int subCount = seatMesh.subMeshCount;
            Vector3[] srcVerts = seatMesh.vertices;
            Vector3[] srcNorms = seatMesh.normals;
            Vector2[] srcUvs = seatMesh.uv;
            int vPerSeat = srcVerts.Length;
            int totalVerts = vPerSeat * matrices.Count;

            var verts = new Vector3[totalVerts];
            var norms = new Vector3[totalVerts];
            var uvs = new Vector2[totalVerts];

            var srcTris = new int[subCount][];
            var dstTris = new int[subCount][];
            for (int s = 0; s < subCount; s++)
            {
                srcTris[s] = seatMesh.GetTriangles(s);
                dstTris[s] = new int[srcTris[s].Length * matrices.Count];
            }

            for (int i = 0; i < matrices.Count; i++)
            {
                Matrix4x4 m = matrices[i];
                int vBase = i * vPerSeat;
                for (int v = 0; v < vPerSeat; v++)
                {
                    verts[vBase + v] = m.MultiplyPoint3x4(srcVerts[v]);
                    norms[vBase + v] = m.MultiplyVector(srcNorms[v]).normalized;
                    uvs[vBase + v] = srcUvs[v];
                }
                for (int s = 0; s < subCount; s++)
                {
                    int[] st = srcTris[s];
                    int[] dt = dstTris[s];
                    int tBase = i * st.Length;
                    for (int t = 0; t < st.Length; t++)
                    {
                        dt[tBase + t] = st[t] + vBase;
                    }
                }
            }

            var combined = new Mesh();
            combined.name = name + "_Mesh";
            combined.indexFormat = IndexFormat.UInt32;
            combined.subMeshCount = subCount;
            combined.vertices = verts;
            combined.normals = norms;
            combined.uv = uvs;
            for (int s = 0; s < subCount; s++)
            {
                combined.SetTriangles(dstTris[s], s);
            }
            combined.RecalculateBounds();

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = combined;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = materials;
            mr.shadowCastingMode = ShadowCastingMode.On;
            mr.receiveShadows = true;
        }

        private static Mesh CreateErgonomicStadiumSeatMesh()
        {
            var verts = new System.Collections.Generic.List<Vector3>(256);
            var norms = new System.Collections.Generic.List<Vector3>(256);
            var uvs = new System.Collections.Generic.List<Vector2>(256);
            var sub0 = new System.Collections.Generic.List<int>(192); // Frame, stanchions, rear shell, armrests
            var sub1 = new System.Collections.Generic.List<int>(256); // Contoured upholstered cushion & backrest
            var sub2 = new System.Collections.Generic.List<int>(96);  // Brushed-metal headrest rim & armrest caps

            // Helper: add an outward-oriented flat-faceted box into a submesh
            void AddBox(System.Collections.Generic.List<int> tris, Vector3 center, Vector3 size, Quaternion rot)
            {
                Vector3 h = size * 0.5f;
                Vector3[] lp =
                {
                    new Vector3(-h.x, -h.y, -h.z), // 0
                    new Vector3( h.x, -h.y, -h.z), // 1
                    new Vector3( h.x,  h.y, -h.z), // 2
                    new Vector3(-h.x,  h.y, -h.z), // 3
                    new Vector3(-h.x, -h.y,  h.z), // 4
                    new Vector3( h.x, -h.y,  h.z), // 5
                    new Vector3( h.x,  h.y,  h.z), // 6
                    new Vector3(-h.x,  h.y,  h.z), // 7
                };
                Vector3[] wp = new Vector3[8];
                for (int i = 0; i < 8; i++) wp[i] = center + rot * lp[i];

                int[][] faces =
                {
                    new[] { 1, 2, 6, 5 }, // +X
                    new[] { 4, 7, 3, 0 }, // -X
                    new[] { 3, 7, 6, 2 }, // +Y
                    new[] { 0, 1, 5, 4 }, // -Y
                    new[] { 5, 6, 7, 4 }, // +Z
                    new[] { 0, 3, 2, 1 }, // -Z
                };
                Vector3[] fNorms =
                {
                    Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back
                };

                for (int f = 0; f < 6; f++)
                {
                    Vector3 p0 = wp[faces[f][0]];
                    Vector3 p1 = wp[faces[f][1]];
                    Vector3 p2 = wp[faces[f][2]];
                    Vector3 p3 = wp[faces[f][3]];
                    Vector3 wn = (rot * fNorms[f]).normalized;

                    // Mathematically guarantee outward winding in Unity's left-handed coordinate system
                    if (Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), wn) < 0f)
                    {
                        Vector3 tmp = p1; p1 = p3; p3 = tmp;
                    }

                    int b = verts.Count;
                    verts.Add(p0); verts.Add(p1); verts.Add(p2); verts.Add(p3);
                    norms.Add(wn); norms.Add(wn); norms.Add(wn); norms.Add(wn);
                    uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(0f, 1f));
                    uvs.Add(new Vector2(1f, 1f)); uvs.Add(new Vector2(1f, 0f));
                    tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
                    tris.Add(b); tris.Add(b + 2); tris.Add(b + 3);
                }
            }

            // Local frame: seat rests at y=0, FACES +X (toward arena court center)
            Quaternion backTilt = Quaternion.Euler(0f, 0f, 13f);     // Recline top toward -X
            Quaternion lipTilt = Quaternion.Euler(0f, 0f, -26f);     // Waterfall front edge drops down toward +X
            Quaternion armTilt = Quaternion.Euler(0f, 0f, -5f);      // Slight forward slope on armrests
            Quaternion bolsterL = backTilt * Quaternion.Euler(0f, -22f, 0f);
            Quaternion bolsterR = backTilt * Quaternion.Euler(0f, 22f, 0f);

            // --- Submesh 0: Anodized steel frame, twin stanchions, rear shell & slim armrests ---
            // Foot plates resting cleanly on riser top (y = 0)
            AddBox(sub0, new Vector3(-0.02f, 0.012f, -0.16f), new Vector3(0.18f, 0.024f, 0.08f), Quaternion.identity);
            AddBox(sub0, new Vector3(-0.02f, 0.012f,  0.16f), new Vector3(0.18f, 0.024f, 0.08f), Quaternion.identity);
            // Twin mounting stanchions
            AddBox(sub0, new Vector3(-0.03f, 0.082f, -0.16f), new Vector3(0.065f, 0.135f, 0.045f), Quaternion.identity);
            AddBox(sub0, new Vector3(-0.03f, 0.082f,  0.16f), new Vector3(0.065f, 0.135f, 0.045f), Quaternion.identity);
            // Under-seat cantilevered cross beam
            AddBox(sub0, new Vector3(0.01f, 0.132f, 0f), new Vector3(0.28f, 0.032f, 0.40f), Quaternion.identity);
            // Tapered rear composite hard-shell backing + ergonomic center spine rib & lumbar split groove
            AddBox(sub0, new Vector3(-0.195f, 0.32f, 0f), new Vector3(0.048f, 0.31f, 0.44f), backTilt);
            AddBox(sub0, new Vector3(-0.236f, 0.485f, 0f), new Vector3(0.042f, 0.14f, 0.36f), backTilt);
            AddBox(sub0, new Vector3(-0.228f, 0.34f, 0f), new Vector3(0.032f, 0.30f, 0.072f), backTilt);
            AddBox(sub0, new Vector3(-0.168f, 0.258f, 0f), new Vector3(0.050f, 0.026f, 0.39f), backTilt);
            // Slim cantilevered armrests + rear supports
            AddBox(sub0, new Vector3(-0.09f, 0.215f, -0.228f), new Vector3(0.045f, 0.145f, 0.036f), Quaternion.identity);
            AddBox(sub0, new Vector3(-0.09f, 0.215f,  0.228f), new Vector3(0.045f, 0.145f, 0.036f), Quaternion.identity);
            AddBox(sub0, new Vector3(0.04f, 0.285f, -0.228f), new Vector3(0.29f, 0.032f, 0.046f), armTilt);
            AddBox(sub0, new Vector3(0.04f, 0.285f,  0.228f), new Vector3(0.29f, 0.032f, 0.046f), armTilt);

            // --- Submesh 1: Contoured upholstered seat cushion, waterfall lip & wrap-around backrest ---
            // Main seat pan cushion
            AddBox(sub1, new Vector3(0.02f, 0.178f, 0f), new Vector3(0.35f, 0.068f, 0.42f), Quaternion.identity);
            // Rounded-look angled waterfall front lip
            AddBox(sub1, new Vector3(0.205f, 0.160f, 0f), new Vector3(0.095f, 0.056f, 0.40f), lipTilt);
            // Subtle raised left/right thigh bolsters
            AddBox(sub1, new Vector3(0.03f, 0.212f, -0.185f), new Vector3(0.31f, 0.034f, 0.062f), Quaternion.identity);
            AddBox(sub1, new Vector3(0.03f, 0.212f,  0.185f), new Vector3(0.31f, 0.034f, 0.062f), Quaternion.identity);
            // Inner reclined backrest cushion
            AddBox(sub1, new Vector3(-0.148f, 0.325f, 0f), new Vector3(0.068f, 0.285f, 0.36f), backTilt);
            // Wrap-around ergonomic side bolsters (angled slightly inward)
            AddBox(sub1, new Vector3(-0.125f, 0.320f, -0.185f), new Vector3(0.088f, 0.265f, 0.068f), bolsterL);
            AddBox(sub1, new Vector3(-0.125f, 0.320f,  0.185f), new Vector3(0.088f, 0.265f, 0.068f), bolsterR);
            // Sleek tapered upper headrest cushion
            AddBox(sub1, new Vector3(-0.190f, 0.488f, 0f), new Vector3(0.068f, 0.125f, 0.29f), backTilt);

            // --- Submesh 2: Satin brushed-metal headrest rim, shoulder-wing inserts, seat-number plate & armrest caps ---
            AddBox(sub2, new Vector3(-0.220f, 0.558f, 0f), new Vector3(0.046f, 0.024f, 0.29f), backTilt);
            AddBox(sub2, new Vector3(-0.172f, 0.422f, -0.142f), new Vector3(0.032f, 0.056f, 0.048f), backTilt);
            AddBox(sub2, new Vector3(-0.172f, 0.422f,  0.142f), new Vector3(0.032f, 0.056f, 0.048f), backTilt);
            AddBox(sub2, new Vector3(0.242f, 0.148f, 0f), new Vector3(0.020f, 0.026f, 0.095f), lipTilt);
            AddBox(sub2, new Vector3(0.182f, 0.273f, -0.228f), new Vector3(0.034f, 0.036f, 0.050f), armTilt);
            AddBox(sub2, new Vector3(0.182f, 0.273f,  0.228f), new Vector3(0.034f, 0.036f, 0.050f), armTilt);

            var mesh = new Mesh();
            mesh.name = "ErgonomicStadiumSeatMesh";
            mesh.subMeshCount = 3;
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(sub0, 0);
            mesh.SetTriangles(sub1, 1);
            mesh.SetTriangles(sub2, 2);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void CreateLineStrip(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void CreateLocalBox(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat, Quaternion? localRot = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot.HasValue ? localRot.Value : Quaternion.identity;
            go.transform.localScale = scale;
            DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void CreateBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, Quaternion rot)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;
            go.transform.localScale = scale;
            DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void CreateCylinder(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static Texture2D CreateSubtleGrainTexture(int size, float variation, int seed, bool directionalStreaks)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };
            var rng = new System.Random(seed);
            for (int y = 0; y < size; y++)
            {
                float rowBias = directionalStreaks ? (float)(rng.NextDouble() * 2.0 - 1.0) * variation * 0.65f : 0f;
                for (int x = 0; x < size; x++)
                {
                    float n = (float)(rng.NextDouble() * 2.0 - 1.0) * variation + rowBias;
                    float wave = directionalStreaks ? Mathf.Sin(y * 0.35f + seed) * variation * 0.25f : 0f;
                    float v = Mathf.Clamp01(0.95f + n + wave);
                    tex.SetPixel(x, y, new Color(v, v, v, 1f));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Material CreateLitColorMat(
            Material litRef, Shader fallbackLit, Color color,
            float smoothness = 0.22f, Texture2D grainTex = null, float tileScale = 2f, float metallic = 0f)
        {
            var mat = litRef != null ? new Material(litRef) : new Material(fallbackLit);
            if (grainTex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", grainTex);
                mat.mainTexture = grainTex;
                mat.mainTextureScale = new Vector2(tileScale, tileScale);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            mat.color = color;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            return mat;
        }

        private static Material CreateHdrUnlitMat(Material unlitRef, Shader fallbackUnlit, Color hdrColor)
        {
            var mat = unlitRef != null ? new Material(unlitRef) : new Material(fallbackUnlit);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", hdrColor);
            mat.color = hdrColor;
            return mat;
        }
    }
}
