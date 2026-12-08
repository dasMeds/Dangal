using UnityEngine;
using Dangal.Core;
using Dangal.Grid;
using Dangal.Units;

namespace Dangal.Gameplay
{
    public class MatchStatistics
    {
        public int RoundsCompleted;
        public float MatchDurationSeconds;
        public int P1UnitsRecruited;
        public int P2UnitsRecruited;
        public int P1UnitsDestroyed;
        public int P2UnitsDestroyed;
        public int P1BaryosCaptured;
        public int P2BaryosCaptured;
        public int P1DamageDealt;
        public int P2DamageDealt;
        public int P1AttritionTotal;
        public int P2AttritionTotal;
        public int P1KampamentoHp;
        public int P2KampamentoHp;
        public Faction Winner;
        public VictoryType VictoryReason;
    }

    public static class LastMatchResults
    {
        public static MatchStatistics Stats = new MatchStatistics();
    }

    /// <summary>
    /// Evaluates Supremacy, Decapitation, and Round 8 Territorial Control victory conditions.
    /// </summary>
    public static class VictoryManager
    {
        public static bool CheckImmediateVictory(UnitManager unitManager, out Faction winner, out VictoryType victoryType)
        {
            var p1Hq = unitManager.GetKampamento(Faction.Player1);
            var p2Hq = unitManager.GetKampamento(Faction.Player2);
            var p1Cmd = unitManager.GetCommandUnit(Faction.Player1);
            var p2Cmd = unitManager.GetCommandUnit(Faction.Player2);

            if (p2Hq == null || !p2Hq.IsAlive)
            {
                winner = Faction.Player1;
                victoryType = VictoryType.Supremacy;
                return true;
            }
            if (p1Hq == null || !p1Hq.IsAlive)
            {
                winner = Faction.Player2;
                victoryType = VictoryType.Supremacy;
                return true;
            }

            if (p2Cmd == null || !p2Cmd.IsAlive)
            {
                winner = Faction.Player1;
                victoryType = VictoryType.Decapitation;
                return true;
            }
            if (p1Cmd == null || !p1Cmd.IsAlive)
            {
                winner = Faction.Player2;
                victoryType = VictoryType.Decapitation;
                return true;
            }

            winner = Faction.Neutral;
            victoryType = VictoryType.None;
            return false;
        }

        public static (Faction winner, VictoryType type) EvaluateRound8End(GridManager grid, UnitManager unitManager)
        {
            int p1Baryos = grid.CountControlledBaryos(Faction.Player1);
            int p2Baryos = grid.CountControlledBaryos(Faction.Player2);

            if (p1Baryos > p2Baryos) return (Faction.Player1, VictoryType.TerritorialControl);
            if (p2Baryos > p1Baryos) return (Faction.Player2, VictoryType.TerritorialControl);

            // Tie-breaker 1: Fewest total Attrition tokens on board
            int p1Attr = CountTotalAttrition(unitManager, Faction.Player1);
            int p2Attr = CountTotalAttrition(unitManager, Faction.Player2);
            if (p1Attr < p2Attr) return (Faction.Player1, VictoryType.TerritorialControl);
            if (p2Attr < p1Attr) return (Faction.Player2, VictoryType.TerritorialControl);

            // Tie-breaker 2: Highest remaining Kampamento HP
            int p1Hq = unitManager.GetKampamento(Faction.Player1)?.CurrentHp ?? 0;
            int p2Hq = unitManager.GetKampamento(Faction.Player2)?.CurrentHp ?? 0;
            if (p1Hq >= p2Hq) return (Faction.Player1, VictoryType.TerritorialControl);
            return (Faction.Player2, VictoryType.TerritorialControl);
        }

        public static int CountTotalAttrition(UnitManager unitManager, Faction faction)
        {
            int total = 0;
            foreach (var u in unitManager.GetUnitsForFaction(faction))
                total += u.AttritionTokens;
            return total;
        }
    }
}
