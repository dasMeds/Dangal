# BALANCE CHANGELOG — DANGAL: Por Fuego y Diskarte

## Baseline (GDD V1.0 — Default)
- **Economy:** Uncapped Baryo income (`+1 Base CP + 1 CP per controlled Baryo`).
- **Match Cap:** 8 Rounds.
- **AP:** 4 AP per player per round (max 2 AP per unit, 1 Move + 1 Attack).
- **Combat:** Deterministic Flat Damage (min 1 HP unless negated).
- **Units, Commanders, Diskarte, Weather:** Exact GDD V1.0 Master Data Table values.

## Optional Playtest Configuration: Baryo Income Cap
- **Setting:** `GameBalanceConfig.CapBaryoIncome = true`, `MaxBaryoCpPerRound = 3` (off by default).
- **Reason:** Prevents runaway economic snowballing on 37-hex Skirmish maps when one player secures 4–5 Baryos by Round 3.
- **Observed Playtest Notes:**
  - *Uncapped (Default):* Controlling 4+ Baryos yields 5+ CP/round, enabling 2+ unit recruits per turn and fast Supremacy wins by Round 5–6.
  - *Capped (+3 max from Baryos):* Keeps mid-game recruits to 1–2 units/round, making Baryos valuable for Forward Deployment and Territorial Control without invalidating early-game losses.
