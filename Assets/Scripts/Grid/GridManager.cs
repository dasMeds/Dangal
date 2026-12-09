using System;
using System.Collections.Generic;
using UnityEngine;
using Dangal.Core;
using Dangal.Simulation;

namespace Dangal.Grid
{
    /// <summary>
    /// Manages the 3D hexagonal battlefield: generation (37, 61, 91 hexes), lookup, and highlights.
    /// </summary>
    public class GridManager : MonoBehaviour
    {
        [Header("Grid Settings")]
        public float HexOuterRadius = 1.05f;

        private readonly Dictionary<HexCoord, HexTile> _tiles = new Dictionary<HexCoord, HexTile>();
        private Shader _urpLitShader;
        private Material _baseMaterial;

        public int MapRadius { get; private set; }
        public HexCoord Player1KampamentoCoord { get; private set; }
        public HexCoord Player2KampamentoCoord { get; private set; }

        public IReadOnlyDictionary<HexCoord, HexTile> Tiles => _tiles;

        public void GenerateMap(MapMode mode, int seed = 0)
        {
            ClearMap();
            MapRadius = (int)mode;

            _baseMaterial = DangalMaterials.GetLitTemplate();
            _urpLitShader = _baseMaterial.shader;

            if (seed == 0) seed = Environment.TickCount;
            var rng = new System.Random(seed);

            List<HexCoord> coords = HexCoord.GenerateHexGrid(MapRadius);

            // Opposite outer edges for Kampamentos
            Player1KampamentoCoord = new HexCoord(-MapRadius, 0);
            Player2KampamentoCoord = new HexCoord(MapRadius, 0);

            Dictionary<HexCoord, TerrainType> terrainPlan = BuildBalancedTerrainPlan(coords, mode, rng);

            foreach (HexCoord coord in coords)
            {
                var tileObj = new GameObject($"Hex_{coord.q}_{coord.r}");
                tileObj.transform.SetParent(transform, false);
                tileObj.transform.position = coord.ToWorldPosition(HexOuterRadius, 0f);

                var tile = tileObj.AddComponent<HexTile>();
                tile.Initialize(coord, terrainPlan[coord], HexOuterRadius, _baseMaterial, _urpLitShader);
                _tiles[coord] = tile;
            }

            var env = GetComponent<BattlefieldEnvironmentBuilder>() ?? gameObject.AddComponent<BattlefieldEnvironmentBuilder>();
            env.BuildEnvironment(MapRadius, HexOuterRadius, _tiles);
        }

        public void GenerateFromV11Map(GeneratedMap genMap)
        {
            ClearMap();
            MapRadius = 7;

            _baseMaterial = DangalMaterials.GetLitTemplate();
            _urpLitShader = _baseMaterial.shader;

            Player1KampamentoCoord = HexCoord.FromOffsetCoord(MapGenerator.KampamentoACoord);
            Player2KampamentoCoord = HexCoord.FromOffsetCoord(MapGenerator.KampamentoBCoord);

            Vector3 centerOffset = HexCoord.FromOffset(6, 6).ToWorldPosition(HexOuterRadius, 0f);

            for (int i = 0; i < genMap.Hexes.Length; i++)
            {
                var gh = genMap.Hexes[i];
                HexCoord coord = HexCoord.FromOffsetCoord(gh.Coord);
                var tileObj = new GameObject($"Hex_{gh.Coord.Col}_{gh.Coord.Row}");
                tileObj.transform.SetParent(transform, false);
                tileObj.transform.position = coord.ToWorldPosition(HexOuterRadius, 0f) - centerOffset;

                var tile = tileObj.AddComponent<HexTile>();
                tile.Initialize(coord, gh.BaseTerrain, HexOuterRadius, _baseMaterial, _urpLitShader);
                _tiles[coord] = tile;
            }

            var env = GetComponent<BattlefieldEnvironmentBuilder>() ?? gameObject.AddComponent<BattlefieldEnvironmentBuilder>();
            env.BuildEnvironment(MapRadius, HexOuterRadius, _tiles);
        }

        public void SyncFromBoardState(BoardState state)
        {
            if (state == null) return;
            for (int i = 0; i < state.Hexes.Length; i++)
            {
                var hs = state.Hexes[i];
                var coord = HexCoord.FromOffsetCoord(hs.Coord);
                if (!_tiles.TryGetValue(coord, out var tile)) continue;

                if (hs.IsWasteland && tile.Terrain != TerrainType.Wasteland)
                    tile.SetTerrain(TerrainType.Wasteland, _urpLitShader);
                else if (!hs.IsWasteland && tile.Terrain != hs.BaseTerrain)
                    tile.SetTerrain(hs.BaseTerrain, _urpLitShader);

                if (hs.BaseTerrain == TerrainType.Baryo)
                    tile.SetOwner(hs.BaryoOwner);

                if (hs.HasTrench != tile.HasTrench)
                    tile.SetTrench(hs.HasTrench);
                if (hs.HasBridge != tile.HasBridge)
                    tile.SetBridge(hs.HasBridge);
            }
        }

        public void ClearMap()
        {
            foreach (var kvp in _tiles)
            {
                if (kvp.Value != null)
                    Destroy(kvp.Value.gameObject);
            }
            _tiles.Clear();
        }

