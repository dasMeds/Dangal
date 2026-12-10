using System.Collections.Generic;
using UnityEngine;
using Dangal.Core;

namespace Dangal.Grid
{
    public enum TileHighlightState
    {
        None,
        Selected,
        MoveRange,
        AttackRange,
        DeployRange,
        UtilityRange,
        Hover
    }

    public enum BaryoVariant
    {
        BarrioTier1,
        PuebloTier2,
        PoblacionTier3,
        Waterside,
        Puerto
    }

    /// <summary>
    /// Represents a single 3D hexagonal battlefield tile, its terrain, tactical features, and visual state.
    /// </summary>
    public class HexTile : MonoBehaviour
    {
        public HexCoord Coord { get; private set; }
        public TerrainType Terrain { get; private set; }
        public TerrainType OriginalTerrain { get; private set; }
        public Faction OwnerFaction { get; private set; } = Faction.Neutral;
        public Faction RoundStartOwner { get; private set; } = Faction.Neutral;
        public BaryoVariant BaryoStyle { get; private set; } = BaryoVariant.BarrioTier1;
        private GameObject _kampamentoObj;

        // Tactical overlays
        public bool HasTrench { get; private set; }
        public Faction TrenchOwner { get; private set; }
        public bool HasBridge { get; private set; }
        public bool HasTrap { get; private set; }
        public Faction TrapOwner { get; private set; }
        public bool HasPoisonedWell { get; private set; }
        public Faction PoisonOwner { get; private set; }

        public float SurfaceHeight { get; private set; }
        public float OuterRadius { get; private set; }

        private MeshFilter _meshFilter;
        private MeshRenderer _meshRenderer;
        private MeshCollider _meshCollider;
        private GameObject _highlightObj;
        private MeshRenderer _highlightRenderer;
        private GameObject _propsRoot;
        private GameObject _baryoFlagObj;
        private MeshRenderer _baryoFlagRenderer;
        private readonly List<MeshRenderer> _baryoFlagRenderers = new List<MeshRenderer>();
        private readonly List<Transform> _flagSegments = new List<Transform>();
        private readonly List<Transform> _hqFlagSegments = new List<Transform>();
        private GameObject _trenchObj;
        private GameObject _bridgeObj;
        private GameObject _trapObj;
        private GameObject _waterPlane;

        private Material _tileMat;
        private readonly System.Collections.Generic.List<(Transform tr, Quaternion baseRot, float flex)> _swayingProps = new System.Collections.Generic.List<(Transform, Quaternion, float)>();
        private float _waterPhase;
        private float _waterSpeed = 1.4f;
        private WeatherType _currentWeather = WeatherType.Maaliwalas;
        private float _flagBounceTimer;

        public void Initialize(HexCoord coord, TerrainType terrain, float outerRadius, Material baseMat, Shader urpLitShader)
        {
            Coord = coord;
            Terrain = terrain;
            OriginalTerrain = terrain;
            OuterRadius = outerRadius;
            _tileMat = new Material(baseMat);

            _meshFilter = gameObject.AddComponent<MeshFilter>();
            _meshRenderer = gameObject.AddComponent<MeshRenderer>();
            _meshCollider = gameObject.AddComponent<MeshCollider>();

            // Highlight ring
            _highlightObj = new GameObject("HighlightRing");
            _highlightObj.transform.SetParent(transform, false);
            var hFilter = _highlightObj.AddComponent<MeshFilter>();
            hFilter.sharedMesh = HexMeshGenerator.CreateHexRingMesh(outerRadius * 0.66f, outerRadius * 0.96f, 0.04f);
            _highlightRenderer = _highlightObj.AddComponent<MeshRenderer>();
            var hMat = DangalMaterials.CreateUnlitInstance(Color.clear);
            _highlightRenderer.sharedMaterial = hMat;
            _highlightObj.SetActive(false);

            _propsRoot = new GameObject("TerrainProps");
            _propsRoot.transform.SetParent(transform, false);

            RebuildTerrainVisuals(urpLitShader);
        }

        public void SetTerrain(TerrainType newTerrain, Shader urpLitShader)
        {
            Terrain = newTerrain;
            if (newTerrain == TerrainType.Wasteland)
            {
                OwnerFaction = Faction.Neutral;
                HasTrench = false;
                if (_trenchObj != null) _trenchObj.SetActive(false);
                if (_baryoFlagObj != null) _baryoFlagObj.SetActive(false);
            }
            RebuildTerrainVisuals(urpLitShader);
        }

        public void SetOwner(Faction faction)
        {
            if (OwnerFaction != faction)
                _flagBounceTimer = 0.45f;
            OwnerFaction = faction;
            UpdateBaryoFlagVisual();
        }

        public void SetWeatherVisualState(WeatherType weather)
        {
            _currentWeather = weather;
            if (_tileMat != null && Terrain == TerrainType.Kapatagan)
            {
                Color c = weather == WeatherType.Bagyo
                    ? new Color(0.38f, 0.54f, 0.26f) // Slightly darker damp green during Bagyo
                    : new Color(0.50f, 0.68f, 0.32f);
                _tileMat.color = c;
                if (_tileMat.HasProperty("_BaseColor")) _tileMat.SetColor("_BaseColor", c);
            }

            if (_waterPlane != null)
            {
                _waterSpeed = weather switch
                {
                    WeatherType.Bagyo => 3.2f,
                    WeatherType.Habagat => 2.6f,
                    _ => 1.4f
                };
                var mr = _waterPlane.GetComponent<MeshRenderer>();
                if (mr != null && mr.sharedMaterial != null)
                {
                    var m = mr.sharedMaterial;
                    if (m.HasProperty("_WaveSpeed")) m.SetFloat("_WaveSpeed", weather == WeatherType.Bagyo ? 2.8f : (weather == WeatherType.Habagat ? 1.9f : 1.0f));
                    if (m.HasProperty("_WaveAmp")) m.SetFloat("_WaveAmp", weather == WeatherType.Bagyo ? 0.022f : (weather == WeatherType.Habagat ? 0.014f : 0.007f));
                    if (m.HasProperty("_FoamAmount")) m.SetFloat("_FoamAmount", weather == WeatherType.Bagyo ? 0.30f : (weather == WeatherType.Habagat ? 0.22f : 0.14f));
                    if (m.HasProperty("_ShallowColor"))
                        m.SetColor("_ShallowColor", weather == WeatherType.Bagyo ? new Color(0.14f, 0.44f, 0.62f, 1f) : new Color(0.18f, 0.58f, 0.78f, 1f));
                }
            }
        }

        public void SnapshotRoundStartOwner()
        {
            RoundStartOwner = OwnerFaction;
        }

