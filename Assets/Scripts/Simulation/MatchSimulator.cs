using System;
using System.Collections.Generic;
using Dangal.Core;

namespace Dangal.Simulation
{
    public enum SpecialActionKind
    {
        LantakaSetup,
        BuildTrench,
        BuildBridge,
        ClearOverlay
    }

    public sealed class CardTargetContext
    {
        public int? TargetUnitId;
        public int? SecondaryUnitId;
        public HexOffsetCoord? TargetHex;
        public List<HexOffsetCoord> IlogChain = new List<HexOffsetCoord>();
        public bool BayanihanRiverMode;
    }

    /// <summary>
    /// Pure C# deterministic V1.1 Match Simulator.
    /// Zero MonoBehaviour / UnityEngine dependencies so EditMode tests and cloned-board previews run cleanly.
    /// </summary>
    public static class MatchSimulator
    {
        public static Faction OpponentOf(Faction f) => f == Faction.Player1 ? Faction.Player2 : Faction.Player1;

        public static BoardState CreateNewMatch(
            int seed,
            bool mirrored,
            CommanderType p1Commander,
            CommanderType p2Commander,
            Faction bandilaHolder = Faction.Player2)
        {
            var map = MapGenerator.Generate(seed, mirrored);
            var rng = new Random(seed ^ 0x51A7);

            var state = new BoardState
            {
                Round = 1,
                Phase = MatchPhase.CommandAndWeather,
                BandilaHolder = bandilaHolder,
                ActiveWeather = WeatherType.Maaliwalas
            };

            for (int i = 0; i < GameConstants.TotalHexes; i++)
            {
                var gh = map.Hexes[i];
                state.Hexes[i] = new HexState
                {
                    Coord = gh.Coord,
                    BaseTerrain = gh.BaseTerrain,
                    KampamentoOwner = gh.IsKampamentoA ? Faction.Player1 : (gh.IsKampamentoB ? Faction.Player2 : Faction.Neutral),
                    BaryoOwner = Faction.Neutral
                };
            }

            // Weather deck: 4 non-clear weathers + 1 Maaliwalas shuffled
            var weathers = new List<WeatherType>
            {
                WeatherType.Bagyo,
                WeatherType.MatindingInit,
                WeatherType.MakapalNaHamog,
                WeatherType.Habagat,
                WeatherType.Maaliwalas
            };
            Shuffle(weathers, rng);
            state.ForecastWeather = weathers[0];
            for (int i = 1; i < weathers.Count; i++)
                state.WeatherDeck.Enqueue(weathers[i]);

            state.Players[Faction.Player1] = CreatePlayer(Faction.Player1, p1Commander, rng);
            state.Players[Faction.Player2] = CreatePlayer(Faction.Player2, p2Commander, rng);

            SpawnStartingArmy(state, Faction.Player1, MapGenerator.KampamentoACoord);
            SpawnStartingArmy(state, Faction.Player2, MapGenerator.KampamentoBCoord);

            BeginPhase1IncomeAndWeather(state);
            return state;
        }

        private static PlayerState CreatePlayer(Faction faction, CommanderType commander, Random rng)
        {
            var ps = new PlayerState
            {
                Faction = faction,
                Commander = commander,
                Cp = GameConstants.StartingCp,
                KampamentoHp = GameConstants.KampamentoMaxHp
            };

            foreach (DiskarteType dt in Enum.GetValues(typeof(DiskarteType)))
                ps.Deck.Add(dt);
            Shuffle(ps.Deck, rng);
            DrawUpToLimit(ps);
            return ps;
        }

        private static void SpawnStartingArmy(BoardState state, Faction faction, HexOffsetCoord kampCoord)
        {
            var neighbors = kampCoord.GetNeighbors();
            UnitType[] starters = { UnitType.CommandUnit, UnitType.Sandatahan, UnitType.Tiradores };
            int idx = 0;
            foreach (var n in neighbors)
            {
                if (idx >= starters.Length) break;
                if (state.GetUnitAt(n) != null) continue;
                SpawnUnit(state, faction, starters[idx++], n, newlyDeployed: false);
            }
        }

        public static UnitState SpawnUnit(BoardState state, Faction owner, UnitType type, HexOffsetCoord coord, bool newlyDeployed)
        {
            var rule = RulesDatabase.GetUnit(type);
            var u = new UnitState
            {
                Id = state.NextUnitId++,
                Type = type,
                Owner = owner,
                Coord = coord,
                Hp = rule.MaxHp,
                MaxHp = rule.MaxHp,
                NewlyDeployedThisRound = newlyDeployed
            };
            state.Units.Add(u);
            return u;
        }

        public static void BeginPhase1IncomeAndWeather(BoardState state)
        {
            if (state.Winner != Faction.Neutral) return;

            state.Phase = MatchPhase.CommandAndWeather;

            // Weather schedule: Rounds 1-2 Maaliwalas; Rounds 3, 5, 7, 9 (and 11 for R9 forecast) promote Forecast
            if (GameConstants.IsWeatherTransitionRound(state.Round))
            {
                state.ActiveWeather = state.ForecastWeather;
                if (state.WeatherDeck.Count > 0)
                    state.ForecastWeather = state.WeatherDeck.Dequeue();
                state.Log.Add($"[R{state.Round}] Weather shifts to {RulesDatabase.GetWeather(state.ActiveWeather).Name}. Forecast: {RulesDatabase.GetWeather(state.ForecastWeather).Name}.");
            }
            else if (state.Round == 1)
            {
                state.ActiveWeather = WeatherType.Maaliwalas;
                state.Log.Add($"[R1] Clear Skies (Maaliwalas). Forecast: {RulesDatabase.GetWeather(state.ForecastWeather).Name}.");
            }

            // Both players gain +1 CP per controlled Baryo (including Round 1)
            foreach (Faction f in new[] { Faction.Player1, Faction.Player2 })
            {
                int baryos = state.CountControlledBaryos(f);
                int gain = baryos * GameConstants.BaryoIncomePerRound;
                state.Players[f].Cp += gain;
                state.Log.Add($"[R{state.Round}] {f} collects +{gain} CP ({baryos} Baryos). Total CP: {state.Players[f].Cp}.");
            }
        }