        public HexTile GetTile(HexCoord coord)
        {
            _tiles.TryGetValue(coord, out var tile);
            return tile;
        }

        public bool TryGetTile(HexCoord coord, out HexTile tile) => _tiles.TryGetValue(coord, out tile);

        public List<HexTile> GetNeighbors(HexCoord coord)
        {
            var result = new List<HexTile>(6);
            foreach (var n in coord.GetNeighbors())
            {
                if (_tiles.TryGetValue(n, out var tile))
                    result.Add(tile);
            }
            return result;
        }

        public void ClearAllHighlights()
        {
            foreach (var tile in _tiles.Values)
                tile.SetHighlight(TileHighlightState.None);
        }

        public void SnapshotRoundStartBaryos()
        {
            foreach (var tile in _tiles.Values)
                tile.SnapshotRoundStartOwner();
        }

        public int CountControlledBaryos(Faction faction)
        {
            int count = 0;
            foreach (var tile in _tiles.Values)
            {
                if (tile.Terrain == TerrainType.Baryo && tile.OwnerFaction == faction)
                    count++;
            }
            return count;
        }

        public void UpdateTrapVisibility(Faction viewingFaction)
        {
            foreach (var tile in _tiles.Values)
                tile.UpdateTrapVisibility(viewingFaction);
        }

        public Bounds GetMapBounds()
        {
            float extent = (MapRadius + 1) * HexOuterRadius * 1.8f;
            return new Bounds(Vector3.zero, new Vector3(extent * 2f, 2f, extent * 2f));
        }

        private Dictionary<HexCoord, TerrainType> BuildBalancedTerrainPlan(List<HexCoord> coords, MapMode mode, System.Random rng)
        {
            var plan = new Dictionary<HexCoord, TerrainType>();
            foreach (var c in coords)
                plan[c] = TerrainType.Kapatagan;

            // Keep Kampamentos and immediate starting tiles as Kapatagan for fair deployment
            plan[Player1KampamentoCoord] = TerrainType.Kapatagan;
            plan[Player2KampamentoCoord] = TerrainType.Kapatagan;

            int baryoTarget = mode switch
            {
                MapMode.Skirmish37 => 6,
                MapMode.Campaign61 => 10,
                _ => 14
            };
            int ilogTarget = mode switch
            {
                MapMode.Skirmish37 => 5,
                MapMode.Campaign61 => 8,
                _ => 12
            };
            int burolTarget = mode switch
            {
                MapMode.Skirmish37 => 6,
                MapMode.Campaign61 => 10,
                _ => 15
            };
            int kasukalanTarget = mode switch
            {
                MapMode.Skirmish37 => 6,
                MapMode.Campaign61 => 10,
                _ => 15
            };

            // Place symmetric pairs of Baryos off the central q=0 river line so both players have fair access
            var symmetricBaryoCandidates = new List<HexCoord>
            {
                new HexCoord(-1, 1),
                new HexCoord(-2, 1),
                new HexCoord(-1, -1),
                new HexCoord(-2, 0),
                new HexCoord(-3, 2),
                new HexCoord(-2, -1),
                new HexCoord(-1, 2)
            };

            int baryosPlaced = 0;
            foreach (var c in symmetricBaryoCandidates)
            {
                if (baryosPlaced >= baryoTarget) break;
                var mirror = new HexCoord(-c.q, -c.r);
                if (plan.ContainsKey(c) && plan.ContainsKey(mirror) &&
                    c != Player1KampamentoCoord && mirror != Player2KampamentoCoord &&
                    c != mirror)
                {
                    plan[c] = TerrainType.Baryo;
                    plan[mirror] = TerrainType.Baryo;
                    baryosPlaced += 2;
                }
            }

            // Place a natural river line through the center (q = 0)
            var riverLine = new List<HexCoord>();
            for (int r = -MapRadius + 1; r <= MapRadius - 1; r++)
                riverLine.Add(new HexCoord(0, r));

            int ilogsPlaced = 0;
            foreach (var rc in riverLine)
            {
                if (ilogsPlaced >= ilogTarget) break;
                if (plan.ContainsKey(rc) && plan[rc] == TerrainType.Kapatagan)
                {
                    plan[rc] = TerrainType.Ilog;
                    ilogsPlaced++;
                }
            }

            // Distribute Burol and Kasukalan among remaining Kapatagan tiles (excluding Kampamentos)
            var available = new List<HexCoord>();
            foreach (var c in coords)
            {
                if (plan[c] == TerrainType.Kapatagan &&
                    c != Player1KampamentoCoord && c != Player2KampamentoCoord &&
                    c.DistanceTo(Player1KampamentoCoord) > 0 && c.DistanceTo(Player2KampamentoCoord) > 0)
                {
                    available.Add(c);
                }
            }

            // Shuffle available
            for (int i = available.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (available[i], available[j]) = (available[j], available[i]);
            }

            int idx = 0;
            for (int i = 0; i < burolTarget && idx < available.Count; i++, idx++)
                plan[available[idx]] = TerrainType.Burol;

            for (int i = 0; i < kasukalanTarget && idx < available.Count; i++, idx++)
                plan[available[idx]] = TerrainType.Kasukalan;

            return plan;
        }
    }
}
