using System;
using System.Collections.Generic;
using NUnit.Framework;
using Dangal.Core;
using Dangal.Simulation;

namespace Dangal.Tests.EditMode
{
    public class DangalV11Tests
    {
        [Test]
        public void Test1_MapGenerator_ExactDistributionAndConstraints()
        {
            foreach (bool mirrored in new[] { false, true })
            {
                for (int seed = 101; seed <= 105; seed++)
                {
                    var map = MapGenerator.Generate(seed, mirrored);
                    Assert.AreEqual(GameConstants.TotalHexes, map.Hexes.Length);
                    Assert.IsTrue(MapGenerator.ValidateMap(map), $"ValidateMap failed for seed {seed}, mirrored={mirrored}");

                    if (mirrored)
                    {
                        for (int i = 0; i < map.Hexes.Length; i++)
                        {
                            var h = map.Hexes[i];
                            var m = map.Get(h.Coord.Mirrored180());
                            Assert.AreEqual(h.BaseTerrain, m.BaseTerrain, $"Mirror mismatch at {h.Coord}");
                        }
                    }
                }
            }
        }

        [Test]
        public void Test2_Round1Income_And_RestHealing()
        {
            var state = MatchSimulator.CreateNewMatch(42, false, CommanderType.AngSupremo, CommanderType.AngHeneral);
            // Set a Baryo to Player1 and re-run Phase 1 on Round 1 to verify Round 1 Baryo income (+1 CP)
            HexOffsetCoord? baryoCoord = null;
            foreach (var h in state.Hexes)
            {
                if (h.BaseTerrain == TerrainType.Baryo)
                {
                    baryoCoord = h.Coord;
                    h.BaryoOwner = Faction.Player1;
                    break;
                }
            }
            Assert.IsTrue(baryoCoord.HasValue);

            int cpBefore = state.Players[Faction.Player1].Cp;
            MatchSimulator.BeginPhase1IncomeAndWeather(state);
            Assert.AreEqual(cpBefore + 1, state.Players[Faction.Player1].Cp, "Round 1 must grant +1 CP per controlled Baryo.");

            // Place damaged unit on controlled Baryo with 0 AP assigned -> heals +1 HP in Phase 4
            var u = MatchSimulator.SpawnUnit(state, Faction.Player1, UnitType.Sandatahan, baryoCoord.Value, false);
            u.Hp = 2;
            u.AssignedAp = 0;
            MatchSimulator.ExecutePhase4EndOfRound(state);
            Assert.AreEqual(3, u.Hp, "Unit resting on controlled Baryo with 0 AP must heal +1 HP.");
        }

        [Test]
        public void Test3_Lantaka_Setup_Range2To3_And_EnemiesOnlyAoE()
        {
            var state = MatchSimulator.CreateNewMatch(77, false, CommanderType.AngHeneral, CommanderType.AngSupremo);
            state.ActiveWeather = WeatherType.Maaliwalas;
            state.Units.Clear();

            var lantakaPos = new HexOffsetCoord(4, 4);
            var targetPos = new HexOffsetCoord(6, 4); // distance 2
            var adjEnemyPos = new HexOffsetCoord(7, 4); // adjacent to target, dist 3 from Lantaka
            var adjAllyPos = new HexOffsetCoord(6, 3); // adjacent to target, friendly to Lantaka

            // Force Kapatagan so no cover interferes
            state.GetHex(lantakaPos).BaseTerrain = TerrainType.Kapatagan;
            state.GetHex(targetPos).BaseTerrain = TerrainType.Kapatagan;
            state.GetHex(adjEnemyPos).BaseTerrain = TerrainType.Kapatagan;
            state.GetHex(adjAllyPos).BaseTerrain = TerrainType.Kapatagan;

            var lantaka = MatchSimulator.SpawnUnit(state, Faction.Player1, UnitType.Lantaka, lantakaPos, false);
            lantaka.AssignedAp = 2;
            lantaka.RemainingAp = 2;

            var primaryEnemy = MatchSimulator.SpawnUnit(state, Faction.Player2, UnitType.GuwardiyaSibil, targetPos, false);
            var splashEnemy = MatchSimulator.SpawnUnit(state, Faction.Player2, UnitType.Sandatahan, adjEnemyPos, false);
            var adjAlly = MatchSimulator.SpawnUnit(state, Faction.Player1, UnitType.Sandatahan, adjAllyPos, false);

            // Cannot attack before Setup
            Assert.IsFalse(MatchSimulator.CanAttackTarget(state, lantaka, targetPos));

            // Setup 1 AP
            Assert.IsTrue(MatchSimulator.ExecuteStep4Special(state, lantaka.Id, lantakaPos, SpecialActionKind.LantakaSetup));
            Assert.IsTrue(lantaka.IsSetup);

            // Cannot target range 1
            var range1EnemyPos = new HexOffsetCoord(5, 4);
            state.GetHex(range1EnemyPos).BaseTerrain = TerrainType.Kapatagan;
            MatchSimulator.SpawnUnit(state, Faction.Player2, UnitType.MgaTulisan, range1EnemyPos, false);
            Assert.IsFalse(MatchSimulator.CanAttackTarget(state, lantaka, range1EnemyPos));

            // Attack primaryEnemy (Guwardiya Sibil: 3 base - 1 Ironclad = 2 dmg), splashEnemy takes 1 dmg, adjAlly takes 0 dmg
            Assert.IsTrue(MatchSimulator.ExecuteStep4Attack(state, lantaka.Id, targetPos));
            Assert.AreEqual(primaryEnemy.MaxHp - 2, primaryEnemy.Hp);
            Assert.AreEqual(splashEnemy.MaxHp - 1, splashEnemy.Hp);
            Assert.AreEqual(adjAlly.MaxHp, adjAlly.Hp, "Lantaka AoE must NOT hit friendly units.");
        }