        public static bool UseIlustradoWeatherSwap(BoardState state, Faction faction, WeatherType chosenWeather)
        {
            var p = state.Players[faction];
            if (p.Commander != CommanderType.AngIlustrado || p.IlustradoWeatherSwapUsed)
                return false;
            p.IlustradoWeatherSwapUsed = true;
            state.ForecastWeather = chosenWeather;
            state.Log.Add($"[R{state.Round}] {faction} (Ang Ilustrado) replaced Forecast with {RulesDatabase.GetWeather(chosenWeather).Name}.");
            return true;
        }

        public static bool DraftUnit(BoardState state, Faction faction, UnitType type)
        {
            if (type == UnitType.CommandUnit || type == UnitType.Kampamento) return false;
            var p = state.Players[faction];
            var rule = RulesDatabase.GetUnit(type);
            int currentCount = state.GetAliveUnits(faction).Count + p.PendingDrafts.Count;
            if (currentCount >= GameConstants.MaxArmySize) return false;
            if (p.Cp < rule.CostCp) return false;

            p.Cp -= rule.CostCp;
            p.PendingDrafts.Add(type);
            state.Log.Add($"[R{state.Round}] {faction} drafted {rule.DisplayName} ({rule.CostCp} CP).");
            return true;
        }

        public static bool AssignAp(BoardState state, Faction faction, int unitId, int ap)
        {
            if (ap < 0 || ap > GameConstants.MaxApPerUnit) return false;
            var unit = state.GetUnitById(unitId);
            if (unit == null || unit.Owner != faction) return false;
            if (ap > 0 && (unit.NewlyDeployedThisRound || unit.IsBroken || unit.CannotAssignApThisRound))
                return false;

            int otherAp = 0;
            foreach (var u in state.GetAliveUnits(faction))
            {
                if (u.Id != unitId) otherAp += u.AssignedAp;
            }
            if (otherAp + ap > GameConstants.ApPerRound) return false;

            unit.AssignedAp = ap;
            unit.RemainingAp = ap;
            return true;
        }

        public static bool LockInCommand(BoardState state, Faction faction, DiskarteType? card, bool armSignature)
        {
            var p = state.Players[faction];
            if (card.HasValue && !p.Hand.Contains(card.Value)) return false;
            if (armSignature && p.DangalMeter < GameConstants.DangalMeterMax) return false;

            p.LockedDiskarte = card;
            p.EffectiveInitiative = card.HasValue ? RulesDatabase.GetDiskarte(card.Value).Initiative : 0;
            p.DiskarteCancelled = false;

            if (armSignature)
            {
                p.DangalMeter = 0;
                p.SignatureArmed = true;
            }
            else
            {
                p.SignatureArmed = false;
            }

            return true;
        }

        /// <summary>
        /// Step 0 [Before Reveal]: Pag-espiya reveals opponent card and may swap with another card in hand (uses swapped card's printed Initiative).
        /// </summary>
        public static bool ExecuteStep0PagEspiya(BoardState state, Faction caster, DiskarteType? swapToCard)
        {
            var p = state.Players[caster];
            if (p.LockedDiskarte != DiskarteType.PagEspiya) return false;

            if (swapToCard.HasValue && swapToCard.Value != DiskarteType.PagEspiya && p.Hand.Contains(swapToCard.Value))
            {
                p.Hand.Remove(DiskarteType.PagEspiya);
                p.Discard.Add(DiskarteType.PagEspiya);
                p.LockedDiskarte = swapToCard.Value;
                p.EffectiveInitiative = RulesDatabase.GetDiskarte(swapToCard.Value).Initiative;
                state.Log.Add($"[R{state.Round}] {caster} used Pag-espiya and swapped to {RulesDatabase.GetDiskarte(swapToCard.Value).Name} (Init {p.EffectiveInitiative}).");
            }
            else
            {
                state.Log.Add($"[R{state.Round}] {caster} resolved Pag-espiya (kept Init {p.EffectiveInitiative}).");
            }
            return true;
        }

        public static List<Faction> GetInitiativeOrder(BoardState state)
        {
            int init1 = state.Players[Faction.Player1].EffectiveInitiative;
            int init2 = state.Players[Faction.Player2].EffectiveInitiative;
            if (init1 > init2) return new List<Faction> { Faction.Player1, Faction.Player2 };
            if (init2 > init1) return new List<Faction> { Faction.Player2, Faction.Player1 };
            return state.BandilaHolder == Faction.Player1
                ? new List<Faction> { Faction.Player1, Faction.Player2 }
                : new List<Faction> { Faction.Player2, Faction.Player1 };
        }

        public static List<HexOffsetCoord> GetLegalDeployHexes(BoardState state, Faction faction, UnitType unitType)
        {
            var result = new List<HexOffsetCoord>();
            var anchors = new List<HexOffsetCoord>();
            anchors.Add(faction == Faction.Player1 ? MapGenerator.KampamentoACoord : MapGenerator.KampamentoBCoord);

            if (unitType != UnitType.Lantaka)
            {
                foreach (var h in state.Hexes)
                {
                    if (h.BaseTerrain == TerrainType.Baryo && !h.IsWasteland && h.BaryoOwner == faction)
                        anchors.Add(h.Coord);
                }
            }

            var seen = new HashSet<HexOffsetCoord>();
            foreach (var anchor in anchors)
            {
                foreach (var n in anchor.GetNeighbors())
                {
                    if (!seen.Add(n)) continue;
                    var hex = state.GetHex(n);
                    if (hex.KampamentoOwner != Faction.Neutral) continue;
                    if (state.GetUnitAt(n) != null) continue;
                    if (unitType == UnitType.Kabalyero && hex.BaseTerrain == TerrainType.Kasukalan) continue;
                    if (hex.BaseTerrain == TerrainType.Ilog && state.ActiveWeather == WeatherType.Bagyo && !hex.HasBridge &&
                        state.Players[faction].Commander != CommanderType.AngTagapamayapa) continue;
                    result.Add(n);
                }
            }
            return result;
        }

