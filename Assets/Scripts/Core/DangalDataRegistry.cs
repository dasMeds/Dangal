using System.Collections.Generic;
using UnityEngine;
using Dangal.Units;
using Dangal.Cards;

namespace Dangal.Core
{
    /// <summary>
    /// Central runtime & procedural sprite/data registry ensuring all GDD V1.0 units, commanders,
    /// Diskarte cards, and Weather cards are available even before external Drive PNGs are imported.
    /// </summary>
    public static class DangalDataRegistry
    {
        private static bool _initialized;
        public static GameBalanceConfig BalanceConfig { get; private set; }
        public static List<UnitDefinition> Units { get; private set; } = new List<UnitDefinition>();
        public static List<UnitDefinition> RecruitableUnits { get; private set; } = new List<UnitDefinition>();
        public static List<CommanderDefinition> Commanders { get; private set; } = new List<CommanderDefinition>();
        public static List<DiskarteCardDefinition> DiskarteCards { get; private set; } = new List<DiskarteCardDefinition>();
        public static List<WeatherCardDefinition> WeatherCards { get; private set; } = new List<WeatherCardDefinition>();
        public static Sprite CircleTokenSprite { get; private set; }

        public static void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;

            BalanceConfig = Resources.Load<GameBalanceConfig>("Config/GameBalanceConfig");
            if (BalanceConfig == null)
                BalanceConfig = ScriptableObject.CreateInstance<GameBalanceConfig>();

            CircleTokenSprite = CreateCircleSprite(128, Color.white);

            BuildUnits();
            BuildCommanders();
            BuildDiskarteCards();
            BuildWeatherCards();
        }

        public static UnitDefinition GetUnit(UnitType type) => Units.Find(u => u.Type == type);
        public static CommanderDefinition GetCommander(CommanderType type) => Commanders.Find(c => c.Type == type);
        public static DiskarteCardDefinition GetDiskarte(DiskarteType type) => DiskarteCards.Find(d => d.Type == type);
        public static WeatherCardDefinition GetWeather(WeatherType type) => WeatherCards.Find(w => w.Type == type);

        private static void BuildUnits()
        {
            Units.Clear();
            RecruitableUnits.Clear();

            AddUnit(UnitType.MakabebeScouts, "Makabebe Scouts", UnitClass.Light, 2, 3, 3, 1, 1, 3, "Salakot",
                "Ignores Ilog & Kasukalan penalties. Stealthed in Kasukalan until attacking.",
                ignoresIlog: true, ignoresKasukalan: true, isInfantry: true);

            AddUnit(UnitType.MgaTulisan, "Mga Tulisan", UnitClass.Light, 2, 3, 3, 1, 2, 3, "Balisong",
                "Steals 1 enemy CP on kill. Takes +1 extra DMG from Lantaka.",
                isInfantry: true);

            AddUnit(UnitType.Mangangaso, "Mangangaso", UnitClass.Light, 3, 2, 1, 3, 3, 1, "Horn",
                "Range 3. Ignores cover & damage reduction when firing from Burol or Baryo.",
                isInfantry: true, isGunpowder: true);

            AddUnit(UnitType.Lantaka, "Lantaka", UnitClass.Light, 4, 3, 1, 3, 3, 1, "Cannon",
                "AoE: 3 DMG target, 1 DMG adjacent. Needs 1 AP Setup before firing.",
                isInfantry: false, isGunpowder: true, isArtillery: true, needsSetup: true);

            AddUnit(UnitType.Tiradores, "Tiradores", UnitClass.Medium, 2, 4, 2, 2, 2, 2, "Rifles",
                "Deals +1 DMG when firing from a Burol hex.",
                isInfantry: true, isGunpowder: true);

            AddUnit(UnitType.Sandatahan, "Sandatahan", UnitClass.Medium, 2, 4, 2, 1, 2, 2, "Bolos",
                "Ignores Kasukalan penalties. Deals +1 DMG when attacking from Kasukalan.",
                ignoresKasukalan: true, isInfantry: true);

            AddUnit(UnitType.Inhinyero, "Inhinyero", UnitClass.Medium, 2, 4, 2, 1, 1, 2, "Pickaxe",
                "1 AP Utility: Clear traps, build/destroy Trenches, or build temporary Bridge over adjacent Ilog.",
                isInfantry: true);

            AddUnit(UnitType.GuwardiyaSibil, "Guwardiya Sibil", UnitClass.Heavy, 4, 6, 1, 1, 2, 1, "Castillo",
                "Ironclad: -1 incoming DMG (min 1). Immune to Heat/Morale Attrition.",
                isInfantry: true, immuneAttrition: true);

            AddUnit(UnitType.Kabalyero, "Kabalyero", UnitClass.Heavy, 4, 5, 3, 1, 3, 3, "Saber",
                "Charge: +1 DMG if moved 2+ hexes before attacking. Cannot enter Kasukalan.",
                isInfantry: false, cannotEnterKasukalan: true);

            AddUnit(UnitType.CommandUnit, "Command Unit", UnitClass.Command, 0, 5, 2, 1, 2, 2, "Star",
                "On-board Commander. Loss triggers Decapitation defeat.",
                isInfantry: true, recruitable: false);

            AddUnit(UnitType.Kampamento, "Kampamento", UnitClass.Command, 0, 10, 0, 0, 0, 0, "HQ",
                "Headquarters (10 HP in 1v1, 15 HP in 2v2). Loss triggers Supremacy defeat.",
                isInfantry: false, recruitable: false);
        }

