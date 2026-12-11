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
                UnityEngine.Camera.main.clearFlags = CameraClearFlags.SolidColor;
                UnityEngine.Camera.main.backgroundColor = new Color(0.07f, 0.22f, 0.32f, 1f);
            }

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

            // Symmetrical 2-slot felt mats on BOTH sides of the board (separated Draw + Spent)
            float cardZoneX = Mathf.Max(12.4f, (mapRadius + 2.4f) * hexOuterRadius * 1.72f);
            CreateBox("TabletopCardMat", new Vector3(-cardZoneX, -0.225f, 0f),
                new Vector3(3.1f, 0.03f, 5.7f),
                new Color(0.24f, 0.18f, 0.14f),
                DangalTextures.GetCardMatTexture(), 0.18f, new Vector2(4f, 7f));
            CreateBox("TabletopCardMat_P2", new Vector3(cardZoneX, -0.225f, 0f),
                new Vector3(3.1f, 0.03f, 5.7f),
                new Color(0.24f, 0.18f, 0.14f),
                DangalTextures.GetCardMatTexture(), 0.18f, new Vector2(4f, 7f));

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
                        if (Mathf.Abs(tx + cardZoneX) < 2.8f && Mathf.Abs(tz) < 4.2f) continue;
                        if (Mathf.Abs(tx - cardZoneX) < 2.8f && Mathf.Abs(tz) < 3.4f) continue;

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
                if (Mathf.Abs(x + cardZoneX) < 2.2f && Mathf.Abs(z) < 4.0f) continue;
                if (Mathf.Abs(x - cardZoneX) < 2.2f && Mathf.Abs(z) < 3.2f) continue;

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
            BuildBackgroundSettlementsAndPorts(boardRadius, beachHalfX, beachHalfZ);

            // 8. Ambient & Forest-Flush Low-Poly Birds
            if (gameObject.GetComponent<WildlifeBirdController>() == null)
                gameObject.AddComponent<WildlifeBirdController>();
        }

        private void BuildBackgroundSettlementsAndPorts(float boardRadius, float beachHalfX, float beachHalfZ)
        {
            Texture2D woodTex = DangalTextures.GetWoodGrainTexture();
            Texture2D stoneTex = DangalTextures.GetStoneTexture();
            Texture2D clothTex = DangalTextures.GetCanvasClothTexture();

            // Inland Background Towns & Villages on the lush outer plateau corners
            Vector3[] townCenters =
            {
                new Vector3(-boardRadius * 1.24f, -0.24f,  boardRadius * 1.04f),
                new Vector3( boardRadius * 1.24f, -0.24f, -boardRadius * 1.04f),
                new Vector3( boardRadius * 1.18f, -0.24f,  boardRadius * 1.06f),
                new Vector3(-boardRadius * 1.18f, -0.24f, -boardRadius * 1.06f)
            };
            for (int i = 0; i < townCenters.Length; i++)
            {
                Vector3 c = townCenters[i];
                switch (i % 4)
                {
                    case 0: // Poblacion: Whitewashed Stone Simbahan (Chapel + Bell Tower) + Bahay na Bato + Plaza
                        CreateBox("BgTownPlaza_0", c + new Vector3(0f, 0.01f, 0f), new Vector3(2.4f, 0.025f, 2.0f), new Color(0.56f, 0.46f, 0.34f));
                        CreateBox("ChapelNave", c + new Vector3(-0.35f, 0.20f, 0.25f), new Vector3(0.72f, 0.40f, 0.92f), new Color(0.84f, 0.80f, 0.72f), stoneTex);
                        CreateBox("BellTower", c + new Vector3(-0.78f, 0.38f, 0.55f), new Vector3(0.30f, 0.76f, 0.30f), new Color(0.82f, 0.78f, 0.68f), stoneTex);
                        CreateBox("BellCap", c + new Vector3(-0.78f, 0.80f, 0.55f), new Vector3(0.36f, 0.10f, 0.36f), new Color(0.58f, 0.22f, 0.15f), clothTex);
                        BuildMiniHouse(c + new Vector3(0.62f, 0f, -0.22f), 0.70f, isStoneBase: true, woodTex, stoneTex, clothTex);
                        CreateBox("PlazaWall_0", c + new Vector3(0f, 0.08f, 0.94f), new Vector3(2.2f, 0.14f, 0.09f), new Color(0.54f, 0.50f, 0.44f), stoneTex);
                        break;

                    case 1: // Hacienda Estate: Grand Bahay na Bato + Timber Granary Barn + Fenced Corral
                        CreateBox("BgTownPlaza_1", c + new Vector3(0f, 0.01f, 0f), new Vector3(2.5f, 0.025f, 1.9f), new Color(0.52f, 0.42f, 0.28f));
                        BuildMiniHouse(c + new Vector3(-0.35f, 0f, 0.20f), 0.86f, isStoneBase: true, woodTex, stoneTex, clothTex);
                        BuildMiniHouse(c + new Vector3( 0.68f, 0f, 0.25f), 0.64f, isStoneBase: false, woodTex, stoneTex, clothTex);
                        CreateBox("CorralF1", c + new Vector3(0.45f, 0.07f, -0.58f), new Vector3(1.1f, 0.10f, 0.05f), new Color(0.42f, 0.28f, 0.16f), woodTex);
                        CreateBox("CorralF2", c + new Vector3(-0.10f, 0.07f, -0.30f), new Vector3(0.05f, 0.10f, 0.56f), new Color(0.42f, 0.28f, 0.16f), woodTex);
                        break;

                    case 2: // Market Barrio (Tiangge): 3 Stilt Huts + Colored Cloth Market Stalls
                        CreateBox("BgTownPlaza_2", c + new Vector3(0f, 0.01f, 0f), new Vector3(2.3f, 0.025f, 2.0f), new Color(0.58f, 0.46f, 0.30f));
                        BuildMiniHouse(c + new Vector3(-0.72f, 0f,  0.42f), 0.56f, isStoneBase: false, woodTex, stoneTex, clothTex);
                        BuildMiniHouse(c + new Vector3( 0.72f, 0f,  0.38f), 0.54f, isStoneBase: false, woodTex, stoneTex, clothTex);
                        BuildMiniHouse(c + new Vector3( 0.05f, 0f, -0.55f), 0.52f, isStoneBase: false, woodTex, stoneTex, clothTex);
                        // Tiangge market awnings (crimson & ochre cloth canopies)
                        CreateBox("Stall1", c + new Vector3(-0.28f, 0.18f, 0.04f), new Vector3(0.42f, 0.04f, 0.30f), new Color(0.72f, 0.22f, 0.18f), clothTex);
                        CreateBox("Stall2", c + new Vector3( 0.30f, 0.18f, -0.02f), new Vector3(0.42f, 0.04f, 0.30f), new Color(0.84f, 0.64f, 0.22f), clothTex);
                        break;

                    default: // Hillside Sitio Outpost: Bamboo Watchtower + 2 Stilt Huts + Palisade
                        CreateBox("BgTownPlaza_3", c + new Vector3(0f, 0.01f, 0f), new Vector3(2.0f, 0.025f, 1.8f), new Color(0.50f, 0.40f, 0.28f));
                        CreateBox("SitioTower", c + new Vector3(0.52f, 0.32f, 0.35f), new Vector3(0.24f, 0.64f, 0.24f), new Color(0.46f, 0.32f, 0.18f), woodTex);
                        CreateBox("SitioTowerRoof", c + new Vector3(0.52f, 0.68f, 0.35f), new Vector3(0.36f, 0.08f, 0.36f), new Color(0.50f, 0.36f, 0.18f), clothTex);
                        BuildMiniHouse(c + new Vector3(-0.46f, 0f,  0.18f), 0.58f, isStoneBase: false, woodTex, stoneTex, clothTex);
                        BuildMiniHouse(c + new Vector3(-0.18f, 0f, -0.52f), 0.52f, isStoneBase: false, woodTex, stoneTex, clothTex);
                        CreateBox("SitioFence", c + new Vector3(0f, 0.08f, 0.82f), new Vector3(1.8f, 0.14f, 0.06f), new Color(0.44f, 0.30f, 0.16f), woodTex);
                        break;
                }
            }

            // Coastal Ports / Wooden Piers & Docked Boats jutting into the ocean (+Z and -Z shorelines)
            BuildCoastalPort(new Vector3(-boardRadius * 0.42f, -0.66f,  beachHalfZ - 0.1f), dirZ:  1f, woodTex, clothTex);
            BuildCoastalPort(new Vector3( boardRadius * 0.45f, -0.66f, -beachHalfZ + 0.1f), dirZ: -1f, woodTex, clothTex);

            // Sealine Stilt Fishing Villages along the sandy beach edges
            BuildSealineVillage(new Vector3( boardRadius * 0.65f, -0.66f,  beachHalfZ - 0.45f), woodTex, clothTex);
            BuildSealineVillage(new Vector3(-boardRadius * 0.68f, -0.66f, -beachHalfZ + 0.45f), woodTex, clothTex);

            // Drifting low-poly sailboats & coastal bangkas across the background sea
            BuildDriftingCoastalBoats(beachHalfX, beachHalfZ, woodTex, clothTex);
        }

        private void BuildDriftingCoastalBoats(float beachHalfX, float beachHalfZ, Texture2D woodTex, Texture2D clothTex)
        {
            (Vector3 pos, Vector3 axis, float range, float spd, bool hasSail)[] boatSpecs =
            {
                (new Vector3( 0.0f, -0.76f,  beachHalfZ + 3.2f), Vector3.right,   8.5f, 0.20f, true),
                (new Vector3(-6.5f, -0.76f,  beachHalfZ + 5.0f), Vector3.right,   6.0f, 0.16f, false),
                (new Vector3( 5.5f, -0.76f, -beachHalfZ - 3.4f), Vector3.right,   7.5f, 0.18f, true),
                (new Vector3(-5.0f, -0.76f, -beachHalfZ - 5.2f), Vector3.right,   6.5f, 0.15f, false),
                (new Vector3( beachHalfX + 3.4f, -0.76f,  2.5f), Vector3.forward, 6.5f, 0.17f, true),
                (new Vector3(-beachHalfX - 3.4f, -0.76f, -2.5f), Vector3.forward, 6.5f, 0.16f, true),
                (new Vector3( beachHalfX + 5.2f, -0.76f, -5.0f), Vector3.forward, 5.5f, 0.14f, false)
            };

            for (int i = 0; i < boatSpecs.Length; i++)
            {
                var (pos, axis, range, spd, hasSail) = boatSpecs[i];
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

        private void BuildCoastalPort(Vector3 shorePos, float dirZ, Texture2D woodTex, Texture2D clothTex)
        {
            Color timber = new Color(0.40f, 0.26f, 0.15f);
            CreateBox("PortPierDeck", shorePos + new Vector3(0f, 0.03f, dirZ * 1.15f), new Vector3(0.68f, 0.06f, 2.35f), timber, woodTex);
            for (int p = 0; p < 4; p++)
            {
                float pz = dirZ * (0.28f + p * 0.65f);
                CreateBox($"PierPostL_{p}", shorePos + new Vector3(-0.30f, -0.06f, pz), new Vector3(0.07f, 0.36f, 0.07f), timber, woodTex);
                CreateBox($"PierPostR_{p}", shorePos + new Vector3( 0.30f, -0.06f, pz), new Vector3(0.07f, 0.36f, 0.07f), timber, woodTex);
            }
            BuildMiniHouse(shorePos + new Vector3(-0.82f, 0.04f, -dirZ * 0.32f), 0.62f, isStoneBase: true, woodTex, DangalTextures.GetStoneTexture(), clothTex);
            CreateBox("PortCrate", shorePos + new Vector3(0.16f, 0.11f, dirZ * 0.45f), new Vector3(0.16f, 0.14f, 0.16f), new Color(0.60f, 0.44f, 0.24f), woodTex);
            BuildHistoricalParaw(_envRoot.transform, shorePos + new Vector3(0.88f, -0.10f, dirZ * 1.65f), Quaternion.Euler(0f, dirZ > 0 ? 0f : 180f, 0f), scale: 0.78f, hasSail: true, woodTex, clothTex);
        }

        private void BuildSealineVillage(Vector3 shorePos, Texture2D woodTex, Texture2D clothTex)
        {
            for (int h = -1; h <= 1; h++)
            {
                Vector3 hp = shorePos + new Vector3(h * 0.88f, 0.02f, (h % 2 == 0 ? 0.18f : -0.12f));
                BuildMiniHouse(hp, 0.52f, isStoneBase: false, woodTex, null, clothTex);
            }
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
                float u = Mathf.Sin(t * spd + phase);
                float bob = Mathf.Sin(t * 2.1f + phase) * 0.03f;
                float roll = Mathf.Cos(t * 1.9f + phase) * 4.5f;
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