        public static void ExecuteStep1RevealAndDeploy(
            BoardState state,
            Func<Faction, UnitType, List<HexOffsetCoord>, HexOffsetCoord?> chooseDeployHex = null)
        {
            state.Phase = MatchPhase.RevealAndResolve;
            var order = GetInitiativeOrder(state);

            foreach (var f in order)
            {
                var p = state.Players[f];
                foreach (var unitType in p.PendingDrafts)
                {
                    var legal = GetLegalDeployHexes(state, f, unitType);
                    if (legal.Count == 0)
                    {
                        p.Cp += RulesDatabase.GetUnit(unitType).CostCp;
                        state.Log.Add($"[R{state.Round}] {f} had no legal deploy hex for {RulesDatabase.GetUnit(unitType).DisplayName}; CP refunded.");
                        continue;
                    }

                    HexOffsetCoord chosen = chooseDeployHex != null
                        ? (chooseDeployHex(f, unitType, legal) ?? legal[0])
                        : legal[0];
                    if (!legal.Contains(chosen)) chosen = legal[0];

                    SpawnUnit(state, f, unitType, chosen, newlyDeployed: true);
                    state.Log.Add($"[R{state.Round}] {f} deployed {RulesDatabase.GetUnit(unitType).DisplayName} at {chosen}.");
                }
                p.PendingDrafts.Clear();
            }
        }

        public static void ExecuteStep2CardStep(
            BoardState state,
            CardTargetContext p1Targets = null,
            CardTargetContext p2Targets = null)
        {
            p1Targets ??= new CardTargetContext();
            p2Targets ??= new CardTargetContext();

            // Signatures resolve at Initiative 10; if Ang Ilustrado uses Putol na Telegrapo, cancel opponent Diskarte & Init -> 0
            var entries = new List<(Faction faction, bool isSig, int init)>();
            foreach (var f in new[] { Faction.Player1, Faction.Player2 })
            {
                var p = state.Players[f];
                if (p.LockedDiskarte.HasValue)
                    entries.Add((f, false, RulesDatabase.GetDiskarte(p.LockedDiskarte.Value).Initiative));
                if (p.SignatureArmed)
                    entries.Add((f, true, RulesDatabase.GetCommander(p.Commander).SignatureInitiative));
            }

            entries.Sort((a, b) =>
            {
                int cmp = b.init.CompareTo(a.init);
                if (cmp != 0) return cmp;
                if (a.faction == b.faction) return a.isSig.CompareTo(b.isSig); // Diskarte before Signature
                return a.faction == state.BandilaHolder ? -1 : 1;
            });

            foreach (var entry in entries)
            {
                var p = state.Players[entry.faction];
                var targets = entry.faction == Faction.Player1 ? p1Targets : p2Targets;

                if (entry.isSig)
                {
                    ResolveSignatureCard(state, entry.faction, targets);
                }
                else if (p.LockedDiskarte.HasValue && !p.DiskarteCancelled)
                {
                    ResolveDiskarteCard(state, entry.faction, p.LockedDiskarte.Value, targets);
                    p.Hand.Remove(p.LockedDiskarte.Value);
                    p.Discard.Add(p.LockedDiskarte.Value);
                }
            }
        }

        private static void ResolveDiskarteCard(BoardState state, Faction caster, DiskarteType card, CardTargetContext ctx)
        {
            var p = state.Players[caster];
            switch (card)
            {
                case DiskarteType.Ambush:
                    p.AmbushActive = true;
                    break;
                case DiskarteType.PagsalakaySaHatinggabi:
                    p.NightRaidActive = true;
                    break;
                case DiskarteType.AgawArmas:
                    p.AgawArmasActive = true;
                    break;
                case DiskarteType.AlasNgLupa:
                    p.AlasNgLupaActive = true;
                    break;
                case DiskarteType.PangUuto:
                    if (ctx.TargetUnitId.HasValue && ctx.TargetHex.HasValue)
                    {
                        var enemy = state.GetUnitById(ctx.TargetUnitId.Value);
                        if (enemy != null && enemy.Owner != caster && enemy.Coord.DistanceTo(ctx.TargetHex.Value) == 1 &&
                            state.GetUnitAt(ctx.TargetHex.Value) == null &&
                            state.GetHex(ctx.TargetHex.Value).KampamentoOwner == Faction.Neutral)
                        {
                            enemy.Coord = ctx.TargetHex.Value;
                            state.Log.Add($"[R{state.Round}] Pang-uuto pushed {enemy.Rule.DisplayName} to {ctx.TargetHex.Value}.");
                        }
                    }
                    break;
                case DiskarteType.BasangPolbura:
                    if (ctx.TargetUnitId.HasValue)
                    {
                        var enemy = state.GetUnitById(ctx.TargetUnitId.Value);
                        if (enemy != null && enemy.Owner != caster &&
                            (enemy.Rule.HasKeyword(UnitKeyword.Ranged) || enemy.Rule.HasKeyword(UnitKeyword.Artillery)))
                        {
                            enemy.NegateNextAttackThisRound = true;
                            state.Log.Add($"[R{state.Round}] Basang Polbura negated {enemy.Rule.DisplayName}'s next attack.");
                        }
                    }
                    break;
                case DiskarteType.Bayanihan:
                    if (ctx.BayanihanRiverMode && ctx.TargetUnitId.HasValue)
                    {
                        var u = state.GetUnitById(ctx.TargetUnitId.Value);
                        if (u != null && u.Owner == caster && u.Rule.HasKeyword(UnitKeyword.Heavy))
                            u.BayanihanRiverIgnoreThisRound = true;
                    }
                    else
                    {
                        foreach (var idOpt in new[] { ctx.TargetUnitId, ctx.SecondaryUnitId })
                        {
                            if (!idOpt.HasValue) continue;
                            var u = state.GetUnitById(idOpt.Value);
                            if (u != null && u.Owner == caster)
                            {
                                u.AttritionTokens = Math.Max(0, u.AttritionTokens - 1);
                                u.Hp = Math.Min(u.MaxHp, u.Hp + 1);
                            }
                        }
                    }
                    break;
                case DiskarteType.TulongNgBaryo:
                    if (ctx.TargetUnitId.HasValue)
                    {
                        var u = state.GetUnitById(ctx.TargetUnitId.Value);
                        if (u != null && u.Owner == caster)
                        {
                            var h = state.GetHex(u.Coord);
                            if (h.BaseTerrain == TerrainType.Baryo && !h.IsWasteland && h.BaryoOwner == caster)
                            {
                                u.AttritionTokens = 0;
                                u.Hp = Math.Min(u.MaxHp, u.Hp + 2);
                            }
                        }
                    }
                    break;
                case DiskarteType.Balatik:
                    if (ctx.TargetHex.HasValue)
                    {
                        var h = state.GetHex(ctx.TargetHex.Value);
                        if (h.KampamentoOwner == Faction.Neutral && state.GetUnitAt(h.Coord) == null)
                            h.BalatikOwner = caster;
                    }
                    break;
                case DiskarteType.KumakalamNaSikmura:
                    if (ctx.TargetUnitId.HasValue)
                    {
                        var enemy = state.GetUnitById(ctx.TargetUnitId.Value);
                        if (enemy != null && enemy.Owner != caster && !IsUnitSupplied(state, enemy))
                        {
                            enemy.AttritionTokens++;
                            enemy.CannotAssignApNextRound = true;
                            state.Log.Add($"[R{state.Round}] Kumakalam na Sikmura struck unsupplied {enemy.Rule.DisplayName} (+1 Attrition, no AP next round).");
                        }
                    }
                    break;
                case DiskarteType.LasonSaBalon:
                    if (ctx.TargetHex.HasValue)
                    {
                        var h = state.GetHex(ctx.TargetHex.Value);
                        if (h.BaseTerrain == TerrainType.Baryo && !h.IsWasteland)
                            h.LasonOwner = caster;
                    }
                    break;
            }
        }

