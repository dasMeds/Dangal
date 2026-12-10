using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Dangal.Core;
using Dangal.Grid;
using Dangal.Units;
using Dangal.Cards;
using Dangal.Weather;
using Dangal.Economy;
using Dangal.Gameplay;
using Dangal.CameraControl;
using Dangal.Audio;
using Dangal.UI;

namespace Dangal.Editor
{
    public static class DangalProjectSetup
    {
        [MenuItem("Dangal/1. Setup All Scenes & Assets")]
        public static void SetupAllScenesAndAssets()
        {
            ConfigureSpriteImportSettings();
            EnsureBalanceConfigAsset();
            var scenePaths = new List<string>
            {
                CreateBootScene(),
                CreateMainMenuScene(),
                CreateCommanderSelectionScene(),
                CreateBattlefieldScene(),
                CreateResultsScene(),
                CreateTutorialScene()
            };

            var buildScenes = new List<EditorBuildSettingsScene>();
            foreach (var p in scenePaths)
                buildScenes.Add(new EditorBuildSettingsScene(p, true));

            EditorBuildSettings.scenes = buildScenes.ToArray();
            PlayerSettings.productName = "DANGAL: Por Fuego y Diskarte";
            PlayerSettings.companyName = "LIKHA STUDIO";
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene("Assets/Scenes/Boot/Boot.unity");
            Debug.Log("DANGAL: All 6 scenes and Build Settings configured.");
        }

