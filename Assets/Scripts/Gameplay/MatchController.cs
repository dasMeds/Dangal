using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Dangal.Core;
using Dangal.Grid;
using Dangal.Units;
using Dangal.Cards;
using Dangal.Combat;
using Dangal.Economy;
using Dangal.Terrain;
using Dangal.Weather;
using Dangal.Commands;
using Dangal.AI;
using Dangal.Audio;
using Dangal.CameraControl;
using Dangal.SaveSystem;
using Dangal.Simulation;

namespace Dangal.Gameplay
{
    /// <summary>
    /// Orchestrates the 4-phase round loop, simultaneous lock-in, initiative resolution,
    /// all 12 Diskarte & 4 Commander Signature effects, and match state transitions.
    /// </summary>
    public class MatchController : MonoBehaviour
    {
        public GridManager Grid;
        public UnitManager Units;
        public CardManager Cards;
        public WeatherManager Weather;
        public EconomyManager Economy;
        public IsometricCameraController CameraCtrl;
        public CombatVFXController Vfx;
        public CardPlayVfx CardVfx;
        public TabletopCardStage3D CardStage3D;
        public LivingWorldController LivingWorld;
        public StoryTutorialController StoryTutorial;

        public GameBalanceConfig Config => DangalDataRegistry.BalanceConfig;

        public int CurrentRound { get; private set; } = 1;
        public MatchPhase CurrentPhase { get; private set; } = MatchPhase.InitialDeployment;
        public Faction ActivePlanningFaction { get; private set; } = Faction.Player1;

        public CommanderType P1Commander { get; private set; }
        public CommanderType P2Commander { get; private set; }

        public PlayerLockInPlan P1Plan { get; private set; } = new PlayerLockInPlan { Owner = Faction.Player1 };
        public PlayerLockInPlan P2Plan { get; private set; } = new PlayerLockInPlan { Owner = Faction.Player2 };

        public int P1AvailableAp { get; private set; }
        public int P2AvailableAp { get; private set; }
        public int MaxApPerRound => GameSessionConfig.Mode == GameMode.Sandbox
            ? 12
            : (GameSessionConfig.Mode == GameMode.Campaign2v2 ? Config.APPerTeammate2v2 * 2 : Config.APPerRound1v1);

        public bool P1WeatherRedrawUsed { get; private set; }
        public bool P2WeatherRedrawUsed { get; private set; }

        // Per-round active card flags
        private bool _p1SigawActive;
        private bool _p2SigawActive;
        private bool _p1FuegoActive;
        private bool _p2FuegoActive;
        private bool _p1AmbushActive;
        private bool _p2AmbushActive;
        private bool _p1AgawArmasActive;
        private bool _p2AgawArmasActive;
        private bool _p1AlasNgLupaActive;
        private bool _p2AlasNgLupaActive;
        private bool _p1VolleyActive;
        private bool _p2VolleyActive;
        private bool _p1BayonetActive;
        private bool _p2BayonetActive;
        private bool _p1CrossfireActive;
        private bool _p2CrossfireActive;
        private bool _p1BarricadeActive;
        private bool _p2BarricadeActive;
        private bool _p1BurnUsedThisRound;
        private bool _p2BurnUsedThisRound;
        private int _p1ApModNextRound;
        private int _p2ApModNextRound;
        private bool _p1CutSupplyNextRound;
        private bool _p2CutSupplyNextRound;
        private bool _p1PilitNaMartsaNextRound;
        private bool _p2PilitNaMartsaNextRound;
        private bool _p1LihimNaDaanNextRound;
        private bool _p2LihimNaDaanNextRound;

        private readonly List<string> _combatLog = new List<string>();
        public IReadOnlyList<string> CombatLog => _combatLog;
        public event Action OnStateChanged;
        public event Action<int, string> OnRoundTransition;
        public event Action<string> OnLogAdded;
        public event Action<LockedCardSelection, LockedCardSelection, Faction, string> OnCardsRevealed;
        public event Action<string, List<HexCoord>, Action<HexCoord>> OnCardTargetPrompt;
        public event Action<Faction, LockedCardSelection, Action<DiskarteCardDefinition>> OnPagEspiyaPrompt;

        public BoardState SimState { get; private set; }
        public BoardState PreviewState { get; private set; }
        public MoveArrowVisualizer MoveArrows { get; private set; }
        public float AnimationSpeedMultiplier { get; set; } = 1f;

        private float _matchStartTime;
        private MatchStatistics _stats = new MatchStatistics();
        private bool _isResolving;

        private void Start()
        {
            DangalDataRegistry.EnsureInitialized();
            StartNewMatch();
        }

        public void StartNewMatch()
        {
            _matchStartTime = Time.time;
            _stats = new MatchStatistics();
            _combatLog.Clear();

            Config.CapBaryoIncome = GameSessionConfig.CapBaryoIncome;
            P1Commander = GameSessionConfig.Player1Commander;
            P2Commander = GameSessionConfig.Player2Commander;

            int seed = GameSessionConfig.MapSeed != 0 ? GameSessionConfig.MapSeed : Guid.NewGuid().GetHashCode();
            var genMap = MapGenerator.Generate(seed, GameSessionConfig.MirroredMap);
            Grid.GenerateFromV11Map(genMap);
            SimState = MatchSimulator.CreateNewMatch(seed, GameSessionConfig.MirroredMap, P1Commander, P2Commander);
            PreviewState = SimState.Clone();

            if (CameraCtrl != null)
            {
                CameraCtrl.ConfigureBounds(Grid.GetMapBounds());
                CameraCtrl.ResetCameraImmediate();
            }

            if (LivingWorld == null)
                LivingWorld = gameObject.GetComponent<LivingWorldController>() ?? gameObject.AddComponent<LivingWorldController>();
            LivingWorld.Initialize(FindAnyObjectByType<Light>());
            LivingWorld.ApplyRoundTimeOfDay(1);

            Units.ClearAllUnits();
            int startCp = GameSessionConfig.Mode == GameMode.Sandbox ? 99 : GameConstants.StartingCp;
            Economy.Initialize(startCp);

            int handSize = GameSessionConfig.Mode == GameMode.Sandbox ? 10 : GameConstants.DefaultHandSize;
            Cards.InitializeDecks(DangalDataRegistry.DiskarteCards, handSize);

            var sun = FindAnyObjectByType<Light>();
            Weather.Initialize(DangalDataRegistry.WeatherCards, sun, Grid);
            if (Vfx == null) Vfx = gameObject.AddComponent<CombatVFXController>();
            if (CardVfx == null) CardVfx = gameObject.AddComponent<CardPlayVfx>();
            if (MoveArrows == null) MoveArrows = gameObject.AddComponent<MoveArrowVisualizer>();
            MoveArrows.ClearAllArrows();
            if (CardStage3D == null)
            {
                var stageGo = new GameObject("TabletopCardStage3D");
                CardStage3D = stageGo.AddComponent<TabletopCardStage3D>();
            }
            CardStage3D.Initialize(CameraCtrl != null && CameraCtrl.TargetCamera != null ? CameraCtrl.TargetCamera.transform : null, Grid.MapRadius, Grid.HexOuterRadius);

            // Spawn Kampamentos + Heneral (Manual Starting Deployment before Round 1!)
            var hqDef = DangalDataRegistry.GetUnit(UnitType.Kampamento);
            Units.SpawnUnit(hqDef, Faction.Player1, Grid.Player1KampamentoCoord, Grid, hqDef.TokenSprite, DangalDataRegistry.CircleTokenSprite);
            Units.SpawnUnit(hqDef, Faction.Player2, Grid.Player2KampamentoCoord, Grid, hqDef.TokenSprite, DangalDataRegistry.CircleTokenSprite);
            Grid.GetTile(Grid.Player1KampamentoCoord)?.BuildKampamento3DModel(Faction.Player1);
            Grid.GetTile(Grid.Player2KampamentoCoord)?.BuildKampamento3DModel(Faction.Player2);

            var cmdDef = DangalDataRegistry.GetUnit(UnitType.CommandUnit);
            var p1CmdHex = FindFirstOpenNeighbor(Grid.Player1KampamentoCoord);
            var p2CmdHex = FindFirstOpenNeighbor(Grid.Player2KampamentoCoord);
            Units.SpawnUnit(cmdDef, Faction.Player1, p1CmdHex, Grid, cmdDef.TokenSprite, DangalDataRegistry.CircleTokenSprite);
            Units.SpawnUnit(cmdDef, Faction.Player2, p2CmdHex, Grid, cmdDef.TokenSprite, DangalDataRegistry.CircleTokenSprite);

            CurrentRound = 1;
            CurrentPhase = MatchPhase.InitialDeployment;
            ActivePlanningFaction = Faction.Player1;

            Log($"Match started (seed {seed}). Deploy your starting forces around Kampamento ({Economy.GetCP(Faction.Player1)} CP, Troop Cap {GameConstants.GetTroopCapForRound(1)}/8)!");
            if (GameSessionConfig.StoryTutorialMode)
            {
                if (StoryTutorial == null)
                    StoryTutorial = gameObject.GetComponent<StoryTutorialController>() ?? gameObject.AddComponent<StoryTutorialController>();
                StoryTutorial.Initialize(this);
            }
            OnStateChanged?.Invoke();
        }

        public int GetAliveTroopCount(Faction faction)
        {
            int count = 0;
            foreach (var u in Units.GetUnitsForFaction(faction))
                if (!u.IsStructure) count++;
            return count;
        }

        public int GetCurrentTroopCap() => GameConstants.GetTroopCapForRound(CurrentRound);

        public void ResetPlanningPreview()
        {
            if (SimState != null)
                PreviewState = SimState.Clone();
        }