        [Test]
        public void Test4_PagEspiya_SwapsCardAndUsesPrintedInitiative()
        {
            var state = MatchSimulator.CreateNewMatch(55, false, CommanderType.AngIlustrado, CommanderType.AngSupremo, Faction.Player2);
            var p1 = state.Players[Faction.Player1];
            var p2 = state.Players[Faction.Player2];

            p1.Hand.Clear();
            p1.Hand.Add(DiskarteType.PagEspiya);
            p1.Hand.Add(DiskarteType.Bayanihan); // Init 6

            p2.Hand.Clear();
            p2.Hand.Add(DiskarteType.PagsalakaySaHatinggabi); // Init 10

            Assert.IsTrue(MatchSimulator.LockInCommand(state, Faction.Player1, DiskarteType.PagEspiya, false));
            Assert.IsTrue(MatchSimulator.LockInCommand(state, Faction.Player2, DiskarteType.PagsalakaySaHatinggabi, false));
            Assert.AreEqual(12, p1.EffectiveInitiative);

            // Swap Pag-espiya -> Bayanihan (Init 6)
            Assert.IsTrue(MatchSimulator.ExecuteStep0PagEspiya(state, Faction.Player1, DiskarteType.Bayanihan));
            Assert.AreEqual(DiskarteType.Bayanihan, p1.LockedDiskarte);
            Assert.AreEqual(6, p1.EffectiveInitiative);

            var order = MatchSimulator.GetInitiativeOrder(state);
            Assert.AreEqual(Faction.Player2, order[0], "After swapping to Init 6, Player2 (Init 10) must act first.");
        }

        [Test]
        public void Test5_NextRoundFlags_SurvivePhase4AndExpireAfterNextRound()
        {
            var state = MatchSimulator.CreateNewMatch(88, false, CommanderType.AngSupremo, CommanderType.AngHeneral);
            state.Units.Clear();

            var u1 = MatchSimulator.SpawnUnit(state, Faction.Player1, UnitType.Sandatahan, new HexOffsetCoord(4, 4), false);
            var u2 = MatchSimulator.SpawnUnit(state, Faction.Player1, UnitType.Tiradores, new HexOffsetCoord(5, 4), false);
            u1.CannotMoveNextRound = true;
            u2.CannotAssignApNextRound = true;

            // End Round 1 -> flags must promote to ThisRound for Round 2
            MatchSimulator.ExecutePhase4EndOfRound(state);
            Assert.AreEqual(2, state.Round);
            Assert.IsTrue(u1.CannotMoveThisRound, "Balatik CannotMoveNextRound must survive Phase 4 and be active in Round 2.");
            Assert.IsFalse(u1.CannotMoveNextRound);
            Assert.IsTrue(u2.CannotAssignApThisRound, "Kumakalam CannotAssignApNextRound must survive Phase 4 and be active in Round 2.");
            Assert.IsFalse(u2.CannotAssignApNextRound);

            Assert.AreEqual(0, MatchSimulator.GetReachableMoveHexes(state, u1.Id).Count);
            Assert.IsFalse(MatchSimulator.AssignAp(state, Faction.Player1, u2.Id, 1));

            // End Round 2 -> flags must expire for Round 3
            MatchSimulator.ExecutePhase4EndOfRound(state);
            Assert.AreEqual(3, state.Round);
            Assert.IsFalse(u1.CannotMoveThisRound);
            Assert.IsFalse(u2.CannotAssignApThisRound);
        }

