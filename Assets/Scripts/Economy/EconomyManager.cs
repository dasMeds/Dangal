using System.Collections.Generic;
using UnityEngine;
using Dangal.Core;
using Dangal.Grid;

namespace Dangal.Economy
{
    /// <summary>
    /// Manages Command Points (CP) per faction, round income, optional Baryo CP cap, and CP stealing.
    /// </summary>
    public class EconomyManager : MonoBehaviour
    {
        private readonly Dictionary<Faction, int> _cp = new Dictionary<Faction, int>();

        public void Initialize(int startingCp)
        {
            _cp[Faction.Player1] = startingCp;
            _cp[Faction.Player2] = startingCp;
        }

        public int GetCP(Faction faction) => _cp.TryGetValue(faction, out int val) ? val : 0;

        public void SetCP(Faction faction, int amount)
        {
            _cp[faction] = Mathf.Max(0, amount);
        }

        public bool SpendCP(Faction faction, int cost)
        {
            if (GetCP(faction) < cost) return false;
            _cp[faction] -= cost;
            return true;
        }

        public void AddCP(Faction faction, int amount)
        {
            _cp[faction] = GetCP(faction) + Mathf.Max(0, amount);
        }

        public int StealCP(Faction thief, Faction victim, int amount)
        {
            int victimCp = GetCP(victim);
            int stolen = Mathf.Min(victimCp, amount);
            _cp[victim] = victimCp - stolen;
            _cp[thief] = GetCP(thief) + stolen;
            return stolen;
        }

        public int CollectRoundIncome(Faction faction, GridManager grid, GameBalanceConfig config)
        {
            int baryos = grid.CountControlledBaryos(faction);
            int baryoIncome = baryos * config.CPPerBaryo;

            if (config.CapBaryoIncome)
                baryoIncome = Mathf.Min(baryoIncome, config.MaxBaryoCpPerRound);

            int total = config.BaseCPPerRound + baryoIncome;
            AddCP(faction, total);
            return total;
        }
    }
}
