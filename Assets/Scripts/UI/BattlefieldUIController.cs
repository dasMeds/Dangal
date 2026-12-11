using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Dangal.Core;
using Dangal.Grid;
using Dangal.Units;
using Dangal.Cards;
using Dangal.Combat;
using Dangal.Commands;
using Dangal.Gameplay;
using Dangal.Terrain;

namespace Dangal.UI
{
    /// <summary>
    /// Full interactive Battlefield HUD: Hex/Unit raycast selection, Recruitment bar,
    /// Card Hand & Lock-In, Hidden Command Dial AP planner, Weather banner, and Combat Log.
    /// </summary>
    public class BattlefieldUIController : MonoBehaviour
    {
        public MatchController Match;

        private Canvas _canvas;
        private TopHudView _topHud;
        private WeatherPanelView _weatherPanel;
        private TerrainInspectorView _terrainInspector;
        private CommandPanelView _commandPanel;
        private CardHandLayout _cardHand;
        private RecruitmentBarView _recruitBar;
        private DeckDiscardView _deckDiscard;
        private RoundTransitionAnimator _roundTransition;
        private DisplaySettingsView _displaySettings;
        private GameObject _fieldManualOverlay;
        private GameObject _sandboxModal;
        private GameObject _gameMenuModal;

        private GameObject _revealOverlay;
        private Image _p1RevealImg;
        private Image _p2RevealImg;
        private TextMeshProUGUI _revealInfoText;
        private TextMeshProUGUI _deployPromptText;
        private Button _autoDeployBtn;
        private GameObject _tutorialGuideBanner;
        private TextMeshProUGUI _tutorialGuideText;
        private bool _tutorialGuideVisible;

        private System.Action<HexCoord> _pendingCardTargetCallback;
        private List<HexCoord> _pendingCardTargetHexes = new List<HexCoord>();
        private GameObject _pagEspiyaModal;

        private UnitDefinition _pendingRecruitDef;
        private Dangal.Cards.LockedCardSelection _inspectedCard;
        private UnitInstance _selectedUnit;
        private Dictionary<HexCoord, MoveOption> _reachableMoves = new Dictionary<HexCoord, MoveOption>();
        private HashSet<HexCoord> _validAttackTargets = new HashSet<HexCoord>();
        private List<HexCoord> _validDeployHexes = new List<HexCoord>();

        private void Start()
        {
            if (Match == null) Match = FindFirstObjectByType<MatchController>();
            if (GameSessionConfig.ShowTutorialGuide)
                _tutorialGuideVisible = true;
            BuildHUD();
            if (Match != null)
            {
                Match.OnStateChanged += RefreshUI;
                Match.OnLogAdded += _ => RefreshLog();
                Match.OnCardsRevealed += ShowCardRevealOverlay;
                Match.OnCardTargetPrompt += BeginCardTargetPrompt;
                Match.OnPagEspiyaPrompt += ShowPagEspiyaPrompt;
                Match.OnRoundTransition += (round, incNote) => _roundTransition?.PlayRoundBanner(round, Match.Weather?.CurrentWeather, incNote);
            }
            RefreshUI();
        }

        private void BeginCardTargetPrompt(string prompt, List<HexCoord> validHexes, System.Action<HexCoord> onPicked)
        {
            _pendingCardTargetHexes = validHexes ?? new List<HexCoord>();
            _pendingCardTargetCallback = onPicked;
            Match.Grid.ClearAllHighlights();
            foreach (var h in _pendingCardTargetHexes)
                Match.Grid.GetTile(h)?.SetHighlight(TileHighlightState.UtilityRange);

            if (_deployPromptText != null)
            {
                _deployPromptText.transform.parent.gameObject.SetActive(true);
                _deployPromptText.text = $"<color=#F5C451>{prompt}</color>";
            }
        }

        private void ShowPagEspiyaPrompt(Faction faction, LockedCardSelection oppCard, System.Action<DiskarteCardDefinition> onDone)
        {
            if (_pagEspiyaModal != null) Destroy(_pagEspiyaModal);
            _pagEspiyaModal = UITheme.CreatePanel("PagEspiyaModal", _canvas.transform, UITheme.PanelDark,
                new Vector2(0.28f, 0.30f), new Vector2(0.72f, 0.72f), Vector2.zero, Vector2.zero);
            UITheme.CreateText("Txt", _pagEspiyaModal.transform,
                $"<b>PAG-ESPIYA (RECON)</b>\nOpponent locked in: <color=#E0A840>{oppCard?.DisplayName ?? "None"} (Init {oppCard?.Initiative ?? 0})</color>\nKeep your current card or swap with one from hand?",
                16, UITheme.TextLight, TextAlignmentOptions.Center).rectTransform.anchorMin = new Vector2(0, 0.55f);

            var keepBtn = UITheme.CreateStyledButton("KeepBtn", _pagEspiyaModal.transform, "KEEP CARD", UITheme.AccentCobalt, 14);
            var krt = keepBtn.GetComponent<RectTransform>();
            krt.anchorMin = new Vector2(0.15f, 0.12f);
            krt.anchorMax = new Vector2(0.45f, 0.32f);
            krt.offsetMin = krt.offsetMax = Vector2.zero;
            keepBtn.onClick.AddListener(() => { Destroy(_pagEspiyaModal); onDone?.Invoke(null); });

            var hand = Match.Cards.GetHand(faction);
            var swapBtn = UITheme.CreateStyledButton("SwapBtn", _pagEspiyaModal.transform,
                hand.Count > 0 ? $"SWAP -> {hand[0].CardName}" : "NO HAND CARDS", UITheme.AccentGold, 14);
            swapBtn.interactable = hand.Count > 0;
            var srt = swapBtn.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0.55f, 0.12f);
            srt.anchorMax = new Vector2(0.85f, 0.32f);
            srt.offsetMin = srt.offsetMax = Vector2.zero;
            swapBtn.onClick.AddListener(() =>
            {
                var pick = hand.Count > 0 ? hand[0] : null;
                Destroy(_pagEspiyaModal);
                onDone?.Invoke(pick);
            });
        }