        private static void ResolveSignatureCard(BoardState state, Faction caster, CardTargetContext ctx)
        {
            var p = state.Players[caster];
            switch (p.Commander)
            {
                case CommanderType.AngSupremo:
                    p.SigawNgPugadLawinActive = true;
                    break;
                case CommanderType.AngHeneral:
                    p.FuegoActive = true;
                    break;
                case CommanderType.AngIlustrado:
                    var opp = state.Players[OpponentOf(caster)];
                    opp.DiskarteCancelled = true;
                    opp.EffectiveInitiative = 0;
                    state.Log.Add($"[R{state.Round}] Putol na Telegrapo cancelled {opp.Faction}'s Diskarte!");
                    break;
                case CommanderType.AngTagapamayapa:
                    int count = Math.Min(3, ctx.IlogChain.Count);
                    for (int i = 0; i < count; i++)
                    {
                        var h = state.GetHex(ctx.IlogChain[i]);
                        if (h.BaseTerrain != TerrainType.Ilog) continue;
                        var enemy = state.GetUnitAt(h.Coord);
                        if (enemy == null || enemy.Owner == caster) continue;
                        HexOffsetCoord? pushDest = null;
                        foreach (var n in enemy.Coord.GetNeighbors())
                        {
                            var nh = state.GetHex(n);
                            if (nh.KampamentoOwner == Faction.Neutral && state.GetUnitAt(n) == null)
                            {
                                pushDest = n;
                                break;
                            }
                        }
                        if (pushDest.HasValue)
                        {
                            enemy.Coord = pushDest.Value;
                            ApplyDirectDamage(state, enemy, 2, caster);
                        }
                        else
                        {
                            ApplyDirectDamage(state, enemy, 3, caster);
                        }
                    }
                    break;
            }
        }

        public static bool IsUnitSupplied(BoardState state, UnitState unit)
        {
            var start = unit.Coord;
            var startHex = state.GetHex(start);
            if (IsSupplySourceFor(startHex, unit.Owner)) return true;

            var visited = new HashSet<HexOffsetCoord> { start };
            var queue = new Queue<(HexOffsetCoord coord, int dist)>();
            queue.Enqueue((start, 0));

            while (queue.Count > 0)
            {
                var (curr, dist) = queue.Dequeue();
                if (dist >= GameConstants.SupplyMaxRange) continue;

                foreach (var n in curr.GetNeighbors())
                {
                    if (!visited.Add(n)) continue;
                    var hex = state.GetHex(n);
                    if (hex.KampamentoOwner == OpponentOf(unit.Owner)) continue;
                    var occ = state.GetUnitAt(n);
                    if (occ != null && occ.Owner != unit.Owner) continue;
                    if (hex.BaseTerrain == TerrainType.Ilog && state.ActiveWeather == WeatherType.Bagyo && !hex.HasBridge)
                        continue;

                    if (IsSupplySourceFor(hex, unit.Owner))
                        return true;

                    queue.Enqueue((n, dist + 1));
                }
            }
            return false;
        }

        private static bool IsSupplySourceFor(HexState hex, Faction faction)
        {
            if (hex.KampamentoOwner == faction) return true;
            return hex.BaseTerrain == TerrainType.Baryo && !hex.IsWasteland && hex.BaryoOwner == faction;
        }

        public static int GetEffectiveMovePoints(BoardState state, UnitState unit)
        {
            int move = unit.Rule.Move;
            if (state.Players[unit.Owner].NightRaidActive && unit.Rule.HasKeyword(UnitKeyword.Melee))
                move += 1;
            return move;
        }

