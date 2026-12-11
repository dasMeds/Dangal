# DANGAL: Por Fuego y Diskarte — Project Handoff (`v0.5.1-wip`)

**Studio:** LIKHA STUDIO  
**Engine:** Unity `6000.6.11f1` (Universal Render Pipeline / URP, 2.5D Isometric Orthographic Tabletop)  
**Target Platform:** Windows Standalone (`Builds/Dangal_v0.5.1_W.I.P/Dangal.exe`)  
**Base Commit:** `master` (`0fe0e56` + uncommitted `v0.5.1-wip` working tree changes)  
**EditMode Test Suite:** `19 / 19 Passed`

---

## 1. Build & Folder Conventions

- **Active Build Output:** `Builds/Dangal_v0.5.1_W.I.P/Dangal.exe`
- **Versioning Scheme:**
  - Minor updates: `0.0.X` (`isMajor: false`)
  - Major updates: `0.X.0` (`isMajor: true`)
  - New version: `X.0.0` (`isMajor: true`)
  - **Rule:** When bumping W.I.P versions, update `PlayerSettings.bundleVersion` and `buildDir` in `Assets/Scripts/Editor/DangalProjectSetup.cs` and rename the existing W.I.P folder rather than creating duplicate build folders.
- **Unity Menu Commands:**
  - `Dangal/1. Setup All Scenes & Assets` — Rebuilds scenes and populates `Assets/Resources/EnvironmentAssetCatalog.asset`.
  - `Dangal/2. Build Windows EXE` — Runs setup and builds `Dangal.exe` into `Builds/Dangal_v0.5.1_W.I.P/`.
- **CLI Verification (with Unity Editor open):**
  ```powershell
  unity recompile
  unity command test run -- --mode EditMode
  unity command editor invoke_menu --timeout 240 -- --path "Dangal/2. Build Windows EXE"
  ```

---

## 2. Scene Flow & UI Architecture

| Scene | Primary Controller | Purpose & Recent Updates |
|---|---|---|
| `Boot` | Boot loader | Initializes `DangalDataRegistry` & `DisplaySettingsManager`, loads `MainMenu`. |
| `MainMenu` | `Assets/Scripts/UI/MainMenuController.cs` | Live 3D diorama (`nearClipPlane = -25`), `64pt` **DANGAL** title (`POR FUEGO Y DISKARTE`, no studio/2.5D subtitle), high-contrast version footer, and right-side scrollable Release Feed (`70px` rows) aligned to the navigation column (`0.13..0.88`). |
| `CommanderSelection` | `Assets/Scripts/UI/CommanderSelectionController.cs` | Live 3D diorama, 4 Commander portrait cards, mode/difficulty/symmetry/Baryo selectors. |
| `Tutorial` | `Assets/Scripts/UI/TutorialSceneController.cs` | 6-tab Visual Field Manual & Integrated Guided Tutorial over live 3D diorama (updated to match current Lantaka, 10/12 Baryo Dominance, and 3-character story rules). |
| `Battlefield` | `Assets/Scripts/Gameplay/MatchController.cs`, `Assets/Scripts/UI/BattlefieldUIController.cs` | Core simultaneous-turn match, Top HUD, Weather Panel, Troop/Card Inspector (`TerrainInspectorView.cs` — clears card action buttons on troop select), full-width art-only Diskarte hand (`CardHandLayout.cs`), and non-scrolling 2-column Settings (`DisplaySettingsView.cs`) with `16pt` headers and `10×10` slider knobs. |
| `Results` | Results screen | Post-match summary & statistics. |

---

## 3. Core Gameplay, VFX & Guided Tutorial

- **Gunpowder Combat VFX** (`Assets/Scripts/Combat/CombatVFXController.cs`, `Assets/Scripts/Gameplay/MatchController.cs`):
  - **Mangangaso** (`isPrecision = true`): Fires **1 or 3** crisp precision shots with light barrel smoke.
  - **Rank-and-file gunpowder units** (`Tiradores`, `GuwardiyaSibil`, `MakabebeScouts`): Fire rapid overlapping **volleys** (`5–9` shots) with dense, slow-dissipating black-powder smoke banks.
