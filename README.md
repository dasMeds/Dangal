# DANGAL: Por Fuego y Diskarte

> **The battlefield is 3D. The cards are original. The strategy remains DANGAL.**

A 2.5D digital tactical tabletop board game set during the Philippine War for Independence, developed by **LIKHA STUDIO** in **Unity 6 LTS (6000.6.11f1)** with **Universal Render Pipeline (URP)** and an **Orthographic Isometric Camera**.

---

## Project Overview

**DANGAL: Por Fuego y Diskarte** transforms the physical tabletop game (*GDD & Official Player Manual V1.0*) into a digital 2.5D tabletop experience:

- **3D Hexagonal Battlefield:** 37-hex Skirmish (default), 61-hex Campaign, and 91-hex Full Campaign maps with 3D terrain elevation, animated river water, traditional *Baryo* huts with ownership flags, dense *Kasukalan* jungle canopies, *Burol* hills, and *Wasteland* transformations.
- **2D Tabletop Tokens & Card Artwork:** Clean 2D unit tokens with faction rims, HP/Attrition indicators, and a shared card presentation system.
- **Simultaneous Command & Initiative:** Secretly lock in 1 Diskarte (or Commander Signature) card and allocate 4 AP per round, then reveal and resolve in Initiative order (10 down to 1) with alternating 2 AP momentum bursts.
- **Deterministic Flat Damage:** Clean tactical math modified by terrain, weather, trenches, and unit abilities—keeping D6 rolls strictly for crossing *Ilog* rivers and initiative tie-breaks.

---

## Unity & URP Setup

- **Engine:** Unity `6000.6.11f1` (Unity 6 LTS)
- **Render Pipeline:** Universal Render Pipeline (`com.unity.render-pipelines.universal` `17.6.0`)
- **Input:** Unity Input System (`com.unity.inputsystem`)
- **UI:** uGUI + TextMeshPro

### How to Open the Project

1. Clone the repository:
   ```bash
   git clone <repository-url>
   cd Dangal
   ```
2. Open **Unity Hub** and click **Add > Add project from disk**, selecting the `Dangal` folder.
3. Open with Unity `6000.6.11f1` (or compatible Unity 6 LTS).
4. In the Unity menu bar, run **`Dangal > 1. Setup All Scenes & Assets`** if scenes need to be regenerated.
5. Open `Assets/Scenes/Boot/Boot.unity` (or `MainMenu.unity`) and press **Play**.

---

## How to Play

### Victory Conditions (8-Round Cap)
1. **Supremacy:** Destroy the enemy *Kampamento* (10 HP in 1v1; 15 HP in 2v2).
2. **Decapitation:** Eliminate the enemy's on-board *Command Unit* (5 HP).
3. **Territorial Control:** Control the most *Baryo* hexes at the end of Round 8 (Tie-breakers: fewest Attrition tokens, then highest remaining Kampamento HP).

### Anatomy of a Round
1. **Command & Weather:** Weather cards flip on Rounds 1, 3, 5, and 7. Collect `+1 Base CP + 1 CP per Baryo`. Recruit and deploy units (Light/Medium units may forward-deploy adjacent to Baryos controlled at the start of the round).
2. **Simultaneous Lock-In:** Secretly choose 1 Diskarte card (or your once-per-game Commander Signature) and plan up to 4 AP across your units (max 1 Move + 1 Attack / 2 AP per unit).
3. **Reveal & Resolve:** Cards flip simultaneously. Higher Initiative resolves its card + first 2 AP, then Lower Initiative resolves its card + first 2 AP, then players alternate their remaining 2 AP.
4. **Reset & Attrition:** Units with 2+ Attrition tokens rout. Draw 1 Diskarte card (Hand Limit 5; 7 for *Ang Ilustrado*; 4 in 2v2).

---

## Controls

| Input | Action |
|---|---|
| **Left Click** | Select unit, hex, movement destination, attack target, or deployment tile |
| **W / A / S / D** or **Arrow Keys** | Pan camera |
| **Right / Middle Mouse Drag** | Drag-pan camera |
| **Mouse Scroll Wheel** | Zoom in / out |
| **Q / E** | Rotate camera (within bounded angles) |
| **R** | Reset camera to default view |

---

## Game Modes

- **1v1 Skirmish vs AI:** 37-hex map with Easy, Normal, and Hard AI opponents.
- **Local Hotseat 1v1:** Pass-and-play simultaneous Lock-In on one machine.
- **2v2 Campaign:** 61-hex or 91-hex maps with shared CP pools and 15 HP Kampamentos.
- **Optional Playtest Rule:** Toggleable Baryo CP Income Cap (`+3 CP max` from Baryos) in Commander Selection or `GameBalanceConfig`.

---

## Directory Structure

```text
Assets/
├── Art/                # Cards, Units, Terrain, UI, Logos (placeholders documented in ASSET_INVENTORY.md)
├── Audio/              # Music, SFX, Ambient
├── Prefabs/            # HexTiles, UnitTokens, UI, Effects
├── Resources/Config/   # GameBalanceConfig ScriptableObject
├── Scenes/             # Boot, MainMenu, CommanderSelection, Battlefield, Results, Tutorial
├── ScriptableObjects/  # Configurable data definitions
├── Scripts/
│   ├── AI/             # AIController (Easy/Normal/Hard)
│   ├── Audio/          # AudioManager
│   ├── Camera/         # IsometricCameraController
│   ├── Cards/          # CardDefinitions & CardManager
│   ├── Combat/         # CombatResolver
│   ├── Commands/       # CommandPlan & Lock-In structures
│   ├── Core/           # DangalEnums, GameBalanceConfig, DangalDataRegistry
│   ├── Economy/        # EconomyManager
│   ├── Editor/         # DangalProjectSetup & BuildPipeline menu
│   ├── Gameplay/       # MatchController & VictoryManager
│   ├── Grid/           # HexCoord, HexMeshGenerator, HexTile, GridManager, HexPathfinding
│   ├── SaveSystem/     # SaveManager (JSON persistence)
│   ├── Terrain/        # TerrainManager (Trenches, Bridges, Traps, Wasteland)
│   ├── UI/             # UITheme, BattlefieldUIController, SceneControllers
│   ├── Units/          # UnitDefinition, UnitInstance, UnitTokenView, UnitManager
│   └── Weather/        # WeatherManager (5 Weather cards + URP VFX)
└── Tests/EditMode/     # Unity Test Framework unit tests
```

---

## How to Build (Windows `.exe`)

- **From Unity Editor:** Click **`Dangal > 2. Build Windows EXE`** in the top menu bar.
- **Output Location:** `Builds/Windows/Dangal.exe`

---

## Testing Instructions

1. Open **Window > General > Test Runner** in Unity.
2. Select the **EditMode** tab and click **Run All** to execute `DangalCoreTests` (hex math, 37/61/91-hex generation, Skirmish terrain distribution, Attrition rout rules, and deterministic combat modifiers).

---

## Documentation

- [ASSET_INVENTORY.md](ASSET_INVENTORY.md) — Asset tracking & Google Drive integration status
- [GAMEPLAY_RULES.md](GAMEPLAY_RULES.md) — GDD V1.0 rules & edge-case clarifications
- [TECHNICAL_ARCHITECTURE.md](TECHNICAL_ARCHITECTURE.md) — Modular system design
- [BALANCE_CHANGELOG.md](BALANCE_CHANGELOG.md) — Baseline & optional playtest configurations
- [DEVELOPMENT_LOG.md](DEVELOPMENT_LOG.md) — Milestone progress log