        public static List<HexOffsetCoord> GetReachableMoveHexes(BoardState state, int unitId)
        {
            var result = new List<HexOffsetCoord>();
            var unit = state.GetUnitById(unitId);
            if (unit == null || unit.IsBroken || unit.CannotMoveThisRound || unit.MovedThisRound || unit.RemainingAp < GameConstants.MoveApCost)
                return result;

            int maxSteps = GetEffectiveMovePoints(state, unit);
            var bestCost = new Dictionary<HexOffsetCoord, int> { [unit.Coord] = 0 };
            var queue = new Queue<(HexOffsetCoord coord, int steps)>();
            queue.Enqueue((unit.Coord, 0));

            var owner = state.Players[unit.Owner];
            while (queue.Count > 0)
            {
                var (curr, steps) = queue.Dequeue();
                if (steps >= maxSteps) continue;

                foreach (var n in curr.GetNeighbors())
                {
                    var nh = state.GetHex(n);
                    if (nh.KampamentoOwner != Faction.Neutral) continue;
                    if (state.GetUnitAt(n) != null) continue;
                    if (unit.Type == UnitType.Kabalyero && nh.BaseTerrain == TerrainType.Kasukalan) continue;

                    bool riverBlocked = nh.BaseTerrain == TerrainType.Ilog &&
                                        state.ActiveWeather == WeatherType.Bagyo &&
                                        !nh.HasBridge &&
                                        owner.Commander != CommanderType.AngTagapamayapa &&
                                        !unit.BayanihanRiverIgnoreThisRound;
                    if (riverBlocked) continue;

                    int nextSteps = steps + 1;
                    if (bestCost.TryGetValue(n, out int prev) && prev <= nextSteps) continue;
                    bestCost[n] = nextSteps;
                    result.Add(n);

                    // Check if entering this hex stops movement
                    bool stopsHere = false;
                    if (nh.BaseTerrain == TerrainType.Kasukalan)
                    {
                        bool ignoresJungle = unit.Type == UnitType.MakabebeScouts ||
                                             unit.Type == UnitType.Sandatahan ||
                                             (owner.Commander == CommanderType.AngSupremo && unit.Rule.HasKeyword(UnitKeyword.Infantry));
                        if (!ignoresJungle) stopsHere = true;
                    }
                    else if (nh.BaseTerrain == TerrainType.Ilog && !nh.HasBridge)
                    {
                        bool ignoresRiver = unit.Type == UnitType.MakabebeScouts ||
                                            owner.Commander == CommanderType.AngTagapamayapa ||
                                            unit.BayanihanRiverIgnoreThisRound;
                        if (!ignoresRiver) stopsHere = true;
                    }
                    else if (nh.BaseTerrain == TerrainType.Kapatagan && state.ActiveWeather == WeatherType.Bagyo)
                    {
                        stopsHere = true;
                    }
                    if (nh.IsWasteland && nh.WastelandOwner != unit.Owner)
                    {
                        stopsHere = true;
                    }

                    if (!stopsHere)
                        queue.Enqueue((n, nextSteps));
                }
            }
            return result;
        }

        public static bool ExecuteStep3MoveUnit(BoardState state, int unitId, HexOffsetCoord dest)
        {
            var unit = state.GetUnitById(unitId);
            if (unit == null) return false;
            var reachable = GetReachableMoveHexes(state, unitId);
            if (!reachable.Contains(dest)) return false;

            var originHex = state.GetHex(unit.Coord);
            var destHex = state.GetHex(dest);
            int dist = unit.Coord.DistanceTo(dest);

            // Alas ng Lupa reaction on leaving Baryo or Kasukalan
            var owner = state.Players[unit.Owner];
            if (owner.AlasNgLupaActive && (originHex.BaseTerrain == TerrainType.Baryo || originHex.BaseTerrain == TerrainType.Kasukalan))
            {
                originHex.IsWasteland = true;
                originHex.WastelandOwner = unit.Owner;
                originHex.BaryoOwner = Faction.Neutral;
                originHex.HasTrench = false;
            }

            unit.Coord = dest;
            unit.RemainingAp -= GameConstants.MoveApCost;
            unit.MovedThisRound = true;
            unit.HexesMovedThisRound += dist;
            if (unit.Type == UnitType.Lantaka)
                unit.IsSetup = false;

            // Matinding Init: moving >1 hex inflicts +1 Attrition unless ending in Ilog
            if (state.ActiveWeather == WeatherType.MatindingInit && dist > 1 && destHex.BaseTerrain != TerrainType.Ilog)
            {
                unit.AttritionTokens++;
                state.Log.Add($"[R{state.Round}] Matinding Init: {unit.Rule.DisplayName} took +1 Attrition for moving {dist} hexes.");
            }

            // Balatik trap
            if (destHex.BalatikOwner != Faction.Neutral && destHex.BalatikOwner != unit.Owner)
            {
                var trapOwner = destHex.BalatikOwner;
                destHex.BalatikOwner = Faction.Neutral;
                unit.CannotMoveNextRound = true;
                ApplyDirectDamage(state, unit, 1, trapOwner);
                state.Log.Add($"[R{state.Round}] {unit.Rule.DisplayName} triggered Balatik at {dest} (-1 HP, immobilized next round).");
            }

            // Lason sa Balon
            if (unit.IsAlive && destHex.LasonOwner != Faction.Neutral && destHex.LasonOwner != unit.Owner)
            {
                destHex.LasonOwner = Faction.Neutral;
                unit.AttritionTokens++;
                state.Log.Add($"[R{state.Round}] {unit.Rule.DisplayName} triggered Lason sa Balon at {dest} (+1 Attrition).");
            }

            // Ambush reaction
            var opp = state.Players[OpponentOf(unit.Owner)];
            if (unit.IsAlive && opp.AmbushActive)
            {
                foreach (var n in dest.GetNeighbors())
                {
                    var enemy = state.GetUnitAt(n);
                    if (enemy != null && enemy.Owner == opp.Faction && state.GetHex(n).BaseTerrain == TerrainType.Kasukalan)
                    {
                        ApplyDirectDamage(state, unit, 2, opp.Faction);
                        state.Log.Add($"[R{state.Round}] Ambush! {enemy.Rule.DisplayName} dealt 2 DMG to {unit.Rule.DisplayName}.");
                        break;
                    }
                }
            }

            return true;
        }

