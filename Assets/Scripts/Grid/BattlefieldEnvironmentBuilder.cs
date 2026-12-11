using System.Collections.Generic;
using UnityEngine;
using Dangal.Core;

namespace Dangal.Grid
{
    /// <summary>
    /// Builds a lush, living Philippine valley diorama:
    /// coastal sea with dynamic undulating sea foam, sandy shoreline, 320 wind-swaying grass/foliage clusters,
    /// sparse swaying palms, warm camp lanterns, and drifting fireflies.
    /// </summary>
    public class BattlefieldEnvironmentBuilder : MonoBehaviour
    {
        private GameObject _envRoot;
        private Material _seaMat;
        private Dangal.Weather.WeatherManager _weatherMgr;
        private readonly List<(Transform tr, Vector3 basePos, Quaternion baseRot, float flex)> _swayingFoliage = new List<(Transform, Vector3, Quaternion, float)>();
        private readonly List<(Transform tr, Vector3 basePos, Vector3 dir)> _seaFoamWaves = new List<(Transform, Vector3, Vector3)>();
        private readonly List<(Transform tr, Vector3 basePos, Vector3 axis, float range, float speed, float phase)> _driftingBoats = new List<(Transform, Vector3, Vector3, float, float, float)>();
        private readonly List<Light> _lanternLights = new List<Light>();