        public string GetDamageForecastText(UnitInstance attacker, HexCoord targetCoord)
        {
            if (SimState == null || attacker == null) return string.Empty;
            var simAttacker = SimState.GetUnitAt(attacker.Coord.ToOffsetCoord());
            if (simAttacker == null) return string.Empty;

            var targetOffset = targetCoord.ToOffsetCoord();
            var targetHex = SimState.GetHex(targetOffset);
            if (targetHex.KampamentoOwner == MatchSimulator.OpponentOf(simAttacker.Owner))
                return DamageCalculator.CalculateVsKampamento(SimState, simAttacker, targetHex.KampamentoOwner).FormatFormula();

            var simDefender = SimState.GetUnitAt(targetOffset);
            if (simDefender != null && simDefender.Owner != simAttacker.Owner)
                return DamageCalculator.CalculateVsUnit(SimState, simAttacker, simDefender).FormatFormula();

            return string.Empty;
        }

        public bool TryRecruitUnit(UnitDefinition def, HexCoord coord, Faction faction)
        {
            if (def == null) return false;
            if (CurrentPhase != MatchPhase.InitialDeployment && CurrentPhase != MatchPhase.CommandAndWeather)
                return false;

            bool isInitial = CurrentPhase == MatchPhase.InitialDeployment;
            int cap = GetCurrentTroopCap();
            if (GetAliveTroopCount(faction) >= cap)
            {
                Log($"Cannot deploy {def.DisplayName}: Troop cap {cap}/{GameConstants.MaxArmySize} reached!");
                return false;
            }
            var valid = Units.GetValidDeploymentHexes(def, faction, Grid, isInitial);
            if (!valid.Contains(coord)) return false;
            if (!Economy.SpendCP(faction, def.CpCost)) return false;

            var spawned = Units.SpawnUnit(def, faction, coord, Grid, def.TokenSprite, DangalDataRegistry.CircleTokenSprite);
            if (spawned == null)
            {
                Economy.AddCP(faction, def.CpCost);
                return false;
            }

            if (faction == Faction.Player1) _stats.P1UnitsRecruited++;
            else _stats.P2UnitsRecruited++;

            AudioManager.Instance?.PlaySfx(SfxType.Click);
            Log($"{faction} deployed {def.DisplayName} at {coord}.");
            OnStateChanged?.Invoke();
            return true;
        }

        public void FinishInitialDeploymentOrCommandPhase()
        {
            if (CurrentPhase == MatchPhase.InitialDeployment)
            {
                if ((GameSessionConfig.Mode == GameMode.LocalHotseat1v1 || GameSessionConfig.Mode == GameMode.Sandbox) && ActivePlanningFaction == Faction.Player1)
                {
                    ActivePlanningFaction = Faction.Player2;
                    Log("Player 2: Deploy your starting forces (up to 6 CP).");
                    OnStateChanged?.Invoke();
                    return;
                }

                if (GameSessionConfig.Mode == GameMode.SinglePlayerAI)
                {
                    var aiBuys = AIController.PlanRecruitment(Faction.Player2, GameSessionConfig.Difficulty, Economy, Grid, Units, true);
                    foreach (var (def, c) in aiBuys)
                        TryRecruitUnit(def, c, Faction.Player2);
                }

                EnterCommandAndWeatherPhase();
            }
            else if (CurrentPhase == MatchPhase.CommandAndWeather)
            {
                if ((GameSessionConfig.Mode == GameMode.LocalHotseat1v1 || GameSessionConfig.Mode == GameMode.Sandbox) && ActivePlanningFaction == Faction.Player1)
                {
                    ActivePlanningFaction = Faction.Player2;
                    Log("Player 2: Recruit reinforcements or proceed to Lock-In.");
                    OnStateChanged?.Invoke();
                    return;
                }

                if (GameSessionConfig.Mode == GameMode.SinglePlayerAI)
                {
                    var aiBuys = AIController.PlanRecruitment(Faction.Player2, GameSessionConfig.Difficulty, Economy, Grid, Units, false);
                    foreach (var (def, c) in aiBuys)
                        TryRecruitUnit(def, c, Faction.Player2);
                }

                EnterLockInPhase(Faction.Player1);
            }
        }

        private void EnterCommandAndWeatherPhase()
        {
            CurrentPhase = MatchPhase.CommandAndWeather;
            ActivePlanningFaction = Faction.Player1;
            P1Plan.Clear();
            P2Plan.Clear();
            P1AvailableAp = Mathf.Max(1, MaxApPerRound + _p1ApModNextRound);
            P2AvailableAp = Mathf.Max(1, MaxApPerRound + _p2ApModNextRound);
            _p1ApModNextRound = _p2ApModNextRound = 0;
            _p1BurnUsedThisRound = _p2BurnUsedThisRound = false;
            if (_p1PilitNaMartsaNextRound)
            {
                _p1PilitNaMartsaNextRound = false;
                foreach (var u in Units.GetUnitsForFaction(Faction.Player1))
                    if (!u.IsStructure) u.NightRaidBuffActive = true;
                Log("P1 Pilit na Martsa (+1 Move) active this round!");
            }
            if (_p2PilitNaMartsaNextRound)
            {
                _p2PilitNaMartsaNextRound = false;
                foreach (var u in Units.GetUnitsForFaction(Faction.Player2))
                    if (!u.IsStructure) u.NightRaidBuffActive = true;
                Log("P2 Pilit na Martsa (+1 Move) active this round!");
            }
            if (_p1LihimNaDaanNextRound)
            {
                _p1LihimNaDaanNextRound = false;
                foreach (var u in Units.GetUnitsForFaction(Faction.Player1))
                    if (!u.IsStructure) u.HeavyRiverAutoCrossActive = true;
                Log("P1 Lihim na Daan (ignore River & Forest stops) active this round!");
            }
            if (_p2LihimNaDaanNextRound)
            {
                _p2LihimNaDaanNextRound = false;
                foreach (var u in Units.GetUnitsForFaction(Faction.Player2))
                    if (!u.IsStructure) u.HeavyRiverAutoCrossActive = true;
                Log("P2 Lihim na Daan (ignore River & Forest stops) active this round!");
            }
            Grid.SnapshotRoundStartBaryos();

            // Weather drawn on every odd round (1, 3, 5, 7, 9, ...)
            if (CurrentRound % 2 == 1)
            {
                var w = Weather.DrawWeatherForRound(CurrentRound);
                Log($"Round {CurrentRound} Weather: {w.WeatherName} ({w.Subtitle}) — {w.CombatUnitEffectsText}");
            }
            else
            {
                Log($"Round {CurrentRound} begins. Active Weather: {Weather.CurrentWeather?.WeatherName}");
            }

            if (CurrentRound > 1)
            {
                int p1Inc = Economy.CollectRoundIncome(Faction.Player1, Grid, Config);
                int p2Inc = Economy.CollectRoundIncome(Faction.Player2, Grid, Config);
                if (_p1CutSupplyNextRound && p1Inc > 0)
                {
                    int cut = Mathf.Min(3, p1Inc);
                    Economy.SpendCP(Faction.Player1, cut);
                    p1Inc -= cut;
                }
                if (_p2CutSupplyNextRound && p2Inc > 0)
                {
                    int cut = Mathf.Min(3, p2Inc);
                    Economy.SpendCP(Faction.Player2, cut);
                    p2Inc -= cut;
                }
                _p1CutSupplyNextRound = _p2CutSupplyNextRound = false;
                string incMsg = $"Income: P1 +{p1Inc} CP, P2 +{p2Inc} CP";
                Log($"Income collected: Player 1 +{p1Inc} CP, Player 2 +{p2Inc} CP.");
                OnRoundTransition?.Invoke(CurrentRound, incMsg);
            }

            LivingWorld?.ApplyRoundTimeOfDay(CurrentRound);
            StoryTutorial?.OnRoundStarted(CurrentRound);
            SaveCurrentState();
            OnStateChanged?.Invoke();
        }

        public bool TryUseIlustradoWeatherRedraw(Faction faction)
        {
            if (CurrentPhase != MatchPhase.CommandAndWeather) return false;
            CommanderType cmd = faction == Faction.Player1 ? P1Commander : P2Commander;
            if (cmd != CommanderType.AngIlustrado) return false;
            if (faction == Faction.Player1 && P1WeatherRedrawUsed) return false;
            if (faction == Faction.Player2 && P2WeatherRedrawUsed) return false;

            if (faction == Faction.Player1) P1WeatherRedrawUsed = true;
            else P2WeatherRedrawUsed = true;

            var w = Weather.RedrawWeather();
            Log($"{faction} (Ang Ilustrado) redrew Weather: {w.WeatherName}!");
            OnStateChanged?.Invoke();
            return true;
        }

        private void EnterLockInPhase(Faction faction)
        {
            ActivePlanningFaction = faction;
            CurrentPhase = faction == Faction.Player1 ? MatchPhase.LockInPlayer1 : MatchPhase.LockInPlayer2;

            Grid.UpdateTrapVisibility(faction);
            OnStateChanged?.Invoke();
        }

