using System.IO;
using CockpitRacer.Core;
using CockpitRacer.Data;
using CockpitRacer.UI;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace CockpitRacer.Editor
{
    /// <summary>
    /// Editor automation utility: generates all ScriptableObject Car & Environment assets,
    /// constructs and saves the playable Main.unity scene, wires EditorBuildSettings & PlayerSettings,
    /// and optionally builds a standalone Linux executable.
    /// </summary>
    public static class CockpitRacerProjectBuilder
    {
        private const string SoFolder = "Assets/_Project/ScriptableObjects";
        private const string ResMatFolder = "Assets/_Project/Resources/BaseMaterials";
        private const string ScenePath = "Assets/_Project/Scenes/Main.unity";

        [MenuItem("CockpitRacer/Rebuild Assets & Main Scene")]
        public static void BuildProjectAssetsAndScene()
        {
            EnsureFolders();
            EnsureBaseResourceMaterials();

            // 1. Create CarConfig ScriptableObjects
            var cars = new CarConfig[3];
            string[] carFiles = { "Car_01_UrbanSTurbo.asset", "Car_02_ApexRS200.asset", "Car_03_PhantomGTR.asset" };
            for (int i = 0; i < 3; i++)
            {
                string path = $"{SoFolder}/{carFiles[i]}";
                CarConfig existing = AssetDatabase.LoadAssetAtPath<CarConfig>(path);
                if (existing == null)
                {
                    existing = CarConfig.CreateRuntimePreset(i);
                    AssetDatabase.CreateAsset(existing, path);
                }
                cars[i] = existing;
            }

            // 2. Create EnvironmentConfig ScriptableObjects
            var envs = new EnvironmentConfig[3];
            string[] envFiles = { "Env_01_BridgeDay.asset", "Env_02_BridgeSunset.asset", "Env_03_BridgeNight.asset" };
            for (int i = 0; i < 3; i++)
            {
                string path = $"{SoFolder}/{envFiles[i]}";
                EnvironmentConfig existing = AssetDatabase.LoadAssetAtPath<EnvironmentConfig>(path);
                if (existing == null)
                {
                    existing = EnvironmentConfig.CreateRuntimePreset(i);
                    AssetDatabase.CreateAsset(existing, path);
                }
                envs[i] = existing;
            }

            AssetDatabase.SaveAssets();

            // 3. Create clean Main.unity scene with wired GameManager, Camera, Light, EventSystem & UI
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = envs[0].skyColor;
            cam.nearClipPlane = 0.04f;
            cam.farClipPlane = 380f;
            camGo.AddComponent<AudioListener>();

            var sunGo = new GameObject("Directional Light");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = envs[0].sunColor;
            sun.intensity = envs[0].sunIntensity;
            sunGo.transform.rotation = Quaternion.Euler(envs[0].sunEuler);

            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            var gmGo = new GameObject("GameManager");
            var gm = gmGo.AddComponent<GameManager>();
            var so = new SerializedObject(gm);
            SetArrayProp(so, "carCatalog", cars);
            SetArrayProp(so, "envCatalog", envs);
            so.ApplyModifiedPropertiesWithoutUndo();

            var uiGo = new GameObject("GameUI");
            uiGo.AddComponent<GameUIController>();

            EditorSceneManager.SaveScene(scene, ScenePath);

            // 4. Configure Build Settings & Player Settings
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };

            PlayerSettings.companyName = "CockpitStudio";
            PlayerSettings.productName = "Cockpit Traffic Racer";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[CockpitRacerProjectBuilder] Successfully generated ScriptableObjects, Main.unity, and BuildSettings!");
        }

        [MenuItem("CockpitRacer/Build Linux Standalone Player")]
        public static void BuildLinuxPlayer()
        {
            BuildProjectAssetsAndScene();

            string buildDir = "Builds/Linux";
            if (!Directory.Exists(buildDir)) Directory.CreateDirectory(buildDir);
            string exePath = Path.Combine(buildDir, "CockpitRacer.x86_64");

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = exePath,
                target = BuildTarget.StandaloneLinux64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[CockpitRacerProjectBuilder] Linux build SUCCEEDED: {exePath} ({report.summary.totalSize} bytes)");
            }
            else
            {
                Debug.LogError($"[CockpitRacerProjectBuilder] Linux build FAILED: {report.summary.result}");
                EditorApplication.Exit(1);
            }
        }

        private static void SetArrayProp(SerializedObject so, string propName, Object[] items)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop == null) return;
            prop.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
                prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Project"))
                AssetDatabase.CreateFolder("Assets", "_Project");
            if (!AssetDatabase.IsValidFolder(SoFolder))
                AssetDatabase.CreateFolder("Assets/_Project", "ScriptableObjects");
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Scenes"))
                AssetDatabase.CreateFolder("Assets/_Project", "Scenes");
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Resources"))
                AssetDatabase.CreateFolder("Assets/_Project", "Resources");
            if (!AssetDatabase.IsValidFolder(ResMatFolder))
                AssetDatabase.CreateFolder("Assets/_Project/Resources", "BaseMaterials");
        }

        private static void EnsureBaseResourceMaterials()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Texture");
            Shader transp = Shader.Find("Sprites/Default") ?? unlit;

            CreateOrUpdateMat($"{ResMatFolder}/BaseLit.mat", lit);
            CreateOrUpdateMat($"{ResMatFolder}/BaseUnlit.mat", unlit);
            CreateOrUpdateMat($"{ResMatFolder}/BaseTransparent.mat", transp);
        }

        private static void CreateOrUpdateMat(string assetPath, Shader shader)
        {
            if (shader == null) return;
            Material m = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (m == null)
            {
                m = new Material(shader);
                m.enableInstancing = true;
                AssetDatabase.CreateAsset(m, assetPath);
            }
            else
            {
                m.shader = shader;
                m.enableInstancing = true;
                EditorUtility.SetDirty(m);
            }
        }
    }
}
