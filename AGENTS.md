# Nexus — VRChat World (Unity 2022.3.22f1)

## Overview
**Nexus** (formerly *Ephra's Ether*) is a code-driven, dual-platform (PC + Quest) non-Euclidean VRChat world built around `Assets/FractalTraversal/`.

- **Unity Version:** `2022.3.22f1`
- **VPM / ALCOM Packages (`Packages/vpm-manifest.json`):**
  - `com.vrchat.worlds` `3.10.7` (with UdonSharp & ClientSim)
  - `com.llealloo.audiolink` `3.1.2`
  - `dev.onevr.vrworldtoolkit` `3.5.1`
  - `vrchat.jordo.easyquestswitch` `1.4.0`

## Architecture (13 Spaces)
- **Procedural World Builder:**
  - `Assets/FractalTraversal/Editor/FractalWorldBuilder.cs` (Spaces 0–7 + core logic)
  - `Assets/FractalTraversal/Editor/FractalWorldBuilder.Dimensions.cs` (Spaces 8–12 + Gallery Floor 2 Portal Hub)
  - Menu: `Tools > Fractal Traversal > Build Demo World`
  - Deletes and regenerates the root `FractalTraversalWorld` object in the active scene.
- **Spaces:**
  - **Space 0 (Main Room):** 36×36m shattered atrium, dance floor, giant head DJ booth, gallery floors (`y = 12`, `18`), 6 character-mouth archways + 5 Gallery Floor 2 portals.
  - **Space 1 (Bulb):** Mandelbulb cavern puzzle box.
  - **Space 2 (Box):** Mandelbox cavern puzzle box.
  - **Space 3 (Menger):** Menger sponge cavern puzzle box.
  - **Space 4 (Plaza):** Open plaza with looping corridor and venue booth.
  - **Space 5 (Venue):** Bigger-on-the-inside performance hall with projection screens, AudioLink-reactive fractal, and VR control totems.
  - **Space 6 (House):** Abandoned trippy house with dimensional portals (bookcase, fridge, clock, wardrobe).
  - **Space 7 (Desert):** Vast desert with hidden underground temple.
  - **Space 8 (The Cube):** 4×4 shifting cube-room maze (`CubeShift`), Sci-Fi/CyberPop textures, auto-sealing hatches, escape core.
  - **Space 9 (HexCraft):** Multiplayer synced hex-prism building world (`HexCraftWorld`, `HexTool` Pick & Wand, procedural `HexPrism.asset`).
  - **Space 10 (The Galaxy — 0-G):** Zero-gravity flight (`spaceZeroGravity[10] = true`, `FractalFlight`), central black hole (`BlackHolePull`), 24 touchable musical planets/stars (`CosmicTouch`), link to Alien Garden.
  - **Space 11 (Chemistry Lab):** Interactive bench with 4 `LabFlask`s, all 16 `LabBottle`s, `LabBurner` + 7 flame-test salt dishes + 2 `LabLoop`s, live `LabBoard` equations, recipe plaque.
  - **Space 12 (Alien Garden):** Bioluminescent meadow with 14 head-tracking eye-stalks & 18 blooming pods (`PlantReact`), 16 touchable musical spores (`CosmicTouch`), link to Galaxy.
- **Platform Switching:** `Assets/FractalTraversal/Editor/FractalPlatformMode.cs` toggles `PC_Only` vs `Quest_Only` on build target switch.
- **Editor Helpers:** `Assets/FractalTraversal/Editor/FractalEditorUtil.cs` (`AddUdonSharp<T>`, `SyncProxy`).
- **Shaders:** `Assets/FractalTraversal/Shaders/` (original 11 fractal/portal/mirror shaders + `LabLiquid.shader` + `TexSurface.shader`).

## Development Workflow (Mac -> Windows 11 RTX 4080)
1. Edit C#, UdonSharp, and shaders in this Git repo.
2. Push to Git (`origin/main`) and run `git -C C:\Projects\Nexus pull` on Windows 11.
3. Let Unity recompile UdonSharp & shaders; check the Unity Console for errors.
4. Run `Tools > Fractal Traversal > Build Demo World` in Unity.
5. Test with VRChat ClientSim (PC mode on RTX 4080; verify Quest via `Platform Mode: Quest - Android`).
