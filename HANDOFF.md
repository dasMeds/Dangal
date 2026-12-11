# DANGAL: Por Fuego y Diskarte — Project Handoff (`v0.9.0-wip`)

**Studio:** LIKHA STUDIO  
**Engine:** Unity `6000.6.11f1` (Universal Render Pipeline / URP, 2.5D Isometric Orthographic Tabletop)  
**Target Platform:** Windows Standalone (`Builds/Dangal_v0.9.0_W.I.P/Dangal.exe`)  
**Current Branch / Commit:** `master` (`0fe0e56`)  
**EditMode Test Suite:** `19 / 19 Passed`

---

## 1. Build & Folder Conventions

- **Build Output Path:** `Builds/Dangal_<version>_W.I.P/` (pre-release) or `Builds/Dangal_<version>_Release/` (release).
  - Current build folder: `Builds/Dangal_v0.9.0_W.I.P/Dangal.exe`.
  - **Rule:** When bumping W.I.P versions, rename the existing W.I.P folder rather than creating duplicate build folders.
- **Unity Menu Commands** ([DangalProjectSetup.cs](file:///C:/Users/dasmeds/Desktop/Unity/Dangal/Assets/Scripts/Editor/DangalProjectSetup.cs)):
  - `Dangal/1. Setup All Scenes & Assets` — Rebuilds scenes, links `EnvironmentAssetCatalog.asset`, and sets up references.
  - `Dangal/2. Build Windows EXE` — Runs setup and builds `Dangal.exe` into the active version folder.
- **CLI Verification (with Unity Editor open):**
  ```powershell
  unity recompile
  unity command test run -- --mode EditMode
  unity command editor invoke_menu --timeout 240 -- --path "Dangal/2. Build Windows EXE"
  ```

---

## 2. Scene Flow & UI Architecture

| Scene | Primary Controller | Purpose |
|---|---|---|
| `Boot` | Boot loader | Initializes `DangalDataRegistry` & `DisplaySettingsManager`, loads `MainMenu`. |
| `MainMenu` | [MainMenuController.cs](file:///C:/Users/dasmeds/Desktop/Unity/Dangal/Assets/Scripts/UI/MainMenuController.cs) | Live 3D rotating diorama, `PLAY`, `CONTINUE`, `FIELD MANUAL & TUTORIAL`, `SETTINGS`, translucent `CREDITS`, `EXIT`, and right-side brown Release Feed (`changelog.json`). |
| `CommanderSelection` | [CommanderSelectionController.cs](file:///C:/Users/dasmeds/Desktop/Unity/Dangal/Assets/Scripts/UI/CommanderSelectionController.cs) | Live 3D diorama, 4 Commander portrait cards, Left = Selected Commander details, Right = `< Value >` selectors (`1v1 vs AI`, `Hotseat 1v1`, `Campaign 2v2`, `Sandbox`, AI Difficulty, Map Symmetry, Baryo Cap). |
| `Tutorial` | [TutorialSceneController.cs](file:///C:/Users/dasmeds/Desktop/Unity/Dangal/Assets/Scripts/UI/TutorialSceneController.cs) | Visual **Field Manual & Integrated Tutorial** over live 3D diorama with 6 illustrated card tabs (`OVERVIEW & CP`, `TROOPS (10)`, `DISKARTE (24)`, `COMMANDERS (4)`, `WEATHER & TERRAIN`, `GUIDED TUTORIAL`). Also reused in-game as an overlay via `CreateFieldManualOverlay(...)`. |
| `Battlefield` | [MatchController.cs](file:///C:/Users/dasmeds/Desktop/Unity/Dangal/Assets/Scripts/Gameplay/MatchController.cs), [BattlefieldUIController.cs](file:///C:/Users/dasmeds/Desktop/Unity/Dangal/Assets/Scripts/UI/BattlefieldUIController.cs) | Core simultaneous-turn tactical match, Top HUD (`ROUND`, `BARYOS`, `CP` & `AP` pip bars, `SANDBOX TOOLS`, `? FIELD MANUAL`, `≡ MENU`), Weather Panel, Troop/Terrain Inspector, Command Dial + colored Turn Log, Recruitment Bar, Fanned Card Hand, and 3-tab slim Settings (`VIDEO`, `AUDIO`, `GAMEPLAY`). |
| `Results` | Results screen | Post-match summary & statistics. |

---

## 3. Core Gameplay & Verified Rules

- **Map:** `14×13` (`182`-hex) procedural map ([MapGenerator.cs](file:///C:/Users/dasmeds/Desktop/Unity/Dangal/Assets/Scripts/Simulation/MapGenerator.cs)) with `Asymmetric` or `Mirrored` symmetry and **12 Baryos** (6 per side).
- **Rounds:** Uncapped — matches run dynamically until a Victory Condition is met:
  1. **Supremacy:** Destroy the enemy Kampamento (`10 HP`).
  2. **Decapitation:** Eliminate the enemy Heneral (`6 HP`).
  3. **Dominance:** Control **`10` of `12` Baryos** at the end of a round.
- **Economy & AP** ([GameConstants.cs](file:///C:/Users/dasmeds/Desktop/Unity/Dangal/Assets/Scripts/Simulation/GameConstants.cs)):
  - **Starting CP:** `8 CP` (`99 CP` in Sandbox). Controlled Baryos grant `+1 CP/round`.
  - **Troop Cap:** Starts at `BaseTroopCap = 6` and scales to `MaxArmySize = 8`.
  - **Action Points:** `4 AP/round` (`12 AP` in Sandbox); max `2 AP` per unit (`1 Move + 1 Attack/Special`).
  - **Move + Attack Planning:** Queueing a Move keeps the unit selected and computes valid **RED** attack targets from its **planned Move destination**; full attack reach (`[MinRange..MaxRange]`) is highlighted in soft coral-orange (`TileHighlightState.AttackReach`).
- **Simplified Lantaka (Artillery):** Fires directly at **Range 2–3** (cannot hit adjacent hexes), dealing `3 DMG` + `1` splash DMG to adjacent enemies (no friendly fire, no Setup turn or powder ammo lock in live matches).
- **24 Diskarte Cards** ([RulesDatabase.cs](file:///C:/Users/dasmeds/Desktop/Unity/Dangal/Assets/Scripts/Simulation/RulesDatabase.cs)):
  - Inverted Initiative (`12` fastest counters → `1` slowest heavy plays).
  - Stack up to **2 cards per round**, or lock in with **0 cards** (auto-play bug removed).
  - Movement-buff cards (`Pilit na Martsa`, `Lihim na Daan`) apply at the start of **next round's** planning phase.
- **Sandbox Mode:** `99 CP`, `12 AP`, 10-card starting hand, dual-side human control, and an in-match **SANDBOX TOOLS** cheat/weather menu (`+10 CP`, `12 AP`, draw card, reset Signature cooldown, heal all units, instant Weather switch).

---

## 4. Visuals, Shaders & Imported Asset Integration

All runtime asset references are stored in `Assets/Resources/EnvironmentAssetCatalog.asset` ([EnvironmentAssetCatalog.cs](file:///C:/Users/dasmeds/Desktop/Unity/Dangal/Assets/Scripts/Core/EnvironmentAssetCatalog.cs)) so they are always bundled into Windows builds:

- **Water & River Shader:** Custom orthographic-safe [DangalWater.shader](file:///C:/Users/dasmeds/Desktop/Unity/Dangal/Assets/Shaders/DangalWater.shader) (`_IsRiver = 0` for coastal ocean Voronoi caustics + lacy shoreline foam; `_IsRiver = 1` for directional `Ilog` current streaks).
- **3D Battlefield Models:**
  - [HexTile.cs](file:///C:/Users/dasmeds/Desktop/Unity/Dangal/Assets/Scripts/Grid/HexTile.cs): Fortified Kuta/Cuartel Kampamento, earthen-bank `Ilog` with reeds/lily pads, wind-animated 3-segment cloth flags on Baryos & Kampamentos, and weather-driven foliage sway.
  - [UnitTokenView.cs](file:///C:/Users/dasmeds/Desktop/Unity/Dangal/Assets/Scripts/Units/UnitTokenView.cs): Hexagonal team-colored troop cutouts, 3D mounted Heneral miniature (Blue rotated `180°` to face Red), and independent self-cleaning `FloatingPopupRunner` damage/heal popups.
  - [TabletopCardStage3D.cs](file:///C:/Users/dasmeds/Desktop/Unity/Dangal/Assets/Scripts/Cards/TabletopCardStage3D.cs): Symmetrical 2-slot separated 3D card mats on both sides of the board (Upside-Down Draw Deck + 3D Spent Stack).
  - [MoveArrowVisualizer.cs](file:///C:/Users/dasmeds/Desktop/Unity/Dangal/Assets/Scripts/Grid/MoveArrowVisualizer.cs): HOI4-style dark-outlined ribbons with marching directional chevrons and triangular arrowheads.
- **Background Diorama & Wildlife:**
  - [BattlefieldEnvironmentBuilder.cs](file:///C:/Users/dasmeds/Desktop/Unity/Dangal/Assets/Scripts/Grid/BattlefieldEnvironmentBuilder.cs): 4 distinct historical background towns (Poblacion Church, Hacienda Estate, *Tiangge* Market Barrio, Hillside *Sitio*), 2 coastal timber ports with docked *Paraw* sailboats, 2 sealine stilt villages, and 7 drifting low-poly *Paraw*/*Bangka* boats.
  - [WildlifeBirdController.cs](file:///C:/Users/dasmeds/Desktop/Unity/Dangal/Assets/Scripts/Grid/WildlifeBirdController.cs): Uses `Assets/Zacxophone/Birds/URP/Prefabs/` for radial canopy forest flushes (with fluttering leaves) and periodic ambient flocks.
- **Weather & Combat VFX:**
  - [WeatherManager.cs](file:///C:/Users/dasmeds/Desktop/Unity/Dangal/Assets/Scripts/Weather/WeatherManager.cs): Uses `Assets/Rain Particles/Materials/` (`Rain Sprite.mat`, `Rain Ground Hit.mat`) with weather-scaled intensity (`Bagyo` vs `Habagat`).
  - [WeatherEnvironmentController.cs](file:///C:/Users/dasmeds/Desktop/Unity/Dangal/Assets/Scripts/Weather/WeatherEnvironmentController.cs): UV-sliced semi-opaque `Farland Skies - Low Poly` clouds (`Clouds_LP_01..03.png`) in 6 variations + URP `Volume` lighting/color mood.
  - [CombatVFXController.cs](file:///C:/Users/dasmeds/Desktop/Unity/Dangal/Assets/Scripts/Combat/CombatVFXController.cs): Randomized multi-shot rifle volleys, staggered 2–3 shell cannon salvos, melee sparks, and movement dust/water ripples.

---

## 5. Changelog & Versioning

- **Version:** `0.9.0-wip` (`PlayerSettings.bundleVersion`), tracked chronologically from `v0.0.1-wip` through `v0.9.0-wip` in [changelog.json](file:///C:/Users/dasmeds/Desktop/Unity/Dangal/Assets/StreamingAssets/changelog.json).

---

## 6. Recommended Next Steps (Toward `v1.0.0` Release)

1. **`Matinding Init` (Intense Heat) Visuals:** Add rising translucent heat-shimmer wisps, subtle diagonal golden sunbeams, and a warm amber edge vignette in `WeatherManager` / `WeatherEnvironmentController`.
2. **Custom Weapon-Specific Attack VFX:** Add distinct melee/specialty VFX in `CombatVFXController` for Bolo (`Sandatahan`/`Mga Tulisan` twin slash), Cavalry Charge (`Kabalyero` hoof dust + saber sweep), Sharpshooter (`Mangangaso` glint + sniper streak), and Heneral morale pulse.
3. **Audio Polish:** Wire custom SFX clips and ambient Philippine guitar/percussion music into `AudioManager` tied to the `AUDIO` tab sliders (`Master`, `SFX`, `Music`).
4. **Clean Up Obsolete API Warnings:** Replace remaining `FindFirstObjectByType` / `FindObjectsByType(..., FindObjectsSortMode.None)` calls with `FindAnyObjectByType` / `FindObjectsByType<T>()` for a zero-warning compile.
5. **Final Playtest & `v1.0.0` Release Build:** Playtest full 1v1 AI, Hotseat, 2v2, Guided Tutorial, and Sandbox flows, then bump to `1.0.0` and build into `Builds/Dangal_v1.0.0_Release/`.
