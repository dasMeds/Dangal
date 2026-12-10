using System.Collections.Generic;
using Dangal.Core;
using Dangal.Units;

namespace Dangal.Grid
{
    public struct MoveOption
    {
        public HexCoord Destination;
        public int ApCost;
        public int HexDistance;
        public List<HexCoord> Path;
    }

    /// <summary>
    /// Handles hex movement validation, terrain AP surcharges (non-stacking per Move action), and pathfinding.
    /// </summary>
    public static class HexPathfinding
    {
        /// <summary>
        /// Computes all reachable destinations for a unit given available AP and current weather/commander rules.
        /// Clarifies multi-hex movement surcharge: entering any Kasukalan (if not immune), muddy Kapatagan (Bagyo),
        /// or Wasteland sets the Move action cost to 2 AP (surcharge is not stacked per hex).
        /// </summary>
        public static Dictionary<HexCoord, MoveOption> GetReachableHexes(
            UnitInstance unit,
            GridManager grid,
            UnitManager unitManager,
            WeatherType weather,
            CommanderType commander,
            int availableAP,
            int bonusMove = 0,
            bool forceHeavyRiverAutoCross = false)
        {
            var results = new Dictionary<HexCoord, MoveOption>();
            if (unit == null || unit.CannotMoveNextRound || availableAP < 1)
                return results;

            int baseMove = unit.Definition.Move > 0
                ? System.Math.Max(1, unit.Definition.Move - unit.MovePenaltyThisRound)
                : 0;
            int maxSteps = baseMove + bonusMove;
            if (maxSteps <= 0) return results;

            // BFS state: (coord, stepsUsed, actionApCost)
            var queue = new Queue<(HexCoord coord, int steps, int apCost, List<HexCoord> path)>();
            var bestCost = new Dictionary<(HexCoord, int), int>();

            var startPath = new List<HexCoord> { unit.Coord };
            queue.Enqueue((unit.Coord, 0, 1, startPath));

            while (queue.Count > 0)
            {
                var (curr, steps, apCost, path) = queue.Dequeue();
                if (steps >= maxSteps) continue;

                foreach (var nCoord in curr.GetNeighbors())
                {
                    if (!grid.TryGetTile(nCoord, out var tile))
                        continue;

                    // Cannot enter occupied hex
                    if (unitManager.GetUnitAt(nCoord) != null)
                        continue;

                    // Kabalyero cannot enter Kasukalan
                    if (unit.Definition.Type == UnitType.Kabalyero && tile.Terrain == TerrainType.Kasukalan)
                        continue;

                    // Bagyo floods rivers (impassable without bridge unless unit ignores Ilog)
                    bool ignoresIlog = unit.Definition.IgnoresIlog ||
                                       commander == CommanderType.AngTagapamayapa ||
                                       (forceHeavyRiverAutoCross && unit.Definition.Class == UnitClass.Heavy);

                    if (tile.Terrain == TerrainType.Ilog && weather == WeatherType.Bagyo && !tile.HasBridge && !ignoresIlog)
                        continue;

                    // Determine if entering this tile triggers a 2 AP Move surcharge
                    int stepApCost = apCost;
                    bool triggersSurcharge = false;

                    if (tile.Terrain == TerrainType.Kasukalan)
                    {
                        bool ignoresJungle = unit.Definition.IgnoresKasukalan ||
                                             (commander == CommanderType.AngSupremo && unit.Definition.IsInfantry);
                        if (!ignoresJungle)
                            triggersSurcharge = true;
                    }
                    else if (tile.Terrain == TerrainType.Wasteland)
                    {
                        triggersSurcharge = true;
                    }
                    else if (tile.Terrain == TerrainType.Kapatagan && weather == WeatherType.Bagyo)
                    {
                        triggersSurcharge = true;
                    }

                    if (triggersSurcharge)
                        stepApCost = 2;

                    if (stepApCost > availableAP)
                        continue;

                    // Also cannot exceed unit's per-round 2 AP cap
                    if (unit.ApSpentThisRound + stepApCost > 2)
                        continue;

                    int nextSteps = steps + 1;
                    var key = (nCoord, stepApCost);
                    if (bestCost.TryGetValue(key, out int prevSteps) && prevSteps <= nextSteps)
                        continue;

                    bestCost[key] = nextSteps;
                    var nextPath = new List<HexCoord>(path) { nCoord };

                    if (!results.TryGetValue(nCoord, out var existing) || stepApCost < existing.ApCost ||
                        (stepApCost == existing.ApCost && nextSteps < existing.HexDistance))
                    {
                        results[nCoord] = new MoveOption
                        {
                            Destination = nCoord,
                            ApCost = stepApCost,
                            HexDistance = nextSteps,
                            Path = nextPath
                        };
                    }

                    // Entering a trap or river stops movement if it's a hazard, so only continue BFS if not Ilog (unless immune/bridged)
                    bool stopsOnTile = tile.Terrain == TerrainType.Ilog && !tile.HasBridge && !ignoresIlog;
                    if (!stopsOnTile)
                    {
                        queue.Enqueue((nCoord, nextSteps, stepApCost, nextPath));
                    }
                }
            }

            return results;
        }
    }
}