        public void SetTrench(bool active, Faction owner = Faction.Neutral)
        {
            HasTrench = active;
            TrenchOwner = active ? owner : Faction.Neutral;
            if (_trenchObj != null) _trenchObj.SetActive(active);
        }

        public void SetBridge(bool active)
        {
            HasBridge = active;
            if (_bridgeObj != null) _bridgeObj.SetActive(active);
        }

        public void SetTrap(bool active, Faction owner = Faction.Neutral)
        {
            HasTrap = active;
            TrapOwner = active ? owner : Faction.Neutral;
            UpdateTrapVisibility(Faction.Player1);
        }

        public void UpdateTrapVisibility(Faction viewingFaction)
        {
            if (_trapObj != null)
            {
                // Trap is hidden from opponents before discovery
                _trapObj.SetActive(HasTrap && TrapOwner == viewingFaction);
            }
        }

        public void SetPoisonedWell(bool active, Faction owner = Faction.Neutral)
        {
            HasPoisonedWell = active;
            PoisonOwner = active ? owner : Faction.Neutral;
        }

        public void SetHighlight(TileHighlightState state)
        {
            if (state == TileHighlightState.None)
            {
                _highlightObj.SetActive(false);
                return;
            }

            _highlightObj.SetActive(true);
            Color c = state switch
            {
                TileHighlightState.Selected => new Color(1f, 0.85f, 0.2f, 0.95f),
                TileHighlightState.MoveRange => new Color(0.25f, 0.78f, 0.95f, 0.85f),
                TileHighlightState.AttackRange => new Color(0.92f, 0.25f, 0.22f, 0.9f),
                TileHighlightState.DeployRange => new Color(0.3f, 0.88f, 0.45f, 0.88f),
                TileHighlightState.UtilityRange => new Color(0.95f, 0.62f, 0.18f, 0.88f),
                TileHighlightState.Hover => new Color(1f, 1f, 1f, 0.55f),
                _ => Color.clear
            };
            _highlightRenderer.sharedMaterial.color = c;
        }

        public Vector3 GetUnitAnchorPosition()
        {
            return transform.position + new Vector3(0f, SurfaceHeight + 0.05f, 0f);
        }

        private void Update()
        {
            if (_waterPlane != null && _waterPlane.activeSelf)
            {
                _waterPhase += Time.deltaTime * _waterSpeed;
                float amp = _currentWeather == WeatherType.Bagyo ? 0.012f : 0.005f;
                float baseLift = _currentWeather == WeatherType.Bagyo ? 0.045f : 0.032f;
                float y = SurfaceHeight + baseLift + Mathf.Sin(_waterPhase + Coord.q) * amp;
                Vector3 p = _waterPlane.transform.localPosition;
                p.y = y;
                _waterPlane.transform.localPosition = p;
            }

            if (_flagBounceTimer > 0f && _baryoFlagObj != null)
            {
                _flagBounceTimer -= Time.deltaTime;
                float s = 1f + Mathf.Sin(Mathf.Clamp01(_flagBounceTimer / 0.45f) * Mathf.PI) * 0.45f;
                _baryoFlagObj.transform.localScale = new Vector3(s, s, s);
            }

            AnimateFlagSegments(_flagSegments);
            AnimateFlagSegments(_hqFlagSegments);

            if (_swayingProps.Count > 0 && !GameSessionConfig.ReduceMotion)
            {
                float windLean = _currentWeather switch
                {
                    WeatherType.Bagyo => 13f,
                    WeatherType.Habagat => 7.5f,
                    _ => 0.8f
                };
                float windAmp = _currentWeather switch
                {
                    WeatherType.Bagyo => 11.5f,
                    WeatherType.Habagat => 6.5f,
                    WeatherType.MakapalNaHamog => 1.8f,
                    _ => 2.8f
                };
                float windFreq = _currentWeather switch
                {
                    WeatherType.Bagyo => 5.4f,
                    WeatherType.Habagat => 3.8f,
                    _ => 1.9f
                };
                float t = Time.time;
                for (int i = 0; i < _swayingProps.Count; i++)
                {
                    var (tr, baseRot, flex) = _swayingProps[i];
                    if (tr == null) continue;
                    Vector3 wp = tr.position;
                    float gust = Mathf.Sin(t * windFreq + wp.x * 0.55f + wp.z * 0.45f)
                               + 0.45f * Mathf.Sin(t * windFreq * 1.9f + wp.x * 0.9f);
                    float bendZ = (windLean + gust * windAmp) * flex;
                    float bendX = (windLean * 0.35f + gust * windAmp * 0.4f) * flex;
                    tr.localRotation = baseRot * Quaternion.Euler(bendX, 0f, bendZ);
                }
            }
        }

        private void RebuildTerrainVisuals(Shader urpLitShader)
        {
            foreach (Transform child in _propsRoot.transform)
                Destroy(child.gameObject);
            _swayingProps.Clear();

            _waterPlane = null;
            _baryoFlagObj = null;
            _baryoFlagRenderers.Clear();
            _flagSegments.Clear();
            _hqFlagSegments.Clear();

            float height = Terrain switch
            {
                TerrainType.Burol => 0.58f,
                TerrainType.Ilog => 0.06f,
                TerrainType.Kasukalan => 0.22f,
                TerrainType.Baryo => 0.22f,
                TerrainType.Wasteland => 0.14f,
                _ => 0.18f // Kapatagan
            };
            SurfaceHeight = height;

            Mesh hexMesh = HexMeshGenerator.CreateHexPrismMesh(OuterRadius * 0.985f, height);
            _meshFilter.sharedMesh = hexMesh;
            _meshCollider.sharedMesh = hexMesh;

            Color baseColor = Terrain switch
            {
                TerrainType.Kapatagan => new Color(0.50f, 0.68f, 0.32f),
                TerrainType.Burol => new Color(0.46f, 0.54f, 0.34f),     // Distinct grassy-olive highland hill
                TerrainType.Kasukalan => new Color(0.20f, 0.42f, 0.22f),
                TerrainType.Ilog => new Color(0.42f, 0.36f, 0.28f), // Natural earthen/sandy riverbank rim
                TerrainType.Baryo => new Color(0.72f, 0.56f, 0.38f),     // Warm terracotta village earth
                TerrainType.Wasteland => new Color(0.32f, 0.26f, 0.24f),
                _ => Color.gray
            };

            Texture2D terrainTex = DangalTextures.GetTerrainTexture(Terrain);
            _tileMat.color = baseColor;
            if (_tileMat.HasProperty("_BaseColor")) _tileMat.SetColor("_BaseColor", baseColor);
            _tileMat.mainTexture = terrainTex;
            if (_tileMat.HasProperty("_BaseMap")) _tileMat.SetTexture("_BaseMap", terrainTex);
            if (_tileMat.HasProperty("_Smoothness")) _tileMat.SetFloat("_Smoothness", Terrain == TerrainType.Ilog ? 0.45f : 0.14f);
            _meshRenderer.sharedMaterial = _tileMat;

            _highlightObj.transform.localPosition = new Vector3(0f, SurfaceHeight, 0f);

            BuildTerrainProps(urpLitShader);
            BuildOverlayProps(urpLitShader);
        }

