# Nexus VRChat & Unity Guardrails

1. **Code-first scene changes:** Do NOT hand-edit `FractalTraversalWorld` YAML inside `.unity` scene files. Make structural/world changes in `Assets/FractalTraversal/Editor/FractalWorldBuilder.cs` so rebuilding via `Tools > Fractal Traversal > Build Demo World` stays deterministic.
2. **UdonSharp proxy sync:** Whenever an Editor script creates or modifies an `UdonSharpBehaviour`, use `FractalEditorUtil.AddUdonSharp<T>()` and call `FractalEditorUtil.SyncProxy(behaviour)`.
3. **Strict UdonSharp C# rules:** Runtime scripts under `Assets/FractalTraversal/Scripts/` compile through UdonSharp, not full .NET. Avoid `async/await`, `LINQ`, `try/catch`, unsupported generic collections, or unexposed Unity/System APIs. For networked state, always specify `[UdonBehaviourSyncMode(...)]`, `[UdonSynced]`, `Networking.SetOwner(...)`, and `RequestSerialization()`.
4. **Preserve PC / Quest separation:** Keep exact object names `PC_Only` and `Quest_Only` (used by `FractalPlatformMode.cs`). Keep heavy raymarched shaders (`FractalVolume.shader`) under `PC_Only` and lightweight mesh fallbacks (`MeshFallback.shader` + `.obj` meshes) under `Quest_Only`.
5. **Preserve stencil portal allocation:** Keep `StencilBase = 70` and portal stencil IDs consistent across `FractalWorldBuilder.cs`, `PortalMask.shader`, and `NexusSpaceManager.cs`.
6. **Protect `.meta` GUIDs:** Never move, rename, or delete files under `Assets/` without updating/moving their paired `.meta` file. Never edit `Library/`, `Temp/`, or VPM-managed subdirectories under `Packages/`.
7. **Windows 11 + PowerShell compatibility:** Avoid non-ASCII characters (like curly apostrophes) in paths, filenames, or scripts. When writing commands for the Windows PC, use PowerShell (`pwsh`) syntax.
