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
            Assert.AreEqual(6, GameConstants.GetTroopCapForRound(1));
            Assert.AreEqual(6, GameConstants.GetTroopCapForRound(2));
            Assert.AreEqual(7, GameConstants.GetTroopCapForRound(3));
            Assert.AreEqual(7, GameConstants.GetTroopCapForRound(4));
            Assert.AreEqual(8, GameConstants.GetTroopCapForRound(5));
            Assert.AreEqual(8, GameConstants.GetTroopCapForRound(7));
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
            Assert.AreEqual("Victory — The Valley Holds!", scenario.EpilogueOutcomeTitle);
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

        [Test]
        public void DiskarteDeck_Has24UniqueCards_AndInvertedInitiative()
        {
            Assert.AreEqual(24, RulesDatabase.AllDiskarte.Count);
            Assert.AreEqual(12, RulesDatabase.GetDiskarte(DiskarteType.BawiNgDangal).Initiative);
            Assert.AreEqual(5, RulesDatabase.GetDiskarte(DiskarteType.Linlang).Initiative);
            Assert.AreEqual(1, RulesDatabase.GetDiskarte(DiskarteType.SabayangPutok).Initiative);
            Assert.AreEqual(4, RulesDatabase.GetDiskarte(DiskarteType.PagsalakaySaHatinggabi).Initiative);

            DangalDataRegistry.EnsureInitialized();
            var withArt = DangalDataRegistry.DiskarteCards.Find(c => c.Type == DiskarteType.PagEspiya);
            var placeholder = DangalDataRegistry.DiskarteCards.Find(c => c.Type == DiskarteType.BawiNgDangal);
            Assert.IsNotNull(withArt?.ArtworkSprite);
            Assert.IsNull(placeholder?.ArtworkSprite);
        }

        [Test]
        public void InfantryMoveBuff_And_FlankingDamageBonus_Work()
        {
            Assert.AreEqual(2, RulesDatabase.GetUnit(UnitType.Sandatahan).Move);
            Assert.AreEqual(2, RulesDatabase.GetUnit(UnitType.Tiradores).Move);
            Assert.AreEqual(3, RulesDatabase.GetUnit(UnitType.Kabalyero).Move);
            Assert.AreEqual(1, RulesDatabase.GetUnit(UnitType.Lantaka).Move);

            var state = MatchSimulator.CreateNewMatch(101, true, CommanderType.AngSupremo, CommanderType.AngHeneral);
            var a1 = MatchSimulator.SpawnUnit(state, Faction.Player1, UnitType.Sandatahan, new HexOffsetCoord(5, 5), false);
            var def = MatchSimulator.SpawnUnit(state, Faction.Player2, UnitType.GuwardiyaSibil, new HexOffsetCoord(5, 6), false);
            var solo = DamageCalculator.CalculateVsUnit(state, a1, def);

            // Place a second friendly unit adjacent to defender to trigger +1 Flanking DMG
            MatchSimulator.SpawnUnit(state, Faction.Player1, UnitType.MgaTulisan, new HexOffsetCoord(4, 6), false);
            var flanked = DamageCalculator.CalculateVsUnit(state, a1, def);
            Assert.AreEqual(solo.FinalDamage + 1, flanked.FinalDamage);
        }
    }
}
