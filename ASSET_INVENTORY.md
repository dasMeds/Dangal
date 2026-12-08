# ASSET INVENTORY — DANGAL: Por Fuego y Diskarte

## Google Drive Access Status

- **Source URL:** `https://drive.google.com/drive/u/0/folders/1kUOC1Y2r_wkrILw4y-BToHx7-1LBUO50`
- **Access Status:** **UNAVAILABLE / REQUIRES SIGN-IN** (HTTP request to the shared folder redirected to `https://accounts.google.com/v3/signin/`).
- **Resolution:** Per Section 3 of the development specification, no inaccessible asset is claimed as inspected or integrated. All systems are built against a shared presentation pipeline using clearly labeled **procedural/temporary placeholder sprites and textures** so that original artwork can be dropped into `Assets/Art/` and linked in the ScriptableObject definitions without code changes.

---

## Asset Inventory Table

| # | Category | Expected Asset | Target Unity Path | Status | Notes |
|---|---|---|---|---|---|
| 1 | Logo | DANGAL: Por Fuego y Diskarte Title Logo | `Assets/Art/Logos/DangalLogo.png` | Placeholder (Procedural UI) | Replace with official transparent PNG from Drive |
| 2 | Logo | LIKHA STUDIO Branding Logo | `Assets/Art/Logos/LikhaStudioLogo.png` | Placeholder (Procedural UI) | Used in Boot / Splash sequence |
| 3 | Commander Cards (4) | Ang Supremo, Ang Heneral, Ang Ilustrado, Ang Tagapamayapa | `Assets/Art/Cards/Commanders/` | Placeholder (Generated Texture/Card Frame) | 4 Commander cards in GDD Section 5.1 |
| 4 | Diskarte Cards (12) | Pag-espiya, Ambush, Pagsalakay sa Hatinggabi, Pang-uuto, Basang Polbura, Agaw-Armas, Bayanihan, Tulong ng Baryo, Balatik, Kumakalam na Sikmura, Lason sa Balon, Alas ng Lupa | `Assets/Art/Cards/Diskarte/` | Placeholder (Generated Texture/Card Frame) | 12 Diskarte cards in GDD Section 5.3 |
| 5 | Weather Cards (5) | Maaliwalas, Bagyo, Matinding Init, Makapal na Hamog, Habagat | `Assets/Art/Cards/Weather/` | Placeholder (Generated Texture/Card Frame) | 5 Weather cards in GDD Section 5.4 |
| 6 | Unit Tokens (9 + Command + Kampamento) | Makabebe Scouts, Mga Tulisan, Mangangaso, Lantaka, Tiradores, Sandatahan, Inhinyero, Guwardiya Sibil, Kabalyero, Command Unit, Kampamento | `Assets/Art/Units/` | Placeholder (Procedural 2D Token Sprites) | Distinct class icons & speed chevrons |
| 7 | Terrain Graphics | Kapatagan, Burol, Kasukalan, Ilog, Baryo, Wasteland | `Assets/Art/Terrain/` | Procedural 3D Hex Tiles + URP Materials | 3D hex meshes with terrain-specific props |
| 8 | Backgrounds | Main Menu, Commander Select, Loading, Battlefield, Victory, Defeat, Tutorial | `Assets/Art/Backgrounds/` | 3D Diorama Scenes + URP Lighting | Stylized tropical battlefield backdrops |
| 9 | UI Graphics | Card frames, Command Dial, HUD panels, CP/AP/Attrition icons | `Assets/Art/UI/` | Placeholder (Styled uGUI Sprites) | Historical sepia/parchment/brass palette |
| 10 | Audio | Music, SFX, Ambient | `Assets/Audio/` | Procedural AudioClips (Runtime) | Synthesized historical/tactical SFX & ambience |
