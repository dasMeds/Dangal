using System.Collections.Generic;
using UnityEngine;
using Dangal.Core;
using Dangal.Grid;
using Dangal.UI;

namespace Dangal.Gameplay
{
    /// <summary>
    /// Orchestrates the Guided Story Tutorial ("Ang Huling Pulong"):
    /// 1) Opening dialogue cutscene
    /// 2) Step-by-step dimmed spotlight & arrow callouts that hand-hold every module/decision
    /// 3) Contextual round cutscenes + player Victory epilogue.
    /// </summary>
    public class StoryTutorialController : MonoBehaviour
    {
        private const string PrefsRoundKey = "Dangal_Story_LastRound";
        private const string PrefsTideKey = "Dangal_Story_Tide";

        private MatchController _match;
        private StoryScenarioAsset _scenario;
        private CutsceneModalView _cutsceneView;
        private TutorialSpotlightView _spotlightView;
        private readonly HashSet<string> _seenBeats = new HashSet<string>();

        private int _coachStep = -1;
        private bool _coachSkipped;
        private int _initialTroopsAtStart;

        public int TidePercent { get; private set; }
        public bool IsTideActive => _match != null && _match.CurrentRound >= (_scenario != null ? _scenario.TideStartRound : 8);
        public string ActiveHint { get; private set; } = "";
        public StoryScenarioAsset Scenario => _scenario;

        public void Initialize(MatchController match, StoryScenarioAsset scenarioOverride = null)
        {
            _match = match;
            _scenario = scenarioOverride != null ? scenarioOverride : StoryScenarioAsset.CreateDefaultRuntime();
            _seenBeats.Clear();
            _coachSkipped = false;
            _coachStep = -1;
            TidePercent = 0;

            if (_match != null)
            {
                SpawnStoryGarrisons();
                _match.OnStateChanged += OnMatchStateChanged;
                _initialTroopsAtStart = _match.GetAliveTroopCount(Faction.Player1);
            }

            EnsureViews();

            // 1. First cut into the opening dialogue cutscene, then start hand-holding spotlight!
            var opening = _scenario.Cutscenes.Find(b => b.TriggerOnMatchStart);
            if (opening != null && _cutsceneView != null)
            {
                _seenBeats.Add(opening.BeatId);
                _cutsceneView.PlayBeat(opening, () => ShowCoachStep(0));
            }
            else
            {
                ShowCoachStep(0);
            }
        }

        private void SpawnStoryGarrisons()
        {
            if (_match == null || _match.Grid == null || _match.Units == null) return;

            // Player 1 (Valley Defenders): Sandatahan (bolo vanguard) + Lantaka (bronze cannon by Kampamento)
            SpawnStoryUnit(UnitType.Sandatahan, Faction.Player1, _match.Grid.Player1KampamentoCoord);
            SpawnStoryUnit(UnitType.Lantaka, Faction.Player1, _match.Grid.Player1KampamentoCoord);

            // Player 2 (Colonial Garrison): Guwardiya Sibil + Tiradores patrol
            SpawnStoryUnit(UnitType.GuwardiyaSibil, Faction.Player2, _match.Grid.Player2KampamentoCoord);
            SpawnStoryUnit(UnitType.Tiradores, Faction.Player2, _match.Grid.Player2KampamentoCoord);

            _match.Log("[STORY] Valley vanguard (Sandatahan & Lantaka) and colonial garrison (Guwardiya Sibil & Tiradores) are in position!");
        }

        private void SpawnStoryUnit(UnitType type, Faction owner, HexCoord nearKampamento)
        {
            var def = DangalDataRegistry.GetUnit(type);
            if (def == null) return;
            foreach (var tile in _match.Grid.GetNeighbors(nearKampamento))
            {
                if (tile != null && _match.Units.GetUnitAt(tile.Coord) == null &&
                    (type != UnitType.Kabalyero || tile.Terrain != TerrainType.Kasukalan))
                {
                    var sprite = DangalDataRegistry.GetTeamUnitSprite(type, owner) ?? def.TokenSprite;
                    _match.Units.SpawnUnit(def, owner, tile.Coord, _match.Grid, sprite, DangalDataRegistry.CircleTokenSprite);
                    return;
                }
            }
        }

        private void OnDestroy()
        {
            if (_match != null)
                _match.OnStateChanged -= OnMatchStateChanged;
        }

        private Canvas _tutorialCanvas;

        private void EnsureViews()
        {
            if (_tutorialCanvas == null)
            {
                var cGo = new GameObject("TutorialOverlayCanvas");
                cGo.transform.SetParent(transform, false);
                _tutorialCanvas = cGo.AddComponent<Canvas>();
                _tutorialCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                _tutorialCanvas.sortingOrder = 500;
                var scaler = cGo.AddComponent<UnityEngine.UI.CanvasScaler>();
                scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1600, 900);
                cGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            }