        [Test]
        public void Test6_FlatDamage_And_NonStackingCover_And_Sharpshooter()
        {
            var state = MatchSimulator.CreateNewMatch(99, false, CommanderType.AngSupremo, CommanderType.AngHeneral);
            state.ActiveWeather = WeatherType.Maaliwalas;
            state.Units.Clear();

            var atkPos = new HexOffsetCoord(4, 4);
            var defPos = new HexOffsetCoord(6, 4);
            state.GetHex(atkPos).BaseTerrain = TerrainType.Burol;
            state.GetHex(defPos).BaseTerrain = TerrainType.Kasukalan;
            state.GetHex(defPos).HasTrench = true; // Kasukalan + Trench must NOT stack (-1 max)

            var tiradores = MatchSimulator.SpawnUnit(state, Faction.Player1, UnitType.Tiradores, atkPos, false);
            var defender = MatchSimulator.SpawnUnit(state, Faction.Player2, UnitType.GuwardiyaSibil, defPos, false);

            // Tiradores from Burol: 2 base + 1 Burol - 1 Cover (non-stacking) - 1 Ironclad = 1
            var bd = DamageCalculator.CalculateVsUnit(state, tiradores, defender);
            Assert.AreEqual(1, bd.CoverReduction, "Cover must never stack beyond -1.");
            Assert.AreEqual(1, bd.IroncladReduction);
            Assert.AreEqual(1, bd.FinalDamage);

            // Mangangaso from Burol: Sharpshooter ignores Cover! 3 base - 0 Cover - 1 Ironclad = 2
            var mangangaso = MatchSimulator.SpawnUnit(state, Faction.Player1, UnitType.Mangangaso, new HexOffsetCoord(3, 4), false);
            state.GetHex(mangangaso.Coord).BaseTerrain = TerrainType.Burol;
            var bdSharp = DamageCalculator.CalculateVsUnit(state, mangangaso, defender);
            Assert.AreEqual(0, bdSharp.CoverReduction, "Mangangaso from Burol must ignore Cover.");
            Assert.AreEqual(2, bdSharp.FinalDamage);
        }

        [Test]
        public void Test7_Attrition_And_Supply_And_Broken()
        {
            var state = MatchSimulator.CreateNewMatch(33, false, CommanderType.AngSupremo, CommanderType.AngHeneral);
            state.Units.Clear();

            var suppliedUnit = MatchSimulator.SpawnUnit(state, Faction.Player1, UnitType.Sandatahan, new HexOffsetCoord(6, 2), false); // dist 1 from Kampamento (6,1)
            Assert.IsTrue(MatchSimulator.IsUnitSupplied(state, suppliedUnit));

            var farUnit = MatchSimulator.SpawnUnit(state, Faction.Player1, UnitType.Sandatahan, new HexOffsetCoord(6, 6), false); // dist 5 from Kampamento, no Baryos
            foreach (var h in state.Hexes)
                if (h.BaseTerrain == TerrainType.Baryo) h.BaryoOwner = Faction.Neutral;
            Assert.IsFalse(MatchSimulator.IsUnitSupplied(state, farUnit));

            // Attrition reduces damage dealt without reducing MaxHp; 2+ triggers Broken
            farUnit.AttritionTokens = 2;
            Assert.AreEqual(4, farUnit.MaxHp);
            var enemy = MatchSimulator.SpawnUnit(state, Faction.Player2, UnitType.Sandatahan, new HexOffsetCoord(6, 7), false);
            var bd = DamageCalculator.CalculateVsUnit(state, farUnit, enemy);
            Assert.AreEqual(1, bd.FinalDamage, "2 base - 2 attrition clamped to min 1.");

            MatchSimulator.ExecutePhase4EndOfRound(state);
            Assert.IsTrue(farUnit.IsBroken, "2+ Attrition must trigger Broken in Phase 4.");
            Assert.IsFalse(MatchSimulator.AssignAp(state, Faction.Player1, farUnit.Id, 1), "Broken unit cannot be assigned AP.");

            // End of Broken round clears Broken and Attrition
            MatchSimulator.ExecutePhase4EndOfRound(state);
            Assert.IsFalse(farUnit.IsBroken);
            Assert.AreEqual(0, farUnit.AttritionTokens);
        }

        [Test]
        public void Test8_WeatherSchedule_ForecastPromotion()
        {
            var state = MatchSimulator.CreateNewMatch(123, false, CommanderType.AngSupremo, CommanderType.AngHeneral);
            Assert.AreEqual(WeatherType.Maaliwalas, state.ActiveWeather, "Round 1 must be Maaliwalas.");

            MatchSimulator.ExecutePhase4EndOfRound(state); // -> Round 2
            Assert.AreEqual(2, state.Round);
            Assert.AreEqual(WeatherType.Maaliwalas, state.ActiveWeather, "Round 2 must remain Maaliwalas.");

            WeatherType expectedR3 = state.ForecastWeather;
            MatchSimulator.ExecutePhase4EndOfRound(state); // -> Round 3
            Assert.AreEqual(3, state.Round);
            Assert.AreEqual(expectedR3, state.ActiveWeather, "Round 3 must promote ForecastWeather.");

            MatchSimulator.ExecutePhase4EndOfRound(state); // -> Round 4
            Assert.AreEqual(4, state.Round);
            Assert.AreEqual(expectedR3, state.ActiveWeather, "Round 4 must keep Round 3 weather for 2 rounds.");
        }
    }
}