        public void BuildEnvironment(int mapRadius, float hexOuterRadius, IReadOnlyDictionary<HexCoord, HexTile> tiles = null)
        {
            if (_envRoot != null) Destroy(_envRoot);
            _swayingFoliage.Clear();
            _seaFoamWaves.Clear();
            _driftingBoats.Clear();
            _lanternLights.Clear();

            _envRoot = new GameObject("TabletopDiorama");
            _envRoot.transform.SetParent(transform, false);

            float boardRadius = (mapRadius + 1.2f) * hexOuterRadius * 1.75f;
            var rng = new System.Random(1898);

            if (UnityEngine.Camera.main != null)
            {
                UnityEngine.Camera.main.clearFlags = CameraClearFlags.Skybox;
                UnityEngine.Camera.main.backgroundColor = new Color(0.03f, 0.10f, 0.28f, 1f);
            }
            if (FindAnyObjectByType<Dangal.Weather.WeatherEnvironmentController>() == null)
                gameObject.AddComponent<Dangal.Weather.WeatherEnvironmentController>();

            // 1. Coastal Sea using orthographic-safe Dangal/OrthoWater with integrated turquoise shallows & lacy shoreline seafoam
            float beachHalfX = boardRadius * 3.62f * 0.5f;
            float beachHalfZ = boardRadius * 3.18f * 0.5f;
            var cat = EnvironmentAssetCatalog.Load();
            var sea = CreateBox("CoastalSea", new Vector3(0f, -0.84f, 0f),
                new Vector3(boardRadius * 6.8f, 0.08f, boardRadius * 6.2f),
                new Color(0.10f, 0.38f, 0.56f));
            _seaMat = DangalMaterials.CreateOrthoWater(isRiver: false);
            if (_seaMat.HasProperty("_ShoreHalfExtents"))
                _seaMat.SetVector("_ShoreHalfExtents", new Vector4(beachHalfX, beachHalfZ, 1f, 0f));
            sea.GetComponent<MeshRenderer>().sharedMaterial = _seaMat;

            // 2. Smooth Sandy Beach Terrace + Elevated Grass Island Plateau
            CreateBox("CampaignTableWood", new Vector3(0f, -0.74f, 0f),
                new Vector3(boardRadius * 3.62f, 0.14f, boardRadius * 3.18f),
                new Color(0.88f, 0.79f, 0.60f),
                DangalTextures.GetSmoothSandTexture(), 0.04f, new Vector2(6f, 5f));

            // Elevated earth/stone embankment + elevated lush valley plateau (board sits slightly above the beach)
            CreateBox("CampaignTableBrassTrim", new Vector3(0f, -0.56f, 0f),
                new Vector3(boardRadius * 3.30f, 0.22f, boardRadius * 2.86f),
                new Color(0.48f, 0.38f, 0.24f),
                DangalTextures.GetStoneTexture(), 0.14f, new Vector2(10f, 10f));
            CreateBox("CampaignTableFelt", new Vector3(0f, -0.35f, 0f),
                new Vector3(boardRadius * 3.22f, 0.22f, boardRadius * 2.78f),
                new Color(0.24f, 0.48f, 0.26f),
                DangalTextures.GetValleyMeadowTexture(), 0.14f, new Vector2(10f, 9f));

            // Symmetrical 2-slot elevated warm wood trays on BOTH sides of the board
            float cardZoneX = Mathf.Max(12.4f, (mapRadius + 2.4f) * hexOuterRadius * 1.72f);
            CreateBox("TabletopCardMat", new Vector3(-cardZoneX, -0.19f, 0f),
                new Vector3(3.2f, 0.07f, 5.8f),
                new Color(0.50f, 0.33f, 0.18f),
                DangalTextures.GetWoodGrainTexture(), 0.26f, new Vector2(3f, 5f));
            CreateBox("TabletopCardMat_P2", new Vector3(cardZoneX, -0.19f, 0f),
                new Vector3(3.2f, 0.07f, 5.8f),
                new Color(0.50f, 0.33f, 0.18f),
                DangalTextures.GetWoodGrainTexture(), 0.26f, new Vector2(3f, 5f));

            // Pre-compute town centers so trees & undergrowth never spawn inside town plazas
            var townCenters = ComputeTownCenters(boardRadius, cardZoneX, rng);

            // 4. Dense Perimeter Tropical Forests (68 trees grouped in natural wooded groves)
            if (cat != null && cat.Trees.Count > 0)
            {
                int groveCenters = 12;
                for (int g = 0; g < groveCenters; g++)
                {
                    float angle = (g / (float)groveCenters) * Mathf.PI * 2f + (float)rng.NextDouble() * 0.25f;
                    float cx = Mathf.Cos(angle) * boardRadius * (1.22f + (float)rng.NextDouble() * 0.26f);
                    float cz = Mathf.Sin(angle) * boardRadius * (1.08f + (float)rng.NextDouble() * 0.22f);
                    int treesInGrove = 4 + rng.Next(4);
                    for (int t = 0; t < treesInGrove; t++)
                    {
                        float tx = cx + ((float)rng.NextDouble() - 0.5f) * 3.4f;
                        float tz = cz + ((float)rng.NextDouble() - 0.5f) * 3.0f;
                        if (Mathf.Abs(tx) < boardRadius * 0.96f && Mathf.Abs(tz) < boardRadius * 0.84f) continue;
                        if (Mathf.Abs(tx) > boardRadius * 1.54f || Mathf.Abs(tz) > boardRadius * 1.34f) continue;
                        if (Mathf.Abs(tx + cardZoneX) < 3.2f && Mathf.Abs(tz) < 4.5f) continue;
                        if (Mathf.Abs(tx - cardZoneX) < 3.2f && Mathf.Abs(tz) < 4.5f) continue;
                        if (IsNearTown(tx, tz, townCenters, 2.5f)) continue;

                        Vector3 pos = new Vector3(tx, -0.24f, tz);
                        var tPrefab = cat.Trees[rng.Next(cat.Trees.Count)];
                        var spawned = EnvironmentAssetCatalog.SpawnFitted(tPrefab, _envRoot.transform, pos, 0.68f + (float)rng.NextDouble() * 0.40f, rng.Next(0, 360));
                        if (spawned != null) _swayingFoliage.Add((spawned.transform, pos, spawned.transform.localRotation, 0.72f));
                    }
                }
            }

            // 5. Dense Valley Undergrowth: 360 Bushes, Tall Grasses, Wildflowers & Stylized Boulders
            int natureClusters = 360;
            for (int g = 0; g < natureClusters; g++)
            {
                float x = ((float)rng.NextDouble() * 2f - 1f) * boardRadius * 1.56f;
                float z = ((float)rng.NextDouble() * 2f - 1f) * boardRadius * 1.36f;
                if (Mathf.Abs(x) < boardRadius * 0.94f && Mathf.Abs(z) < boardRadius * 0.80f) continue;
                if (Mathf.Abs(x + cardZoneX) < 2.8f && Mathf.Abs(z) < 4.2f) continue;
                if (Mathf.Abs(x - cardZoneX) < 2.8f && Mathf.Abs(z) < 4.2f) continue;
                if (IsNearTown(x, z, townCenters, 2.2f)) continue;

                Vector3 pos = new Vector3(x, -0.24f, z);
                if (cat != null && (cat.Bushes.Count > 0 || cat.Grasses.Count > 0))
                {
                    GameObject prefab = null;
                    float sz = 0.55f;
                    int roll = rng.Next(100);
                    bool isRock = false;
                    if (roll < 36 && cat.Bushes.Count > 0) { prefab = cat.Bushes[rng.Next(cat.Bushes.Count)]; sz = 0.28f + (float)rng.NextDouble() * 0.16f; }
                    else if (roll < 76 && cat.Grasses.Count > 0) { prefab = cat.Grasses[rng.Next(cat.Grasses.Count)]; sz = 0.22f + (float)rng.NextDouble() * 0.14f; }
                    else if (roll < 91 && cat.Flowers.Count > 0) { prefab = cat.Flowers[rng.Next(cat.Flowers.Count)]; sz = 0.20f + (float)rng.NextDouble() * 0.12f; }
                    else if (cat.Rocks.Count > 0) { prefab = cat.Rocks[rng.Next(cat.Rocks.Count)]; sz = 0.24f + (float)rng.NextDouble() * 0.16f; isRock = true; }

                    if (prefab != null)
                    {
                        var spawned = EnvironmentAssetCatalog.SpawnFitted(prefab, _envRoot.transform, pos, sz, rng.Next(0, 360));
                        if (spawned != null && !isRock)
                            _swayingFoliage.Add((spawned.transform, pos, spawned.transform.localRotation, roll < 36 ? 0.85f : 1.15f));
                    }
                }
            }

            // 6. Subtle Ambient Fireflies / Golden Motes
            var ffGo = new GameObject("AmbientFireflies");
            ffGo.transform.SetParent(_envRoot.transform, false);
            ffGo.transform.position = new Vector3(0f, 0.7f, 0f);
            var ps = ffGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 4.5f;
            main.startSpeed = 0.35f;
            main.startSize = 0.08f;
            main.startColor = new Color(1.0f, 0.90f, 0.42f, 0.55f);
            var em = ps.emission;
            em.rateOverTime = 12f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(boardRadius * 2.8f, 1.2f, boardRadius * 2.4f);
            var psr = ffGo.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = DangalMaterials.CreateUnlitInstance(new Color(1.0f, 0.90f, 0.45f, 0.8f));

            // 7. Lively Background Towns, Villages, Coastal Ports & Sealine Stilt Villages
            BuildBackgroundSettlementsAndPorts(boardRadius, beachHalfX, beachHalfZ, cardZoneX, townCenters, cat, rng);

            // 8. Ambient & Forest-Flush Low-Poly Birds
            if (gameObject.GetComponent<WildlifeBirdController>() == null)
                gameObject.AddComponent<WildlifeBirdController>();
        }

