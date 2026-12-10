using System.Collections.Generic;
using UnityEngine;

namespace Dangal.Core
{
    /// <summary>
    /// Cached procedural texture library for terrain hexes, diorama props, sea/water, weather particles, and UI.
    /// Built once on demand with zero per-frame allocations.
    /// </summary>
    public static class DangalTextures
    {
        private static readonly Dictionary<string, Texture2D> _cache = new Dictionary<string, Texture2D>();

        public static Texture2D GetTerrainTexture(TerrainType terrain)
        {
            string key = $"Terrain_{terrain}";
            if (_cache.TryGetValue(key, out var tex) && tex != null) return tex;

            tex = terrain switch
            {
                TerrainType.Kapatagan => GenerateGrassSoilTexture(128, 11),
                TerrainType.Burol => GenerateHillTerraceTexture(128, 23),
                TerrainType.Kasukalan => GenerateJungleFloorTexture(128, 37),
                TerrainType.Ilog => GenerateRiverbedTexture(128, 49),
                TerrainType.Baryo => GenerateBaryoEarthTexture(128, 61),
                TerrainType.Wasteland => GenerateWastelandTexture(128, 73),
                _ => GenerateGrassSoilTexture(128, 11)
            };
            _cache[key] = tex;
            return tex;
        }

