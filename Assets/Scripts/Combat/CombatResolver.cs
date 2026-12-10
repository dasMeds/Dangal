using System.Collections.Generic;
using UnityEngine;
using Dangal.Core;
using Dangal.Grid;
using Dangal.Units;

namespace Dangal.Combat
{
    public struct AttackResult
    {
        public bool Executed;
        public bool Negated;
        public int PrimaryDamage;
        public List<(UnitInstance unit, int damage)> SplashHits;
        public bool PrimaryKilled;
        public string Summary;
    }

    /// <summary>
    /// Deterministic Flat Damage combat engine implementing all GDD V1.0 unit, terrain, weather, and card modifiers.
    /// </summary>
    public static class CombatResolver
    {
        public static int GetEffectiveAttackRange(UnitInstance attacker, WeatherType weather)
        {
            if (attacker == null) return 0;
            int range = attacker.Definition.Range;

            if (weather == WeatherType.Habagat && attacker.Definition.IsRangedOrArtillery)
                range = Mathf.Max(1, range - 1);

            if (weather == WeatherType.MakapalNaHamog)
                range = Mathf.Min(1, range);

            return range;
        }

        public static bool CanTarget(
            UnitInstance attacker,
            UnitInstance target,
            GridManager grid,
            WeatherType weather)
        {
            if (attacker == null || target == null || !attacker.IsAlive || !target.IsAlive)
                return false;
            if (attacker.Owner == target.Owner)
                return false;
            if (attacker.Definition.Type == UnitType.Lantaka && !attacker.IsLantakaSetUp)
                return false;

            int dist = attacker.Coord.DistanceTo(target.Coord);
            int minRange = Mathf.Max(1, attacker.Definition.MinRange);
            int maxRange = GetEffectiveAttackRange(attacker, weather);
            if (dist < minRange || dist > maxRange)
                return false;

            var targetTile = grid.GetTile(target.Coord);
            if (targetTile != null)
            {
                // Makabebe Scouts stealth in Kasukalan (or Kapatagan during Makapal na Hamog) until attacking
                if (target.Definition.Type == UnitType.MakabebeScouts && !target.HasAttackedThisRoundForStealth)
                {
                    if (targetTile.Terrain == TerrainType.Kasukalan)
                        return false;
                    if (weather == WeatherType.MakapalNaHamog && targetTile.Terrain == TerrainType.Kapatagan)
                        return false;
                }
            }

            // Pagsalakay sa Hatinggabi: melee units cannot be targeted by ranged attacks from >1 hex away
            if (target.NightRaidBuffActive && target.Definition.IsMelee && dist > 1 && attacker.Definition.IsRangedOrArtillery)
                return false;

            return true;
        }

        public static List<UnitInstance> GetValidTargets(
            UnitInstance attacker,
            GridManager grid,
            UnitManager unitManager,
            WeatherType weather)
        {
            var list = new List<UnitInstance>();
            if (attacker == null || !attacker.IsAlive) return list;

            foreach (var candidate in unitManager.AllUnits)
            {
                if (CanTarget(attacker, candidate, grid, weather))
                    list.Add(candidate);
            }
            return list;
        }