        private static List<Vector3> ComputeTownCenters(float boardRadius, float cardZoneX, System.Random rng)
        {
            var townCenters = new List<Vector3>();
            int attempts = 0;
            while (townCenters.Count < 7 && attempts < 140)
            {
                attempts++;
                float x = ((float)rng.NextDouble() * 2f - 1f) * boardRadius * 1.44f;
                float z = ((float)rng.NextDouble() * 2f - 1f) * boardRadius * 1.24f;

                if (Mathf.Abs(x) < boardRadius * 1.18f && Mathf.Abs(z) < boardRadius * 1.04f) continue;
                if (Mathf.Abs(x + cardZoneX) < 3.8f && Mathf.Abs(z) < 4.9f) continue;
                if (Mathf.Abs(x - cardZoneX) < 3.8f && Mathf.Abs(z) < 4.9f) continue;

                Vector3 cand = new Vector3(x, -0.24f, z);
                bool tooClose = false;
                for (int j = 0; j < townCenters.Count; j++)
                {
                    if (Vector3.Distance(cand, townCenters[j]) < 4.6f) { tooClose = true; break; }
                }
                if (!tooClose) townCenters.Add(cand);
            }
            return townCenters;
        }

        private static bool IsNearTown(float x, float z, List<Vector3> townCenters, float minRadius)
        {
            for (int i = 0; i < townCenters.Count; i++)
            {
                float dx = x - townCenters[i].x;
                float dz = z - townCenters[i].z;
                if (dx * dx + dz * dz < minRadius * minRadius) return true;
            }
            return false;
        }

