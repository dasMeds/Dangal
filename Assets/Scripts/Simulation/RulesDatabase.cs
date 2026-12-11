using System;
using System.Collections.Generic;
using Dangal.Core;

namespace Dangal.Simulation
{
    [Flags]
    public enum UnitKeyword
    {
        None = 0,
        Command = 1 << 0,
        Infantry = 1 << 1,
        Cavalry = 1 << 2,
        Melee = 1 << 3,
        Ranged = 1 << 4,
        Artillery = 1 << 5,
        Gunpowder = 1 << 6,
        Skirmisher = 1 << 7,
        Heavy = 1 << 8
    }

    public enum CardTiming
    {
        BeforeReveal,
        OnResolve,
        Reaction,
        Persistent
    }

    public sealed class UnitRule
    {
        public UnitType Type { get; }
        public string DisplayName { get; }
        public UnitClass UnitClass { get; }
        public int MaxHp { get; }
        public int Move { get; }
        public int MinRange { get; }
        public int MaxRange { get; }
        public int BaseDamage { get; }
        public int CostCp { get; }
        public UnitKeyword Keywords { get; }
        public string AbilitySummary { get; }

        public bool HasKeyword(UnitKeyword kw) => (Keywords & kw) == kw;

        public UnitRule(
            UnitType type,
            string displayName,
            UnitClass unitClass,
            int maxHp,
            int move,
            int minRange,
            int maxRange,
            int baseDamage,
            int costCp,
            UnitKeyword keywords,
            string abilitySummary)
        {
            Type = type;
            DisplayName = displayName;
            UnitClass = unitClass;
            MaxHp = maxHp;
            Move = move;
            MinRange = minRange;
            MaxRange = maxRange;
            BaseDamage = baseDamage;
            CostCp = costCp;
            Keywords = keywords;
            AbilitySummary = abilitySummary;
        }
    }

    public sealed class DiskarteRule
    {
        public DiskarteType Type { get; }
        public string Name { get; }
        public int Initiative { get; }
        public CardTiming Timing { get; }
        public bool IsNextRound { get; }
        public string Description { get; }

        public DiskarteRule(
            DiskarteType type,
            string name,
            int initiative,
            CardTiming timing,
            bool isNextRound,
            string description)
        {
            Type = type;
            Name = name;
            Initiative = initiative;
            Timing = timing;
            IsNextRound = isNextRound;
            Description = description;
        }
    }

    public sealed class CommanderRule
    {
        public CommanderType Type { get; }
        public string Name { get; }
        public string SignatureName { get; }
        public int SignatureInitiative { get; }
        public string PassiveDescription { get; }
        public string SignatureDescription { get; }

        public CommanderRule(
            CommanderType type,
            string name,
            string signatureName,
            int signatureInitiative,
            string passiveDescription,
            string signatureDescription)
        {
            Type = type;
            Name = name;
            SignatureName = signatureName;
            SignatureInitiative = signatureInitiative;
            PassiveDescription = passiveDescription;
            SignatureDescription = signatureDescription;
        }
    }

    public sealed class WeatherRule
    {
        public WeatherType Type { get; }
        public string Name { get; }
        public string Subtitle { get; }
        public string Summary { get; }

        public WeatherRule(WeatherType type, string name, string subtitle, string summary)
        {
            Type = type;
            Name = name;
            Subtitle = subtitle;
            Summary = summary;
        }
    }

