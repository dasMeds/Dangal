using System;
using Dangal.Core;

namespace Dangal.Simulation
{
    public struct DamageBreakdown
    {
        public int BaseDamage;
        public int AttackerBonus;
        public int WeatherPenalty;
        public int CoverReduction;
        public int IroncladReduction;
        public int AttritionPenalty;
        public int FinalDamage;

        public string FormatFormula()
        {
            int bonusNet = AttackerBonus - WeatherPenalty;
            return $"Base {BaseDamage} {(bonusNet >= 0 ? "+" : "")}{bonusNet} - Cover {CoverReduction} - Ironclad {IroncladReduction} - Attr {AttritionPenalty} = {FinalDamage}";
        }
    }

    /// <summary>
    /// Deterministic V1.1 flat damage calculator (zero RNG).
    /// FinalDamage = max(1, BaseDmg + AttackerBonuses - WeatherPenalty - TerrainCover(Ranged/Artillery) - Ironclad - AttackerAttritionTokens).
    /// </summary>
    public static class DamageCalculator
    {
        public static DamageBreakdown CalculateVsUnit(BoardState state, UnitState attacker, UnitState defender, bool isLantakaSplash = false)
        {
            var atkRule = attacker.Rule;
            var defRule = defender.Rule;
            var atkHex = state.GetHex(attacker.Coord);
            var defHex = state.GetHex(defender.Coord);
            var atkPlayer = state.Players[attacker.Owner];

            int baseDmg = isLantakaSplash ? GameConstants.LantakaSplashDamage : atkRule.BaseDamage;
            int bonus = 0;

            if (!isLantakaSplash)
            {
                // Tiradores: Disciplined Volley (+1 if not moved this round)
                if (attacker.Type == UnitType.Tiradores && attacker.HexesMovedThisRound == 0)
                    bonus += 1;

                // Mga Tulisan: Opportunist (+1 vs wounded)
                if (attacker.Type == UnitType.MgaTulisan && defender.Hp < defender.MaxHp)
                    bonus += 1;

                // Sandatahan: +1 from Kasukalan
                if (attacker.Type == UnitType.Sandatahan && atkHex.BaseTerrain == TerrainType.Kasukalan)
                    bonus += 1;

                // Kabalyero: +1 if moved 2+ hexes this round
                if (attacker.Type == UnitType.Kabalyero && attacker.HexesMovedThisRound >= 2)
                    bonus += 1;

                // Sigaw ng Pugad Lawin: +1 Melee damage
                if (atkPlayer.SigawNgPugadLawinActive && atkRule.HasKeyword(UnitKeyword.Melee))
                    bonus += 1;

                // Ang Tagapamayapa: +1 damage vs enemies in Ilog
                if (atkPlayer.Commander == CommanderType.AngTagapamayapa && defHex.BaseTerrain == TerrainType.Ilog)
                    bonus += 1;

                // Mga Tulisan takes +1 damage from Artillery
                if (atkRule.HasKeyword(UnitKeyword.Artillery) && defender.Type == UnitType.MgaTulisan)
                    bonus += 1;

                // Flanking: +1 damage if 2+ friendly units are adjacent to the target
                int adjAllies = 0;
                foreach (var u in state.Units)
                {
                    if (u.IsAlive && u.Type != UnitType.Kampamento && u.Owner == attacker.Owner && u.Coord.DistanceTo(defender.Coord) == 1)
                        adjAllies++;
                }
                if (adjAllies >= 2)
                    bonus += 1;
            }

            int weatherPenalty = 0;
            if (state.ActiveWeather == WeatherType.Bagyo && atkRule.HasKeyword(UnitKeyword.Gunpowder))
                weatherPenalty += 1;
            if (state.ActiveWeather == WeatherType.Habagat &&
                (atkRule.HasKeyword(UnitKeyword.Ranged) || atkRule.HasKeyword(UnitKeyword.Artillery)))
                weatherPenalty += 1;

            // Cover applies only to Ranged and Artillery attacks, never stacks
            int coverReduction = 0;
            bool isRangedOrArtillery = atkRule.HasKeyword(UnitKeyword.Ranged) || atkRule.HasKeyword(UnitKeyword.Artillery);
            bool ignoredBySharpshooter = attacker.Type == UnitType.Mangangaso &&
                (atkHex.BaseTerrain == TerrainType.Burol || atkHex.BaseTerrain == TerrainType.Baryo);
            bool ignoredByKabalyeroCharge = attacker.Type == UnitType.Kabalyero && attacker.HexesMovedThisRound >= 2;
            if (isRangedOrArtillery && defHex.ProvidesCover())
            {
                if (!ignoredBySharpshooter && !ignoredByKabalyeroCharge)
                    coverReduction = GameConstants.CoverDamageReduction;
            }

            // Ironclad: Guwardiya Sibil takes -1 incoming damage (ignored by Mangangaso Sharpshooter)
            int ironcladReduction = (defender.Type == UnitType.GuwardiyaSibil && !ignoredBySharpshooter)
                ? GameConstants.IroncladDamageReduction
                : 0;

            int attrPenalty = isLantakaSplash ? 0 : attacker.AttritionTokens;

            int raw = baseDmg + bonus - weatherPenalty - coverReduction - ironcladReduction - attrPenalty;
            int finalDmg = Math.Max(GameConstants.MinDamage, raw);

            return new DamageBreakdown
            {
                BaseDamage = baseDmg,
                AttackerBonus = bonus,
                WeatherPenalty = weatherPenalty,
                CoverReduction = coverReduction,
                IroncladReduction = ironcladReduction,
                AttritionPenalty = attrPenalty,
                FinalDamage = finalDmg
            };
        }

