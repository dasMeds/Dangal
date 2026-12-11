using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Dangal.Core;

namespace Dangal.Weather
{
    /// <summary>
    /// Controls URP Volume post-processing (ColorAdjustments exposure/tint, Bloom),
    /// Directional Light mood, and drifting low-poly clouds across all 5 weather states.
    /// </summary>
    public class WeatherEnvironmentController : MonoBehaviour
    {
        private Volume _volume;
        private ColorAdjustments _colorAdj;
        private Bloom _bloom;
        private Light _sunLight;
        private Material _skyboxMat;
        private Material _cloudShadowMat;
        private float _skyCloudRot;
        private readonly List<(Transform tr, Vector3 basePos, float speed)> _clouds = new List<(Transform, Vector3, float)>();
        private readonly List<Material> _cloudMats = new List<Material>();
        private WeatherType _currentWeather = WeatherType.Maaliwalas;

        private void Awake()
        {
            SetupSkybox();
            SetupVolume();
            SetupLowPolyClouds();
            ApplyWeatherMood(_currentWeather);
            DisplaySettingsManager.OnSettingsApplied += OnDisplaySettingsApplied;
        }

        private void SetupSkybox()
        {
            var cat = EnvironmentAssetCatalog.Load();
            if (cat != null && cat.LowPolySkyboxMat != null)
            {
                _skyboxMat = new Material(cat.LowPolySkyboxMat);
            }
            else
            {
                var shader = Shader.Find("Skybox/Farland Skies/Low Poly");
                if (shader != null) _skyboxMat = new Material(shader);
            }

            if (_skyboxMat != null)
            {
                RenderSettings.skybox = _skyboxMat;
                if (UnityEngine.Camera.main != null)
                    UnityEngine.Camera.main.clearFlags = CameraClearFlags.Skybox;
            }
        }

        private void OnDestroy()
        {
            DisplaySettingsManager.OnSettingsApplied -= OnDisplaySettingsApplied;
        }

        private void OnDisplaySettingsApplied(DisplaySettingsData data)
        {
            ApplyWeatherMood(_currentWeather);
        }

