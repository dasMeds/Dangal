using System;

namespace Dangal.Core
{
    public enum MapMode
    {
        Skirmish37 = 3,
        Campaign61 = 4,
        FullCampaign91 = 5
    }

    public enum GameMode
    {
        SinglePlayerAI,
        LocalHotseat1v1,
        Campaign2v2,
        Sandbox
    }

    public enum AIDifficulty
    {
        Easy,
        Normal,
        Hard
    }

    public enum TerrainType
    {
        Kapatagan,  // Plains
        Burol,      // Hills
        Kasukalan,  // Dense Jungle
        Ilog,       // River
        Baryo,      // Village
        Wasteland   // Scorched Earth (Alas ng Lupa)
    }

    public enum UnitClass
    {
        Light,
        Medium,
        Heavy,
        Command,
        Artillery
    }

    public enum UnitType
    {
        MakabebeScouts,
        MgaTulisan,
        Mangangaso,
        Lantaka,
        Tiradores,
        Sandatahan,
        Inhinyero,
        GuwardiyaSibil,
        Kabalyero,
        CommandUnit,
        Kampamento
    }

    public enum CommanderType
    {
        AngSupremo,
        AngHeneral,
        AngIlustrado,
        AngTagapamayapa
    }

    public enum WeatherType
    {
        Maaliwalas,     // Clear Skies
        Bagyo,          // Typhoon
        MatindingInit,  // Scorching Heat
        MakapalNaHamog, // Heavy Fog
        Habagat         // Southwest Monsoon
    }

    public enum DiskarteType
    {
        PagEspiya,
        Ambush,
        PagsalakaySaHatinggabi,
        PangUuto,
        BasangPolbura,
        AgawArmas,
        Bayanihan,
        TulongNgBaryo,
        Balatik,
        KumakalamNaSikmura,
        LasonSaBalon,
        AlasNgLupa,
        PilitNaMartsa,
        PalitPwesto,
        TawagNgHeneral,
        SabayangPutok,
        BugsoNgBala,
        SaksakBayoneta,
        Linlang,
        PutolSuplay,
        SigawNgPagkakaisa,
        KutaNgBayan,
        LihimNaDaan,
        BawiNgDangal
    }

    public enum DiskarteCategory
    {
        Tactic,
        Offense,
        Sabotage,
        Support,
        Trap,
        Attrition
    }

    public enum Faction
    {
        Neutral = 0,
        Player1 = 1,
        Player2 = 2
    }

    public enum MatchPhase
    {
        InitialDeployment,
        CommandAndWeather,
        LockInPlayer1,
        LockInPlayer2,
        RevealAndResolve,
        ResetAndAttrition,
        MatchEnded
    }

    public enum VictoryType
    {
        None,
        Supremacy,
        Decapitation,
        TerritorialControl
    }

    public enum ActionType
    {
        Move,
        Attack,
        LantakaSetup,
        LantakaLimber,
        InhinyeroBuildTrench,
        InhinyeroDestroyTrench,
        InhinyeroBuildBridge,
        InhinyeroClearTrap,
        InhinyeroFieldRepair,
        AngHeneralBuildTrench,
        ClearAttritionAtBaryo
    }

    public enum TeamResolutionOrder
    {
        HighestTeamInitFirst,
        TeamInitAverage
    }
}
