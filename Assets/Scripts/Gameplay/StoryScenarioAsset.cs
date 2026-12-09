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
                        new StoryDialogueLine { SpeakerRole = "The Elder", Text = "Before the church bells ring at dawn, our townsfolk signed their names in the secret ledger. Word has already reached the garrison.", HasPortrait = false },
                        new StoryDialogueLine { SpeakerRole = "The Recruit", Text = "A column of colonial regulars is marching up the river road with field rifles. Can our bolo fighters and farmers stop them?", HasPortrait = false },
                        new StoryDialogueLine { SpeakerRole = "The Supremo", Text = "We do not fight on their terms. We know every bamboo thicket, hill ridge, and baryo crossing in this valley.", HasPortrait = false },
                        new StoryDialogueLine { SpeakerRole = "The Old Tactician", Text = "Keep our Kampamento standing, claim the surrounding baryos for supplies, and outthink them with Diskarte. Let us walk through the battle table step by step.", HasPortrait = false }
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
                        new StoryDialogueLine { SpeakerRole = "The Scout", Text = "Garrison patrols are advancing toward the stone bridge! Their officers expect an open-field charge.", HasPortrait = false },
                        new StoryDialogueLine { SpeakerRole = "The Parish Priest", Text = "The families in the poblacion have opened their granaries. Every baryo under our flag sends food and powder to the line.", HasPortrait = false },
                        new StoryDialogueLine { SpeakerRole = "The Gunner", Text = "Our bronze Lantaka is in place beside the Kampamento. Keep powder stocked and we will break their formation.", HasPortrait = false }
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
                        new StoryDialogueLine { SpeakerRole = "The Engineer", Text = "Trenches along the plains and traps in the tall grass will bleed their advance before a single volley is fired.", HasPortrait = false },
                        new StoryDialogueLine { SpeakerRole = "The Supremo", Text = "Remember: a well-timed Diskarte card decides who strikes first. Strike smart, not blindly.", HasPortrait = false }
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
                        new StoryDialogueLine { SpeakerRole = "The Colonial Captain", Text = "These insurgents refuse to break in the hills! Bring up the reserve detachment before nightfall!", HasPortrait = false },
                        new StoryDialogueLine { SpeakerRole = "The Old Tactician", Text = "As more townsfolk rally, our troop capacity grows. Rotate tired fighters back to our baryos to recover.", HasPortrait = false }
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
                        new StoryDialogueLine { SpeakerRole = "The Scout", Text = "Dark clouds are rolling off the bay! Their supply wagons are bogging down in the mud.", HasPortrait = false },
                        new StoryDialogueLine { SpeakerRole = "The Garrison Colonel", Text = "Sound the bugles — take the Kampamento before the storm cuts our lines!", HasPortrait = false },
                        new StoryDialogueLine { SpeakerRole = "The Supremo", Text = "Now is the moment! Press the counterattack while their columns are stretched thin!", HasPortrait = false }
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
                        new StoryDialogueLine { SpeakerRole = "The Recruit", Text = "The church bells are ringing across the hills! Neighboring towns are marching to join us!", HasPortrait = false },
                        new StoryDialogueLine { SpeakerRole = "The Elder", Text = "Hold your nerve, Commander. One decisive strike will free the valley.", HasPortrait = false }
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
                        new StoryDialogueLine { SpeakerRole = "The Scout", Text = "The garrison's banner has fallen! Their surviving detachment is retreating down the harbor road!", HasPortrait = false },
                        new StoryDialogueLine { SpeakerRole = "The Elder", Text = "From this valley, word will spread to every province: a united town cannot be broken.", HasPortrait = false },
                        new StoryDialogueLine { SpeakerRole = "The Supremo", Text = "Well fought, Commander. Today, the valley stands free!", HasPortrait = false }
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