        public void ApplyWeatherMood(WeatherType weather)
        {
            _currentWeather = weather;
            if (_sunLight == null)
            {
                var lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
                foreach (var l in lights)
                    if (l.type == LightType.Directional) { _sunLight = l; break; }
            }

            float userExposure = DisplaySettingsManager.Current.BrightnessExposure;
            bool highVfx = DisplaySettingsManager.Current.QualityPreset >= 1;

            switch (weather)
            {
                case WeatherType.Bagyo:
                    if (_sunLight != null) { _sunLight.color = new Color(0.56f, 0.64f, 0.78f); _sunLight.intensity = 0.72f; }
                    if (_colorAdj != null)
                    {
                        _colorAdj.postExposure.Override(userExposure - 0.18f);
                        _colorAdj.colorFilter.Override(new Color(0.84f, 0.89f, 0.98f));
                        _colorAdj.saturation.Override(-18f);
                    }
                    if (_bloom != null) _bloom.intensity.Override(highVfx ? 0.35f : 0.1f);
                    ApplySkyboxMood(
                        top: new Color(0.03f, 0.05f, 0.14f),
                        mid: new Color(0.08f, 0.12f, 0.24f),
                        bot: new Color(0.04f, 0.06f, 0.14f),
                        starsAlpha: 0.05f, moonAlpha: 0.15f, sunAlpha: 0f,
                        cloudTint: new Color(0.28f, 0.32f, 0.42f, 1f), exposure: 0.85f);
                    UpdateClouds(new Color(0.18f, 0.21f, 0.28f, 0.32f), true);
                    break;

                case WeatherType.MatindingInit:
                    if (_sunLight != null) { _sunLight.color = new Color(1.0f, 0.88f, 0.66f); _sunLight.intensity = 1.38f; }
                    if (_colorAdj != null)
                    {
                        _colorAdj.postExposure.Override(userExposure + 0.12f);
                        _colorAdj.colorFilter.Override(new Color(1.0f, 0.95f, 0.85f));
                        _colorAdj.saturation.Override(12f);
                    }
                    if (_bloom != null) _bloom.intensity.Override(highVfx ? 0.45f : 0.15f);
                    ApplySkyboxMood(
                        top: new Color(0.10f, 0.26f, 0.58f),
                        mid: new Color(0.42f, 0.62f, 0.86f),
                        bot: new Color(0.92f, 0.72f, 0.44f),
                        starsAlpha: 0f, moonAlpha: 0f, sunAlpha: 1f,
                        cloudTint: new Color(1.0f, 0.96f, 0.88f, 1f), exposure: 1.15f);
                    UpdateClouds(new Color(0.98f, 0.96f, 0.90f, 0.55f), false);
                    break;

                case WeatherType.MakapalNaHamog:
                    if (_sunLight != null) { _sunLight.color = new Color(0.82f, 0.86f, 0.88f); _sunLight.intensity = 0.85f; }
                    if (_colorAdj != null)
                    {
                        _colorAdj.postExposure.Override(userExposure - 0.05f);
                        _colorAdj.colorFilter.Override(new Color(0.90f, 0.93f, 0.95f));
                        _colorAdj.saturation.Override(-22f);
                    }
                    if (_bloom != null) _bloom.intensity.Override(highVfx ? 0.30f : 0.1f);
                    ApplySkyboxMood(
                        top: new Color(0.16f, 0.24f, 0.36f),
                        mid: new Color(0.46f, 0.54f, 0.62f),
                        bot: new Color(0.68f, 0.74f, 0.78f),
                        starsAlpha: 0.15f, moonAlpha: 0.35f, sunAlpha: 0f,
                        cloudTint: new Color(0.76f, 0.80f, 0.84f, 1f), exposure: 0.95f);
                    UpdateClouds(new Color(0.74f, 0.78f, 0.82f, 0.26f), true);
                    break;

                case WeatherType.Habagat:
                    if (_sunLight != null) { _sunLight.color = new Color(0.68f, 0.76f, 0.84f); _sunLight.intensity = 0.88f; }
                    if (_colorAdj != null)
                    {
                        _colorAdj.postExposure.Override(userExposure - 0.10f);
                        _colorAdj.colorFilter.Override(new Color(0.88f, 0.92f, 0.97f));
                        _colorAdj.saturation.Override(-10f);
                    }
                    if (_bloom != null) _bloom.intensity.Override(highVfx ? 0.30f : 0.1f);
                    ApplySkyboxMood(
                        top: new Color(0.05f, 0.11f, 0.26f),
                        mid: new Color(0.14f, 0.24f, 0.42f),
                        bot: new Color(0.24f, 0.34f, 0.48f),
                        starsAlpha: 0.10f, moonAlpha: 0.30f, sunAlpha: 0f,
                        cloudTint: new Color(0.52f, 0.58f, 0.68f, 1f), exposure: 0.92f);
                    UpdateClouds(new Color(0.36f, 0.42f, 0.52f, 0.28f), true);
                    break;

                default: // Maaliwalas - Farland Skies Low Poly deep starry night/twilight look
                    if (_sunLight != null) { _sunLight.color = new Color(1.0f, 0.96f, 0.88f); _sunLight.intensity = 1.15f; }
                    if (_colorAdj != null)
                    {
                        _colorAdj.postExposure.Override(userExposure);
                        _colorAdj.colorFilter.Override(Color.white);
                        _colorAdj.saturation.Override(4f);
                    }
                    if (_bloom != null) _bloom.intensity.Override(highVfx ? 0.22f : 0.05f);
                    ApplySkyboxMood(
                        top: new Color(0.02f, 0.08f, 0.28f),
                        mid: new Color(0.05f, 0.20f, 0.50f),
                        bot: new Color(0.04f, 0.14f, 0.36f),
                        starsAlpha: 1.0f, moonAlpha: 1.0f, sunAlpha: 0f,
                        cloudTint: new Color(0.82f, 0.88f, 1.0f, 1f), exposure: 1.05f);
                    UpdateClouds(new Color(0.94f, 0.96f, 1.00f, 0.24f), true);
                    break;
            }
        }

        private void SetupVolume()
        {
            _volume = gameObject.GetComponent<Volume>() ?? gameObject.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = 10f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _colorAdj = profile.Add<ColorAdjustments>(true);
            _bloom = profile.Add<Bloom>(true);
            _bloom.threshold.Override(0.95f);
            _volume.sharedProfile = profile;
        }

