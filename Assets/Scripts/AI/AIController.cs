using System.Collections.Generic;
using UnityEngine;
using Dangal.Core;
using Dangal.Grid;
using Dangal.Units;
using Dangal.Cards;
using Dangal.Combat;
using Dangal.Commands;
using Dangal.Economy;

namespace Dangal.AI
{
    /// <summary>
    /// Tactical AI for Easy, Normal, and Hard difficulties.
    /// Strictly inspects only public board state and its own hand (never reads unrevealed human commands).
    /// </summary>
    public static class AIController
    {
        public static List<(UnitDefinition def, HexCoord coord)> PlanRecruitment(
            Faction aiFaction,
            AIDifficulty difficulty,
            EconomyManager economy,
            GridManager grid,
            UnitManager unitManager,
            bool isInitialSetup)
        {
            var purchases = new List<(UnitDefinition, HexCoord)>();
            int cp = economy.GetCP(aiFaction);
            if (cp < 2) return purchases;

            var candidates = new List<UnitDefinition>(DangalDataRegistry.RecruitableUnits);
            // Sort by tactical preference based on difficulty
            if (difficulty == AIDifficulty.Easy)
            {
                Shuffle(candidates);
            }
            else
            {
                candidates.Sort((a, b) => ScoreUnitForRecruit(b, aiFaction, unitManager).CompareTo(ScoreUnitForRecruit(a, aiFaction, unitManager)));
            }

            foreach (var def in candidates)
            {
                if (cp < def.CpCost) continue;
                var validHexes = unitManager.GetValidDeploymentHexes(def, aiFaction, grid, isInitialSetup);
                if (validHexes.Count == 0) continue;

                // Pick hex closest to nearest neutral/enemy Baryo or center
                HexCoord bestHex = validHexes[0];
                if (difficulty != AIDifficulty.Easy)
                {
                    bestHex = PickBestDeploymentHex(validHexes, aiFaction, grid);
                }

                purchases.Add((def, bestHex));
                cp -= def.CpCost;
                if (purchases.Count >= 2) break;
            }

            return purchases;
        }

        public static PlayerLockInPlan BuildLockInPlan(
            Faction aiFaction,
            AIDifficulty difficulty,
            CommanderType commander,
            WeatherType weather,
            GridManager grid,
            UnitManager unitManager,
            CardManager cardManager,
            int maxAp)
        {
            var plan = new PlayerLockInPlan { Owner = aiFaction };

            // 1. Choose Card (Diskarte or Signature)
            var hand = cardManager.GetHand(aiFaction);
            if (hand.Count > 0)
            {
                DiskarteCardDefinition chosen = hand[0];
                if (difficulty == AIDifficulty.Easy)
                {
                    chosen = hand[Random.Range(0, hand.Count)];
                }
                else
                {
                    // Pick highest initiative or contextually strong card
                    int bestScore = int.MinValue;
                    foreach (var c in hand)
                    {
                        int s = c.Initiative * 2;
                        if (c.Category == DiskarteCategory.Offense) s += 3;
                        if (s > bestScore)
                        {
                            bestScore = s;
                            chosen = c;
                        }
                    }
                }

                plan.SelectedCard = new LockedCardSelection
                {
                    IsSignatureCard = false,
                    DiskarteCard = chosen
                };
            }
            else if (!cardManager.IsSignatureUsed(aiFaction))
            {
                plan.SelectedCard = new LockedCardSelection
                {
                    IsSignatureCard = true,
                    CommanderSignature = DangalDataRegistry.GetCommander(commander)
                };
            }

            // 2. Allocate up to maxAp (4 AP in 1v1) across AI units
            int remainingAp = maxAp;
            var myUnits = unitManager.GetUnitsForFaction(aiFaction);
            var simulatedMoved = new HashSet<int>();
            var simulatedAttacked = new HashSet<int>();
            var simulatedApPerUnit = new Dictionary<int, int>();

            // First pass: high-value attacks or Lantaka setup
            foreach (var u in myUnits)
            {
                if (remainingAp <= 0) break;
                if (u.IsStructure || u.CannotReceiveApNextRound) continue;

                int unitAp = simulatedApPerUnit.TryGetValue(u.InstanceId, out int v) ? v : 0;
                if (unitAp >= 2) continue;

                if (u.Definition.Type == UnitType.Lantaka && !u.IsLantakaSetUp)
                {
                    plan.Actions.Add(new PlannedAction
                    {
                        Type = ActionType.LantakaSetup,
                        UnitInstanceId = u.InstanceId,
                        TargetCoord = u.Coord,
                        ApCost = 1,
                        Description = "Lantaka Setup"
                    });
                    remainingAp--;
                    simulatedApPerUnit[u.InstanceId] = unitAp + 1;
                    continue;
                }

                var targets = CombatResolver.GetValidTargets(u, grid, unitManager, weather);
                if (targets.Count > 0 && !simulatedAttacked.Contains(u.InstanceId))
                {
                    UnitInstance bestTarget = PickBestTarget(u, targets, difficulty);
                    plan.Actions.Add(new PlannedAction
                    {
                        Type = ActionType.Attack,
                        UnitInstanceId = u.InstanceId,
                        TargetCoord = bestTarget.Coord,
                        ApCost = 1,
                        Description = $"{u.Definition.DisplayName} attacks {bestTarget.Definition.DisplayName}"
                    });
                    remainingAp--;
                    simulatedAttacked.Add(u.InstanceId);
                    simulatedApPerUnit[u.InstanceId] = unitAp + 1;
                }
            }

            // Second pass: move units toward Baryos or enemy HQ
            foreach (var u in myUnits)
            {
                if (remainingAp <= 0) break;
                if (u.IsStructure || u.Definition.Move <= 0 || u.CannotMoveNextRound || u.CannotReceiveApNextRound) continue;
                if (simulatedMoved.Contains(u.InstanceId)) continue;

                int unitAp = simulatedApPerUnit.TryGetValue(u.InstanceId, out int v) ? v : 0;
                if (unitAp >= 2) continue;

                var reachable = HexPathfinding.GetReachableHexes(u, grid, unitManager, weather, commander, remainingAp);
                if (reachable.Count == 0) continue;

                MoveOption bestMove = default;
                int bestScore = int.MinValue;
                bool found = false;

                foreach (var kvp in reachable)
                {
                    if (unitAp + kvp.Value.ApCost > 2) continue;
                    int score = ScoreMoveDestination(u, kvp.Key, aiFaction, grid, unitManager, difficulty);
                    if (!found || score > bestScore)
                    {
                        bestScore = score;
                        bestMove = kvp.Value;
                        found = true;
                    }
                }

                if (found)
                {
                    plan.Actions.Add(new PlannedAction
                    {
                        Type = ActionType.Move,
                        UnitInstanceId = u.InstanceId,
                        TargetCoord = bestMove.Destination,
                        ApCost = bestMove.ApCost,
                        Description = $"{u.Definition.DisplayName} moves to {bestMove.Destination}"
                    });
                    remainingAp -= bestMove.ApCost;
                    simulatedMoved.Add(u.InstanceId);
                    simulatedApPerUnit[u.InstanceId] = unitAp + bestMove.ApCost;
                }
            }

            plan.TotalApAllocated = maxAp - remainingAp;
            plan.IsLockedIn = true;
            return plan;
        }