        private void BuildTerrainProps(Shader shader)
        {
            var rng = new System.Random(Coord.q * 73856093 ^ Coord.r * 19349663);

            var cat = EnvironmentAssetCatalog.Load();
            switch (Terrain)
            {
                case TerrainType.Kapatagan:
                    // Lush plains with rich low-poly grass & wildflower tufts
                    for (int i = 0; i < 5; i++)
                    {
                        Vector3 pos = RandomOffset(rng, 0.56f, SurfaceHeight);
                        if (cat != null && cat.Grasses.Count > 0)
                        {
                            var gPrefab = (i == 0 && cat.Flowers.Count > 0 && rng.Next(2) == 0)
                                ? cat.Flowers[rng.Next(cat.Flowers.Count)]
                                : cat.Grasses[rng.Next(cat.Grasses.Count)];
                            var gObj = EnvironmentAssetCatalog.SpawnFitted(gPrefab, _propsRoot.transform, pos, 0.24f, rng.Next(0, 360));
                            if (gObj != null) _swayingProps.Add((gObj.transform, gObj.transform.localRotation, 1.15f));
                        }
                        else
                        {
                            var tuft = CreatePropCube("CogonTuft", new Vector3(0.08f, 0.10f, 0.08f),
                                new Color(0.42f, 0.60f, 0.25f), shader, null, DangalTextures.GetFoliageTexture());
                            tuft.transform.localPosition = pos + new Vector3(0f, 0.05f, 0f);
                            tuft.transform.localRotation = Quaternion.Euler(0, rng.Next(0, 360), 0);
                        }
                    }
                    break;

                case TerrainType.Burol:
                    // Distinct rocky highland hill: clustered stylized boulders + highland bushes & grass
                    for (int i = 0; i < 4; i++)
                    {
                        float ang = (i * 90f + rng.Next(-20, 20)) * Mathf.Deg2Rad;
                        float r = 0.34f + (float)rng.NextDouble() * 0.20f;
                        Vector3 pos = new Vector3(Mathf.Cos(ang) * r, SurfaceHeight, Mathf.Sin(ang) * r);
                        float targetSize = 0.28f + (float)rng.NextDouble() * 0.16f;
                        if (cat != null && cat.Rocks.Count > 0)
                        {
                            EnvironmentAssetCatalog.SpawnFitted(cat.Rocks[rng.Next(cat.Rocks.Count)], _propsRoot.transform, pos, targetSize, rng.Next(0, 360));
                        }
                        else
                        {
                            var rock = CreatePropSphere("LimestoneRock", new Vector3(targetSize, targetSize * 0.65f, targetSize * 0.85f),
                                new Color(0.58f, 0.54f, 0.48f), shader, null, DangalTextures.GetStoneTexture());
                            rock.transform.localPosition = pos + new Vector3(0f, targetSize * 0.25f, 0f);
                        }
                    }
                    if (cat != null && cat.Bushes.Count > 0)
                    {
                        for (int b = 0; b < 2; b++)
                        {
                            var bObj = EnvironmentAssetCatalog.SpawnFitted(cat.Bushes[rng.Next(cat.Bushes.Count)], _propsRoot.transform, RandomOffset(rng, 0.48f, SurfaceHeight), 0.24f, rng.Next(0, 360));
                            if (bObj != null) _swayingProps.Add((bObj.transform, bObj.transform.localRotation, 0.85f));
                        }
                    }
                    break;

                case TerrainType.Kasukalan:
                    // Dense perimeter forest (6 trees + 3 bushes) keeping center clear for units
                    for (int i = 0; i < 6; i++)
                    {
                        float angle = (i * 60f + rng.Next(-14, 14)) * Mathf.Deg2Rad;
                        float dist = 0.52f + (float)rng.NextDouble() * 0.16f;
                        Vector3 pos = new Vector3(Mathf.Cos(angle) * dist, SurfaceHeight, Mathf.Sin(angle) * dist);
                        if (cat != null && cat.Trees.Count > 0)
                        {
                            var tObj = EnvironmentAssetCatalog.SpawnFitted(cat.Trees[rng.Next(cat.Trees.Count)], _propsRoot.transform, pos, 0.58f + (float)rng.NextDouble() * 0.16f, rng.Next(0, 360));
                            if (tObj != null) _swayingProps.Add((tObj.transform, tObj.transform.localRotation, 0.72f));
                        }
                        else
                        {
                            var tree = new GameObject($"JungleTree_{i}");
                            tree.transform.SetParent(_propsRoot.transform, false);
                            tree.transform.localPosition = pos;
                            var trunk = CreatePropCube("Trunk", new Vector3(0.07f, 0.34f, 0.07f),
                                new Color(0.40f, 0.27f, 0.16f), shader, tree.transform, DangalTextures.GetWoodGrainTexture());
                            trunk.transform.localPosition = new Vector3(0, 0.17f, 0);
                            var canopy = CreatePropSphere("Canopy", new Vector3(0.30f, 0.22f, 0.30f),
                                new Color(0.16f, 0.42f, 0.19f), shader, tree.transform, DangalTextures.GetFoliageTexture());
                            canopy.transform.localPosition = new Vector3(0, 0.36f, 0);
                        }
                    }
                    if (cat != null && cat.Bushes.Count > 0)
                    {
                        for (int b = 0; b < 3; b++)
                        {
                            float ang = (b * 120f + 30f) * Mathf.Deg2Rad;
                            var bObj = EnvironmentAssetCatalog.SpawnFitted(cat.Bushes[rng.Next(cat.Bushes.Count)], _propsRoot.transform,
                                new Vector3(Mathf.Cos(ang) * 0.48f, SurfaceHeight, Mathf.Sin(ang) * 0.48f), 0.26f, rng.Next(0, 360));
                            if (bObj != null) _swayingProps.Add((bObj.transform, bObj.transform.localRotation, 0.90f));
                        }
                    }
                    break;

                case TerrainType.Ilog:
                    // Hexagonal River Water using orthographic-safe Dangal/OrthoWater shader
                    _waterPlane = new GameObject("RiverWater");
                    _waterPlane.transform.SetParent(_propsRoot.transform, false);
                    _waterPlane.transform.localPosition = new Vector3(0, SurfaceHeight + 0.025f, 0);
                    var rFilter = _waterPlane.AddComponent<MeshFilter>();
                    rFilter.sharedMesh = HexMeshGenerator.CreateHexWaterCapMesh(OuterRadius * 1.006f);
                    var rMr = _waterPlane.AddComponent<MeshRenderer>();
                    rMr.sharedMaterial = DangalMaterials.CreateOrthoWater(isRiver: true);

                    // Natural riverbank boulders & pebbles along the edges
                    for (int s = 0; s < 4; s++)
                    {
                        float ang = (s * 90f + rng.Next(-25, 25)) * Mathf.Deg2Rad;
                        float rad = 0.62f + (float)rng.NextDouble() * 0.18f;
                        Vector3 spos = new Vector3(Mathf.Cos(ang) * rad, SurfaceHeight + 0.01f, Mathf.Sin(ang) * rad);
                        if (cat != null && cat.Rocks.Count > 0)
                            EnvironmentAssetCatalog.SpawnFitted(cat.Rocks[rng.Next(cat.Rocks.Count)], _propsRoot.transform, spos, 0.14f + (float)rng.NextDouble() * 0.08f, rng.Next(0, 360));
                    }

                    // Swaying river reeds along the bank
                    for (int r = 0; r < 5; r++)
                    {
                        float ang = (r * 72f + rng.Next(-20, 20)) * Mathf.Deg2Rad;
                        float rad = 0.68f + (float)rng.NextDouble() * 0.12f;
                        var reed = CreatePropCube($"RiverReed_{r}", new Vector3(0.025f, 0.18f + (float)rng.NextDouble() * 0.10f, 0.025f),
                            new Color(0.28f, 0.50f, 0.22f), shader);
                        reed.transform.localPosition = new Vector3(Mathf.Cos(ang) * rad, SurfaceHeight + 0.08f, Mathf.Sin(ang) * rad);
                        reed.transform.localRotation = Quaternion.Euler(rng.Next(-8, 8), rng.Next(0, 360), rng.Next(-8, 8));
                        _swayingProps.Add((reed.transform, reed.transform.localRotation, 1.3f));
                    }

                    // Floating lily pads on the river surface
                    for (int lp = 0; lp < 3; lp++)
                    {
                        Vector3 lpos = RandomOffset(rng, 0.45f, SurfaceHeight + 0.032f);
                        var pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        DestroyImmediate(pad.GetComponent<Collider>());
                        pad.name = $"LilyPad_{lp}";
                        pad.transform.SetParent(_propsRoot.transform, false);
                        pad.transform.localPosition = lpos;
                        pad.transform.localScale = new Vector3(0.11f, 0.008f, 0.11f);
                        var lmr = pad.GetComponent<MeshRenderer>();
                        lmr.sharedMaterial = DangalMaterials.CreateLitInstance(new Color(0.24f, 0.52f, 0.22f));
                    }
                    break;

                case TerrainType.Baryo:
                    BuildTieredBaryoProps(shader, rng);
                    break;

                case TerrainType.Wasteland:
                    for (int i = 0; i < 3; i++)
                    {
                        var stump = CreatePropCube("CharredStump", new Vector3(0.08f, 0.16f, 0.08f),
                            new Color(0.18f, 0.15f, 0.14f), shader, null, DangalTextures.GetWoodGrainTexture());
                        stump.transform.localPosition = RandomOffset(rng, 0.42f, SurfaceHeight + 0.07f);
                    }
                    break;
            }
        }