        public bool QueuePlannedAction(Faction faction, PlannedAction action)
        {
            var plan = faction == Faction.Player1 ? P1Plan : P2Plan;
            int avail = faction == Faction.Player1 ? P1AvailableAp : P2AvailableAp;

            if (action.ApCost > avail) return false;

            // Enforce max 2 AP per unit per round & max 1 Move / 1 Attack
            int unitPlannedAp = 0;
            bool unitHasMove = false;
            bool unitHasAttack = false;
            foreach (var a in plan.Actions)
            {
                if (a.UnitInstanceId == action.UnitInstanceId)
                {
                    unitPlannedAp += a.ApCost;
                    if (a.Type == ActionType.Move) unitHasMove = true;
                    if (a.Type == ActionType.Attack) unitHasAttack = true;
                }
            }

            bool sigFuego = plan.SelectedCard != null && plan.SelectedCard.IsSignatureCard &&
                            plan.SelectedCard.CommanderSignature != null &&
                            plan.SelectedCard.CommanderSignature.Type == CommanderType.AngHeneral;
            bool fuego = (faction == Faction.Player1 ? _p1FuegoActive : _p2FuegoActive) || sigFuego;
            var actorUnit = FindUnitById(action.UnitInstanceId);
            bool allowSecondLantakaShot = fuego && actorUnit != null && actorUnit.Definition.Type == UnitType.Lantaka;

            if (!allowSecondLantakaShot && unitPlannedAp + action.ApCost > Config.MaxAPPerUnitPerRound) return false;
            if (action.Type == ActionType.Move && unitHasMove) return false;
            if (action.Type == ActionType.Attack && unitHasAttack && !allowSecondLantakaShot) return false;

            plan.Actions.Add(action);
            plan.TotalApAllocated += action.ApCost;

            if (faction == Faction.Player1) P1AvailableAp -= action.ApCost;
            else P2AvailableAp -= action.ApCost;

            if (actorUnit != null)
            {
                if (action.Type == ActionType.Move)
                {
                    var fromTile = Grid.GetTile(actorUnit.Coord);
                    var toTile = Grid.GetTile(action.TargetCoord);
                    if (fromTile != null && toTile != null)
                        MoveArrows?.ShowMoveArrow(actorUnit.InstanceId, fromTile.GetUnitAnchorPosition(), toTile.GetUnitAnchorPosition(), faction);
                }
                else if (action.Type == ActionType.Attack)
                {
                    // If unit already has a queued Move, originate the attack arrow from its planned destination
                    HexCoord originCoord = actorUnit.Coord;
                    foreach (var prev in plan.Actions)
                    {
                        if (prev.UnitInstanceId == actorUnit.InstanceId && prev.Type == ActionType.Move)
                            originCoord = prev.TargetCoord;
                    }
                    var fromTile = Grid.GetTile(originCoord);
                    var toTile = Grid.GetTile(action.TargetCoord);
                    if (fromTile != null && toTile != null)
                        MoveArrows?.ShowAttackArrow(actorUnit.InstanceId, fromTile.GetUnitAnchorPosition(), toTile.GetUnitAnchorPosition(), faction);
                }
            }

            AudioManager.Instance?.PlaySfx(SfxType.Click);
            OnStateChanged?.Invoke();
            return true;
        }

        public void UndoLastPlannedAction(Faction faction)
        {
            var plan = faction == Faction.Player1 ? P1Plan : P2Plan;
            if (plan.Actions.Count == 0) return;

            int lastIdx = plan.Actions.Count - 1;
            var last = plan.Actions[lastIdx];
            plan.Actions.RemoveAt(lastIdx);
            plan.TotalApAllocated = Mathf.Max(0, plan.TotalApAllocated - last.ApCost);
            if (faction == Faction.Player1) P1AvailableAp += last.ApCost;
            else P2AvailableAp += last.ApCost;

            if (last.Type == ActionType.Move)
                MoveArrows?.RemoveMoveArrow(last.UnitInstanceId);
            else if (last.Type == ActionType.Attack)
                MoveArrows?.RemoveAttackArrow(last.UnitInstanceId);

            AudioManager.Instance?.PlaySfx(SfxType.Click);
            OnStateChanged?.Invoke();
        }

        public void ClearPlannedActions(Faction faction)
        {
            var plan = faction == Faction.Player1 ? P1Plan : P2Plan;
            foreach (var a in plan.Actions)
            {
                if (a.Type == ActionType.Move)
                    MoveArrows?.RemoveMoveArrow(a.UnitInstanceId);
                else if (a.Type == ActionType.Attack)
                    MoveArrows?.RemoveAttackArrow(a.UnitInstanceId);
            }
            plan.Actions.Clear();
            plan.TotalApAllocated = 0;
            if (faction == Faction.Player1) P1AvailableAp = MaxApPerRound;
            else P2AvailableAp = MaxApPerRound;
            OnStateChanged?.Invoke();
        }

        public void SelectCardForLockIn(Faction faction, LockedCardSelection selection)
        {
            var plan = faction == Faction.Player1 ? P1Plan : P2Plan;
            if (selection == null) return;

            // Toggle off if already in StackedCards (compare exact HandIndex for Diskarte so duplicate cards stay independent)
            int existingIdx = plan.StackedCards.FindIndex(c =>
                c != null && c.IsSignatureCard == selection.IsSignatureCard &&
                (c.IsSignatureCard
                    ? c.CommanderSignature == selection.CommanderSignature
                    : (c.HandIndex >= 0 && selection.HandIndex >= 0 ? c.HandIndex == selection.HandIndex : c.DiskarteCard == selection.DiskarteCard)));

            if (existingIdx >= 0)
            {
                plan.StackedCards.RemoveAt(existingIdx);
                plan.SelectedCard = plan.StackedCards.Count > 0 ? plan.StackedCards[0] : null;
            }
            else
            {
                if (plan.StackedCards.Count >= 2)
                    plan.StackedCards.RemoveAt(plan.StackedCards.Count - 1);
                plan.StackedCards.Add(selection);
                plan.SelectedCard = plan.StackedCards[0];
            }

            AudioManager.Instance?.PlaySfx(SfxType.CardFlip);
            OnStateChanged?.Invoke();
        }

        public bool BurnCardForAp(Faction faction, LockedCardSelection selection)
        {
            if (selection == null || selection.IsSignatureCard || selection.DiskarteCard == null) return false;
            if (CurrentPhase != MatchPhase.LockInPlayer1 && CurrentPhase != MatchPhase.LockInPlayer2) return false;
            if (faction == Faction.Player1 && _p1BurnUsedThisRound) return false;
            if (faction == Faction.Player2 && _p2BurnUsedThisRound) return false;

            var plan = faction == Faction.Player1 ? P1Plan : P2Plan;
            plan.StackedCards.RemoveAll(c => c != null && !c.IsSignatureCard &&
                (selection.HandIndex >= 0 ? c.HandIndex == selection.HandIndex : c.DiskarteCard == selection.DiskarteCard));
            if (plan.SelectedCard != null && !plan.SelectedCard.IsSignatureCard &&
                (selection.HandIndex >= 0 ? plan.SelectedCard.HandIndex == selection.HandIndex : plan.SelectedCard.DiskarteCard == selection.DiskarteCard))
                plan.SelectedCard = plan.StackedCards.Count > 0 ? plan.StackedCards[0] : null;

            Cards.DiscardFromHand(faction, selection.DiskarteCard);
            if (faction == Faction.Player1) { _p1BurnUsedThisRound = true; P1AvailableAp++; }
            else { _p2BurnUsedThisRound = true; P2AvailableAp++; }

            AudioManager.Instance?.PlaySfx(SfxType.CardFlip);
            Log($"{faction} burned {selection.DiskarteCard.CardName} for +1 AP!");
            OnStateChanged?.Invoke();
            return true;
        }

        public List<string> GetActiveStackedEffects(Faction faction)
        {
            var list = new List<string>();
            bool sigaw = faction == Faction.Player1 ? _p1SigawActive : _p2SigawActive;
            bool fuego = faction == Faction.Player1 ? _p1FuegoActive : _p2FuegoActive;
            bool ambush = faction == Faction.Player1 ? _p1AmbushActive : _p2AmbushActive;
            bool agaw = faction == Faction.Player1 ? _p1AgawArmasActive : _p2AgawArmasActive;
            bool alas = faction == Faction.Player1 ? _p1AlasNgLupaActive : _p2AlasNgLupaActive;

            if (sigaw) list.Add("Sigaw (+1 Melee DMG)");
            if (fuego) list.Add("Fuego! (2x Lantaka)");
            if (ambush) list.Add("Ambush (2 DMG Kasukalan)");
            if (agaw) list.Add("Agaw-Armas (+1 CP/kill)");
            if (alas) list.Add("Alas ng Lupa (Wasteland)");

            if (Grid != null)
            {
                foreach (var tile in Grid.Tiles.Values)
                {
                    if (tile.HasTrap && tile.TrapOwner == faction)
                        list.Add($"Balatik Trap @ {tile.Coord}");
                    if (tile.HasPoisonedWell && tile.PoisonOwner == faction)
                        list.Add($"Lason sa Balon @ {tile.Coord}");
                }
            }
            return list;
        }

        public void ConfirmLockIn(Faction faction)
        {
            var plan = faction == Faction.Player1 ? P1Plan : P2Plan;
            if (plan.SelectedCard == null)
            {
                // Auto-pick first card in hand if player forgot, or allow no-card if hand empty
                var hand = Cards.GetHand(faction);
                if (hand.Count > 0)
                {
                    plan.SelectedCard = new LockedCardSelection { IsSignatureCard = false, DiskarteCard = hand[0] };
                }
            }
            plan.IsLockedIn = true;

            if (faction == Faction.Player1)
            {
                if (GameSessionConfig.Mode == GameMode.SinglePlayerAI)
                {
                    P2Plan = AIController.BuildLockInPlan(
                        Faction.Player2, GameSessionConfig.Difficulty, P2Commander,
                        Weather.CurrentWeatherType, Grid, Units, Cards, MaxApPerRound);
                    StartCoroutine(ResolveRoundCoroutine());
                }
                else
                {
                    EnterLockInPhase(Faction.Player2);
                }
            }
            else
            {
                StartCoroutine(ResolveRoundCoroutine());
            }
        }

