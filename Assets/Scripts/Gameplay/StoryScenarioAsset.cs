using System;
using System.Collections.Generic;
using UnityEngine;
using Dangal.Core;

namespace Dangal.Gameplay
{
    [Serializable]
    public class StoryDialogueLine
    {
        public string SpeakerRole;
        [TextArea(2, 4)]
        public string Text;
        public CommanderType PortraitCommander = CommanderType.AngSupremo;
        public bool HasPortrait = false;
    }

    [Serializable]
    public class StoryCutsceneBeat
    {
        public string BeatId;
        public string Title;
        public int TriggerRound;
        public bool TriggerOnMatchStart;
        public bool TriggerOnTideFull;
        public List<StoryDialogueLine> Lines = new List<StoryDialogueLine>();
    }

    [Serializable]
    public class StoryHintBeat
    {
        public string HintId;
        public int Round;
        public string BannerText;
    }

    [CreateAssetMenu(fileName = "AngHulingPulongScenario", menuName = "Dangal/Story Scenario Asset")]
    public class StoryScenarioAsset : ScriptableObject
    {
        public string ScenarioTitle = "Ang Huling Pulong";
        public int TideStartRound = 8;
        public int TideStepPerRound = 25;
        public string EpilogueOutcomeTitle = "Victory — The Valley Holds!";

        public List<StoryCutsceneBeat> Cutscenes = new List<StoryCutsceneBeat>();
        public List<StoryHintBeat> Hints = new List<StoryHintBeat>();