        private void ShowCardRevealOverlay(LockedCardSelection p1, LockedCardSelection p2, Faction first, string tieNote)
        {
            if (_revealOverlay == null) return;
            StopCoroutine(nameof(HideRevealOverlayRoutine));
            _revealOverlay.SetActive(true);
            if (_p1RevealImg != null)
            {
                var s1 = p1?.IsSignatureCard == true ? p1.CommanderSignature?.ArtworkSprite : p1?.DiskarteCard?.ArtworkSprite;
                _p1RevealImg.sprite = s1;
                _p1RevealImg.color = s1 != null ? Color.white : new Color(0.18f, 0.13f, 0.10f, 0.92f);
            }
            if (_p2RevealImg != null)
            {
                var s2 = p2?.IsSignatureCard == true ? p2.CommanderSignature?.ArtworkSprite : p2?.DiskarteCard?.ArtworkSprite;
                _p2RevealImg.sprite = s2;
                _p2RevealImg.color = s2 != null ? Color.white : new Color(0.18f, 0.13f, 0.10f, 0.92f);
            }
            if (_revealInfoText != null)
            {
                string note = string.IsNullOrEmpty(tieNote) ? "" : $"\n<size=14>{tieNote}</size>";
                _revealInfoText.text =
                    $"<b>SIMULTANEOUS REVEAL</b>\nP1: {p1?.DisplayName ?? "None"} (Init {p1?.Initiative ?? 0})  vs  P2: {p2?.DisplayName ?? "None"} (Init {p2?.Initiative ?? 0})\n" +
                    $"<color=#E0A840><b>{first} ACTS FIRST (2 AP -> 2 AP Momentum)</b></color>{note}";
            }
            StartCoroutine(HideRevealOverlayRoutine());
        }

        private System.Collections.IEnumerator HideRevealOverlayRoutine()
        {
            yield return new WaitForSeconds(2.1f);
            if (_revealOverlay != null) _revealOverlay.SetActive(false);
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (_displaySettings != null && _displaySettings.IsOpen) { _displaySettings.Hide(); return; }
                if (_fieldManualOverlay != null && _fieldManualOverlay.activeSelf) { _fieldManualOverlay.SetActive(false); return; }
                if (_sandboxModal != null && _sandboxModal.activeSelf) { _sandboxModal.SetActive(false); return; }
                ToggleGameMenu();
                return;
            }

            if ((_gameMenuModal != null && _gameMenuModal.activeSelf) ||
                (_displaySettings != null && _displaySettings.IsOpen) ||
                (_sandboxModal != null && _sandboxModal.activeSelf) ||
                (_fieldManualOverlay != null && _fieldManualOverlay.activeSelf))
                return;