        private static void AddUnit(
            UnitType type, string name, UnitClass cls, int cp, int hp, int move, int range, int dmg,
            int chevrons, string iconLabel, string ability,
            bool ignoresIlog = false, bool ignoresKasukalan = false, bool isInfantry = true,
            bool isGunpowder = false, bool isArtillery = false, bool needsSetup = false,
            bool immuneAttrition = false, bool cannotEnterKasukalan = false, bool recruitable = true)
        {
            var def = ScriptableObject.CreateInstance<UnitDefinition>();
            def.Type = type;
            def.DisplayName = name;
            def.Class = cls;
            def.CpCost = cp;
            def.MaxHp = hp;
            def.Move = move;
            def.Range = range;
            def.BaseDamage = dmg;
            def.SpeedChevrons = chevrons;
            def.ClassIconLabel = iconLabel;
            def.SpecialAbilityDescription = ability;
            def.IgnoresIlog = ignoresIlog;
            def.IgnoresKasukalan = ignoresKasukalan;
            def.IsInfantry = isInfantry;
            def.IsGunpowder = isGunpowder;
            def.IsArtillery = isArtillery;
            def.NeedsSetup = needsSetup;
            def.ImmuneToHeatAndMoraleAttrition = immuneAttrition;
            def.CannotEnterKasukalan = cannotEnterKasukalan;
            def.TokenSprite = Resources.Load<Sprite>($"Art/Units/{type}") ?? CreateUnitIconSprite(type, cls);

            Units.Add(def);
            if (recruitable) RecruitableUnits.Add(def);
        }

        private static void BuildCommanders()
        {
            Commanders.Clear();
            AddCommander(CommanderType.AngSupremo, "Ang Supremo", "Insurgent Vanguard",
                "Friendly infantry ignore Kasukalan (Jungle) movement penalties.",
                "Sigaw ng Pugad Lawin", 8,
                "Grants +1 DMG to all friendly melee attacks this round; attacking melee units take 1 Attrition at end of round.",
                new Color(0.75f, 0.20f, 0.16f));

            AddCommander(CommanderType.AngHeneral, "Ang Heneral", "Field Tactician",
                "May spend 1 AP to build a Trench on any friendly-occupied Kapatagan (-1 incoming DMG).",
                "Fuego!", 6,
                "Friendly Lantaka artillery units may fire twice this round without spending extra setup AP.",
                new Color(0.55f, 0.42f, 0.22f));

            AddCommander(CommanderType.AngIlustrado, "Ang Ilustrado", "Quartermaster",
                "Increases Diskarte hand limit by +2 (to 7) and allows 1 Weather redraw per game.",
                "Putol na Telegrapo", 10,
                "Forces opponent to discard their locked-in Diskarte card before it resolves (they take turn with no card effect).",
                new Color(0.26f, 0.38f, 0.56f));

            AddCommander(CommanderType.AngTagapamayapa, "Ang Tagapamayapa", "Local Scout",
                "Friendly units auto-succeed Ilog crossings; enemies ending movement adjacent to Ilog take 1 Attrition.",
                "Baha", 7,
                "Floods 1 chosen Ilog hex & adjacent Ilog hexes; enemies inside take 2 DMG and are pushed back.",
                new Color(0.22f, 0.52f, 0.36f));
        }

        private static void AddCommander(CommanderType type, string name, string role, string passive,
            string sigName, int sigInit, string sigDesc, Color accent)
        {
            var c = ScriptableObject.CreateInstance<CommanderDefinition>();
            c.Type = type;
            c.CommanderName = name;
            c.RoleFocus = role;
            c.PassiveDescription = passive;
            c.SignatureCardName = sigName;
            c.SignatureInitiative = sigInit;
            c.SignatureDescription = sigDesc;
            c.ArtworkSprite = Resources.Load<Sprite>($"Art/Commanders/{type}") ?? CreateCardBackdropSprite(accent);
            Commanders.Add(c);
        }