        private IEnumerator ResolveRoundCoroutine()
        {
            if (_isResolving) yield break;
            _isResolving = true;
            CurrentPhase = MatchPhase.RevealAndResolve;
            OnStateChanged?.Invoke();

            // Discard selected Diskarte cards / mark signatures used
            ConsumeLockedCard(Faction.Player1, P1Plan.SelectedCard);
            ConsumeLockedCard(Faction.Player2, P2Plan.SelectedCard);

            int p1Init = P1Plan.SelectedCard?.Initiative ?? 0;
            int p2Init = P2Plan.SelectedCard?.Initiative ?? 0;

            Log($"REVEAL! P1: {P1Plan.SelectedCard?.DisplayName ?? "None"} (Init {p1Init}) vs P2: {P2Plan.SelectedCard?.DisplayName ?? "None"} (Init {p2Init})");
            AudioManager.Instance?.PlaySfx(SfxType.CardFlip);

            // Determine Initiative order + GDD Tie-Breaker (fewer Baryos -> D6 roll)
            Faction first = Faction.Player1;
            string tieNote = "";
            if (p2Init > p1Init) first = Faction.Player2;
            else if (p1Init == p2Init)
            {
                int b1 = Grid.CountControlledBaryos(Faction.Player1);
                int b2 = Grid.CountControlledBaryos(Faction.Player2);
                if (b2 < b1)
                {
                    first = Faction.Player2;
                    tieNote = "Tie-Breaker: Fewer Baryos";
                }
                else if (b1 == b2)
                {
                    int d1 = UnityEngine.Random.Range(1, 7);
                    int d2 = UnityEngine.Random.Range(1, 7);
                    if (d2 > d1) first = Faction.Player2;
                    tieNote = $"Tie-Breaker D6: P1 ({d1}) vs P2 ({d2})";
                    Log($"Initiative Tie-Breaker D6: P1 rolled {d1}, P2 rolled {d2} -> {first} goes first!");
                }
                else
                {
                    tieNote = "Tie-Breaker: Fewer Baryos";
                    Log($"Initiative Tie-Breaker: {first} has fewer Baryos and goes first!");
                }
            }

            OnCardsRevealed?.Invoke(P1Plan.SelectedCard, P2Plan.SelectedCard, first, tieNote);
            CardStage3D?.Play3DFlipReveal();
            yield return new WaitForSeconds(1.6f);

            Faction second = first == Faction.Player1 ? Faction.Player2 : Faction.Player1;
            var firstPlan = first == Faction.Player1 ? P1Plan : P2Plan;
            var secondPlan = second == Faction.Player1 ? P1Plan : P2Plan;

            // Check Putol na Telegrapo (Ang Ilustrado Signature) cancelling opponent's card
            bool secondCardCancelled = firstPlan.SelectedCard != null &&
                                       firstPlan.SelectedCard.IsSignatureCard &&
                                       firstPlan.SelectedCard.CommanderSignature.Type == CommanderType.AngIlustrado;

            // 1. Higher Init resolves all stacked cards + first 2 AP
            foreach (var card in firstPlan.StackedCards)
            {
                yield return ResolveCardEffectCoroutine(first, card, second, true);
                ConsumeLockedCard(first, card);
            }
            if (firstPlan.StackedCards.Count == 0 && firstPlan.SelectedCard != null)
            {
                yield return ResolveCardEffectCoroutine(first, firstPlan.SelectedCard, second, true);
                ConsumeLockedCard(first, firstPlan.SelectedCard);
            }
            yield return ExecuteApSlice(first, firstPlan, 0, 2);
            if (CheckVictoryAndExit()) { _isResolving = false; yield break; }

            // 2. Lower Init resolves stacked cards (unless cancelled) + first 2 AP
            if (secondCardCancelled)
                Log($"{second}'s card was discarded by Putol na Telegrapo!");
            else
            {
                foreach (var card in secondPlan.StackedCards)
                {
                    yield return ResolveCardEffectCoroutine(second, card, first, false);
                    ConsumeLockedCard(second, card);
                }
                if (secondPlan.StackedCards.Count == 0 && secondPlan.SelectedCard != null)
                {
                    yield return ResolveCardEffectCoroutine(second, secondPlan.SelectedCard, first, false);
                    ConsumeLockedCard(second, secondPlan.SelectedCard);
                }
            }

            yield return ExecuteApSlice(second, secondPlan, 0, 2);
            if (CheckVictoryAndExit()) { _isResolving = false; yield break; }

            // 3. Remaining 2 AP alternating
            yield return ExecuteApSlice(first, firstPlan, 2, 2);
            if (CheckVictoryAndExit()) { _isResolving = false; yield break; }

            yield return ExecuteApSlice(second, secondPlan, 2, 2);
            if (CheckVictoryAndExit()) { _isResolving = false; yield break; }

            // Phase 4: Reset and Attrition
            RunPhase4ResetAndAttrition();
            _isResolving = false;
        }

        private void ConsumeLockedCard(Faction faction, LockedCardSelection sel)
        {
            if (sel == null) return;
            if (sel.IsSignatureCard) Cards.MarkSignatureUsed(faction);
            else if (sel.DiskarteCard != null) Cards.DiscardFromHand(faction, sel.DiskarteCard);
        }

        private IEnumerator ExecuteApSlice(Faction faction, PlayerLockInPlan plan, int startApOffset, int maxSliceAp)
        {
            int apUsedInSlice = 0;
            int cumulativeAp = 0;

            foreach (var action in plan.Actions)
            {
                if (cumulativeAp < startApOffset)
                {
                    cumulativeAp += action.ApCost;
                    continue;
                }
                if (apUsedInSlice >= maxSliceAp) break;

                ExecuteSingleAction(faction, action);
                apUsedInSlice += action.ApCost;
                cumulativeAp += action.ApCost;
                OnStateChanged?.Invoke();
                yield return new WaitForSeconds(1.65f / Mathf.Max(0.5f, AnimationSpeedMultiplier));

                if (VictoryManager.CheckImmediateVictory(Units, out _, out _))
                    yield break;
            }
        }

