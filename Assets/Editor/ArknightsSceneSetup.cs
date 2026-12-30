using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ArknightsAutoChess.Editor
{
    public static class ArknightsSceneSetup
    {
        private const string ScenePath = "Assets/Scenes/ArknightsBattleDemo.unity";

        [MenuItem("Arknights Demo/Build & Open 16x10 Spine Battle Scene")]
        public static string BuildAndOpenDemoScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            ArknightsArenaBuilder.BuildArenaInScene();

            var ctrlObj = new GameObject("BattleDemoController");
            ctrlObj.AddComponent<VfxManager>();
            ctrlObj.AddComponent<StrongholdHudBuilder>();
            ctrlObj.AddComponent<BattleDemoController>();

            System.IO.Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);

            var scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();

            Debug.Log($"[ArknightsSceneSetup] Built & opened {ScenePath}");
            return ScenePath;
        }

        public static void PrepareStandaloneBuildAssets()
        {
            const string matDir = "Assets/Resources/Materials";
            System.IO.Directory.CreateDirectory(matDir);

            Shader spineShader = Shader.Find("Custom/ArknightsSpineURP");
            Shader fireballShader = Shader.Find("Custom/ArknightsFireballURP");
            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit");

            SaveMaterialAsset($"{matDir}/ArknightsSpineRef.mat", spineShader, false);
            SaveMaterialAsset($"{matDir}/ArknightsFireballRef.mat", fireballShader, false);
            SaveMaterialAsset($"{matDir}/URPUnlitTransparentRef.mat", unlitShader, true);
            SaveMaterialAsset($"{matDir}/URPUnlitOpaqueRef.mat", unlitShader, false);
            SaveMaterialAsset($"{matDir}/URPLitRef.mat", litShader, false);

            EnsureAlwaysIncludedShaders(spineShader, fireballShader, unlitShader, litShader);

            PlayerSettings.productName = "ArknightsAutoChessDemo";
            PlayerSettings.bundleVersion = "1.3.0";
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;

            BuildAndOpenDemoScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ArknightsSceneSetup] Prepared standalone build assets & player settings.");
        }

        private static void SaveMaterialAsset(string path, Shader shader, bool transparent)
        {
            if (shader == null) return;
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            if (transparent)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.renderQueue = 3000;
            }
            EditorUtility.SetDirty(mat);
        }

        private static void EnsureAlwaysIncludedShaders(params Shader[] shaders)
        {
            var gsAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (gsAssets == null || gsAssets.Length == 0) return;
            var so = new SerializedObject(gsAssets[0]);
            var prop = so.FindProperty("m_AlwaysIncludedShaders");
            if (prop == null) return;

            foreach (var s in shaders)
            {
                if (s == null) continue;
                bool exists = false;
                for (int i = 0; i < prop.arraySize; i++)
                {
                    if (prop.GetArrayElementAtIndex(i).objectReferenceValue == s)
                    {
                        exists = true;
                        break;
                    }
                }
                if (!exists)
                {
                    int idx = prop.arraySize;
                    prop.InsertArrayElementAtIndex(idx);
                    prop.GetArrayElementAtIndex(idx).objectReferenceValue = s;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        [MenuItem("Arknights Demo/Build Windows x64 Release (v1.4.0)")]
        public static void BuildWindowsRelease()
        {
            PlayerSettings.bundleVersion = "1.4.0";
            PrepareStandaloneBuildAssets();
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Build_Win64"));
            if (Directory.Exists(outDir))
            {
                Directory.Delete(outDir, true);
            }
            Directory.CreateDirectory(outDir);

            string exePath = Path.Combine(outDir, "ArknightsAutoChess.exe");
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            Debug.Log($"[ArknightsSceneSetup] Build result={summary.result}, errors={summary.totalErrors}, warnings={summary.totalWarnings}, size={summary.totalSize} bytes, path={exePath}");
            if (summary.result != BuildResult.Succeeded)
            {
                throw new System.Exception($"Windows x64 build failed: {summary.result} (errors={summary.totalErrors})");
            }
        }
    }
}