        private void BuildOverlayProps(Shader shader)
        {
            // Trench visual
            _trenchObj = CreatePropCube("TrenchMarker", new Vector3(0.95f, 0.10f, 0.16f),
                new Color(0.46f, 0.34f, 0.22f), shader, null, DangalTextures.GetWoodGrainTexture());
            _trenchObj.transform.localPosition = new Vector3(0, SurfaceHeight + 0.05f, -0.45f);
            _trenchObj.SetActive(HasTrench);

            // Bridge visual
            var catOverlay = EnvironmentAssetCatalog.Load();
            if (catOverlay != null && catOverlay.BridgePrefab != null)
            {
                _bridgeObj = EnvironmentAssetCatalog.SpawnFitted(catOverlay.BridgePrefab, _propsRoot.transform, new Vector3(0, SurfaceHeight + 0.02f, 0), 1.05f, 0f);
                _bridgeObj.name = "BridgeMarker";
            }
            else
            {
                _bridgeObj = CreatePropCube("BridgeMarker", new Vector3(1.1f, 0.07f, 0.42f),
                    new Color(0.65f, 0.44f, 0.24f), shader, null, DangalTextures.GetWoodGrainTexture());
                _bridgeObj.transform.localPosition = new Vector3(0, SurfaceHeight + 0.06f, 0);
            }
            _bridgeObj.SetActive(HasBridge);

            // Custom 3D Filipino Balatik spring-spear trap model (hidden unless owner)
            _trapObj = new GameObject("BalatikTrap");
            _trapObj.transform.SetParent(_propsRoot.transform, false);
            _trapObj.transform.localPosition = new Vector3(0.32f, SurfaceHeight, 0.32f);
            var stakeL = CreatePropCube("TrapStakeL", new Vector3(0.035f, 0.22f, 0.035f),
                new Color(0.46f, 0.32f, 0.16f), shader, _trapObj.transform, DangalTextures.GetWoodGrainTexture());
            stakeL.transform.localPosition = new Vector3(-0.06f, 0.09f, 0f);
            stakeL.transform.localRotation = Quaternion.Euler(0, 0, -24f);
            var stakeR = CreatePropCube("TrapStakeR", new Vector3(0.035f, 0.22f, 0.035f),
                new Color(0.46f, 0.32f, 0.16f), shader, _trapObj.transform, DangalTextures.GetWoodGrainTexture());
            stakeR.transform.localPosition = new Vector3(0.06f, 0.09f, 0f);
            stakeR.transform.localRotation = Quaternion.Euler(0, 0, 24f);
            var bowArc = CreatePropCube("TrapBow", new Vector3(0.28f, 0.025f, 0.025f),
                new Color(0.56f, 0.42f, 0.20f), shader, _trapObj.transform, DangalTextures.GetWoodGrainTexture());
            bowArc.transform.localPosition = new Vector3(0f, 0.12f, -0.05f);
            var spear = CreatePropCube("TrapSpear", new Vector3(0.03f, 0.03f, 0.34f),
                new Color(0.68f, 0.56f, 0.28f), shader, _trapObj.transform, DangalTextures.GetWoodGrainTexture());
            spear.transform.localPosition = new Vector3(0f, 0.13f, 0.04f);
            var tip = CreatePropCube("TrapSpearTip", new Vector3(0.045f, 0.045f, 0.08f),
                new Color(0.86f, 0.24f, 0.16f), shader, _trapObj.transform);
            tip.transform.localPosition = new Vector3(0f, 0.13f, 0.22f);
            _trapObj.SetActive(false);
        }