        /// <summary>
        /// Builds the historical 1896-1899 Philippine Revolution Tutorial Story ("Ang Huling Pulong").
        /// Role-only speakers (no real person names) and text-only cutscenes (no portrait images).
        /// </summary>
        public static StoryScenarioAsset CreateDefaultRuntime()
        {
            var asset = CreateInstance<StoryScenarioAsset>();
            asset.ScenarioTitle = "Ang Huling Pulong";
            asset.TideStartRound = 8;
            asset.TideStepPerRound = 25;
            asset.EpilogueOutcomeTitle = "Victory — The Valley Holds!";

            // Strict 3-character cast: The Supremo (Commander), The Recruit (Vanguard), The Garrison Colonel (Antagonist)
            asset.Cutscenes = new List<StoryCutsceneBeat>
            {
                // 1. Opening — Secret Council at Dawn (1896)
                new StoryCutsceneBeat
                {
                    BeatId = "beat_1_opening",
                    Title = "I. THE LAST COUNCIL BEFORE DAWN",
                    TriggerOnMatchStart = true,
                    TriggerRound = 1,
                    Lines = new List<StoryDialogueLine>
                    {
                        new StoryDialogueLine { SpeakerRole = "The Recruit", Text = "A column of colonial regulars is marching up the river road with repeating rifles. Can bolos and farmers really hold the valley?", HasPortrait = false },
                        new StoryDialogueLine { SpeakerRole = "The Supremo", Text = "Not on an open parade ground. Every bamboo thicket, ridge, and baryo crossing here belongs to us.", HasPortrait = false },
                        new StoryDialogueLine { SpeakerRole = "The Supremo", Text = "Protect our Kampamento, claim nearby baryos for Command Points, and outthink them with Diskarte. Let us deploy.", HasPortrait = false }
                    }
                },
                // 2. First Contact at the River Crossings
                new StoryCutsceneBeat
                {
                    BeatId = "beat_2_contact",
                    Title = "II. SKIRMISH AT THE CROSSING",
                    TriggerRound = 2,
                    Lines = new List<StoryDialogueLine>
                    {
                        new StoryDialogueLine { SpeakerRole = "The Recruit", Text = "Garrison patrols are probing the river crossings! Their vanguard is marching straight into the open.", HasPortrait = false },
                        new StoryDialogueLine { SpeakerRole = "The Supremo", Text = "Let our bronze Lantaka speak from Range 2–3. Pin them in the shallows and seize every unguarded baryo!", HasPortrait = false }
                    }
                },
                // 3. Diskarte & Guerrilla Craft
                new StoryCutsceneBeat
                {
                    BeatId = "beat_3_diskarte",
                    Title = "III. DISKARTE IN THE THICKET",
                    TriggerRound = 4,
                    Lines = new List<StoryDialogueLine>
                    {
                        new StoryDialogueLine { SpeakerRole = "The Garrison Colonel", Text = "Advance in line! Flush those rebels out of the tall grass and take their supply towns!", HasPortrait = false },
                        new StoryDialogueLine { SpeakerRole = "The Supremo", Text = "Remember: higher Initiative Diskarte cards resolve first. Stack two cards or burn one for extra AP when the moment demands it.", HasPortrait = false }
                    }
                },
                // 4. Dusk Over the Poblacion
                new StoryCutsceneBeat
                {
                    BeatId = "beat_4_dusk",
                    Title = "IV. HOLDING THE POBLACION",
                    TriggerRound = 6,
                    Lines = new List<StoryDialogueLine>
                    {
                        new StoryDialogueLine { SpeakerRole = "The Garrison Colonel", Text = "They refuse to break in the hills! Bring up the reserve detachment before nightfall!", HasPortrait = false },
                        new StoryDialogueLine { SpeakerRole = "The Recruit", Text = "More townsfolk are rallying to our banner! Our troop cap is growing—should we pull wounded units back?", HasPortrait = false },
                        new StoryDialogueLine { SpeakerRole = "The Supremo", Text = "Yes. Rotate battered squads onto friendly baryos to recover while fresh reinforcements press the flank.", HasPortrait = false }
                    }
                },
                // 5. Monsoon & Harbor Reinforcements
                new StoryCutsceneBeat
                {
                    BeatId = "beat_5_tide_begins",
                    Title = "V. THE MONSOON BREAKS",
                    TriggerRound = 8,
                    Lines = new List<StoryDialogueLine>
                    {
                        new StoryDialogueLine { SpeakerRole = "The Recruit", Text = "Storm clouds are rolling off the bay! Their rifles and wagons are bogging down in the rain!", HasPortrait = false },
                        new StoryDialogueLine { SpeakerRole = "The Garrison Colonel", Text = "Sound the bugles — take their Kampamento before the tempest cuts our lines!", HasPortrait = false },
                        new StoryDialogueLine { SpeakerRole = "The Supremo", Text = "Now! Strike their stretched columns while the valley itself fights beside us!", HasPortrait = false }
                    }
                },
                // 6. Final Push
                new StoryCutsceneBeat
                {
                    BeatId = "beat_6_escalation",
                    Title = "VI. ONE FINAL PUSH",
                    TriggerRound = 10,
                    Lines = new List<StoryDialogueLine>
                    {
                        new StoryDialogueLine { SpeakerRole = "The Recruit", Text = "Church bells are ringing across the ridge! Neighboring towns are marching down to join our line!", HasPortrait = false },
                        new StoryDialogueLine { SpeakerRole = "The Supremo", Text = "Steady your hand. Break their Kampamento, fell their Heneral, or hold 10 of 12 baryos — victory is within reach.", HasPortrait = false }
                    }
                },
                // 7. Victory Epilogue
                new StoryCutsceneBeat
                {
                    BeatId = "beat_7_epilogue",
                    Title = "VII. VICTORY — THE VALLEY HOLDS!",
                    TriggerOnTideFull = true,
                    TriggerRound = 12,
                    Lines = new List<StoryDialogueLine>
                    {
                        new StoryDialogueLine { SpeakerRole = "The Recruit", Text = "The garrison's standard has fallen! Their surviving column is retreating down the harbor road!", HasPortrait = false },
                        new StoryDialogueLine { SpeakerRole = "The Supremo", Text = "Well fought. From this valley, word will carry to every province: a united town cannot be broken.", HasPortrait = false }
                    }
                }
            };

            asset.Hints = new List<StoryHintBeat>
            {
                new StoryHintBeat { HintId = "h1", Round = 1, BannerText = "GUIDE: Recruit starting troops next to your Kampamento, then click FINISH DEPLOYMENT." },
                new StoryHintBeat { HintId = "h2", Round = 2, BannerText = "GUIDE: Capture neutral Baryos (+1 CP/round). Watch Weather & Terrain cover in the left panel." },
                new StoryHintBeat { HintId = "h3", Round = 4, BannerText = "GUIDE: Click a Diskarte card to read it, click USE THIS CARD, and plan up to 4 AP before LOCK IN." },
                new StoryHintBeat { HintId = "h4", Round = 8, BannerText = "FINAL PUSH: Momentum is turning in your favor — push to victory!" }
            };

            return asset;
        }
    }
}