        private void ExecuteSingleAction(Faction faction, PlannedAction action)
        {
            var unit = FindUnitById(action.UnitInstanceId);
            if (unit == null || !unit.IsAlive || unit.Owner != faction) return;

            CommanderType myCmd = faction == Faction.Player1 ? P1Commander : P2Commander;
            Faction enemy = faction == Faction.Player1 ? Faction.Player2 : Faction.Player1;
            CommanderType enemyCmd = enemy == Faction.Player1 ? P1Commander : P2Commander;

            switch (action.Type)
            {
                case ActionType.Move:
                    MoveArrows?.RemoveMoveArrow(unit.InstanceId);
                    if (unit.CannotMoveNextRound)
                    {
                        Log($"{unit.Definition.DisplayName} is immobilized and cannot move!");
                        return;
                    }
                    if (!Grid.TryGetTile(action.TargetCoord, out var destTile)) return;

                    // River crossing check (Ilog)
                    bool ignoresIlog = unit.Definition.IgnoresIlog || myCmd == CommanderType.AngTagapamayapa || unit.HeavyRiverAutoCrossActive;
                    if (destTile.Terrain == TerrainType.Ilog && !destTile.HasBridge && !ignoresIlog)
                    {
                        if (Weather.CurrentWeatherType == WeatherType.Bagyo)
                        {
                            Log($"{unit.Definition.DisplayName} cannot cross flooded Ilog during Bagyo!");
                            return;
                        }
                        int roll = UnityEngine.Random.Range(1, 7);
                        int needed = Weather.CurrentWeatherType == WeatherType.Habagat ? 5 : 4;
                        if (roll < needed)
                        {
                            unit.View?.PlayRiverRecoil(destTile.GetUnitAnchorPosition(), Grid.GetTile(unit.Coord).GetUnitAnchorPosition());
                            unit.View?.PlayDamagePopup(0, $"D6:{roll} FAIL");
                            Vfx?.PlayEffectBurst(destTile.GetUnitAnchorPosition(), new Color(0.25f, 0.65f, 0.95f), 0.9f, 0.35f);
                            Log($"{unit.Definition.DisplayName} rolled {roll} (needed {needed}+) and failed to cross Ilog!");
                            return;
                        }
                        unit.View?.PlayHealPopup($"D6:{roll} OK");
                        Log($"{unit.Definition.DisplayName} rolled {roll} and crossed the Ilog!");
                    }

                    HexCoord originCoord = unit.Coord;
                    var originTile = Grid.GetTile(originCoord);
                    int dist = originCoord.DistanceTo(action.TargetCoord);

                    int movingUnitId = unit.InstanceId;
                    if (Units.MoveUnit(unit, action.TargetCoord, Grid, () => MoveArrows?.RemoveMoveArrow(movingUnitId)))
                    {
                        unit.HasMovedThisRound = true;
                        unit.MovedHexesThisTurn = dist;
                        AudioManager.Instance?.PlaySfx(SfxType.Move);

                        // Flush startled low-poly birds when entering or leaving a Kasukalan (forest) hex
                        if (originTile != null && originTile.Terrain == TerrainType.Kasukalan)
                            WildlifeBirdController.Instance?.FlushBirdsFromHex(originTile.GetUnitAnchorPosition());
                        if (destTile != null && destTile.Terrain == TerrainType.Kasukalan)
                            WildlifeBirdController.Instance?.FlushBirdsFromHex(destTile.GetUnitAnchorPosition());

                        // Update Makabebe Scouts stealth visual
                        if (unit.Definition.Type == UnitType.MakabebeScouts)
                        {
                            bool stealthed = !unit.HasAttackedThisRoundForStealth &&
                                (destTile.Terrain == TerrainType.Kasukalan ||
                                 (Weather.CurrentWeatherType == WeatherType.MakapalNaHamog && destTile.Terrain == TerrainType.Kapatagan));
                            unit.View?.SetStealthVisual(stealthed);
                        }

                        // Alas ng Lupa: leaving Baryo or Kasukalan flips it to Wasteland, +1 CP, and 1 DMG to 1 adjacent enemy
                        bool alasActive = faction == Faction.Player1 ? _p1AlasNgLupaActive : _p2AlasNgLupaActive;
                        if (alasActive && originTile != null &&
                            (originTile.Terrain == TerrainType.Baryo || originTile.Terrain == TerrainType.Kasukalan))
                        {
                            TerrainManager.TransformToWasteland(originTile);
                            Economy.AddCP(faction, 1);
                            foreach (var nb in Grid.GetNeighbors(originCoord))
                            {
                                var adjEnemy = nb != null ? Units.GetUnitAt(nb.Coord) : null;
                                if (adjEnemy != null && adjEnemy.Owner == enemy && adjEnemy.IsAlive)
                                {
                                    adjEnemy.CurrentHp = Mathf.Max(0, adjEnemy.CurrentHp - 1);
                                    adjEnemy.View?.PlayDamagePopup(1, "SCORCH -1");
                                    adjEnemy.View?.RefreshVisuals();
                                    if (!adjEnemy.IsAlive) Units.RemoveUnit(adjEnemy);
                                    break;
                                }
                            }
                            Vfx?.PlayEffectBurst(originTile.GetUnitAnchorPosition(), new Color(0.9f, 0.35f, 0.1f), 1.4f, 0.45f);
                            Log($"Alas ng Lupa scorched {originCoord} (+1 CP)!");
                        }

                        // Baryo Capture
                        if (TerrainManager.TryCaptureBaryo(unit, destTile))
                        {
                            if (faction == Faction.Player1) _stats.P1BaryosCaptured++;
                            else _stats.P2BaryosCaptured++;
                            AudioManager.Instance?.PlaySfx(SfxType.CaptureBaryo);
                            Log($"{faction} captured Baryo at {action.TargetCoord}!");
                        }

                        // Hazards (Balatik trap / Lason sa Balon)
                        if (TerrainManager.TriggerEntryHazards(unit, destTile, out var hazardMsg) && hazardMsg != null)
                        {
                            Log(hazardMsg);
                            if (!unit.IsAlive) Units.RemoveUnit(unit);
                        }

                        // Matinding Init: moving >1 hex inflicts 1 Attrition (unless immune or ending in Ilog)
                        if (Weather.CurrentWeatherType == WeatherType.MatindingInit && dist > 1 &&
                            !unit.Definition.ImmuneToHeatAndMoraleAttrition && destTile.Terrain != TerrainType.Ilog)
                        {
                            unit.AddAttritionToken(1);
                            Log($"{unit.Definition.DisplayName} suffered 1 Attrition from Matinding Init!");
                        }

                        // Matinding Init: ending in Ilog clears 1 Attrition
                        if (Weather.CurrentWeatherType == WeatherType.MatindingInit && destTile.Terrain == TerrainType.Ilog && unit.AttritionTokens > 0)
                        {
                            unit.RemoveAttritionToken(1);
                            Log($"{unit.Definition.DisplayName} cooled off in Ilog (-1 Attrition).");
                        }

                        // Ang Tagapamayapa passive: enemies ending adjacent to river take 1 Attrition
                        if (enemyCmd == CommanderType.AngTagapamayapa && !unit.Definition.ImmuneToHeatAndMoraleAttrition)
                        {
                            foreach (var n in Grid.GetNeighbors(unit.Coord))
                            {
                                if (n.Terrain == TerrainType.Ilog)
                                {
                                    unit.AddAttritionToken(1);
                                    Log($"{unit.Definition.DisplayName} took 1 Attrition from Ang Tagapamayapa's river ambush!");
                                    break;
                                }
                            }
                        }

                        // Ambush card trigger: enemy moving adjacent to friendly unit in Kasukalan takes 2 DMG
                        bool enemyAmbush = enemy == Faction.Player1 ? _p1AmbushActive : _p2AmbushActive;
                        if (enemyAmbush && unit.IsAlive)
                        {
                            foreach (var n in unit.Coord.GetNeighbors())
                            {
                                var ambusher = Units.GetUnitAt(n);
                                var ambTile = Grid.GetTile(n);
                                if (ambusher != null && ambusher.Owner == enemy && ambTile != null &&
                                    (ambTile.Terrain == TerrainType.Kasukalan || ambTile.Terrain == TerrainType.Baryo))
                                {
                                    unit.CurrentHp = Mathf.Max(0, unit.CurrentHp - 2);
                                    unit.View?.PlayDamagePopup(2, "AMBUSH -2");
                                    unit.View?.RefreshVisuals();
                                    Log($"Ambush! {ambusher.Definition.DisplayName} dealt 2 DMG to {unit.Definition.DisplayName}!");
                                    if (!unit.IsAlive)
                                    {
                                        MoveArrows?.RemoveMoveArrow(unit.InstanceId);
                                        MoveArrows?.RemoveAttackArrow(unit.InstanceId);
                                        Units.RemoveUnit(unit);
                                    }
                                    break;
                                }
                            }
                        }
                    }
                    break;

                case ActionType.Attack:
                    MoveArrows?.RemoveAttackArrow(unit.InstanceId);
                    var target = Units.GetUnitAt(action.TargetCoord);
                    if (target == null) return;

                    if (unit.Definition.Type == UnitType.Lantaka)
                    {
                        if (Weather.CurrentWeatherType == WeatherType.Bagyo)
                        {
                            Log($"Lantaka cannot fire: Wet Powder in Bagyo!");
                            return;
                        }
                        if (unit.PowderShotsRemaining <= 0)
                        {
                            Log($"Lantaka cannot fire: Out of powder (0/2)! Resupply adjacent to Kampamento or Baryo.");
                            return;
                        }
                        unit.PowderShotsRemaining--;
                    }

                    bool sigaw = faction == Faction.Player1 ? _p1SigawActive : _p2SigawActive;
                    int cardAtkBonus = 0;
                    if ((faction == Faction.Player1 ? _p1VolleyActive : _p2VolleyActive) && unit.Definition.IsRangedOrArtillery)
                        cardAtkBonus += 1;
                    if ((faction == Faction.Player1 ? _p1BayonetActive : _p2BayonetActive) && unit.Definition.IsMelee)
                        cardAtkBonus += 1;
                    if (faction == Faction.Player1 ? _p1CrossfireActive : _p2CrossfireActive)
                        cardAtkBonus += 1;
                    int cardDefRed = (target.Owner == Faction.Player1 ? _p1BarricadeActive : _p2BarricadeActive) ? 1 : 0;

                    Vector3 attackerPos = unit.View != null ? unit.View.transform.position : Vector3.zero;
                    Vector3 targetPos = target.View != null ? target.View.transform.position : Vector3.zero;
                    var res = CombatResolver.ResolveAttack(unit, target, Grid, Units, Weather.CurrentWeatherType, sigaw, cardAtkBonus, cardDefRed);
                    if (res.Executed)
                    {
                        Log(res.Summary);
                        unit.View?.SetStealthVisual(false);
                        if (res.Negated)
                        {
                            Vfx?.PlayEffectBurst(attackerPos, new Color(0.55f, 0.55f, 0.55f), 0.9f, 0.4f);
                        }
                        else if (unit.Definition.Type == UnitType.Lantaka)
                        {
                            AudioManager.Instance?.PlaySfx(SfxType.CannonBlast);
                            unit.View?.PlayArtilleryFire(targetPos);
                            Vfx?.PlayLantakaBlast(attackerPos, targetPos);
                            CameraCtrl?.TriggerMicroShake(0.14f, 0.28f);
                        }
                        else if (unit.Definition.IsGunpowder)
                        {
                            AudioManager.Instance?.PlaySfx(SfxType.RifleShot);
                            unit.View?.PlayRangedRecoil(targetPos);
                            int volley = unit.Definition.Type switch
                            {
                                UnitType.Tiradores => 5,
                                UnitType.MakabebeScouts => 3,
                                UnitType.Mangangaso => 1,
                                _ => 3
                            };
                            Vfx?.PlayRifleShot(attackerPos, targetPos, volley);
                        }
                        else
                        {
                            AudioManager.Instance?.PlaySfx(SfxType.MeleeHit);
                            unit.View?.PlayAttackLunge(targetPos);
                            Vfx?.PlayMeleeStrike(attackerPos, targetPos);
                        }

                        if (faction == Faction.Player1) _stats.P1DamageDealt += res.PrimaryDamage;
                        else _stats.P2DamageDealt += res.PrimaryDamage;

                        if (res.PrimaryKilled)
                        {
                            Vfx?.PlayEliminationExplosion(targetPos, target.IsStructure);
                            if (target.IsStructure || target.IsCommanderUnit)
                                CameraCtrl?.TriggerMicroShake(0.22f, 0.40f);
                            if (faction == Faction.Player1) _stats.P1UnitsDestroyed++;
                            else _stats.P2UnitsDestroyed++;

                            // Mga Tulisan / Agaw-Armas CP steal
                            bool agaw = faction == Faction.Player1 ? _p1AgawArmasActive : _p2AgawArmasActive;
                            if (unit.Definition.Type == UnitType.MgaTulisan || (agaw && unit.Definition.IsMelee))
                            {
                                int stolen = Economy.StealCP(faction, enemy, 1);
                                if (stolen > 0) Log($"{faction} stole 1 CP!");
                            }
                            MoveArrows?.RemoveMoveArrow(target.InstanceId);
                            MoveArrows?.RemoveAttackArrow(target.InstanceId);
                            Units.RemoveUnit(target);
                        }

                        foreach (var (splashUnit, sDmg) in res.SplashHits)
                        {
                            if (faction == Faction.Player1) _stats.P1DamageDealt += sDmg;
                            else _stats.P2DamageDealt += sDmg;
                            if (!splashUnit.IsAlive)
                            {
                                if (faction == Faction.Player1) _stats.P1UnitsDestroyed++;
                                else _stats.P2UnitsDestroyed++;
                                MoveArrows?.RemoveMoveArrow(splashUnit.InstanceId);
                                MoveArrows?.RemoveAttackArrow(splashUnit.InstanceId);
                                Units.RemoveUnit(splashUnit);
                            }
                        }
                    }
                    break;

                case ActionType.LantakaSetup:
                    unit.IsLantakaSetUp = true;
                    Log($"{unit.Definition.DisplayName} deployed & ready to fire ({unit.PowderShotsRemaining}/2 powder).");
                    break;

                case ActionType.LantakaLimber:
                    unit.IsLantakaSetUp = false;
                    Log($"{unit.Definition.DisplayName} limbered for movement.");
                    break;

                case ActionType.InhinyeroBuildTrench:
                case ActionType.AngHeneralBuildTrench:
                    if (TerrainManager.BuildTrench(Grid.GetTile(action.TargetCoord), faction))
                        Log($"Trench constructed at {action.TargetCoord}.");
                    break;

                case ActionType.InhinyeroDestroyTrench:
                    if (TerrainManager.DestroyTrench(Grid.GetTile(action.TargetCoord)))
                        Log($"Trench destroyed at {action.TargetCoord}.");
                    break;

                case ActionType.InhinyeroBuildBridge:
                    if (TerrainManager.BuildBridge(Grid.GetTile(action.TargetCoord)))
                        Log($"Temporary Bridge built over Ilog at {action.TargetCoord}.");
                    break;

                case ActionType.InhinyeroClearTrap:
                    if (TerrainManager.ClearTrap(Grid.GetTile(action.TargetCoord)))
                        Log($"Trap cleared at {action.TargetCoord}.");
                    break;

                case ActionType.InhinyeroFieldRepair:
                    var repairTarget = Units.GetUnitAt(action.TargetCoord);
                    if (repairTarget != null && repairTarget.IsAlive && !repairTarget.IsStructure &&
                        repairTarget.Owner == faction && repairTarget.CurrentHp < repairTarget.EffectiveMaxHp)
                    {
                        repairTarget.Heal(1);
                        repairTarget.View?.PlayHealPopup("+1 HP");
                        Log($"{unit.Definition.DisplayName} repaired {repairTarget.Definition.DisplayName} (+1 HP).");
                    }
                    break;

                case ActionType.ClearAttritionAtBaryo:
                    var tile = Grid.GetTile(unit.Coord);
                    if (tile != null && tile.Terrain == TerrainType.Baryo && tile.OwnerFaction == faction && unit.AttritionTokens > 0)
                    {
                        unit.RemoveAttritionToken(1);
                        Log($"{unit.Definition.DisplayName} cleared 1 Attrition at friendly Baryo.");
                    }
                    break;
            }
        }

