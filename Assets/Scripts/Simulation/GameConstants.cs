namespace Dangal.Simulation
{
    /// <summary>
    /// Single Source of Truth for all DANGAL V1.1 constants and tuning numbers.
    /// </summary>
    public static class GameConstants
    {
        public const int MaxPlayers = 2;
        public const int MaxRounds = 12;

        // Action Points
        public const int ApPerRound = 4;
        public const int MaxApPerUnit = 2; // Max 1 Move + 1 Attack/Special per round
        public const int MoveApCost = 1;
        public const int AttackApCost = 1;
        public const int SpecialApCost = 1;

        // Army & Economy
        public const int BaseTroopCap = 6;
        public const int MaxArmySize = 8; // Includes Heneral
        public const int LantakaMaxPowder = 2;

        public static int GetTroopCapForRound(int round)
        {
            int bonus = 0;
            if (round >= 3) bonus++;
            if (round >= 5) bonus++;
            if (round >= 7) bonus++;
            if (round >= 9) bonus++;
            return System.Math.Min(MaxArmySize, BaseTroopCap + bonus);
        }
        public const int KampamentoMaxHp = 10;
        public const int StartingCp = 8;
        public const int BaryoIncomePerRound = 1;
        public const int DefaultHandSize = 6;
        public const int IlustradoHandSize = 8;

        // Dangal Meter & Victory
        public const int DangalMeterMax = 5;
        public const int DominanceBaryoCount = 10;
        public const int SupplyMaxRange = 3;
        public const int BrokenAttritionThreshold = 2;

        // 14 x 13 Odd-R Staggered Hex Grid = 182 Hexes
        public const int GridCols = 14;
        public const int GridRows = 13;
        public const int TotalHexes = GridCols * GridRows; // 182

        // Exact v1.2.0 Terrain Distribution (sums to 182, 6 Baryos per side)
        public const int KapataganCount = 86;
        public const int BurolCount = 30;
        public const int IlogCount = 24;
        public const int KasukalanCount = 30;
        public const int BaryoCount = 12;
        public const int BaryoPerHalfCount = 6;

        // Kampamento Fixed Coordinates
        public const int KampamentoACol = 6;
        public const int KampamentoARow = 1;
        public const int KampamentoBCol = 7;
        public const int KampamentoBRow = 11;

        // Map Generation Constraints
        public const int MinBaryoDistanceFromKampamento = 3;
        public const int MinIlogSegmentLength = 2;
        public const int MaxIlogSegmentLength = 4;

        // Combat & Modifiers
        public const int MinDamage = 1;
        public const int CoverDamageReduction = 1;
        public const int IroncladDamageReduction = 1;
        public const int LantakaSplashDamage = 1;
        public const int RestHealAmount = 1;

        public static bool IsWeatherTransitionRound(int round)
        {
            return round >= 3 && round <= MaxRounds && round % 2 == 1;
        }
    }
}