        private void BuildBackgroundSettlementsAndPorts(float boardRadius, float beachHalfX, float beachHalfZ, float cardZoneX, List<Vector3> townCenters, EnvironmentAssetCatalog cat, System.Random rng)
        {
            Texture2D woodTex = DangalTextures.GetWoodGrainTexture();
            Texture2D stoneTex = DangalTextures.GetStoneTexture();
            Texture2D clothTex = DangalTextures.GetCanvasClothTexture();

            for (int i = 0; i < townCenters.Count; i++)
            {
                Vector3 c = townCenters[i];
                float yaw = rng.Next(0, 360);
                int kind = i % 4;
                switch (kind)
                {
                    case 0: // Poblacion: Stone Simbahan + Imported Village House + Plaza
                        CreateBox($"BgTownPlaza_{i}", c + new Vector3(0f, 0.01f, 0f), new Vector3(2.4f, 0.025f, 2.0f), new Color(0.56f, 0.46f, 0.34f));
                        CreateBox("ChapelNave", c + new Vector3(-0.35f, 0.20f, 0.25f), new Vector3(0.72f, 0.40f, 0.92f), new Color(0.84f, 0.80f, 0.72f), stoneTex);
                        CreateBox("BellTower", c + new Vector3(-0.78f, 0.38f, 0.55f), new Vector3(0.30f, 0.76f, 0.30f), new Color(0.82f, 0.78f, 0.68f), stoneTex);
                        CreateBox("BellCap", c + new Vector3(-0.78f, 0.80f, 0.55f), new Vector3(0.36f, 0.10f, 0.36f), new Color(0.58f, 0.22f, 0.15f), clothTex);
                        SpawnVillageHouse(c + new Vector3(0.62f, 0f, -0.22f), 0.76f, yaw + 90f, isStoneBase: true, cat, rng, woodTex, stoneTex, clothTex);
                        SpawnVillageProp(cat?.LanternPrefab, c + new Vector3(0.15f, 0f, -0.65f), 0.36f, yaw);
                        SpawnBaryoStylePerimeter(c + new Vector3(0f, 0f, 0.96f), 0f, useStoneWall: true, woodTex, stoneTex);
                        SpawnBaryoStylePerimeter(c + new Vector3(1.12f, 0f, 0f), 90f, useStoneWall: true, woodTex, stoneTex);
                        SpawnBaryoStylePerimeter(c + new Vector3(-0.20f, 0f, -0.96f), 0f, useStoneWall: false, woodTex, stoneTex);
                        break;

                    case 1: // Hacienda Estate: Bahay na Bato + Timber Granary + Stone & Fence Corral
                        CreateBox($"BgTownPlaza_{i}", c + new Vector3(0f, 0.01f, 0f), new Vector3(2.5f, 0.025f, 1.9f), new Color(0.52f, 0.42f, 0.28f));
                        SpawnVillageHouse(c + new Vector3(-0.42f, 0f, 0.22f), 0.92f, yaw, isStoneBase: true, cat, rng, woodTex, stoneTex, clothTex);
                        SpawnVillageHouse(c + new Vector3( 0.68f, 0f, 0.25f), 0.72f, yaw + 180f, isStoneBase: false, cat, rng, woodTex, stoneTex, clothTex);
                        SpawnVillageProp(cat?.CratePrefab, c + new Vector3(0.30f, 0f, -0.35f), 0.26f, yaw + 25f);
                        SpawnBaryoStylePerimeter(c + new Vector3(0.35f, 0f, -0.88f), 0f, useStoneWall: false, woodTex, stoneTex);
                        SpawnBaryoStylePerimeter(c + new Vector3(-1.15f, 0f, 0f), 90f, useStoneWall: true, woodTex, stoneTex);
                        SpawnBaryoStylePerimeter(c + new Vector3(0.15f, 0f, 0.90f), 0f, useStoneWall: false, woodTex, stoneTex);
                        break;

                    case 2: // Market Barrio (Tiangge): Stilt Huts + Colored Cloth Market Stalls + Stone/Fence Perimeter
                        CreateBox($"BgTownPlaza_{i}", c + new Vector3(0f, 0.01f, 0f), new Vector3(2.3f, 0.025f, 2.0f), new Color(0.58f, 0.46f, 0.30f));
                        SpawnVillageHouse(c + new Vector3(-0.72f, 0f,  0.42f), 0.68f, yaw + 45f, isStoneBase: false, cat, rng, woodTex, stoneTex, clothTex);
                        SpawnVillageHouse(c + new Vector3( 0.72f, 0f,  0.38f), 0.64f, yaw - 60f, isStoneBase: false, cat, rng, woodTex, stoneTex, clothTex);
                        SpawnVillageHouse(c + new Vector3( 0.05f, 0f, -0.58f), 0.62f, yaw + 180f, isStoneBase: false, cat, rng, woodTex, stoneTex, clothTex);
                        CreateBox("Stall1", c + new Vector3(-0.28f, 0.18f, 0.04f), new Vector3(0.42f, 0.04f, 0.30f), new Color(0.72f, 0.22f, 0.18f), clothTex);
                        CreateBox("Stall2", c + new Vector3( 0.30f, 0.18f, -0.02f), new Vector3(0.42f, 0.04f, 0.30f), new Color(0.84f, 0.64f, 0.22f), clothTex);
                        SpawnVillageProp(cat?.CratePrefab, c + new Vector3(0.0f, 0f, 0.32f), 0.22f, yaw);
                        SpawnBaryoStylePerimeter(c + new Vector3(0f, 0f, 0.94f), 0f, useStoneWall: false, woodTex, stoneTex);
                        SpawnBaryoStylePerimeter(c + new Vector3(-1.08f, 0f, 0f), 90f, useStoneWall: true, woodTex, stoneTex);
                        break;

                    default: // Hillside Sitio Outpost: Watchtower + Stilt Huts + Stone Wall & Timber Palisade
                        CreateBox($"BgTownPlaza_{i}", c + new Vector3(0f, 0.01f, 0f), new Vector3(2.0f, 0.025f, 1.8f), new Color(0.50f, 0.40f, 0.28f));
                        CreateBox("SitioTower", c + new Vector3(0.52f, 0.32f, 0.35f), new Vector3(0.24f, 0.64f, 0.24f), new Color(0.46f, 0.32f, 0.18f), woodTex);
                        CreateBox("SitioTowerRoof", c + new Vector3(0.52f, 0.68f, 0.35f), new Vector3(0.36f, 0.08f, 0.36f), new Color(0.50f, 0.36f, 0.18f), clothTex);
                        SpawnVillageHouse(c + new Vector3(-0.46f, 0f,  0.18f), 0.68f, yaw, isStoneBase: false, cat, rng, woodTex, stoneTex, clothTex);
                        SpawnVillageHouse(c + new Vector3(-0.18f, 0f, -0.52f), 0.62f, yaw + 90f, isStoneBase: false, cat, rng, woodTex, stoneTex, clothTex);
                        SpawnVillageProp(cat?.LanternPrefab, c + new Vector3(0.24f, 0f, 0.48f), 0.34f, yaw);
                        SpawnBaryoStylePerimeter(c + new Vector3(0f, 0f, 0.86f), 0f, useStoneWall: true, woodTex, stoneTex);
                        SpawnBaryoStylePerimeter(c + new Vector3(0.95f, 0f, 0f), 90f, useStoneWall: false, woodTex, stoneTex);
                        break;
                }
            }

            // Scatter additional standalone rural huts with clean wooden fences or stone walls across the meadow
            for (int h = 0; h < 8; h++)
            {
                float x = ((float)rng.NextDouble() * 2f - 1f) * boardRadius * 1.48f;
                float z = ((float)rng.NextDouble() * 2f - 1f) * boardRadius * 1.28f;
                if (Mathf.Abs(x) < boardRadius * 1.18f && Mathf.Abs(z) < boardRadius * 1.04f) continue;
                if (Mathf.Abs(x + cardZoneX) < 3.6f && Mathf.Abs(z) < 4.7f) continue;
                if (Mathf.Abs(x - cardZoneX) < 3.6f && Mathf.Abs(z) < 4.7f) continue;

                Vector3 hp = new Vector3(x, -0.24f, z);
                float hyaw = rng.Next(0, 360);
                bool isStone = rng.Next(2) == 0;
                SpawnVillageHouse(hp, 0.65f + (float)rng.NextDouble() * 0.25f, hyaw, isStoneBase: isStone, cat, rng, woodTex, stoneTex, clothTex);
                Vector3 fOff = Quaternion.Euler(0f, hyaw, 0f) * new Vector3(0f, 0f, 0.56f);
                SpawnBaryoStylePerimeter(hp + fOff, hyaw, useStoneWall: isStone, woodTex, stoneTex);
            }

            // Coastal Ports / Wooden Piers & Docked Boats jutting into the ocean (+Z and -Z shorelines)
            BuildCoastalPort(new Vector3(-boardRadius * 0.42f, -0.66f,  beachHalfZ - 0.1f), dirZ:  1f, cat, rng, woodTex, clothTex);
            BuildCoastalPort(new Vector3( boardRadius * 0.45f, -0.66f, -beachHalfZ + 0.1f), dirZ: -1f, cat, rng, woodTex, clothTex);

            // Sealine Stilt Fishing Villages along the sandy beach edges
            BuildSealineVillage(new Vector3( boardRadius * 0.65f, -0.66f,  beachHalfZ - 0.45f), cat, rng, woodTex, clothTex);
            BuildSealineVillage(new Vector3(-boardRadius * 0.68f, -0.66f, -beachHalfZ + 0.45f), cat, rng, woodTex, clothTex);

            // Drifting low-poly sailboats & coastal bangkas across the background sea
            BuildDriftingCoastalBoats(beachHalfX, beachHalfZ, cat, woodTex, clothTex);
        }