        public static Texture2D GetWaterRippleTexture()
        {
            const string key = "WaterRipple";
            if (_cache.TryGetValue(key, out var tex) && tex != null) return tex;

            const int sz = 128;
            tex = CreateTex(sz, sz, FilterMode.Bilinear, TextureWrapMode.Repeat);
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float u = x / (float)sz;
                    float v = y / (float)sz;
                    float wave1 = Mathf.Sin((u * 4f + v * 2f) * Mathf.PI * 2f);
                    float wave2 = Mathf.Cos((u * 3f - v * 5f) * Mathf.PI * 2f);
                    float n = SeamlessNoise(u, v, 6f, 1.3f);
                    float caustic = Mathf.Pow(Mathf.Clamp01(0.5f + 0.25f * wave1 + 0.25f * wave2), 2.5f);
                    float lum = Mathf.Clamp01(0.72f + 0.14f * n + 0.28f * caustic);
                    tex.SetPixel(x, y, new Color(lum * 0.90f, lum, Mathf.Min(1f, lum * 1.06f), 1f));
                }
            }
            tex.Apply();
            _cache[key] = tex;
            return tex;
        }

        public static Texture2D GetSeaFoamTexture()
        {
            const string key = "SeaFoam";
            if (_cache.TryGetValue(key, out var tex) && tex != null) return tex;

            const int sz = 128;
            tex = CreateTex(sz, sz, FilterMode.Bilinear, TextureWrapMode.Clamp);
            float half = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float radial = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    float n = Mathf.PerlinNoise(x * 0.08f + 4.1f, y * 0.08f + 9.2f);
                    float n2 = Mathf.PerlinNoise(x * 0.22f + 1.7f, y * 0.22f + 3.4f);
                    float alpha = Mathf.Clamp01(radial * (0.55f + 0.65f * n) - 0.12f * (1f - n2));
                    float bright = Mathf.Clamp01(0.82f + 0.18f * n2);
                    tex.SetPixel(x, y, new Color(bright, Mathf.Min(1f, bright * 1.03f), 1f, alpha));
                }
            }
            tex.Apply();
            _cache[key] = tex;
            return tex;
        }

        public static Texture2D GetSmoothSandTexture()
        {
            const string key = "SmoothSand";
            if (_cache.TryGetValue(key, out var tex) && tex != null) return tex;

            const int sz = 128;
            tex = CreateTex(sz, sz, FilterMode.Bilinear, TextureWrapMode.Repeat);
            var rng = new System.Random(1898);
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float u = x / (float)sz;
                    float v = y / (float)sz;
                    // Gentle wind-swept beach sand ripples + fine sparkling sand grains
                    float warp = SeamlessNoise(u, v, 3f, 2.1f) * 0.4f;
                    float ripple = Mathf.Sin((u * 6f + v * 2f + warp) * Mathf.PI * 2f) * 0.055f;
                    float patch = SeamlessNoise(u, v, 5f, 6.4f) * 0.08f;
                    float grain = ((float)rng.NextDouble() - 0.5f) * 0.14f;
                    float sparkle = rng.Next(45) == 0 ? 0.11f : 0f;
                    float lum = Mathf.Clamp01(0.84f + ripple + patch + grain + sparkle);
                    tex.SetPixel(x, y, new Color(lum, lum * 0.93f, lum * 0.78f, 1f));
                }
            }
            tex.Apply();
            _cache[key] = tex;
            return tex;
        }

        public static Texture2D GetWoodGrainTexture()
        {
            const string key = "WoodGrain";
            if (_cache.TryGetValue(key, out var tex) && tex != null) return tex;

            const int sz = 128;
            tex = CreateTex(sz, sz, FilterMode.Bilinear, TextureWrapMode.Repeat);
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float u = x / (float)sz;
                    float v = y / (float)sz;
                    float warp = Mathf.PerlinNoise(u * 4f + 2f, v * 12f + 5f) * 0.25f;
                    float rings = Mathf.Sin((u * 10f + warp * 8f) * Mathf.PI * 2f) * 0.5f + 0.5f;
                    float fine = Mathf.PerlinNoise(u * 24f, v * 4f);
                    float lum = Mathf.Clamp01(0.74f + 0.18f * rings + 0.08f * fine);
                    tex.SetPixel(x, y, new Color(lum, lum * 0.96f, lum * 0.90f, 1f));
                }
            }
            tex.Apply();
            _cache[key] = tex;
            return tex;
        }

        public static Texture2D GetBrassTexture()
        {
            const string key = "Brass";
            if (_cache.TryGetValue(key, out var tex) && tex != null) return tex;

            const int sz = 128;
            tex = CreateTex(sz, sz, FilterMode.Bilinear, TextureWrapMode.Repeat);
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float brush = Mathf.PerlinNoise(x * 0.45f, y * 0.04f);
                    float patina = Mathf.PerlinNoise(x * 0.07f + 8f, y * 0.07f + 3f);
                    float lum = Mathf.Clamp01(0.76f + 0.18f * brush - 0.10f * (1f - patina));
                    tex.SetPixel(x, y, new Color(lum, lum * 0.95f, lum * 0.80f, 1f));
                }
            }
            tex.Apply();
            _cache[key] = tex;
            return tex;
        }

        public static Texture2D GetValleyMeadowTexture()
        {
            const string key = "ValleyMeadow";
            if (_cache.TryGetValue(key, out var tex) && tex != null) return tex;

            tex = GenerateGrassSoilTexture(128, 91);
            _cache[key] = tex;
            return tex;
        }

        public static Texture2D GetCardMatTexture()
        {
            const string key = "CardMat";
            if (_cache.TryGetValue(key, out var tex) && tex != null) return tex;

            const int sz = 64;
            tex = CreateTex(sz, sz, FilterMode.Point, TextureWrapMode.Repeat);
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    bool weave = ((x + y) & 1) == 0;
                    float n = Mathf.PerlinNoise(x * 0.18f, y * 0.18f);
                    float lum = Mathf.Clamp01(0.78f + (weave ? 0.06f : -0.04f) + 0.14f * n);
                    tex.SetPixel(x, y, new Color(lum, lum, lum, 1f));
                }
            }
            tex.Apply();
            _cache[key] = tex;
            return tex;
        }

        public static Texture2D GetStoneTexture()
        {
            const string key = "Stone";
            if (_cache.TryGetValue(key, out var tex) && tex != null) return tex;

            const int sz = 128;
            tex = CreateTex(sz, sz, FilterMode.Bilinear, TextureWrapMode.Repeat);
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float n1 = Mathf.PerlinNoise(x * 0.09f + 1.1f, y * 0.09f + 2.7f);
                    float n2 = Mathf.PerlinNoise(x * 0.25f + 5.3f, y * 0.25f + 8.1f);
                    float crack = Mathf.Abs(n1 - 0.5f) < 0.04f ? -0.18f : 0f;
                    float lum = Mathf.Clamp01(0.72f + 0.20f * n1 + 0.10f * n2 + crack);
                    tex.SetPixel(x, y, new Color(lum, lum, lum, 1f));
                }
            }
            tex.Apply();
            _cache[key] = tex;
            return tex;
        }

        public static Texture2D GetFoliageTexture()
        {
            const string key = "Foliage";
            if (_cache.TryGetValue(key, out var tex) && tex != null) return tex;

            const int sz = 128;
            tex = CreateTex(sz, sz, FilterMode.Bilinear, TextureWrapMode.Repeat);
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.14f + 3f, y * 0.14f + 7f);
                    float vein = Mathf.Abs(Mathf.Sin((x * 0.22f + n * 1.5f) * Mathf.PI)) * 0.12f;
                    float lum = Mathf.Clamp01(0.76f + 0.18f * n + vein);
                    tex.SetPixel(x, y, new Color(lum * 0.92f, lum, lum * 0.90f, 1f));
                }
            }
            tex.Apply();
            _cache[key] = tex;
            return tex;
        }

        public static Texture2D GetCanvasClothTexture()
        {
            const string key = "CanvasCloth";
            if (_cache.TryGetValue(key, out var tex) && tex != null) return tex;

            const int sz = 64;
            tex = CreateTex(sz, sz, FilterMode.Point, TextureWrapMode.Repeat);
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float thread = ((x % 2 == 0) ? 0.04f : -0.03f) + ((y % 2 == 0) ? 0.04f : -0.03f);
                    float n = Mathf.PerlinNoise(x * 0.15f + 2f, y * 0.15f + 9f);
                    float lum = Mathf.Clamp01(0.84f + thread + 0.10f * n);
                    tex.SetPixel(x, y, new Color(lum, lum * 0.98f, lum * 0.94f, 1f));
                }
            }
            tex.Apply();
            _cache[key] = tex;
            return tex;
        }

        public static Texture2D GetRainStreakTexture()
        {
            const string key = "WeatherRainStreak";
            if (_cache.TryGetValue(key, out var tex) && tex != null) return tex;

            const int w = 32, h = 64;
            tex = CreateTex(w, h, FilterMode.Bilinear, TextureWrapMode.Clamp);
            float cx = (w - 1) * 0.5f;
            float cy = (h - 1) * 0.5f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs(x - cx) / (cx * 0.35f);
                    float dy = Mathf.Abs(y - cy) / cy;
                    float core = Mathf.Clamp01(1f - dx);
                    float tail = Mathf.Clamp01(1f - dy * dy);
                    float a = core * core * tail;
                    tex.SetPixel(x, y, new Color(0.86f, 0.94f, 1f, a));
                }
            }
            tex.Apply();
            _cache[key] = tex;
            return tex;
        }

        public static Texture2D GetRainSplashRingTexture()
        {
            const string key = "WeatherRainSplashRing";
            if (_cache.TryGetValue(key, out var tex) && tex != null) return tex;

            const int sz = 64;
            tex = CreateTex(sz, sz, FilterMode.Bilinear, TextureWrapMode.Clamp);
            float half = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float ring = Mathf.Exp(-Mathf.Pow((d - 0.68f) / 0.14f, 2f));
                    float centerDrop = Mathf.Exp(-Mathf.Pow(d / 0.18f, 2f)) * 0.85f;
                    float a = Mathf.Clamp01(ring + centerDrop);
                    tex.SetPixel(x, y, new Color(0.88f, 0.96f, 1f, a));
                }
            }
            tex.Apply();
            _cache[key] = tex;
            return tex;
        }

        public static Texture2D GetFogWispyTexture()
        {
            const string key = "WeatherFogWispy";
            if (_cache.TryGetValue(key, out var tex) && tex != null) return tex;

            const int sz = 128;
            tex = CreateTex(sz, sz, FilterMode.Bilinear, TextureWrapMode.Clamp);
            float half = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float falloff = Mathf.Clamp01(1f - d);
                    falloff = falloff * falloff * (3f - 2f * falloff);
                    float n1 = Mathf.PerlinNoise(x * 0.055f + 1.3f, y * 0.055f + 4.8f);
                    float n2 = Mathf.PerlinNoise(x * 0.13f + 7.1f, y * 0.13f + 2.2f);
                    float wisp = Mathf.Clamp01(0.45f + 0.45f * n1 + 0.25f * n2);
                    tex.SetPixel(x, y, new Color(0.95f, 0.97f, 0.99f, falloff * wisp));
                }
            }
            tex.Apply();
            _cache[key] = tex;
            return tex;
        }

        public static Texture2D GetSunbeamDustTexture()
        {
            const string key = "WeatherSunbeam";
            if (_cache.TryGetValue(key, out var tex) && tex != null) return tex;

            const int sz = 64;
            tex = CreateTex(sz, sz, FilterMode.Bilinear, TextureWrapMode.Clamp);
            float half = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float glow = Mathf.Pow(Mathf.Clamp01(1f - d), 1.8f);
                    float rays = 0.85f + 0.15f * Mathf.Cos(Mathf.Atan2(dy, dx) * 6f);
                    tex.SetPixel(x, y, new Color(1f, 0.94f, 0.72f, glow * rays));
                }
            }
            tex.Apply();
            _cache[key] = tex;
            return tex;
        }

        private static Texture2D GenerateGrassSoilTexture(int sz, int seed)
        {
            var tex = CreateTex(sz, sz, FilterMode.Bilinear, TextureWrapMode.Repeat);
            float ox = seed * 3.7f;
            float oy = seed * 5.3f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float u = x / (float)sz;
                    float v = y / (float)sz;
                    float patch = SeamlessNoise(u, v, 4f, ox);
                    float blade = SeamlessNoise(u, v, 14f, oy);
                    float speckle = Mathf.PerlinNoise(x * 0.4f + ox, y * 0.4f + oy);
                    float lum = Mathf.Clamp01(0.76f + 0.16f * patch + 0.12f * blade + 0.06f * speckle);
                    tex.SetPixel(x, y, new Color(lum * 0.96f, lum, lum * 0.90f, 1f));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateHillTerraceTexture(int sz, int seed)
        {
            var tex = CreateTex(sz, sz, FilterMode.Bilinear, TextureWrapMode.Repeat);
            float ox = seed * 2.9f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float u = x / (float)sz;
                    float v = y / (float)sz;
                    float contour = SeamlessNoise(u, v, 3f, ox);
                    float strata = Mathf.Sin((contour * 5f + v * 2f) * Mathf.PI * 2f) * 0.08f;
                    float grit = SeamlessNoise(u, v, 16f, ox + 7f) * 0.16f;
                    float lum = Mathf.Clamp01(0.76f + 0.14f * contour + strata + grit);
                    tex.SetPixel(x, y, new Color(lum, lum * 0.97f, lum * 0.91f, 1f));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateJungleFloorTexture(int sz, int seed)
        {
            var tex = CreateTex(sz, sz, FilterMode.Bilinear, TextureWrapMode.Repeat);
            float ox = seed * 4.1f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float u = x / (float)sz;
                    float v = y / (float)sz;
                    float moss = SeamlessNoise(u, v, 5f, ox);
                    float leaves = SeamlessNoise(u, v, 18f, ox + 11f);
                    float lum = Mathf.Clamp01(0.68f + 0.22f * moss + 0.16f * leaves);
                    tex.SetPixel(x, y, new Color(lum * 0.90f, lum, lum * 0.88f, 1f));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateRiverbedTexture(int sz, int seed)
        {
            var tex = CreateTex(sz, sz, FilterMode.Bilinear, TextureWrapMode.Repeat);
            float ox = seed * 3.1f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float u = x / (float)sz;
                    float v = y / (float)sz;
                    float silt = SeamlessNoise(u, v, 5f, ox);
                    float pebbles = Mathf.Pow(SeamlessNoise(u, v, 15f, ox + 5f), 1.6f);
                    float lum = Mathf.Clamp01(0.72f + 0.16f * silt + 0.18f * pebbles);
                    tex.SetPixel(x, y, new Color(lum * 0.94f, lum * 0.98f, lum, 1f));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateBaryoEarthTexture(int sz, int seed)
        {
            var tex = CreateTex(sz, sz, FilterMode.Bilinear, TextureWrapMode.Repeat);
            float ox = seed * 2.3f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float u = x / (float)sz;
                    float v = y / (float)sz;
                    float packed = SeamlessNoise(u, v, 4f, ox);
                    // Subtle cobblestone / courtyard grid
                    float cobble = Mathf.Sin(u * 8f * Mathf.PI) * Mathf.Sin(v * 8f * Mathf.PI);
                    float wear = SeamlessNoise(u, v, 12f, ox + 4f);
                    float lum = Mathf.Clamp01(0.76f + 0.12f * packed + 0.08f * cobble + 0.10f * wear);
                    tex.SetPixel(x, y, new Color(lum, lum * 0.96f, lum * 0.90f, 1f));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateWastelandTexture(int sz, int seed)
        {
            var tex = CreateTex(sz, sz, FilterMode.Bilinear, TextureWrapMode.Repeat);
            float ox = seed * 5.9f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float u = x / (float)sz;
                    float v = y / (float)sz;
                    float ash = SeamlessNoise(u, v, 6f, ox);
                    float crackNoise = SeamlessNoise(u, v, 9f, ox + 12f);
                    bool crack = Mathf.Abs(crackNoise - 0.5f) < 0.035f;
                    float lum = crack ? 0.42f : Mathf.Clamp01(0.68f + 0.24f * ash);
                    tex.SetPixel(x, y, new Color(lum, lum * 0.92f, lum * 0.88f, 1f));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateTex(int w, int h, FilterMode filter, TextureWrapMode wrap)
        {
            return new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = filter,
                wrapMode = wrap
            };
        }

        private static float SeamlessNoise(float u, float v, float scale, float offset)
        {
            float a = Mathf.PerlinNoise(u * scale + offset, v * scale + offset);
            float b = Mathf.PerlinNoise((u - 1f) * scale + offset, v * scale + offset);
            float c = Mathf.PerlinNoise(u * scale + offset, (v - 1f) * scale + offset);
            float d = Mathf.PerlinNoise((u - 1f) * scale + offset, (v - 1f) * scale + offset);
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }
    }
}
