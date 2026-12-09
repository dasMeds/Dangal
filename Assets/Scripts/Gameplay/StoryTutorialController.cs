using System.Collections.Generic;
using UnityEngine;
using Dangal.Core;
using Dangal.Grid;
using Dangal.UI;

namespace Dangal.Gameplay
{
    /// <summary>
    /// Orchestrates the continuous Story Tutorial ("Ang Huling Pulong"):
    /// contextual hints, 7 scripted cutscenes, Round 8+ Tide Gauge escalation,
    /// naval bombardment & port landings, save/resume, and "Defeat — but not for nothing" epilogue.
    /// </summary>
    public class StoryTutorialController : MonoBehaviour
    {
        private const string PrefsRoundKey = "Dangal_Story_LastRound";
        private const string PrefsTideKey = "Dangal_Story_Tide";

        private MatchController _match;
        private StoryScenarioAsset _scenario;
        private CutsceneModalView _cutsceneView;
        private readonly HashSet<string> _seenBeats = new HashSet<string>();

        public int TidePercent { get; private set; }
        public bool IsTideActive => _match != null && _match.CurrentRound >= (_scenario != null ? _scenario.TideStartRound : 8);
        public string ActiveHint { get; private set; } = "";
        public StoryScenarioAsset Scenario => _scenario;

        public void Initialize(MatchController match, StoryScenarioAsset scenarioOverride = null)
        {
            _match = match;
            _scenario = scenarioOverride != null ? scenarioOverride : StoryScenarioAsset.CreateDefaultRuntime();
            _seenBeats.Clear();

            // Resume mid-story tide if continuing
            if (PlayerPrefs.HasKey(PrefsTideKey))
                TidePercent = Mathf.Clamp(PlayerPrefs.GetInt(PrefsTideKey, 0), 0, 100);
            else
                TidePercent = 0;

            EnsureCutsceneView();
            TriggerMatchingCutscenes(0, isMatchStart: true);
            TriggerMatchingHint(1);
        }

        private void EnsureCutsceneView()
        {
            if (_cutsceneView != null) return;
            var canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null) return;
            var go = new GameObject("CutsceneModalView");
            go.transform.SetParent(canvas.transform, false);
            _cutsceneView = go.AddComponent<CutsceneModalView>();
            _cutsceneView.Initialize(canvas.transform);
        }

        public void OnRoundStarted(int round)
        {
            if (_match == null || _scenario == null) return;
            PlayerPrefs.SetInt(PrefsRoundKey, round);

            TriggerMatchingHint(round);

            if (round >= _scenario.TideStartRound)
            {
                TidePercent = Mathf.Clamp(TidePercent + _scenario.TideStepPerRound, 0, 100);
                PlayerPrefs.SetInt(PrefsTideKey, TidePercent);
                _match.Log($"[TIDE GAUGE: {TidePercent}%] Enemy ironclads tighten the blockade!");
                ApplyTideEscalation(round);
            }

            PlayerPrefs.Save();

            if (TidePercent >= 100)
            {
                TriggerEpilogueBeat();
                return;
            }

            TriggerMatchingCutscenes(round, isMatchStart: false);
        }

        private void ApplyTideEscalation(int round)
        {
            // Naval bombardment on 1-2 frontline tiles + port reinforcement for P2
            var p1Units = new List<Units.UnitInstance>();
            foreach (var u in _match.Units.GetUnitsForFaction(Faction.Player1))
                if (u.IsAlive && !u.IsStructure) p1Units.Add(u);

            if (p1Units.Count > 0)
            {
                var target = p1Units[round % p1Units.Count];
                target.CurrentHp = Mathf.Max(0, target.CurrentHp - 1);
                target.View?.RefreshVisuals();
                _match.Log($"[NAVAL BOMBARDMENT] Coastal battery grazes {target.Definition.DisplayName} at {target.Coord} for 1 DMG!");
                if (target.View != null)
                    _match.Vfx?.PlayLantakaBlast(target.View.transform.position + Vector3.up * 2.5f, target.View.transform.position);
            }

            // Spawn a P2 reinforcement near P2 Kampamento if under 8
            var openHex = FindOpenNear(_match.Grid.Player2KampamentoCoord);
            if (openHex.HasValue && _match.GetAliveTroopCount(Faction.Player2) < 8)
            {
                var def = DangalDataRegistry.GetUnit(round % 2 == 0 ? UnitType.Tiradores : UnitType.GuwardiyaSibil);
                if (def != null)
                {
                    _match.Units.SpawnUnit(def, Faction.Player2, openHex.Value, _match.Grid, def.TokenSprite, DangalDataRegistry.CircleTokenSprite);
                    _match.Log($"[PORT LANDING] Enemy {def.DisplayName} disembarks at {openHex.Value}!");
                }
            }
        }

        private HexCoord? FindOpenNear(HexCoord center)
        {
            foreach (var tile in _match.Grid.GetNeighbors(center))
            {
                if (tile != null && tile.Terrain != TerrainType.Ilog && _match.Units.GetUnitAt(tile.Coord) == null)
                    return tile.Coord;
            }
            return null;
        }

        private void TriggerMatchingHint(int round)
        {
            if (_scenario == null) return;
            foreach (var h in _scenario.Hints)
            {
                if (h.Round == round)
                {
                    ActiveHint = h.BannerText;
                    _match.Log(h.BannerText);
                }
            }
        }

        private void TriggerMatchingCutscenes(int round, bool isMatchStart)
        {
            if (_scenario == null) return;
            EnsureCutsceneView();
            foreach (var beat in _scenario.Cutscenes)
            {
                if (_seenBeats.Contains(beat.BeatId)) continue;
                if (beat.TriggerOnTideFull) continue;
                if ((isMatchStart && beat.TriggerOnMatchStart) || (!isMatchStart && !beat.TriggerOnMatchStart && beat.TriggerRound == round))
                {
                    _seenBeats.Add(beat.BeatId);
                    if (_cutsceneView != null)
                        _cutsceneView.PlayBeat(beat, null);
                    break;
                }
            }
        }

        private void TriggerEpilogueBeat()
        {
            EnsureCutsceneView();
            StoryCutsceneBeat epilogue = null;
            foreach (var b in _scenario.Cutscenes)
                if (b.TriggerOnTideFull) { epilogue = b; break; }

            ClearSavedStoryProgress();

            if (epilogue != null && _cutsceneView != null)
            {
                _cutsceneView.PlayBeat(epilogue, () =>
                {
                    _match.Log(_scenario.EpilogueOutcomeTitle);
                    _match.TriggerStoryEnd(Faction.Player2, VictoryType.TerritorialControl);
                });
            }
            else
            {
                _match.TriggerStoryEnd(Faction.Player2, VictoryType.TerritorialControl);
            }
        }

        public static void ClearSavedStoryProgress()
        {
            PlayerPrefs.DeleteKey(PrefsRoundKey);
            PlayerPrefs.DeleteKey(PrefsTideKey);
        }
    }
}