        private static void BuildDiskarteCards()
        {
            DiskarteCards.Clear();
            AddDiskarte(DiskarteType.PagEspiya, "Pag-espiya", 10, DiskarteCategory.Tactic,
                "Recon: Force opponent to reveal their locked-in card early; may swap yours with one from hand.");
            AddDiskarte(DiskarteType.Ambush, "Ambush", 9, DiskarteCategory.Offense,
                "Friendly unit in Kasukalan deals 2 immediate DMG to an enemy moving adjacent this round.");
            AddDiskarte(DiskarteType.PagsalakaySaHatinggabi, "Pagsalakay sa Hatinggabi", 8, DiskarteCategory.Tactic,
                "Night Raid: Friendly melee units gain +1 Move and cannot be targeted by ranged attacks >1 hex away.");
            AddDiskarte(DiskarteType.PangUuto, "Pang-uuto", 7, DiskarteCategory.Tactic,
                "Decoy: If higher Initiative, force 1 enemy unit to move 1 adjacent hex before attacking.");
            AddDiskarte(DiskarteType.BasangPolbura, "Basang Polbura", 6, DiskarteCategory.Sabotage,
                "Target 1 enemy ranged or artillery unit; its next attack this round is negated.");
            AddDiskarte(DiskarteType.AgawArmas, "Agaw-Armas", 5, DiskarteCategory.Offense,
                "After defeating an enemy unit in melee this round, immediately steal 1 CP.");
            AddDiskarte(DiskarteType.Bayanihan, "Bayanihan", 4, DiskarteCategory.Support,
                "Remove 1 Attrition & heal 1 HP on up to 2 adjacent friendly units, OR allow 1 Heavy unit to cross Ilog automatically.");
            AddDiskarte(DiskarteType.TulongNgBaryo, "Tulong ng Baryo", 4, DiskarteCategory.Support,
                "Target 1 friendly unit in a Baryo; clear all Attrition/debuffs and restore 2 HP.");
            AddDiskarte(DiskarteType.Balatik, "Balatik", 3, DiskarteCategory.Trap,
                "Place hidden trap on empty hex. Next enemy entering stops, takes 1 DMG, and cannot move next round.");
            AddDiskarte(DiskarteType.KumakalamNaSikmura, "Kumakalam na Sikmura", 2, DiskarteCategory.Attrition,
                "Hunger: Target unsupplied enemy unit takes 1 Attrition and cannot receive AP next round.");
            AddDiskarte(DiskarteType.LasonSaBalon, "Lason sa Balon", 2, DiskarteCategory.Sabotage,
                "Poisoned Well: Target Baryo inflicts 1 Attrition on the next enemy entering or starting there.");
            AddDiskarte(DiskarteType.AlasNgLupa, "Alas ng Lupa", 1, DiskarteCategory.Sabotage,
                "Scorched Earth: When leaving Baryo or Kasukalan, flip tile to Wasteland (no cover, no CP, 2 AP entry).");
        }

        private static void AddDiskarte(DiskarteType type, string name, int init, DiskarteCategory cat, string desc)
        {
            var d = ScriptableObject.CreateInstance<DiskarteCardDefinition>();
            d.Type = type;
            d.CardName = name;
            d.Initiative = init;
            d.Category = cat;
            d.EffectDescription = desc;
            Color accent = cat switch
            {
                DiskarteCategory.Offense => new Color(0.72f, 0.22f, 0.18f),
                DiskarteCategory.Tactic => new Color(0.24f, 0.40f, 0.62f),
                DiskarteCategory.Sabotage => new Color(0.45f, 0.25f, 0.45f),
                DiskarteCategory.Support => new Color(0.22f, 0.54f, 0.32f),
                DiskarteCategory.Trap => new Color(0.62f, 0.44f, 0.18f),
                _ => new Color(0.48f, 0.34f, 0.22f)
            };
            d.ArtworkSprite = Resources.Load<Sprite>($"Art/Diskarte/{type}") ?? CreateCardBackdropSprite(accent);
            DiskarteCards.Add(d);
        }