        private static int ScoreUnitForRecruit(UnitDefinition def, Faction aiFaction, UnitManager unitManager)
        {
            int count = 0;
            foreach (var u in unitManager.GetUnitsForFaction(aiFaction))
                if (u.Definition.Type == def.Type) count++;

            int score = def.BaseDamage * 3 + def.MaxHp + def.Move * 2 - count * 4;
            if (def.Type == UnitType.Sandatahan || def.Type == UnitType.Tiradores) score += 3;
            return score;
        }

        private static HexCoord PickBestDeploymentHex(List<HexCoord> hexes, Faction aiFaction, GridManager grid)
        {
            HexCoord best = hexes[0];
            int bestDist = int.MaxValue;
            foreach (var h in hexes)
            {
                int d = h.DistanceTo(new HexCoord(0, 0));
                if (d < bestDist)
                {
                    bestDist = d;
                    best = h;
                }
            }
            return best;
        }

        private static UnitInstance PickBestTarget(UnitInstance attacker, List<UnitInstance> targets, AIDifficulty difficulty)
        {
            if (difficulty == AIDifficulty.Easy)
                return targets[Random.Range(0, targets.Count)];

            UnitInstance best = targets[0];
            int bestScore = int.MinValue;
            foreach (var t in targets)
            {
                int score = 10 - t.CurrentHp;
                if (t.Definition.Type == UnitType.CommandUnit) score += 25;
                if (t.Definition.Type == UnitType.Kampamento) score += 20;
                if (t.Definition.Type == UnitType.Lantaka || t.Definition.Type == UnitType.Mangangaso) score += 8;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = t;
                }
            }
            return best;
        }

        private static int ScoreMoveDestination(UnitInstance unit, HexCoord dest, Faction aiFaction, GridManager grid, UnitManager unitManager, AIDifficulty difficulty)
        {
            if (difficulty == AIDifficulty.Easy)
                return Random.Range(0, 20);

            int score = 0;
            var tile = grid.GetTile(dest);
            if (tile != null)
            {
                if (tile.Terrain == TerrainType.Baryo && tile.OwnerFaction != aiFaction)
                    score += 40;
                if (tile.Terrain == TerrainType.Burol && unit.Definition.Range >= 2)
                    score += 15;
                if (tile.Terrain == TerrainType.Kasukalan && unit.Definition.Type == UnitType.Sandatahan)
                    score += 12;
                if (tile.Terrain == TerrainType.Ilog && !tile.HasBridge)
                    score -= 10;
            }

            Faction enemy = aiFaction == Faction.Player1 ? Faction.Player2 : Faction.Player1;
            var enemyHq = unitManager.GetKampamento(enemy);
            if (enemyHq != null)
            {
                int distBefore = unit.Coord.DistanceTo(enemyHq.Coord);
                int distAfter = dest.DistanceTo(enemyHq.Coord);
                score += (distBefore - distAfter) * 6;
            }

            return score;
        }

        private static void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