        private void SetupLowPolyClouds()
        {
            _cloudMats.Clear();
            var baseMat = DangalMaterials.CreateLitInstance(new Color(0.94f, 0.96f, 1.0f, 0.78f));
            baseMat.SetFloat("_Smoothness", 0.05f);
            baseMat.SetFloat("_Surface", 1f);
            baseMat.SetFloat("_Blend", 0f);
            baseMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            baseMat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            baseMat.SetInt("_ZWrite", 0);
            baseMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            baseMat.renderQueue = 3000;
            _cloudMats.Add(baseMat);

            var shadowShader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
            _cloudShadowMat = new Material(shadowShader);
            _cloudShadowMat.mainTexture = BuildSoftRadialTexture(64);
            _cloudShadowMat.color = new Color(0.02f, 0.04f, 0.07f, 0.24f);

            var root = new GameObject("LowPolyClouds");
            root.transform.SetParent(transform, false);

            Mesh puffMesh = BuildFlatLowPolyPuffMesh();
            var rng = new System.Random(1896);
            var placed = new List<Vector2>();

            for (int i = 0; i < 12; i++)
            {
                Vector3 basePos = Vector3.zero;
                for (int tries = 0; tries < 40; tries++)
                {
                    float cx = -30f + (float)rng.NextDouble() * 60f;
                    float cz = -24f + (float)rng.NextDouble() * 48f;
                    bool ok = true;
                    for (int j = 0; j < placed.Count; j++)
                    {
                        if (Vector2.Distance(new Vector2(cx, cz), placed[j]) < 9.0f) { ok = false; break; }
                    }
                    if (ok || tries == 39)
                    {
                        placed.Add(new Vector2(cx, cz));
                        basePos = new Vector3(cx, 7.6f + (float)rng.NextDouble() * 2.0f, cz);
                        break;
                    }
                }

                var cloud = new GameObject($"FarlandCloud3D_{i}");
                cloud.transform.SetParent(root.transform, false);
                cloud.transform.position = basePos;
                cloud.transform.rotation = Quaternion.Euler(0f, (float)rng.Next(0, 360), 0f);

                // Build a crisp, flat-bottomed Farland Skies 3D low-poly cloud cluster (4-7 faceted puffs)
                int puffs = 4 + rng.Next(4);
                float clusterScale = 0.78f + (float)rng.NextDouble() * 0.65f;
                for (int p = 0; p < puffs; p++)
                {
                    var puffGo = new GameObject($"Puff_{p}");
                    puffGo.transform.SetParent(cloud.transform, false);
                    float px = (p == 0) ? 0f : ((float)rng.NextDouble() * 2f - 1f) * 1.15f;
                    float pz = (p == 0) ? 0f : ((float)rng.NextDouble() * 2f - 1f) * 0.55f;
                    float r = (p == 0) ? 0.85f : (0.45f + (float)rng.NextDouble() * 0.45f);
                    float py = (p == 0) ? 0.22f : (0.04f + (float)rng.NextDouble() * 0.16f);
                    puffGo.transform.localPosition = new Vector3(px, py, pz) * clusterScale;
                    puffGo.transform.localRotation = Quaternion.Euler(0f, (float)rng.Next(0, 360), 0f);
                    puffGo.transform.localScale = new Vector3(r * 1.35f, r * 0.72f, r * 1.15f) * clusterScale;

                    var mf = puffGo.AddComponent<MeshFilter>();
                    mf.sharedMesh = puffMesh;
                    var mr = puffGo.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = baseMat;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                }

                // Soft rolling ground shadow beneath the cloud (y = 0.38 so it projects cleanly over flat hexes & water)
                var shadow = GameObject.CreatePrimitive(PrimitiveType.Quad);
                DestroyImmediate(shadow.GetComponent<Collider>());
                shadow.name = "CloudShadow";
                shadow.transform.SetParent(cloud.transform, false);
                shadow.transform.position = new Vector3(basePos.x + 1.1f, 0.38f, basePos.z - 0.9f);
                shadow.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                shadow.transform.localScale = new Vector3(5.4f * clusterScale, 3.8f * clusterScale, 1f);
                var smr = shadow.GetComponent<MeshRenderer>();
                smr.sharedMaterial = _cloudShadowMat;
                smr.shadowCastingMode = ShadowCastingMode.Off;
                smr.receiveShadows = false;

                _clouds.Add((cloud.transform, basePos, 0.24f + (float)rng.NextDouble() * 0.26f));
            }
        }

