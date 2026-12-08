using System.Collections.Generic;
using UnityEngine;
using Dangal.Core;
using Dangal.Grid;

namespace Dangal.Units
{
    /// <summary>
    /// Manages all active units, Kampamentos, Command Units, occupancy, and deployment validation.
    /// </summary>
    public class UnitManager : MonoBehaviour
    {
        private readonly List<UnitInstance> _units = new List<UnitInstance>();
        private readonly Dictionary<HexCoord, UnitInstance> _occupancy = new Dictionary<HexCoord, UnitInstance>();
        private int _nextId = 1;

        public IReadOnlyList<UnitInstance> AllUnits => _units;

        public void ClearAllUnits()
        {
            foreach (var u in _units)
            {
                if (u.View != null)
                    Destroy(u.View.gameObject);
            }
            _units.Clear();
            _occupancy.Clear();
            _nextId = 1;
        }

        public UnitInstance SpawnUnit(UnitDefinition def, Faction owner, HexCoord coord, GridManager grid, Sprite tokenSprite, Sprite circleSprite)
        {
            if (def == null || _occupancy.ContainsKey(coord))
                return null;

            var tile = grid.GetTile(coord);
            if (tile == null) return null;

            var unit = new UnitInstance(_nextId++, def, owner, coord);
            _units.Add(unit);
            _occupancy[coord] = unit;

            var tokenGo = new GameObject($"Unit_{owner}_{def.Type}_{unit.InstanceId}");
            tokenGo.transform.SetParent(transform, false);
            var view = tokenGo.AddComponent<UnitTokenView>();
            view.Initialize(unit, tokenSprite, circleSprite, tile.GetUnitAnchorPosition());
            unit.View = view;

            return unit;
        }

        public UnitInstance GetUnitAt(HexCoord coord)
        {
            _occupancy.TryGetValue(coord, out var unit);
            return unit;
        }

        public List<UnitInstance> GetUnitsForFaction(Faction faction)
        {
            var list = new List<UnitInstance>();
            foreach (var u in _units)
            {
                if (u.IsAlive && u.Owner == faction)
                    list.Add(u);
            }
            return list;
        }

        public UnitInstance GetKampamento(Faction faction)
        {
            foreach (var u in _units)
            {
                if (u.IsAlive && u.Owner == faction && u.Definition.Type == UnitType.Kampamento)
                    return u;
            }
            return null;
        }

        public UnitInstance GetCommandUnit(Faction faction)
        {
            foreach (var u in _units)
            {
                if (u.IsAlive && u.Owner == faction && u.Definition.Type == UnitType.CommandUnit)
                    return u;
            }
            return null;
        }

        public bool MoveUnit(UnitInstance unit, HexCoord destination, GridManager grid, System.Action onArrived = null)
        {
            if (unit == null || !unit.IsAlive) return false;
            if (_occupancy.ContainsKey(destination)) return false;

            var destTile = grid.GetTile(destination);
            if (destTile == null) return false;

            _occupancy.Remove(unit.Coord);
            unit.PreviousCoord = unit.Coord;
            unit.Coord = destination;
            _occupancy[destination] = unit;

            if (unit.Definition.Type == UnitType.Lantaka)
                unit.IsLantakaSetUp = false; // Setup remains until it moves

            if (unit.View != null)
                unit.View.MoveToPosition(destTile.GetUnitAnchorPosition(), destTile.Terrain, onArrived);
            else
                onArrived?.Invoke();

            return true;
        }

        public void RemoveUnit(UnitInstance unit)
        {
            if (unit == null) return;
            unit.CurrentHp = 0;
            if (_occupancy.TryGetValue(unit.Coord, out var occ) && occ == unit)
                _occupancy.Remove(unit.Coord);
            _units.Remove(unit);
            if (unit.View != null)
                Destroy(unit.View.gameObject);
        }

        public void ResetAllRoundStates()
        {
            foreach (var u in _units)
                u.ResetRoundState();
        }

        public List<HexCoord> GetValidDeploymentHexes(UnitDefinition def, Faction faction, GridManager grid, bool isInitialSetup)
        {
            var valid = new HashSet<HexCoord>();
            var kampamento = GetKampamento(faction);
            if (kampamento != null)
            {
                foreach (var n in kampamento.Coord.GetNeighbors())
                {
                    if (IsDeployableHex(n, def, grid))
                        valid.Add(n);
                }
            }

            // Baryo Forward Deployment: Light and Medium units may deploy adjacent to any Baryo controlled at the start of the round
            if (!isInitialSetup && (def.Class == UnitClass.Light || def.Class == UnitClass.Medium))
            {
                foreach (var tile in grid.Tiles.Values)
                {
                    if (tile.Terrain == TerrainType.Baryo && tile.RoundStartOwner == faction)
                    {
                        foreach (var n in tile.Coord.GetNeighbors())
                        {
                            if (IsDeployableHex(n, def, grid))
                                valid.Add(n);
                        }
                    }
                }
            }

            return new List<HexCoord>(valid);
        }

        private bool IsDeployableHex(HexCoord coord, UnitDefinition def, GridManager grid)
        {
            if (!grid.TryGetTile(coord, out var tile)) return false;
            if (_occupancy.ContainsKey(coord)) return false;
            if (def.Type == UnitType.Kabalyero && tile.Terrain == TerrainType.Kasukalan) return false;
            return true;
        }
    }
}
