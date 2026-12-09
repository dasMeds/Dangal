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
                    maxHp: 6, move: 1, minRange: 1, maxRange: 1, baseDamage: 1, costCp: 0,
                    UnitKeyword.Command | UnitKeyword.Infantry | UnitKeyword.Melee,
                    "Command: Adjacent allies cannot become Broken. Death triggers Decapitation defeat.")
            },
            {
                UnitType.MakabebeScouts,
                new UnitRule(
                    UnitType.MakabebeScouts, "Macabebe Scouts", UnitClass.Light,
                    maxHp: 3, move: 2, minRange: 2, maxRange: 2, baseDamage: 1, costCp: 3,
                    UnitKeyword.Infantry | UnitKeyword.Ranged | UnitKeyword.Gunpowder | UnitKeyword.Skirmisher,
                    "Stealth in Kasukalan until attacking (stays Revealed until end of round); ignores Ilog/Kasukalan stops.")
            },
            {
                UnitType.MgaTulisan,
                new UnitRule(
                    UnitType.MgaTulisan, "Mga Tulisan", UnitClass.Light,
                    maxHp: 3, move: 2, minRange: 1, maxRange: 1, baseDamage: 1, costCp: 2,
                    UnitKeyword.Infantry | UnitKeyword.Melee,
                    "Raid: Steal 1 CP on kill. Vulnerable: Takes +1 damage from Artillery.")
            },
            {
                UnitType.Mangangaso,
                new UnitRule(
                    UnitType.Mangangaso, "Mangangaso", UnitClass.Light,
                    maxHp: 2, move: 1, minRange: 3, maxRange: 3, baseDamage: 3, costCp: 3,
                    UnitKeyword.Infantry | UnitKeyword.Ranged | UnitKeyword.Gunpowder,
                    "Sharpshooter: Ignores Cover when firing from Burol or Baryo.")
            },
            {
                UnitType.Lantaka,
                new UnitRule(
                    UnitType.Lantaka, "Lantaka", UnitClass.Artillery,
                    maxHp: 3, move: 1, minRange: 2, maxRange: 3, baseDamage: 3, costCp: 4,
                    UnitKeyword.Artillery | UnitKeyword.Gunpowder,
                    "Setup (1 AP, persists until Move). AoE: 3 dmg to target + 1 dmg to adjacent enemies only. Deploy at Kampamento only.")
            },
            {
                UnitType.Tiradores,
                new UnitRule(
                    UnitType.Tiradores, "Tiradores", UnitClass.Medium,
                    maxHp: 4, move: 1, minRange: 2, maxRange: 2, baseDamage: 2, costCp: 3,
                    UnitKeyword.Infantry | UnitKeyword.Ranged | UnitKeyword.Gunpowder,
                    "High Ground: +1 damage when firing from Burol.")
            },
            {
                UnitType.Sandatahan,
                new UnitRule(
                    UnitType.Sandatahan, "Sandatahan", UnitClass.Medium,
                    maxHp: 4, move: 1, minRange: 1, maxRange: 1, baseDamage: 2, costCp: 2,
                    UnitKeyword.Infantry | UnitKeyword.Melee,
                    "Jungle Fighter: Ignores Kasukalan stop and deals +1 damage when attacking from Kasukalan.")
            },
            {
                UnitType.Inhinyero,
                new UnitRule(
                    UnitType.Inhinyero, "Inhinyero", UnitClass.Medium,
                    maxHp: 4, move: 1, minRange: 1, maxRange: 1, baseDamage: 1, costCp: 2,
                    UnitKeyword.Infantry | UnitKeyword.Melee,
                    "Utility (1 AP Special on self/adjacent): Build Trench (Kapatagan), Build Bridge (Ilog), or Clear Trench/Bridge/Wasteland/Balatik.")
            },
            {
                UnitType.GuwardiyaSibil,
                new UnitRule(
                    UnitType.GuwardiyaSibil, "Guwardiya Sibil", UnitClass.Heavy,
                    maxHp: 6, move: 1, minRange: 1, maxRange: 1, baseDamage: 2, costCp: 4,
                    UnitKeyword.Infantry | UnitKeyword.Melee | UnitKeyword.Heavy,
                    "Ironclad: -1 incoming damage (min 1). Steadfast: Immune to Broken.")
            },
            {
                UnitType.Kabalyero,
                new UnitRule(
                    UnitType.Kabalyero, "Kabalyero", UnitClass.Heavy,
                    maxHp: 5, move: 2, minRange: 1, maxRange: 1, baseDamage: 2, costCp: 4,
                    UnitKeyword.Cavalry | UnitKeyword.Melee | UnitKeyword.Heavy,
                    "Charge: +1 damage if moved 2+ hexes this round. Cannot enter Kasukalan.")
            }
        };

        private static readonly Dictionary<DiskarteType, DiskarteRule> _diskarte = new Dictionary<DiskarteType, DiskarteRule>
        {
            { DiskarteType.PagEspiya, new DiskarteRule(DiskarteType.PagEspiya, "Pag-espiya", 12, CardTiming.BeforeReveal, false, "Peek at the enemy's locked card before combat. You may swap this card with another card in your hand.") },
            { DiskarteType.Ambush, new DiskarteRule(DiskarteType.Ambush, "Ambush", 11, CardTiming.Reaction, false, "Trap: If an enemy moves next to your unit inside Forest (Kasukalan), deal 2 damage right away.") },
            { DiskarteType.PagsalakaySaHatinggabi, new DiskarteRule(DiskarteType.PagsalakaySaHatinggabi, "Pagsalakay sa Hatinggabi", 10, CardTiming.OnResolve, false, "Your Melee units get +1 Move, attack first, and cannot be hit from more than 1 hex away.") },
            { DiskarteType.PangUuto, new DiskarteRule(DiskarteType.PangUuto, "Pang-uuto", 9, CardTiming.Reaction, false, "Pick 1 enemy unit and force it to move 1 hex before it can attack.") },
            { DiskarteType.BasangPolbura, new DiskarteRule(DiskarteType.BasangPolbura, "Basang Polbura", 8, CardTiming.OnResolve, false, "Pick 1 enemy Ranged or Cannon unit. Cancel its next attack this round.") },
            { DiskarteType.AgawArmas, new DiskarteRule(DiskarteType.AgawArmas, "Agaw-Armas", 7, CardTiming.Reaction, false, "Whenever your Melee unit kills an enemy this round, steal 1 CP from the enemy.") },
            { DiskarteType.Bayanihan, new DiskarteRule(DiskarteType.Bayanihan, "Bayanihan", 6, CardTiming.OnResolve, false, "Heal 1 HP and remove 1 Fatigue from up to 2 nearby allies, OR let 1 Heavy unit cross River without stopping.") },
            { DiskarteType.TulongNgBaryo, new DiskarteRule(DiskarteType.TulongNgBaryo, "Tulong ng Baryo", 5, CardTiming.OnResolve, false, "Pick 1 ally standing in your Village (Baryo): heal 2 HP and remove all Fatigue.") },
            { DiskarteType.Balatik, new DiskarteRule(DiskarteType.Balatik, "Balatik", 4, CardTiming.Persistent, true, "Place a hidden trap on an empty hex. The next enemy that steps on it stops, takes 1 damage, and cannot move next round.") },
            { DiskarteType.KumakalamNaSikmura, new DiskarteRule(DiskarteType.KumakalamNaSikmura, "Kumakalam na Sikmura", 3, CardTiming.OnResolve, true, "Pick 1 enemy far from supply: it gains +1 Fatigue (-1 Max HP) and gets 0 AP next round.") },
            { DiskarteType.LasonSaBalon, new DiskarteRule(DiskarteType.LasonSaBalon, "Lason sa Balon", 2, CardTiming.Persistent, false, "Poison 1 Village (Baryo). The next enemy that enters or ends the round there gains +1 Fatigue.") },
            { DiskarteType.AlasNgLupa, new DiskarteRule(DiskarteType.AlasNgLupa, "Alas ng Lupa", 1, CardTiming.Reaction, false, "When your unit leaves a Village or Forest, turn that hex into Wasteland (no cover, no income).") }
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
