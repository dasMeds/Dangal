using System;
using System.Collections.Generic;
using Dangal.Core;

namespace Dangal.Simulation
{
    [Serializable]
    public sealed class HexState
    {
        public HexOffsetCoord Coord;
        public TerrainType BaseTerrain;
        public Faction KampamentoOwner;
        public Faction BaryoOwner;
        public bool HasTrench;
        public bool HasBridge;
        public bool IsWasteland;
        public Faction WastelandOwner;
        public Faction BalatikOwner;
        public Faction LasonOwner;

        public bool ProvidesCover()
        {
            if (IsWasteland) return false;
            if (KampamentoOwner != Faction.Neutral) return true;
            if (HasTrench) return true;
            return BaseTerrain == TerrainType.Kasukalan || BaseTerrain == TerrainType.Baryo;
        }

        public HexState Clone()
        {
            return new HexState
            {
                Coord = Coord,
                BaseTerrain = BaseTerrain,
                KampamentoOwner = KampamentoOwner,
                BaryoOwner = BaryoOwner,
                HasTrench = HasTrench,
                HasBridge = HasBridge,
                IsWasteland = IsWasteland,
                WastelandOwner = WastelandOwner,
                BalatikOwner = BalatikOwner,
                LasonOwner = LasonOwner
            };
        }
    }

    [Serializable]
    public sealed class UnitState
    {
        public int Id;
        public UnitType Type;
        public Faction Owner;
        public HexOffsetCoord Coord;
        public int Hp;
        public int MaxHp;
        public int AttritionTokens;
        public bool IsBroken;
        public bool IsSetup;
        public bool IsRevealedInKasukalan;
        public bool NewlyDeployedThisRound;
        public int AssignedAp;
        public int RemainingAp;
        public bool MovedThisRound;
        public int HexesMovedThisRound;
        public bool AttackedThisRound;
        public int AttacksPerformedThisRound;

        // Next-round vs active-this-round status flags (promoted in Phase 4)
        public bool CannotMoveNextRound;
        public bool CannotMoveThisRound;
        public bool CannotAssignApNextRound;
        public bool CannotAssignApThisRound;
        public bool NegateNextAttackThisRound;
        public bool BayanihanRiverIgnoreThisRound;

        public bool IsAlive => Hp > 0;

        public UnitRule Rule => RulesDatabase.GetUnit(Type);

        public UnitState Clone()
        {
            return new UnitState
            {
                Id = Id,
                Type = Type,
                Owner = Owner,
                Coord = Coord,
                Hp = Hp,
                MaxHp = MaxHp,
                AttritionTokens = AttritionTokens,
                IsBroken = IsBroken,
                IsSetup = IsSetup,
                IsRevealedInKasukalan = IsRevealedInKasukalan,
                NewlyDeployedThisRound = NewlyDeployedThisRound,
                AssignedAp = AssignedAp,
                RemainingAp = RemainingAp,
                MovedThisRound = MovedThisRound,
                HexesMovedThisRound = HexesMovedThisRound,
                AttackedThisRound = AttackedThisRound,
                AttacksPerformedThisRound = AttacksPerformedThisRound,
                CannotMoveNextRound = CannotMoveNextRound,
                CannotMoveThisRound = CannotMoveThisRound,
                CannotAssignApNextRound = CannotAssignApNextRound,
                CannotAssignApThisRound = CannotAssignApThisRound,
                NegateNextAttackThisRound = NegateNextAttackThisRound,
                BayanihanRiverIgnoreThisRound = BayanihanRiverIgnoreThisRound
            };
        }
    }

    public sealed class PlayerState
    {
        public Faction Faction;
        public CommanderType Commander;
        public int Cp = GameConstants.StartingCp;
        public int KampamentoHp = GameConstants.KampamentoMaxHp;
        public int DangalMeter;
        public bool IlustradoWeatherSwapUsed;

        public List<DiskarteType> Hand = new List<DiskarteType>();
        public List<DiskarteType> Deck = new List<DiskarteType>();
        public List<DiskarteType> Discard = new List<DiskarteType>();
        public DiskarteType? LockedDiskarte;
        public bool SignatureArmed;
        public int EffectiveInitiative;
        public bool DiskarteCancelled;
        public List<UnitType> PendingDrafts = new List<UnitType>();

        // Round-scoped card/signature flags
        public bool AmbushActive;
        public bool NightRaidActive;
        public bool AgawArmasActive;
        public bool AlasNgLupaActive;
        public bool SigawNgPugadLawinActive;
        public bool FuegoActive;
        public List<int> MeleeAttackersThisRound = new List<int>();

        public int HandLimit => Commander == CommanderType.AngIlustrado
            ? GameConstants.IlustradoHandSize
            : GameConstants.DefaultHandSize;

