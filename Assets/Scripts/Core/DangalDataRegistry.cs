using System.Collections.Generic;
using UnityEngine;
using Dangal.Units;
using Dangal.Cards;
using Dangal.Simulation;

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
        public static Sprite GetTeamUnitSprite(UnitType type, Faction owner)
        {
            string team = owner == Faction.Player2 ? "Blue" : "Red";
            return Resources.Load<Sprite>($"Art/Units/{team}/{type}") ?? GetUnit(type)?.TokenSprite;
        }
        public static CommanderDefinition GetCommander(CommanderType type) => Commanders.Find(c => c.Type == type);
        public static DiskarteCardDefinition GetDiskarte(DiskarteType type) => DiskarteCards.Find(d => d.Type == type);
        public static WeatherCardDefinition GetWeather(WeatherType type) => WeatherCards.Find(w => w.Type == type);

        private static void BuildUnits()
        {
            Units.Clear();
            RecruitableUnits.Clear();

            foreach (var kvp in RulesDatabase.AllUnits)
            {
                var r = kvp.Value;
                bool recruitable = r.Type != UnitType.CommandUnit && r.Type != UnitType.Kampamento;
                AddUnit(
                    r.Type, r.DisplayName, r.UnitClass, r.CostCp, r.MaxHp, r.Move, r.MinRange, r.MaxRange, r.BaseDamage,
                    r.Move, r.UnitClass.ToString(), r.AbilitySummary,
                    ignoresIlog: r.Type == UnitType.MakabebeScouts,
                    ignoresKasukalan: r.Type == UnitType.MakabebeScouts || r.Type == UnitType.Sandatahan,
                    isInfantry: r.HasKeyword(UnitKeyword.Infantry),
                    isGunpowder: r.HasKeyword(UnitKeyword.Gunpowder),
                    isArtillery: r.HasKeyword(UnitKeyword.Artillery),
                    needsSetup: r.Type == UnitType.Lantaka,
                    immuneAttrition: r.Type == UnitType.GuwardiyaSibil,
                    cannotEnterKasukalan: r.Type == UnitType.Kabalyero,
                    recruitable: recruitable);
            }

            AddUnit(UnitType.Kampamento, "Kampamento", UnitClass.Command, 0, GameConstants.KampamentoMaxHp, 0, 0, 0, 0, 0, "HQ",
                "Headquarters (10 HP). Counts as Cover; cannot attack; enemies cannot enter. Loss triggers Supremacy defeat.",
                isInfantry: false, recruitable: false);
        }

        private static void AddUnit(
            UnitType type, string name, UnitClass cls, int cp, int hp, int move, int minRange, int range, int dmg,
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
            def.MinRange = minRange;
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
            Color[] accents =
            {
                new Color(0.75f, 0.20f, 0.16f),
                new Color(0.55f, 0.42f, 0.22f),
                new Color(0.26f, 0.38f, 0.56f),
                new Color(0.22f, 0.52f, 0.36f)
            };
            int i = 0;
            foreach (var kvp in RulesDatabase.AllCommanders)
            {
                var r = kvp.Value;
                AddCommander(r.Type, r.Name, r.Type.ToString(), r.PassiveDescription,
                    r.SignatureName, r.SignatureInitiative, r.SignatureDescription, accents[i++ % accents.Length]);
            }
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
            foreach (var kvp in RulesDatabase.AllDiskarte)
            {
                var r = kvp.Value;
                DiskarteCategory cat = r.Timing switch
                {
                    CardTiming.BeforeReveal => DiskarteCategory.Tactic,
                    CardTiming.Persistent => DiskarteCategory.Trap,
                    CardTiming.Reaction => DiskarteCategory.Offense,
                    _ => DiskarteCategory.Support
                };
                AddDiskarte(r.Type, r.Name, r.Initiative, cat, r.Description);
            }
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
            d.ArtworkSprite = Resources.Load<Sprite>($"Art/Diskarte/{type}");
            DiskarteCards.Add(d);
        }

        private static void BuildWeatherCards()
        {
            WeatherCards.Clear();
            foreach (var kvp in RulesDatabase.AllWeather)
            {
                var r = kvp.Value;
                Color accent = r.Type switch
                {
                    WeatherType.Maaliwalas => new Color(0.82f, 0.72f, 0.42f),
                    WeatherType.Bagyo => new Color(0.25f, 0.35f, 0.48f),
                    WeatherType.MatindingInit => new Color(0.84f, 0.42f, 0.16f),
                    WeatherType.MakapalNaHamog => new Color(0.55f, 0.58f, 0.60f),
                    _ => new Color(0.32f, 0.48f, 0.56f)
                };
                AddWeather(r.Type, r.Name, r.Subtitle, r.Summary, r.Summary, accent);
            }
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
            // Flat-top hexagon cutout matching the troop token artwork silhouette
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float r = size * 0.485f;
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = Mathf.Abs(x - center.x) / r;
                    float ny = Mathf.Abs(y - center.y) / r;
                    float d1 = 0.866025f - ny;
                    float d2 = (1.73205f - (ny + 1.73205f * nx)) * 0.5f;
                    float distIn = Mathf.Min(d1, d2) * r;
                    if (distIn >= 0f)
                    {
                        float edge = Mathf.Clamp01(distIn * 1.4f);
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