        private IEnumerator ResolveCardEffectCoroutine(Faction faction, LockedCardSelection sel, Faction opponent, bool isHigherInit)
        {
            if (sel == null) yield break;
            bool isHuman = faction == Faction.Player1 || GameSessionConfig.Mode != GameMode.SinglePlayerAI;

            if (!sel.IsSignatureCard && sel.DiskarteCard != null)
            {
                if (sel.DiskarteCard.Type == DiskarteType.PagEspiya && isHuman && OnPagEspiyaPrompt != null)
                {
                    var oppPlan = opponent == Faction.Player1 ? P1Plan : P2Plan;
                    bool done = false;
                    OnPagEspiyaPrompt.Invoke(faction, oppPlan.SelectedCard, swapped =>
                    {
                        if (swapped != null)
                        {
                            Cards.DiscardFromHand(faction, swapped);
                            sel.DiskarteCard = swapped;
                            Log($"{faction} used Pag-espiya to inspect and swap to {swapped.CardName}!");
                        }
                        done = true;
                    });
                    while (!done) yield return null;
                }
                else if (sel.DiskarteCard.Type == DiskarteType.PangUuto && isHigherInit)
                {
                    var validEnemies = new List<HexCoord>();
                    foreach (var u in Units.GetUnitsForFaction(opponent))
                        if (!u.IsStructure) validEnemies.Add(u.Coord);

                    if (validEnemies.Count > 0)
                    {
                        HexCoord chosen = validEnemies[0];
                        if (isHuman && OnCardTargetPrompt != null)
                        {
                            bool done = false;
                            OnCardTargetPrompt.Invoke("Pang-uuto: Click an enemy unit to shift 1 adjacent hex", validEnemies, c => { chosen = c; done = true; });
                            while (!done) yield return null;
                        }
                        var enemyUnit = Units.GetUnitAt(chosen);
                        if (enemyUnit != null)
                        {
                            foreach (var n in chosen.GetNeighbors())
                            {
                                if (Grid.TryGetTile(n, out var nt) && Units.GetUnitAt(n) == null &&
                                    !(enemyUnit.Definition.Type == UnitType.Kabalyero && nt.Terrain == TerrainType.Kasukalan))
                                {
                                    Units.MoveUnit(enemyUnit, n, Grid);
                                    Vfx?.PlayEffectBurst(nt.GetUnitAnchorPosition(), new Color(0.95f, 0.72f, 0.2f), 1.0f, 0.35f);
                                    Log($"Pang-uuto forced {enemyUnit.Definition.DisplayName} to shift to {n}!");
                                    break;
                                }
                            }
                        }
                    }
                }
                else if (sel.DiskarteCard.Type == DiskarteType.Balatik && isHuman && OnCardTargetPrompt != null)
                {
                    var empties = new List<HexCoord>();
                    foreach (var t in Grid.Tiles.Values)
                        if (Units.GetUnitAt(t.Coord) == null && !t.HasTrap) empties.Add(t.Coord);
                    if (empties.Count > 0)
                    {
                        HexCoord chosen = empties[0];
                        bool done = false;
                        OnCardTargetPrompt.Invoke("Balatik: Click an empty hex to place hidden trap", empties, c => { chosen = c; done = true; });
                        while (!done) yield return null;
                        TerrainManager.PlaceTrap(Grid.GetTile(chosen), faction, Units);
                        Log($"{faction} placed a hidden Balatik trap at {chosen}.");
                        yield break;
                    }
                }
            }

            ResolveCardEffect(faction, sel, opponent);
        }