    /// <summary>
    /// Pure C# Single Source of Truth for V1.1 unit stats, Diskarte cards, Commanders, and Weather rules.
    /// </summary>
    public static class RulesDatabase
    {
        private static readonly Dictionary<UnitType, UnitRule> _units = new Dictionary<UnitType, UnitRule>
        {
            {
                UnitType.CommandUnit,
                new UnitRule(
                    UnitType.CommandUnit, "Heneral", UnitClass.Command,
                    maxHp: 6, move: 2, minRange: 1, maxRange: 1, baseDamage: 1, costCp: 0,
                    UnitKeyword.Command | UnitKeyword.Infantry | UnitKeyword.Melee,
                    "Command: Adjacent allies cannot become Broken. Death triggers Decapitation defeat.")
            },
            {
                UnitType.MakabebeScouts,
                new UnitRule(
                    UnitType.MakabebeScouts, "Macabebe Scouts", UnitClass.Light,
                    maxHp: 3, move: 3, minRange: 2, maxRange: 2, baseDamage: 1, costCp: 3,
                    UnitKeyword.Infantry | UnitKeyword.Ranged | UnitKeyword.Gunpowder | UnitKeyword.Skirmisher,
                    "Ambush: +1 Dmg from Stealth. Pinning Fire: Target gets -1 Move next round (min 1). Stealth in Kasukalan; ignores Ilog/Kasukalan stops.")
            },
            {
                UnitType.MgaTulisan,
                new UnitRule(
                    UnitType.MgaTulisan, "Mga Tulisan", UnitClass.Light,
                    maxHp: 3, move: 3, minRange: 1, maxRange: 1, baseDamage: 1, costCp: 2,
                    UnitKeyword.Infantry | UnitKeyword.Melee,
                    "Opportunist: +1 Dmg vs wounded enemies. Raid: Steal 1 CP on kill. Vulnerable: +1 Dmg from Artillery.")
            },
            {
                UnitType.Mangangaso,
                new UnitRule(
                    UnitType.Mangangaso, "Mangangaso", UnitClass.Light,
                    maxHp: 3, move: 2, minRange: 3, maxRange: 3, baseDamage: 2, costCp: 3,
                    UnitKeyword.Infantry | UnitKeyword.Ranged | UnitKeyword.Gunpowder,
                    "Sharpshooter: Ignores Cover & Ironclad when firing from Burol or Baryo.")
            },
            {
                UnitType.Lantaka,
                new UnitRule(
                    UnitType.Lantaka, "Lantaka", UnitClass.Artillery,
                    maxHp: 3, move: 1, minRange: 2, maxRange: 3, baseDamage: 3, costCp: 4,
                    UnitKeyword.Artillery | UnitKeyword.Gunpowder,
                    "Artillery (Range 2-3): Cannot fire at adjacent hexes. Deals 3 DMG + 1 splash DMG to adjacent enemies (no friendly fire).")
            },
            {
                UnitType.Tiradores,
                new UnitRule(
                    UnitType.Tiradores, "Tiradores", UnitClass.Medium,
                    maxHp: 4, move: 2, minRange: 2, maxRange: 2, baseDamage: 2, costCp: 3,
                    UnitKeyword.Infantry | UnitKeyword.Ranged | UnitKeyword.Gunpowder,
                    "Disciplined Volley: +1 Dmg if it did not move this round.")
            },
            {
                UnitType.Sandatahan,
                new UnitRule(
                    UnitType.Sandatahan, "Sandatahan", UnitClass.Medium,
                    maxHp: 4, move: 2, minRange: 1, maxRange: 1, baseDamage: 2, costCp: 2,
                    UnitKeyword.Infantry | UnitKeyword.Melee,
                    "Jungle Fighter: Ignores Kasukalan stop and deals +1 damage when attacking from Kasukalan.")
            },
            {
                UnitType.Inhinyero,
                new UnitRule(
                    UnitType.Inhinyero, "Inhinyero", UnitClass.Medium,
                    maxHp: 4, move: 2, minRange: 1, maxRange: 1, baseDamage: 1, costCp: 2,
                    UnitKeyword.Infantry | UnitKeyword.Melee,
                    "Utility (1 AP Special): Build Trench/Bridge, Clear Trench/Bridge/Balatik, or Field Repair (+1 HP to adjacent ally).")
            },
            {
                UnitType.GuwardiyaSibil,
                new UnitRule(
                    UnitType.GuwardiyaSibil, "Guwardiya Sibil", UnitClass.Heavy,
                    maxHp: 5, move: 2, minRange: 1, maxRange: 1, baseDamage: 2, costCp: 4,
                    UnitKeyword.Infantry | UnitKeyword.Melee | UnitKeyword.Heavy,
                    "Ironclad: -1 incoming Dmg (min 1). Steadfast: Immune to Broken.")
            },
            {
                UnitType.Kabalyero,
                new UnitRule(
                    UnitType.Kabalyero, "Kabalyero", UnitClass.Heavy,
                    maxHp: 5, move: 3, minRange: 1, maxRange: 1, baseDamage: 2, costCp: 4,
                    UnitKeyword.Cavalry | UnitKeyword.Melee | UnitKeyword.Heavy,
                    "Charge: If moved 2+ hexes this round, +1 Dmg and ignores Cover/Trench. Cannot enter Kasukalan.")
            }
        };