        public static DamageBreakdown CalculateVsKampamento(BoardState state, UnitState attacker, Faction kampamentoOwner)
        {
            var atkRule = attacker.Rule;
            var atkHex = state.GetHex(attacker.Coord);
            var atkPlayer = state.Players[attacker.Owner];
            var kampCoord = kampamentoOwner == Faction.Player1
                ? MapGenerator.KampamentoACoord
                : MapGenerator.KampamentoBCoord;
            var kampHex = state.GetHex(kampCoord);

            int baseDmg = atkRule.BaseDamage;
            int bonus = 0;

            if (attacker.Type == UnitType.Tiradores && atkHex.BaseTerrain == TerrainType.Burol)
                bonus += 1;
            if (attacker.Type == UnitType.Sandatahan && atkHex.BaseTerrain == TerrainType.Kasukalan)
                bonus += 1;
            if (attacker.Type == UnitType.Kabalyero && attacker.HexesMovedThisRound >= 2)
                bonus += 1;
            if (atkPlayer.SigawNgPugadLawinActive && atkRule.HasKeyword(UnitKeyword.Melee))
                bonus += 1;

            int weatherPenalty = 0;
            if (state.ActiveWeather == WeatherType.Bagyo && atkRule.HasKeyword(UnitKeyword.Gunpowder))
                weatherPenalty += 1;
            if (state.ActiveWeather == WeatherType.Habagat &&
                (atkRule.HasKeyword(UnitKeyword.Ranged) || atkRule.HasKeyword(UnitKeyword.Artillery)))
                weatherPenalty += 1;

            int coverReduction = 0;
            bool isRangedOrArtillery = atkRule.HasKeyword(UnitKeyword.Ranged) || atkRule.HasKeyword(UnitKeyword.Artillery);
            if (isRangedOrArtillery && kampHex.ProvidesCover())
            {
                bool ignoredBySharpshooter = attacker.Type == UnitType.Mangangaso &&
                    (atkHex.BaseTerrain == TerrainType.Burol || atkHex.BaseTerrain == TerrainType.Baryo);
                if (!ignoredBySharpshooter)
                    coverReduction = GameConstants.CoverDamageReduction;
            }

            int raw = baseDmg + bonus - weatherPenalty - coverReduction - attacker.AttritionTokens;
            int finalDmg = Math.Max(GameConstants.MinDamage, raw);

            return new DamageBreakdown
            {
                BaseDamage = baseDmg,
                AttackerBonus = bonus,
                WeatherPenalty = weatherPenalty,
                CoverReduction = coverReduction,
                IroncladReduction = 0,
                AttritionPenalty = attacker.AttritionTokens,
                FinalDamage = finalDmg
            };
        }
    }
}