        public void SetBaryoVariant(BaryoVariant variant)
        {
            BaryoStyle = variant;
            if (Terrain == TerrainType.Baryo && _propsRoot != null)
                BuildTerrainProps(DangalMaterials.GetLitTemplate().shader);
        }

        private void BuildTieredBaryoProps(Shader shader, System.Random rng)
        {
            // Deterministic default tier if not explicitly set to Waterside/Puerto
            if (BaryoStyle == BaryoVariant.BarrioTier1)
            {
                int roll = rng.Next(100);
                if (roll < 50) BaryoStyle = BaryoVariant.BarrioTier1;
                else if (roll < 82) BaryoStyle = BaryoVariant.PuebloTier2;
                else BaryoStyle = BaryoVariant.PoblacionTier3;
            }

            switch (BaryoStyle)
            {
                case BaryoVariant.PuebloTier2:
                    BuildBahayKubo(shader, new Vector3(-0.34f, SurfaceHeight, 0.28f), 1.0f);
                    BuildBahayKubo(shader, new Vector3(0.26f, SurfaceHeight, 0.34f), 0.85f);
                    var plaza = CreatePropCube("StonePlaza", new Vector3(0.55f, 0.04f, 0.40f),
                        new Color(0.58f, 0.55f, 0.48f), shader);
                    plaza.transform.localPosition = new Vector3(-0.04f, SurfaceHeight + 0.02f, -0.05f);
                    break;

                case BaryoVariant.PoblacionTier3:
                    // Colonial Bahay na Bato / Municipio (adobe stone base, timber upper floor, pitched terracotta roof, bell tower)
                    var adobeBase = CreatePropCube("AdobeBase", new Vector3(0.36f, 0.14f, 0.42f),
                        new Color(0.76f, 0.72f, 0.64f), shader, null, DangalTextures.GetStoneTexture());
                    adobeBase.transform.localPosition = new Vector3(-0.26f, SurfaceHeight + 0.07f, 0.18f);
                    var upperTimber = CreatePropCube("TimberUpper", new Vector3(0.39f, 0.15f, 0.45f),
                        new Color(0.46f, 0.30f, 0.18f), shader, null, DangalTextures.GetWoodGrainTexture());
                    upperTimber.transform.localPosition = new Vector3(-0.26f, SurfaceHeight + 0.21f, 0.18f);
                    var capizWin = CreatePropCube("CapizWindow", new Vector3(0.24f, 0.07f, 0.465f),
                        new Color(0.95f, 0.84f, 0.52f), shader);
                    capizWin.transform.localPosition = new Vector3(-0.26f, SurfaceHeight + 0.22f, 0.18f);
                    CreatePitchedRoofProp("MunicipioRoof", _propsRoot.transform, new Vector3(-0.26f, SurfaceHeight + 0.28f, 0.18f),
                        0.46f, 0.15f, 0.52f, new Color(0.66f, 0.24f, 0.16f), DangalTextures.GetWoodGrainTexture());

                    var bellTower = CreatePropCube("BellTower", new Vector3(0.15f, 0.40f, 0.15f),
                        new Color(0.84f, 0.79f, 0.69f), shader, null, DangalTextures.GetStoneTexture());
                    bellTower.transform.localPosition = new Vector3(-0.08f, SurfaceHeight + 0.20f, 0.36f);
                    CreatePitchedRoofProp("BellCupola", _propsRoot.transform, new Vector3(-0.08f, SurfaceHeight + 0.40f, 0.36f),
                        0.20f, 0.12f, 0.20f, new Color(0.66f, 0.24f, 0.16f), DangalTextures.GetWoodGrainTexture());
                    BuildBahayKubo(shader, new Vector3(0.26f, SurfaceHeight, 0.24f), 0.92f);
                    break;

                case BaryoVariant.Waterside:
                    BuildBahayKubo(shader, new Vector3(-0.28f, SurfaceHeight + 0.08f, 0.24f), 0.95f);
                    var dock = CreatePropCube("TimberDock", new Vector3(0.42f, 0.05f, 0.22f),
                        new Color(0.42f, 0.28f, 0.16f), shader);
                    dock.transform.localPosition = new Vector3(0.18f, SurfaceHeight + 0.03f, -0.22f);
                    break;

                case BaryoVariant.Puerto:
                    var pier = CreatePropCube("StonePier", new Vector3(0.64f, 0.09f, 0.32f),
                        new Color(0.46f, 0.45f, 0.42f), shader);
                    pier.transform.localPosition = new Vector3(0.05f, SurfaceHeight + 0.045f, -0.18f);
                    var warehouse = CreatePropCube("PortWarehouse", new Vector3(0.36f, 0.22f, 0.28f),
                        new Color(0.55f, 0.42f, 0.28f), shader);
                    warehouse.transform.localPosition = new Vector3(-0.26f, SurfaceHeight + 0.11f, 0.24f);
                    var wRoof = CreatePropCube("WarehouseRoof", new Vector3(0.40f, 0.07f, 0.32f),
                        new Color(0.38f, 0.24f, 0.14f), shader);
                    wRoof.transform.localPosition = new Vector3(-0.26f, SurfaceHeight + 0.24f, 0.24f);
                    break;

                default: // BarrioTier1 — unmistakably a Filipino Bahay Kubo village cluster
                    BuildBahayKubo(shader, new Vector3(-0.34f, SurfaceHeight, 0.26f), 1.25f);
                    BuildBahayKubo(shader, new Vector3(0.24f, SurfaceHeight, 0.32f), 1.05f);
                    break;
            }

            // Village perimeter walls & wooden fences along outer hex edges (leaving front entrance open)
            bool useStoneWalls = BaryoStyle == BaryoVariant.PoblacionTier3 || BaryoStyle == BaryoVariant.PuebloTier2 || BaryoStyle == BaryoVariant.Puerto;
            BuildBaryoPerimeterWallsAndFences(shader, useStoneWalls);

            // Ownership Flag Pole + Wind-Animated Segmented Banner
            var pole = CreatePropCube("FlagPole", new Vector3(0.032f, 0.62f, 0.032f),
                new Color(0.28f, 0.22f, 0.16f), shader, null, DangalTextures.GetWoodGrainTexture());
            pole.transform.localPosition = new Vector3(0.42f, SurfaceHeight + 0.31f, -0.25f);

            _baryoFlagObj = new GameObject("BaryoFlagPivot");
            _baryoFlagObj.transform.SetParent(_propsRoot.transform, false);
            _baryoFlagObj.transform.localPosition = new Vector3(0.435f, SurfaceHeight + 0.53f, -0.25f);

            _baryoFlagRenderers.Clear();
            _flagSegments.Clear();
            Transform prevSeg = _baryoFlagObj.transform;
            for (int seg = 0; seg < 3; seg++)
            {
                var segPivot = new GameObject($"FlagSegPivot_{seg}");
                segPivot.transform.SetParent(prevSeg, false);
                segPivot.transform.localPosition = seg == 0 ? Vector3.zero : new Vector3(0.09f, 0f, 0f);
                var cloth = CreatePropCube($"BaryoFlagSeg_{seg}", new Vector3(0.092f, 0.15f - seg * 0.012f, 0.018f),
                    new Color(0.8f, 0.8f, 0.8f), shader, segPivot.transform, DangalTextures.GetCanvasClothTexture());
                cloth.transform.localPosition = new Vector3(0.046f, 0f, 0f);
                var mr = cloth.GetComponent<MeshRenderer>();
                _baryoFlagRenderers.Add(mr);
                if (seg == 0) _baryoFlagRenderer = mr;
                _flagSegments.Add(segPivot.transform);
                prevSeg = segPivot.transform;
            }
            UpdateBaryoFlagVisual();
        }