        private void SpawnVillageHouse(Vector3 pos, float size, float yRot, bool isStoneBase, EnvironmentAssetCatalog cat, System.Random rng, Texture2D woodTex, Texture2D stoneTex, Texture2D clothTex)
        {
            if (cat != null && cat.Houses != null && cat.Houses.Count > 0)
            {
                var prefab = cat.Houses[rng.Next(cat.Houses.Count)];
                if (prefab != null)
                {
                    EnvironmentAssetCatalog.SpawnFitted(prefab, _envRoot.transform, pos, size, yRot);
                    return;
                }
            }
            BuildMiniHouse(pos, size, isStoneBase, woodTex, stoneTex, clothTex);
        }

        /// <summary>
        /// Builds the exact same Spanish-colonial adobe stone wall (with corner pillars) or rustic
        /// timber post-and-rail fence used on Baryo hexes, so background towns always render cleanly.
        /// </summary>
        private void SpawnBaryoStylePerimeter(Vector3 pos, float yRot, bool useStoneWall, Texture2D woodTex, Texture2D stoneTex)
        {
            var segRoot = new GameObject(useStoneWall ? "TownStoneWall" : "TownTimberFence");
            segRoot.transform.SetParent(_envRoot.transform, false);
            segRoot.transform.position = pos;
            segRoot.transform.rotation = Quaternion.Euler(0f, yRot, 0f);

            const float segLen = 1.45f;
            if (useStoneWall)
            {
                SpawnLocalPart(segRoot.transform, "AdobeWall", new Vector3(0f, 0.085f, 0f), Quaternion.identity,
                    new Vector3(segLen, 0.17f, 0.10f), new Color(0.68f, 0.64f, 0.56f), stoneTex);
                for (int p = -1; p <= 1; p += 2)
                {
                    SpawnLocalPart(segRoot.transform, "WallPillar", new Vector3(p * (segLen * 0.48f), 0.115f, 0f), Quaternion.identity,
                        new Vector3(0.13f, 0.23f, 0.13f), new Color(0.60f, 0.56f, 0.48f), stoneTex);
                }
            }
            else
            {
                for (int p = 0; p < 3; p++)
                {
                    float px = (p - 1) * (segLen * 0.42f);
                    SpawnLocalPart(segRoot.transform, $"FencePost_{p}", new Vector3(px, 0.085f, 0f), Quaternion.identity,
                        new Vector3(0.055f, 0.17f, 0.055f), new Color(0.38f, 0.25f, 0.14f), woodTex);
                }
                SpawnLocalPart(segRoot.transform, "TopRail", new Vector3(0f, 0.13f, 0f), Quaternion.identity,
                    new Vector3(segLen * 0.94f, 0.032f, 0.032f), new Color(0.48f, 0.34f, 0.19f), woodTex);
                SpawnLocalPart(segRoot.transform, "BotRail", new Vector3(0f, 0.065f, 0f), Quaternion.identity,
                    new Vector3(segLen * 0.94f, 0.032f, 0.032f), new Color(0.44f, 0.30f, 0.17f), woodTex);
            }
        }

        private void SpawnVillageProp(GameObject prefab, Vector3 pos, float size, float yRot)
        {
            if (prefab != null)
                EnvironmentAssetCatalog.SpawnFitted(prefab, _envRoot.transform, pos, size, yRot);
        }