            if (_cutsceneView == null)
            {
                var go = new GameObject("CutsceneModalView");
                go.transform.SetParent(_tutorialCanvas.transform, false);
                _cutsceneView = go.AddComponent<CutsceneModalView>();
                _cutsceneView.Initialize(_tutorialCanvas.transform);
            }

            if (_spotlightView == null)
            {
                var sgo = new GameObject("TutorialSpotlightView");
                sgo.transform.SetParent(_tutorialCanvas.transform, false);
                _spotlightView = sgo.AddComponent<TutorialSpotlightView>();
                _spotlightView.Initialize(_tutorialCanvas.transform, () => _coachSkipped = true);
            }
        }

        private void ShowCoachStep(int step)
        {
            if (_coachSkipped || _spotlightView == null) return;
            _coachStep = step;

            switch (step)
            {
                case 0: // Top HUD Bar
                    _spotlightView.Show(
                        "1 / 6 — COMMAND BAR (ROUND, CP & AP)",
                        "• <b>Round & Phase:</b> Tracks the current round and tactical phase.\n" +
                        "• <b>CP (Gold):</b> Recruit troops around your Kampamento. Each held Baryo grants <b>+1 CP</b> per round.\n" +
                        "• <b>AP (4 per turn):</b> Spend up to <b>2 AP per unit</b> (1 Move + 1 Attack or Ability).",
                        SpotlightArrowDir.Up,
                        new Vector2(0, 1), new Vector2(1, 1), new Vector2(6, -50), new Vector2(-6, -2),
                        new Vector2(0.50f, 0.70f), showNextButton: true, blockBackgroundClicks: true,
                        onNext: () => ShowCoachStep(1),
                        onPrev: null);
                    break;

                case 1: // Weather Panel
                    _spotlightView.Show(
                        "2 / 6 — WEATHER FORECAST",
                        "• Weather shifts every <b>8–12 rounds</b>, reshaping the whole valley.\n" +
                        "• <b>Bagyo / Habagat:</b> Heavy rain weakens gunpowder and floods crossings.\n" +
                        "• <b>Matinding Init / Hamog:</b> Scorching heat drains marches; thick fog masks ambushes.",
                        SpotlightArrowDir.Left,
                        new Vector2(0, 1), new Vector2(0, 1), new Vector2(4, -208), new Vector2(360, -48),
                        new Vector2(0.58f, 0.78f), showNextButton: true, blockBackgroundClicks: true,
                        onNext: () => ShowCoachStep(2),
                        onPrev: () => ShowCoachStep(0));
                    break;

                case 2: // Troop Recruitment Bar (Interactive!)
                    _spotlightView.Show(
                        "3 / 6 — VANGUARD & RECRUITMENT",
                        "• Your vanguard (<b>Sandatahan</b> & <b>Lantaka</b>) is already guarding your Kampamento.\n" +
                        "• Click any troop card below to inspect its stats, then click a <b>GREEN</b> hex to deploy reinforcements.",
                        SpotlightArrowDir.Down,
                        new Vector2(0.13f, 0), new Vector2(0.99f, 0), new Vector2(0, 2), new Vector2(0, 112),
                        new Vector2(0.52f, 0.36f), showNextButton: true, blockBackgroundClicks: false,
                        onNext: () => ShowCoachStep(3),
                        onPrev: () => ShowCoachStep(1));
                    break;

                case 3: // Command Dial & Finish Deployment (Interactive!)
                    _spotlightView.Show(
                        "4 / 6 — COMMAND DIAL & TURN LOG",
                        "• Tracks your remaining <b>AP</b>, queued orders, and active card effects.\n" +
                        "• Use <b>UNDO / CLEAR</b> anytime before locking in your turn.\n" +
                        "• <i>Click FINISH DEPLOYMENT, then PROCEED TO LOCK-IN to enter combat!</i>",
                        SpotlightArrowDir.Right,
                        new Vector2(1, 0), new Vector2(1, 1), new Vector2(-360, 110), new Vector2(-4, -48),
                        new Vector2(0.45f, 0.52f), showNextButton: true, blockBackgroundClicks: false,
                        onNext: () => ShowCoachStep(4),
                        onPrev: () => ShowCoachStep(2));
                    break;

                case 4: // Diskarte Card Hand & Signature (Interactive!)
                    _spotlightView.Show(
                        "5 / 6 — DISKARTE CARDS & SIGNATURE",
                        "• <b>Initiative (Top-Left #):</b> Higher numbers resolve first! Stack up to <b>2 cards</b> per round.\n" +
                        "• Click a card to inspect it, then choose <b>USE THIS CARD</b> or <b>BURN (+1 AP)</b>.\n" +
                        "• <b>SIGNATURE (Right):</b> Your Commander's once-per-match trump card.",
                        SpotlightArrowDir.Down,
                        new Vector2(0, 0), new Vector2(1f, 0), new Vector2(234, 4), new Vector2(-362, 216),
                        new Vector2(0.46f, 0.45f), showNextButton: true, blockBackgroundClicks: false,
                        onNext: () => ShowCoachStep(5),
                        onPrev: () => ShowCoachStep(3));
                    break;

                case 5: // Move & Attack on Board
                    _spotlightView.Show(
                        "6 / 6 — TACTICS, LANTAKA & VICTORY",
                        "• Click a unit: <b>BLUE</b> = Move (1 AP) | <b>RED</b> = Attack (1 AP) — queue a Move then Attack in one flow!\n" +
                        "• <b>Lantaka (Artillery):</b> Fires directly at <b>Range 2–3</b> (3 DMG + 1 splash, no friendly fire).\n" +
                        "• <b>Win by:</b> Destroying enemy <b>Kampamento</b>, defeating their <b>Heneral</b>, or holding <b>10 of 12 Baryos</b>!",
                        SpotlightArrowDir.None,
                        Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero,
                        new Vector2(0.50f, 0.70f), showNextButton: true, blockBackgroundClicks: false,
                        onNext: () => { _spotlightView.Hide(); _coachStep = 99; },
                        onPrev: () => ShowCoachStep(4));
                    break;
            }
        }