        private void BuildBahayKubo(Shader shader, Vector3 pos, float scale)
        {
            var cat = EnvironmentAssetCatalog.Load();
            if (cat != null && cat.Houses.Count > 0)
            {
                int idx = Mathf.Abs(Coord.q * 7 + Coord.r * 13) % cat.Houses.Count;
                EnvironmentAssetCatalog.SpawnFitted(cat.Houses[idx], _propsRoot.transform, pos, 0.48f * scale, (idx * 65f) % 360f);
                if (cat.Fences.Count > 0)
                    EnvironmentAssetCatalog.SpawnFitted(cat.Fences[0], _propsRoot.transform, pos + new Vector3(0f, 0f, -0.22f * scale), 0.30f * scale, 0f);
                return;
            }

            var hut = new GameObject("BahayKubo");
            hut.transform.SetParent(_propsRoot.transform, false);
            hut.transform.localPosition = pos;
            hut.transform.localScale = Vector3.one * scale;

            // Authentic Bahay Kubo: bamboo stilts, woven walls, glowing window, porch step, and true pitched nipa roof
            for (int st = 0; st < 4; st++)
            {
                float sx = (st % 2 == 0) ? -0.11f : 0.11f;
                float sz = (st < 2) ? -0.09f : 0.09f;
                var stilt = CreatePropCube($"Stilt_{st}", new Vector3(0.032f, 0.10f, 0.032f),
                    new Color(0.34f, 0.22f, 0.12f), shader, hut.transform, DangalTextures.GetWoodGrainTexture());
                stilt.transform.localPosition = new Vector3(sx, 0.05f, sz);
            }

            var floorDeck = CreatePropCube("BambooFloor", new Vector3(0.30f, 0.025f, 0.26f),
                new Color(0.48f, 0.34f, 0.18f), shader, hut.transform, DangalTextures.GetWoodGrainTexture());
            floorDeck.transform.localPosition = new Vector3(0, 0.10f, 0);

            var walls = CreatePropCube("HutWalls", new Vector3(0.26f, 0.16f, 0.22f),
                new Color(0.76f, 0.62f, 0.40f), shader, hut.transform, DangalTextures.GetWoodGrainTexture());
            walls.transform.localPosition = new Vector3(0, 0.19f, 0);

            var windowGlow = CreatePropCube("HutWindow", new Vector3(0.08f, 0.06f, 0.232f),
                new Color(0.96f, 0.78f, 0.34f), shader, hut.transform);
            windowGlow.transform.localPosition = new Vector3(0.03f, 0.20f, 0);

            var step = CreatePropCube("BambooLadder", new Vector3(0.07f, 0.08f, 0.06f),
                new Color(0.44f, 0.30f, 0.16f), shader, hut.transform, DangalTextures.GetWoodGrainTexture());
            step.transform.localPosition = new Vector3(-0.06f, 0.05f, -0.14f);

            // True pitched overhanging nipa thatch roof + bamboo ridge cap
            CreatePitchedRoofProp("NipaRoof", hut.transform, new Vector3(0, 0.265f, 0),
                0.38f, 0.17f, 0.34f, new Color(0.50f, 0.34f, 0.17f), DangalTextures.GetWoodGrainTexture());

            var ridgeBeam = CreatePropCube("RidgeCap", new Vector3(0.26f, 0.025f, 0.03f),
                new Color(0.36f, 0.23f, 0.11f), shader, hut.transform, DangalTextures.GetWoodGrainTexture());
            ridgeBeam.transform.localPosition = new Vector3(0, 0.435f, 0);

            var banga = CreatePropSphere("ClayBanga", new Vector3(0.065f, 0.075f, 0.065f),
                new Color(0.72f, 0.34f, 0.18f), shader, hut.transform, DangalTextures.GetStoneTexture());
            banga.transform.localPosition = new Vector3(0.18f, 0.04f, -0.10f);

            var fence = CreatePropCube("WoodenFence", new Vector3(0.24f, 0.05f, 0.025f),
                new Color(0.45f, 0.31f, 0.18f), shader, hut.transform, DangalTextures.GetWoodGrainTexture());
            fence.transform.localPosition = new Vector3(-0.04f, 0.03f, -0.18f);
        }

