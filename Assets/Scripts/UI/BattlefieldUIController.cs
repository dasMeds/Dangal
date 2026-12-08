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
        private TextMeshProUGUI _topStatusText;
        private TextMeshProUGUI _weatherText;
        private TextMeshProUGUI _unitInfoText;
        private TextMeshProUGUI _planSummaryText;
        private TextMeshProUGUI _logText;
        private Button _primaryActionBtn;
        private TextMeshProUGUI _primaryActionLabel;
        private Button _clearPlanBtn;
        private Button _redrawWeatherBtn;

        private Transform _recruitContainer;
        private Transform _handContainer;
        private GameObject _recruitBarObj;
        private GameObject _handBarObj;
        private Transform _unitActionsContainer;
        private GameObject _revealOverlay;
        private Image _p1RevealImg;
        private Image _p2RevealImg;
        private TextMeshProUGUI _revealInfoText;

        private TextMeshProUGUI _deckCountText;
        private TextMeshProUGUI _discardCountText;
        private Image _discardTopImg;
        private TextMeshProUGUI _deployPromptText;
        private Button _autoDeployBtn;
        private GameObject _tutorialGuideBanner;
        private TextMeshProUGUI _tutorialGuideText;
        private bool _tutorialGuideVisible;

        private System.Action<HexCoord> _pendingCardTargetCallback;
        private List<HexCoord> _pendingCardTargetHexes = new List<HexCoord>();
        private GameObject _pagEspiyaModal;

        private UnitDefinition _pendingRecruitDef;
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
                _p1RevealImg.color = s1 != null ? Color.white : UITheme.PanelDark;
            }
            if (_p2RevealImg != null)
            {
                var s2 = p2?.IsSignatureCard == true ? p2.CommanderSignature?.ArtworkSprite : p2?.DiskarteCard?.ArtworkSprite;
                _p2RevealImg.sprite = s2;
                _p2RevealImg.color = s2 != null ? Color.white : UITheme.PanelDark;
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
            if (Match == null || _selectedUnit == null || _unitInfoText == null) return;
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
            {
                _unitInfoText.text = $"<b>{_selectedUnit.Definition.DisplayName} -> {tile.Coord}</b>\n<color=#FFE070>Forecast: {forecast}</color>";
            }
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

            // 2. Lock-In planning: check if clicking a valid Move or Attack target for selected unit
            bool isLockIn = Match.CurrentPhase == MatchPhase.LockInPlayer1 || Match.CurrentPhase == MatchPhase.LockInPlayer2;
            if (isLockIn && _selectedUnit != null && _selectedUnit.Owner == activeFaction)
            {
                if (_reachableMoves.TryGetValue(tile.Coord, out var moveOpt))
                {
                    Match.QueuePlannedAction(activeFaction, new PlannedAction
                    {
                        Type = ActionType.Move,
                        UnitInstanceId = _selectedUnit.InstanceId,
                        TargetCoord = tile.Coord,
                        ApCost = moveOpt.ApCost,
                        Description = $"{_selectedUnit.Definition.DisplayName} -> {tile.Coord} ({moveOpt.ApCost} AP)"
                    });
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

                bool isLockIn = Match.CurrentPhase == MatchPhase.LockInPlayer1 || Match.CurrentPhase == MatchPhase.LockInPlayer2;
                if (isLockIn && unit.Owner == Match.ActivePlanningFaction && !unit.IsStructure)
                {
                    int availAp = unit.Owner == Faction.Player1 ? Match.P1AvailableAp : Match.P2AvailableAp;
                    var cmd = unit.Owner == Faction.Player1 ? Match.P1Commander : Match.P2Commander;
                    int bonusMove = (unit.NightRaidBuffActive && unit.Definition.IsMelee) ? 1 : 0;

                    _reachableMoves = HexPathfinding.GetReachableHexes(unit, Match.Grid, Match.Units, Match.Weather.CurrentWeatherType, cmd, availAp, bonusMove);
                    foreach (var m in _reachableMoves.Keys)
                        Match.Grid.GetTile(m)?.SetHighlight(TileHighlightState.MoveRange);

                    if (availAp >= 1)
                    {
                        foreach (var t in CombatResolver.GetValidTargets(unit, Match.Grid, Match.Units, Match.Weather.CurrentWeatherType))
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

            _topStatusText.text =
                $"<b>ROUND {Match.CurrentRound}/{Match.Config.MaxRounds}</b>  |  Phase: <color=#F5C451>{Match.CurrentPhase}</color>  |  " +
                $"P1 CP: <b>{p1Cp}</b> (Baryos: {p1Baryos})  |  P2 CP: <b>{p2Cp}</b> (Baryos: {p2Baryos})  |  AP Left: <b>{availAp}</b>";

            var w = Match.Weather.CurrentWeather;
            _weatherText.text = w != null
                ? $"<b>WEATHER: {w.WeatherName}</b> ({w.Subtitle})\n{w.TerrainModifiersText} | {w.CombatUnitEffectsText}"
                : "WEATHER: Maaliwalas";

            bool canRedraw = Match.CurrentPhase == MatchPhase.CommandAndWeather &&
                             ((f == Faction.Player1 && Match.P1Commander == CommanderType.AngIlustrado && !Match.P1WeatherRedrawUsed) ||
                              (f == Faction.Player2 && Match.P2Commander == CommanderType.AngIlustrado && !Match.P2WeatherRedrawUsed));
            _redrawWeatherBtn.gameObject.SetActive(canRedraw);

            _primaryActionLabel.text = Match.CurrentPhase switch
            {
                MatchPhase.InitialDeployment => "FINISH DEPLOYMENT",
                MatchPhase.CommandAndWeather => "PROCEED TO LOCK-IN",
                MatchPhase.LockInPlayer1 => "LOCK IN COMMANDS (P1)",
                MatchPhase.LockInPlayer2 => "LOCK IN COMMANDS (P2)",
                MatchPhase.RevealAndResolve => "RESOLVING...",
                _ => "CONTINUE"
            };
            _primaryActionBtn.interactable = Match.CurrentPhase != MatchPhase.RevealAndResolve;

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
            if (_deckCountText != null)
                _deckCountText.text = $"<b>DISKARTE DECK</b>\nCards Left: <b>{Match.Cards.DeckCount}</b>\n<size=10><color=#E0A840>(Click to Draw if < Limit)</color></size>";

            if (_discardCountText != null)
                _discardCountText.text = $"<b>DISCARD</b>\n({Match.Cards.DiscardCount})";

            if (_discardTopImg != null)
            {
                var top = Match.Cards.TopDiscard;
                _discardTopImg.sprite = top != null ? top.ArtworkSprite : null;
                _discardTopImg.color = top != null && top.ArtworkSprite != null ? Color.white : new Color(0.18f, 0.15f, 0.13f, 0.9f);
            }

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
                        MatchPhase.InitialDeployment => "<b>STEP 1 — DEPLOY STARTING FORCES (6 CP):</b> Click a unit below, then click a <color=#55EE77>GREEN hex</color>. Click <b>FINISH DEPLOYMENT</b> when ready.",
                        MatchPhase.CommandAndWeather => "<b>PHASE 1 — COMMAND & WEATHER:</b> Recruit units below (optional), then click <b>PROCEED TO LOCK-IN</b> (right) to move & attack!",
                        MatchPhase.LockInPlayer1 => "<b>PHASE 2 — LOCK-IN (P1):</b> 1) Pick a Card below  2) Click your unit -> click <color=#44CCFF>BLUE</color> to Move / <color=#FF5555>RED</color> to Attack  3) Click <b>LOCK IN COMMANDS</b>!",
                        MatchPhase.LockInPlayer2 => "<b>PHASE 2 — LOCK-IN (P2):</b> 1) Pick a Card below  2) Click your unit -> click <color=#44CCFF>BLUE</color> to Move / <color=#FF5555>RED</color> to Attack  3) Click <b>LOCK IN COMMANDS</b>!",
                        MatchPhase.RevealAndResolve => "<b>PHASE 3 — REVEAL & RESOLVE:</b> Executing Initiative & 2 AP momentum bursts...",
                        _ => ""
                    };
                }
            }

            if (_clearPlanBtn != null)
            {
                bool isLockIn = Match.CurrentPhase == MatchPhase.LockInPlayer1 || Match.CurrentPhase == MatchPhase.LockInPlayer2;
                _clearPlanBtn.gameObject.SetActive(isLockIn);
            }
        }

        private void RefreshRecruitmentBar()
        {
            foreach (Transform c in _recruitContainer) Destroy(c.gameObject);

            bool canRecruit = Match.CurrentPhase == MatchPhase.InitialDeployment || Match.CurrentPhase == MatchPhase.CommandAndWeather;
            if (_recruitBarObj != null) _recruitBarObj.SetActive(canRecruit);
            if (!canRecruit) return;

            Faction f = Match.ActivePlanningFaction;
            int cp = Match.Economy.GetCP(f);

            foreach (var def in DangalDataRegistry.RecruitableUnits)
            {
                var btn = UITheme.CreateStyledButton($"Recruit_{def.Type}", _recruitContainer,
                    $"<b>{def.DisplayName}</b>\n{def.CpCost} CP | HP:{def.MaxHp} M:{def.Move} R:{def.Range} D:{def.BaseDamage}",
                    _pendingRecruitDef == def ? UITheme.AccentGold : UITheme.PanelDark, 10);
                var lbl = btn.GetComponentInChildren<TextMeshProUGUI>();
                if (lbl != null)
                {
                    lbl.alignment = TextAlignmentOptions.Left;
                    lbl.rectTransform.offsetMin = new Vector2(46, 2);
                    lbl.rectTransform.offsetMax = new Vector2(-4, -2);
                }
                if (def.TokenSprite != null)
                {
                    var iconGo = new GameObject("Icon");
                    iconGo.transform.SetParent(btn.transform, false);
                    var irt = iconGo.AddComponent<RectTransform>();
                    irt.anchorMin = new Vector2(0, 0.1f);
                    irt.anchorMax = new Vector2(0, 0.9f);
                    irt.offsetMin = new Vector2(4, 0);
                    irt.offsetMax = new Vector2(42, 0);
                    var img = iconGo.AddComponent<Image>();
                    img.sprite = def.TokenSprite;
                    img.preserveAspect = true;
                }
                btn.interactable = cp >= def.CpCost;
                var le = btn.gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = 162;
                le.preferredHeight = 54;

                var captured = def;
                btn.onClick.AddListener(() =>
                {
                    if (_pendingRecruitDef == captured)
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
                });
            }
        }

        private void RefreshCardHand()
        {
            foreach (Transform c in _handContainer) Destroy(c.gameObject);

            bool isLockIn = Match.CurrentPhase == MatchPhase.LockInPlayer1 || Match.CurrentPhase == MatchPhase.LockInPlayer2;
            if (_handBarObj != null) _handBarObj.SetActive(isLockIn);
            if (!isLockIn) return;

            Faction f = Match.ActivePlanningFaction;
            var plan = f == Faction.Player1 ? Match.P1Plan : Match.P2Plan;
            var hand = Match.Cards.GetHand(f);

            foreach (var card in hand)
            {
                bool selected = plan.SelectedCard != null && !plan.SelectedCard.IsSignatureCard && plan.SelectedCard.DiskarteCard == card;
                var btn = UITheme.CreateStyledButton($"Card_{card.Type}", _handContainer,
                    card.ArtworkSprite != null ? "" : $"[{card.Initiative}] {card.CardName}\n<size=10>{card.EffectDescription}</size>",
                    selected ? UITheme.AccentGold : UITheme.PanelDark, 12);
                if (card.ArtworkSprite != null)
                {
                    var artImg = btn.GetComponent<Image>();
                    artImg.sprite = card.ArtworkSprite;
                    artImg.preserveAspect = true;
                    artImg.color = selected ? new Color(1f, 0.95f, 0.7f, 1f) : Color.white;
                    var badge = UITheme.CreatePanel("InitBadge", btn.transform, selected ? UITheme.AccentGold : UITheme.AccentCrimson,
                        new Vector2(0, 0.72f), new Vector2(0.32f, 1f), Vector2.zero, Vector2.zero);
                    UITheme.CreateText("InitTxt", badge.transform, card.Initiative.ToString(), 13, UITheme.TextLight, TextAlignmentOptions.Center);
                }
                    var le = btn.gameObject.AddComponent<LayoutElement>();
                    le.preferredWidth = 108;
                    le.preferredHeight = 140;

                var captured = card;
                btn.onClick.AddListener(() =>
                {
                    Match.SelectCardForLockIn(f, new LockedCardSelection { IsSignatureCard = false, DiskarteCard = captured });
                });
            }

            if (!Match.Cards.IsSignatureUsed(f))
            {
                var cmd = DangalDataRegistry.GetCommander(f == Faction.Player1 ? Match.P1Commander : Match.P2Commander);
                if (cmd != null)
                {
                    bool selected = plan.SelectedCard != null && plan.SelectedCard.IsSignatureCard;
                    var sigBtn = UITheme.CreateStyledButton($"Sig_{cmd.Type}", _handContainer,
                        $"[SIG {cmd.SignatureInitiative}] {cmd.SignatureCardName}\n<size=10>{cmd.SignatureDescription}</size>",
                        selected ? UITheme.AccentGold : new Color(0.32f, 0.22f, 0.12f, 0.95f), 12);
                    var le = sigBtn.gameObject.AddComponent<LayoutElement>();
                    le.preferredWidth = 180;
                    le.preferredHeight = 96;
                    sigBtn.onClick.AddListener(() =>
                    {
                        Match.SelectCardForLockIn(f, new LockedCardSelection { IsSignatureCard = true, CommanderSignature = cmd });
                    });
                }
            }
        }

        private void RefreshUnitPanel(HexTile tile)
        {
            foreach (Transform c in _unitActionsContainer) Destroy(c.gameObject);

            if (_selectedUnit != null)
            {
                var d = _selectedUnit.Definition;
                bool isLockIn = Match.CurrentPhase == MatchPhase.LockInPlayer1 || Match.CurrentPhase == MatchPhase.LockInPlayer2;
                string phaseHint = (!isLockIn && _selectedUnit.Owner == Match.ActivePlanningFaction && !_selectedUnit.IsStructure)
                    ? "\n<color=#E0A840>Click PROCEED TO LOCK-IN (right) to move or attack!</color>"
                    : "";
                _unitInfoText.text =
                    $"<b>{d.DisplayName}</b> ({_selectedUnit.Owner} | {d.Class})\n" +
                    $"HP: {_selectedUnit.CurrentHp}/{_selectedUnit.EffectiveMaxHp}  Attr: {_selectedUnit.AttritionTokens}  " +
                    $"Move: {d.Move}  Rng: {CombatResolver.GetEffectiveAttackRange(_selectedUnit, Match.Weather.CurrentWeatherType)}  DMG: {d.BaseDamage}\n" +
                    $"<size=12>{d.SpecialAbilityDescription}</size>{phaseHint}";

                if (isLockIn && _selectedUnit.Owner == Match.ActivePlanningFaction && !_selectedUnit.IsStructure)
                {
                    Faction f = Match.ActivePlanningFaction;
                    if (_selectedUnit.Definition.Type == UnitType.Lantaka && !_selectedUnit.IsLantakaSetUp)
                        AddUtilityBtn("Setup Lantaka (1 AP)", ActionType.LantakaSetup, _selectedUnit.Coord, f);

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
                        }
                    }
                }
            }
            else if (tile != null)
            {
                _unitInfoText.text = $"<b>Hex {tile.Coord}</b> — {tile.Terrain}\nOwner: {tile.OwnerFaction} | Trench: {tile.HasTrench} | Bridge: {tile.HasBridge}";
            }
            else
            {
                _unitInfoText.text = "Click a hex or unit token to inspect. WASD/Drag to pan, Scroll to zoom, Q/E rotate, R reset.";
            }
        }

        private void AddUtilityBtn(string label, ActionType type, HexCoord target, Faction f)
        {
            var btn = UITheme.CreateStyledButton($"Util_{type}", _unitActionsContainer, label, UITheme.AccentCobalt, 11);
            var le = btn.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 28;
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
            string cardName = plan.SelectedCard?.DisplayName ?? "None selected";
            var lines = new List<string> { $"<b>{f} Command Dial</b>", $"Card: <color=#F5C451>{cardName}</color>", $"AP Planned: {plan.TotalApAllocated}/{Match.MaxApPerRound}" };
            foreach (var a in plan.Actions)
                lines.Add($"• {a.Description}");
            _planSummaryText.text = string.Join("\n", lines);
        }

        private void RefreshLog()
        {
            int count = Match.CombatLog.Count;
            int start = Mathf.Max(0, count - 6);
            var recent = new List<string>();
            for (int i = start; i < count; i++) recent.Add(Match.CombatLog[i]);
            _logText.text = string.Join("\n", recent);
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

            // Top Bar (compact 40px)
            var topBar = UITheme.CreatePanel("TopBar", _canvas.transform, UITheme.PanelDark, new Vector2(0, 1), new Vector2(1, 1), new Vector2(8, -44), new Vector2(-8, -4));
            _topStatusText = UITheme.CreateText("Status", topBar.transform, "", 14, UITheme.TextLight, TextAlignmentOptions.Left);

            var guideBtn = UITheme.CreateStyledButton("GuideBtn", topBar.transform, "? GUIDE", UITheme.AccentCobalt, 12);
            var grt = guideBtn.GetComponent<RectTransform>();
            grt.anchorMin = new Vector2(1, 0.1f);
            grt.anchorMax = new Vector2(1, 0.9f);
            grt.offsetMin = new Vector2(-174, 0);
            grt.offsetMax = new Vector2(-92, 0);
            guideBtn.onClick.AddListener(() => { _tutorialGuideVisible = !_tutorialGuideVisible; RefreshTutorialGuide(); });

            var menuBtn = UITheme.CreateStyledButton("MenuBtn", topBar.transform, "MENU", UITheme.PanelDark, 12);
            var mrt = menuBtn.GetComponent<RectTransform>();
            mrt.anchorMin = new Vector2(1, 0.1f);
            mrt.anchorMax = new Vector2(1, 0.9f);
            mrt.offsetMin = new Vector2(-86, 0);
            mrt.offsetMax = new Vector2(-6, 0);
            menuBtn.onClick.AddListener(() => SceneManager.LoadScene("MainMenu"));

            // Live Tutorial Guide Banner (below DeployBanner)
            _tutorialGuideBanner = UITheme.CreatePanel("TutorialGuideBanner", _canvas.transform, new Color(0.12f, 0.22f, 0.34f, 0.92f),
                new Vector2(0.22f, 1), new Vector2(0.78f, 1), new Vector2(0, -130), new Vector2(0, -90));
            _tutorialGuideText = UITheme.CreateText("GuideTxt", _tutorialGuideBanner.transform, "", 12, UITheme.TextLight, TextAlignmentOptions.Center);
            _tutorialGuideBanner.SetActive(_tutorialGuideVisible);

            // Weather Panel (Compact Top Left)
            var weatherPanel = UITheme.CreatePanel("WeatherPanel", _canvas.transform, UITheme.PanelDark, new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, -108), new Vector2(310, -48));
            _weatherText = UITheme.CreateText("WeatherTxt", weatherPanel.transform, "", 11, UITheme.TextLight);

            _redrawWeatherBtn = UITheme.CreateStyledButton("RedrawWeatherBtn", weatherPanel.transform, "REDRAW WEATHER", UITheme.AccentGold, 10);
            var rwrt = _redrawWeatherBtn.GetComponent<RectTransform>();
            rwrt.anchorMin = new Vector2(1, 0.1f);
            rwrt.anchorMax = new Vector2(1, 0.55f);
            rwrt.offsetMin = new Vector2(-115, 0);
            rwrt.offsetMax = new Vector2(-5, 0);
            _redrawWeatherBtn.onClick.AddListener(() => Match.TryUseIlustradoWeatherRedraw(Match.ActivePlanningFaction));

            // Left Unit Info Panel (Compact)
            var unitPanel = UITheme.CreatePanel("UnitPanel", _canvas.transform, UITheme.PanelDark, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(8, -110), new Vector2(268, 110));
            _unitInfoText = UITheme.CreateText("UnitTxt", unitPanel.transform, "", 12, UITheme.TextLight);
            _unitInfoText.rectTransform.offsetMin = new Vector2(8, 78);

            var actContainerGo = new GameObject("UnitActions");
            actContainerGo.transform.SetParent(unitPanel.transform, false);
            var acrt = actContainerGo.AddComponent<RectTransform>();
            acrt.anchorMin = new Vector2(0, 0);
            acrt.anchorMax = new Vector2(1, 0);
            acrt.offsetMin = new Vector2(8, 6);
            acrt.offsetMax = new Vector2(-8, 74);
            var vlg = actContainerGo.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 4;
            _unitActionsContainer = actContainerGo.transform;

            // Right Command Dial & Combat Log (Compact 264px wide)
            var rightPanel = UITheme.CreatePanel("RightPanel", _canvas.transform, UITheme.PanelDark, new Vector2(1, 0.20f), new Vector2(1, 0.90f), new Vector2(-272, 0), new Vector2(-8, 0));
            _planSummaryText = UITheme.CreateText("PlanTxt", rightPanel.transform, "", 12, UITheme.TextLight);
            _planSummaryText.rectTransform.anchorMin = new Vector2(0, 0.45f);
            _planSummaryText.rectTransform.anchorMax = new Vector2(1, 1f);

            _logText = UITheme.CreateText("LogTxt", rightPanel.transform, "", 10, new Color(0.85f, 0.82f, 0.72f));
            _logText.rectTransform.anchorMin = new Vector2(0, 0.14f);
            _logText.rectTransform.anchorMax = new Vector2(1, 0.45f);

            _clearPlanBtn = UITheme.CreateStyledButton("ClearPlanBtn", rightPanel.transform, "CLEAR AP", UITheme.PanelDark, 11);
            var cprt = _clearPlanBtn.GetComponent<RectTransform>();
            cprt.anchorMin = new Vector2(0.04f, 0.02f);
            cprt.anchorMax = new Vector2(0.44f, 0.11f);
            cprt.offsetMin = cprt.offsetMax = Vector2.zero;
            _clearPlanBtn.onClick.AddListener(() => Match.ClearPlannedActions(Match.ActivePlanningFaction));

            _primaryActionBtn = UITheme.CreateStyledButton("PrimaryActionBtn", rightPanel.transform, "CONTINUE", UITheme.AccentCrimson, 12);
            _primaryActionLabel = _primaryActionBtn.GetComponentInChildren<TextMeshProUGUI>();
            var part = _primaryActionBtn.GetComponent<RectTransform>();
            part.anchorMin = new Vector2(0.47f, 0.02f);
            part.anchorMax = new Vector2(0.96f, 0.11f);
            part.offsetMin = part.offsetMax = Vector2.zero;
            _primaryActionBtn.onClick.AddListener(() => Match.FinishInitialDeploymentOrCommandPhase());

            // Bottom Recruitment Bar (Right of DeckPanel)
            _recruitBarObj = UITheme.CreatePanel("RecruitBar", _canvas.transform, UITheme.PanelDark, new Vector2(0.13f, 0), new Vector2(0.99f, 0), new Vector2(0, 6), new Vector2(0, 68));
            var recHlg = _recruitBarObj.AddComponent<HorizontalLayoutGroup>();
            recHlg.spacing = 5;
            recHlg.padding = new RectOffset(6, 6, 5, 5);
            recHlg.childAlignment = TextAnchor.MiddleCenter;
            _recruitContainer = _recruitBarObj.transform;

            // Bottom Card Hand Bar (Bigger crisp tray for Lock-In cards)
            _handBarObj = UITheme.CreatePanel("HandBar", _canvas.transform, UITheme.PanelDark, new Vector2(0.13f, 0), new Vector2(0.82f, 0), new Vector2(0, 6), new Vector2(0, 162));
            var handHlg = _handBarObj.AddComponent<HorizontalLayoutGroup>();
            handHlg.spacing = 10;
            handHlg.padding = new RectOffset(10, 10, 8, 8);
            handHlg.childAlignment = TextAnchor.MiddleCenter;
            _handContainer = _handBarObj.transform;

            // Side Card Deck & Discard Pile (Tucked cleanly in Bottom-Left Corner)
            var deckPanel = UITheme.CreatePanel("DeckPanel", _canvas.transform, UITheme.PanelDark, new Vector2(0, 0), new Vector2(0, 0), new Vector2(8, 6), new Vector2(194, 132));
            var deckBtn = UITheme.CreateStyledButton("DrawDeckBtn", deckPanel.transform, "", new Color(0.38f, 0.14f, 0.14f, 1f), 11);
            var dbrt = deckBtn.GetComponent<RectTransform>();
            dbrt.anchorMin = new Vector2(0.05f, 0.08f);
            dbrt.anchorMax = new Vector2(0.49f, 0.92f);
            dbrt.offsetMin = dbrt.offsetMax = Vector2.zero;
            _deckCountText = deckBtn.GetComponentInChildren<TextMeshProUGUI>();
            deckBtn.onClick.AddListener(() =>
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

            var discardSlot = UITheme.CreatePanel("DiscardSlot", deckPanel.transform, new Color(0.16f, 0.14f, 0.12f, 0.95f), new Vector2(0.53f, 0.08f), new Vector2(0.95f, 0.92f), Vector2.zero, Vector2.zero);
            _discardTopImg = discardSlot.GetComponent<Image>();
            _discardTopImg.preserveAspect = true;
            _discardCountText = UITheme.CreateText("DiscardTxt", discardSlot.transform, "DISCARD (0)", 10, UITheme.TextLight, TextAlignmentOptions.Center);

            // Deployment Prompt Banner (Compact Top Center)
            var deployBanner = UITheme.CreatePanel("DeployBanner", _canvas.transform, UITheme.PanelDark, new Vector2(0.22f, 1), new Vector2(0.78f, 1), new Vector2(0, -88), new Vector2(0, -48));
            _deployPromptText = UITheme.CreateText("DeployPrompt", deployBanner.transform, "", 13, UITheme.TextLight, TextAlignmentOptions.Left);
            _deployPromptText.rectTransform.anchorMax = new Vector2(0.74f, 1f);
            _autoDeployBtn = UITheme.CreateStyledButton("AutoDeployBtn", deployBanner.transform, "AUTO DEPLOY", UITheme.AccentGold, 12);
            var adrt = _autoDeployBtn.GetComponent<RectTransform>();
            adrt.anchorMin = new Vector2(0.75f, 0.12f);
            adrt.anchorMax = new Vector2(0.98f, 0.88f);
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
            _revealOverlay = UITheme.CreatePanel("RevealOverlay", _canvas.transform, new Color(0.06f, 0.05f, 0.04f, 0.88f),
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

            _revealInfoText = UITheme.CreateText("RevealInfo", _revealOverlay.transform, "", 16, UITheme.TextLight, TextAlignmentOptions.Center);
            _revealInfoText.rectTransform.anchorMin = new Vector2(0.05f, 0.02f);
            _revealInfoText.rectTransform.anchorMax = new Vector2(0.95f, 0.22f);
            _revealOverlay.SetActive(false);

            // Wire primary button to also confirm LockIn when in LockIn phases
            _primaryActionBtn.onClick.RemoveAllListeners();
            _primaryActionBtn.onClick.AddListener(() =>
            {
                if (Match.CurrentPhase == MatchPhase.LockInPlayer1 || Match.CurrentPhase == MatchPhase.LockInPlayer2)
                    Match.ConfirmLockIn(Match.ActivePlanningFaction);
                else
                    Match.FinishInitialDeploymentOrCommandPhase();
            });
        }
    }
}
