using NUnit.Framework;
using UnityEngine;
using Dangal.Core;
using Dangal.Gameplay;
using Dangal.Simulation;
using Dangal.Units;

namespace Dangal.Tests.EditMode
{
    public class DangalPixelOverhaulTests
    {
        [Test]
        public void DynamicTroopCap_GrowsFrom4To8()
        {
            Assert.AreEqual(4, GameConstants.GetTroopCapForRound(1));
            Assert.AreEqual(4, GameConstants.GetTroopCapForRound(2));
            Assert.AreEqual(5, GameConstants.GetTroopCapForRound(3));
            Assert.AreEqual(5, GameConstants.GetTroopCapForRound(4));
            Assert.AreEqual(6, GameConstants.GetTroopCapForRound(5));
            Assert.AreEqual(7, GameConstants.GetTroopCapForRound(7));
            Assert.AreEqual(8, GameConstants.GetTroopCapForRound(9));
            Assert.AreEqual(8, GameConstants.GetTroopCapForRound(10));
        }

        [Test]
        public void LantakaPowderAndLimberEnum_AreConfigured()
        {
            Assert.AreEqual(2, GameConstants.LantakaMaxPowder);
            Assert.IsTrue(System.Enum.IsDefined(typeof(ActionType), ActionType.LantakaLimber));
            Assert.IsTrue(System.Enum.IsDefined(typeof(ActionType), ActionType.LantakaSetup));
        }

        [Test]
        public void StoryScenario_AngHulingPulong_Has7BeatsRoleSpeakersAndTide()
        {
            var scenario = StoryScenarioAsset.CreateDefaultRuntime();
            Assert.AreEqual("Ang Huling Pulong", scenario.ScenarioTitle);
            Assert.AreEqual(8, scenario.TideStartRound);
            Assert.AreEqual("Defeat — but not for nothing", scenario.EpilogueOutcomeTitle);
            Assert.AreEqual(7, scenario.Cutscenes.Count);

            foreach (var beat in scenario.Cutscenes)
            {
                Assert.IsNotEmpty(beat.Lines, $"Beat {beat.BeatId} has no dialogue lines.");
                foreach (var line in beat.Lines)
                {
                    Assert.IsFalse(string.IsNullOrEmpty(line.SpeakerRole));
                    Assert.IsFalse(line.SpeakerRole.Contains("Bonifacio"));
                    Assert.IsFalse(line.SpeakerRole.Contains("Luna"));
                    Assert.IsFalse(line.SpeakerRole.Contains("Rizal"));
                }
            }
        }

        [Test]
        public void TeamUnitSprites_ExistInResources()
        {
            var red = DangalDataRegistry.GetTeamUnitSprite(UnitType.Tiradores, Faction.Player1);
            var blue = DangalDataRegistry.GetTeamUnitSprite(UnitType.Tiradores, Faction.Player2);
            Assert.IsNotNull(red, "Red Tiradores sprite missing from Resources/Art/Units/Red/");
            Assert.IsNotNull(blue, "Blue Tiradores sprite missing from Resources/Art/Units/Blue/");
        }
    }
}
