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

            PlayerSettings.bundleVersion = "0.5.1-wip";
            string buildDir = Path.Combine(Directory.GetCurrentDirectory(), "Builds", "Dangal_v0.5.1_W.I.P");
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

            string waterPath = "Assets/Resources/Materials/Dangal_OrthoWater.mat";
            var orthoWaterShader = Shader.Find("Dangal/OrthoWater");
            if (orthoWaterShader != null && AssetDatabase.LoadAssetAtPath<Material>(waterPath) == null)
            {
                AssetDatabase.CreateAsset(new Material(orthoWaterShader), waterPath);
            }

            PopulateEnvironmentCatalog();
        }

        private static void PopulateEnvironmentCatalog()
        {
            // Upgrade any Built-in Standard materials inside imported packs to URP Lit so nothing renders pink
            var urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit != null)
            {
                string[] searchFolders = { "Assets/SimpleNaturePack", "Assets/PolyOne", "Assets/OccaSoftware", "Assets/EmaceArt" };
                foreach (var folder in searchFolders)
                {
                    if (!Directory.Exists(folder)) continue;
                    foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { folder }))
                    {
                        var mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                        if (mat != null && mat.shader != null &&
                            (mat.shader.name == "Standard" || mat.shader.name.StartsWith("Legacy Shaders/")))
                        {
                            Texture mainTex = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
                            Color col = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white;
                            mat.shader = urpLit;
                            if (mainTex != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", mainTex);
                            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
                            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.15f);
                            EditorUtility.SetDirty(mat);
                        }
                    }
                }
            }

            string catPath = "Assets/Resources/EnvironmentAssetCatalog.asset";
            var cat = AssetDatabase.LoadAssetAtPath<EnvironmentAssetCatalog>(catPath);
            if (cat == null)
            {
                cat = ScriptableObject.CreateInstance<EnvironmentAssetCatalog>();
                AssetDatabase.CreateAsset(cat, catPath);
            }

            cat.ShoreLineOceanMat = null;
            cat.ShoreLineRiverMat = null;
            cat.SimpleWaterMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/UnrealtechnologDev AS Publisher/Simple Water Shader Package/WaterShader/Water.mat");

            cat.Trees.Clear();
            AddPrefab(cat.Trees, "Assets/SimpleNaturePack/Prefabs/Tree_01.prefab");
            AddPrefab(cat.Trees, "Assets/SimpleNaturePack/Prefabs/Tree_02.prefab");
            AddPrefab(cat.Trees, "Assets/SimpleNaturePack/Prefabs/Tree_03.prefab");
            AddPrefab(cat.Trees, "Assets/SimpleNaturePack/Prefabs/Tree_04.prefab");
            AddPrefab(cat.Trees, "Assets/SimpleNaturePack/Prefabs/Tree_05.prefab");

            cat.Bushes.Clear();
            AddPrefab(cat.Bushes, "Assets/SimpleNaturePack/Prefabs/Bush_01.prefab");
            AddPrefab(cat.Bushes, "Assets/SimpleNaturePack/Prefabs/Bush_02.prefab");
            AddPrefab(cat.Bushes, "Assets/SimpleNaturePack/Prefabs/Bush_03.prefab");

            cat.Grasses.Clear();
            AddPrefab(cat.Grasses, "Assets/SimpleNaturePack/Prefabs/Grass_01.prefab");
            AddPrefab(cat.Grasses, "Assets/SimpleNaturePack/Prefabs/Grass_02.prefab");

            cat.Flowers.Clear();
            AddPrefab(cat.Flowers, "Assets/SimpleNaturePack/Prefabs/Flowers_01.prefab");
            AddPrefab(cat.Flowers, "Assets/SimpleNaturePack/Prefabs/Flowers_02.prefab");

            cat.Rocks.Clear();
            AddPrefab(cat.Rocks, "Assets/PolyOne/Rocks Stylized/Prefabs/SM_Rocks_01.prefab");
            AddPrefab(cat.Rocks, "Assets/PolyOne/Rocks Stylized/Prefabs/SM_Rocks_02.prefab");
            AddPrefab(cat.Rocks, "Assets/PolyOne/Rocks Stylized/Prefabs/SM_Rocks_03.prefab");
            AddPrefab(cat.Rocks, "Assets/PolyOne/Rocks Stylized/Prefabs/SM_Rocks_04.prefab");
            AddPrefab(cat.Rocks, "Assets/PolyOne/Rocks Stylized/Prefabs/SM_Rocks_05.prefab");
            AddPrefab(cat.Rocks, "Assets/SimpleNaturePack/Prefabs/Rock_01.prefab");
            AddPrefab(cat.Rocks, "Assets/SimpleNaturePack/Prefabs/Rock_02.prefab");

            // Revert OccaSoftware houses/props (which render white under URP Lit) so Filipino-Spanish
            // Bahay Kubo, Bahay na Bato & Paraw boats render in full color; keep EmaceArt fences & cobble walls.
            cat.Houses.Clear();

            cat.Fences.Clear();
            AddPrefab(cat.Fences, "Assets/EmaceArt/Fences 2026/Prefabs/Fence/Beam/PRE/EA03_Fence_Beam_01a_PRE.prefab");
            AddPrefab(cat.Fences, "Assets/EmaceArt/Fences 2026/Prefabs/Fence/Beam/PRE/EA03_Fence_Beam_01b_PRE.prefab");
            AddPrefab(cat.Fences, "Assets/EmaceArt/Fences 2026/Prefabs/Fence/Beam/PRE/EA03_Fence_Beam_01c_PRE.prefab");
            AddPrefab(cat.Fences, "Assets/EmaceArt/Fences 2026/Prefabs/Fence/Cobble/PRE/EA03_Fence_Cobble_01a_PRE.prefab");
            AddPrefab(cat.Fences, "Assets/EmaceArt/Fences 2026/Prefabs/Fence/Cobble/PRE/EA03_Fence_Cobble_01b_PRE.prefab");
            AddPrefab(cat.Fences, "Assets/EmaceArt/Fences 2026/Prefabs/Fence/Cobble/PRE/EA03_Fence_Cobble_01c_PRE.prefab");

            cat.BridgePrefab = null;
            cat.BoatPrefab = null;
            cat.LanternPrefab = null;
            cat.CratePrefab = null;

            cat.BirdPrefabs.Clear();
            AddPrefab(cat.BirdPrefabs, "Assets/Zacxophone/Birds/URP/Prefabs/01BirdPrefab.prefab");
            AddPrefab(cat.BirdPrefabs, "Assets/Zacxophone/Birds/URP/Prefabs/03BirdsPrefab.prefab");
            AddPrefab(cat.BirdPrefabs, "Assets/Zacxophone/Birds/URP/Prefabs/05BirdsPrefab.prefab");
            AddPrefab(cat.BirdPrefabs, "Assets/Zacxophone/Birds/URP/Prefabs/10BirdsPrefab.prefab");
            AddPrefab(cat.BirdPrefabs, "Assets/Zacxophone/Birds/URP/Prefabs/15BirdsPrefab.prefab");
            cat.CloudTextures.Clear();
            var c1 = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Farland Skies/Low Poly/Textures/Clouds/Clouds_LP_01.png");
            var c2 = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Farland Skies/Low Poly/Textures/Clouds/Clouds_LP_02.png");
            var c3 = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Farland Skies/Low Poly/Textures/Clouds/Clouds_LP_03.png");
            if (c1 != null) cat.CloudTextures.Add(c1);
            if (c2 != null) cat.CloudTextures.Add(c2);
            if (c3 != null) cat.CloudTextures.Add(c3);

            cat.LowPolySkyboxMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Farland Skies/Low Poly/Skyboxes/LowPolySkybox.mat");
            cat.RainSpriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Rain Particles/Materials/Rain Sprite.mat");
            cat.RainGroundHitMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Rain Particles/Materials/Rain Ground Hit.mat");

            EditorUtility.SetDirty(cat);
        }

        private static void AddPrefab(List<GameObject> list, string path)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go != null) list.Add(go);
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