        private void OnMatchStateChanged()
        {
            if (_match == null || _coachSkipped || _spotlightView == null) return;

            // Advance from Step 2 (Deploy) -> Step 3 (Command Dial) once player recruits a troop
            if (_coachStep == 2 && _match.GetAliveTroopCount(Faction.Player1) > _initialTroopsAtStart)
            {
                ShowCoachStep(3);
            }
            // Advance from Step 3 -> Step 4 once we enter LockInPlayer1
            else if ((_coachStep == 2 || _coachStep == 3) && _match.CurrentPhase == MatchPhase.LockInPlayer1)
            {
                ShowCoachStep(4);
            }
            // Advance from Step 4 -> Step 5 once player locks in a card
            else if (_coachStep == 4 && _match.P1Plan.SelectedCard != null)
            {
                ShowCoachStep(5);
            }
        }

        public void OnRoundStarted(int round)
        {
            if (_match == null || _scenario == null) return;
            PlayerPrefs.SetInt(PrefsRoundKey, round);

            if (round >= _scenario.TideStartRound)
            {
                TidePercent = Mathf.Clamp(TidePercent + _scenario.TideStepPerRound, 0, 100);
                PlayerPrefs.SetInt(PrefsTideKey, TidePercent);
                _match.Log($"[VALLEY MOMENTUM: {TidePercent}%] Reinforcements rally behind your banner!");
            }

            PlayerPrefs.Save();

            if (TidePercent >= 100)
            {
                TriggerVictoryEpilogue();
                return;
            }

            TriggerMatchingCutscenes(round);
        }

        private void TriggerMatchingCutscenes(int round)
        {
            if (_scenario == null) return;
            EnsureViews();
            foreach (var beat in _scenario.Cutscenes)
            {
                if (_seenBeats.Contains(beat.BeatId)) continue;
                if (beat.TriggerOnTideFull || beat.TriggerOnMatchStart) continue;
                if (beat.TriggerRound == round)
                {
                    _seenBeats.Add(beat.BeatId);
                    _cutsceneView?.PlayBeat(beat, null);
                    break;
                }
            }
        }

        private void TriggerVictoryEpilogue()
        {
            EnsureViews();
            StoryCutsceneBeat epilogue = null;
            foreach (var b in _scenario.Cutscenes)
                if (b.TriggerOnTideFull) { epilogue = b; break; }

            ClearSavedStoryProgress();

            if (epilogue != null && _cutsceneView != null)
            {
                _cutsceneView.PlayBeat(epilogue, () =>
                {
                    _match.Log(_scenario.EpilogueOutcomeTitle);
                    _match.TriggerStoryEnd(Faction.Player1, VictoryType.Supremacy);
                });
            }
            else
            {
                _match.TriggerStoryEnd(Faction.Player1, VictoryType.Supremacy);
            }
        }

        public static void ClearSavedStoryProgress()
        {
            PlayerPrefs.DeleteKey(PrefsRoundKey);
            PlayerPrefs.DeleteKey(PrefsTideKey);
        }
    }
}