        private GameObject CreatePitchedRoofProp(string propName, Transform parent, Vector3 localPos, float w, float h, float d, Color color, Texture2D tex)
        {
            var go = new GameObject(propName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = HexMeshGenerator.CreatePitchedRoofMesh(w, h, d);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = DangalMaterials.CreateLitTextured(color, tex, 0.12f);
            return go;
        }

        private void BuildBaryoPerimeterWallsAndFences(Shader shader, bool stoneWalls)
        {
            // Place walls/fences on 3 outer hex edges (sides 0, 1, 2) leaving the other sides open for entry
            float edgeDist = OuterRadius * 0.76f;
            float segLen = OuterRadius * 0.78f;

            for (int side = 0; side < 3; side++)
            {
                float angleDeg = side * 60f + 30f;
                float rad = angleDeg * Mathf.Deg2Rad;
                Vector3 center = new Vector3(Mathf.Cos(rad) * edgeDist, SurfaceHeight, Mathf.Sin(rad) * edgeDist);
                Quaternion rot = Quaternion.Euler(0f, -angleDeg + 90f, 0f);

                var segRoot = new GameObject($"BaryoPerimeter_{side}");
                segRoot.transform.SetParent(_propsRoot.transform, false);
                segRoot.transform.localPosition = center;
                segRoot.transform.localRotation = rot;

                if (stoneWalls && side < 2)
                {
                    // Low colonial adobe stone wall + corner pillars
                    var wall = CreatePropCube("AdobeWall", new Vector3(segLen, 0.11f, 0.065f),
                        new Color(0.68f, 0.64f, 0.56f), shader, segRoot.transform, DangalTextures.GetStoneTexture());
                    wall.transform.localPosition = new Vector3(0f, 0.055f, 0f);

                    for (int p = -1; p <= 1; p += 2)
                    {
                        var pillar = CreatePropCube("WallPillar", new Vector3(0.085f, 0.15f, 0.085f),
                            new Color(0.60f, 0.56f, 0.48f), shader, segRoot.transform, DangalTextures.GetStoneTexture());
                        pillar.transform.localPosition = new Vector3(p * (segLen * 0.46f), 0.075f, 0f);
                    }
                }
                else
                {
                    // Rustic bamboo / timber post-and-rail fence
                    for (int p = 0; p < 3; p++)
                    {
                        float px = (p - 1) * (segLen * 0.42f);
                        var post = CreatePropCube($"FencePost_{p}", new Vector3(0.035f, 0.11f, 0.035f),
                            new Color(0.38f, 0.25f, 0.14f), shader, segRoot.transform, DangalTextures.GetWoodGrainTexture());
                        post.transform.localPosition = new Vector3(px, 0.055f, 0f);
                    }
                    var topRail = CreatePropCube("TopRail", new Vector3(segLen * 0.92f, 0.022f, 0.022f),
                        new Color(0.48f, 0.34f, 0.19f), shader, segRoot.transform, DangalTextures.GetWoodGrainTexture());
                    topRail.transform.localPosition = new Vector3(0f, 0.085f, 0f);

                    var botRail = CreatePropCube("BotRail", new Vector3(segLen * 0.92f, 0.022f, 0.022f),
                        new Color(0.44f, 0.30f, 0.17f), shader, segRoot.transform, DangalTextures.GetWoodGrainTexture());
                    botRail.transform.localPosition = new Vector3(0f, 0.042f, 0f);
                }
            }
        }

        /// <summary>
        /// Builds a distinct 3D Kampamento (HQ Fortification) model on this hex so HQs read as fortified strongholds.
        /// </summary>
        public void BuildKampamento3DModel(Faction owner, Shader shader = null)
        {
            if (_kampamentoObj != null) DestroyImmediate(_kampamentoObj);
            if (shader == null) shader = DangalMaterials.GetLitTemplate().shader;

            _kampamentoObj = new GameObject("Kampamento3D");
            _kampamentoObj.transform.SetParent(transform, false);
            _kampamentoObj.transform.localPosition = new Vector3(0, SurfaceHeight, 0);

            Color factionColor = owner == Faction.Player1
                ? new Color(0.80f, 0.16f, 0.16f)
                : new Color(0.16f, 0.38f, 0.72f);

            Color timber = new Color(0.42f, 0.28f, 0.16f);
            Color stone = new Color(0.48f, 0.45f, 0.40f);
            Color adobe = new Color(0.74f, 0.68f, 0.56f);
            Color tileRoof = new Color(0.56f, 0.22f, 0.16f);
            Texture2D woodTex = DangalTextures.GetWoodGrainTexture();
            Texture2D stoneTex = DangalTextures.GetStoneTexture();
            Texture2D clothTex = DangalTextures.GetCanvasClothTexture();

            // Stone & Timber Fortification Walls (leaving front entrance open)
            for (int i = 0; i < 4; i++)
            {
                float angle = i * 90f;
                if (i == 2)
                {
                    // Front gate: two flanking walls + overhead wooden arch
                    var leftWall = CreatePropCube("GateWallL", new Vector3(0.30f, 0.16f, 0.09f), stone, shader, _kampamentoObj.transform, stoneTex);
                    leftWall.transform.localPosition = new Vector3(-0.31f, 0.08f, -0.48f);
                    var rightWall = CreatePropCube("GateWallR", new Vector3(0.30f, 0.16f, 0.09f), stone, shader, _kampamentoObj.transform, stoneTex);
                    rightWall.transform.localPosition = new Vector3(0.31f, 0.08f, -0.48f);
                    var postL = CreatePropCube("GatePostL", new Vector3(0.06f, 0.30f, 0.06f), timber, shader, _kampamentoObj.transform, woodTex);
                    postL.transform.localPosition = new Vector3(-0.15f, 0.15f, -0.48f);
                    var postR = CreatePropCube("GatePostR", new Vector3(0.06f, 0.30f, 0.06f), timber, shader, _kampamentoObj.transform, woodTex);
                    postR.transform.localPosition = new Vector3(0.15f, 0.15f, -0.48f);
                    var arch = CreatePropCube("GateArch", new Vector3(0.38f, 0.05f, 0.07f), timber, shader, _kampamentoObj.transform, woodTex);
                    arch.transform.localPosition = new Vector3(0f, 0.31f, -0.48f);
                }
                else
                {
                    var wall = CreatePropCube($"Palisade_{i}", new Vector3(0.92f, 0.16f, 0.09f), stone, shader, _kampamentoObj.transform, stoneTex);
                    wall.transform.localRotation = Quaternion.Euler(0, angle, 0);
                    wall.transform.localPosition = Quaternion.Euler(0, angle, 0) * new Vector3(0, 0.08f, 0.48f);

                    var parapet = CreatePropCube($"Parapet_{i}", new Vector3(0.90f, 0.06f, 0.05f), timber, shader, _kampamentoObj.transform, woodTex);
                    parapet.transform.localRotation = Quaternion.Euler(0, angle, 0);
                    parapet.transform.localPosition = Quaternion.Euler(0, angle, 0) * new Vector3(0, 0.19f, 0.48f);
                }
            }

            // 4 Corner Bastion Towers
            Vector3[] corners =
            {
                new Vector3(-0.46f, 0f, -0.46f),
                new Vector3( 0.46f, 0f, -0.46f),
                new Vector3(-0.46f, 0f,  0.46f),
                new Vector3( 0.46f, 0f,  0.46f)
            };
            for (int c = 0; c < corners.Length; c++)
            {
                var bastion = CreatePropCube($"Bastion_{c}", new Vector3(0.16f, 0.28f, 0.16f), stone, shader, _kampamentoObj.transform, stoneTex);
                bastion.transform.localPosition = corners[c] + Vector3.up * 0.14f;
                var cap = CreatePropCube($"BastionCap_{c}", new Vector3(0.19f, 0.05f, 0.19f), timber, shader, _kampamentoObj.transform, woodTex);
                cap.transform.localPosition = corners[c] + Vector3.up * 0.30f;
            }

            // Central Bahay na Bato Command HQ (Adobe base + Timber upper + Pitched Roof + Lantern Windows)
            var baseFloor = CreatePropCube("HQAdobeBase", new Vector3(0.46f, 0.18f, 0.36f), adobe, shader, _kampamentoObj.transform, stoneTex);
            baseFloor.transform.localPosition = new Vector3(-0.08f, 0.09f, 0.06f);

            var upperFloor = CreatePropCube("HQTimberUpper", new Vector3(0.50f, 0.16f, 0.40f), timber, shader, _kampamentoObj.transform, woodTex);
            upperFloor.transform.localPosition = new Vector3(-0.08f, 0.26f, 0.06f);

            // Pitched 2-slope tiled roof
            var roofL = CreatePropCube("HQRoofL", new Vector3(0.54f, 0.05f, 0.28f), tileRoof, shader, _kampamentoObj.transform, clothTex);
            roofL.transform.localPosition = new Vector3(-0.08f, 0.39f, -0.05f);
            roofL.transform.localRotation = Quaternion.Euler(24f, 0f, 0f);

            var roofR = CreatePropCube("HQRoofR", new Vector3(0.54f, 0.05f, 0.28f), tileRoof, shader, _kampamentoObj.transform, clothTex);
            roofR.transform.localPosition = new Vector3(-0.08f, 0.39f, 0.17f);
            roofR.transform.localRotation = Quaternion.Euler(-24f, 0f, 0f);

            var ridge = CreatePropCube("HQRidge", new Vector3(0.56f, 0.04f, 0.06f), factionColor, shader, _kampamentoObj.transform, clothTex);
            ridge.transform.localPosition = new Vector3(-0.08f, 0.44f, 0.06f);

            // Warm Capiz Window glow
            var win = CreatePropCube("HQWindow", new Vector3(0.28f, 0.07f, 0.02f), new Color(1.0f, 0.84f, 0.42f), shader, _kampamentoObj.transform);
            win.transform.localPosition = new Vector3(-0.08f, 0.26f, -0.145f);

            // Supply Crates
            var crate = CreatePropCube("SupplyCrate", new Vector3(0.11f, 0.09f, 0.11f), new Color(0.56f, 0.40f, 0.22f), shader, _kampamentoObj.transform, woodTex);
            crate.transform.localPosition = new Vector3(0.22f, 0.045f, 0.16f);

            // Tall Watchtower & Wind-Animated HQ Banner
            var tower = CreatePropCube("Watchtower", new Vector3(0.18f, 0.46f, 0.18f), timber, shader, _kampamentoObj.transform, woodTex);
            tower.transform.localPosition = new Vector3(0.32f, 0.23f, -0.20f);

            var pole = CreatePropCube("HQPole", new Vector3(0.032f, 0.68f, 0.032f), new Color(0.26f, 0.20f, 0.14f), shader, _kampamentoObj.transform, woodTex);
            pole.transform.localPosition = new Vector3(0.32f, 0.58f, -0.20f);

            _hqFlagSegments.Clear();
            Transform prevHq = _kampamentoObj.transform;
            for (int seg = 0; seg < 3; seg++)
            {
                var segPivot = new GameObject($"HQFlagSegPivot_{seg}");
                segPivot.transform.SetParent(prevHq, false);
                segPivot.transform.localPosition = seg == 0 ? new Vector3(0.335f, 0.84f, -0.20f) : new Vector3(0.105f, 0f, 0f);
                var cloth = CreatePropCube($"HQBannerSeg_{seg}", new Vector3(0.108f, 0.19f - seg * 0.015f, 0.02f), factionColor, shader, segPivot.transform, clothTex);
                cloth.transform.localPosition = new Vector3(0.054f, 0f, 0f);
                _hqFlagSegments.Add(segPivot.transform);
                prevHq = segPivot.transform;
            }
        }

        private void AnimateFlagSegments(List<Transform> segments)
        {
            if (segments == null || segments.Count == 0 || GameSessionConfig.ReduceMotion) return;
            float amp = _currentWeather switch
            {
                WeatherType.Bagyo => 24f,
                WeatherType.Habagat => 16f,
                WeatherType.MakapalNaHamog => 5f,
                WeatherType.MatindingInit => 6f,
                _ => 10f
            };
            float speed = _currentWeather switch
            {
                WeatherType.Bagyo => 11.5f,
                WeatherType.Habagat => 7.5f,
                _ => 4.2f
            };
            float t = Time.time;
            float phaseOffset = (Coord.q * 0.7f + Coord.r * 1.1f);
            for (int i = 0; i < segments.Count; i++)
            {
                if (segments[i] == null) continue;
                float wave = Mathf.Sin(t * speed + phaseOffset - i * 1.15f) * amp * (0.7f + i * 0.3f);
                float droop = (_currentWeather == WeatherType.MatindingInit ? -8f : (_currentWeather == WeatherType.Bagyo ? 4f : -2f));
                segments[i].localRotation = Quaternion.Euler(0f, wave, droop);
            }
        }

        private void UpdateBaryoFlagVisual()
        {
            Color col = OwnerFaction switch
            {
                Faction.Player1 => new Color(0.78f, 0.16f, 0.16f), // Revolutionary Crimson
                Faction.Player2 => new Color(0.16f, 0.38f, 0.68f), // Opposing Cobalt
                _ => new Color(0.85f, 0.82f, 0.72f)                // Neutral Parchment
            };
            foreach (var mr in _baryoFlagRenderers)
                if (mr != null) mr.sharedMaterial.color = col;
            if (_baryoFlagRenderer != null) _baryoFlagRenderer.sharedMaterial.color = col;
        }

        private GameObject CreatePropCube(string propName, Vector3 scale, Color color, Shader shader, Transform parent = null, Texture2D tex = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(go.GetComponent<Collider>());
            go.name = propName;
            go.transform.SetParent(parent != null ? parent : _propsRoot.transform, false);
            go.transform.localScale = scale;
            var mat = tex != null
                ? DangalMaterials.CreateLitTextured(color, tex)
                : DangalMaterials.CreateLitInstance(color);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private GameObject CreatePropSphere(string propName, Vector3 scale, Color color, Shader shader, Transform parent = null, Texture2D tex = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            DestroyImmediate(go.GetComponent<Collider>());
            go.name = propName;
            go.transform.SetParent(parent != null ? parent : _propsRoot.transform, false);
            go.transform.localScale = scale;
            var mat = tex != null
                ? DangalMaterials.CreateLitTextured(color, tex)
                : DangalMaterials.CreateLitInstance(color);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private Vector3 RandomOffset(System.Random rng, float maxR, float y)
        {
            double a = rng.NextDouble() * Mathf.PI * 2;
            double d = rng.NextDouble() * maxR;
            return new Vector3((float)(System.Math.Cos(a) * d), y, (float)(System.Math.Sin(a) * d));
        }
    }
}
