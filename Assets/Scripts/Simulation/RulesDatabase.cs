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
            { DiskarteType.PagEspiya, new DiskarteRule(DiskarteType.PagEspiya, "Pag-espiya", 12, CardTiming.BeforeReveal, false, "Reveal opponent's locked Diskarte before Step 1; optionally swap this card with another from your hand (uses swapped card's Initiative).") },
            { DiskarteType.Ambush, new DiskarteRule(DiskarteType.Ambush, "Ambush", 11, CardTiming.Reaction, false, "When an enemy moves adjacent to your unit in Kasukalan this round, deal 2 immediate damage.") },
            { DiskarteType.PagsalakaySaHatinggabi, new DiskarteRule(DiskarteType.PagsalakaySaHatinggabi, "Pagsalakay sa Hatinggabi", 10, CardTiming.OnResolve, false, "Friendly Melee units gain +1 Move and act first in Attack Step; enemies cannot target them from >1 hex away.") },
            { DiskarteType.PangUuto, new DiskarteRule(DiskarteType.PangUuto, "Pang-uuto", 9, CardTiming.Reaction, false, "Force 1 chosen enemy unit to move 1 adjacent hex before attacking.") },
            { DiskarteType.BasangPolbura, new DiskarteRule(DiskarteType.BasangPolbura, "Basang Polbura", 8, CardTiming.OnResolve, false, "Target 1 chosen enemy Ranged or Artillery unit; negate its next attack this round.") },
            { DiskarteType.AgawArmas, new DiskarteRule(DiskarteType.AgawArmas, "Agaw-Armas", 7, CardTiming.Reaction, false, "When a friendly Melee unit kills an enemy this round, steal 1 CP.") },
            { DiskarteType.Bayanihan, new DiskarteRule(DiskarteType.Bayanihan, "Bayanihan", 6, CardTiming.OnResolve, false, "Clear 1 Attrition and heal 1 HP on up to 2 adjacent friendly units, OR let 1 Heavy unit cross Ilog without stopping.") },
            { DiskarteType.TulongNgBaryo, new DiskarteRule(DiskarteType.TulongNgBaryo, "Tulong ng Baryo", 5, CardTiming.OnResolve, false, "Target 1 friendly unit in a controlled Baryo: clear all Attrition and heal 2 HP.") },
            { DiskarteType.Balatik, new DiskarteRule(DiskarteType.Balatik, "Balatik", 4, CardTiming.Persistent, true, "Place hidden trap on empty hex. Next enemy entering stops, takes 1 damage, and cannot move next round.") },
            { DiskarteType.KumakalamNaSikmura, new DiskarteRule(DiskarteType.KumakalamNaSikmura, "Kumakalam na Sikmura", 3, CardTiming.OnResolve, true, "Target 1 Unsupplied enemy unit: +1 Attrition and cannot be assigned AP next round.") },
            { DiskarteType.LasonSaBalon, new DiskarteRule(DiskarteType.LasonSaBalon, "Lason sa Balon", 2, CardTiming.Persistent, false, "Poison 1 Baryo: next enemy entering or starting Phase 4 there takes 1 Attrition.") },
            { DiskarteType.AlasNgLupa, new DiskarteRule(DiskarteType.AlasNgLupa, "Alas ng Lupa", 1, CardTiming.Reaction, false, "When a friendly unit leaves a Baryo or Kasukalan, flip that hex to Wasteland.") }
        };

        private static readonly Dictionary<CommanderType, CommanderRule> _commanders = new Dictionary<CommanderType, CommanderRule>
        {
            { CommanderType.AngSupremo, new CommanderRule(CommanderType.AngSupremo, "Ang Supremo", "Sigaw ng Pugad Lawin", 10, "Friendly Infantry ignore Kasukalan movement stops.", "+1 Melee damage this round; friendly Melee attackers gain +1 Attrition in Phase 4.") },
            { CommanderType.AngHeneral, new CommanderRule(CommanderType.AngHeneral, "Ang Heneral", "Fuego!", 10, "Friendly Infantry gain 1 AP Special: build Trench on self/adjacent Kapatagan.", "Friendly Lantaka may attack up to 2 times this round.") },
            { CommanderType.AngIlustrado, new CommanderRule(CommanderType.AngIlustrado, "Ang Ilustrado", "Putol na Telegrapo", 10, "Hand limit is 6; once per game replace the face-up Forecast Weather.", "Cancel opponent's locked Diskarte card and set their Initiative to 0.") },
            { CommanderType.AngTagapamayapa, new CommanderRule(CommanderType.AngTagapamayapa, "Ang Tagapamayapa", "Baha", 10, "Friendly units ignore Ilog stops and Bagyo river block; +1 damage vs enemies in Ilog.", "Push enemies in up to 3 connected Ilog hexes 1 hex and deal 2 damage (+1 damage if no legal push hex).") }
        };

        private static readonly Dictionary<WeatherType, WeatherRule> _weather = new Dictionary<WeatherType, WeatherRule>
        {
            { WeatherType.Maaliwalas, new WeatherRule(WeatherType.Maaliwalas, "Maaliwalas", "Clear Skies", "Standard rules apply across all terrain and units.") },
            { WeatherType.Bagyo, new WeatherRule(WeatherType.Bagyo, "Bagyo", "Typhoon", "Ilog impassable without Bridge; Kapatagan stops movement; Gunpowder units deal -1 damage (min 1).") },
            { WeatherType.MatindingInit, new WeatherRule(WeatherType.MatindingInit, "Matinding Init", "Scorching Heat", "Moving >1 hex in a round inflicts +1 Attrition unless ending movement in Ilog.") },
            { WeatherType.MakapalNaHamog, new WeatherRule(WeatherType.MakapalNaHamog, "Makapal na Hamog", "Heavy Fog", "Burol +1 Range disabled; max attack range capped at 1 (Lantaka 2); Skirmishers gain Stealth in Kapatagan.") },
            { WeatherType.Habagat, new WeatherRule(WeatherType.Habagat, "Habagat", "Southwest Monsoon", "Units ending Phase 4 in Ilog take 1 damage; Ranged and Artillery units deal -1 damage (min 1).") }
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