            if (_roundTransition != null && _roundTransition.IsTransitioning) return;
            HandleBoardClick();
            HandleHoverForecast();
            // Right-click cancels pending deployment selection
            var mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.wasPressedThisFrame && _pendingRecruitDef != null)
            {
                _pendingRecruitDef = null;
                Match.Grid.ClearAllHighlights();
                RefreshUI();
            }
        }

        private HexCoord _lastHoverCoord = new HexCoord(999, 999);
        private void HandleHoverForecast()
        {
            if (Match == null || _selectedUnit == null || _terrainInspector == null) return;
            var mouse = Mouse.current;
            if (mouse == null) return;
            var cam = UnityEngine.Camera.main;
            if (cam == null) return;

            Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
            if (!Physics.Raycast(ray, out var hit, 100f)) return;
            var tile = hit.collider.GetComponentInParent<HexTile>();
            if (tile == null || tile.Coord == _lastHoverCoord) return;
            _lastHoverCoord = tile.Coord;

            string forecast = Match.GetDamageForecastText(_selectedUnit, tile.Coord);
            if (!string.IsNullOrEmpty(forecast))
                _terrainInspector.ShowForecast($"{_selectedUnit.Definition.DisplayName} -> {tile.Coord}", $"Forecast: {forecast}");
        }

        private void HandleBoardClick()
        {
            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;

            // Ignore clicks over UI
            if (UnityEngine.EventSystems.EventSystem.current != null &&
                UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
                return;

            var cam = UnityEngine.Camera.main;
            if (cam == null) return;

            Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
            if (!Physics.Raycast(ray, out var hit, 100f)) return;

            var tile = hit.collider.GetComponentInParent<HexTile>();
            if (tile == null) return;

            OnHexClicked(tile);
        }

        private void OnHexClicked(HexTile tile)
        {
            if (Match == null) return;
            Faction activeFaction = Match.ActivePlanningFaction;

            // 0. Card target selection mode (Pang-uuto, Balatik, etc.)
            if (_pendingCardTargetCallback != null && _pendingCardTargetHexes.Contains(tile.Coord))
            {
                var cb = _pendingCardTargetCallback;
                _pendingCardTargetCallback = null;
                _pendingCardTargetHexes.Clear();
                Match.Grid.ClearAllHighlights();
                if (_deployPromptText != null) _deployPromptText.transform.parent.gameObject.SetActive(false);
                cb.Invoke(tile.Coord);
                return;
            }

            // 1. Deployment mode
            if (_pendingRecruitDef != null &&
                (Match.CurrentPhase == MatchPhase.InitialDeployment || Match.CurrentPhase == MatchPhase.CommandAndWeather))
            {
                if (Match.TryRecruitUnit(_pendingRecruitDef, tile.Coord, activeFaction))
                {
                    _pendingRecruitDef = null;
                    Match.Grid.ClearAllHighlights();
                    RefreshUI();
                }
                else
                {
                    if (_deployPromptText != null)
                        _deployPromptText.text = $"<color=#FF7070>Invalid hex {tile.Coord}!</color> Click a GREEN highlighted hex adjacent to your Kampamento/Baryo.";
                }
                return;
            }

            // 2. Planning / Premove: allow queuing Move or Attack in both CommandAndWeather and LockIn
            bool canPlan = Match.CurrentPhase == MatchPhase.CommandAndWeather ||
                           Match.CurrentPhase == MatchPhase.LockInPlayer1 ||
                           Match.CurrentPhase == MatchPhase.LockInPlayer2;
            if (canPlan && _selectedUnit != null && _selectedUnit.Owner == activeFaction)
            {
                if (_reachableMoves.TryGetValue(tile.Coord, out var moveOpt))
                {
                    var queuedUnit = _selectedUnit;
                    bool ok = Match.QueuePlannedAction(activeFaction, new PlannedAction
                    {
                        Type = ActionType.Move,
                        UnitInstanceId = queuedUnit.InstanceId,
                        TargetCoord = tile.Coord,
                        ApCost = moveOpt.ApCost,
                        Description = $"{queuedUnit.Definition.DisplayName} -> {tile.Coord} ({moveOpt.ApCost} AP)"
                    });
                    if (ok)
                        SelectUnit(queuedUnit, Match.Grid.GetTile(queuedUnit.Coord));
                    else
                        ClearSelection();
                    return;
                }

                if (_validAttackTargets.Contains(tile.Coord))
                {
                    var targetUnit = Match.Units.GetUnitAt(tile.Coord);
                    Match.QueuePlannedAction(activeFaction, new PlannedAction
                    {
                        Type = ActionType.Attack,
                        UnitInstanceId = _selectedUnit.InstanceId,
                        TargetCoord = tile.Coord,
                        ApCost = 1,
                        Description = $"{_selectedUnit.Definition.DisplayName} attacks {targetUnit?.Definition.DisplayName ?? tile.Coord.ToString()} (1 AP)"
                    });
                    ClearSelection();
                    return;
                }
            }

            // 3. Otherwise select unit or inspect hex
            var clickedUnit = Match.Units.GetUnitAt(tile.Coord);
            SelectUnit(clickedUnit, tile);
        }

        private void SelectUnit(UnitInstance unit, HexTile tile)
        {
            if (_selectedUnit?.View != null) _selectedUnit.View.SetSelected(false);
            _selectedUnit = unit;
            Match.Grid.ClearAllHighlights();
            _reachableMoves.Clear();
            _validAttackTargets.Clear();

            if (tile != null) tile.SetHighlight(TileHighlightState.Selected);

            if (unit != null)
            {
                unit.View?.SetSelected(true);
                Match.CameraCtrl?.FocusOnPosition(tile.transform.position);

                bool canPlan = Match.CurrentPhase == MatchPhase.CommandAndWeather ||
                               Match.CurrentPhase == MatchPhase.LockInPlayer1 ||
                               Match.CurrentPhase == MatchPhase.LockInPlayer2;
                if (canPlan && unit.Owner == Match.ActivePlanningFaction && !unit.IsStructure)
                {
                    int availAp = unit.Owner == Faction.Player1 ? Match.P1AvailableAp : Match.P2AvailableAp;
                    var cmd = unit.Owner == Faction.Player1 ? Match.P1Commander : Match.P2Commander;
                    int bonusMove = (unit.NightRaidBuffActive && unit.Definition.IsMelee) ? 1 : 0;

                    var plan = unit.Owner == Faction.Player1 ? Match.P1Plan : Match.P2Plan;
                    bool hasQueuedMove = false;
                    HexCoord plannedOrigin = unit.Coord;
                    foreach (var act in plan.Actions)
                    {
                        if (act.UnitInstanceId == unit.InstanceId && act.Type == ActionType.Move)
                        {
                            hasQueuedMove = true;
                            plannedOrigin = act.TargetCoord;
                        }
                    }

                    if (!hasQueuedMove)
                    {
                        _reachableMoves = HexPathfinding.GetReachableHexes(unit, Match.Grid, Match.Units, Match.Weather.CurrentWeatherType, cmd, availAp, bonusMove);
                        foreach (var m in _reachableMoves.Keys)
                            Match.Grid.GetTile(m)?.SetHighlight(TileHighlightState.MoveRange);
                    }

                    if (availAp >= 1)
                    {
                        // Show full attack range envelope (coral-orange) for all troops so players see reach even without an enemy inside
                        int minRng = Mathf.Max(1, unit.Definition.MinRange);
                        int maxRng = CombatResolver.GetEffectiveAttackRange(unit, Match.Weather.CurrentWeatherType);
                        foreach (var kvp in Match.Grid.Tiles)
                        {
                            int d = plannedOrigin.DistanceTo(kvp.Key);
                            if (d >= minRng && d <= maxRng && !_reachableMoves.ContainsKey(kvp.Key))
                                kvp.Value.SetHighlight(TileHighlightState.AttackReach);
                        }

                        // Highlight valid live enemy targets in bright crimson
                        HexCoord savedCoord = unit.Coord;
                        unit.Coord = plannedOrigin;
                        var targets = CombatResolver.GetValidTargets(unit, Match.Grid, Match.Units, Match.Weather.CurrentWeatherType);
                        unit.Coord = savedCoord;
                        foreach (var t in targets)
                        {
                            _validAttackTargets.Add(t.Coord);
                            Match.Grid.GetTile(t.Coord)?.SetHighlight(TileHighlightState.AttackRange);
                        }
                    }
                }
            }

            RefreshUnitPanel(tile);
        }

        private void ClearSelection()
        {
            if (_selectedUnit?.View != null) _selectedUnit.View.SetSelected(false);
            _selectedUnit = null;
            _reachableMoves.Clear();
            _validAttackTargets.Clear();
            Match.Grid.ClearAllHighlights();
            RefreshUnitPanel(null);
        }

        private void RefreshUI()
        {
            if (Match == null) return;

            Faction f = Match.ActivePlanningFaction;
            int p1Cp = Match.Economy.GetCP(Faction.Player1);
            int p2Cp = Match.Economy.GetCP(Faction.Player2);
            int p1Baryos = Match.Grid.CountControlledBaryos(Faction.Player1);
            int p2Baryos = Match.Grid.CountControlledBaryos(Faction.Player2);
            int availAp = f == Faction.Player1 ? Match.P1AvailableAp : Match.P2AvailableAp;

            _topHud?.Refresh(Match.CurrentRound, Match.CurrentPhase, p1Cp, p1Baryos, p2Cp, p2Baryos, availAp);

            var w = Match.Weather.CurrentWeather;
            bool canRedraw = Match.CurrentPhase == MatchPhase.CommandAndWeather &&
                             ((f == Faction.Player1 && Match.P1Commander == CommanderType.AngIlustrado && !Match.P1WeatherRedrawUsed) ||
                              (f == Faction.Player2 && Match.P2Commander == CommanderType.AngIlustrado && !Match.P2WeatherRedrawUsed));
            _weatherPanel?.Refresh(w, canRedraw);

            RefreshRecruitmentBar();
            RefreshCardHand();
            RefreshDeckPanel();
            RefreshPlanSummary();
            RefreshLog();
            RefreshTutorialGuide();
        }

        private void RefreshTutorialGuide()
        {
            if (_tutorialGuideBanner == null || _tutorialGuideText == null) return;
            _tutorialGuideBanner.SetActive(_tutorialGuideVisible);
            if (!_tutorialGuideVisible || Match == null) return;

            var f = Match.ActivePlanningFaction;
            var plan = f == Faction.Player1 ? Match.P1Plan : Match.P2Plan;
            string tip;
            if (Match.CurrentPhase == MatchPhase.CommandAndWeather || Match.CurrentPhase == MatchPhase.InitialDeployment)
            {
                tip = "<b>GUIDE (Step 1 — Draft & Prepare):</b> Click a unit in the bottom bar to deploy near your Kampamento/Baryos, OR click <b>PROCEED TO LOCK-IN</b> (right) to assign Moves & Attacks.";
            }
            else if (Match.CurrentPhase == MatchPhase.LockInPlayer1 || Match.CurrentPhase == MatchPhase.LockInPlayer2)
            {
                if (_selectedUnit == null)
                    tip = "<b>GUIDE (Step 2 — Plan Actions):</b> Click one of your units on the board to see Green Move hexes & Red Attack targets. Queued moves show a persistent Gold Arrow!";
                else if (plan.SelectedCard == null)
                    tip = "<b>GUIDE (Step 3 — Pick Card):</b> Click a Green hex to queue a Move (arrow stays until move!), then pick a Diskarte card from your Hand below and click <b>LOCK IN</b>.";
                else
                    tip = "<b>GUIDE (Step 4 — Ready!):</b> Card & AP planned! Click <b>LOCK IN COMMANDS</b> on the right to reveal & resolve the round.";
            }
            else
            {
                tip = "<b>GUIDE (Resolving):</b> Watch Initiative resolve! Units march along their planned arrows, fire custom attacks, and capture Baryos for +1 CP.";
            }
            _tutorialGuideText.text = tip;
        }

        private void RefreshDeckPanel()
        {
            if (Match == null || Match.Cards == null) return;
            _deckDiscard?.Refresh(Match.Cards.DeckCount, Match.Cards.DiscardCount, Match.Cards.TopDiscard);

            bool showDeployPrompt = _pendingRecruitDef != null &&
                (Match.CurrentPhase == MatchPhase.InitialDeployment || Match.CurrentPhase == MatchPhase.CommandAndWeather);
            if (_pendingRecruitDef != null && !showDeployPrompt)
                _pendingRecruitDef = null;

            if (_deployPromptText != null)
            {
                _deployPromptText.transform.parent.gameObject.SetActive(true);
                if (_pendingCardTargetCallback != null)
                {
                    if (_autoDeployBtn != null) _autoDeployBtn.gameObject.SetActive(true);
                    _autoDeployBtn.GetComponentInChildren<TextMeshProUGUI>().text = "AUTO-PICK";
                }
                else if (showDeployPrompt)
                {
                    if (_autoDeployBtn != null) _autoDeployBtn.gameObject.SetActive(true);
                    _autoDeployBtn.GetComponentInChildren<TextMeshProUGUI>().text = "AUTO DEPLOY";
                    _deployPromptText.text = $"Deploying <b>{_pendingRecruitDef.DisplayName}</b> ({_pendingRecruitDef.CpCost} CP): Click a <color=#55EE77>GREEN hex</color>, right-click to cancel, or:";
                }
                else
                {
                    if (_autoDeployBtn != null) _autoDeployBtn.gameObject.SetActive(false);
                    _deployPromptText.text = Match.CurrentPhase switch
                    {
                        MatchPhase.InitialDeployment => $"<b>STEP 1 — DEPLOY STARTING FORCES ({Match.Economy.GetCP(Match.ActivePlanningFaction)} CP | Troops {Match.GetAliveTroopCount(Match.ActivePlanningFaction)}/{Match.GetCurrentTroopCap()}):</b> Click a unit below, then click a <color=#55EE77>GREEN hex</color>. Click <b>FINISH DEPLOYMENT</b> when ready.",
                        MatchPhase.CommandAndWeather => "<b>PHASE 1 — COMMAND & WEATHER:</b> Recruit units below (optional), then click <b>PROCEED TO LOCK-IN</b> (right) to move & attack!",
                        MatchPhase.LockInPlayer1 => "<b>PHASE 2 — LOCK-IN (P1):</b> 1) Pick a Card below  2) Click your unit -> click <color=#44CCFF>BLUE</color> to Move / <color=#FF5555>RED</color> to Attack  3) Click <b>LOCK IN COMMANDS</b>!",
                        MatchPhase.LockInPlayer2 => "<b>PHASE 2 — LOCK-IN (P2):</b> 1) Pick a Card below  2) Click your unit -> click <color=#44CCFF>BLUE</color> to Move / <color=#FF5555>RED</color> to Attack  3) Click <b>LOCK IN COMMANDS</b>!",
                        MatchPhase.RevealAndResolve => "<b>PHASE 3 — REVEAL & RESOLVE:</b> Executing Initiative & 2 AP momentum bursts...",
                        _ => ""
                    };
                }
            }

            // Clear AP button visibility is handled inside CommandPanelView
        }

        private void RefreshRecruitmentBar()
        {
            bool canRecruit = Match.CurrentPhase == MatchPhase.InitialDeployment || Match.CurrentPhase == MatchPhase.CommandAndWeather;
            _recruitBar?.SetVisible(canRecruit);
            if (!canRecruit) return;

            Faction f = Match.ActivePlanningFaction;
            int cp = Match.Economy.GetCP(f);
            int troops = Match.GetAliveTroopCount(f);
            int troopCap = Match.GetCurrentTroopCap();
            _recruitBar?.Refresh(DangalDataRegistry.RecruitableUnits, cp, _pendingRecruitDef, captured =>
            {
                if (_terrainInspector != null)
                {
                    foreach (Transform c in _terrainInspector.ActionsContainer) Destroy(c.gameObject);
                    _terrainInspector.ShowRecruitDetails(captured, f);
                }
                bool canAfford = cp >= captured.CpCost && troops < troopCap;
                if (!canAfford || _pendingRecruitDef == captured)
                {
                    _pendingRecruitDef = null;
                    Match.Grid.ClearAllHighlights();
                }
                else
                {
                    _pendingRecruitDef = captured;
                    Match.Grid.ClearAllHighlights();
                    _validDeployHexes = Match.Units.GetValidDeploymentHexes(captured, f, Match.Grid, Match.CurrentPhase == MatchPhase.InitialDeployment);
                    foreach (var h in _validDeployHexes)
                        Match.Grid.GetTile(h)?.SetHighlight(TileHighlightState.DeployRange);
                }
                RefreshRecruitmentBar();
                RefreshDeckPanel();
            }, f, troops, troopCap);
        }

        private void RefreshCardHand()
        {
            bool isLockIn = Match.CurrentPhase == MatchPhase.LockInPlayer1 || Match.CurrentPhase == MatchPhase.LockInPlayer2;
            _cardHand?.SetVisible(isLockIn);
            if (!isLockIn) return;

            Faction f = Match.ActivePlanningFaction;
            var plan = f == Faction.Player1 ? Match.P1Plan : Match.P2Plan;
            var hand = Match.Cards.GetHand(f);
            var cmd = DangalDataRegistry.GetCommander(f == Faction.Player1 ? Match.P1Commander : Match.P2Commander);
            bool sigAvailable = !Match.Cards.IsSignatureUsed(f);

            _cardHand?.Refresh(hand, cmd, sigAvailable, plan.SelectedCard,
                (card, handIdx) =>
                {
                    if (_inspectedCard != null && !_inspectedCard.IsSignatureCard && _inspectedCard.HandIndex == handIdx)
                    {
                        _inspectedCard = null;
                        Match.SelectCardForLockIn(f, new Dangal.Cards.LockedCardSelection { IsSignatureCard = false, HandIndex = handIdx, DiskarteCard = card });
                    }
                    else
                    {
                        _inspectedCard = new Dangal.Cards.LockedCardSelection { IsSignatureCard = false, HandIndex = handIdx, DiskarteCard = card };
                        InspectCardSelection(_inspectedCard, f);
                    }
                },
                sigCmd =>
                {
                    if (_inspectedCard != null && _inspectedCard.IsSignatureCard && _inspectedCard.CommanderSignature == sigCmd)
                    {
                        _inspectedCard = null;
                        Match.SelectCardForLockIn(f, new Dangal.Cards.LockedCardSelection { IsSignatureCard = true, CommanderSignature = sigCmd });
                    }
                    else
                    {
                        _inspectedCard = new Dangal.Cards.LockedCardSelection { IsSignatureCard = true, CommanderSignature = sigCmd };
                        InspectCardSelection(_inspectedCard, f);
                    }
                },
                plan.StackedCards);
        }

        private void InspectCardSelection(Dangal.Cards.LockedCardSelection sel, Faction f)
        {
            if (_terrainInspector == null || sel == null) return;
            foreach (Transform c in _terrainInspector.ActionsContainer) Destroy(c.gameObject);

            if (sel.IsSignatureCard)
                _terrainInspector.ShowSignatureDetails(sel.CommanderSignature);
            else
                _terrainInspector.ShowDiskarteDetails(sel.DiskarteCard);

            var useBtn = PixelUITheme.CreatePixelButton("UseCardBtn", _terrainInspector.ActionsContainer, "USE THIS CARD", PixelUITheme.CrimsonBtn, 11.5f);
            useBtn.onClick.AddListener(() =>
            {
                _inspectedCard = null;
                Match.SelectCardForLockIn(f, sel);
            });

            if (!sel.IsSignatureCard)
            {
                var burnBtn = PixelUITheme.CreatePixelButton("BurnCardBtn", _terrainInspector.ActionsContainer, "BURN CARD (+1 AP)", PixelUITheme.CobaltBtn, 11f);
                burnBtn.onClick.AddListener(() =>
                {
                    _inspectedCard = null;
                    Match.BurnCardForAp(f, sel);
                });
            }
        }

        private void RefreshUnitPanel(HexTile tile)
        {
            if (_terrainInspector == null) return;
            foreach (Transform c in _terrainInspector.ActionsContainer) Destroy(c.gameObject);

            if (_selectedUnit != null)
            {
                bool canPlan = Match.CurrentPhase == MatchPhase.CommandAndWeather ||
                               Match.CurrentPhase == MatchPhase.LockInPlayer1 ||
                               Match.CurrentPhase == MatchPhase.LockInPlayer2;
                string phaseHint = (!canPlan && _selectedUnit.Owner == Match.ActivePlanningFaction && !_selectedUnit.IsStructure)
                    ? "\n<color=#E0A840>Click PROCEED TO LOCK-IN (right) to move or attack!</color>"
                    : "";
                _terrainInspector.ShowSelection(tile, _selectedUnit, phaseHint);

                if (canPlan && _selectedUnit.Owner == Match.ActivePlanningFaction && !_selectedUnit.IsStructure)
                {
                    Faction f = Match.ActivePlanningFaction;
                    var uTile = Match.Grid.GetTile(_selectedUnit.Coord);
                    if (uTile != null && uTile.Terrain == TerrainType.Baryo && uTile.OwnerFaction == f && _selectedUnit.AttritionTokens > 0)
                        AddUtilityBtn("Clear Attrition (1 AP)", ActionType.ClearAttritionAtBaryo, _selectedUnit.Coord, f);

                    var cmd = f == Faction.Player1 ? Match.P1Commander : Match.P2Commander;
                    if ((_selectedUnit.Definition.Type == UnitType.Inhinyero || cmd == CommanderType.AngHeneral) &&
                        uTile != null && uTile.Terrain == TerrainType.Kapatagan && !uTile.HasTrench)
                    {
                        AddUtilityBtn("Build Trench (1 AP)", ActionType.InhinyeroBuildTrench, uTile.Coord, f);
                    }

                    if (_selectedUnit.Definition.Type == UnitType.Inhinyero)
                    {
                        foreach (var n in Match.Grid.GetNeighbors(_selectedUnit.Coord))
                        {
                            if (n.Terrain == TerrainType.Ilog && !n.HasBridge)
                                AddUtilityBtn($"Bridge {n.Coord} (1 AP)", ActionType.InhinyeroBuildBridge, n.Coord, f);
                            if (n.HasTrench)
                                AddUtilityBtn($"Destroy Trench {n.Coord}", ActionType.InhinyeroDestroyTrench, n.Coord, f);
                            if (n.HasTrap)
                                AddUtilityBtn($"Clear Trap {n.Coord}", ActionType.InhinyeroClearTrap, n.Coord, f);
                            var adjUnit = Match.Units.GetUnitAt(n.Coord);
                            if (adjUnit != null && adjUnit.IsAlive && !adjUnit.IsStructure && adjUnit.Owner == f && adjUnit.CurrentHp < adjUnit.EffectiveMaxHp)
                                AddUtilityBtn($"Repair {adjUnit.Definition.DisplayName} (1 AP)", ActionType.InhinyeroFieldRepair, n.Coord, f);
                        }
                    }
                }
            }
            else
            {
                _terrainInspector.ShowSelection(tile, null);
            }
        }

        private void AddUtilityBtn(string label, ActionType type, HexCoord target, Faction f)
        {
            var btn = PixelUITheme.CreatePixelButton($"Util_{type}", _terrainInspector.ActionsContainer, label, PixelUITheme.CobaltBtn, 10.5f);
            var le = btn.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 24;
            btn.onClick.AddListener(() =>
            {
                Match.QueuePlannedAction(f, new PlannedAction
                {
                    Type = type,
                    UnitInstanceId = _selectedUnit.InstanceId,
                    TargetCoord = target,
                    ApCost = 1,
                    Description = label
                });
                ClearSelection();
            });
        }

        private void RefreshPlanSummary()
        {
            Faction f = Match.ActivePlanningFaction;
            var plan = f == Faction.Player1 ? Match.P1Plan : Match.P2Plan;
            _commandPanel?.RefreshDial(f, plan, Match.MaxApPerRound, Match.CurrentPhase, Match.GetActiveStackedEffects(f));
        }

        private void RefreshLog()
        {
            _commandPanel?.RefreshLog(Match.CombatLog);
        }

        private void BuildHUD()
        {
            var canvasGo = new GameObject("BattlefieldHUD");
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            canvasGo.AddComponent<GraphicRaycaster>();

            if (FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<UnityEngine.EventSystems.EventSystem>();
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }

            _topHud = gameObject.AddComponent<TopHudView>();
            _topHud.Build(_canvas.transform,
                onToggleGuide: ToggleFieldManual,
                onMenu: ToggleGameMenu,
                onSandboxTools: ToggleSandboxModal);

            _weatherPanel = gameObject.AddComponent<WeatherPanelView>();
            _weatherPanel.Build(_canvas.transform, () => Match.TryUseIlustradoWeatherRedraw(Match.ActivePlanningFaction));

            _terrainInspector = gameObject.AddComponent<TerrainInspectorView>();
            _terrainInspector.Build(_canvas.transform);

            _commandPanel = gameObject.AddComponent<CommandPanelView>();
            _commandPanel.Build(_canvas.transform,
                onUndoAp: () => Match.UndoLastPlannedAction(Match.ActivePlanningFaction),
                onClearAp: () => Match.ClearPlannedActions(Match.ActivePlanningFaction),
                onPrimaryAction: () =>
                {
                    if (Match.CurrentPhase == MatchPhase.LockInPlayer1 || Match.CurrentPhase == MatchPhase.LockInPlayer2)
                        Match.ConfirmLockIn(Match.ActivePlanningFaction);
                    else
                        Match.FinishInitialDeploymentOrCommandPhase();
                });

            _recruitBar = gameObject.AddComponent<RecruitmentBarView>();
            _recruitBar.Build(_canvas.transform);

            _cardHand = gameObject.AddComponent<CardHandLayout>();
            _cardHand.Build(_canvas.transform);

            _deckDiscard = gameObject.AddComponent<DeckDiscardView>();
            _deckDiscard.Build(_canvas.transform, () =>
            {
                Faction f = Match.ActivePlanningFaction;
                int limit = Match.GetHandLimit(f);
                var drawn = Match.Cards.DrawCard(f, limit);
                if (drawn != null)
                {
                    Dangal.Audio.AudioManager.Instance?.PlaySfx(Dangal.Audio.SfxType.CardFlip);
                    RefreshUI();
                }
            });

            _roundTransition = gameObject.AddComponent<RoundTransitionAnimator>();
            _roundTransition.Build(_canvas.transform);

            // Live Tutorial Guide Banner
            _tutorialGuideBanner = PixelUITheme.CreatePixelPanel("TutorialGuideBanner", _canvas.transform, PixelUITheme.CobaltBtn, PixelUITheme.GoldTrim,
                new Vector2(0.22f, 1), new Vector2(0.78f, 1), new Vector2(0, -130), new Vector2(0, -90));
            _tutorialGuideText = PixelUITheme.CreatePixelText("GuideTxt", _tutorialGuideBanner.transform, "", 11.5f, PixelUITheme.TextLight, TextAlignmentOptions.Center);
            _tutorialGuideBanner.SetActive(_tutorialGuideVisible);

            // Deployment Prompt Banner (Compact Top Center)
            var deployBanner = PixelUITheme.CreatePixelPanel("DeployBanner", _canvas.transform, PixelUITheme.PanelSlate, PixelUITheme.GoldTrim,
                new Vector2(0.22f, 1), new Vector2(0.78f, 1), new Vector2(0, -88), new Vector2(0, -50));
            _deployPromptText = PixelUITheme.CreatePixelText("DeployPrompt", deployBanner.transform, "", 12f, PixelUITheme.TextLight, TextAlignmentOptions.Left);
            _deployPromptText.rectTransform.anchorMax = new Vector2(0.76f, 1f);
            _autoDeployBtn = PixelUITheme.CreatePixelButton("AutoDeployBtn", deployBanner.transform, "AUTO DEPLOY", PixelUITheme.GoldTrim, 11f);
            var adrt = _autoDeployBtn.GetComponent<RectTransform>();
            adrt.anchorMin = new Vector2(0.77f, 0.14f);
            adrt.anchorMax = new Vector2(0.98f, 0.86f);
            adrt.offsetMin = adrt.offsetMax = Vector2.zero;
            _autoDeployBtn.onClick.AddListener(() =>
            {
                if (_pendingCardTargetCallback != null && _pendingCardTargetHexes.Count > 0)
                {
                    var cb = _pendingCardTargetCallback;
                    var pick = _pendingCardTargetHexes[0];
                    _pendingCardTargetCallback = null;
                    _pendingCardTargetHexes.Clear();
                    Match.Grid.ClearAllHighlights();
                    _deployPromptText.transform.parent.gameObject.SetActive(false);
                    cb.Invoke(pick);
                    return;
                }
                if (_pendingRecruitDef != null && _validDeployHexes.Count > 0)
                {
                    if (Match.TryRecruitUnit(_pendingRecruitDef, _validDeployHexes[0], Match.ActivePlanningFaction))
                    {
                        _pendingRecruitDef = null;
                        Match.Grid.ClearAllHighlights();
                        RefreshUI();
                    }
                }
            });
            deployBanner.SetActive(true);

            // Compact Top-Center Card Reveal Strip (non-blocking so battlefield stays visible!)
            _revealOverlay = PixelUITheme.CreatePixelPanel("RevealOverlay", _canvas.transform, PixelUITheme.PanelSlate, PixelUITheme.GoldSoft,
                new Vector2(0.28f, 0.68f), new Vector2(0.72f, 0.92f), Vector2.zero, Vector2.zero);
            var p1CardGo = new GameObject("P1RevealCard");
            p1CardGo.transform.SetParent(_revealOverlay.transform, false);
            var p1rt = p1CardGo.AddComponent<RectTransform>();
            p1rt.anchorMin = new Vector2(0.08f, 0.22f);
            p1rt.anchorMax = new Vector2(0.38f, 0.92f);
            p1rt.offsetMin = p1rt.offsetMax = Vector2.zero;
            _p1RevealImg = p1CardGo.AddComponent<Image>();
            _p1RevealImg.preserveAspect = true;

            var p2CardGo = new GameObject("P2RevealCard");
            p2CardGo.transform.SetParent(_revealOverlay.transform, false);
            var p2rt = p2CardGo.AddComponent<RectTransform>();
            p2rt.anchorMin = new Vector2(0.62f, 0.22f);
            p2rt.anchorMax = new Vector2(0.92f, 0.92f);
            p2rt.offsetMin = p2rt.offsetMax = Vector2.zero;
            _p2RevealImg = p2CardGo.AddComponent<Image>();
            _p2RevealImg.preserveAspect = true;

            _revealInfoText = PixelUITheme.CreatePixelText("RevealInfo", _revealOverlay.transform, "", 14f, PixelUITheme.TextLight, TextAlignmentOptions.Center);
            _revealInfoText.rectTransform.anchorMin = new Vector2(0.05f, 0.02f);
            _revealInfoText.rectTransform.anchorMax = new Vector2(0.95f, 0.22f);
            _revealOverlay.SetActive(false);

            DisplaySettingsManager.LoadAndApply();
            _displaySettings = gameObject.AddComponent<DisplaySettingsView>();
            _displaySettings.Build(_canvas.transform);
            BuildGameMenuModal();
        }

        private void ToggleSandboxModal()
        {
            if (_sandboxModal == null) BuildSandboxModal();
            if (_sandboxModal == null) return;
            _sandboxModal.SetActive(!_sandboxModal.activeSelf);
            if (_sandboxModal.activeSelf) _sandboxModal.transform.SetAsLastSibling();
        }

        private void BuildSandboxModal()
        {
            _sandboxModal = new GameObject("SandboxModalBackdrop");
            _sandboxModal.transform.SetParent(_canvas.transform, false);
            var bgRt = _sandboxModal.AddComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = bgRt.offsetMax = Vector2.zero;
            _sandboxModal.AddComponent<Image>().color = new Color(0.02f, 0.03f, 0.04f, 0.45f);

            var panel = PixelUITheme.CreatePixelPanel("SandboxPanel", _sandboxModal.transform,
                new Color(0.08f, 0.11f, 0.13f, 0.88f), PixelUITheme.GoldTrim,
                new Vector2(0.30f, 0.18f), new Vector2(0.70f, 0.82f), Vector2.zero, Vector2.zero);

            var hdr = PixelUITheme.CreatePixelPanel("Header", panel.transform,
                PixelUITheme.HeaderBar, PixelUITheme.GoldTrim,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(10, -44), new Vector2(-10, -10));
            var hTxt = PixelUITheme.CreatePixelText("Title", hdr.transform, "<b>SANDBOX CHEATS & WEATHER</b>", 14f, PixelUITheme.GoldSoft, TextAlignmentOptions.MidlineLeft);
            hTxt.rectTransform.offsetMin = new Vector2(12, 0);

            var closeX = PixelUITheme.CreatePixelText("CloseX", hdr.transform, "<b>X</b>", 17f, PixelUITheme.TextLight, TextAlignmentOptions.Center);
            var xRt = closeX.rectTransform;
            xRt.anchorMin = new Vector2(1, 0.5f);
            xRt.anchorMax = new Vector2(1, 0.5f);
            xRt.pivot = new Vector2(1, 0.5f);
            xRt.sizeDelta = new Vector2(30, 26);
            xRt.anchoredPosition = new Vector2(-8, 0);
            closeX.gameObject.AddComponent<Button>().onClick.AddListener(() => _sandboxModal.SetActive(false));

            var list = new GameObject("SandboxList");
            list.transform.SetParent(panel.transform, false);
            var lRt = list.AddComponent<RectTransform>();
            lRt.anchorMin = Vector2.zero;
            lRt.anchorMax = Vector2.one;
            lRt.offsetMin = new Vector2(16, 14);
            lRt.offsetMax = new Vector2(-16, -54);
            var vlg = list.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 7f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;

            AddGameMenuBtn(list.transform, "+10 CP (Active Player)", PixelUITheme.PlaqueDark, () => Match.SandboxAddCp(Match.ActivePlanningFaction, 10));
            AddGameMenuBtn(list.transform, "REFILL AP TO 12 (Active Player)", PixelUITheme.PlaqueDark, () => Match.SandboxRefillAp(Match.ActivePlanningFaction));
            AddGameMenuBtn(list.transform, "DRAW +1 DISKARTE CARD", PixelUITheme.PlaqueDark, () => Match.SandboxDrawCard(Match.ActivePlanningFaction));
            AddGameMenuBtn(list.transform, "FILL DANGAL METER (5/5)", PixelUITheme.PlaqueDark, () => Match.SandboxFillDangal(Match.ActivePlanningFaction));
            AddGameMenuBtn(list.transform, "HEAL ALL UNITS & CLEAR ATTRITION", new Color(0.18f, 0.46f, 0.28f), () => Match.SandboxHealAll());

            var wLbl = PixelUITheme.CreatePixelText("WLbl", list.transform, "<b>SET WEATHER IMMEDIATELY:</b>", 12.5f, PixelUITheme.GoldSoft, TextAlignmentOptions.Center);
            wLbl.gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;

            var wRow = new GameObject("WeatherRow");
            wRow.transform.SetParent(list.transform, false);
            var wHlg = wRow.AddComponent<HorizontalLayoutGroup>();
            wHlg.spacing = 5f;
            wHlg.childControlWidth = true;
            wHlg.childControlHeight = true;
            foreach (WeatherType wt in System.Enum.GetValues(typeof(WeatherType)))
            {
                WeatherType cap = wt;
                string shortName = wt switch
                {
                    WeatherType.Maaliwalas => "Clear",
                    WeatherType.Bagyo => "Bagyo",
                    WeatherType.MatindingInit => "Heat",
                    WeatherType.MakapalNaHamog => "Fog",
                    _ => "Habagat"
                };
                var wb = PixelUITheme.CreatePixelButton($"W_{wt}", wRow.transform, shortName, PixelUITheme.CobaltBtn, 11.5f);
                wb.onClick.AddListener(() => Match.SandboxSetWeather(cap));
            }
            _sandboxModal.SetActive(false);
        }

        private void ToggleFieldManual()
        {
            if (_fieldManualOverlay == null)
            {
                _fieldManualOverlay = TutorialSceneController.CreateFieldManualOverlay(_canvas.transform, () =>
                {
                    if (_fieldManualOverlay != null) _fieldManualOverlay.SetActive(false);
                });
            }
            else
            {
                _fieldManualOverlay.SetActive(!_fieldManualOverlay.activeSelf);
            }
            if (_fieldManualOverlay != null && _fieldManualOverlay.activeSelf)
                _fieldManualOverlay.transform.SetAsLastSibling();
        }

        private void ToggleGameMenu()
        {
            if (_gameMenuModal == null) return;
            bool next = !_gameMenuModal.activeSelf;
            _gameMenuModal.SetActive(next);
            if (next) _gameMenuModal.transform.SetAsLastSibling();
        }

        private void BuildGameMenuModal()
        {
            _gameMenuModal = new GameObject("GameMenuBackdrop");
            _gameMenuModal.transform.SetParent(_canvas.transform, false);
            var bgRt = _gameMenuModal.AddComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = bgRt.offsetMax = Vector2.zero;
            _gameMenuModal.AddComponent<Image>().color = new Color(0.02f, 0.02f, 0.02f, 0.68f);

            var panel = PixelUITheme.CreatePixelPanel(
                "GameMenuPanel", _gameMenuModal.transform,
                PixelUITheme.PanelSlate, PixelUITheme.GoldTrim,
                new Vector2(0.36f, 0.22f), new Vector2(0.64f, 0.78f),
                Vector2.zero, Vector2.zero);

            var header = PixelUITheme.CreatePixelPanel(
                "Header", panel.transform,
                PixelUITheme.HeaderBar, PixelUITheme.GoldTrim,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(12f, -48f), new Vector2(-12f, -10f));
            var hTxt = PixelUITheme.CreatePixelText("Title", header.transform,
                "<b>GAME MENU</b>", 15f, PixelUITheme.GoldSoft, TextAlignmentOptions.MidlineLeft);
            hTxt.rectTransform.offsetMin = new Vector2(12f, 2f);

            // Simple borderless 'X' close button (no box, no version badge)
            var closeX = PixelUITheme.CreatePixelText("CloseX", header.transform, "<b>X</b>", 18f, PixelUITheme.TextLight, TextAlignmentOptions.Center);
            var xRt = closeX.rectTransform;
            xRt.anchorMin = new Vector2(1f, 0.5f);
            xRt.anchorMax = new Vector2(1f, 0.5f);
            xRt.pivot = new Vector2(1f, 0.5f);
            xRt.sizeDelta = new Vector2(32f, 28f);
            xRt.anchoredPosition = new Vector2(-8f, 0f);
            var xBtn = closeX.gameObject.AddComponent<Button>();
            xBtn.transition = Selectable.Transition.ColorTint;
            xBtn.onClick.AddListener(() => _gameMenuModal.SetActive(false));

            var list = new GameObject("MenuList");
            list.transform.SetParent(panel.transform, false);
            var lRt = list.AddComponent<RectTransform>();
            lRt.anchorMin = Vector2.zero;
            lRt.anchorMax = Vector2.one;
            lRt.offsetMin = new Vector2(20f, 18f);
            lRt.offsetMax = new Vector2(-20f, -62f);
            var vlg = list.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 10f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;

            AddGameMenuBtn(list.transform, "RESUME MATCH", PixelUITheme.CobaltBtn, () => _gameMenuModal.SetActive(false));
            AddGameMenuBtn(list.transform, "SETTINGS", PixelUITheme.PlaqueDark, () => { _gameMenuModal.SetActive(false); _displaySettings?.Show(); });
            AddGameMenuBtn(list.transform, "FIELD MANUAL", PixelUITheme.PlaqueDark, () =>
            {
                _gameMenuModal.SetActive(false);
                ToggleFieldManual();
            });
            AddGameMenuBtn(list.transform, "RESTART MATCH", PixelUITheme.PlaqueDark, () => SceneManager.LoadScene(SceneManager.GetActiveScene().name));
            AddGameMenuBtn(list.transform, "EXIT TO TITLE", PixelUITheme.CrimsonBtn, () => SceneManager.LoadScene("MainMenu"));

            _gameMenuModal.SetActive(false);
        }

        private static void AddGameMenuBtn(Transform parent, string label, Color fill, UnityEngine.Events.UnityAction onClick)
        {
            var btn = PixelUITheme.CreatePixelButton($"Menu_{label}", parent, label, fill, 13.5f);
            btn.onClick.AddListener(onClick);
        }
    }
}