        private static readonly Dictionary<DiskarteType, DiskarteRule> _diskarte = new Dictionary<DiskarteType, DiskarteRule>
        {
            // Fast Counters & Interrupts (Init 9-12)
            { DiskarteType.PagEspiya, new DiskarteRule(DiskarteType.PagEspiya, "Pag-espiya", 12, CardTiming.BeforeReveal, false, "Peek at the enemy's locked card before combat. You may swap this card with another card in your hand.") },
            { DiskarteType.BawiNgDangal, new DiskarteRule(DiskarteType.BawiNgDangal, "Bawi ng Dangal", 12, CardTiming.OnResolve, false, "Fast Counter: Heal 1 HP on your Heneral.") },
            { DiskarteType.BasangPolbura, new DiskarteRule(DiskarteType.BasangPolbura, "Basang Polbura", 10, CardTiming.OnResolve, false, "Wet Powder: Sabotage an enemy Ranged or Cannon unit, canceling its next attack this round.") },
            { DiskarteType.LihimNaDaan, new DiskarteRule(DiskarteType.LihimNaDaan, "Lihim na Daan", 10, CardTiming.OnResolve, false, "Secret Path: All your units ignore River and Forest movement stops next round.") },
            { DiskarteType.PalitPwesto, new DiskarteRule(DiskarteType.PalitPwesto, "Palit-Pwesto", 9, CardTiming.OnResolve, false, "Flank Swap: Swap your Heneral's position with an adjacent ally to escape or set up a flank.") },
            { DiskarteType.PangUuto, new DiskarteRule(DiskarteType.PangUuto, "Pang-uuto", 9, CardTiming.Reaction, false, "Lure (Higher Init): Pick 1 enemy unit and force it to shift 1 hex before it can attack.") },

            // Mid-Tempo Tactics (Init 5-8)
            { DiskarteType.AgawArmas, new DiskarteRule(DiskarteType.AgawArmas, "Agaw-Armas", 8, CardTiming.Reaction, false, "Whenever your Melee unit kills an enemy this round, steal 1 CP from the enemy.") },
            { DiskarteType.Ambush, new DiskarteRule(DiskarteType.Ambush, "Ambush", 7, CardTiming.Reaction, false, "Trap: If an enemy moves next to your unit inside Forest or Village, deal 2 damage right away.") },
            { DiskarteType.Bayanihan, new DiskarteRule(DiskarteType.Bayanihan, "Bayanihan", 6, CardTiming.OnResolve, false, "Heal 1 HP and remove 1 Attrition from up to 2 allies (or let 1 Heavy unit cross River without stopping).") },
            { DiskarteType.Linlang, new DiskarteRule(DiskarteType.Linlang, "Linlang", 5, CardTiming.OnResolve, false, "Feint: Enemy loses 1 AP next round (3 AP instead of 4).") },
            { DiskarteType.AlasNgLupa, new DiskarteRule(DiskarteType.AlasNgLupa, "Alas ng Lupa", 5, CardTiming.Reaction, false, "Scorched Earth: When your unit leaves a Village or Forest, flip it to Wasteland, gain +1 CP (max +2), and deal 1 DMG to 1 adjacent enemy.") },

            // Big Slow Board-Swinging Plays (Init 1-4)
            { DiskarteType.PagsalakaySaHatinggabi, new DiskarteRule(DiskarteType.PagsalakaySaHatinggabi, "Pagsalakay sa Hatinggabi", 4, CardTiming.OnResolve, false, "Night Raid: Your Melee units attack first and cannot be hit from >1 hex away this round.") },
            { DiskarteType.TulongNgBaryo, new DiskarteRule(DiskarteType.TulongNgBaryo, "Tulong ng Baryo", 4, CardTiming.OnResolve, false, "Village Aid: Heal 2 HP and clear all Attrition on an ally standing in a Village (Baryo).") },
            { DiskarteType.BugsoNgBala, new DiskarteRule(DiskarteType.BugsoNgBala, "Bugso ng Bala", 4, CardTiming.OnResolve, false, "Volley Fire: All your Ranged & Cannon units deal +1 damage this round.") },
            { DiskarteType.KutaNgBayan, new DiskarteRule(DiskarteType.KutaNgBayan, "Kuta ng Bayan", 4, CardTiming.OnResolve, false, "Barricade: All your units take -1 incoming damage this round (min 1).") },
            { DiskarteType.Balatik, new DiskarteRule(DiskarteType.Balatik, "Balatik", 3, CardTiming.Persistent, true, "Hidden Trap: Place a Balatik on an empty central plain. Next enemy entering stops, takes 1 DMG, and loses next round's Move.") },
            { DiskarteType.PilitNaMartsa, new DiskarteRule(DiskarteType.PilitNaMartsa, "Pilit na Martsa", 3, CardTiming.OnResolve, false, "Forced March: All your units gain +1 Move next round.") },
            { DiskarteType.SigawNgPagkakaisa, new DiskarteRule(DiskarteType.SigawNgPagkakaisa, "Sigaw ng Pagkakaisa", 3, CardTiming.OnResolve, false, "War Cry: Gain +1 AP next round (5 AP total) and +1 CP right away.") },
            { DiskarteType.KumakalamNaSikmura, new DiskarteRule(DiskarteType.KumakalamNaSikmura, "Kumakalam na Sikmura", 2, CardTiming.OnResolve, true, "Starvation: Afflict an enemy with +1 Attrition and 0 AP next round (also deals 1 DMG if unsupplied).") },
            { DiskarteType.LasonSaBalon, new DiskarteRule(DiskarteType.LasonSaBalon, "Lason sa Balon", 2, CardTiming.Persistent, false, "Poison 1 enemy Village: any enemy standing there takes 1 DMG + 1 Attrition right away, and future enemies there gain +1 Attrition.") },
            { DiskarteType.TawagNgHeneral, new DiskarteRule(DiskarteType.TawagNgHeneral, "Tawag ng Heneral", 2, CardTiming.OnResolve, false, "Field Rally: Heal 2 HP on your Heneral and +1 HP on all adjacent allies.") },
            { DiskarteType.SaksakBayoneta, new DiskarteRule(DiskarteType.SaksakBayoneta, "Saksak Bayoneta", 2, CardTiming.OnResolve, false, "Bayonet Charge: Friendly Melee units deal +1 damage this round.") },
            { DiskarteType.SabayangPutok, new DiskarteRule(DiskarteType.SabayangPutok, "Sabayang Putok", 1, CardTiming.OnResolve, false, "Crossfire: All friendly attacks deal +1 damage this round (+2 if flanking!).") },
            { DiskarteType.PutolSuplay, new DiskarteRule(DiskarteType.PutolSuplay, "Putol-Suplay", 1, CardTiming.OnResolve, false, "Cut Supply: Enemy loses up to 3 CP from Village income at the start of next round.") }
        };