        private static Texture2D BuildSoftRadialTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float c = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - c) / c;
                    float dy = (y - c) / c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * (3f - 2f * a);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Mesh BuildFlatLowPolyPuffMesh()
        {
            // Low-poly icosahedron with duplicated per-triangle vertices for crisp flat-shaded facets
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            Vector3[] rawVerts =
            {
                new Vector3(-1,  t,  0).normalized, new Vector3( 1,  t,  0).normalized,
                new Vector3(-1, -t,  0).normalized, new Vector3( 1, -t,  0).normalized,
                new Vector3( 0, -1,  t).normalized, new Vector3( 0,  1,  t).normalized,
                new Vector3( 0, -1, -t).normalized, new Vector3( 0,  1, -t).normalized,
                new Vector3( t,  0, -1).normalized, new Vector3( t,  0,  1).normalized,
                new Vector3(-t,  0, -1).normalized, new Vector3(-t,  0,  1).normalized
            };

            // Flatten bottom vertices slightly for a classic stylized low-poly cloud base
            for (int i = 0; i < rawVerts.Length; i++)
                if (rawVerts[i].y < -0.15f) rawVerts[i].y *= 0.45f;

            int[] faces =
            {
                0,11,5,  0,5,1,   0,1,7,   0,7,10,  0,10,11,
                1,5,9,   5,11,4,  11,10,2, 10,7,6,  7,1,8,
                3,9,4,   3,4,2,   3,2,6,   3,6,8,   3,8,9,
                4,9,5,   2,4,11,  6,2,10,  8,6,7,   9,8,1
            };

            var verts = new Vector3[faces.Length];
            var norms = new Vector3[faces.Length];
            var tris = new int[faces.Length];
            for (int i = 0; i < faces.Length; i += 3)
            {
                Vector3 a = rawVerts[faces[i]];
                Vector3 b = rawVerts[faces[i + 1]];
                Vector3 c = rawVerts[faces[i + 2]];
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                // Ensure outward-facing winding so no triangles are back-face culled
                if (Vector3.Dot(n, a + b + c) < 0f)
                {
                    (b, c) = (c, b);
                    n = -n;
                }
                verts[i] = a; verts[i + 1] = b; verts[i + 2] = c;
                norms[i] = n; norms[i + 1] = n; norms[i + 2] = n;
                tris[i] = i; tris[i + 1] = i + 1; tris[i + 2] = i + 2;
            }

            var mesh = new Mesh { name = "FarlandLowPolyCloudPuff" };
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.triangles = tris;
            return mesh;
        }

        private void ApplySkyboxMood(Color top, Color mid, Color bot, float starsAlpha, float moonAlpha, float sunAlpha, Color cloudTint, float exposure)
        {
            if (_skyboxMat == null) return;
            _skyboxMat.SetColor("_TopColor", top);
            _skyboxMat.SetColor("_MiddleColor", mid);
            _skyboxMat.SetColor("_BottomColor", bot);
            _skyboxMat.SetFloat("_TopExponent", 1.2f);
            _skyboxMat.SetFloat("_BottomExponent", 1.1f);
            _skyboxMat.SetColor("_StarsTint", new Color(0.92f, 0.95f, 1f, starsAlpha));
            _skyboxMat.SetFloat("_StarsExtinction", 2.0f);
            _skyboxMat.SetFloat("_StarsTwinklingSpeed", 8.0f);
            _skyboxMat.SetColor("_MoonTint", new Color(0.84f, 0.92f, 1f, moonAlpha));
            _skyboxMat.SetFloat("_MoonSize", 0.90f);
            _skyboxMat.SetFloat("_MoonHalo", 1.25f);
            _skyboxMat.SetColor("_SunTint", new Color(1.0f, 0.86f, 0.56f, sunAlpha));
            _skyboxMat.SetFloat("_SunSize", 0.85f);
            _skyboxMat.SetFloat("_SunHalo", 1.25f);
            _skyboxMat.SetColor("_CloudsTint", cloudTint);
            _skyboxMat.SetFloat("_Exposure", exposure);
        }

        private void UpdateClouds(Color col, bool visible)
        {
            bool show = _currentWeather == WeatherType.Maaliwalas || (visible && _currentWeather != WeatherType.MatindingInit);
            float alpha = col.a > 0f && col.a < 0.99f ? col.a : 0.24f;
            for (int i = 0; i < _cloudMats.Count; i++)
                if (_cloudMats[i] != null) _cloudMats[i].color = new Color(col.r, col.g, col.b, alpha);
            if (_cloudShadowMat != null)
            {
                float sAlpha = (_currentWeather == WeatherType.Bagyo || _currentWeather == WeatherType.Habagat) ? 0.38f : 0.30f;
                _cloudShadowMat.color = new Color(0.02f, 0.04f, 0.07f, sAlpha);
            }
            for (int i = 0; i < _clouds.Count; i++)
                if (_clouds[i].tr != null) _clouds[i].tr.gameObject.SetActive(show);
        }

        private void Update()
        {
            if (GameSessionConfig.ReduceMotion) return;
            if (_skyboxMat != null)
            {
                _skyCloudRot = Mathf.Repeat(_skyCloudRot + Time.deltaTime * 0.6f, 360f);
                _skyboxMat.SetFloat("_CloudsRotation", _skyCloudRot);
            }
            for (int i = 0; i < _clouds.Count; i++)
            {
                var (tr, basePos, spd) = _clouds[i];
                if (tr == null || !tr.gameObject.activeSelf) continue;
                float x = Mathf.Repeat(basePos.x + Time.time * spd + 32f, 64f) - 32f;
                tr.position = new Vector3(x, basePos.y, basePos.z);
            }
        }
    }
}