        public PlayerState Clone()
        {
            return new PlayerState
            {
                Faction = Faction,
                Commander = Commander,
                Cp = Cp,
                KampamentoHp = KampamentoHp,
                DangalMeter = DangalMeter,
                IlustradoWeatherSwapUsed = IlustradoWeatherSwapUsed,
                Hand = new List<DiskarteType>(Hand),
                Deck = new List<DiskarteType>(Deck),
                Discard = new List<DiskarteType>(Discard),
                LockedDiskarte = LockedDiskarte,
                SignatureArmed = SignatureArmed,
                EffectiveInitiative = EffectiveInitiative,
                DiskarteCancelled = DiskarteCancelled,
                PendingDrafts = new List<UnitType>(PendingDrafts),
                AmbushActive = AmbushActive,
                NightRaidActive = NightRaidActive,
                AgawArmasActive = AgawArmasActive,
                AlasNgLupaActive = AlasNgLupaActive,
                SigawNgPugadLawinActive = SigawNgPugadLawinActive,
                FuegoActive = FuegoActive,
                MeleeAttackersThisRound = new List<int>(MeleeAttackersThisRound)
            };
        }
    }

    /// <summary>
    /// Complete pure C# game state for DANGAL V1.1. Supports deep Clone() for planning preview and undo.
    /// </summary>
    public sealed class BoardState
    {
        public int Round = 1;
        public MatchPhase Phase = MatchPhase.CommandAndWeather;
        public Faction BandilaHolder = Faction.Player2;
        public WeatherType ActiveWeather = WeatherType.Maaliwalas;
        public WeatherType ForecastWeather = WeatherType.Bagyo;
        public Queue<WeatherType> WeatherDeck = new Queue<WeatherType>();

        public HexState[] Hexes = new HexState[GameConstants.TotalHexes];
        public Dictionary<Faction, PlayerState> Players = new Dictionary<Faction, PlayerState>();
        public List<UnitState> Units = new List<UnitState>();
        public int NextUnitId = 1;

        public Faction Winner = Faction.Neutral;
        public VictoryType VictoryReason = VictoryType.None;
        public List<string> Log = new List<string>();

        public HexState GetHex(HexOffsetCoord c) => Hexes[c.ToIndex()];

        public UnitState GetUnitById(int id)
        {
            for (int i = 0; i < Units.Count; i++)
            {
                if (Units[i].Id == id && Units[i].IsAlive)
                    return Units[i];
            }
            return null;
        }

        public UnitState GetUnitAt(HexOffsetCoord c)
        {
            for (int i = 0; i < Units.Count; i++)
            {
                if (Units[i].IsAlive && Units[i].Coord == c)
                    return Units[i];
            }
            return null;
        }

        public List<UnitState> GetAliveUnits(Faction faction)
        {
            var result = new List<UnitState>();
            for (int i = 0; i < Units.Count; i++)
            {
                if (Units[i].IsAlive && Units[i].Owner == faction)
                    result.Add(Units[i]);
            }
            return result;
        }

        public int CountControlledBaryos(Faction faction)
        {
            int count = 0;
            for (int i = 0; i < Hexes.Length; i++)
            {
                var h = Hexes[i];
                if (h.BaseTerrain == TerrainType.Baryo && !h.IsWasteland && h.BaryoOwner == faction)
                    count++;
            }
            return count;
        }

        public int CountTotalAttrition(Faction faction)
        {
            int total = 0;
            for (int i = 0; i < Units.Count; i++)
            {
                if (Units[i].IsAlive && Units[i].Owner == faction)
                    total += Units[i].AttritionTokens;
            }
            return total;
        }

        public BoardState Clone()
        {
            var copy = new BoardState
            {
                Round = Round,
                Phase = Phase,
                BandilaHolder = BandilaHolder,
                ActiveWeather = ActiveWeather,
                ForecastWeather = ForecastWeather,
                WeatherDeck = new Queue<WeatherType>(WeatherDeck),
                Hexes = new HexState[Hexes.Length],
                Players = new Dictionary<Faction, PlayerState>(Players.Count),
                Units = new List<UnitState>(Units.Count),
                NextUnitId = NextUnitId,
                Winner = Winner,
                VictoryReason = VictoryReason,
                Log = new List<string>(Log)
            };

            for (int i = 0; i < Hexes.Length; i++)
                copy.Hexes[i] = Hexes[i].Clone();

            foreach (var kvp in Players)
                copy.Players[kvp.Key] = kvp.Value.Clone();

            for (int i = 0; i < Units.Count; i++)
                copy.Units.Add(Units[i].Clone());

            return copy;
        }
    }
}