        private void BuildDriftingCoastalBoats(float beachHalfX, float beachHalfZ, EnvironmentAssetCatalog cat, Texture2D woodTex, Texture2D clothTex)
        {
            (Vector3 pos, Vector3 axis, float range, float spd, bool hasSail)[] boatSpecs =
            {
                // Medium-speed sailing Paraws (calm, realistic tabletop pace)
                (new Vector3( 0.0f, -0.76f,  beachHalfZ + 3.2f), Vector3.right,   6.0f, 0.09f, true),
                (new Vector3( 5.5f, -0.76f, -beachHalfZ - 3.4f), Vector3.right,   5.5f, 0.08f, true),
                // Slow-drifting coastal boats
                (new Vector3(-6.5f, -0.76f,  beachHalfZ + 5.0f), Vector3.right,   4.5f, 0.035f, false),
                (new Vector3( beachHalfX + 3.4f, -0.76f,  2.5f), Vector3.forward, 4.5f, 0.04f, true),
                // Anchored/floating boats in the ocean (stationary with gentle wave bob)
                (new Vector3(-5.0f, -0.76f, -beachHalfZ - 5.2f), Vector3.right,   0.0f, 0.00f, false),
                (new Vector3(-beachHalfX - 3.4f, -0.76f, -2.5f), Vector3.forward, 0.0f, 0.00f, true),
                (new Vector3( beachHalfX + 5.2f, -0.76f, -5.0f), Vector3.forward, 0.0f, 0.00f, false)
            };

            for (int i = 0; i < boatSpecs.Length; i++)
            {
                var (pos, axis, range, spd, hasSail) = boatSpecs[i];
                if (!hasSail && cat != null && cat.BoatPrefab != null)
                {
                    var b = EnvironmentAssetCatalog.SpawnFitted(cat.BoatPrefab, _envRoot.transform, pos, 0.95f, Quaternion.LookRotation(axis, Vector3.up).eulerAngles.y, alignBottomToY: false);
                    if (b != null) _driftingBoats.Add((b.transform, pos, axis, range, spd, i * 1.37f));
                    continue;
                }
                BuildHistoricalParaw(_envRoot.transform, pos, Quaternion.LookRotation(axis, Vector3.up), scale: hasSail ? 0.72f : 0.58f, hasSail: hasSail, woodTex, clothTex);
                var boatTr = _envRoot.transform.GetChild(_envRoot.transform.childCount - 1);
                _driftingBoats.Add((boatTr, pos, axis, range, spd, i * 1.37f));
            }
        }

        private void BuildHistoricalParaw(Transform parent, Vector3 pos, Quaternion rot, float scale, bool hasSail, Texture2D woodTex, Texture2D clothTex)
        {
            var boat = new GameObject("HistoricalParaw");
            boat.transform.SetParent(parent, false);
            boat.transform.position = pos;
            boat.transform.rotation = rot;

            Color hullCol = new Color(0.44f, 0.27f, 0.14f);
            Color bambooCol = new Color(0.62f, 0.49f, 0.26f);
            Color sailCol = new Color(0.95f, 0.90f, 0.78f);

            // Sleek narrow dugout hull + tapered prow/stern
            SpawnLocalPart(boat.transform, "HullMid", Vector3.zero, Quaternion.identity, new Vector3(0.24f, 0.11f, 0.72f) * scale, hullCol, woodTex);
            SpawnLocalPart(boat.transform, "HullBow", new Vector3(0f, 0.02f, 0.44f) * scale, Quaternion.Euler(-14f, 0f, 0f), new Vector3(0.14f, 0.09f, 0.26f) * scale, hullCol, woodTex);
            SpawnLocalPart(boat.transform, "HullStern", new Vector3(0f, 0.02f, -0.44f) * scale, Quaternion.Euler(14f, 0f, 0f), new Vector3(0.14f, 0.09f, 0.26f) * scale, hullCol, woodTex);

            // Traditional Philippine bamboo outriggers (katig) + cross-poles
            for (int side = -1; side <= 1; side += 2)
                SpawnLocalPart(boat.transform, "Katig", new Vector3(side * 0.34f, -0.02f, 0f) * scale, Quaternion.identity, new Vector3(0.035f, 0.035f, 0.78f) * scale, bambooCol, woodTex);
            SpawnLocalPart(boat.transform, "CrossPoleF", new Vector3(0f, 0.03f,  0.18f) * scale, Quaternion.identity, new Vector3(0.68f, 0.025f, 0.03f) * scale, bambooCol, woodTex);
            SpawnLocalPart(boat.transform, "CrossPoleB", new Vector3(0f, 0.03f, -0.18f) * scale, Quaternion.identity, new Vector3(0.68f, 0.025f, 0.03f) * scale, bambooCol, woodTex);

            if (hasSail)
            {
                // Angled crab-claw / lateen mast & sail
                SpawnLocalPart(boat.transform, "Mast", new Vector3(0f, 0.38f, 0.04f) * scale, Quaternion.Euler(-8f, 0f, 0f), new Vector3(0.035f, 0.76f, 0.035f) * scale, hullCol, woodTex);
                SpawnLocalPart(boat.transform, "Boom", new Vector3(0f, 0.48f, 0.06f) * scale, Quaternion.Euler(34f, 0f, 0f), new Vector3(0.03f, 0.03f, 0.74f) * scale, bambooCol, woodTex);
                SpawnLocalPart(boat.transform, "LateenSail", new Vector3(0.03f, 0.42f, 0.04f) * scale, Quaternion.Euler(14f, 6f, 0f), new Vector3(0.025f, 0.48f, 0.56f) * scale, sailCol, clothTex);
            }
        }

        private static void SpawnLocalPart(Transform parent, string name, Vector3 localPos, Quaternion localRot, Vector3 localScale, Color col, Texture2D tex)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;
            go.GetComponent<MeshRenderer>().sharedMaterial = tex != null
                ? DangalMaterials.CreateLitTextured(col, tex, 0.14f)
                : DangalMaterials.CreateLitInstance(col);
        }

