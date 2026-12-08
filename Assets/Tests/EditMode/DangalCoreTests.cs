using NUnit.Framework;
using UnityEngine;
using Dangal.Core;
using Dangal.Grid;
using Dangal.Units;
using Dangal.Combat;
using Dangal.Gameplay;

namespace Dangal.Tests
{
    public class DangalCoreTests
    {
        [Test]
        public void HexCoord_GridGenerationCounts_MatchGDD()
        {
            Assert.AreEqual(37, HexCoord.GenerateHexGrid((int)MapMode.Skirmish37).Count);
            Assert.AreEqual(61, HexCoord.GenerateHexGrid((int)MapMode.Campaign61).Count);
            Assert.AreEqual(91, HexCoord.GenerateHexGrid((int)MapMode.FullCampaign91).Count);
        }

        [Test]
        public void HexCoord_DistanceAndRoundTrip_AreAccurate()
        {
            var a = new HexCoord(-2, 1);
            var b = new HexCoord(1, -1);
            Assert.AreEqual(3, a.DistanceTo(b));
            Assert.AreEqual(6, a.GetNeighbors().Count);

            Vector3 world = a.ToWorldPosition(1.05f);
            HexCoord rounded = HexCoord.FromWorldPosition(world, 1.05f);
            Assert.AreEqual(a, rounded);
        }

        [Test]
        public void GridManager_Skirmish37_Has6BaryosAnd5Ilogs()
        {
            var go = new GameObject("TestGrid");
            var grid = go.AddComponent<GridManager>();
            grid.GenerateMap(MapMode.Skirmish37, 12345);

            int baryos = 0, ilogs = 0;
            foreach (var t in grid.Tiles.Values)
            {
                if (t.Terrain == TerrainType.Baryo) baryos++;
                if (t.Terrain == TerrainType.Ilog) ilogs++;
            }

            Assert.AreEqual(37, grid.Tiles.Count);
            Assert.AreEqual(6, baryos);
            Assert.AreEqual(5, ilogs);

            Object.DestroyImmediate(go);
        }

        [Test]
        public void Attrition_ReducesMaxHpAndRoutsAt2Tokens()
        {
            DangalDataRegistry.EnsureInitialized();
            var def = DangalDataRegistry.GetUnit(UnitType.Sandatahan);
            var unit = new UnitInstance(1, def, Faction.Player1, new HexCoord(0, 0));

            Assert.IsFalse(unit.AddAttritionToken(1));
            Assert.AreEqual(3, unit.EffectiveMaxHp);
            Assert.AreEqual(3, unit.CurrentHp);

            Assert.IsTrue(unit.AddAttritionToken(1));
            Assert.AreEqual(2, unit.EffectiveMaxHp);
        }

        [Test]
        public void CombatResolver_DeterministicModifiers_WorkAsSpecified()
        {
            DangalDataRegistry.EnsureInitialized();
            var gridGo = new GameObject("Grid");
            var grid = gridGo.AddComponent<GridManager>();
            grid.GenerateMap(MapMode.Skirmish37, 42);

            var shooterDef = DangalDataRegistry.GetUnit(UnitType.Tiradores);
            var guardDef = DangalDataRegistry.GetUnit(UnitType.GuwardiyaSibil);

            var shooter = new UnitInstance(1, shooterDef, Faction.Player1, new HexCoord(0, 0));
            var guard = new UnitInstance(2, guardDef, Faction.Player2, new HexCoord(1, 0));

            // Base 2 DMG vs Guwardiya Sibil (-1 incoming, min 1)
            int dmg = CombatResolver.CalculateDamage(shooter, guard, grid, WeatherType.Maaliwalas, false);
            Assert.GreaterOrEqual(dmg, 1);

            // Makapal na Hamog caps max range to 1
            Assert.AreEqual(1, CombatResolver.GetEffectiveAttackRange(shooter, WeatherType.MakapalNaHamog));

            Object.DestroyImmediate(gridGo);
        }
    }
}
