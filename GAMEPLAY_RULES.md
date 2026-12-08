# GAMEPLAY RULES — DANGAL: Por Fuego y Diskarte (V1.0)

This document summarizes the authoritative V1.0 GDD rules implemented in the Unity project, including clarifications for digital edge cases.

## 1. Match Setup & Victory
- **Map Modes:**
  - **1v1 Skirmish (Default):** 37 hexes (radius 3), 6 Baryos, 4–5 Ilog tiles, balanced Kapatagan/Burol/Kasukalan.
  - **Campaign:** 61 hexes (radius 4).
  - **Full Campaign / 2v2:** 91 hexes (radius 5).
- **Starting Resources (1v1):**
  - 6 CP, 3 Diskarte cards (Hand Limit: 5; 7 for Ang Ilustrado).
  - 1 Kampamento (10 HP; 15 HP in 2v2) on opposite outer edges.
  - 1 Command Unit (5 HP, Move 2, Range 1, Damage 2) adjacent to Kampamento.
  - Initial deployment up to 6 CP adjacent to Kampamento.
- **Victory Conditions:**
  1. **Supremacy:** Destroy enemy Kampamento.
  2. **Decapitation:** Eliminate enemy Command Unit.
  3. **Territorial Control (End of Round 8):** Most controlled Baryos wins. Tie-breakers: (1) Fewest total Attrition tokens on board, (2) Highest remaining Kampamento HP.

## 2. Round Structure (8-Round Cap)
1. **Phase 1: Command & Weather**
   - Rounds 1, 3, 5, 7: Draw a Weather card (active for 2 rounds).
   - Collect Income: +1 base CP + 1 CP per controlled Baryo (optional Skirmish cap: max +3 CP from Baryos).
   - Recruit & Deploy: Light/Medium units may deploy adjacent to any Baryo controlled at the start of the round; Heavy units and Lantaka deploy adjacent to Kampamento.
2. **Phase 2: Simultaneous Lock-In**
   - Both players secretly select 1 Diskarte card (or their once-per-game Commander Signature Card) and plan their 4 AP allocation.
   - Hidden from opponent (and AI never reads unrevealed human decisions).
3. **Phase 3: Reveal & Resolution**
   - Reveal cards simultaneously; higher Initiative (10 down to 1) acts first.
   - Tie-breaker: Fewer controlled Baryos goes first; if tied, roll D6.
   - Alternating Momentum: Higher Init resolves card + spends first 2 AP → Lower Init resolves card + spends first 2 AP → Higher Init spends remaining 2 AP → Lower Init spends remaining 2 AP.
4. **Phase 4: Reset & Attrition**
   - Eliminate non-Commander units with 2+ Attrition tokens.
   - Clear temporary round effects.
   - Draw 1 Diskarte card (up to Hand Limit).
   - Advance Round (check Round 8 end).

## 3. Movement, Terrain Surcharges & Rivers
- **Per-Unit Limit:** Max 1 Move and 1 Attack per round (max 2 AP per unit per round, unless overridden by ability/card).
- **Multi-Hex Movement Surcharge Clarification:**
  - A standard Move action costs **1 AP** for up to `Move` hexes.
  - Entering **Kasukalan** (if not immune) or **muddy Kapatagan during Bagyo** or **Wasteland** adds a **+1 AP surcharge** (total 2 AP for that Move action).
  - Entering multiple surcharged hexes in a single Move action does **not** stack the surcharge multiple times; the Move action simply costs 2 AP (requiring the unit to have 2 AP available for that action).
- **Ilog (River) Crossing:**
  - Moving into an unbridged Ilog (unless immune via Makabebe Scouts, Ang Tagapamayapa passive, or Bayanihan) requires rolling **4–6 on D6** (**5–6** during Habagat).
  - On failure, the unit stops on the hex before the river and the attempted AP is consumed.
  - During **Bagyo**, unbridged Ilog hexes are impassable.
- **Baha Pushback Fallback (Ang Tagapamayapa):**
  - Flooded enemies are pushed back to their previous hex; if occupied or impassable, fallback checks the nearest valid adjacent non-enemy hex in deterministic axial ring order, or leaves the unit in place if completely surrounded.

## 4. 2v2 Team Format Configuration
- Configurable in `GameBalanceConfig` (`2v2` mode):
  - 61-hex or 91-hex map.
  - Each teammate selects a Commander, gets **3 AP/round** (6 AP/team), and has an individual Diskarte hand (Hand Limit: 4).
  - Shared CP pool, shared Kampamento (15 HP), combined Baryo count.
  - Team resolution order is configurable (`TeamInitAverage` or `HighestTeamInitFirst`, default `HighestTeamInitFirst`).