        private void BuildMiniHouse(Vector3 pos, float scale, bool isStoneBase, Texture2D woodTex, Texture2D stoneTex, Texture2D clothTex)
        {
            Color baseCol = isStoneBase ? new Color(0.74f, 0.69f, 0.58f) : new Color(0.56f, 0.41f, 0.25f);
            Color roofCol = isStoneBase ? new Color(0.58f, 0.22f, 0.15f) : new Color(0.48f, 0.34f, 0.18f);
            Color timber = new Color(0.38f, 0.25f, 0.14f);

            float yOff = isStoneBase ? 0f : 0.14f * scale;
            if (!isStoneBase)
            {
                for (int sx = -1; sx <= 1; sx += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                        CreateBox("KuboStilt", pos + new Vector3(sx * 0.24f * scale, 0.08f * scale, sz * 0.18f * scale),
                            new Vector3(0.05f, 0.18f, 0.05f) * scale, timber, woodTex);
            }

            CreateBox("HouseBase", pos + new Vector3(0f, yOff + 0.16f * scale, 0f), new Vector3(0.64f, 0.32f, 0.50f) * scale, baseCol, isStoneBase ? stoneTex : woodTex);
            if (isStoneBase)
            {
                CreateBox("HouseUpper", pos + new Vector3(0f, 0.42f * scale, 0f), new Vector3(0.74f, 0.22f, 0.58f) * scale, timber, woodTex);
                CreateBox("CapizWin", pos + new Vector3(0f, 0.43f * scale, -0.295f * scale), new Vector3(0.46f, 0.09f, 0.02f) * scale, new Color(0.95f, 0.86f, 0.56f));
            }

            // Properly pitched outward-sloping gable roof (never inverted!)
            float roofY = yOff + (isStoneBase ? 0.59f : 0.38f) * scale;
            var rL = CreateBox("RoofL", pos + new Vector3(0f, roofY, -0.15f * scale), new Vector3(0.84f, 0.05f, 0.42f) * scale, roofCol, clothTex);
            rL.transform.localRotation = Quaternion.Euler(-28f, 0f, 0f);
            var rR = CreateBox("RoofR", pos + new Vector3(0f, roofY,  0.15f * scale), new Vector3(0.84f, 0.05f, 0.42f) * scale, roofCol, clothTex);
            rR.transform.localRotation = Quaternion.Euler(28f, 0f, 0f);
            CreateBox("RoofRidge", pos + new Vector3(0f, roofY + 0.10f * scale, 0f), new Vector3(0.86f, 0.05f, 0.06f) * scale, timber, woodTex);
        }

        private void BuildCoastalPort(Vector3 shorePos, float dirZ, EnvironmentAssetCatalog cat, System.Random rng, Texture2D woodTex, Texture2D clothTex)
        {
            Color timber = new Color(0.40f, 0.26f, 0.15f);
            CreateBox("PortPierDeck", shorePos + new Vector3(0f, 0.03f, dirZ * 1.15f), new Vector3(0.68f, 0.06f, 2.35f), timber, woodTex);
            for (int p = 0; p < 4; p++)
            {
                float pz = dirZ * (0.28f + p * 0.65f);
                CreateBox($"PierPostL_{p}", shorePos + new Vector3(-0.30f, -0.06f, pz), new Vector3(0.07f, 0.36f, 0.07f), timber, woodTex);
                CreateBox($"PierPostR_{p}", shorePos + new Vector3( 0.30f, -0.06f, pz), new Vector3(0.07f, 0.36f, 0.07f), timber, woodTex);
            }
            SpawnVillageHouse(shorePos + new Vector3(-0.82f, 0.04f, -dirZ * 0.32f), 0.72f, dirZ > 0 ? 0f : 180f, isStoneBase: true, cat, rng, woodTex, DangalTextures.GetStoneTexture(), clothTex);
            if (cat != null && cat.CratePrefab != null)
                SpawnVillageProp(cat.CratePrefab, shorePos + new Vector3(0.16f, 0.06f, dirZ * 0.45f), 0.22f, 20f);
            else
                CreateBox("PortCrate", shorePos + new Vector3(0.16f, 0.11f, dirZ * 0.45f), new Vector3(0.16f, 0.14f, 0.16f), new Color(0.60f, 0.44f, 0.24f), woodTex);

            if (cat != null && cat.BoatPrefab != null)
                EnvironmentAssetCatalog.SpawnFitted(cat.BoatPrefab, _envRoot.transform, shorePos + new Vector3(0.88f, -0.10f, dirZ * 1.65f), 1.05f, dirZ > 0 ? 0f : 180f, alignBottomToY: false);
            else
                BuildHistoricalParaw(_envRoot.transform, shorePos + new Vector3(0.88f, -0.10f, dirZ * 1.65f), Quaternion.Euler(0f, dirZ > 0 ? 0f : 180f, 0f), scale: 0.78f, hasSail: true, woodTex, clothTex);
        }

        private void BuildSealineVillage(Vector3 shorePos, EnvironmentAssetCatalog cat, System.Random rng, Texture2D woodTex, Texture2D clothTex)
        {
            for (int h = -1; h <= 1; h++)
            {
                Vector3 hp = shorePos + new Vector3(h * 0.88f, 0.02f, (h % 2 == 0 ? 0.18f : -0.12f));
                SpawnVillageHouse(hp, 0.62f, rng.Next(0, 360), isStoneBase: false, cat, rng, woodTex, null, clothTex);
            }
            if (cat != null && cat.BoatPrefab != null)
                EnvironmentAssetCatalog.SpawnFitted(cat.BoatPrefab, _envRoot.transform, shorePos + new Vector3(1.50f, -0.02f, 0.35f), 0.85f, 25f, alignBottomToY: false);
            else
                BuildHistoricalParaw(_envRoot.transform, shorePos + new Vector3(1.50f, -0.02f, 0.35f), Quaternion.Euler(0f, 25f, 0f), scale: 0.58f, hasSail: false, woodTex, clothTex);
        }

        private GameObject CreateBox(string objName, Vector3 pos, Vector3 scale, Color color, Texture2D tex = null, float smoothness = 0.20f, Vector2? tiling = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(go.GetComponent<Collider>());
            go.name = objName;
            go.transform.SetParent(_envRoot.transform, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = tex != null
                ? DangalMaterials.CreateLitTextured(color, tex, smoothness, tiling)
                : DangalMaterials.CreateLitInstance(color);
            return go;
        }

        private void Update()
        {
            if (GameSessionConfig.ReduceMotion) return;
            float t = Time.time;

            if (_seaMat != null)
            {
                if (_weatherMgr == null) _weatherMgr = FindAnyObjectByType<Dangal.Weather.WeatherManager>();
                WeatherType sw = _weatherMgr != null ? _weatherMgr.CurrentWeatherType : WeatherType.Maaliwalas;
                float targetSpd = sw == WeatherType.Bagyo ? 3.2f : (sw == WeatherType.Habagat ? 2.2f : 1.2f);
                float targetAmp = sw == WeatherType.Bagyo ? 0.045f : (sw == WeatherType.Habagat ? 0.028f : 0.016f);
                float targetFoam = sw == WeatherType.Bagyo ? 0.34f : (sw == WeatherType.Habagat ? 0.24f : 0.16f);
                if (_seaMat.HasProperty("_WaveSpeed")) _seaMat.SetFloat("_WaveSpeed", targetSpd);
                if (_seaMat.HasProperty("_WaveAmp")) _seaMat.SetFloat("_WaveAmp", targetAmp);
                if (_seaMat.HasProperty("_FoamAmount")) _seaMat.SetFloat("_FoamAmount", targetFoam);
            }

            if (_weatherMgr == null) _weatherMgr = FindAnyObjectByType<Dangal.Weather.WeatherManager>();
            WeatherType w = _weatherMgr != null ? _weatherMgr.CurrentWeatherType : WeatherType.Maaliwalas;

            float windLean = w switch
            {
                WeatherType.Bagyo => 14.5f,
                WeatherType.Habagat => 8.5f,
                _ => 1.0f
            };
            float windAmp = w switch
            {
                WeatherType.Bagyo => 12.5f,
                WeatherType.Habagat => 7.2f,
                WeatherType.MakapalNaHamog => 2.0f,
                _ => 3.2f
            };
            float windFreq = w switch
            {
                WeatherType.Bagyo => 5.6f,
                WeatherType.Habagat => 4.0f,
                _ => 2.0f
            };

            // Weather-driven spatial wind gusts rippling across all perimeter trees, bushes & grass
            for (int i = 0; i < _swayingFoliage.Count; i++)
            {
                var (tr, basePos, baseRot, flex) = _swayingFoliage[i];
                if (tr == null) continue;
                float gust = Mathf.Sin(t * windFreq + basePos.x * 0.42f + basePos.z * 0.38f)
                           + 0.45f * Mathf.Sin(t * windFreq * 1.85f + basePos.x * 0.85f);
                float bendZ = (windLean + gust * windAmp) * flex;
                float bendX = (windLean * 0.35f + gust * windAmp * 0.4f) * flex;
                tr.localRotation = baseRot * Quaternion.Euler(bendX, 0f, bendZ);
            }

            // Dynamic undulating coastal sea foam (tide surge + vertical ripple)
            for (int i = 0; i < _seaFoamWaves.Count; i++)
            {
                var (tr, basePos, dir) = _seaFoamWaves[i];
                if (tr == null) continue;
                float surge = Mathf.Sin(t * 1.4f + i * 0.45f);
                tr.localPosition = basePos + dir * (surge * 0.28f) + Vector3.up * (surge * 0.025f);
            }

            for (int i = 0; i < _driftingBoats.Count; i++)
            {
                var (tr, basePos, axis, range, spd, phase) = _driftingBoats[i];
                if (tr == null) continue;
                float bob = Mathf.Sin(t * 2.1f + phase) * 0.03f;
                float roll = Mathf.Cos(t * 1.9f + phase) * 4.5f;
                if (spd <= 0.001f || range <= 0.001f)
                {
                    tr.localPosition = basePos + Vector3.up * bob;
                    tr.localRotation = Quaternion.LookRotation(axis, Vector3.up) * Quaternion.Euler(0f, 0f, roll);
                    continue;
                }
                float u = Mathf.Sin(t * spd + phase);
                tr.localPosition = basePos + axis * (u * range) + Vector3.up * bob;
                Vector3 heading = Mathf.Cos(t * spd + phase) >= 0f ? axis : -axis;
                tr.localRotation = Quaternion.LookRotation(heading, Vector3.up) * Quaternion.Euler(0f, 0f, roll);
            }

            for (int i = 0; i < _lanternLights.Count; i++)
            {
                var l = _lanternLights[i];
                if (l == null) continue;
                l.intensity = 1.5f + Mathf.Sin(t * 7.5f + i * 2.1f) * 0.22f;
            }
        }
    }
}