        public static (int minRange, int maxRange) GetAttackRange(BoardState state, UnitState attacker)
        {
            var rule = attacker.Rule;
            int minR = rule.MinRange;
            int maxR = rule.MaxRange;
            var hex = state.GetHex(attacker.Coord);

            if (rule.HasKeyword(UnitKeyword.Ranged) && hex.BaseTerrain == TerrainType.Burol &&
                state.ActiveWeather != WeatherType.MakapalNaHamog)
            {
                maxR += 1;
            }

            if (state.ActiveWeather == WeatherType.Habagat &&
                (rule.HasKeyword(UnitKeyword.Ranged) || rule.HasKeyword(UnitKeyword.Artillery)))
            {
                maxR = Math.Max(minR, maxR - 1);
            }

            if (state.ActiveWeather == WeatherType.MakapalNaHamog)
            {
                int cap = attacker.Type == UnitType.Lantaka ? 2 : 1;
                maxR = Math.Min(maxR, cap);
                minR = Math.Min(minR, maxR);
            }

            return (minR, maxR);
        }

        public static bool CanAttackTarget(BoardState state, UnitState attacker, HexOffsetCoord targetCoord)
        {
            if (attacker == null || !attacker.IsAlive || attacker.IsBroken || attacker.RemainingAp < GameConstants.AttackApCost)
                return false;

            var owner = state.Players[attacker.Owner];
            int maxAttacks = (attacker.Type == UnitType.Lantaka && owner.FuegoActive) ? 2 : 1;
            if (attacker.AttacksPerformedThisRound >= maxAttacks) return false;
            if (attacker.Type == UnitType.Lantaka && !attacker.IsSetup) return false;

            int dist = attacker.Coord.DistanceTo(targetCoord);
            var (minR, maxR) = GetAttackRange(state, attacker);
            if (dist < minR || dist > maxR) return false;

            var targetHex = state.GetHex(targetCoord);
            if (targetHex.KampamentoOwner == OpponentOf(attacker.Owner))
                return true;

            var defender = state.GetUnitAt(targetCoord);
            if (defender == null || defender.Owner == attacker.Owner) return false;

            // Stealth check for Macabebe Scouts
            var defHex = state.GetHex(defender.Coord);
            bool hasStealth = defender.Type == UnitType.MakabebeScouts && !defender.IsRevealedInKasukalan &&
                              (defHex.BaseTerrain == TerrainType.Kasukalan ||
                               (state.ActiveWeather == WeatherType.MakapalNaHamog && defHex.BaseTerrain == TerrainType.Kapatagan));
            if (hasStealth && dist > 1) return false;

            // Pagsalakay sa Hatinggabi: Friendly Melee cannot be targeted from >1 hex away
            if (state.Players[defender.Owner].NightRaidActive && defender.Rule.HasKeyword(UnitKeyword.Melee) && dist > 1)
                return false;

            return true;
        }

        public static bool ExecuteStep4Attack(BoardState state, int attackerId, HexOffsetCoord targetCoord)
        {
            var attacker = state.GetUnitById(attackerId);
            if (!CanAttackTarget(state, attacker, targetCoord)) return false;

            attacker.RemainingAp -= GameConstants.AttackApCost;
            attacker.AttackedThisRound = true;
            attacker.AttacksPerformedThisRound++;
            if (attacker.Type == UnitType.MakabebeScouts)
                attacker.IsRevealedInKasukalan = true;

            var owner = state.Players[attacker.Owner];
            if (attacker.Rule.HasKeyword(UnitKeyword.Melee) && !owner.MeleeAttackersThisRound.Contains(attacker.Id))
                owner.MeleeAttackersThisRound.Add(attacker.Id);

            if (attacker.NegateNextAttackThisRound)
            {
                attacker.NegateNextAttackThisRound = false;
                state.Log.Add($"[R{state.Round}] {attacker.Rule.DisplayName}'s attack was negated by Basang Polbura!");
                return true;
            }

            var targetHex = state.GetHex(targetCoord);
            if (targetHex.KampamentoOwner == OpponentOf(attacker.Owner))
            {
                var bd = DamageCalculator.CalculateVsKampamento(state, attacker, targetHex.KampamentoOwner);
                var opp = state.Players[targetHex.KampamentoOwner];
                opp.KampamentoHp = Math.Max(0, opp.KampamentoHp - bd.FinalDamage);
                state.Log.Add($"[R{state.Round}] {attacker.Rule.DisplayName} hit Kampamento for {bd.FinalDamage} DMG (HP: {opp.KampamentoHp}/{GameConstants.KampamentoMaxHp}).");
                CheckImmediateVictory(state);
                return true;
            }

            var defender = state.GetUnitAt(targetCoord);
            if (defender != null)
            {
                var bd = DamageCalculator.CalculateVsUnit(state, attacker, defender, isLantakaSplash: false);
                ApplyUnitCombatDamage(state, attacker, defender, bd.FinalDamage);
            }

            // Lantaka AoE: 1 splash damage to adjacent ENEMIES ONLY (no friendly fire)
            if (attacker.Type == UnitType.Lantaka)
            {
                foreach (var n in targetCoord.GetNeighbors())
                {
                    var splashTarget = state.GetUnitAt(n);
                    if (splashTarget != null && splashTarget.Owner != attacker.Owner)
                    {
                        var splashBd = DamageCalculator.CalculateVsUnit(state, attacker, splashTarget, isLantakaSplash: true);
                        ApplyUnitCombatDamage(state, attacker, splashTarget, splashBd.FinalDamage);
                    }
                }
            }

            return true;
        }

        private static void ApplyUnitCombatDamage(BoardState state, UnitState attacker, UnitState defender, int dmg)
        {
            defender.Hp = Math.Max(0, defender.Hp - dmg);
            state.Log.Add($"[R{state.Round}] {attacker.Rule.DisplayName} dealt {dmg} DMG to {defender.Rule.DisplayName} ({defender.Hp}/{defender.MaxHp} HP).");
            if (defender.Hp == 0)
            {
                OnUnitKilled(state, defender, attacker);
            }
        }

        private static void ApplyDirectDamage(BoardState state, UnitState target, int dmg, Faction sourceFaction)
        {
            target.Hp = Math.Max(0, target.Hp - dmg);
            if (target.Hp == 0)
            {
                OnUnitKilled(state, target, killer: null, killerFactionOverride: sourceFaction);
            }
        }

