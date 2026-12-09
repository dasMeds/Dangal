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
        public bool HasPortrait = true;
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
        public string EpilogueOutcomeTitle = "Defeat — but not for nothing";

        public List<StoryCutsceneBeat> Cutscenes = new List<StoryCutsceneBeat>();
        public List<StoryHintBeat> Hints = new List<StoryHintBeat>();

        /// <summary>
        /// Builds the canonical continuous "Ang Huling Pulong" scenario in memory if no asset is assigned.
        /// Uses role-only speakers (no real person names).
        /// </summary>
        public static StoryScenarioAsset CreateDefaultRuntime()
        {
            var asset = CreateInstance<StoryScenarioAsset>();
            asset.ScenarioTitle = "Ang Huling Pulong";
            asset.TideStartRound = 8;
            asset.TideStepPerRound = 25;
            asset.EpilogueOutcomeTitle = "Defeat — but not for nothing";

            asset.Cutscenes = new List<StoryCutsceneBeat>
            {
                // 1. Opening — Ang Huling Pulong (Match Start / Manual Deployment)
                new StoryCutsceneBeat
                {
                    BeatId = "beat_1_opening",
                    Title = "I. ANG HULING PULONG",
                    TriggerOnMatchStart = true,
                    TriggerRound = 1,
                    Lines = new List<StoryDialogueLine>
                    {
                        new StoryDialogueLine { SpeakerRole = "Lola", Text = "Before the first shot, listen. This valley is all we have left between the hills and the sea.", HasPortrait = false },
                        new StoryDialogueLine { SpeakerRole = "The Recruit", Text = "Our scouts counted banners at the pier. How many?", HasPortrait = false },
                        new StoryDialogueLine { SpeakerRole = "The Supremo", Text = "Enough to test our resolve. Deploy around the Kampamento — every hex you claim feeds the line.", PortraitCommander = CommanderType.AngSupremo },
                        new StoryDialogueLine { SpeakerRole = "The Old Tactician", Text = "Remember: recruit your opening force first, then finish deployment to begin Round 1.", PortraitCommander = CommanderType.AngTagapamayapa }
                    }
                },
                // 2. First Contact (Round 2)
                new StoryCutsceneBeat
                {
                    BeatId = "beat_2_contact",
                    Title = "II. FIRST LIGHT AT THE RIVER",
                    TriggerRound = 2,
                    Lines = new List<StoryDialogueLine>
                    {
                        new StoryDialogueLine { SpeakerRole = "The Scout", Text = "Enemy columns are probing the eastern baryos. Their scouts move fast through the brush.", HasPortrait = false },
                        new StoryDialogueLine { SpeakerRole = "The Parish Priest", Text = "The townsfolk have barred the chapel doors. Hold the pueblos and their supplies will keep the line fed.", HasPortrait = false },
                        new StoryDialogueLine { SpeakerRole = "The Gunner", Text = "The Lantaka is limbered. Give the order to set up on high ground and we will answer them.", HasPortrait = false }
                    }
                },
                // 3. Diskarte & Momentum (Round 4)
                new StoryCutsceneBeat
                {
                    BeatId = "beat_3_diskarte",
                    Title = "III. DISKARTE AT POLBURA",
                    TriggerRound = 4,
                    Lines = new List<StoryDialogueLine>
                    {
                        new StoryDialogueLine { SpeakerRole = "The Ilustrado", Text = "Initiative decides who strikes first. A well-timed Diskarte card turns an ambush into a rout.", PortraitCommander = CommanderType.AngIlustrado },
                        new StoryDialogueLine { SpeakerRole = "The Engineer", Text = "Bridges over the Ilog and trenches on the Burol will buy us hours when the storm rolls in.", HasPortrait = false }
                    }
                },
                // 4. Dusk Gathering (Round 6)
                new StoryCutsceneBeat
                {
                    BeatId = "beat_4_dusk",
                    Title = "IV. DUSK OVER THE PUERTO",
                    TriggerRound = 6,
                    Lines = new List<StoryDialogueLine>
                    {
                        new StoryDialogueLine { SpeakerRole = "The Crown's Captain", Text = "They cling to the river crossings like stubborn roots. Bring up the reserve companies.", HasPortrait = false },
                        new StoryDialogueLine { SpeakerRole = "The Supremo", Text = "Our troop cap grows as the valley rallies. Do not waste powder on empty ridges.", PortraitCommander = CommanderType.AngSupremo }
                    }
                },
                // 5. Round 8 — The Typhoon & Rising Tide
                new StoryCutsceneBeat
                {
                    BeatId = "beat_5_tide_begins",
                    Title = "V. THE RISING TIDE",
                    TriggerRound = 8,
                    Lines = new List<StoryDialogueLine>
                    {
                        new StoryDialogueLine { SpeakerRole = "The Scout", Text = "Sails on the horizon! Ironclads anchoring outside the puerto — and the Bagyo is breaking!", HasPortrait = false },
                        new StoryDialogueLine { SpeakerRole = "The Newcomer Colonel", Text = "Fresh regiments are disembarking at the pier. Shell the riverbanks and push them into the hills.", HasPortrait = false },
                        new StoryDialogueLine { SpeakerRole = "The Old Tactician", Text = "The Tide Gauge is rising. Every round from here brings naval fire and fresh landings. Hold as long as honor demands!", PortraitCommander = CommanderType.AngTagapamayapa }
                    }
                },
                // 6. Escalation (Round 10)
                new StoryCutsceneBeat
                {
                    BeatId = "beat_6_escalation",
                    Title = "VI. NO RETREAT FROM THE VALLEY",
                    TriggerRound = 10,
                    Lines = new List<StoryDialogueLine>
                    {
                        new StoryDialogueLine { SpeakerRole = "The Recruit", Text = "The bells are ringing in the poblacion! Shells are falling near the river!", HasPortrait = false },
                        new StoryDialogueLine { SpeakerRole = "Lola", Text = "Even if the tide takes the shore, every hour we hold lets the families reach the Sierra.", HasPortrait = false },
                        new StoryDialogueLine { SpeakerRole = "The Supremo", Text = "Stand fast. Spend your last powder with pride.", PortraitCommander = CommanderType.AngSupremo }
                    }
                },
                // 7. Epilogue (Tide 100%)
                new StoryCutsceneBeat
                {
                    BeatId = "beat_7_epilogue",
                    Title = "VII. DEFEAT — BUT NOT FOR NOTHING",
                    TriggerOnTideFull = true,
                    TriggerRound = 12,
                    Lines = new List<StoryDialogueLine>
                    {
                        new StoryDialogueLine { SpeakerRole = "The Newcomer Colonel", Text = "The valley is ours — yet the hills are empty. They slipped past the cordon before dawn.", HasPortrait = false },
                        new StoryDialogueLine { SpeakerRole = "Lola", Text = "Remember this meeting, child. We lost the shore, yes — defeat, but not for nothing.", HasPortrait = false },
                        new StoryDialogueLine { SpeakerRole = "The Supremo", Text = "The spark lives on in the mountains. Ang laban ay nagpapatuloy.", PortraitCommander = CommanderType.AngSupremo }
                    }
                }
            };

            asset.Hints = new List<StoryHintBeat>
            {
                new StoryHintBeat { HintId = "h1", Round = 1, BannerText = "GUIDE: Recruit starting troops adjacent to your Kampamento, then click FINISH DEPLOYMENT." },
                new StoryHintBeat { HintId = "h2", Round = 2, BannerText = "GUIDE: Capture neutral Baryos (+1 CP/round). Watch Weather & Terrain cover in the left inspector." },
                new StoryHintBeat { HintId = "h3", Round = 4, BannerText = "GUIDE: Pick a Diskarte card (higher Initiative moves first) and plan up to 4 AP before LOCK IN." },
                new StoryHintBeat { HintId = "h4", Round = 8, BannerText = "TIDE RISING: Naval bombardment & port landings intensify each round! Hold the valley!" }
            };

            return asset;
        }
    }
}
