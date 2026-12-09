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
                        "1 / 6 — TOP BAR (ROUND, CP, AP & TROOP CAP)",
                        "• <b>Round & Phase:</b> Shows the match turn and current step.\n" +
                        "• <b>CP (Gold):</b> Used to recruit new troops. Gain +1 CP/round per Baryo you hold.\n" +
                        "• <b>AP (4 per turn):</b> Spent to move, attack, or setup cannons.",
                        SpotlightArrowDir.Up,
                        new Vector2(0, 1), new Vector2(1, 1), new Vector2(6, -50), new Vector2(-6, -2),
                        new Vector2(0.50f, 0.70f), showNextButton: true, blockBackgroundClicks: true,
                        onNext: () => ShowCoachStep(1),
                        onPrev: null);
                    break;

                case 1: // Weather Panel
                    _spotlightView.Show(
                        "2 / 6 — WEATHER PANEL",
                        "• Shows the active Weather (changes rarely — every 8 to 12 turns).\n" +
                        "• <b>Storms / Rain:</b> Slow rivers & weaken gunpowder.\n" +
                        "• <b>Heat / Fog:</b> Limit long moves or shrink attack range.",
                        SpotlightArrowDir.Left,
                        new Vector2(0, 1), new Vector2(0, 1), new Vector2(4, -208), new Vector2(360, -48),
                        new Vector2(0.58f, 0.78f), showNextButton: true, blockBackgroundClicks: true,
                        onNext: () => ShowCoachStep(2),
                        onPrev: () => ShowCoachStep(0));
                    break;

                case 2: // Troop Recruitment Bar (Interactive!)
                    _spotlightView.Show(
                        "3 / 6 — PRE-DEPLOYED FORCES & RECRUITMENT",
                        "• Your story vanguard (<b>Sandatahan</b> & <b>Lantaka</b>) is already deployed around your Kampamento!\n" +
                        "• Click any troop below to inspect its stats, and deploy 1 more on a <b>GREEN</b> hex next to your camp.",
                        SpotlightArrowDir.Down,
                        new Vector2(0.13f, 0), new Vector2(0.99f, 0), new Vector2(0, 2), new Vector2(0, 112),
                        new Vector2(0.52f, 0.36f), showNextButton: true, blockBackgroundClicks: false,
                        onNext: () => ShowCoachStep(3),
                        onPrev: () => ShowCoachStep(1));
                    break;

                case 3: // Command Dial & Finish Deployment (Interactive!)
                    _spotlightView.Show(
                        "4 / 6 — COMMAND DIAL & TURN LOG",
                        "• Shows your remaining <b>AP</b>, locked cards, active trap/buff effects, and queued orders.\n" +
                        "• Use <b>UNDO / CLEAR</b> to fix mistakes anytime.\n" +
                        "• <i>Click FINISH DEPLOYMENT (then PROCEED TO LOCK-IN) to start fighting!</i>",
                        SpotlightArrowDir.Right,
                        new Vector2(1, 0), new Vector2(1, 1), new Vector2(-360, 110), new Vector2(-4, -48),
                        new Vector2(0.45f, 0.52f), showNextButton: true, blockBackgroundClicks: false,
                        onNext: () => ShowCoachStep(4),
                        onPrev: () => ShowCoachStep(2));
                    break;

                case 4: // Diskarte Card Hand & Signature (Interactive!)
                    _spotlightView.Show(
                        "5 / 6 — DISKARTE CARDS & SIGNATURE SKILL",
                        "• <b>Initiative (Top-Left #):</b> Higher number acts first this round!\n" +
                        "• Click a card to read it on the left, then click <b>USE THIS CARD</b>.\n" +
                        "• <b>Right Box (SIGNATURE):</b> Your Commander's 1-time power (turns gray when used).",
                        SpotlightArrowDir.Down,
                        new Vector2(0, 0), new Vector2(1f, 0), new Vector2(234, 4), new Vector2(-362, 216),
                        new Vector2(0.46f, 0.45f), showNextButton: true, blockBackgroundClicks: false,
                        onNext: () => ShowCoachStep(5),
                        onPrev: () => ShowCoachStep(3));
                    break;

                case 5: // Move & Attack on Board
                    _spotlightView.Show(
                        "6 / 6 — MOVE, ATTACK & HOW TO WIN",
                        "• Click your unit: <b>BLUE</b> = Move (1 AP) | <b>RED</b> = Attack (1 AP).\n" +
                        "• <b>Lantaka (Cannon):</b> Spend 1 AP to Setup, uses 2 powder, refills next to Camp/Baryo.\n" +
                        "• <b>Win by:</b> Destroying enemy Kampamento, defeating their Heneral, or holding 18 Baryos!",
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