        private static void OnUnitKilled(BoardState state, UnitState victim, UnitState killer, Faction killerFactionOverride = Faction.Neutral)
        {
            Faction killerFaction = killer != null ? killer.Owner : killerFactionOverride;
            var victimPlayer = state.Players[victim.Owner];
            victimPlayer.DangalMeter = Math.Min(GameConstants.DangalMeterMax, victimPlayer.DangalMeter + 1);

            if (killerFaction != Faction.Neutral && killerFaction != victim.Owner)
            {
                var killerPlayer = state.Players[killerFaction];
                killerPlayer.DangalMeter = Math.Min(GameConstants.DangalMeterMax, killerPlayer.DangalMeter + 1);

                // Mga Tulisan Raid: steal 1 CP on kill
                if (killer != null && killer.Type == UnitType.MgaTulisan && victimPlayer.Cp > 0)
                {
                    victimPlayer.Cp--;
                    killerPlayer.Cp++;
                }

                // Agaw-Armas: steal 1 CP on Melee kill
                if (killer != null && killer.Rule.HasKeyword(UnitKeyword.Melee) && killerPlayer.AgawArmasActive && victimPlayer.Cp > 0)
                {
                    victimPlayer.Cp--;
                    killerPlayer.Cp++;
                }
            }

            if (victim.Type == UnitType.CommandUnit)
            {
                state.Winner = OpponentOf(victim.Owner);
                state.VictoryReason = VictoryType.Decapitation;
                state.Phase = MatchPhase.MatchEnded;
                state.Log.Add($"[R{state.Round}] DECAPITATION! {victim.Owner}'s Heneral was destroyed. {state.Winner} wins!");
            }
        }

        public static bool ExecuteStep4Special(BoardState state, int unitId, HexOffsetCoord targetHex, SpecialActionKind kind)
        {
            var unit = state.GetUnitById(unitId);
            if (unit == null || !unit.IsAlive || unit.IsBroken || unit.RemainingAp < GameConstants.SpecialApCost)
                return false;

            if (kind == SpecialActionKind.LantakaSetup)
            {
                if (unit.Type != UnitType.Lantaka || unit.IsSetup) return false;
                unit.RemainingAp -= GameConstants.SpecialApCost;
                unit.IsSetup = true;
                state.Log.Add($"[R{state.Round}] Lantaka at {unit.Coord} completed Setup.");
                return true;
            }

            if (unit.Coord.DistanceTo(targetHex) > 1) return false;
            var hex = state.GetHex(targetHex);
            var owner = state.Players[unit.Owner];

            if (kind == SpecialActionKind.BuildTrench)
            {
                bool canBuild = unit.Type == UnitType.Inhinyero ||
                                (owner.Commander == CommanderType.AngHeneral && unit.Rule.HasKeyword(UnitKeyword.Infantry));
                if (!canBuild || hex.BaseTerrain != TerrainType.Kapatagan || hex.IsWasteland || hex.HasTrench)
                    return false;
                unit.RemainingAp -= GameConstants.SpecialApCost;
                hex.HasTrench = true;
                state.Log.Add($"[R{state.Round}] {unit.Rule.DisplayName} built a Trench at {targetHex}.");
                return true;
            }

            if (unit.Type != UnitType.Inhinyero) return false;

            if (kind == SpecialActionKind.BuildBridge)
            {
                if (hex.BaseTerrain != TerrainType.Ilog || hex.HasBridge) return false;
                unit.RemainingAp -= GameConstants.SpecialApCost;
                hex.HasBridge = true;
                state.Log.Add($"[R{state.Round}] Inhinyero built a Bridge at {targetHex}.");
                return true;
            }

            if (kind == SpecialActionKind.ClearOverlay)
            {
                if (!hex.HasTrench && !hex.HasBridge && !hex.IsWasteland && hex.BalatikOwner == Faction.Neutral)
                    return false;
                unit.RemainingAp -= GameConstants.SpecialApCost;
                hex.HasTrench = false;
                hex.HasBridge = false;
                hex.IsWasteland = false;
                hex.WastelandOwner = Faction.Neutral;
                hex.BalatikOwner = Faction.Neutral;
                state.Log.Add($"[R{state.Round}] Inhinyero cleared overlays at {targetHex}.");
                return true;
            }

            return false;
        }

        public static void ExecuteStep5ControlStep(BoardState state)
        {
            foreach (var u in state.Units)
            {
                if (!u.IsAlive) continue;
                var h = state.GetHex(u.Coord);
                if (h.BaseTerrain != TerrainType.Baryo || h.IsWasteland) continue;
                if (h.BaryoOwner == u.Owner) continue;

                // Ensure no enemy adjacent/present (since single unit per hex, hex has no enemy)
                h.BaryoOwner = u.Owner;
                var p = state.Players[u.Owner];
                p.DangalMeter = Math.Min(GameConstants.DangalMeterMax, p.DangalMeter + 1);
                state.Log.Add($"[R{state.Round}] {u.Owner} captured Baryo at {h.Coord} (+1 Dangal).");
            }
        }

