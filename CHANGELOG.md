# DANGAL: Por Fuego y Diskarte — Changelog

## v1.2 — Tactical Depth, Card Variety & Pacing Rework

### 1. Diskarte Deck Expanded to 24 Unique Cards (Zero Duplicates)
- Replaced the 12-card × 2-copy deck with **24 unique Diskarte cards** (1 copy each in `CardManager`), eliminating duplicate draws and dead hands.
- **12 New Tactical Cards Added:**
  - **Bawi ng Dangal** (Init 12) — *Fast Counter:* Heal 1 HP on your Heneral and gain +1 CP immediately.
  - **Linlang** (Init 11) — *Feint:* Enemy loses 1 AP next round (3 AP instead of 4).
  - **Lihim na Daan** (Init 10) — *Secret Path:* All your units ignore River and Forest movement stops this round.
  - **Palit-Pwesto** (Init 9) — *Flank Swap:* Swap your Heneral's position with an adjacent ally to escape or set up a flank.
  - **Bugso ng Bala** (Init 4) — *Volley Fire:* All your Ranged & Cannon units deal +1 damage this round.
  - **Kuta ng Bayan** (Init 4) — *Barricade:* All your units take -1 incoming damage this round (min 1).
  - **Pilit na Martsa** (Init 3) — *Forced March:* All your units gain +1 Move this round.
  - **Sigaw ng Pagkakaisa** (Init 3) — *War Cry:* Gain +2 AP next round (6 AP total instead of 4).
  - **Tawag ng Heneral** (Init 2) — *Field Rally:* Heal 2 HP on your Heneral and +1 HP on all adjacent allies.
  - **Saksak Bayoneta** (Init 2) — *Bayonet Charge:* Friendly Melee units deal +1 damage this round.
  - **Sabayang Putok** (Init 1) — *Crossfire:* All friendly attacks deal +1 damage this round (+2 total when flanking!).
  - **Putol-Suplay** (Init 1) — *Cut Supply:* Enemy gains 0 CP from Villages at the start of next round.

### 2. Inverted Initiative vs. Power Curve
- Rebalanced Initiative so **fast cards (Init 9–12)** are sharp tactical counters/interrupts (`Pag-espiya`, `Bawi ng Dangal`, `Linlang`, `Basang Polbura`, `Lihim na Daan`, `Palit-Pwesto`, `Pang-uuto`), while **slow cards (Init 1–4)** are high-impact board-swinging plays (`Sabayang Putok`, `Putol-Suplay`, `Tawag ng Heneral`, `Saksak Bayoneta`, `Pagsalakay sa Hatinggabi`, `Tulong ng Baryo`).

### 3. New Combat & Tempo Mechanics
- **Flanking Bonus (+1 DMG):** Attacking an enemy when **2 or more** friendly units are adjacent to that target now grants **+1 Flanking Damage** in both `DamageCalculator` (forecast) and `CombatResolver` (live combat).
- **Burn Card for +1 AP:** During Lock-In, players can click any Diskarte card and press **BURN CARD (+1 AP)** (once per round) to discard an unwanted card for `+1` extra Action Point.
- **Faster First-Contact Movement:**
  - Infantry (`Heneral`, `Mangangaso`, `Tiradores`, `Sandatahan`, `Inhinyero`, `Guwardiya Sibil`) buffed from **Move 1 → Move 2**.
  - Light / Cavalry (`Macabebe Scouts`, `Mga Tulisan`, `Kabalyero`) buffed from **Move 2 → Move 3**.
  - `Lantaka` artillery remains **Move 1**.
