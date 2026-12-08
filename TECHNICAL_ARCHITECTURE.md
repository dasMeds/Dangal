# TECHNICAL ARCHITECTURE — DANGAL: Por Fuego y Diskarte

## Overview
- **Engine:** Unity 6 LTS (`6000.6.11f1`) with **Universal Render Pipeline (URP)**.
- **Presentation:** 2.5D Digital Tabletop — 3D hexagonal terrain board + Orthographic Isometric Camera + 2D Unit Tokens & Card Artwork.
- **Input:** Unity Input System (`com.unity.inputsystem`).
- **UI:** uGUI + TextMeshPro + procedural UI styling & animation.

## Modular System Architecture
All gameplay logic is decoupled into focused, single-responsibility managers under `Assets/Scripts/`:

- `Core/`: `GameStateManager`, `MatchController`, `RoundManager`, `DangalEnums`, `GameBalanceConfig` (ScriptableObject).
- `Grid/`: `HexCoord` (axial/cube math), `GridManager`, `HexTile`, `HexPathfinding`.
- `Units/`: `UnitDefinition` (ScriptableObject), `UnitInstance`, `UnitManager`, `UnitTokenView`.
- `Cards/`: `DiskarteCardDefinition`, `CommanderDefinition`, `WeatherCardDefinition`, `CardManager`, `CommanderManager`, `CardView`.
- `Combat/`: `CombatResolver`, `CombatFeedbackController`.
- `Economy/`: `EconomyManager`, `RecruitmentManager`.
- `Terrain/`: `TerrainManager` (Trenches, Bridges, Traps, Wasteland, Baryo capture).
- `Weather/`: `WeatherManager` (gameplay modifiers + 3D URP weather VFX/lighting).
- `Commands/`: `PlannedAction`, `CommandDialState`, `LockInManager`, `ResolutionExecutor`.
- `AI/`: `AIController` (Easy, Normal, Hard; strictly reads only public board state).
- `Camera/`: `IsometricCameraController` (pan, zoom, bounded rotation, focus hex/unit, reset).
- `UI/`: `UIManager`, `BattlefieldHUD`, `CardHandUI`, `RecruitmentUI`, `CommandDialUI`, `ResultsUI`.
- `Audio/`: `AudioManager` (procedural SFX/ambient synthesizer + AudioMixer volume routing).
- `SaveSystem/`: `SaveManager` (JSON match state persistence for Continue).

## Data-Driven Design
All 9 units, 4 commanders, 12 Diskarte cards, 5 Weather cards, and balance rules are defined in ScriptableObjects (and auto-populated via `DangalDataRegistry` / Editor asset generator) so both UI and gameplay read from a single source of truth.