        private void ResolveCardEffect(Faction faction, LockedCardSelection sel, Faction opponent)
        {
            if (sel == null) return;

            if (sel.IsSignatureCard && sel.CommanderSignature != null)
            {
                switch (sel.CommanderSignature.Type)
                {
                    case CommanderType.AngSupremo:
                        if (faction == Faction.Player1) _p1SigawActive = true; else _p2SigawActive = true;
                        Log($"{faction} activated Sigaw ng Pugad Lawin (+1 Melee DMG this round)!");
                        break;

                    case CommanderType.AngHeneral:
                        if (faction == Faction.Player1) _p1FuegoActive = true; else _p2FuegoActive = true;
                        Log($"{faction} activated Fuego! (Lantaka may fire twice!)");
                        break;

                    case CommanderType.AngTagapamayapa:
                        // Flood first Ilog with enemy inside, or center Ilog + adjacent Ilogs
                        HexTile targetIlog = null;
                        foreach (var t in Grid.Tiles.Values)
                        {
                            if (t.Terrain == TerrainType.Ilog)
                            {
                                var u = Units.GetUnitAt(t.Coord);
                                if (u != null && u.Owner == opponent) { targetIlog = t; break; }
                                if (targetIlog == null) targetIlog = t;
                            }
                        }
                        if (targetIlog != null)
                        {
                            var flooded = new List<HexTile> { targetIlog };
                            foreach (var n in Grid.GetNeighbors(targetIlog.Coord))
                                if (n.Terrain == TerrainType.Ilog) flooded.Add(n);

                            foreach (var ft in flooded)
                            {
                                var enemyUnit = Units.GetUnitAt(ft.Coord);
                                if (enemyUnit != null && enemyUnit.Owner == opponent)
                                {
                                    enemyUnit.CurrentHp = Mathf.Max(0, enemyUnit.CurrentHp - 2);
                                    enemyUnit.View?.PlayDamagePopup(2, "BAHA -2");
                                    var pushCoord = TerrainManager.FindBahaPushbackCoord(enemyUnit, Grid, Units);
                                    if (pushCoord.HasValue) Units.MoveUnit(enemyUnit, pushCoord.Value, Grid);
                                    if (!enemyUnit.IsAlive) Units.RemoveUnit(enemyUnit);
                                }
                            }
                            Log($"{faction} unleashed Baha on Ilog at {targetIlog.Coord}!");
                        }
                        break;
                }
                return;
            }

            if (sel.DiskarteCard == null) return;

            var cardVfx = GetComponent<CardPlayVfx>() ?? gameObject.AddComponent<CardPlayVfx>();
            var anchorUnit = Units.GetCommandUnit(faction);
            Vector3 vfxPos = anchorUnit != null ? Grid.GetTile(anchorUnit.Coord).GetUnitAnchorPosition() : Vector3.zero;
            cardVfx.PlayCardEffect(vfxPos, sel.DiskarteCard.Type);

            switch (sel.DiskarteCard.Type)
            {
                case DiskarteType.Ambush:
                    if (faction == Faction.Player1) _p1AmbushActive = true; else _p2AmbushActive = true;
                    break;
                case DiskarteType.PagsalakaySaHatinggabi:
                    foreach (var u in Units.GetUnitsForFaction(faction))
                        if (u.Definition.IsMelee) u.NightRaidBuffActive = true;
                    break;
                case DiskarteType.BasangPolbura:
                    foreach (var u in Units.GetUnitsForFaction(opponent))
                    {
                        if (u.Definition.IsRangedOrArtillery)
                        {
                            u.NextAttackNegated = true;
                            Log($"Basang Polbura sabotaged {u.Definition.DisplayName}!");
                            break;
                        }
                    }
                    break;
                case DiskarteType.AgawArmas:
                    if (faction == Faction.Player1) _p1AgawArmasActive = true; else _p2AgawArmasActive = true;
                    break;
                case DiskarteType.Bayanihan:
                    int healed = 0;
                    foreach (var u in Units.GetUnitsForFaction(faction))
                    {
                        if (u.AttritionTokens > 0 || u.CurrentHp < u.EffectiveMaxHp)
                        {
                            u.RemoveAttritionToken(1);
                            u.Heal(1);
                            u.View?.PlayHealPopup("+1 HP");
                            healed++;
                            if (healed >= 2) break;
                        }
                    }
                    if (healed == 0)
                    {
                        foreach (var u in Units.GetUnitsForFaction(faction))
                            if (u.Definition.Class == UnitClass.Heavy) { u.HeavyRiverAutoCrossActive = true; break; }
                    }
                    break;
                case DiskarteType.TulongNgBaryo:
                    foreach (var u in Units.GetUnitsForFaction(faction))
                    {
                        var t = Grid.GetTile(u.Coord);
                        if (t != null && t.Terrain == TerrainType.Baryo)
                        {
                            u.RemoveAttritionToken(u.AttritionTokens);
                            u.CannotMoveNextRound = false;
                            u.CannotReceiveApNextRound = false;
                            u.Heal(2);
                            u.View?.PlayHealPopup("+2 HP");
                            break;
                        }
                    }
                    break;
                case DiskarteType.Balatik:
                    // Place on an empty central/contested Kapatagan hex
                    foreach (var t in Grid.Tiles.Values)
                    {
                        if (t.Terrain == TerrainType.Kapatagan && Units.GetUnitAt(t.Coord) == null && !t.HasTrap && t.Coord.DistanceTo(new HexCoord(0, 0)) <= 1)
                        {
                            TerrainManager.PlaceTrap(t, faction, Units);
                            break;
                        }
                    }
                    break;
                case DiskarteType.KumakalamNaSikmura:
                    foreach (var u in Units.GetUnitsForFaction(opponent))
                    {
                        if (u.IsStructure || u.Definition.ImmuneToHeatAndMoraleAttrition) continue;
                        u.AddAttritionToken(1);
                        u.CannotReceiveApNextRound = true;
                        if (!IsUnitSupplied(u))
                        {
                            u.CurrentHp = Mathf.Max(0, u.CurrentHp - 1);
                            u.View?.PlayDamagePopup(1, "STARVE -1");
                            if (!u.IsAlive) Units.RemoveUnit(u);
                        }
                        Log($"Kumakalam na Sikmura afflicted {u.Definition.DisplayName}!");
                        break;
                    }
                    break;
                case DiskarteType.LasonSaBalon:
                    foreach (var t in Grid.Tiles.Values)
                    {
                        if (t.Terrain == TerrainType.Baryo && t.OwnerFaction == opponent && !t.HasPoisonedWell)
                        {
                            t.SetPoisonedWell(true, faction);
                            var occ = Units.GetUnitAt(t.Coord);
                            if (occ != null && occ.Owner == opponent && !occ.IsStructure)
                            {
                                occ.CurrentHp = Mathf.Max(0, occ.CurrentHp - 1);
                                occ.AddAttritionToken(1);
                                occ.View?.PlayDamagePopup(1, "POISON -1");
                                if (!occ.IsAlive) Units.RemoveUnit(occ);
                            }
                            Log($"Lason sa Balon poisoned Baryo at {t.Coord}!");
                            break;
                        }
                    }
                    break;
                case DiskarteType.AlasNgLupa:
                    if (faction == Faction.Player1) _p1AlasNgLupaActive = true; else _p2AlasNgLupaActive = true;
                    break;
                case DiskarteType.PilitNaMartsa:
                    if (faction == Faction.Player1) _p1PilitNaMartsaNextRound = true;
                    else _p2PilitNaMartsaNextRound = true;
                    Log($"{faction} activated Pilit na Martsa (+1 Move next round)!");
                    break;
                case DiskarteType.PalitPwesto:
                    var hqCmd = Units.GetCommandUnit(faction);
                    if (hqCmd != null)
                    {
                        foreach (var nb in Grid.GetNeighbors(hqCmd.Coord))
                        {
                            var ally = nb != null ? Units.GetUnitAt(nb.Coord) : null;
                            if (ally != null && ally.Owner == faction && !ally.IsStructure)
                            {
                                var aPos = hqCmd.Coord;
                                var bPos = ally.Coord;
                                Units.RemoveUnit(hqCmd);
                                Units.RemoveUnit(ally);
                                Units.SpawnUnit(hqCmd.Definition, faction, bPos, Grid, hqCmd.Definition.TokenSprite, DangalDataRegistry.CircleTokenSprite);
                                Units.SpawnUnit(ally.Definition, faction, aPos, Grid, ally.Definition.TokenSprite, DangalDataRegistry.CircleTokenSprite);
                                Log($"{faction} used Palit-Pwesto to swap Heneral and {ally.Definition.DisplayName}!");
                                break;
                            }
                        }
                    }
                    break;
                case DiskarteType.TawagNgHeneral:
                    var gen = Units.GetCommandUnit(faction);
                    if (gen != null)
                    {
                        gen.Heal(2);
                        gen.View?.PlayHealPopup("+2 HP");
                        foreach (var nb in Grid.GetNeighbors(gen.Coord))
                        {
                            var ally = nb != null ? Units.GetUnitAt(nb.Coord) : null;
                            if (ally != null && ally.Owner == faction && !ally.IsStructure)
                            {
                                ally.Heal(1);
                                ally.View?.PlayHealPopup("+1 HP");
                            }
                        }
                        Log($"{faction} used Tawag ng Heneral (Field Rally)!");
                    }
                    break;
                case DiskarteType.SabayangPutok:
                    if (faction == Faction.Player1) _p1CrossfireActive = true; else _p2CrossfireActive = true;
                    Log($"{faction} activated Sabayang Putok (+1 DMG all attacks)!");
                    break;
                case DiskarteType.BugsoNgBala:
                    if (faction == Faction.Player1) _p1VolleyActive = true; else _p2VolleyActive = true;
                    Log($"{faction} activated Bugso ng Bala (+1 Ranged/Artillery DMG)!");
                    break;
                case DiskarteType.SaksakBayoneta:
                    if (faction == Faction.Player1) _p1BayonetActive = true; else _p2BayonetActive = true;
                    Log($"{faction} activated Saksak Bayoneta (+1 Melee DMG)!");
                    break;
                case DiskarteType.Linlang:
                    if (opponent == Faction.Player1) _p1ApModNextRound -= 1; else _p2ApModNextRound -= 1;
                    Log($"{faction} played Linlang (-1 AP to {opponent} next round)!");
                    break;
                case DiskarteType.PutolSuplay:
                    if (opponent == Faction.Player1) _p1CutSupplyNextRound = true; else _p2CutSupplyNextRound = true;
                    Log($"{faction} played Putol-Suplay (0 Baryo CP to {opponent} next round)!");
                    break;
                case DiskarteType.SigawNgPagkakaisa:
                    if (faction == Faction.Player1) _p1ApModNextRound += 1; else _p2ApModNextRound += 1;
                    Economy.AddCP(faction, 1);
                    Log($"{faction} played Sigaw ng Pagkakaisa (+1 AP next round, +1 CP)!");
                    break;
                case DiskarteType.KutaNgBayan:
                    if (faction == Faction.Player1) _p1BarricadeActive = true; else _p2BarricadeActive = true;
                    Log($"{faction} activated Kuta ng Bayan (-1 incoming DMG this round)!");
                    break;
                case DiskarteType.LihimNaDaan:
                    if (faction == Faction.Player1) _p1LihimNaDaanNextRound = true;
                    else _p2LihimNaDaanNextRound = true;
                    Log($"{faction} activated Lihim na Daan (ignore River & Forest stops next round)!");
                    break;
                case DiskarteType.BawiNgDangal:
                    var h = Units.GetCommandUnit(faction);
                    if (h != null) { h.Heal(1); h.View?.PlayHealPopup("+1 HP"); }
                    Log($"{faction} played Bawi ng Dangal (+1 HP Heneral)!");
                    break;
            }
        }