        [MenuItem("Dangal/2. Build Windows EXE")]
        public static void BuildWindowsExe()
        {
            SetupAllScenesAndAssets();

            string buildDir = Path.Combine(Directory.GetCurrentDirectory(), "Builds", "Windows");
            Directory.CreateDirectory(buildDir);
            string exePath = Path.Combine(buildDir, "Dangal.exe");

            var scenes = new List<string>();
            foreach (var s in EditorBuildSettings.scenes)
            {
                if (s.enabled) scenes.Add(s.path);
            }

            var options = new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"DANGAL: Windows build succeeded -> {exePath} ({report.summary.totalSize / (1024 * 1024)} MB)");
            }
            else
            {
                Debug.LogError($"DANGAL: Windows build failed with {report.summary.totalErrors} errors.");
            }
        }

        [MenuItem("Dangal/3. Build Android APK")]
        public static void BuildAndroidApk()
        {
            SetupAllScenesAndAssets();

            string buildDir = Path.Combine(Directory.GetCurrentDirectory(), "Builds", "Android");
            Directory.CreateDirectory(buildDir);
            string apkPath = Path.Combine(buildDir, "Dangal.apk");

            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.likhastudio.dangal");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            EditorUserBuildSettings.buildAppBundle = false;

            var scenes = new List<string>();
            foreach (var s in EditorBuildSettings.scenes)
            {
                if (s.enabled) scenes.Add(s.path);
            }

            var options = new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = apkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"DANGAL: Android APK build succeeded -> {apkPath} ({report.summary.totalSize / (1024 * 1024)} MB)");
            }
            else
            {
                Debug.LogError($"DANGAL: Android APK build failed with {report.summary.totalErrors} errors.");
            }
        }

        private static void ConfigureSpriteImportSettings()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/Art" });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer != null && importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.mipmapEnabled = false;
                    importer.SaveAndReimport();
                }
            }
        }

        private static void EnsureBalanceConfigAsset()
        {
            Directory.CreateDirectory("Assets/Resources/Config");
            string path = "Assets/Resources/Config/GameBalanceConfig.asset";
            if (AssetDatabase.LoadAssetAtPath<GameBalanceConfig>(path) == null)
            {
                var cfg = ScriptableObject.CreateInstance<GameBalanceConfig>();
                AssetDatabase.CreateAsset(cfg, path);
            }

            Directory.CreateDirectory("Assets/Resources/Materials");
            string litPath = "Assets/Resources/Materials/URP_Lit.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(litPath) == null)
            {
                var litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                AssetDatabase.CreateAsset(new Material(litShader), litPath);
            }
            string unlitPath = "Assets/Resources/Materials/URP_Unlit.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(unlitPath) == null)
            {
                var unlitShader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
                AssetDatabase.CreateAsset(new Material(unlitShader), unlitPath);
            }
        }

        private static void EnsureUICamera(string name = "Main Camera")
        {
            var camGo = new GameObject(name);
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<UnityEngine.Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.07f, 0.06f, 1f);
            camGo.AddComponent<AudioListener>();
        }

        private static string CreateBootScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EnsureUICamera();
            var go = new GameObject("BootController");
            go.AddComponent<BootSceneController>();
            var audioGo = new GameObject("AudioManager");
            audioGo.AddComponent<AudioManager>();
            string path = "Assets/Scenes/Boot/Boot.unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        private static string CreateMainMenuScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var cam = UnityEngine.Camera.main;
            if (cam != null)
            {
                cam.orthographic = true;
                cam.orthographicSize = 5.4f;
                cam.backgroundColor = new Color(0.18f, 0.14f, 0.12f, 1f);
            }

            var light = Object.FindFirstObjectByType<Light>();
            if (light != null)
            {
                light.color = new Color(1.0f, 0.78f, 0.52f);
                light.intensity = 1.4f;
                light.transform.rotation = Quaternion.Euler(35f, -35f, 0f);
            }

            var go = new GameObject("MainMenuController");
            go.AddComponent<MainMenuController>();
            string path = "Assets/Scenes/MainMenu/MainMenu.unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        private static string CreateCommanderSelectionScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EnsureUICamera();
            var go = new GameObject("CommanderSelectionController");
            go.AddComponent<CommanderSelectionController>();
            string path = "Assets/Scenes/CommanderSelection/CommanderSelection.unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        private static string CreateBattlefieldScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var sun = Object.FindFirstObjectByType<Light>();
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
                sun.intensity = 1.35f;
                sun.shadows = LightShadows.Soft;
            }

            // Setup Orthographic Isometric Camera Rig
            var oldCam = UnityEngine.Camera.main;
            GameObject camGo = oldCam != null ? oldCam.gameObject : new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var rigGo = new GameObject("CameraRig");
            camGo.transform.SetParent(rigGo.transform, false);
            var camCtrl = rigGo.AddComponent<IsometricCameraController>();
            camCtrl.TargetCamera = camGo.GetComponent<UnityEngine.Camera>() ?? camGo.AddComponent<UnityEngine.Camera>();

            // Core Managers
            var gridGo = new GameObject("GridManager");
            var grid = gridGo.AddComponent<GridManager>();

            var unitGo = new GameObject("UnitManager");
            var units = unitGo.AddComponent<UnitManager>();

            var cardGo = new GameObject("CardManager");
            var cards = cardGo.AddComponent<CardManager>();

            var weatherGo = new GameObject("WeatherManager");
            var weather = weatherGo.AddComponent<WeatherManager>();

            var econGo = new GameObject("EconomyManager");
            var econ = econGo.AddComponent<EconomyManager>();

            var matchGo = new GameObject("MatchController");
            var match = matchGo.AddComponent<MatchController>();
            match.Grid = grid;
            match.Units = units;
            match.Cards = cards;
            match.Weather = weather;
            match.Economy = econ;
            match.CameraCtrl = camCtrl;

            var uiGo = new GameObject("BattlefieldUIController");
            var ui = uiGo.AddComponent<BattlefieldUIController>();
            ui.Match = match;

            string path = "Assets/Scenes/Battlefield/Battlefield.unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        private static string CreateResultsScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EnsureUICamera();
            var go = new GameObject("ResultsController");
            go.AddComponent<ResultsSceneController>();
            string path = "Assets/Scenes/Results/Results.unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        private static string CreateTutorialScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EnsureUICamera();
            var go = new GameObject("TutorialController");
            go.AddComponent<TutorialSceneController>();
            string path = "Assets/Scenes/Tutorial/Tutorial.unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }
    }
}