        public static int CalculateDamage(
            UnitInstance attacker,
            UnitInstance defender,
            GridManager grid,
            WeatherType weather,
            bool sigawNgPugadLawinActive,
            bool isLantakaSplash = false,
            UnitManager unitManager = null,
            int cardBonusDmg = 0,
            int cardDefenseRed = 0)
        {
            if (attacker == null || defender == null) return 0;

            int dmg = isLantakaSplash ? 1 : attacker.Definition.BaseDamage;
            var attackerTile = grid.GetTile(attacker.Coord);
            var defenderTile = grid.GetTile(defender.Coord);

            // Offensive modifiers (primary hit)
            if (!isLantakaSplash)
            {
                if (attackerTile != null && attackerTile.Terrain == TerrainType.Burol && weather != WeatherType.MakapalNaHamog)
                {
                    if (attacker.Definition.Range >= 2 || attacker.Definition.Type == UnitType.Tiradores)
                        dmg += 1;
                }

                if (attacker.Definition.Type == UnitType.Sandatahan && attackerTile != null && attackerTile.Terrain == TerrainType.Kasukalan)
                    dmg += 1;

                if (attacker.Definition.Type == UnitType.Kabalyero && attacker.MovedHexesThisTurn >= 2)
                    dmg += 1;

                if (attacker.Definition.Type == UnitType.Tiradores && attacker.MovedHexesThisTurn == 0)
                    dmg += 1;

                if (attacker.Definition.Type == UnitType.MgaTulisan && defender.CurrentHp < defender.EffectiveMaxHp)
                    dmg += 1;

                if (attacker.Definition.Type == UnitType.MakabebeScouts && !attacker.HasAttackedThisRoundForStealth && attackerTile != null &&
                    (attackerTile.Terrain == TerrainType.Kasukalan || (weather == WeatherType.MakapalNaHamog && attackerTile.Terrain == TerrainType.Kapatagan)))
                    dmg += 1;

                if (sigawNgPugadLawinActive && attacker.Definition.IsMelee)
                    dmg += 1;

                if (weather == WeatherType.Bagyo && atkRuleIsGunpowder(attacker))
                    dmg -= 1;

                // Flanking: +1 damage when 2+ friendly units are adjacent to defender
                if (unitManager != null)
                {
                    int adjAllies = 0;
                    foreach (var nb in grid.GetNeighbors(defender.Coord))
                    {
                        var occ = nb != null ? unitManager.GetUnitAt(nb.Coord) : null;
                        if (occ != null && occ.IsAlive && !occ.IsStructure && occ.Owner == attacker.Owner)
                            adjAllies++;
                    }
                    if (adjAllies >= 2)
                        dmg += 1;
                }

                dmg += cardBonusDmg;
            }

            // Mga Tulisan takes +1 extra damage from Lantaka artillery
            if (attacker.Definition.Type == UnitType.Lantaka && defender.Definition.Type == UnitType.MgaTulisan)
                dmg += 1;

            // Cover & Damage Reduction check (Mangangaso ignores cover/Ironclad from Burol or Baryo; Kabalyero Charge ignores Cover/Trench)
            bool ignoresCover = attacker.Definition.Type == UnitType.Mangangaso &&
                                attackerTile != null &&
                                (attackerTile.Terrain == TerrainType.Burol || attackerTile.Terrain == TerrainType.Baryo);
            bool ignoresTerrainCover = ignoresCover || (attacker.Definition.Type == UnitType.Kabalyero && attacker.MovedHexesThisTurn >= 2);

            if (defenderTile != null)
            {
                bool isRangedAttack = attacker.Definition.IsRangedOrArtillery || attacker.Coord.DistanceTo(defender.Coord) >= 2;

                if (!ignoresTerrainCover)
                {
                    if (defenderTile.Terrain == TerrainType.Kasukalan && isRangedAttack && !attacker.Definition.IsArtillery)
                        dmg -= 1;

                    if (defenderTile.Terrain == TerrainType.Baryo && isRangedAttack)
                        dmg -= 1;

                    if (defenderTile.HasTrench)
                        dmg -= 1;
                }

                if (!ignoresCover && defender.Definition.Type == UnitType.GuwardiyaSibil)
                    dmg -= 1;
            }

            // River vulnerability (+1 incoming damage in Ilog unless shielded by a bridge)
            if (defenderTile != null && defenderTile.Terrain == TerrainType.Ilog && !defenderTile.HasBridge)
                dmg += 1;

            dmg -= cardDefenseRed;
            return Mathf.Max(1, dmg);
        }

        private static bool atkRuleIsGunpowder(UnitInstance attacker) => attacker.Definition.IsGunpowder;

        public static AttackResult ResolveAttack(
            UnitInstance attacker,
            UnitInstance target,
            GridManager grid,
            UnitManager unitManager,
            WeatherType weather,
            bool sigawNgPugadLawinActive,
            int cardBonusDmg = 0,
            int cardDefenseRed = 0)
        {
            var result = new AttackResult
            {
                SplashHits = new List<(UnitInstance, int)>()
            };

            if (!CanTarget(attacker, target, grid, weather))
            {
                result.Executed = false;
                result.Summary = "Invalid target.";
                return result;
            }

            attacker.HasAttackedThisRound = true;
            attacker.AttacksThisRound++;
            attacker.HasAttackedThisRoundForStealth = true;

            if (attacker.NextAttackNegated)
            {
                attacker.NextAttackNegated = false;
                result.Executed = true;
                result.Negated = true;
                result.Summary = $"{attacker.Definition.DisplayName}'s attack was negated by Basang Polbura!";
                return result;
            }

            int primaryDmg = CalculateDamage(attacker, target, grid, weather, sigawNgPugadLawinActive, false, unitManager, cardBonusDmg, cardDefenseRed);
            target.CurrentHp = Mathf.Max(0, target.CurrentHp - primaryDmg);
            result.PrimaryDamage = primaryDmg;
            result.PrimaryKilled = !target.IsAlive;
            result.Executed = true;

            if (attacker.Definition.Type == UnitType.MakabebeScouts && target.IsAlive && !target.IsStructure)
                target.MovePenaltyNextRound = Mathf.Max(target.MovePenaltyNextRound, 1);

            if (target.View != null)
            {
                target.View.PlayDamagePopup(primaryDmg);
                target.View.RefreshVisuals();
            }

            // Lantaka AoE splash to adjacent hexes (1 base dmg + modifiers)
            if (attacker.Definition.Type == UnitType.Lantaka)
            {
                foreach (var nCoord in target.Coord.GetNeighbors())
                {
                    var splashUnit = unitManager.GetUnitAt(nCoord);
                    if (splashUnit != null && splashUnit.IsAlive && splashUnit.Owner != attacker.Owner)
                    {
                        int splashDmg = CalculateDamage(attacker, splashUnit, grid, weather, sigawNgPugadLawinActive, true);
                        splashUnit.CurrentHp = Mathf.Max(0, splashUnit.CurrentHp - splashDmg);
                        result.SplashHits.Add((splashUnit, splashDmg));
                        if (splashUnit.View != null)
                        {
                            splashUnit.View.PlayDamagePopup(splashDmg);
                            splashUnit.View.RefreshVisuals();
                        }
                    }
                }
            }

            result.Summary = $"{attacker.Definition.DisplayName} dealt {primaryDmg} DMG to {target.Definition.DisplayName}.";
            return result;
        }
    }
}