        private static readonly Dictionary<CommanderType, CommanderRule> _commanders = new Dictionary<CommanderType, CommanderRule>
        {
            { CommanderType.AngSupremo, new CommanderRule(CommanderType.AngSupremo, "Ang Supremo", "Sigaw ng Pugad Lawin", 10, "Your Infantry move through Forest (Kasukalan) without stopping.", "All your Melee units deal +1 damage this round, but gain +1 Fatigue at round end.") },
            { CommanderType.AngHeneral, new CommanderRule(CommanderType.AngHeneral, "Ang Heneral", "Fuego!", 10, "Your Infantry can spend 1 AP to build a Trench on Plains.", "Your Lantaka cannons can fire up to 2 times this round.") },
            { CommanderType.AngIlustrado, new CommanderRule(CommanderType.AngIlustrado, "Ang Ilustrado", "Putol na Telegrapo", 10, "Hold more cards in hand; once per match you can redraw the Weather.", "Cancel the enemy's played card and set their speed (Initiative) to 0.") },
            { CommanderType.AngTagapamayapa, new CommanderRule(CommanderType.AngTagapamayapa, "Ang Tagapamayapa", "Baha", 10, "Your units cross Rivers without stopping and deal +1 damage to enemies in Rivers.", "Push enemies in up to 3 connected River hexes by 1 hex and deal 2 damage.") }
        };

        private static readonly Dictionary<WeatherType, WeatherRule> _weather = new Dictionary<WeatherType, WeatherRule>
        {
            { WeatherType.Maaliwalas, new WeatherRule(WeatherType.Maaliwalas, "Maaliwalas", "Clear Skies", "Normal weather. No movement or attack penalties.") },
            { WeatherType.Bagyo, new WeatherRule(WeatherType.Bagyo, "Bagyo", "Typhoon", "Rivers block movement unless bridged. Plains stop movement. Gunpowder units deal -1 damage (min 1).") },
            { WeatherType.MatindingInit, new WeatherRule(WeatherType.MatindingInit, "Matinding Init", "Scorching Heat", "Moving more than 1 hex gives +1 Fatigue unless the unit ends in a River.") },
            { WeatherType.MakapalNaHamog, new WeatherRule(WeatherType.MakapalNaHamog, "Makapal na Hamog", "Heavy Fog", "Max attack range is 1 (Lantaka 2). Hills give no range bonus. Scouts stay hidden on Plains.") },
            { WeatherType.Habagat, new WeatherRule(WeatherType.Habagat, "Habagat", "Southwest Monsoon", "Units ending the round in a River take 1 damage. Ranged & Cannon units deal -1 damage (min 1).") }
        };

        public static UnitRule GetUnit(UnitType type) => _units[type];
        public static IReadOnlyDictionary<UnitType, UnitRule> AllUnits => _units;

        public static DiskarteRule GetDiskarte(DiskarteType type) => _diskarte[type];
        public static IReadOnlyDictionary<DiskarteType, DiskarteRule> AllDiskarte => _diskarte;

        public static CommanderRule GetCommander(CommanderType type) => _commanders[type];
        public static IReadOnlyDictionary<CommanderType, CommanderRule> AllCommanders => _commanders;

        public static WeatherRule GetWeather(WeatherType type) => _weather[type];
        public static IReadOnlyDictionary<WeatherType, WeatherRule> AllWeather => _weather;
    }
}
