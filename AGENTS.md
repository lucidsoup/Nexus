# Nexus — VRChat World (Unity 2022.3.22f1)

## Overview
**Nexus** (formerly *Ephra's Ether*) is a code-driven, dual-platform (PC + Quest) non-Euclidean VRChat world built around `Assets/FractalTraversal/`.

- **Unity Version:** `2022.3.22f1`
- **VPM / ALCOM Packages (`Packages/vpm-manifest.json`):**
  - `com.vrchat.worlds` `3.10.7` (with UdonSharp & ClientSim)
  - `com.llealloo.audiolink` `3.1.2`
  - `dev.onevr.vrworldtoolkit` `3.5.1`
  - `vrchat.jordo.easyquestswitch` `1.4.0`

## Architecture
- **Procedural World Builder:** `Assets/FractalTraversal/Editor/FractalWorldBuilder.cs`
  - Menu: `Tools > Fractal Traversal > Build Demo World`
  - Deletes and regenerates the root `FractalTraversalWorld` object in the active scene.
  - Builds 8 overlapping non-Euclidean spaces separated by stencil portals (`StencilBase = 70`):
    - **Space 0 (Main Room):** 36x36m shattered atrium, dance floor, giant head DJ booth, gallery floors, 6 character-mouth archways + non-Euclidean hallways.
    - **Space 1 (Bulb):** Mandelbulb cavern puzzle box.
    - **Space 2 (Box):** Mandelbox cavern puzzle box.
    - **Space 3 (Menger):** Menger sponge cavern puzzle box.
    - **Space 4 (Plaza):** Open plaza with looping corridor and venue booth.
    - **Space 5 (Venue):** Bigger-on-the-inside performance hall with projection screens, AudioLink-reactive fractal, and VR control totems.
    - **Space 6 (House):** Abandoned trippy house with dimensional portals (bookcase, fridge, clock, wardrobe).
    - **Space 7 (Desert):** Vast desert with hidden underground temple.
- **Platform Switching:** `Assets/FractalTraversal/Editor/FractalPlatformMode.cs`
  - Menu: `Tools > Fractal Traversal > Platform Mode: PC` / `Quest - Android`
  - Automatically runs on `IActiveBuildTargetChanged` and toggles all GameObjects named `PC_Only` (raymarched volumetric shaders) vs `Quest_Only` (pre-built `.obj` meshes in `Assets/FractalTraversal/Meshes/`).
- **Editor Helpers:** `Assets/FractalTraversal/Editor/FractalEditorUtil.cs`
  - Always use `FractalEditorUtil.AddUdonSharp<T>(go)` and `FractalEditorUtil.SyncProxy(behaviour)` when wiring UdonSharp components from Editor code.
- **Runtime Scripts:** `Assets/FractalTraversal/Scripts/` (28 UdonSharp behaviours covering portals, DJ deck/hands/faders/pads, puzzles, lab, hex crafting, flight, AudioLink live control, quality orb).
- **Shaders:** `Assets/FractalTraversal/Shaders/` (`FractalVolume.shader`, `FractalVolumeCore.cginc`, `FractalDE.cginc`, `FractalCommon.cginc`, `FractalLive.cginc`, `LiveScreen.shader`, `MeshFallback.shader`, `PortalMask.shader`, `PsySky.shader`, `PsySurface.shader`, `WarpMirror.shader`).

## Development Workflow (Mac -> Windows 11 RTX 4080)
1. Edit C#, UdonSharp, and shaders in this Git repo.
2. Push to Git and `git pull` on the Windows 11 PC (`C:\Projects\Nexus`, managed via ALCOM).
3. Wait for Unity to recompile UdonSharp & shaders; check the Unity Console for errors.
4. If `FractalWorldBuilder.cs` changed, run `Tools > Fractal Traversal > Build Demo World` in Unity.
5. Test with VRChat ClientSim (PC mode on RTX 4080; check Quest mode via `Platform Mode: Quest - Android`).
