using System.Collections.Generic;
using UnityEngine;
using Dangal.Core;
using Dangal.Grid;
using Dangal.Units;

namespace Dangal.Terrain
{
    /// <summary>
    /// Handles Baryo capture, Trenches, Bridges, Balatik Traps, Poisoned Wells, Wasteland, and Baha pushbacks.
    /// </summary>
    public static class TerrainManager
    {
        public static bool TryCaptureBaryo(UnitInstance unit, HexTile tile)
        {
            if (unit == null || tile == null || tile.Terrain != TerrainType.Baryo) return false;
            if (tile.OwnerFaction != unit.Owner)
            {
                tile.SetOwner(unit.Owner);
                return true;
            }
            return false;
        }

        public static bool CanBuildTrench(UnitInstance actor, HexTile tile)
        {
            if (actor == null || tile == null) return false;
            if (tile.Terrain != TerrainType.Kapatagan || tile.HasTrench) return false;
            return actor.Coord == tile.Coord || actor.Coord.DistanceTo(tile.Coord) == 1;
        }

        public static bool BuildTrench(HexTile tile, Faction owner)
        {
            if (tile == null || tile.Terrain != TerrainType.Kapatagan || tile.HasTrench) return false;
            tile.SetTrench(true, owner);
            return true;
        }

        public static bool DestroyTrench(HexTile tile)
        {
            if (tile == null || !tile.HasTrench) return false;
            tile.SetTrench(false);
            return true;
        }

        public static bool BuildBridge(HexTile tile)
        {
            if (tile == null || tile.Terrain != TerrainType.Ilog || tile.HasBridge) return false;
            tile.SetBridge(true);
            return true;
        }

        public static bool PlaceTrap(HexTile tile, Faction owner, UnitManager unitManager)
        {
            if (tile == null || tile.HasTrap) return false;
            if (unitManager.GetUnitAt(tile.Coord) != null) return false;
            tile.SetTrap(true, owner);
            return true;
        }

        public static bool ClearTrap(HexTile tile)
        {
            if (tile == null || !tile.HasTrap) return false;
            tile.SetTrap(false);
            return true;
        }

        public static bool TriggerEntryHazards(UnitInstance unit, HexTile tile, out string logMessage)
        {
            logMessage = null;
            if (unit == null || tile == null) return false;

            bool triggered = false;

            // Balatik Trap
            if (tile.HasTrap && tile.TrapOwner != unit.Owner)
            {
                tile.SetTrap(false);
                unit.CurrentHp = Mathf.Max(0, unit.CurrentHp - 1);
                unit.CannotMoveNextRound = true;
                if (unit.View != null)
                {
                    unit.View.PlayDamagePopup(1, "TRAP -1");
                    unit.View.RefreshVisuals();
                }
                logMessage = $"{unit.Definition.DisplayName} triggered a hidden Balatik trap! (-1 HP, immobilized next round)";
                triggered = true;
            }

            // Lason sa Balon (Poisoned Well on Baryo)
            if (tile.HasPoisonedWell && tile.PoisonOwner != unit.Owner)
            {
                tile.SetPoisonedWell(false);
                unit.AddAttritionToken(1);
                if (unit.View != null) unit.View.PlayDamagePopup(0, "POISON +1A");
                string poisonMsg = $"{unit.Definition.DisplayName} drank from a poisoned well! (+1 Attrition)";
                logMessage = string.IsNullOrEmpty(logMessage) ? poisonMsg : $"{logMessage} | {poisonMsg}";
                triggered = true;
            }

            return triggered;
        }

        public static void TransformToWasteland(HexTile tile)
        {
            if (tile == null) return;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            tile.SetTerrain(TerrainType.Wasteland, shader);
        }

        /// <summary>
        /// Deterministic fallback for Baha pushback when the unit's previous hex is occupied or invalid.
        /// </summary>
        public static HexCoord? FindBahaPushbackCoord(UnitInstance unit, GridManager grid, UnitManager unitManager)
        {
            if (grid.TryGetTile(unit.PreviousCoord, out var prevTile) &&
                unitManager.GetUnitAt(unit.PreviousCoord) == null &&
                prevTile.Terrain != TerrainType.Ilog)
            {
                return unit.PreviousCoord;
            }

            // Deterministic axial ring fallback: first unoccupied non-Ilog neighbor
            foreach (var n in unit.Coord.GetNeighbors())
            {
                if (grid.TryGetTile(n, out var nTile) &&
                    unitManager.GetUnitAt(n) == null &&
                    nTile.Terrain != TerrainType.Ilog)
                {
                    return n;
                }
            }

            return null;
        }
    }
}