        private static void BuildWeatherCards()
        {
            WeatherCards.Clear();
            AddWeather(WeatherType.Maaliwalas, "Maaliwalas", "Clear Skies",
                "Baseline conditions across all terrain tiles.",
                "Standard movement speeds, ranges, and flat damage values apply.",
                new Color(0.82f, 0.72f, 0.42f));

            AddWeather(WeatherType.Bagyo, "Bagyo", "Typhoon",
                "Ilog hexes flood (impassable without bridge). Kapatagan turns to mud (+1 AP).",
                "Wet Powder: Tiradores & Lantaka deal -1 DMG (min 1).",
                new Color(0.25f, 0.35f, 0.48f));

            AddWeather(WeatherType.MatindingInit, "Matinding Init", "Scorching Heat",
                "Ending a turn in Ilog clears 1 Attrition and ignores heat penalties.",
                "Exhaustion: Moving any unit >1 hex in a single turn inflicts 1 Attrition.",
                new Color(0.84f, 0.42f, 0.16f));

            AddWeather(WeatherType.MakapalNaHamog, "Makapal na Hamog", "Heavy Fog",
                "Burol high-ground attack bonuses are nullified.",
                "Blind Fire: Max attack range capped at 1 hex. Makabebe Scouts gain Stealth in Kapatagan.",
                new Color(0.55f, 0.58f, 0.60f));

            AddWeather(WeatherType.Habagat, "Habagat", "Southwest Monsoon",
                "Ilog crossing requires rolling 5-6 on D6.",
                "Heavy Rain: All ranged & artillery units suffer -1 Attack Range (min 1).",
                new Color(0.32f, 0.48f, 0.56f));
        }

        private static void AddWeather(WeatherType type, string name, string sub, string terrain, string combat, Color accent)
        {
            var w = ScriptableObject.CreateInstance<WeatherCardDefinition>();
            w.Type = type;
            w.WeatherName = name;
            w.Subtitle = sub;
            w.TerrainModifiersText = terrain;
            w.CombatUnitEffectsText = combat;
            w.ArtworkSprite = Resources.Load<Sprite>($"Art/Weather/{type}") ?? CreateCardBackdropSprite(accent);
            WeatherCards.Add(w);
        }

        private static Sprite CreateCircleSprite(int size, Color fill)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float r = size * 0.48f;
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), center);
                    if (d <= r)
                    {
                        float edge = Mathf.Clamp01((r - d) * 1.5f);
                        tex.SetPixel(x, y, new Color(fill.r, fill.g, fill.b, edge));
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite CreateUnitIconSprite(UnitType type, UnitClass cls)
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color bg = cls switch
            {
                UnitClass.Light => new Color(0.86f, 0.80f, 0.64f),
                UnitClass.Medium => new Color(0.78f, 0.72f, 0.58f),
                UnitClass.Heavy => new Color(0.66f, 0.60f, 0.52f),
                _ => new Color(0.92f, 0.78f, 0.36f)
            };
            Color fg = new Color(0.18f, 0.14f, 0.11f);
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float r = size * 0.45f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), center);
                    if (d > r)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    // Draw simple distinct geometric emblem per unit type
                    float nx = (x - center.x) / r;
                    float ny = (y - center.y) / r;
                    bool emblem = type switch
                    {
                        UnitType.Lantaka => Mathf.Abs(ny) < 0.25f && Mathf.Abs(nx) < 0.6f || (nx * nx + ny * ny < 0.18f),
                        UnitType.Mangangaso => Mathf.Abs(nx) < 0.08f || Mathf.Abs(ny) < 0.08f,
                        UnitType.Kabalyero => ny > -0.3f && Mathf.Abs(nx) < (0.45f - ny * 0.3f),
                        UnitType.GuwardiyaSibil => Mathf.Abs(nx) < 0.42f && Mathf.Abs(ny) < 0.42f,
                        UnitType.Kampamento => Mathf.Abs(nx) < 0.5f && ny < 0.2f && ny > -0.45f || (ny >= 0.2f && Mathf.Abs(nx) < (0.55f - (ny - 0.2f))),
                        UnitType.CommandUnit => Mathf.Abs(nx) + Mathf.Abs(ny) < 0.58f,
                        _ => Mathf.Abs(nx - ny) < 0.14f || Mathf.Abs(nx + ny) < 0.14f
                    };

                    tex.SetPixel(x, y, emblem ? fg : bg);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite CreateCardBackdropSprite(Color accent)
        {
            int w = 128, h = 160;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color parchment = new Color(0.92f, 0.87f, 0.76f);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool border = x < 6 || x >= w - 6 || y < 6 || y >= h - 6;
                    bool header = y > h - 32;
                    Color c = border ? new Color(0.28f, 0.20f, 0.14f) : (header ? accent : parchment);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