- **3D Tabletop Card Trays** (`Assets/Scripts/Cards/TabletopCardStage3D.cs`, `Assets/Scripts/Cards/CardManager.cs`):
  - Elevated warm wood trays on both sides of the board:
    - **Left tray (`-X`):** Active **Weather Card** (top) + Shared upside-down **Draw Deck** (bottom).
    - **Right tray (`+X`):** **Player 2 Spent Pile** (top, rotated `180°` to face P2) + **Player 1 Spent Pile** (bottom).
- **Guided Tutorial ("Ang Huling Pulong")** (`Assets/Scripts/Gameplay/StoryScenarioAsset.cs`, `Assets/Scripts/Gameplay/StoryTutorialController.cs`):
  - Streamlined to a **3-character cast**: **The Supremo**, **The Recruit**, and **The Garrison Colonel** across all 7 dialogue beats.
  - All 6 spotlight coach steps updated for direct Range 2–3 Lantaka fire, Move → Attack chaining, 2-card stacking / Burn for `+1 AP`, and `10 of 12 Baryos` Dominance victory.

---

## 4. Environment, Sky, Weather & Wildlife

- **Sky & 3D Clouds** (`Assets/Scripts/Weather/WeatherEnvironmentController.cs`, `Assets/Scripts/Core/EnvironmentAssetCatalog.cs`):
  - Wired `LowPolySkyboxMat` (`Skybox/Farland Skies/Low Poly`) to `RenderSettings.skybox` with `CameraClearFlags.Skybox`.
  - Built 12 outward-wound, translucent 3D low-poly cloud clusters (`0.24–0.32` alpha) distributed across `[-30..30] × [-24..24]` with weather-reactive tinting and rolling ground shadows (`y = 0.38`, `0.30–0.38` alpha).
- **Rain & Ground Droplets** (`Assets/Scripts/Weather/WeatherManager.cs`):
  - Fixed overhead rain emitter orientation (`Quaternion.identity` + `velocityOverLifetime`) so rain spreads evenly across the full `46×42` battlefield with finer streaks (`0.022–0.038`) and intensified `Bagyo` ground droplet splashes (`560/s`).
- **Background Diorama & Birds** (`Assets/Scripts/Grid/BattlefieldEnvironmentBuilder.cs`, `Assets/Scripts/Grid/WildlifeBirdController.cs`):
  - Randomly scattered 7 settlements and 8 standalone huts with generous board clearance (`1.18×` / `1.04×` `boardRadius`), no trees inside plazas, and Baryo-style adobe stone walls + timber fences.
  - Ocean boats split into 3 anchored/floating, 2 slow-drifting (`0.035–0.04`), and 2 medium-speed (`0.08–0.09`) vessels.
  - Birds shelter during `Bagyo` and `Habagat`, and fly straight at `y = 4.8–6.2` without vertical sine-wave bobbing.

---

## 5. Changelog & Remaining Polish Toward `v1.0.0`

- **Changelog** (`Assets/StreamingAssets/changelog.json`, `Assets/Scripts/UI/ChangelogPanelView.cs`):
  - 8 repository-backed versions (`v0.1.0-wip`, `v0.1.1-wip`, `v0.1.2-wip`, `v0.2.0-wip`, `v0.3.0-wip`, `v0.4.0-wip`, `v0.5.0-wip`, `v0.5.1-wip`) with `10+` detailed items each, enlarged modal typography (`16.5f` body, `20f` header), and no external game/asset references.
- **Recommended Next Steps:**
  1. **`Matinding Init` (Intense Heat) Visuals:** Add rising heat-shimmer wisps and subtle warm amber vignette in `WeatherManager` / `WeatherEnvironmentController`.
  2. **Weapon-Specific Melee/Specialty VFX:** Distinct slash/charge/morale VFX in `CombatVFXController`.
  3. **Audio Polish:** Wire custom SFX clips and ambient Philippine guitar/percussion music into `AudioManager`.
  4. **Zero-Warning Compile:** Replace remaining obsolete `FindFirstObjectByType` / `FindObjectsByType(..., FindObjectsSortMode.None)` calls in `DisplaySettingsManager.cs`, `BattlefieldUIController.cs`, `WeatherEnvironmentController.cs`, and `DangalProjectSetup.cs`.
  5. **Commit & `v1.0.0` Release Build:** Review/commit the `v0.5.1-wip` working tree changes, playtest all modes, then bump to `1.0.0` in `Builds/Dangal_v1.0.0_Release/`.
