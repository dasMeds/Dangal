using UnityEngine;

namespace Dangal.Core
{
    [CreateAssetMenu(fileName = "GameBalanceConfig", menuName = "Dangal/Config/Game Balance Config")]
    public class GameBalanceConfig : ScriptableObject
    {
        [Header("Match Rules (DANGAL V1.1 Baseline)")]
        public int MaxRounds = 12;
        public int StartingCP = 4;
        public int BaseCPPerRound = 0;
        public int CPPerBaryo = 1;
        public int StartingHandSize = 4;
        public int DefaultHandLimit = 4;
        public int IlustradoHandLimit = 6;
        public int HandLimit2v2 = 4;

        [Header("Action Points")]
        public int APPerRound1v1 = 4;
        public int APPerTeammate2v2 = 3;
        public int MaxAPPerUnitPerRound = 2;

        [Header("HQ & Command Unit")]
        public int KampamentoHP1v1 = 10;
        public int KampamentoHP2v2 = 15;
        public int CommandUnitHP = 6;
        public int CommandUnitMove = 2;
        public int CommandUnitRange = 1;
        public int CommandUnitDamage = 2;

        [Header("Attrition")]
        public int RoutAttritionThreshold = 2;

        [Header("Optional Playtest / Balance Settings")]
        [Tooltip("Optional Skirmish balance setting: cap Baryo CP income to MaxBaryoCpPerRound. Default is false (uncapped GDD baseline).")]
        public bool CapBaryoIncome = false;
        public int MaxBaryoCpPerRound = 3;

        [Tooltip("Optional Line of Sight restriction. Default is false per GDD V1.0.")]
        public bool EnableLineOfSight = false;

        [Header("2v2 Configuration")]
        public TeamResolutionOrder TeamResolutionOrder = TeamResolutionOrder.HighestTeamInitFirst;
        public float TeamConsultationSeconds2v2 = 30f;

        [Header("Map Terrain Counts (Skirmish 37-hex)")]
        public int SkirmishBaryoCount = 6;
        public int SkirmishIlogCount = 5;
    }

    /// <summary>
    /// Runtime session configuration passed from MainMenu/CommanderSelection to Battlefield.
    /// </summary>
    public static class GameSessionConfig
    {
        public static GameMode Mode = GameMode.SinglePlayerAI;
        public static MapMode Map = MapMode.Skirmish37;
        public static AIDifficulty Difficulty = AIDifficulty.Normal;
        public static CommanderType Player1Commander = CommanderType.AngSupremo;
        public static CommanderType Player2Commander = CommanderType.AngHeneral;
        public static CommanderType Player1AllyCommander = CommanderType.AngIlustrado;
        public static CommanderType Player2AllyCommander = CommanderType.AngTagapamayapa;
        public static bool CapBaryoIncome = false;
        public static bool MirroredMap = false;
        public static bool ShowTutorialGuide = false;
        public static bool StoryTutorialMode = false;
        public static bool ReduceMotion = false;
        public static int AmbientQualityLevel = 2; // 0=Off, 1=Low (640x360), 2=High (480x270)
        public static bool LoadSavedMatch = false;
        public static int MapSeed = 0;
    }
}