        public static void ExecutePhase4EndOfRound(BoardState state)
        {
            if (state.Winner != Faction.Neutral) return;
            state.Phase = MatchPhase.ResetAndAttrition;

            // 1. Sigaw ng Pugad Lawin Melee attackers gain +1 Attrition
            foreach (Faction f in new[] { Faction.Player1, Faction.Player2 })
            {
                var p = state.Players[f];
                if (p.SigawNgPugadLawinActive)
                {
                    foreach (int id in p.MeleeAttackersThisRound)
                    {
                        var u = state.GetUnitById(id);
                        if (u != null) u.AttritionTokens++;
                    }
                }
            }

            // 2. Habagat & Lason & Rest healing & Broken handling
            foreach (var u in state.Units)
            {
                if (!u.IsAlive) continue;
                var hex = state.GetHex(u.Coord);

                if (state.ActiveWeather == WeatherType.Habagat && hex.BaseTerrain == TerrainType.Ilog)
                    ApplyDirectDamage(state, u, 1, Faction.Neutral);
                if (!u.IsAlive) continue;

                if (hex.LasonOwner != Faction.Neutral && hex.LasonOwner != u.Owner)
                {
                    hex.LasonOwner = Faction.Neutral;
                    u.AttritionTokens++;
                }

                // Rest healing: on controlled Baryo with 0 AP assigned
                if (hex.BaseTerrain == TerrainType.Baryo && !hex.IsWasteland && hex.BaryoOwner == u.Owner && u.AssignedAp == 0)
                {
                    u.Hp = Math.Min(u.MaxHp, u.Hp + GameConstants.RestHealAmount);
                }

                // If unit was Broken THIS round, clear Broken and Attrition at end of this round
                if (u.IsBroken)
                {
                    u.IsBroken = false;
                    u.AttritionTokens = 0;
                }
                else if (u.AttritionTokens >= GameConstants.BrokenAttritionThreshold &&
                         u.Type != UnitType.GuwardiyaSibil &&
                         !IsAdjacentToFriendlyHeneral(state, u))
                {
                    u.IsBroken = true;
                }

                // Promote NextRound flags to active ThisRound flags (DO NOT clear in same round created!)
                u.CannotMoveThisRound = u.CannotMoveNextRound;
                u.CannotMoveNextRound = false;
                u.CannotAssignApThisRound = u.CannotAssignApNextRound;
                u.CannotAssignApNextRound = false;

                // Reset per-round unit state
                u.NewlyDeployedThisRound = false;
                u.AssignedAp = 0;
                u.RemainingAp = 0;
                u.MovedThisRound = false;
                u.HexesMovedThisRound = 0;
                u.AttackedThisRound = false;
                u.AttacksPerformedThisRound = 0;
                u.IsRevealedInKasukalan = false;
                u.NegateNextAttackThisRound = false;
                u.BayanihanRiverIgnoreThisRound = false;
            }

            // 3. Reset player round flags & draw back to hand limit
            foreach (Faction f in new[] { Faction.Player1, Faction.Player2 })
            {
                var p = state.Players[f];
                p.LockedDiskarte = null;
                p.SignatureArmed = false;
                p.EffectiveInitiative = 0;
                p.DiskarteCancelled = false;
                p.AmbushActive = false;
                p.NightRaidActive = false;
                p.AgawArmasActive = false;
                p.AlasNgLupaActive = false;
                p.SigawNgPugadLawinActive = false;
                p.FuegoActive = false;
                p.MeleeAttackersThisRound.Clear();
                DrawUpToLimit(p);
            }

            // 4. Pass Bandila token
            state.BandilaHolder = OpponentOf(state.BandilaHolder);

            // 5. Check Victory (Dominance 18/28, or Round 12 Territorial Control)
            if (CheckImmediateVictory(state)) return;

            int b1 = state.CountControlledBaryos(Faction.Player1);
            int b2 = state.CountControlledBaryos(Faction.Player2);
            if (b1 >= GameConstants.DominanceBaryoCount || b2 >= GameConstants.DominanceBaryoCount)
            {
                state.Winner = b1 >= GameConstants.DominanceBaryoCount ? Faction.Player1 : Faction.Player2;
                state.VictoryReason = VictoryType.TerritorialControl;
                state.Phase = MatchPhase.MatchEnded;
                state.Log.Add($"[R{state.Round}] DOMINANCE! {state.Winner} controls {Math.Max(b1, b2)}/28 Baryos!");
                return;
            }

            if (state.Round >= GameConstants.MaxRounds)
            {
                ResolveRound12Victory(state, b1, b2);
                return;
            }

            state.Round++;
            BeginPhase1IncomeAndWeather(state);
        }

        private static bool IsAdjacentToFriendlyHeneral(BoardState state, UnitState unit)
        {
            foreach (var n in unit.Coord.GetNeighbors())
            {
                var neighbor = state.GetUnitAt(n);
                if (neighbor != null && neighbor.Owner == unit.Owner && neighbor.Type == UnitType.CommandUnit)
                    return true;
            }
            return false;
        }

        public static bool CheckImmediateVictory(BoardState state)
        {
            if (state.Winner != Faction.Neutral) return true;

            if (state.Players[Faction.Player1].KampamentoHp <= 0)
            {
                state.Winner = Faction.Player2;
                state.VictoryReason = VictoryType.Supremacy;
                state.Phase = MatchPhase.MatchEnded;
                return true;
            }
            if (state.Players[Faction.Player2].KampamentoHp <= 0)
            {
                state.Winner = Faction.Player1;
                state.VictoryReason = VictoryType.Supremacy;
                state.Phase = MatchPhase.MatchEnded;
                return true;
            }
            return false;
        }

        private static void ResolveRound12Victory(BoardState state, int b1, int b2)
        {
            state.Phase = MatchPhase.MatchEnded;
            state.VictoryReason = VictoryType.TerritorialControl;

            if (b1 != b2) { state.Winner = b1 > b2 ? Faction.Player1 : Faction.Player2; return; }

            int a1 = state.CountTotalAttrition(Faction.Player1);
            int a2 = state.CountTotalAttrition(Faction.Player2);
            if (a1 != a2) { state.Winner = a1 < a2 ? Faction.Player1 : Faction.Player2; return; }

            int k1 = state.Players[Faction.Player1].KampamentoHp;
            int k2 = state.Players[Faction.Player2].KampamentoHp;
            if (k1 != k2) { state.Winner = k1 > k2 ? Faction.Player1 : Faction.Player2; return; }

            int c1 = state.Players[Faction.Player1].Cp;
            int c2 = state.Players[Faction.Player2].Cp;
            if (c1 != c2) { state.Winner = c1 > c2 ? Faction.Player1 : Faction.Player2; return; }

            state.Winner = state.BandilaHolder;
        }

        private static void DrawUpToLimit(PlayerState p)
        {
            int limit = p.HandLimit;
            while (p.Hand.Count < limit)
            {
                if (p.Deck.Count == 0)
                {
                    if (p.Discard.Count == 0) break;
                    p.Deck.AddRange(p.Discard);
                    p.Discard.Clear();
                }
                p.Hand.Add(p.Deck[0]);
                p.Deck.RemoveAt(0);
            }
        }

        private static void Shuffle<T>(IList<T> list, Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