        private void RunPhase4ResetAndAttrition()
        {
            CurrentPhase = MatchPhase.ResetAndAttrition;
            MoveArrows?.ClearAllArrows();

            // Sigaw ng Pugad Lawin end-of-round attrition
            var toRemove = new List<UnitInstance>();
            foreach (var u in Units.AllUnits)
            {
                if (!u.IsAlive || u.IsStructure) continue;
                bool sigaw = u.Owner == Faction.Player1 ? _p1SigawActive : _p2SigawActive;
                if (sigaw && u.Definition.IsMelee && u.HasAttackedThisRound)
                    u.AddAttritionToken(1);

                if (!u.IsCommanderUnit && u.AttritionTokens >= Config.RoutAttritionThreshold)
                    toRemove.Add(u);
            }

            foreach (var routed in toRemove)
            {
                Log($"{routed.Definition.DisplayName} routed due to 2 Attrition tokens!");
                Units.RemoveUnit(routed);
            }

            if (CheckVictoryAndExit()) return;

            // Clear temporary round effects
            _p1SigawActive = _p2SigawActive = false;
            _p1FuegoActive = _p2FuegoActive = false;
            _p1AmbushActive = _p2AmbushActive = false;
            _p1AgawArmasActive = _p2AgawArmasActive = false;
            _p1AlasNgLupaActive = _p2AlasNgLupaActive = false;
            _p1VolleyActive = _p2VolleyActive = false;
            _p1BayonetActive = _p2BayonetActive = false;
            _p1CrossfireActive = _p2CrossfireActive = false;
            _p1BarricadeActive = _p2BarricadeActive = false;

            foreach (var u in Units.AllUnits)
            {
                u.CannotMoveNextRound = false;
                u.CannotReceiveApNextRound = false;
                u.MovePenaltyThisRound = u.MovePenaltyNextRound;
                u.MovePenaltyNextRound = 0;
                if (u.Definition.Type == UnitType.Lantaka && u.IsAlive && u.PowderShotsRemaining < GameConstants.LantakaMaxPowder)
                {
                    if (IsAdjacentToFriendlySupply(u))
                    {
                        u.PowderShotsRemaining = GameConstants.LantakaMaxPowder;
                        Log($"{u.Owner} Lantaka resupplied powder ({GameConstants.LantakaMaxPowder}/{GameConstants.LantakaMaxPowder})!");
                    }
                }
            }
            Units.ResetAllRoundStates();

            // Draw 1 Diskarte card respecting hand limit
            Cards.DrawCard(Faction.Player1, GetHandLimit(Faction.Player1));
            Cards.DrawCard(Faction.Player2, GetHandLimit(Faction.Player2));

            CurrentRound++;
            EnterCommandAndWeatherPhase();
        }

        public int GetHandLimit(Faction faction)
        {
            if (GameSessionConfig.Mode == GameMode.Campaign2v2) return Config.HandLimit2v2;
            CommanderType cmd = faction == Faction.Player1 ? P1Commander : P2Commander;
            return cmd == CommanderType.AngIlustrado ? Config.IlustradoHandLimit : Config.DefaultHandLimit;
        }

        private bool CheckVictoryAndExit()
        {
            if (VictoryManager.CheckImmediateVictory(Units, out var winner, out var vType))
            {
                EndMatch(winner, vType);
                return true;
            }
            return false;
        }

        private bool IsUnitSupplied(UnitInstance unit)
        {
            if (unit == null) return false;
            var kamp = Units.GetKampamento(unit.Owner);
            if (kamp != null && unit.Coord.DistanceTo(kamp.Coord) <= GameConstants.SupplyMaxRange)
                return true;
            foreach (var t in Grid.Tiles.Values)
            {
                if (t.Terrain == TerrainType.Baryo && t.OwnerFaction == unit.Owner &&
                    unit.Coord.DistanceTo(t.Coord) <= GameConstants.SupplyMaxRange)
                    return true;
            }
            return false;
        }

        private bool IsAdjacentToFriendlySupply(UnitInstance unit)
        {
            foreach (var tile in Grid.GetNeighbors(unit.Coord))
            {
                if (tile != null && tile.Terrain == TerrainType.Baryo && tile.OwnerFaction == unit.Owner)
                    return true;
                var occ = tile != null ? Units.GetUnitAt(tile.Coord) : null;
                if (occ != null && occ.Owner == unit.Owner && occ.Definition.Type == UnitType.Kampamento)
                    return true;
            }
            return false;
        }

        public void TriggerStoryEnd(Faction winner, VictoryType reason)
        {
            EndMatch(winner, reason);
        }

        private void EndMatch(Faction winner, VictoryType reason)
        {
            CurrentPhase = MatchPhase.MatchEnded;
            SaveManager.DeleteSave();

            _stats.RoundsCompleted = CurrentRound;
            _stats.MatchDurationSeconds = Time.time - _matchStartTime;
            _stats.P1AttritionTotal = VictoryManager.CountTotalAttrition(Units, Faction.Player1);
            _stats.P2AttritionTotal = VictoryManager.CountTotalAttrition(Units, Faction.Player2);
            _stats.P1KampamentoHp = Units.GetKampamento(Faction.Player1)?.CurrentHp ?? 0;
            _stats.P2KampamentoHp = Units.GetKampamento(Faction.Player2)?.CurrentHp ?? 0;
            _stats.Winner = winner;
            _stats.VictoryReason = reason;
            LastMatchResults.Stats = _stats;

            AudioManager.Instance?.PlaySfx(winner == Faction.Player1 ? SfxType.Victory : SfxType.Defeat);
            Log($"MATCH ENDED: {winner} wins by {reason}!");
            OnStateChanged?.Invoke();

            SceneManager.LoadScene("Results");
        }

        private void SaveCurrentState()
        {
            SaveManager.Save(new MatchSaveData
            {
                Round = CurrentRound,
                MapSeed = GameSessionConfig.MapSeed,
                Mode = GameSessionConfig.Mode,
                Map = GameSessionConfig.Map,
                Difficulty = GameSessionConfig.Difficulty,
                P1Commander = P1Commander,
                P2Commander = P2Commander,
                P1CP = Economy.GetCP(Faction.Player1),
                P2CP = Economy.GetCP(Faction.Player2)
            });
        }

        private HexCoord FindFirstOpenNeighbor(HexCoord center)
        {
            foreach (var n in center.GetNeighbors())
            {
                if (Grid.TryGetTile(n, out _) && Units.GetUnitAt(n) == null)
                    return n;
            }
            return center;
        }

        private UnitInstance FindUnitById(int id)
        {
            foreach (var u in Units.AllUnits)
                if (u.InstanceId == id) return u;
            return null;
        }

        public void SandboxAddCp(Faction f, int amount)
        {
            Economy.AddCP(f, amount);
            Log($"[SANDBOX] {f} granted +{amount} CP.");
            OnStateChanged?.Invoke();
        }

        public void SandboxRefillAp(Faction f)
        {
            if (f == Faction.Player1) P1AvailableAp = 12;
            else P2AvailableAp = 12;
            Log($"[SANDBOX] {f} AP refilled to 12.");
            OnStateChanged?.Invoke();
        }

        public void SandboxSetWeather(WeatherType type)
        {
            Weather.SetWeather(type);
            Log($"[SANDBOX] Weather changed to {type}.");
            OnStateChanged?.Invoke();
        }

        public void SandboxHealAll()
        {
            foreach (var u in Units.AllUnits)
            {
                if (!u.IsAlive) continue;
                u.AttritionTokens = 0;
                u.CurrentHp = u.EffectiveMaxHp;
                u.View?.RefreshVisuals();
            }
            Log("[SANDBOX] All units healed to full HP & Attrition cleared.");
            OnStateChanged?.Invoke();
        }

        public void SandboxDrawCard(Faction f)
        {
            Cards.DrawCard(f, 12);
            Log($"[SANDBOX] {f} drew 1 Diskarte card.");
            OnStateChanged?.Invoke();
        }

        public void SandboxFillDangal(Faction f)
        {
            Cards.ResetSignatureCooldown(f);
            Log($"[SANDBOX] {f} Signature Skill ready!");
            OnStateChanged?.Invoke();
        }

        public void Log(string msg)
        {
            string colored = ColorizeLogMessage(msg);
            _combatLog.Add($"<color=#FFD766><b>[R{CurrentRound}]</b></color> {colored}");
            if (_combatLog.Count > 40) _combatLog.RemoveAt(0);
            OnLogAdded?.Invoke(msg);
            RefreshCardStage3D();
        }

        private static string ColorizeLogMessage(string msg)
        {
            if (string.IsNullOrEmpty(msg)) return msg;
            string s = msg
                .Replace("Player1", "<color=#FF7A70><b>Player 1</b></color>")
                .Replace("Player 1", "<color=#FF7A70><b>Player 1</b></color>")
                .Replace("P1 ", "<color=#FF7A70><b>P1</b></color> ")
                .Replace("Player2", "<color=#6CB6FF><b>Player 2</b></color>")
                .Replace("Player 2", "<color=#6CB6FF><b>Player 2</b></color>")
                .Replace("P2 ", "<color=#6CB6FF><b>P2</b></color> ");

            if (s.IndexOf("destroyed", StringComparison.OrdinalIgnoreCase) >= 0 ||
                s.IndexOf("eliminated", StringComparison.OrdinalIgnoreCase) >= 0 ||
                s.IndexOf("dealt", StringComparison.OrdinalIgnoreCase) >= 0 ||
                s.IndexOf("damage", StringComparison.OrdinalIgnoreCase) >= 0 ||
                s.IndexOf("trap", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                s = $"<color=#FFB074>{s}</color>";
            }
            else if (s.IndexOf("captured", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     s.IndexOf("healed", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     s.IndexOf("Income", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                s = $"<color=#8BE8A5>{s}</color>";
            }
            else
            {
                s = $"<color=#EFE7D6>{s}</color>";
            }
            return s;
        }

        private void RefreshCardStage3D()
        {
            if (CardStage3D == null || Cards == null || Weather == null) return;
            bool showLocks = CurrentPhase == MatchPhase.LockInPlayer2 || CurrentPhase == MatchPhase.RevealAndResolve;
            CardStage3D.RefreshTableState(
                Cards.GetHand(Faction.Player1),
                Cards.GetHand(Faction.Player2).Count,
                Cards.DeckCount,
                Cards.TopDiscard,
                Weather.CurrentWeather,
                showLocks,
                Cards.DiscardPile);
        }
    }
}
