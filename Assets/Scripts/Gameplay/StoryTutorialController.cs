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
                        "1 / 6 — TOP BAR (ROUND, CP & AP)",
                        "This bar tracks the current Round, Phase, your CP (gold used to recruit troops), and AP (Action Points used to move & attack each round).",
                        SpotlightArrowDir.Up,
                        new Vector2(0, 1), new Vector2(1, 1), new Vector2(6, -50), new Vector2(-6, -2),
                        new Vector2(0.5f, 0.72f), showNextButton: true, blockBackgroundClicks: true,
                        onNext: () => ShowCoachStep(1));
                    break;

                case 1: // Weather Panel
                    _spotlightView.Show(
                        "2 / 6 — WEATHER PANEL",
                        "Weather affects movement, range, and gunpowder! Weather changes only rarely (at least 8 rounds apart), so plan ahead.",
                        SpotlightArrowDir.Left,
                        new Vector2(0, 1), new Vector2(0, 1), new Vector2(4, -208), new Vector2(360, -48),
                        new Vector2(0.46f, 0.72f), showNextButton: true, blockBackgroundClicks: true,
                        onNext: () => ShowCoachStep(2));
                    break;

                case 2: // Troop Recruitment Bar (Interactive!)
                    _spotlightView.Show(
                        "3 / 6 — RECRUIT & DEPLOY AT MAIN CAMP",
                        "Click any troop below to inspect its stats & ability on the left, then click a GREEN hex next to your Kampamento (main camp) to deploy it!",
                        SpotlightArrowDir.Down,
                        new Vector2(0.13f, 0), new Vector2(0.99f, 0), new Vector2(0, 2), new Vector2(0, 112),
                        new Vector2(0.50f, 0.34f), showNextButton: false, blockBackgroundClicks: false);
                    break;

                case 3: // Command Dial & Finish Deployment (Interactive!)
                    _spotlightView.Show(
                        "4 / 6 — COMMAND DIAL & LOCK-IN",
                        "Great! The Command Dial (right) shows your AP, locked cards, and queued actions. Click FINISH DEPLOYMENT (or PROCEED TO LOCK-IN) to continue!",
                        SpotlightArrowDir.Right,
                        new Vector2(1, 0), new Vector2(1, 1), new Vector2(-360, 110), new Vector2(-4, -48),
                        new Vector2(0.56f, 0.52f), showNextButton: false, blockBackgroundClicks: false);
                    break;

                case 4: // Diskarte Card Hand (Interactive!)
                    _spotlightView.Show(
                        "5 / 6 — DISKARTE CARDS (INSPECT FIRST)",
                        "Click any card below to view its effect & Initiative (higher number acts first). Then click USE THIS CARD in the left panel to lock it in!",
                        SpotlightArrowDir.Down,
                        new Vector2(0.14f, 0), new Vector2(1f, 0), new Vector2(0, 4), new Vector2(-362, 216),
                        new Vector2(0.45f, 0.40f), showNextButton: false, blockBackgroundClicks: false);
                    break;

                case 5: // Move & Attack on Board (Interactive!)
                    _spotlightView.Show(
                        "6 / 6 — MOVE, ATTACK & WIN!",
                        "Click your unit on the board: BLUE hexes = Move, RED hexes = Attack! Queue your orders, then click LOCK IN (P1) >>. Capture Baryos or destroy the enemy HQ to WIN!",
                        SpotlightArrowDir.Up,
                        Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero,
                        new Vector2(0.50f, 0.72f), showNextButton: true, blockBackgroundClicks: false,
                        onNext: () => { _spotlightView.Hide(); _coachStep = 99; });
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
