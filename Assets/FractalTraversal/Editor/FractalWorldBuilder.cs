// FractalWorldBuilder.cs
// Menu: Tools > Fractal Traversal > Build Demo World
// Builds the whole demo world in the open scene:
//   Space 0  Main room the atrium of a house shattered through time and
//                      space: dance floor, DJ booth in a giant empty head,
//                      gallery floors overlooking it, six character-mouth
//                      archways. Behind every mouth is a hallway with its
//                      own non-Euclidean trick.
//   Space 6  House     an old abandoned trippy house (bookcase door, fridge,
//                      clock and wardrobe that lead to other dimensions)
//   Space 7  Desert    a vast desert with a hidden temple under the sand
//   Space 1  Bulb      inside a Mandelbulb cavern: puzzle box (keys, shifting
//                      bridges, a frame that turns you around)
//   Space 2  Box       inside a Mandelbox cavern: puzzle box (endless bridge)
//   Space 3  Menger    inside a Menger cavern: puzzle box (endless stairs,
//                      a closet bigger inside, falling up)
//   Solving a room opens a gate: Bulb -> Box -> Menger -> back to Bulb.
//   Normal gravity everywhere.
//   Space 4  Plaza     open plaza: looping corridor and a small booth
//   Space 5  Venue     the booth is bigger inside: a performance hall with
//                      projection screens, an audio-reactive fractal and
//                      VR control totems
// All spaces overlap in world space. The portal system keeps them apart.
// Run it again to rebuild (it deletes the old "FractalTraversalWorld" object).

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FractalTraversal.EditorTools
{
    public static partial class FractalWorldBuilder
    {
        const string RootName = "FractalTraversalWorld";
        const int StencilBase = 70;

        // Palettes: a, b, c, d for the cosine palette. Dark and saturated.
        static readonly Vector4[][] Palettes =
        {
            new[] { new Vector4(0.22f, 0.08f, 0.32f, 1), new Vector4(0.38f, 0.30f, 0.42f, 1), new Vector4(1, 1, 1, 1), new Vector4(0.00f, 0.33f, 0.67f, 1) }, // 0 violet
            new[] { new Vector4(0.20f, 0.06f, 0.28f, 1), new Vector4(0.40f, 0.32f, 0.45f, 1), new Vector4(1, 1, 1, 1), new Vector4(0.00f, 0.10f, 0.20f, 1) }, // 1 magenta-blue
            new[] { new Vector4(0.06f, 0.16f, 0.22f, 1), new Vector4(0.30f, 0.38f, 0.40f, 1), new Vector4(1, 1, 0.5f, 1), new Vector4(0.80f, 0.90f, 0.30f, 1) }, // 2 teal-acid
            new[] { new Vector4(0.20f, 0.10f, 0.06f, 1), new Vector4(0.40f, 0.30f, 0.30f, 1), new Vector4(1, 0.7f, 0.4f, 1), new Vector4(0.00f, 0.15f, 0.20f, 1) }, // 3 ember-gold
            new[] { new Vector4(0.12f, 0.04f, 0.22f, 1), new Vector4(0.30f, 0.25f, 0.40f, 1), new Vector4(1, 1, 1, 1), new Vector4(0.30f, 0.20f, 0.20f, 1) }, // 4 dusk
            new[] { new Vector4(0.25f, 0.05f, 0.25f, 1), new Vector4(0.45f, 0.30f, 0.45f, 1), new Vector4(2, 1, 0, 1),  new Vector4(0.50f, 0.20f, 0.25f, 1) }, // 5 club
        };

        static Transform _root;
        static readonly List<NexusThreshold> _thresholds = new List<NexusThreshold>();
        static readonly List<PuzzleBox> _puzzles = new List<PuzzleBox>();
        static readonly List<SeamlessPortal> _portals = new List<SeamlessPortal>();
        static readonly List<FractalRoots> _rootsList = new List<FractalRoots>();

        // Main room: 36 x 36 m, walls centred at +-18.15. Each fractal room's
        // layout was written for a door at the old 8 x 8 m Nexus; this moves
        // it out past its archway and its 10 m hallway. Index = space id.
        const float MainHalf = 18f;
        const float HallLen = 10f;
        static readonly Vector3[] RoomOffset =
        {
            Vector3.zero,
            new Vector3(24f, 0, -8f),   // Bulb:   archway at (18.15, 0, -8), facing +x
            new Vector3(0, 0, 24f),     // Box:    archway at (0, 0, 18.15), facing +z
            new Vector3(-24f, 0, -8f),  // Menger: archway at (-18.15, 0, -8), facing -x
            Vector3.zero, Vector3.zero, Vector3.zero, Vector3.zero,
        };
        static Transform[] _proom; // puzzle roots of the fractal rooms

        // Cross-dimension arrival points (set up before the rooms are built).
        static Transform _arrHouseKitchen, _arrHouseSecret, _arrDesertOasis, _arrDesertTemple;
        static Transform _arrBulb, _arrBox, _arrMenger;

        [MenuItem("Tools/Fractal Traversal/Build Demo World", false, 0)]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Fractal Traversal", "Stop Play mode first, then run Tools > Fractal Traversal > Build Demo World.", "OK");
                return;
            }
            int made = FractalEditorUtil.EnsureProgramAssets();
            if (made < 0) return;
            if (made > 0)
            {
                EditorUtility.DisplayDialog("Fractal Traversal",
                    "UdonSharp program assets were created for " + made + " scripts.\n\nWait until Unity finishes compiling, then use Tools > Fractal Traversal > Build Demo World again.", "OK");
                return;
            }
            if (!EditorUtility.DisplayDialog("Fractal Traversal",
                "Build the demo world in the open scene?\n\nAn old 'FractalTraversalWorld' object is deleted first. Materials go to Assets/FractalTraversal/Generated.", "Build", "Cancel"))
                return;

            GameObject old = GameObject.Find(RootName);
            if (old != null) Undo.DestroyObjectImmediate(old);

            FractalEditorUtil.EnsureFolder(FractalEditorUtil.MaterialFolder);
            _thresholds.Clear();

            GameObject rootGo = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(rootGo, "Build Fractal Traversal World");
            _root = rootGo.transform;

            Transform[] spaces = new Transform[13];
            string[] names = {
                "Space0_MainRoom", "Space1_Bulb", "Space2_Box", "Space3_Menger",
                "Space4_Plaza", "Space5_Venue", "Space6_House", "Space7_Desert",
                "Space8_Cube", "Space9_HexCraft", "Space10_Galaxy", "Space11_Lab", "Space12_Garden"
            };
            for (int i = 0; i < spaces.Length; i++) spaces[i] = Child(_root, names[i], Vector3.zero);
            Transform doors = Child(_root, "Doorways", Vector3.zero);

            _puzzles.Clear();
            _ambientMusic.Clear();
            _portals.Clear();
            _rootsList.Clear();
            _djPads.Clear();
            _djFaders.Clear();
            _djDecks.Clear();

            // Main room (space 0): DJ head, dance floor, screens, lounge,
            // mirror, and a character-mouth archway for every dimension.
            BuildMainRoom(spaces[0], doors);

            // Fractal rooms: you stand inside the fractal (chamber mode). Each
            // is a puzzle box with normal gravity. Their layouts are written
            // for a door at the old small Nexus; RoomOffset moves each one out
            // to its archway in the main room.
            _proom = new Transform[8];
            _proom[1] = Child(spaces[1], "Puzzle", RoomOffset[1]);
            _proom[2] = Child(spaces[2], "Puzzle", RoomOffset[2]);
            _proom[3] = Child(spaces[3], "Puzzle", RoomOffset[3]);
            BuildChamber(spaces[1], 1, "Bulb", 0, 1, RoomOffset[1] + new Vector3(24, 4, 0), 32f, 1.3f, Vector3.zero, 0.14f, false, 1.2f, 0.004f);
            BuildChamber(spaces[2], 2, "Box", 1, 2, RoomOffset[2] + new Vector3(0, 4, 24), 230f, 10.5f, Vector3.zero, 0.45f, false, 6f, 0.004f);
            BuildChamber(spaces[3], 3, "Menger", 2, 3, RoomOffset[3] + new Vector3(-18, 4, 0), 40f, 1.75f, new Vector3(0.5f, 0.5f, 0.5f), 0.25f, true, 1f, 0.008f);
            BuildBulbPuzzle();
            BuildBoxPuzzle();
            BuildMengerPuzzle();

            // The house and the desert: frames at their archways (+z = away
            // from the main room). Arrival points first, because their doors
            // lead into each other.
            float w = MainHalf + 0.15f;
            Transform house = Child(spaces[6], "House", new Vector3(w, 0, 8));
            house.localRotation = Quaternion.LookRotation(Vector3.right);
            Transform desert = Child(spaces[7], "Desert", new Vector3(-w, 0, 8));
            desert.localRotation = Quaternion.LookRotation(Vector3.left);
            _arrHouseKitchen = Arrival(house, "Arrival_FromOasisFridge", new Vector3(9.6f, 0, 16), Vector3.left);
            _arrHouseSecret = Arrival(house, "Arrival_FromTemple", new Vector3(-5, 4, 31.6f), Vector3.back);
            _arrDesertOasis = Arrival(desert, "Arrival_FromKitchenFridge", new Vector3(-40, 0, 63.5f), Vector3.back);
            _arrDesertTemple = Arrival(desert, "Arrival_FromHouseCave", new Vector3(30, -9, 117), Vector3.forward);
            _arrBulb = Arrival(_proom[1], "Arrival_FromPainting", new Vector3(8, 0, 2.5f), Vector3.right);
            _arrBox = Arrival(_proom[2], "Arrival_FromWardrobe", new Vector3(-2, 0, 8), Vector3.forward);
            _arrMenger = Arrival(_proom[3], "Arrival_FromClock", new Vector3(-8, 0, 2.5f), Vector3.left);

            // Hallways behind the mouths. Each bends space its own way.
            BuildHall(Frame(spaces[1], "Hallway_Bulb", new Vector3(w, 0, -8), Vector3.right), 1, "Bulb", 1, 0);
            BuildHall(Frame(spaces[2], "Hallway_Box", new Vector3(0, 0, w), Vector3.forward), 2, "Box", 2, 1);
            BuildHall(Frame(spaces[3], "Hallway_Menger", new Vector3(-w, 0, -8), Vector3.left), 3, "Menger", 3, 2);
            BuildHall(Frame(spaces[4], "Hallway_Plaza", new Vector3(0, 0, -w), Vector3.back), 4, "Plaza", 4, 5);
            BuildHall(house, 6, "House", 3, 3);
            BuildHall(desert, 7, "Desert", 3, 4);

            // New dimensions, each through its own mouth in the main room.
            BuildHouse(house);
            BuildDesert(desert);
            BuildPlaza(spaces[4], doors);
            Transform totemBase;
            Transform[] totems = BuildVenue(spaces[5], out totemBase);

            // Expanded Nexus dimensions (Spaces 8..12) + Gallery Floor 2 portals.
            BuildExtraDimensions(spaces);

            // Shifting paths in the Plaza and the Venue (the fractal rooms
            // build their own, steered to puzzle islands).
            // Plaza: it can leave the floor edge and climb out over the sky.
            // x stays below 10 to keep clear of the looping corridor.
            // It starts at the end of the upside-down hallway (z = -26).
            BuildShiftingPath(spaces[4], 4, "Plaza", 4, new Vector3(0, 0.2f, -26.5f), Vector3.back, false,
                new Vector3(-60, 0.2f, -120), new Vector3(10, 30, -26.5f));
            // Venue: winds and climbs around the hall, starting inside the entrance.
            BuildShiftingPath(spaces[5], 5, "Venue", 5, new Vector3(-10, 0.2f, -22.5f), Vector3.back, false,
                new Vector3(-28, 0.2f, -57), new Vector3(8, 12, -22));

            // ---- Logic objects (not inside a space) ----
            Transform logic = Child(_root, "Logic", Vector3.zero);
            GameObject flightGo = Child(logic, "FractalFlight", Vector3.zero).gameObject;
            FractalFlight flight = FractalEditorUtil.AddUdonSharp<FractalFlight>(flightGo);
            FractalEditorUtil.SyncProxy(flight);

            GameObject managerGo = Child(logic, "NexusSpaceManager", Vector3.zero).gameObject;
            NexusSpaceManager manager = FractalEditorUtil.AddUdonSharp<NexusSpaceManager>(managerGo);
            manager.spaceRoots = new GameObject[spaces.Length];
            for (int i = 0; i < spaces.Length; i++) manager.spaceRoots[i] = spaces[i].gameObject;
            // Normal gravity everywhere except Space 10 (The Galaxy, 0-G flight).
            manager.spaceZeroGravity = new bool[spaces.Length];
            manager.spaceZeroGravity[10] = true;
            manager.startSpace = 0;
            manager.stencilBase = StencilBase;
            manager.thresholds = _thresholds.ToArray();
            manager.flight = flight;
            FractalEditorUtil.SyncProxy(manager);
            foreach (NexusThreshold t in _thresholds)
            {
                t.manager = manager;
                FractalEditorUtil.SyncProxy(t);
            }

            // All portals (looping corridor, warp frames) and puzzle rooms.
            foreach (SeamlessPortal p in Object.FindObjectsOfType<SeamlessPortal>(true))
            {
                p.manager = manager;
                FractalEditorUtil.SyncProxy(p);
            }
            foreach (PuzzleBox pb in _puzzles)
            {
                pb.manager = manager;
                FractalEditorUtil.SyncProxy(pb);
            }
            foreach (FractalRoots fr in _rootsList)
            {
                fr.manager = manager;
                FractalEditorUtil.SyncProxy(fr);
            }
            foreach (BlackHolePull bh in Object.FindObjectsOfType<BlackHolePull>(true))
            {
                bh.manager = manager;
                bh.flight = flight;
                FractalEditorUtil.SyncProxy(bh);
            }
            foreach (CosmicTouch ct in Object.FindObjectsOfType<CosmicTouch>(true))
            {
                ct.manager = manager;
                FractalEditorUtil.SyncProxy(ct);
            }

            // Live control (MIDI, totems, sync).
            GameObject liveGo = Child(logic, "FractalLiveControl", Vector3.zero).gameObject;
            FractalLiveControl live = FractalEditorUtil.AddUdonSharp<FractalLiveControl>(liveGo);
            live.totems = totems;
            live.totemParameter = new[] { 0, 3, 2, 5 };
            live.totemBase = totemBase;
            live.controlMode = 2;
            live.allowedDisplayNames = new string[0];
            FractalEditorUtil.SyncProxy(live);
            Component midi = FractalEditorUtil.AddComponentByName(liveGo, "VRC.SDK3.Midi.VRCMidiListener");
            if (midi != null)
            {
                Component backing = FractalEditorUtil.GetBackingUdon(live);
                bool ok = backing != null && FractalEditorUtil.SetMember(midi, "behaviour", backing);
                ok &= FractalEditorUtil.SetAllEnumFlags(midi, "activeEvents");
                if (!ok) Debug.LogWarning("[FractalTraversal] Check the VRC Midi Listener on Logic/FractalLiveControl: set Behaviour to its UdonBehaviour and tick all Active Events.");
            }

            // DJ booth: the pads, faders and decks obey the same performer list.
            foreach (DJPad p in _djPads) { p.live = live; FractalEditorUtil.SyncProxy(p); }
            foreach (DJFader f in _djFaders) { f.live = live; FractalEditorUtil.SyncProxy(f); }
            foreach (DJDeck d in _djDecks) { d.live = live; FractalEditorUtil.SyncProxy(d); }

            // Soundtracks for spaces 1-7 (8-12 add their own), then one player
            // that crossfades to whichever space you are in.
            string[] tracks = { null, "Twilight_Zone", "Objective", "Twilight_Zone", "Farest_Frontier", null, "Behind_The_Mirror", "Temple_Of_The_Lost" };
            for (int i = 1; i < tracks.Length; i++)
                if (tracks[i] != null) AddAmbientMusic(spaces[i], "Music_" + tracks[i], "External/Music/" + tracks[i] + ".ogg", 0.22f);
            BuildSpaceMusic(logic, manager, spaces);

            // Funhouse mirrors: random warps of your reflection.
            GameObject warpGo = Child(logic, "MirrorWarp", Vector3.zero).gameObject;
            FractalEditorUtil.SyncProxy(FractalEditorUtil.AddUdonSharp<MirrorWarp>(warpGo));

            PlaceSpawn();
            FractalPlatformMode.ApplyForActiveTarget();

            EditorSceneManager.MarkSceneDirty(rootGo.scene);
            Selection.activeGameObject = rootGo;
            Debug.Log("[FractalTraversal] Demo world built. Next: add your name to Logic/FractalLiveControl > Allowed Display Names, add AudioLink and a video player (see README), then test with ClientSim (Play).");
        }

        // ------------------------------------------------------------------
        // Space 0: Main room. A 36 x 36 m atrium, 22 m tall, where you spawn:
        //  the heart of a house shattered and pulled through time and space.
        //  No roof: the walls end in torn edges under a vortex sky, and pieces
        //  of the house drift and time-slip overhead.
        //  Centre: a giant see-through empty head; its brain is the DJ booth,
        //          with an audio-reactive fractal floating above like a thought.
        //  Walls:  six character-mouth archways, one per dimension.
        //  Floors: two galleries (12 m, 18 m) ring the room and overlook the
        //          dance floor. Spiral stairs in the north-east corner; a warp
        //          frame by the west wall jumps straight to the top floor.
        //  Also:   dance floor, 4 projection screens, lounge with seats, a
        //          funhouse mirror with an on/off button, the quality orb.
        // ------------------------------------------------------------------
        static void BuildMainRoom(Transform space, Transform doors)
        {
            Material wall = Cyber(Surface("Main_Wall", 0, 0, new Vector4(0, 1, 0, 0.25f), 0.01f), 0.9f);
            Material dance = Surface("Main_DanceFloor", 5, 0, new Vector4(1, 0, 1, 0.35f), 0.004f, 2.4f);
            Material frame = Surface("Door_Frame", 5, 0, new Vector4(0, 1, 0, 0.5f), 0.0f, 2.5f);
            const float H = 22f;
            float L = MainHalf * 2f + 0.6f;
            float w = MainHalf + 0.15f; // wall centre line

            Box(space, "Floor", new Vector3(0, -0.2f, 0), new Vector3(L, 0.4f, L), dance, true);
            Prim(PrimitiveType.Sphere, space, "VortexSky", Vector3.zero, Vector3.one * 700f, Sky("Main_Sky", 0), false);
            WallWithDoors(space, "Wall_PosX", new Vector3(w, 0, 0), true, L, H, 0.3f, new[] { -8f, 8f }, 2.2f, 3f, wall);
            WallWithDoors(space, "Wall_NegX", new Vector3(-w, 0, 0), true, L, H, 0.3f, new[] { -8f, 8f }, 2.2f, 3f, wall);
            WallWithDoors(space, "Wall_PosZ", new Vector3(0, 0, w), false, L, H, 0.3f, new[] { 0f }, 2.2f, 3f, wall);
            WallWithDoors(space, "Wall_NegZ", new Vector3(0, 0, -w), false, L, H, 0.3f, new[] { 0f }, 2.2f, 3f, wall);

            // Archways (doorways with stencil views into each dimension).
            // MouthArch faces sit directly above these lintels, so skip crown keystones here.
            Threshold(doors, "Door_Main_Bulb", new Vector3(w, 0, -8), Vector3.right, 1, 0, 1.1f, 3f, frame, false);
            Threshold(doors, "Door_Main_House", new Vector3(w, 0, 8), Vector3.right, 6, 0, 1.1f, 3f, frame, false);
            Threshold(doors, "Door_Main_Menger", new Vector3(-w, 0, -8), Vector3.left, 3, 0, 1.1f, 3f, frame, false);
            Threshold(doors, "Door_Main_Desert", new Vector3(-w, 0, 8), Vector3.left, 7, 0, 1.1f, 3f, frame, false);
            Threshold(doors, "Door_Main_Box", new Vector3(0, 0, w), Vector3.forward, 2, 0, 1.1f, 3f, frame, false);
            Threshold(doors, "Door_Main_Plaza", new Vector3(0, 0, -w), Vector3.back, 4, 0, 1.1f, 3f, frame, false);

            // Each archway is the open mouth of a whimsical character.
            Transform faces = Child(space, "MouthArchways", Vector3.zero);
            MouthArch(faces, "Mouth_Bulb", new Vector3(w, 0, -8), Vector3.left, 0);
            MouthArch(faces, "Mouth_House", new Vector3(w, 0, 8), Vector3.left, 1);
            MouthArch(faces, "Mouth_Menger", new Vector3(-w, 0, -8), Vector3.right, 2);
            MouthArch(faces, "Mouth_Desert", new Vector3(-w, 0, 8), Vector3.right, 3);
            MouthArch(faces, "Mouth_Box", new Vector3(0, 0, w), Vector3.back, 4);
            MouthArch(faces, "Mouth_Plaza", new Vector3(0, 0, -w), Vector3.forward, 5);

            BuildDJHead(space);

            // Projection screens (feed: Generated/LiveFeed render texture).
            // (Between the mouths and the spiral stairs, under the first gallery.)
            Material scr = ScreenMat("Main_Screen", LiveFeedTexture());
            float sz = MainHalf - 0.05f;
            Vector3 ss = new Vector3(8f, 4.5f, 1);
            Prim(PrimitiveType.Quad, space, "Screen_NE", new Vector3(8.2f, 7f, sz), ss, scr, false).transform.localRotation = Quaternion.LookRotation(Vector3.forward);
            Prim(PrimitiveType.Quad, space, "Screen_NW", new Vector3(-8.2f, 7f, sz), ss, scr, false).transform.localRotation = Quaternion.LookRotation(Vector3.forward);
            Prim(PrimitiveType.Quad, space, "Screen_SE", new Vector3(8.2f, 7f, -sz), ss, scr, false).transform.localRotation = Quaternion.LookRotation(Vector3.back);
            Prim(PrimitiveType.Quad, space, "Screen_SW", new Vector3(-8.2f, 7f, -sz), ss, scr, false).transform.localRotation = Quaternion.LookRotation(Vector3.back);

            BuildLounge(space);
            BuildGalleries(space, wall, H);

            // Quality orb (in the lounge): Interact cycles Low / Medium / High.
            Material orbMat = Surface("Quality_Orb", 5, 0, new Vector4(0, 1, 0, 2f), 0f, 3f);
            GameObject orb = Prim(PrimitiveType.Sphere, space, "QualityOrb", new Vector3(-11.5f, 1.2f, -16.5f), Vector3.one * 0.5f, orbMat, true);
            GameObject[] lamps = new GameObject[3];
            for (int i = 0; i < 3; i++)
                lamps[i] = Prim(PrimitiveType.Sphere, orb.transform, "Level" + i, new Vector3(-0.5f + i * 0.5f, 1.0f, 0), Vector3.one * 0.25f, orbMat, false);
            FractalQualityControl q = FractalEditorUtil.AddUdonSharp<FractalQualityControl>(orb);
            q.levelIndicators = lamps;
            q.level = 2;
            FractalEditorUtil.SyncProxy(q);

            // 432 Hz drone, heard in the Nexus and the worlds next to it.
            AudioClip drone = AssetDatabase.LoadAssetAtPath<AudioClip>(FractalEditorUtil.Root + "/Audio/Drone432.wav");
            if (drone != null)
            {
                GameObject a = Child(space, "Drone432", new Vector3(0, 2.5f, 0)).gameObject;
                AudioSource src = a.AddComponent<AudioSource>();
                src.clip = drone;
                src.loop = true;
                src.playOnAwake = true;
                src.volume = 0.25f;
                src.spatialBlend = 0f;
            }
        }

        // A PsySurface material with a solid base colour (skin, teeth, wood...).
        static Material SolidMat(string name, Color baseCol, int palette, int space, float glow, float grid = 1f)
        {
            Material m = Surface(name, palette, space, new Vector4(0, 1, 0, 0.3f), 0.004f, glow);
            m.SetColor("_BaseColor", baseCol);
            m.SetFloat("_GridScale", grid);
            EditorUtility.SetDirty(m);
            return m;
        }

        // A wall with several door holes. alongZ: the wall lies along Z at the
        // given X (else along X at the given Z). doorOffsets: door centres
        // along the wall, relative to its centre.
        static void WallWithDoors(Transform parent, string name, Vector3 centreBottom, bool alongZ, float length, float height,
                                  float thick, float[] doorOffsets, float doorW, float doorH, Material mat)
        {
            Transform w = Child(parent, name, centreBottom);
            Vector3 axis = alongZ ? Vector3.forward : Vector3.right;
            float[] d = (float[])doorOffsets.Clone();
            System.Array.Sort(d);
            float from = -length / 2f;
            for (int i = 0; i <= d.Length; i++)
            {
                float to = i < d.Length ? d[i] - doorW / 2f : length / 2f;
                float len = to - from;
                if (len > 0.01f)
                {
                    float mid = (from + to) / 2f;
                    Vector3 size = alongZ ? new Vector3(thick, height, len) : new Vector3(len, height, thick);
                    Box(w, "Side" + i, axis * mid + Vector3.up * height / 2f, size, mat, true);
                }
                if (i < d.Length)
                {
                    Vector3 top = alongZ ? new Vector3(thick, height - doorH, doorW) : new Vector3(doorW, height - doorH, thick);
                    Box(w, "Top" + i, axis * d[i] + Vector3.up * (doorH + (height - doorH) / 2f), top, mat, true);
                    from = d[i] + doorW / 2f;
                }
            }
        }

        // ------------------------------------------------------------------
        // Character-mouth archway. The doorway (2.2 x 3 m) is the open mouth
        // of a big cartoon face on the wall: skin panel, lips, teeth, a tongue
        // rolling out across the floor, eyes, brows, nose, cheeks and a style
        // extra. inward: direction into the main room.
        //  Styles: 0 googly two-eye, 1 sleepy with fangs, 2 cyclops with
        //  horns, 3 three-eyed with antennae, 4 buck-toothed with big ears,
        //  5 grinning star-eyed.
        // ------------------------------------------------------------------
        static void MouthArch(Transform parent, string name, Vector3 doorPos, Vector3 inward, int style)
        {
            Color[] skins =
            {
                new Color(0.55f, 0.15f, 0.75f), new Color(0.10f, 0.55f, 0.45f), new Color(0.85f, 0.35f, 0.10f),
                new Color(0.20f, 0.35f, 0.85f), new Color(0.80f, 0.70f, 0.10f), new Color(0.85f, 0.15f, 0.45f),
            };
            Color[] lipCols =
            {
                new Color(0.95f, 0.20f, 0.45f), new Color(0.25f, 0.05f, 0.35f), new Color(0.55f, 0.05f, 0.10f),
                new Color(0.95f, 0.55f, 0.10f), new Color(0.80f, 0.10f, 0.20f), new Color(0.35f, 0.05f, 0.55f),
            };
            Material skin = SolidMat("Face_Skin" + style, skins[style], style % 6, 0, 1.2f, 2f);
            Material lips = SolidMat("Face_Lips" + style, lipCols[style], 5, 0, 0.8f);
            Material white = SolidMat("Face_White", new Color(0.95f, 0.95f, 0.9f), 4, 0, 0.25f);
            Material black = SolidMat("Face_Black", new Color(0.01f, 0.01f, 0.02f), 5, 0, 0.6f);
            Material tongue = SolidMat("Face_Tongue", new Color(0.95f, 0.35f, 0.5f), 5, 0, 0.6f);
            Material blush = SolidMat("Face_Blush", new Color(1f, 0.45f, 0.6f), 5, 0, 0.4f);

            Transform f = Child(parent, name, doorPos);
            f.localRotation = Quaternion.LookRotation(inward, Vector3.up);
            const float z = 0.22f; // just in front of the wall face

            // Skin panel around the mouth (6 x 7.5 m), with the doorway open.
            Box(f, "SkinL", new Vector3(-2.05f, 3.75f, z), new Vector3(1.9f, 7.5f, 0.1f), skin, false);
            Box(f, "SkinR", new Vector3(2.05f, 3.75f, z), new Vector3(1.9f, 7.5f, 0.1f), skin, false);
            Box(f, "SkinTop", new Vector3(0, 5.25f, z), new Vector3(2.2f, 4.5f, 0.1f), skin, false);

            // Lips: an arched upper lip with a cupid's bow, and side lips.
            var upperLipsList = new List<Transform>();
            for (int i = 0; i < 9; i++)
            {
                float t = i / 8f;
                float x = Mathf.Lerp(-1.55f, 1.55f, t);
                float y = 3.2f + 0.35f * Mathf.Sin(Mathf.PI * t) - 0.18f * Mathf.Exp(-Mathf.Pow((t - 0.5f) / 0.08f, 2f));
                GameObject seg = Box(f, "UpperLip" + i, new Vector3(x, y, z + 0.2f), new Vector3(0.48f, 0.38f, 0.4f), lips, false);
                seg.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Cos(Mathf.PI * t) * 25f);
                upperLipsList.Add(seg.transform);
            }
            Box(f, "LipL", new Vector3(-1.35f, 1.6f, z + 0.2f), new Vector3(0.35f, 3.2f, 0.4f), lips, false);
            Box(f, "LipR", new Vector3(1.35f, 1.6f, z + 0.2f), new Vector3(0.35f, 3.2f, 0.4f), lips, false);

            // Tongue rolling out onto the floor (no collider, 4 cm high).
            GameObject tongueGo = Box(f, "Tongue", new Vector3(0, 0.02f, 1.6f), new Vector3(2.0f, 0.04f, 3.2f), tongue, false);
            GameObject tongueTipGo = Prim(PrimitiveType.Sphere, f, "TongueTip", new Vector3(0, 0.02f, 3.2f), new Vector3(2.0f, 0.04f, 1.2f), tongue, false);

            // Teeth (they hang above head height; the bottom ones sit at the sides).
            var upperTeethList = new List<Transform>();
            if (style == 4)
            {
                upperTeethList.Add(Box(f, "BuckToothL", new Vector3(-0.22f, 2.75f, z + 0.15f), new Vector3(0.4f, 0.6f, 0.15f), white, false).transform);
                upperTeethList.Add(Box(f, "BuckToothR", new Vector3(0.22f, 2.75f, z + 0.15f), new Vector3(0.4f, 0.6f, 0.15f), white, false).transform);
            }
            else
            {
                for (int i = 0; i < 6; i++)
                {
                    float x = -0.85f + i * 0.34f;
                    bool fang = style == 1 && (i == 1 || i == 4);
                    GameObject tooth = Box(f, "Tooth" + i, new Vector3(x, fang ? 2.7f : 2.88f, z + 0.15f),
                                           new Vector3(0.26f, fang ? 0.55f : 0.28f, 0.12f), white, false);
                    if (fang) tooth.transform.localRotation = Quaternion.Euler(0, 0, 45f);
                    upperTeethList.Add(tooth.transform);
                }
            }
            Box(f, "LowToothL", new Vector3(-0.95f, 0.18f, z + 0.15f), new Vector3(0.25f, 0.36f, 0.12f), white, false);
            Box(f, "LowToothR", new Vector3(0.95f, 0.18f, z + 0.15f), new Vector3(0.25f, 0.36f, 0.12f), white, false);

            // Eyes (tracked & blinking via MouthArchAnimator).
            var eyesList = new List<Transform>();
            var pupilsList = new List<Transform>();
            var pupilMaxList = new List<float>();
            var lidsList = new List<Transform>();
            var starsList = new List<Transform>();
            if (style == 2)
            {
                Eye(f, "Eye", new Vector3(0, 5.6f, z), 2.2f, new Vector3(0.1f, -0.1f, 0), white, black, eyesList, pupilsList, pupilMaxList);
            }
            else if (style == 3)
            {
                Eye(f, "EyeL", new Vector3(-1.5f, 5.2f, z), 1.0f, new Vector3(0.15f, 0.1f, 0), white, black, eyesList, pupilsList, pupilMaxList);
                Eye(f, "EyeM", new Vector3(0, 6.3f, z), 1.2f, new Vector3(-0.1f, 0.15f, 0), white, black, eyesList, pupilsList, pupilMaxList);
                Eye(f, "EyeR", new Vector3(1.5f, 5.2f, z), 1.0f, new Vector3(-0.15f, 0.1f, 0), white, black, eyesList, pupilsList, pupilMaxList);
            }
            else
            {
                bool googly = style == 0;
                Eye(f, "EyeL", new Vector3(-1.3f, 5.4f, z), googly ? 1.5f : 1.2f, googly ? new Vector3(-0.25f, 0.2f, 0) : new Vector3(0.1f, 0, 0), white, black, eyesList, pupilsList, pupilMaxList);
                Eye(f, "EyeR", new Vector3(1.3f, 5.4f, z), googly ? 1.2f : 1.2f, googly ? new Vector3(0.2f, -0.25f, 0) : new Vector3(-0.1f, 0, 0), white, black, eyesList, pupilsList, pupilMaxList);
                if (style == 1)
                {
                    // Sleepy: heavy lids over the top half of each eye.
                    lidsList.Add(Box(f, "LidL", new Vector3(-1.3f, 5.75f, z + 0.55f), new Vector3(1.35f, 0.6f, 0.2f), skin, false).transform);
                    lidsList.Add(Box(f, "LidR", new Vector3(1.3f, 5.75f, z + 0.55f), new Vector3(1.35f, 0.6f, 0.2f), skin, false).transform);
                }
                if (style == 5)
                {
                    // Star pupils: spinning crossed bars in each eye.
                    GameObject sL = Box(f, "StarL", new Vector3(-1.3f, 5.4f, z + 0.75f), new Vector3(0.7f, 0.18f, 0.05f), lips, false);
                    sL.transform.localRotation = Quaternion.Euler(0, 0, 45);
                    Box(sL.transform, "Cross", Vector3.zero, new Vector3(0.26f, 3.8f, 1.0f), lips, false);
                    starsList.Add(sL.transform);
                    GameObject sR = Box(f, "StarR", new Vector3(1.3f, 5.4f, z + 0.75f), new Vector3(0.7f, 0.18f, 0.05f), lips, false);
                    sR.transform.localRotation = Quaternion.Euler(0, 0, -45);
                    Box(sR.transform, "Cross", Vector3.zero, new Vector3(0.26f, 3.8f, 1.0f), lips, false);
                    starsList.Add(sR.transform);
                }
            }

            // Brows, nose, cheeks.
            var browsList = new List<Transform>();
            if (style != 2)
            {
                GameObject bL = Box(f, "BrowL", new Vector3(-1.3f, 6.45f, z + 0.15f), new Vector3(1.2f, 0.22f, 0.15f), black, false);
                bL.transform.localRotation = Quaternion.Euler(0, 0, style == 4 ? -12 : 10);
                GameObject bR = Box(f, "BrowR", new Vector3(1.3f, 6.45f, z + 0.15f), new Vector3(1.2f, 0.22f, 0.15f), black, false);
                bR.transform.localRotation = Quaternion.Euler(0, 0, style == 4 ? 12 : -10);
                browsList.Add(bL.transform);
                browsList.Add(bR.transform);
            }
            else
            {
                browsList.Add(Box(f, "Brow", new Vector3(0, 6.95f, z + 0.15f), new Vector3(2.4f, 0.25f, 0.15f), black, false).transform);
            }
            GameObject noseGo = Prim(PrimitiveType.Sphere, f, "Nose", new Vector3(0, 4.15f, z + 0.3f), new Vector3(0.75f, 0.6f, 0.6f), lips, false);
            var cheeksList = new List<Transform>();
            cheeksList.Add(Prim(PrimitiveType.Sphere, f, "CheekL", new Vector3(-2.2f, 3.9f, z + 0.1f), new Vector3(0.9f, 0.55f, 0.2f), blush, false).transform);
            cheeksList.Add(Prim(PrimitiveType.Sphere, f, "CheekR", new Vector3(2.2f, 3.9f, z + 0.1f), new Vector3(0.9f, 0.55f, 0.2f), blush, false).transform);

            // Extras.
            var extrasList = new List<Transform>();
            if (style == 2)
            {
                GameObject hl = Prim(PrimitiveType.Capsule, f, "HornL", new Vector3(-2.3f, 7.9f, z), new Vector3(0.45f, 0.8f, 0.45f), white, false);
                hl.transform.localRotation = Quaternion.Euler(0, 0, 25);
                GameObject hr = Prim(PrimitiveType.Capsule, f, "HornR", new Vector3(2.3f, 7.9f, z), new Vector3(0.45f, 0.8f, 0.45f), white, false);
                hr.transform.localRotation = Quaternion.Euler(0, 0, -25);
                extrasList.Add(hl.transform);
                extrasList.Add(hr.transform);
            }
            if (style == 3)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    Transform piv = Child(f, "AntennaPivot" + s, new Vector3(s * 1.1f, 7.55f, z));
                    piv.localRotation = Quaternion.Euler(0, 0, -s * 20);
                    Prim(PrimitiveType.Cylinder, piv, "Antenna" + s, new Vector3(0f, 0.9f, 0f), new Vector3(0.12f, 0.9f, 0.12f), black, false);
                    Prim(PrimitiveType.Sphere, piv, "AntennaTip" + s, new Vector3(0f, 1.85f, 0f), Vector3.one * 0.55f, lips, false);
                    extrasList.Add(piv);
                }
            }
            if (style == 4)
            {
                extrasList.Add(Prim(PrimitiveType.Sphere, f, "EarL", new Vector3(-3.4f, 5.2f, z), new Vector3(1.4f, 2.2f, 0.3f), skin, false).transform);
                extrasList.Add(Prim(PrimitiveType.Sphere, f, "EarR", new Vector3(3.4f, 5.2f, z), new Vector3(1.4f, 2.2f, 0.3f), skin, false).transform);
            }

            // Wire living face animation (eye tracking, blinking, breathing, proximity open).
            MouthArchAnimator ma = FractalEditorUtil.AddUdonSharp<MouthArchAnimator>(f.gameObject);
            ma.style = style;
            ma.phaseOffset = style * 1.37f;
            ma.detectRadius = 8.0f;
            ma.upperLips = upperLipsList.ToArray();
            ma.upperTeeth = upperTeethList.ToArray();
            ma.tongue = tongueGo.transform;
            ma.tongueTip = tongueTipGo.transform;
            ma.eyes = eyesList.ToArray();
            ma.pupils = pupilsList.ToArray();
            ma.pupilMaxOffset = pupilMaxList.ToArray();
            ma.lids = lidsList.ToArray();
            ma.stars = starsList.ToArray();
            ma.brows = browsList.ToArray();
            ma.nose = noseGo.transform;
            ma.cheeks = cheeksList.ToArray();
            ma.extras = extrasList.ToArray();
            FractalEditorUtil.SyncProxy(ma);
        }

        static void Eye(Transform face, string name, Vector3 pos, float size, Vector3 pupilOffset, Material white, Material black,
                        List<Transform> eyesList, List<Transform> pupilsList, List<float> pupilMaxList)
        {
            GameObject eye = Prim(PrimitiveType.Sphere, face, name, pos + new Vector3(0, 0, 0.15f), new Vector3(size, size, size * 0.5f), white, false);
            GameObject pupil = Prim(PrimitiveType.Sphere, face, name + "_Pupil", pos + pupilOffset * size + new Vector3(0, 0, 0.15f + size * 0.25f),
                 new Vector3(size * 0.42f, size * 0.42f, size * 0.15f), black, false);
            eyesList.Add(eye.transform);
            pupilsList.Add(pupil.transform);
            pupilMaxList.Add(size * 0.24f);
        }

        // ------------------------------------------------------------------
        // DJ head. A giant solid sculpted head rising from the dance floor.
        // Its brain is the DJ booth looking out through a panoramic forehead
        // cutout; stairs enter through a clean rear arch; its wide-open mouth
        // holds a curved tri-panel visuals screen rig driven by LiveFeed + AudioLink.
        // ------------------------------------------------------------------
        static readonly List<DJPad> _djPads = new List<DJPad>();
        static readonly List<DJFader> _djFaders = new List<DJFader>();
        static readonly List<DJDeck> _djDecks = new List<DJDeck>();

        static void BuildDJHead(Transform space)
        {
            Vector3 hc = new Vector3(0, 0, 4f); // head centre, at floor level
            Transform root = Child(space, "DJHead", hc);

            // Solid monumental sculptural shell (dark obsidian/violet + subtle glowing contour grid + sporadic cyber traces).
            Material headMat = SolidMat("Main_Head", new Color(0.045f, 0.025f, 0.085f), 5, 0, 1.65f, 0.75f);
            headMat.SetFloat("_Cyber", 0.22f);
            headMat.SetFloat("_CyberScale", 2.2f);
            headMat.SetFloat("_Cull", 2f);
            EditorUtility.SetDirty(headMat);
            Mesh mesh = HeadMesh();
            string meshPath = FractalEditorUtil.Generated + "/DJHead.asset";
            AssetDatabase.DeleteAsset(meshPath);
            AssetDatabase.CreateAsset(mesh, meshPath);
            GameObject head = new GameObject("HeadShell");
            head.transform.SetParent(root, false);
            head.AddComponent<MeshFilter>().sharedMesh = mesh;
            head.AddComponent<MeshRenderer>().sharedMaterial = headMat;
            head.AddComponent<MeshCollider>().sharedMesh = mesh;

            Material deck = SolidMat("Main_BoothDeck", new Color(0.05f, 0.02f, 0.08f), 5, 0, 1.6f, 4f);
            Material glowM = Surface("Main_BoothGlow", 5, 0, new Vector4(0, 1, 0, 3f), 0f, 4f);
            BuildDJMouthScreen(root, deck, glowM);
            BuildForeheadCutoutTrim(root, glowM);
            Material padM = SolidMat("Main_Pad", new Color(0.12f, 0.05f, 0.2f), 5, 0, 2.2f, 10f);
            Material knobM = SolidMat("Main_Knob", new Color(0.9f, 0.9f, 0.95f), 5, 0, 0.5f);

            // Brain platform (top at 4.8 m, nestled cleanly inside the solid head walls) and rear entry stairs.
            Box(root, "BrainPlatform", new Vector3(0, 4.65f, 0.25f), new Vector3(4.8f, 0.3f, 4.7f), deck, true);
            for (int i = 1; i <= 16; i++)
            {
                float top = i * 0.3f;
                Box(root, "Stair" + i, new Vector3(0, top - 0.15f, 2.5f + (16 - i + 0.5f) * 0.3f), new Vector3(1.4f, 0.3f, 0.32f), deck, true);
            }

            // Console: 3.6 x 1.0 x 1.3 m desk at the front of the platform.
            // Desk-local layout (DJ stands at +z, crowd at -z):
            //   decks at x = +-1.35, channel faders at x = +-0.85,
            //   4 x 4 pads in front, 8 effect faders behind them, crossfader
            //   nearest the DJ.
            Transform desk = Child(root, "Console", new Vector3(0, 5.8f, -1.0f));
            Box(desk, "DeskBody", new Vector3(0, -0.5f, 0), new Vector3(3.6f, 1.0f, 1.3f), deck, true);
            DJHands hands = FractalEditorUtil.AddUdonSharp<DJHands>(desk.gameObject);
            FractalEditorUtil.SyncProxy(hands);

            // Speakers: one for the pads, one per deck. 3D sound that fills the room.
            AudioSource padSpk = Speaker(desk, "PadSpeaker", null, false);
            string dj = FractalEditorUtil.Root + "/Audio/DJ/";
            string[] padClips = { "pad_kick", "pad_snare", "pad_hat", "pad_clap", "pad_stab1", "pad_stab2", "pad_stab3", "pad_stab4" };

            // 4 x 4 pads. Row 0: presets 1-4 (+ stab). Row 1: flash + drums.
            // Rows 2-3: the 8 samples.
            for (int r = 0; r < 4; r++)
            {
                for (int c = 0; c < 4; c++)
                {
                    int idx = r * 4 + c;
                    GameObject pad = Box(desk, "Pad" + idx, new Vector3(-0.225f + c * 0.15f, 0.02f, -0.55f + r * 0.15f), new Vector3(0.12f, 0.04f, 0.12f), padM, true);
                    GameObject lit = Box(pad.transform, "Glow", new Vector3(0, 0.6f, 0), new Vector3(0.9f, 0.3f, 0.9f), glowM, false);
                    DJPad p = FractalEditorUtil.AddUdonSharp<DJPad>(pad);
                    p.hands = hands;
                    p.speaker = padSpk;
                    p.glow = lit;
                    p.preset = r == 0 ? c : -1;
                    p.flash = r == 1;
                    string clip = r == 0 ? padClips[4 + c] : (r == 1 ? padClips[c] : padClips[(r - 2) * 4 + c]);
                    p.sample = AssetDatabase.LoadAssetAtPath<AudioClip>(dj + clip + ".wav");
                    FractalEditorUtil.SyncProxy(p);
                    _djPads.Add(p);
                }
            }

            // 8 effect faders: the 8 live visual parameters (Power, Morph,
            // Glow, Hue, Zoom, Twist, Audio gain, Screen warp).
            for (int k = 0; k < 8; k++)
                Fader(desk, "FX" + k, new Vector3(-0.6f + k * 0.17f, 0.01f, 0.2f), 0.4f, false, hands, k, knobM, padM);

            // Decks, channel faders, crossfader.
            DJFader chA = Fader(desk, "ChannelA", new Vector3(-0.85f, 0.01f, 0.2f), 0.4f, false, hands, -1, knobM, padM);
            DJFader chB = Fader(desk, "ChannelB", new Vector3(0.85f, 0.01f, 0.2f), 0.4f, false, hands, -1, knobM, padM);
            DJFader xf = Fader(desk, "Crossfader", new Vector3(0, 0.01f, 0.55f), 0.6f, true, hands, -1, knobM, padM);
            xf.value = 0.5f;
            FractalEditorUtil.SyncProxy(xf);
            DJDeck a = Deck(desk, "DeckA", new Vector3(-1.35f, 0, 0f), 0, AssetDatabase.LoadAssetAtPath<AudioClip>(dj + "deckA_loop.wav"), hands, chA, xf, deck, glowM, padM);
            DJDeck b = Deck(desk, "DeckB", new Vector3(1.35f, 0, 0f), 1, AssetDatabase.LoadAssetAtPath<AudioClip>(dj + "deckB_loop.wav"), hands, chB, xf, deck, glowM, padM);
            foreach (DJFader fd in new[] { chA, chB, xf })
            {
                fd.decks = new[] { a, b };
                FractalEditorUtil.SyncProxy(fd);
            }

            // The thought above the head: an audio-reactive Mandelbulb.
            Transform pc = Child(root, "PC_Only", Vector3.zero);
            Transform quest = Child(root, "Quest_Only", Vector3.zero);
            Material bulb = Volume("Main_Thought_Volume", 0, 5, Vector3.zero, 2.8f, 1.25f, false, 0.0f);
            bulb.SetFloat("_AudioGain", 1.5f);
            EditorUtility.SetDirty(bulb);
            Prim(PrimitiveType.Cube, pc, "Thought_FractalVolume", new Vector3(0, 10.8f, 0), Vector3.one * 6f, bulb, false);
            GameObject meshAsset = AssetDatabase.LoadAssetAtPath<GameObject>(FractalEditorUtil.Root + "/Meshes/Mandelbulb.obj");
            if (meshAsset != null)
            {
                GameObject m = (GameObject)PrefabUtility.InstantiatePrefab(meshAsset, quest);
                m.name = "Thought_FractalMesh";
                m.transform.localPosition = new Vector3(0, 10.8f, 0);
                m.transform.localScale = Vector3.one * (2.6f / 1.2f);
                Material mm = MeshMat("Main_Thought_Mesh", 5);
                foreach (Renderer r in m.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = mm;
            }
        }

        static AudioSource Speaker(Transform parent, string name, AudioClip clip, bool loop)
        {
            GameObject g = Child(parent, name, new Vector3(0, 1.5f, 0)).gameObject;
            AudioSource s = g.AddComponent<AudioSource>();
            s.clip = clip;
            s.loop = loop;
            s.playOnAwake = false;
            s.spatialBlend = 1f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 8f;
            s.maxDistance = 60f;
            s.volume = 0.8f;
            return s;
        }

        // A fader: a thin track box (local Z = travel) with a knob on it.
        static DJFader Fader(Transform desk, string name, Vector3 pos, float length, bool sideways, DJHands hands, int liveParam,
                             Material knobM, Material trackM)
        {
            GameObject track = Box(desk, name, pos, new Vector3(0.04f, 0.02f, length), trackM, true);
            if (sideways) track.transform.localRotation = Quaternion.Euler(0, 90, 0);
            // The knob is a child of the scaled track; undo the scale.
            GameObject knob = Box(track.transform, "Knob", new Vector3(0, 1.5f, 0), new Vector3(0.07f / 0.04f, 0.04f / 0.02f, 0.05f / length), knobM, false);
            DJFader f = FractalEditorUtil.AddUdonSharp<DJFader>(track);
            f.hands = hands;
            f.liveParam = liveParam;
            f.knob = knob.transform;
            f.value = 0.75f;
            FractalEditorUtil.SyncProxy(f);
            _djFaders.Add(f);
            return f;
        }

        static DJDeck Deck(Transform desk, string name, Vector3 pos, int side, AudioClip clip, DJHands hands, DJFader channel, DJFader cross,
                           Material deckM, Material glowM, Material padM)
        {
            Transform d = Child(desk, name, pos);
            Box(d, "Base", new Vector3(0, 0.01f, 0), new Vector3(0.8f, 0.02f, 0.9f), deckM, false);
            // Platter: a flat cylinder (2 m tall primitive -> 0.03 m), with a marker.
            GameObject platter = Prim(PrimitiveType.Cylinder, d, "Platter", new Vector3(0, 0.035f, -0.05f), new Vector3(0.66f, 0.015f, 0.66f), padM, false);
            Box(platter.transform, "Marker", new Vector3(0, 1.2f, 0.35f), new Vector3(0.05f, 0.5f, 0.3f), glowM, false);
            GameObject button = Box(d, "PlayButton", new Vector3(-0.28f, 0.035f, 0.36f), new Vector3(0.1f, 0.04f, 0.1f), padM, true);
            GameObject light = Box(button.transform, "PlayLight", new Vector3(0, 0.6f, 0), new Vector3(0.9f, 0.3f, 0.9f), glowM, false);
            light.SetActive(false);
            DJDeck deck = FractalEditorUtil.AddUdonSharp<DJDeck>(button);
            deck.hands = hands;
            deck.speaker = Speaker(d, "Speaker", clip, true);
            deck.platter = platter.transform;
            deck.playButton = button.transform;
            deck.playLight = light;
            deck.channelFader = channel;
            deck.crossfader = cross;
            deck.side = side;
            FractalEditorUtil.SyncProxy(deck);
            _djDecks.Add(deck);
            return deck;
        }

        // Giant open mouth cavity holding a curved tri-panel visuals screen rig
        // (Center main widescreen + Left & Right angled wing screens nestled cleanly
        // inside the solid jaw cutout, driven by LiveFeedTexture + AudioLink + DJ FX).
        static void BuildDJMouthScreen(Transform root, Material backMat, Material lipMat)
        {
            Transform mouth = Child(root, "MouthVisualScreens", Vector3.zero);
            const float yMin = 1.38f;
            const float yMax = 4.42f;

            // Main center visuals screen (LiveFeed + AudioLink)
            Material centerScr = ScreenMat("DJ_MouthScreen", LiveFeedTexture());
            centerScr.SetFloat("_AudioGain", 1.9f);
            centerScr.SetFloat("_VideoGain", 1.30f);
            centerScr.SetFloat("_EdgeFade", 0.02f);
            centerScr.SetFloat("_Warp", 0.14f);
            centerScr.SetFloat("_Cull", 0f);
            EditorUtility.SetDirty(centerScr);

            // Wing screens (synchronized LiveFeed + boosted AudioLink hue/warp contrast)
            Material wingScr = ScreenMat("DJ_MouthScreen_Wings", LiveFeedTexture());
            SetPalette(wingScr, 4);
            wingScr.SetFloat("_AudioGain", 2.25f);
            wingScr.SetFloat("_VideoGain", 1.15f);
            wingScr.SetFloat("_EdgeFade", 0.028f);
            wingScr.SetFloat("_Warp", 0.24f);
            wingScr.SetFloat("_Cull", 0f);
            EditorUtility.SetDirty(wingScr);

            // Center curved screen (follows the solid jaw contour, recessed 0.34 m inside mouth)
            CreateHeadCurvedPanel(mouth, "Screen_Center", "DJMouthScreen", -0.45f, 0.45f, yMin + 0.06f, yMax - 0.06f, 0.34f, 20, 8, centerScr);

            // Flanking Left & Right wing screens tucked neatly into the corners of the mouth
            CreateHeadCurvedPanel(mouth, "Screen_Left",  "DJMouthScreenL", -0.87f, -0.49f, yMin + 0.16f, yMax - 0.16f, 0.30f, 10, 8, wingScr);
            CreateHeadCurvedPanel(mouth, "Screen_Right", "DJMouthScreenR",  0.49f,  0.87f, yMin + 0.16f, yMax - 0.16f, 0.30f, 10, 8, wingScr);

            // Dark recessed mouth cavity wall behind all 3 screens so no interior light leaks out
            CreateHeadCurvedPanel(mouth, "MouthCavityBack", "DJMouthBack", -0.94f, 0.94f, yMin - 0.14f, yMax + 0.14f, 0.56f, 28, 6, backMat);

            // Sculpted glowing upper & lower lip bezels + cheek mullions cradling the screens
            const int segs = 22;
            const float lipMaxA = 0.93f;
            for (int i = 0; i < segs; i++)
            {
                float a0 = Mathf.Lerp(-lipMaxA, lipMaxA, i / (float)segs);
                float a1 = Mathf.Lerp(-lipMaxA, lipMaxA, (i + 1) / (float)segs);
                float am = (a0 + a1) * 0.5f;
                float arch = 0.10f * Mathf.Cos(am * 1.6f);

                PlaceTrimSegment(mouth, "LipTop_" + i,
                    HeadPointOffset(4.56f + arch * 0.4f, a0, -0.04f),
                    HeadPointOffset(4.56f + arch * 0.4f, a1, -0.04f),
                    0.16f, 0.16f, lipMat);

                PlaceTrimSegment(mouth, "LipBot_" + i,
                    HeadPointOffset(1.24f - arch * 0.4f, a0, -0.04f),
                    HeadPointOffset(1.24f - arch * 0.4f, a1, -0.04f),
                    0.16f, 0.18f, lipMat);
            }

            // Sleek vertical glowing mullions separating Center from Left/Right wing screens & mouth corners
            float[] mullions = { -lipMaxA, -0.47f, 0.47f, lipMaxA };
            for (int m = 0; m < mullions.Length; m++)
            {
                float a = mullions[m];
                float inset = (m == 0 || m == mullions.Length - 1) ? -0.02f : 0.30f;
                PlaceTrimSegment(mouth, "MouthMullion_" + m,
                    HeadPointOffset(1.28f, a, inset),
                    HeadPointOffset(4.52f, a, inset),
                    0.12f, 0.12f, lipMat);
            }
        }

        // Glowing curved frame tracing the panoramic forehead DJ booth cutout.
        static void BuildForeheadCutoutTrim(Transform root, Material trimMat)
        {
            Transform trim = Child(root, "ForeheadCutoutTrim", Vector3.zero);
            const float yBot = 5.75f;
            const float yTop = 8.05f;
            const float maxA = 0.78f;
            const int segs = 18;

            for (int i = 0; i < segs; i++)
            {
                float a0 = Mathf.Lerp(-maxA, maxA, i / (float)segs);
                float a1 = Mathf.Lerp(-maxA, maxA, (i + 1) / (float)segs);
                PlaceTrimSegment(trim, "BrowSill_" + i,
                    HeadPointOffset(yBot, a0, 0.02f),
                    HeadPointOffset(yBot, a1, 0.02f),
                    0.14f, 0.14f, trimMat);
                PlaceTrimSegment(trim, "ForeheadArch_" + i,
                    HeadPointOffset(yTop, a0, 0.02f),
                    HeadPointOffset(yTop, a1, 0.02f),
                    0.14f, 0.14f, trimMat);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                float a = side * maxA;
                const int vSegs = 8;
                for (int j = 0; j < vSegs; j++)
                {
                    float y0 = Mathf.Lerp(yBot, yTop, j / (float)vSegs);
                    float y1 = Mathf.Lerp(yBot, yTop, (j + 1) / (float)vSegs);
                    PlaceTrimSegment(trim, (side < 0 ? "TempleL_" : "TempleR_") + j,
                        HeadPointOffset(y0, a, 0.02f),
                        HeadPointOffset(y1, a, 0.02f),
                        0.14f, 0.14f, trimMat);
                }
            }
        }

        static void PlaceTrimSegment(Transform parent, string name, Vector3 a, Vector3 b, float width, float height, Material mat)
        {
            Vector3 diff = b - a;
            float len = diff.magnitude;
            if (len < 0.001f) return;
            GameObject seg = Box(parent, name, (a + b) * 0.5f, new Vector3(width, height, len + 0.03f), mat, false);
            Vector3 up = Mathf.Abs(Vector3.Dot(diff.normalized, Vector3.up)) > 0.95f ? Vector3.forward : Vector3.up;
            seg.transform.localRotation = Quaternion.LookRotation(diff.normalized, up);
        }

        // Builds a curved screen/backing mesh conforming cleanly to the head's mouth curvature.
        static void CreateHeadCurvedPanel(Transform parent, string goName, string assetName,
                                          float aMin, float aMax, float yMin, float yMax, float inset,
                                          int cols, int rows, Material mat)
        {
            List<Vector3> verts = new List<Vector3>((cols + 1) * (rows + 1));
            List<Vector2> uvs = new List<Vector2>((cols + 1) * (rows + 1));
            List<int> tris = new List<int>(cols * rows * 6);

            for (int r = 0; r <= rows; r++)
            {
                float v = r / (float)rows;
                float y = Mathf.Lerp(yMin, yMax, v);
                for (int c = 0; c <= cols; c++)
                {
                    float u = c / (float)cols;
                    float a = Mathf.Lerp(aMin, aMax, u);
                    verts.Add(HeadPointOffset(y, a, inset));
                    uvs.Add(new Vector2(u, v));
                }
            }

            int stride = cols + 1;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    int i00 = r * stride + c;
                    int i10 = i00 + 1;
                    int i01 = i00 + stride;
                    int i11 = i01 + 1;
                    // Outward winding facing -Z (toward dance floor)
                    tris.Add(i00); tris.Add(i01); tris.Add(i11);
                    tris.Add(i00); tris.Add(i11); tris.Add(i10);
                }
            }

            Mesh m = new Mesh { name = assetName };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();

            string assetPath = FractalEditorUtil.Generated + "/" + assetName + ".asset";
            AssetDatabase.DeleteAsset(assetPath);
            AssetDatabase.CreateAsset(m, assetPath);

            GameObject go = new GameObject(goName);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        // Solid thick-walled sculpted DJ head mesh (outer shell + inner booth shell +
        // stitched bevel thickness around the forehead cutout, open mouth, and rear
        // stair entry, plus a closed crown dome cap).
        static Mesh HeadMesh()
        {
            List<Vector3> v = new List<Vector3>();
            List<int> tri = new List<int>();
            const int segA = 64;
            const int segY = 44;
            const float yMin = 0.0f;
            const float yMax = 9.08f;
            const float wallThick = 0.26f;

            bool[,] solid = new bool[segY, segA];
            for (int j = 0; j < segY; j++)
            {
                float ym = Mathf.Lerp(yMin, yMax, (j + 0.5f) / segY);
                for (int i = 0; i < segA; i++)
                {
                    float am = (i + 0.5f) * Mathf.PI * 2f / segA;
                    solid[j, i] = !HeadGap(ym, am);
                }
            }

            for (int j = 0; j < segY; j++)
            {
                float y0 = Mathf.Lerp(yMin, yMax, j / (float)segY);
                float y1 = Mathf.Lerp(yMin, yMax, (j + 1) / (float)segY);
                for (int i = 0; i < segA; i++)
                {
                    if (!solid[j, i]) continue;

                    float a0 = i * Mathf.PI * 2f / segA;
                    float a1 = (i + 1) * Mathf.PI * 2f / segA;

                    Vector3 o00 = HeadPoint(y0, a0);
                    Vector3 o10 = HeadPoint(y0, a1);
                    Vector3 o11 = HeadPoint(y1, a1);
                    Vector3 o01 = HeadPoint(y1, a0);

                    Vector3 n00 = HeadPointOffset(y0, a0, wallThick);
                    Vector3 n10 = HeadPointOffset(y0, a1, wallThick);
                    Vector3 n11 = HeadPointOffset(y1, a1, wallThick);
                    Vector3 n01 = HeadPointOffset(y1, a0, wallThick);

                    // Outer sculpted surface (faces outward)
                    Quad(v, tri, o00, o01, o11, o10);
                    // Inner booth wall surface (faces inward)
                    Quad(v, tri, n00, n10, n11, n01);

                    // Stitch thick bevel rims wherever an adjacent cell is a cutout
                    int iPrev = (i - 1 + segA) % segA;
                    int iNext = (i + 1) % segA;
                    if (!solid[j, iPrev]) Quad(v, tri, o00, n00, n01, o01); // edge facing -a into hole
                    if (!solid[j, iNext]) Quad(v, tri, o10, o11, n11, n10); // edge facing +a into hole
                    if (j > 0 && !solid[j - 1, i]) Quad(v, tri, o00, o10, n10, n00); // top of cutout (faces -Y)
                    if (j < segY - 1 && !solid[j + 1, i]) Quad(v, tri, o01, n01, n11, o11); // bottom sill of cutout (faces +Y)
                }
            }

            // Closed solid crown dome cap at top of head (outer + inner)
            Vector3 apexOut = new Vector3(0f, 9.20f, 0f);
            Vector3 apexIn = new Vector3(0f, 9.20f - wallThick, 0f);
            for (int i = 0; i < segA; i++)
            {
                float a0 = i * Mathf.PI * 2f / segA;
                float a1 = (i + 1) * Mathf.PI * 2f / segA;
                Vector3 o0 = HeadPoint(yMax, a0);
                Vector3 o1 = HeadPoint(yMax, a1);
                Vector3 n0 = HeadPointOffset(yMax, a0, wallThick);
                Vector3 n1 = HeadPointOffset(yMax, a1, wallThick);
                int idx = v.Count;
                v.Add(o0); v.Add(apexOut); v.Add(o1);
                tri.Add(idx); tri.Add(idx + 1); tri.Add(idx + 2);
                int idxIn = v.Count;
                v.Add(n0); v.Add(n1); v.Add(apexIn);
                tri.Add(idxIn); tri.Add(idxIn + 1); tri.Add(idxIn + 2);
            }

            Mesh m = new Mesh { name = "DJHead" };
            m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v);
            m.SetTriangles(tri, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        static void Quad(List<Vector3> v, List<int> tri, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int n = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            tri.Add(n); tri.Add(n + 1); tri.Add(n + 2);
            tri.Add(n); tri.Add(n + 2); tri.Add(n + 3);
        }

        // Angle 0 = facing -Z (the face). Positive angle turns toward +X.
        static bool HeadGap(float y, float a)
        {
            float s = Mathf.DeltaAngle(0f, a * Mathf.Rad2Deg) * Mathf.Deg2Rad; // -pi..pi
            if (Mathf.Abs(s) < 0.92f && y > 1.25f && y < 4.55f) return true; // wide open mouth holding visual screens
            if (Mathf.Abs(s) < 0.78f && y > 5.75f && y < 8.05f) return true; // panoramic forehead DJ booth cutout
            if (Mathf.Abs(s) > Mathf.PI - 0.50f && y > 3.55f && y < 7.25f) return true; // rear stair doorway into booth
            return false;
        }

        static Vector3 HeadPointOffset(float y, float a, float inset)
        {
            Vector3 p = HeadPoint(y, a);
            Vector2 horiz = new Vector2(p.x, p.z);
            float r = horiz.magnitude;
            if (r < 0.001f) return p;
            float nr = Mathf.Max(0.15f, r - inset);
            horiz = horiz * (nr / r);
            return new Vector3(horiz.x, p.y, horiz.y);
        }

        static Vector3 HeadPoint(float y, float a)
        {
            float s = Mathf.DeltaAngle(0f, a * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Sin(a), 0, -Mathf.Cos(a));

            // Cranium ellipsoid (y up to 9.2 m)
            float e = (y - 5.6f) / 3.6f;
            float ell = Mathf.Sqrt(Mathf.Max(0f, 1f - e * e));
            float sx = Mathf.Sin(a) / 3.25f, cz = Mathf.Cos(a) / 3.75f;
            float cranium = ell / Mathf.Sqrt(sx * sx + cz * cz);

            // Broad solid jaw & plinth base (y = 0..4.5 m) so the solid head firmly cradles the mouth screens
            float jawSx = Mathf.Sin(a) / 3.15f, jawCz = Mathf.Cos(a) / 3.45f;
            float jaw = 1f / Mathf.Sqrt(jawSx * jawSx + jawCz * jawCz);
            float front = Mathf.Max(0f, Mathf.Cos(a));
            float baseFlare = Mathf.Max(0f, 0.65f - y) * 0.45f;
            float lower = jaw * (0.86f + 0.14f * front) + baseFlare;

            float blend = Mathf.Clamp01((y - 2.2f) / 2.2f);
            float r = y < 2.2f ? lower : Mathf.Lerp(lower, Mathf.Max(lower * 0.92f, cranium), blend);
            if (y > 4.4f) r = cranium;

            // Sculpted facial landmarks: nose bridge (between mouth & forehead cutout), cheekbones, brow rims, ears
            r += 0.65f * Mathf.Exp(-Mathf.Pow(s / 0.18f, 2f)) * Mathf.Exp(-Mathf.Pow((y - 5.15f) / 0.38f, 2f));
            r += 0.28f * Mathf.Exp(-Mathf.Pow((Mathf.Abs(s) - 0.62f) / 0.28f, 2f)) * Mathf.Exp(-Mathf.Pow((y - 4.95f) / 0.45f, 2f));
            r += 0.25f * front * front * Mathf.Exp(-Mathf.Pow((y - 5.72f) / 0.20f, 2f));
            r += 0.22f * front * front * Mathf.Exp(-Mathf.Pow((y - 8.10f) / 0.24f, 2f));
            r += 0.55f * Mathf.Exp(-Mathf.Pow((Mathf.Abs(s) - 1.57f) / 0.20f, 2f)) * Mathf.Exp(-Mathf.Pow((y - 5.75f) / 0.65f, 2f));
            return dir * r + Vector3.up * y;
        }

        // Lounge in the south-west corner: seats you can sit on (VRC
        // stations), a table with a lamp, and a mirror with an on/off button.
        static void BuildLounge(Transform space)
        {
            Material sofa = SolidMat("Main_Sofa", new Color(0.25f, 0.06f, 0.35f), 5, 0, 0.8f, 3f);
            Material wood = SolidMat("Main_Table", new Color(0.12f, 0.06f, 0.03f), 3, 0, 0.6f);
            Material lamp = Surface("Main_Lamp", 5, 0, new Vector4(0, 1, 0, 2f), 0f, 4f);
            float c = -MainHalf;
            Transform lg = Child(space, "Lounge", Vector3.zero);

            // Seats along the south wall (face +Z) and the west wall (face +X).
            for (int i = 0; i < 4; i++)
            {
                GameObject seat = Box(lg, "SeatS" + i, new Vector3(c + 2.2f + i * 1.25f, 0.225f, c + 1.0f), new Vector3(1.2f, 0.45f, 1.0f), sofa, true);
                FractalEditorUtil.AddComponentByName(seat, "VRC.SDK3.Components.VRCStation");
            }
            Box(lg, "BackS", new Vector3(c + 4.1f, 0.9f, c + 0.4f), new Vector3(5.1f, 0.9f, 0.25f), sofa, true);
            for (int i = 0; i < 3; i++)
            {
                GameObject seat = Box(lg, "SeatW" + i, new Vector3(c + 1.0f, 0.225f, c + 3.2f + i * 1.25f), new Vector3(1.0f, 0.45f, 1.2f), sofa, true);
                seat.transform.localRotation = Quaternion.LookRotation(Vector3.right);
                FractalEditorUtil.AddComponentByName(seat, "VRC.SDK3.Components.VRCStation");
            }
            Box(lg, "BackW", new Vector3(c + 0.4f, 0.9f, c + 4.45f), new Vector3(0.25f, 0.9f, 3.9f), sofa, true);
            Box(lg, "Table", new Vector3(c + 4.0f, 0.2f, c + 3.6f), new Vector3(2.2f, 0.4f, 1.4f), wood, true);
            Prim(PrimitiveType.Sphere, lg, "Lamp", new Vector3(c + 4.0f, 0.7f, c + 3.6f), Vector3.one * 0.5f, lamp, false);

            // Mirror on the west wall, off by default. The button turns it on/off.
            GameObject mirror = Prim(PrimitiveType.Quad, lg, "Mirror", new Vector3(c + 0.06f, 3.0f, c + 4.45f), new Vector3(3.8f, 2.6f, 1), null, false);
            mirror.transform.localRotation = Quaternion.LookRotation(Vector3.left);
            mirror.GetComponent<Renderer>().sharedMaterial = WarpMirrorMat("Main_Mirror", 0);
            if (FractalEditorUtil.AddComponentByName(mirror, "VRC.SDK3.Components.VRCMirrorReflection") == null)
                Debug.LogWarning("[FractalTraversal] Could not add the VRC Mirror Reflection component. Add it to Lounge/Mirror by hand.");
            mirror.SetActive(false);
            GameObject button = Box(lg, "MirrorButton", new Vector3(c + 0.12f, 1.4f, c + 7.0f), new Vector3(0.12f, 0.3f, 0.3f), lamp, true);
            MechSwitch sw = FractalEditorUtil.AddUdonSharp<MechSwitch>(button);
            sw.toggleObjects = new[] { mirror };
            FractalEditorUtil.SyncProxy(sw);
        }

        // ------------------------------------------------------------------
        // Main room galleries. Two floors (y 12 and 18), 3 m deep, ring the
        // atrium and overlook the dance floor. The north-east corner is the
        // stairwell: a spiral stair (6 m per turn) that reaches both floors
        // facing west. The top floor is breaking up: its rail is in pieces
        // and bits of it drift off. The walls end in torn edges and the rest
        // of the house drifts overhead.
        // ------------------------------------------------------------------
        static void BuildGalleries(Transform space, Material wall, float wallHeight)
        {
            Material floorM = SolidMat("Main_GalleryFloor", new Color(0.12f, 0.05f, 0.08f), 5, 0, 1.6f, 2f);
            Material rail = Surface("Main_Rail", 5, 0, new Vector4(0, 1, 0, 1.5f), 0f, 3.5f);
            Material stair = Cyber(SolidMat("Main_Stair", new Color(0.10f, 0.04f, 0.10f), 5, 0, 2.2f, 4f), 0.7f);
            ShardMats sm = MakeShardMats("Main", 0);
            Mats wm = PuzzleMats("MainShortcut", 5, 0);
            Transform g = Child(space, "Galleries", Vector3.zero);

            float[] levels = { 12f, 18f };
            for (int f = 0; f < levels.Length; f++)
            {
                float y = levels[f];
                Transform fl = Child(g, "Floor" + (f + 2), new Vector3(0, y, 0));
                // Strips (x, z ranges). The NE corner (x, z > 12) is the stairwell.
                Box(fl, "North", new Vector3(-3f, -0.15f, 16.5f), new Vector3(30f, 0.3f, 3f), floorM, true);
                Box(fl, "East", new Vector3(16.5f, -0.15f, -1.5f), new Vector3(3f, 0.3f, 27f), floorM, true);
                Box(fl, "South", new Vector3(0, -0.15f, -16.5f), new Vector3(36f, 0.3f, 3f), floorM, true);
                Box(fl, "West", new Vector3(-16.5f, -0.15f, 0f), new Vector3(3f, 0.3f, 30f), floorM, true);
                Box(fl, "StairLanding", new Vector3(11.7f, -0.15f, 15.25f), new Vector3(1.4f, 0.3f, 1.3f), floorM, true);

                // Rails: inner edges and the stairwell edges. (x0, z0) -> (x1, z1).
                Vector4[] rails =
                {
                    new Vector4(-15f, -15f, 15f, -15f), // south edge
                    new Vector4(-15f, -15f, -15f, 15f), // west edge
                    new Vector4(-15f, 15f, 11f, 15f),   // north edge, up to the landing
                    new Vector4(15f, -15f, 15f, 12f),   // east edge
                    new Vector4(15f, 12f, 18f, 12f),    // stairwell, south side
                    new Vector4(12f, 15.9f, 12f, 18f),  // stairwell, west side
                };
                for (int r = 0; r < rails.Length; r++)
                    Railing(fl, "Rail" + r, new Vector3(rails[r].x, 0, rails[r].y), new Vector3(rails[r].z, 0, rails[r].w), rail, f == 1, r * 7 + f);

                // Furniture: floor 2 is a parlour, floor 3 an attic of clocks
                // and doors to nowhere.
                for (int i = 0; i < 6; i++)
                {
                    float t = -12f + i * 4.8f;
                    if (f == 0)
                    {
                        Transform chair = HouseShard(fl, "Chair" + i, 4, new Vector3(t, 0, -17.2f), Quaternion.Euler(0, 0, 0), sm);
                        chair.localScale = Vector3.one * 1.3f;
                        HouseShard(fl, "PictureS" + i, 6, new Vector3(t + 2f, 1.8f, -17.8f), Quaternion.Euler(0, 180, 0), sm);
                        HouseShard(fl, "PictureW" + i, 6, new Vector3(-17.8f, 1.8f, t), Quaternion.Euler(0, 90, 0), sm);
                    }
                    else
                    {
                        HouseShard(fl, "ClockS" + i, 5, new Vector3(t, 2f, -17.75f), Quaternion.Euler(0, 180, 0), sm);
                        HouseShard(fl, "DoorE" + i, 2, new Vector3(17.6f, 0, t), Quaternion.Euler(0, -90, 0), sm);
                    }
                }
                if (f == 0)
                {
                    HouseShard(fl, "TableN", 7, new Vector3(-6f, 0, 16.5f), Quaternion.Euler(0, 90, 0), sm);
                    HouseShard(fl, "TableE", 7, new Vector3(16.5f, 0, -6f), Quaternion.identity, sm);
                }
            }

            // Spiral stairs around a column at (15, 15): 72 steps of 0.25 m,
            // 15 degrees each. Steps 48 (12 m) and 72 (18 m) point west, onto
            // the landings.
            Transform sp = Child(g, "SpiralStairs", new Vector3(15f, 0, 15f));
            Prim(PrimitiveType.Cylinder, sp, "Column", new Vector3(0, 9.5f, 0), new Vector3(1.0f, 9.5f, 1.0f), stair, true);
            for (int k = 1; k <= 72; k++)
            {
                float a = (180f + (k - 48) * 15f) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                GameObject st = Box(sp, "Step" + k.ToString("00"), dir * 1.6f + Vector3.up * (k * 0.25f - 0.125f), new Vector3(0.8f, 0.25f, 2.2f), stair, true);
                st.transform.localRotation = Quaternion.LookRotation(dir);
                if (k % 3 == 0)
                    Prim(PrimitiveType.Sphere, sp, "StepLight" + k, dir * 2.6f + Vector3.up * (k * 0.25f + 0.1f), Vector3.one * 0.12f, rail, false);
            }
            // Outer guard (invisible) so nobody slips off the open side.
            for (int k = 0; k < 24; k++)
            {
                float a = k * 15f * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                float x = 15f + dir.x * 2.75f, z = 15f + dir.z * 2.75f;
                if (x < 12.4f && Mathf.Abs(z - 15f) < 0.9f) continue; // the way onto the landings
                GameObject guard = Box(sp, "Guard" + k, dir * 2.75f + Vector3.up * 9.5f, new Vector3(0.75f, 19f, 0.05f), null, true);
                guard.transform.localRotation = Quaternion.LookRotation(dir);
                Object.DestroyImmediate(guard.GetComponent<MeshRenderer>());
            }

            // Shortcut: a frame by the west wall jumps to the top floor, and one
            // up there jumps back down.
            WarpFrame(g, "Shortcut_Up", new Vector3(-16.4f, 0, 0), Vector3.left,
                      Child(g, "Shortcut_Up_Exit", new Vector3(-16.4f, 18f, -2.5f)), Vector3.right, 0, wm);
            WarpFrame(g, "Shortcut_Down", new Vector3(-16.5f, 18f, 5f), Vector3.forward,
                      Child(g, "Shortcut_Down_Exit", new Vector3(-13.5f, 0, 2.5f)), Vector3.right, 0, wm);

            // Torn wall tops.
            System.Random rng = new System.Random(2026);
            for (int wIdx = 0; wIdx < 4; wIdx++)
            {
                for (int i = 0; i < 14; i++)
                {
                    float t = -17f + i * 2.6f + (float)rng.NextDouble();
                    float hgt = 1f + (float)rng.NextDouble() * 3.5f;
                    float wid = 1.2f + (float)rng.NextDouble() * 1.8f;
                    float yy = wallHeight + hgt / 2f - 0.3f, e = MainHalf + 0.15f;
                    Vector3 p = wIdx == 0 ? new Vector3(e, yy, t) : wIdx == 1 ? new Vector3(-e, yy, t)
                              : wIdx == 2 ? new Vector3(t, yy, e) : new Vector3(t, yy, -e);
                    Vector3 size = wIdx < 2 ? new Vector3(0.3f, hgt, wid) : new Vector3(wid, hgt, 0.3f);
                    GameObject tooth = Box(g, "TornTop" + wIdx + "_" + i, p, size, wall, false);
                    float tilt = ((float)rng.NextDouble() * 2f - 1f) * 18f;
                    tooth.transform.localRotation = wIdx < 2 ? Quaternion.Euler(tilt, 0, 0) : Quaternion.Euler(0, 0, tilt);
                }
            }

            // Era flips: the galleries' wallpaper is new, then rotten.
            Transform eraNew = Child(g, "Era_New", Vector3.zero);
            Transform eraOld = Child(g, "Era_Rotten", Vector3.zero);
            for (int i = 0; i < 8; i++)
            {
                float t = -14f + i * 4f;
                Box(eraNew, "PaperS" + i, new Vector3(t, 15f, -17.83f), new Vector3(0.3f, 5.5f, 0.04f), rail, false);
                Box(eraNew, "PaperW" + i, new Vector3(-17.83f, 15f, t), new Vector3(0.04f, 5.5f, 0.3f), rail, false);
                Box(eraOld, "BoardS" + i, new Vector3(t, 13.5f + (i % 3), -17.8f), new Vector3(2.5f, 0.25f, 0.06f), sm.wood, false).transform.localRotation = Quaternion.Euler(0, 0, 18f * ((i % 2) * 2 - 1));
                Box(eraOld, "BoardW" + i, new Vector3(-17.8f, 13.5f + (i % 3), t), new Vector3(0.06f, 0.25f, 2.5f), sm.wood, false).transform.localRotation = Quaternion.Euler(18f * ((i % 2) * 2 - 1), 0, 0);
            }

            // The rest of the house, drifting overhead (above the walls).
            ShatterDrift sd = BuildShardField(g, "Shards", sm, 40, new Vector3(0, 40f, 0), new Vector3(34f, 13f, 34f), 101, 1.2f, 2.6f);
            sd.eraA = new[] { eraNew.gameObject };
            sd.eraB = new[] { eraOld.gameObject };
            FractalEditorUtil.SyncProxy(sd);
        }

        // A gallery railing from a to b (local, y = floor): posts every 2 m,
        // a glowing top rail and an invisible 1.1 m collider. Broken: some of
        // the top rail is missing and those pieces drift just off the edge.
        static void Railing(Transform parent, string name, Vector3 a, Vector3 b, Material mat, bool broken, int seed)
        {
            Transform r = Child(parent, name, (a + b) / 2f);
            Vector3 d = b - a;
            float len = d.magnitude;
            r.localRotation = Quaternion.LookRotation(d.normalized);
            GameObject guard = Box(r, "Guard", new Vector3(0, 0.55f, 0), new Vector3(0.08f, 1.1f, len), null, true);
            Object.DestroyImmediate(guard.GetComponent<MeshRenderer>());
            int posts = Mathf.Max(1, Mathf.RoundToInt(len / 2f));
            for (int i = 0; i <= posts; i++)
                Box(r, "Post" + i, new Vector3(0, 0.55f, -len / 2f + i * len / posts), new Vector3(0.08f, 1.1f, 0.08f), mat, false);
            System.Random rng = new System.Random(seed);
            List<Transform> loose = new List<Transform>();
            for (int i = 0; i < posts; i++)
            {
                float z = -len / 2f + (i + 0.5f) * len / posts;
                Transform seg = Box(r, "TopRail" + i, new Vector3(0, 1.1f, z), new Vector3(0.1f, 0.06f, len / posts), mat, false).transform;
                if (broken && rng.NextDouble() < 0.3)
                {
                    seg.localPosition += new Vector3(-0.8f - (float)rng.NextDouble(), (float)rng.NextDouble() * 1.5f, 0);
                    seg.localRotation = Quaternion.Euler((float)rng.NextDouble() * 60f, 0, (float)rng.NextDouble() * 60f);
                    loose.Add(seg);
                }
            }
            if (loose.Count > 0)
            {
                ShatterDrift sd = FractalEditorUtil.AddUdonSharp<ShatterDrift>(r.gameObject);
                sd.shards = loose.ToArray();
                sd.drift = 0.25f;
                sd.tumble = 25f;
                sd.slipInterval = 11f;
                sd.slipDistance = 1.2f;
                FractalEditorUtil.SyncProxy(sd);
            }
        }

        // ------------------------------------------------------------------
        // Frames and arrival points
        // ------------------------------------------------------------------
        static Transform Frame(Transform parent, string name, Vector3 pos, Vector3 forward)
        {
            Transform t = Child(parent, name, pos);
            t.localRotation = Quaternion.LookRotation(forward, Vector3.up);
            return t;
        }

        static Transform Arrival(Transform parent, string name, Vector3 pos, Vector3 forward)
        {
            return Frame(parent, name, pos, forward);
        }

        // A teleport plane into another space (fromSpace -> toSpace).
        static SeamlessPortal DimPortal(Transform src, Transform dst, float halfWidth, float height, int fromSpace, int toSpace)
        {
            SeamlessPortal p = Portal(src, dst, halfWidth, height, fromSpace);
            if (toSpace != fromSpace)
            {
                p.destinationSpace = toSpace;
                FractalEditorUtil.SyncProxy(p);
            }
            return p;
        }

        // ------------------------------------------------------------------
        // Hallways behind the mouths. Local frame: origin on the main room's
        // wall centre line, +z away from the main room. Each one bends space
        // its own way:
        //  0 Bulb    "The hall that ages": walk it and you loop back three
        //            times; every lap the hall is a later era (new, faded,
        //            ruined, dissolving into the void). Then it lets you go.
        //  1 Box     "Shorter inside": nine numbered arches, but after the
        //            second you are at the eighth.
        //  2 Menger  "The twist": the hall rolls upside down around you as you
        //            walk; you stay upright.
        //  3 House   "Hall of side doors": every side door leads back into the
        //            same hall, out of a door on the other side.
        //  4 Desert  "Ever down": stairs that keep going down; at the bottom
        //            you come out on top of the sand.
        //  5 Plaza   "Upside down": a furnished hall with the furniture on the
        //            ceiling, drifting.
        // ------------------------------------------------------------------
        static void BuildHall(Transform h, int space, string label, int palette, int kind)
        {
            Material wall = Cyber(SolidMat(label + "_HallWall", new Color(0.18f, 0.06f, 0.16f), palette, space, 1.4f, 2f), 0.8f);
            Material glow = Surface(label + "_HallGlow", 5, space, new Vector4(0, 1, 0, 1.2f), 0f, 3.5f);
            Material wood = SolidMat(label + "_HallWood", new Color(0.20f, 0.10f, 0.05f), 3, space, 0.6f, 3f);
            Material dark = SolidMat(label + "_HallDark", new Color(0.02f, 0.01f, 0.03f), 5, space, 1.0f, 6f);
            const float hw = 1.5f, ht = 3.5f;
            float len = kind == 5 ? 8f : HallLen;

            if (kind == 2) { TwistHall(h, len, wall, glow, dark); return; }
            if (kind == 4) { DescentHall(h, space, wall, glow); return; }

            // Standard shell: floor (not in the Plaza: it has its own), walls, ceiling.
            if (kind != 5) Box(h, "Floor", new Vector3(0, -0.2f, 0.15f + (len - 0.15f) / 2f), new Vector3(hw * 2f + 0.6f, 0.4f, len - 0.15f), wood, true);
            Box(h, "Ceiling", new Vector3(0, ht + 0.15f, 0.15f + (len - 0.15f) / 2f), new Vector3(hw * 2f + 0.6f, 0.3f, len - 0.15f), wall, true);
            float wallMid = 0.15f + (len - 0.15f) / 2f;
            float[] sideDoors = kind == 3 ? new[] { 3f - wallMid, 7f - wallMid } : new float[0];
            WallWithDoors(h, "WallL", new Vector3(-hw - 0.15f, 0, wallMid), true, len - 0.15f, ht, 0.3f, sideDoors, 1.0f, 2.2f, wall);
            WallWithDoors(h, "WallR", new Vector3(hw + 0.15f, 0, wallMid), true, len - 0.15f, ht, 0.3f, sideDoors, 1.0f, 2.2f, wall);

            if (kind == 0)
            {
                // Four eras. The loop portal shows the next one after each lap.
                GameObject[] eras = new GameObject[4];
                for (int e = 0; e < 4; e++)
                {
                    Transform g = Child(h, "Era" + e, Vector3.zero);
                    eras[e] = g.gameObject;
                    for (float z = 1f; z < len; z += 2f)
                    {
                        if (e == 0)
                        {
                            Prim(PrimitiveType.Sphere, g, "Lamp", new Vector3(0, ht - 0.2f, z), Vector3.one * 0.35f, glow, false);
                            Box(g, "StripeL", new Vector3(-hw + 0.02f, 1.6f, z), new Vector3(0.04f, 3f, 0.12f), glow, false);
                            Box(g, "StripeR", new Vector3(hw - 0.02f, 1.6f, z), new Vector3(0.04f, 3f, 0.12f), glow, false);
                        }
                        else if (e == 1)
                        {
                            Box(g, "Picture", new Vector3(-hw + 0.05f, 1.8f, z), new Vector3(0.06f, 0.7f, 0.9f), wood, false).transform.localRotation = Quaternion.Euler(9f * Mathf.Sin(z * 3f), 0, 0);
                            Box(g, "Crack", new Vector3(hw - 0.03f, 2.2f, z + 0.5f), new Vector3(0.04f, 1.4f, 0.05f), dark, false).transform.localRotation = Quaternion.Euler(35, 0, 0);
                            Prim(PrimitiveType.Sphere, g, "DimLamp", new Vector3(0, ht - 0.2f, z), Vector3.one * 0.2f, wood, false);
                        }
                        else if (e == 2)
                        {
                            Box(g, "Board", new Vector3(-hw + 0.06f, 1.4f, z), new Vector3(0.06f, 0.2f, 1.9f), wood, false).transform.localRotation = Quaternion.Euler(28, 0, 0);
                            Box(g, "FallenBeam", new Vector3(0.7f, ht - 0.6f, z), new Vector3(0.25f, 0.25f, 1.8f), wood, false).transform.localRotation = Quaternion.Euler(0, 0, 25);
                            Box(g, "Debris", new Vector3(-0.9f, 0.06f, z + 0.4f), new Vector3(0.5f, 0.12f, 0.3f), dark, false);
                        }
                        else
                        {
                            for (int k = 0; k < 4; k++)
                                Prim(PrimitiveType.Sphere, g, "Star", new Vector3((k % 2 == 0 ? -1 : 1) * (hw - 0.05f), 0.6f + k * 0.7f, z + k * 0.4f), Vector3.one * 0.08f, glow, false);
                            Box(g, "Shard", new Vector3(0.4f * Mathf.Sin(z), 2.4f, z), new Vector3(0.6f, 0.05f, 0.4f), glow, false).transform.localRotation = Quaternion.Euler(z * 20f, z * 37f, 0);
                        }
                    }
                    g.gameObject.SetActive(e == 0);
                }
                Transform src = Child(h, "AgeLoop", new Vector3(0, 0, 7.5f));
                Transform dst = Child(h, "AgeLoop_Exit", new Vector3(0, 0, 2.5f));
                SeamlessPortal p = Portal(src, dst, hw, ht, space);
                p.maxUses = 3;
                p.cycleObjects = eras;
                FractalEditorUtil.SyncProxy(p);
            }
            else if (kind == 1)
            {
                // Nine numbered arches (dots on the lintel), 1 m apart.
                for (int i = 1; i <= 9; i++)
                {
                    float z = i;
                    Box(h, "Arch" + i + "_L", new Vector3(-hw + 0.1f, ht / 2f, z), new Vector3(0.2f, ht, 0.15f), glow, false);
                    Box(h, "Arch" + i + "_R", new Vector3(hw - 0.1f, ht / 2f, z), new Vector3(0.2f, ht, 0.15f), glow, false);
                    for (int d = 0; d < i; d++)
                        Prim(PrimitiveType.Sphere, h, "Arch" + i + "_Dot" + d, new Vector3(-0.8f + d * 0.2f, ht - 0.25f, z), Vector3.one * 0.12f, glow, false);
                }
                Portal(Child(h, "Skip", new Vector3(0, 0, 2.3f)), Child(h, "Skip_Exit", new Vector3(0, 0, 8.3f)), hw, ht, space);
            }
            else if (kind == 3)
            {
                // Four coloured side doors, each with a shallow closet. Walk into
                // one and you come back out of a door on the other side.
                Color[] cols = { new Color(0.9f, 0.1f, 0.1f), new Color(0.1f, 0.8f, 0.2f), new Color(0.15f, 0.3f, 0.95f), new Color(0.95f, 0.8f, 0.1f) };
                float[] zs = { 3f, 7f };
                int c = 0;
                for (int side = -1; side <= 1; side += 2)
                {
                    foreach (float z in zs)
                    {
                        Material dm = SolidMat(label + "_SideDoor" + c, cols[c], 5, space, 1.5f, 4f);
                        Transform cl = Child(h, "Closet" + c, new Vector3(side * (hw + 0.9f), 0, z));
                        Box(cl, "Back", new Vector3(side * 0.6f, 1.2f, 0), new Vector3(0.1f, 2.4f, 1.4f), dm, true);
                        Box(cl, "SideA", new Vector3(0, 1.2f, -0.65f), new Vector3(1.2f, 2.4f, 0.1f), dm, true);
                        Box(cl, "SideB", new Vector3(0, 1.2f, 0.65f), new Vector3(1.2f, 2.4f, 0.1f), dm, true);
                        Box(cl, "Top", new Vector3(0, 2.35f, 0), new Vector3(1.2f, 0.1f, 1.4f), dm, true);
                        Box(cl, "Floor", new Vector3(0, -0.05f, 0), new Vector3(1.2f, 0.1f, 1.4f), wood, true);
                        Box(h, "DoorFrame" + c, new Vector3(side * (hw + 0.02f), 2.3f, z), new Vector3(0.1f, 0.15f, 1.2f), dm, false);
                        c++;
                    }
                }
                // Left doors (x < 0): walk in moving -x, come out of the right door
                // at the other z, still moving -x. And the mirror image.
                for (int i = 0; i < 2; i++)
                {
                    float zIn = zs[i], zOut = zs[1 - i];
                    Transform ls = Frame(h, "SideLoopL" + i, new Vector3(-hw - 0.7f, 0, zIn), Vector3.left);
                    Transform rd = Frame(h, "SideLoopL" + i + "_Exit", new Vector3(hw + 0.7f, 0, zOut), Vector3.left);
                    Portal(ls, rd, 0.5f, 2.2f, space);
                    Transform rs = Frame(h, "SideLoopR" + i, new Vector3(hw + 0.7f, 0, zIn), Vector3.right);
                    Transform ld = Frame(h, "SideLoopR" + i + "_Exit", new Vector3(-hw - 0.7f, 0, zOut), Vector3.right);
                    Portal(rs, ld, 0.5f, 2.2f, space);
                }
                for (int i = 0; i < 5; i++)
                    Prim(PrimitiveType.Sphere, h, "Lamp" + i, new Vector3(0, ht - 0.2f, 1f + i * 2f), Vector3.one * 0.3f, glow, false);
            }
            else if (kind == 5)
            {
                // The furnished half of the hall hangs from the ceiling.
                Transform up = Child(h, "UpsideDown", Vector3.zero);
                Box(up, "Rug", new Vector3(0, ht - 0.02f, 4f), new Vector3(2.2f, 0.04f, 5f), glow, false);
                List<Transform> drifting = new List<Transform>();
                for (int i = 0; i < 3; i++)
                {
                    Transform chair = Child(up, "Chair" + i, new Vector3(i == 1 ? 0.6f : -0.7f, ht, 2f + i * 2f));
                    chair.localRotation = Quaternion.Euler(180, i * 70f, 0);
                    Box(chair, "Seat", new Vector3(0, 0.45f, 0), new Vector3(0.5f, 0.06f, 0.5f), wood, false);
                    Box(chair, "Back", new Vector3(0, 0.75f, -0.22f), new Vector3(0.5f, 0.6f, 0.06f), wood, false);
                    for (int l = 0; l < 4; l++)
                        Box(chair, "Leg" + l, new Vector3((l % 2 == 0 ? -0.2f : 0.2f), 0.22f, (l < 2 ? -0.2f : 0.2f)), new Vector3(0.05f, 0.45f, 0.05f), wood, false);
                    drifting.Add(chair);
                }
                Transform table = Child(up, "Table", new Vector3(0, ht, 4f));
                table.localRotation = Quaternion.Euler(180, 15, 0);
                Box(table, "Top", new Vector3(0, 0.75f, 0), new Vector3(1.0f, 0.06f, 1.6f), wood, false);
                for (int l = 0; l < 4; l++)
                    Box(table, "Leg" + l, new Vector3((l % 2 == 0 ? -0.42f : 0.42f), 0.37f, (l < 2 ? -0.72f : 0.72f)), new Vector3(0.06f, 0.74f, 0.06f), wood, false);
                drifting.Add(table);
                // A chandelier stands on the floor, at the edge.
                Transform ch = Child(h, "Chandelier", new Vector3(hw - 0.4f, 0, 5.5f));
                Prim(PrimitiveType.Cylinder, ch, "Stem", new Vector3(0, 0.5f, 0), new Vector3(0.05f, 0.5f, 0.05f), dark, false);
                for (int k = 0; k < 5; k++)
                {
                    float a = k * Mathf.PI * 2f / 5f;
                    Prim(PrimitiveType.Sphere, ch, "Candle" + k, new Vector3(Mathf.Cos(a) * 0.3f, 1.05f, Mathf.Sin(a) * 0.3f), Vector3.one * 0.1f, glow, false);
                }
                // Pictures hang upside down; a door opens in the ceiling.
                Box(h, "PictureL", new Vector3(-hw + 0.05f, 2f, 3f), new Vector3(0.06f, 0.8f, 1.1f), glow, false).transform.localRotation = Quaternion.Euler(180, 0, 0);
                Box(h, "PictureR", new Vector3(hw - 0.05f, 2f, 6f), new Vector3(0.06f, 0.8f, 1.1f), glow, false).transform.localRotation = Quaternion.Euler(180, 0, 0);
                Box(h, "CeilingDoor", new Vector3(0, ht - 0.03f, 6.8f), new Vector3(0.9f, 0.04f, 2.0f), wood, false);
                ShatterDrift sd = FractalEditorUtil.AddUdonSharp<ShatterDrift>(up.gameObject);
                sd.shards = drifting.ToArray();
                sd.drift = 0.06f;
                sd.tumble = 4f;
                sd.slipInterval = 9f;
                sd.slipDistance = 0.4f;
                FractalEditorUtil.SyncProxy(sd);
            }
        }

        // Menger hall: a square tube that rolls through 180 degrees around a
        // flat walkway. Invisible side walls keep you on the walkway.
        static void TwistHall(Transform h, float len, Material wall, Material glow, Material dark)
        {
            float mid = 0.15f + (len - 0.15f) / 2f;
            Box(h, "Walkway", new Vector3(0, -0.2f, mid), new Vector3(3f, 0.4f, len - 0.15f), dark, true);
            foreach (int side in new[] { -1, 1 })
            {
                Box(h, side < 0 ? "RailL" : "RailR", new Vector3(side * 1.45f, 1.0f, mid), new Vector3(0.06f, 0.06f, len - 0.15f), glow, false);
                GameObject inv = Box(h, side < 0 ? "GuardL" : "GuardR", new Vector3(side * 1.6f, 1.5f, mid), new Vector3(0.1f, 3f, len - 0.15f), null, true);
                Object.DestroyImmediate(inv.GetComponent<MeshRenderer>());
            }
            Transform tube = Child(h, "Twist", new Vector3(0, 1.75f, 0));
            const float half = 2.1f, seg = 0.5f;
            int n = Mathf.RoundToInt((len - 0.15f) / seg);
            for (int i = 0; i < n; i++)
            {
                float z = 0.15f + (i + 0.5f) * seg;
                Transform ring = Child(tube, "Ring" + i, new Vector3(0, 0, z));
                ring.localRotation = Quaternion.Euler(0, 0, 180f * z / len);
                Material m = i % 4 == 0 ? glow : wall;
                Box(ring, "Top", new Vector3(0, half, 0), new Vector3(half * 2f + 0.2f, 0.2f, seg), m, false);
                Box(ring, "Bottom", new Vector3(0, -half, 0), new Vector3(half * 2f + 0.2f, 0.2f, seg), m, false);
                Box(ring, "Left", new Vector3(-half, 0, 0), new Vector3(0.2f, half * 2f, seg), m, false);
                Box(ring, "Right", new Vector3(half, 0, 0), new Vector3(0.2f, half * 2f, seg), m, false);
                // A doorway and a lamp on the tube, so the roll reads.
                if (i % 4 == 2)
                {
                    Box(ring, "Door", new Vector3(-half + 0.12f, -half + 1.1f, 0), new Vector3(0.05f, 2.0f, seg * 0.9f), dark, false);
                    Prim(PrimitiveType.Sphere, ring, "Lamp", new Vector3(0, half - 0.3f, 0), Vector3.one * 0.3f, glow, false);
                }
            }
        }

        // Desert hall: 24 steps down (y 0 -> -3.6). Halfway, the stairs loop
        // back up three times. At the bottom you step out onto the sand, on
        // top, in front of the stone arch that takes you home.
        static void DescentHall(Transform h, int space, Material wall, Material glow)
        {
            Material stone = SolidMat("Desert_HallStone", new Color(0.35f, 0.24f, 0.14f), 3, space, 0.8f, 2f);
            const float hw = 1.5f, rise = 0.15f, run = 0.5f;
            Box(h, "TopLanding", new Vector3(0, -0.2f, 0.575f), new Vector3(3.6f, 0.4f, 0.85f), stone, true);
            Box(h, "TopCeiling", new Vector3(0, 3.65f, 0.575f), new Vector3(3.6f, 0.3f, 0.85f), wall, true);
            for (int i = 0; i < 24; i++)
            {
                float top = -(i + 1) * rise;
                float z = 1f + (i + 0.5f) * run;
                Box(h, "Step" + i, new Vector3(0, top - 0.2f, z), new Vector3(3.6f, 0.4f, run + 0.02f), stone, true);
                Box(h, "Ceiling" + i, new Vector3(0, top + 3.65f, z), new Vector3(3.6f, 0.3f, run + 0.02f), wall, true);
                if (i % 4 == 1)
                {
                    Prim(PrimitiveType.Sphere, h, "Torch" + i + "L", new Vector3(-hw + 0.1f, top + 2f, z), Vector3.one * 0.18f, glow, false);
                    Prim(PrimitiveType.Sphere, h, "Torch" + i + "R", new Vector3(hw - 0.1f, top + 2f, z), Vector3.one * 0.18f, glow, false);
                }
            }
            Box(h, "BottomLanding", new Vector3(0, -3.6f - 0.2f, 13.5f), new Vector3(3.6f, 0.4f, 1f), stone, true);
            Box(h, "BottomCeiling", new Vector3(0, -3.6f + 3.65f, 13.5f), new Vector3(3.6f, 0.3f, 1f), wall, true);
            Box(h, "EndWall", new Vector3(0, -0.2f, 14.15f), new Vector3(3.6f, 8f, 0.3f), stone, true);
            Box(h, "WallL", new Vector3(-hw - 0.15f, -0.2f, 7.15f), new Vector3(0.3f, 8f, 14f), stone, true);
            Box(h, "WallR", new Vector3(hw + 0.15f, -0.2f, 7.15f), new Vector3(0.3f, 8f, 14f), stone, true);

            // Loop: 4 m down the stairs, back up 4 m (8 steps = 1.2 m), 3 times.
            SeamlessPortal loop = Portal(Child(h, "DescentLoop", new Vector3(0, -16 * rise, 9f)),
                                         Child(h, "DescentLoop_Exit", new Vector3(0, -8 * rise, 5f)), hw, 3.5f, space);
            loop.maxUses = 3;
            FractalEditorUtil.SyncProxy(loop);
            // Bottom: out onto the sand.
            Transform arrive = Arrival(h, "Arrival_OnTheSand", new Vector3(0, 0, 18f), Vector3.forward);
            Portal(Child(h, "DescentEnd", new Vector3(0, -3.6f, 13.3f)), arrive, hw, 3.5f, space);
            // The arch you seem to have come out of takes you back up.
            Mats m = PuzzleMats("DesertArch", 3, space);
            WarpFrame(h, "Arch_Home", new Vector3(0, 0, 16.5f), Vector3.back,
                      Child(h, "Arch_Home_Exit", new Vector3(0, 0, 0.7f)), Vector3.back, space, m);
        }

        // ------------------------------------------------------------------
        // Shattered-house fragments: wall chunks with windows, roof slabs,
        // doors, stair flights, chairs, clocks, pictures, tables. They have no
        // colliders. BuildShardField scatters them and makes them drift.
        // ------------------------------------------------------------------
        struct ShardMats { public Material wall, wood, glass, dark; }

        static ShardMats MakeShardMats(string label, int space)
        {
            ShardMats sm;
            sm.wall = SolidMat(label + "_ShardWall", new Color(0.32f, 0.16f, 0.28f), 4, space, 1.0f, 2f);
            sm.wood = SolidMat(label + "_ShardWood", new Color(0.22f, 0.11f, 0.05f), 3, space, 0.6f, 3f);
            sm.glass = Surface(label + "_ShardGlass", 5, space, new Vector4(0, 1, 0, 1.5f), 0f, 3.5f);
            sm.dark = SolidMat(label + "_ShardDark", new Color(0.03f, 0.02f, 0.04f), 5, space, 1.2f, 6f);
            return sm;
        }

        static Transform HouseShard(Transform parent, string name, int kind, Vector3 pos, Quaternion rot, ShardMats sm)
        {
            Transform s = Child(parent, name, pos);
            s.localRotation = rot;
            switch (kind % 8)
            {
                case 0: // wall chunk with a lit window
                    Box(s, "Wall", Vector3.zero, new Vector3(3f, 2.6f, 0.2f), sm.wall, false);
                    Box(s, "Window", new Vector3(0.3f, 0.2f, 0), new Vector3(1.0f, 1.2f, 0.24f), sm.glass, false);
                    Box(s, "Bar", new Vector3(0.3f, 0.2f, 0), new Vector3(0.08f, 1.2f, 0.28f), sm.wood, false);
                    break;
                case 1: // roof slab with shingles
                    Box(s, "Slab", Vector3.zero, new Vector3(3f, 0.12f, 2f), sm.wood, false);
                    for (int i = 0; i < 4; i++)
                        Box(s, "Shingle" + i, new Vector3(0, 0.09f, -0.75f + i * 0.5f), new Vector3(3f, 0.06f, 0.4f), sm.dark, false);
                    break;
                case 2: // door in its frame, ajar
                    Box(s, "PostL", new Vector3(-0.55f, 1.1f, 0), new Vector3(0.1f, 2.2f, 0.15f), sm.wood, false);
                    Box(s, "PostR", new Vector3(0.55f, 1.1f, 0), new Vector3(0.1f, 2.2f, 0.15f), sm.wood, false);
                    Box(s, "Lintel", new Vector3(0, 2.25f, 0), new Vector3(1.2f, 0.1f, 0.15f), sm.wood, false);
                    Box(s, "Door", new Vector3(0.2f, 1.05f, 0.35f), new Vector3(0.9f, 2.0f, 0.05f), sm.wall, false).transform.localRotation = Quaternion.Euler(0, 50, 0);
                    Box(s, "Light", new Vector3(0, 1.1f, -0.02f), new Vector3(1.0f, 2.1f, 0.02f), sm.glass, false);
                    break;
                case 3: // a broken flight of stairs
                    for (int i = 0; i < 6; i++)
                        Box(s, "Step" + i, new Vector3(0, i * 0.2f, i * 0.28f), new Vector3(1.2f, 0.2f, 0.3f), sm.wood, false);
                    break;
                case 4: // chair
                    Box(s, "Seat", new Vector3(0, 0.45f, 0), new Vector3(0.5f, 0.06f, 0.5f), sm.wood, false);
                    Box(s, "Back", new Vector3(0, 0.75f, -0.22f), new Vector3(0.5f, 0.6f, 0.06f), sm.wood, false);
                    for (int l = 0; l < 4; l++)
                        Box(s, "Leg" + l, new Vector3(l % 2 == 0 ? -0.2f : 0.2f, 0.22f, l < 2 ? -0.2f : 0.2f), new Vector3(0.05f, 0.45f, 0.05f), sm.wood, false);
                    break;
                case 5: // clock face with hands
                    GameObject face = Prim(PrimitiveType.Cylinder, s, "Face", Vector3.zero, new Vector3(1.2f, 0.04f, 1.2f), sm.glass, false);
                    face.transform.localRotation = Quaternion.Euler(90, 0, 0);
                    Box(s, "HandH", new Vector3(0, 0.18f, -0.06f), new Vector3(0.05f, 0.36f, 0.02f), sm.dark, false);
                    Box(s, "HandM", new Vector3(0.2f, 0, -0.07f), new Vector3(0.5f, 0.04f, 0.02f), sm.dark, false).transform.localRotation = Quaternion.Euler(0, 0, 20);
                    Prim(PrimitiveType.Cylinder, s, "Rim", new Vector3(0, 0, 0.03f), new Vector3(1.35f, 0.03f, 1.35f), sm.wood, false).transform.localRotation = Quaternion.Euler(90, 0, 0);
                    break;
                case 6: // picture frame
                    Box(s, "Frame", Vector3.zero, new Vector3(1.4f, 1.0f, 0.08f), sm.wood, false);
                    Box(s, "Picture", new Vector3(0, 0, -0.03f), new Vector3(1.2f, 0.8f, 0.04f), sm.glass, false);
                    break;
                default: // table
                    Box(s, "Top", new Vector3(0, 0.75f, 0), new Vector3(1.0f, 0.06f, 1.6f), sm.wood, false);
                    for (int l = 0; l < 4; l++)
                        Box(s, "Leg" + l, new Vector3(l % 2 == 0 ? -0.42f : 0.42f, 0.37f, l < 2 ? -0.72f : 0.72f), new Vector3(0.06f, 0.74f, 0.06f), sm.wood, false);
                    break;
            }
            return s;
        }

        // Scatter `count` fragments in a box (centre +- half) and make them drift.
        static ShatterDrift BuildShardField(Transform parent, string name, ShardMats sm, int count, Vector3 centre, Vector3 half,
                                            int seed, float scaleMin, float scaleMax)
        {
            System.Random rng = new System.Random(seed);
            Transform root = Child(parent, name, Vector3.zero);
            Transform[] shards = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                Vector3 p = centre + new Vector3(
                    (float)(rng.NextDouble() * 2 - 1) * half.x, (float)(rng.NextDouble() * 2 - 1) * half.y, (float)(rng.NextDouble() * 2 - 1) * half.z);
                Quaternion r = Quaternion.Euler((float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 360f);
                Transform s = HouseShard(root, "Shard" + i.ToString("00"), rng.Next(8), p, r, sm);
                s.localScale = Vector3.one * Mathf.Lerp(scaleMin, scaleMax, (float)rng.NextDouble());
                shards[i] = s;
            }
            ShatterDrift sd = FractalEditorUtil.AddUdonSharp<ShatterDrift>(root.gameObject);
            sd.shards = shards;
            sd.drift = 0.8f;
            sd.tumble = 15f;
            sd.speed = 0.2f;
            sd.slipInterval = 5f;
            sd.slipDistance = 5f;
            FractalEditorUtil.SyncProxy(sd);
            return sd;
        }

        // A cabinet you can walk into: fridge, wardrobe, clock case. Its door
        // swings open (Interact the door). Inside is a portal to another
        // dimension. Local frame: front faces `forward`; the body is behind.
        static void PortalCabinet(Transform parent, string name, Vector3 pos, Vector3 forward, float width, float height, float depth,
                                  Material body, Material inner, bool startOpen, Transform exit, int fromSpace, int toSpace)
        {
            Transform f = Frame(parent, name, pos, forward);
            Box(f, "Back", new Vector3(0, height / 2f, -depth + 0.05f), new Vector3(width, height, 0.1f), body, true);
            Box(f, "SideL", new Vector3(-width / 2f + 0.03f, height / 2f, -depth / 2f), new Vector3(0.06f, height, depth), body, true);
            Box(f, "SideR", new Vector3(width / 2f - 0.03f, height / 2f, -depth / 2f), new Vector3(0.06f, height, depth), body, true);
            Box(f, "Top", new Vector3(0, height - 0.03f, -depth / 2f), new Vector3(width, 0.06f, depth), body, true);
            Box(f, "Bottom", new Vector3(0, 0.02f, -depth / 2f), new Vector3(width, 0.04f, depth), body, true);
            GameObject glow = Prim(PrimitiveType.Quad, f, "Inside", new Vector3(0, height / 2f, -depth + 0.11f), new Vector3(width - 0.14f, height - 0.1f, 1), inner, false);
            glow.transform.localRotation = Quaternion.LookRotation(Vector3.back);

            Transform hinge = Child(f, "Hinge", new Vector3(-width / 2f, 0.03f, 0));
            GameObject door = Box(hinge, "Door", new Vector3(width / 2f, height / 2f - 0.02f, 0.03f), new Vector3(width, height - 0.06f, 0.06f), body, true);
            Box(door.transform, "Handle", new Vector3(0.38f, 0.02f, 1.2f), new Vector3(0.04f, 0.12f, 1.2f), inner, false);
            MechDoor md = FractalEditorUtil.AddUdonSharp<MechDoor>(hinge.gameObject);
            md.openAngles = new Vector3(0, -110f, 0);
            md.startOpen = startOpen;
            FractalEditorUtil.SyncProxy(md);
            MechSwitch sw = FractalEditorUtil.AddUdonSharp<MechSwitch>(door);
            sw.doors = new[] { md };
            FractalEditorUtil.SyncProxy(sw);

            Transform src = Frame(f, "Portal", new Vector3(0, 0, -0.2f), Vector3.back);
            DimPortal(src, exit, width / 2f - 0.08f, height - 0.1f, fromSpace, toSpace);
        }

        // ------------------------------------------------------------------
        // Space 6: the old abandoned trippy house. Local frame `h`: +z away
        // from the main room; the side-door hallway is z 0..10.
        //  Ground floor: foyer (funhouse mirror), living room (furniture on
        //  the ceiling, TV with the live feed, a bookcase door: pull the red
        //  book), kitchen (the fridge leads to the desert oasis), back room
        //  (the grandfather clock leads into the Menger fractal).
        //  Steep stairs up to a gallery overlooking the back room: the
        //  wardrobe leads into the Box fractal; the lever opens a secret
        //  room whose painting leads into the Bulb fractal.
        //  Behind the bookcase: a hidden corridor, stairs down, a cave, and a
        //  frame into the desert's buried temple.
        //  No roof: it is drifting away in pieces.
        // ------------------------------------------------------------------
        static void BuildHouse(Transform h)
        {
            const int sp = 6;
            Material wallM = Cyber(SolidMat("House_Wall", new Color(0.30f, 0.12f, 0.22f), 4, sp, 1.0f, 2f), 0.6f);
            Material floorM = SolidMat("House_Floor", new Color(0.10f, 0.05f, 0.03f), 3, sp, 1.6f, 2f);
            Material wood = SolidMat("House_Wood", new Color(0.24f, 0.12f, 0.05f), 3, sp, 0.6f, 3f);
            Material white = SolidMat("House_Fridge", new Color(0.85f, 0.88f, 0.9f), 2, sp, 0.3f, 4f);
            Material glow = Surface("House_Glow", 5, sp, new Vector4(0, 1, 0, 1.2f), 0f, 3.5f);
            Material cold = Surface("House_ColdLight", 2, sp, new Vector4(0, 1, 0, 2f), 0f, 4f);
            Material rock = SolidMat("House_Rock", new Color(0.12f, 0.10f, 0.12f), 1, sp, 1.4f, 1.5f);
            Material sky = Sky("House_Sky", 4);
            Mats hm = PuzzleMats("House", 3, sp);
            ShardMats sm = MakeShardMats("House", sp);
            Prim(PrimitiveType.Sphere, h, "SkyDome", new Vector3(0, 0, 20), Vector3.one * 600f, sky, false);

            // Ground floor shell (y 0..4), z 10..30, x -12..12.
            Box(h, "GroundFloor", new Vector3(0, -0.2f, 20), new Vector3(24.3f, 0.4f, 20.3f), floorM, true);
            WallWithDoors(h, "FrontWall", new Vector3(0, 0, 10), false, 24.3f, 4f, 0.3f, new[] { 0f }, 3f, 3.4f, wallM);
            WallWithDoors(h, "WestWall", new Vector3(-12, 0, 20), true, 20.3f, 4f, 0.3f, new[] { -2f }, 1.2f, 2.4f, wallM);
            WallWithDoors(h, "EastWall", new Vector3(12, 0, 20), true, 20.3f, 4f, 0.3f, new float[0], 1f, 1f, wallM);
            WallWithDoors(h, "BackWall", new Vector3(0, 0, 30), false, 24.3f, 4f, 0.3f, new float[0], 1f, 1f, wallM);
            WallWithDoors(h, "LivingWall", new Vector3(-3, 0, 16), true, 12f, 4f, 0.2f, new[] { -3f }, 1.4f, 2.6f, wallM);
            WallWithDoors(h, "KitchenWall", new Vector3(3, 0, 16), true, 12f, 4f, 0.2f, new[] { -3f }, 1.4f, 2.6f, wallM);
            WallWithDoors(h, "BackRoomWall", new Vector3(0, 0, 22), false, 24f, 4f, 0.2f, new[] { -7.5f, 0f, 7.5f }, 1.6f, 2.8f, wallM);

            // Broken ceiling over the front rooms (some tiles gone to the sky).
            System.Random rng = new System.Random(66);
            for (int ix = 0; ix < 8; ix++)
            {
                for (int iz = 0; iz < 4; iz++)
                {
                    if (rng.NextDouble() < 0.25) continue;
                    Box(h, "Ceiling_" + ix + "_" + iz, new Vector3(-10.5f + ix * 3f, 4.15f, 11.5f + iz * 3f), new Vector3(3f, 0.3f, 3f), wallM, true);
                }
            }

            // Gallery over the back room (y 4, z 26..30) and its walls.
            Box(h, "Gallery", new Vector3(0, 3.85f, 28.05f), new Vector3(24.3f, 0.3f, 3.9f), floorM, true);
            WallWithDoors(h, "BackWallUp", new Vector3(0, 4f, 30), false, 24.3f, 4f, 0.3f, new[] { -5f }, 1.4f, 2.4f, wallM);
            Box(h, "WestWallUp", new Vector3(-12, 6f, 26), new Vector3(0.3f, 4f, 8f), wallM, true);
            Box(h, "EastWallUp", new Vector3(12, 6f, 26), new Vector3(0.3f, 4f, 8f), wallM, true);
            for (int i = 0; i < 22; i++)
                Box(h, "Baluster" + i, new Vector3(-11.5f + i, 4.5f, 26.15f), new Vector3(0.06f, 1.0f, 0.06f), wood, true);
            Box(h, "Handrail", new Vector3(-1f, 5.05f, 26.15f), new Vector3(21.2f, 0.08f, 0.12f), wood, true);

            // Steep stairs along the east wall: z 22.4 -> 26, up to the gallery.
            for (int i = 0; i < 16; i++)
            {
                float top = (i + 1) * 0.25f;
                Box(h, "Stair" + i, new Vector3(11f, top - 0.125f, 22.4f + (i + 0.5f) * 0.225f), new Vector3(1.6f, 0.25f, 0.24f), wood, true);
            }

            // --- Foyer: funhouse mirror with a switch ---
            GameObject mirror = Prim(PrimitiveType.Quad, h, "Mirror", new Vector3(2.88f, 2.1f, 18.5f), new Vector3(2.4f, 2.4f, 1), WarpMirrorMat("House_Mirror", sp), false);
            mirror.transform.localRotation = Quaternion.LookRotation(Vector3.right);
            if (FractalEditorUtil.AddComponentByName(mirror, "VRC.SDK3.Components.VRCMirrorReflection") == null)
                Debug.LogWarning("[FractalTraversal] Could not add the VRC Mirror Reflection component. Add it to House/Mirror by hand.");
            mirror.SetActive(false);
            GameObject mb = Box(h, "MirrorButton", new Vector3(2.85f, 1.4f, 16.6f), new Vector3(0.1f, 0.25f, 0.25f), glow, true);
            MechSwitch msw = FractalEditorUtil.AddUdonSharp<MechSwitch>(mb);
            msw.toggleObjects = new[] { mirror };
            FractalEditorUtil.SyncProxy(msw);

            // --- Living room: furniture on the ceiling, TV, bookcase door ---
            Transform living = Child(h, "LivingRoom", Vector3.zero);
            Transform sofa = Child(living, "Sofa_OnCeiling", new Vector3(-8f, 4f, 15f));
            sofa.localRotation = Quaternion.Euler(180, 90, 0);
            Box(sofa, "Seat", new Vector3(0, 0.25f, 0), new Vector3(2.4f, 0.5f, 0.9f), glow, false);
            Box(sofa, "Back", new Vector3(0, 0.7f, -0.4f), new Vector3(2.4f, 0.9f, 0.2f), wallM, false);
            HouseShard(living, "Table_OnCeiling", 7, new Vector3(-6f, 4f, 15f), Quaternion.Euler(180, 0, 0), sm);
            GameObject tv = Prim(PrimitiveType.Quad, living, "TV", new Vector3(-3.15f, 2f, 16f), new Vector3(3f, 1.7f, 1), ScreenMat("House_Screen", LiveFeedTexture()), false);
            tv.transform.localRotation = Quaternion.LookRotation(Vector3.right);

            // Bookcase door in the west wall hole (z 17.4..18.6). Pull the red book.
            Transform hinge = Child(living, "BookcaseHinge", new Vector3(-11.85f, 0, 17.4f));
            Box(hinge, "Bookcase", new Vector3(0.1f, 1.3f, 0.6f), new Vector3(0.4f, 2.6f, 1.2f), wood, true);
            for (int shelf = 0; shelf < 4; shelf++)
            {
                for (int b = 0; b < 6; b++)
                {
                    Box(hinge, "Book" + shelf + "_" + b, new Vector3(0.33f, 0.35f + shelf * 0.6f, 0.12f + b * 0.18f),
                        new Vector3(0.08f, 0.4f, 0.13f), (b + shelf) % 3 == 0 ? glow : wallM, false);
                }
            }
            MechDoor bookDoor = FractalEditorUtil.AddUdonSharp<MechDoor>(hinge.gameObject);
            bookDoor.openAngles = new Vector3(0, -90f, 0);
            FractalEditorUtil.SyncProxy(bookDoor);
            Box(living, "Shelf", new Vector3(-11.7f, 1.0f, 20.3f), new Vector3(0.3f, 2.0f, 1.4f), wood, true);
            Material red = SolidMat("House_RedBook", new Color(0.9f, 0.05f, 0.05f), 5, sp, 1.5f, 6f);
            GameObject book = Box(living, "RedBook", new Vector3(-11.45f, 2.2f, 20.3f), new Vector3(0.25f, 0.35f, 0.12f), red, true);
            MechSwitch bsw = FractalEditorUtil.AddUdonSharp<MechSwitch>(book);
            bsw.doors = new[] { bookDoor };
            bsw.lever = book.transform;
            bsw.leverOnAngles = new Vector3(0, 0, -35f);
            FractalEditorUtil.SyncProxy(bsw);

            // Hidden corridor (x -20..-12), stairs down (to y -4), cave, frame
            // into the desert temple.
            Transform secret = Child(h, "HiddenPassage", Vector3.zero);
            Box(secret, "CorridorFloor", new Vector3(-16.1f, -0.2f, 18), new Vector3(8f, 0.4f, 2.3f), wood, true);
            Box(secret, "CorridorCeiling", new Vector3(-16.1f, 2.95f, 18), new Vector3(8f, 0.3f, 2.3f), wallM, true);
            Box(secret, "CorridorWallA", new Vector3(-16.1f, 1.4f, 16.85f), new Vector3(8f, 2.8f, 0.3f), wallM, true);
            Box(secret, "CorridorWallB", new Vector3(-16.1f, 1.4f, 19.15f), new Vector3(8f, 2.8f, 0.3f), wallM, true);
            for (int i = 0; i < 16; i++)
            {
                float top = -(i + 1) * 0.25f;
                float x = -20f - (i + 0.5f) * 0.5f;
                Box(secret, "Down" + i, new Vector3(x, top - 0.2f, 18), new Vector3(0.52f, 0.4f, 2.3f), rock, true);
                Box(secret, "DownCeiling" + i, new Vector3(x, top + 3.1f, 18), new Vector3(0.52f, 0.3f, 2.3f), rock, true);
                Box(secret, "DownWallA" + i, new Vector3(x, top + 1.4f, 16.85f), new Vector3(0.52f, 3.4f, 0.3f), rock, true);
                Box(secret, "DownWallB" + i, new Vector3(x, top + 1.4f, 19.15f), new Vector3(0.52f, 3.4f, 0.3f), rock, true);
                if (i % 4 == 0) Prim(PrimitiveType.Sphere, secret, "Crystal" + i, new Vector3(x, top + 2.2f, 17.05f), new Vector3(0.2f, 0.4f, 0.2f), cold, false);
            }
            // Cave: x -28..-40, z 12..24, floor y -4.
            Box(secret, "CaveFloor", new Vector3(-34, -4.2f, 18), new Vector3(12.3f, 0.4f, 12.3f), rock, true);
            for (int i = 0; i < 22; i++)
            {
                float a = i * Mathf.PI * 2f / 22f;
                Vector3 p = new Vector3(-34 + Mathf.Cos(a) * 6.2f, -2.5f + (float)rng.NextDouble() * 2f, 18 + Mathf.Sin(a) * 6.2f);
                if (Mathf.Abs(p.z - 18) < 1.8f && p.x > -30f) continue; // keep the way in clear
                GameObject r = Box(secret, "Rock" + i, p, new Vector3(2.5f, 4f + (float)rng.NextDouble() * 3f, 2.5f), rock, true);
                r.transform.localRotation = Quaternion.Euler((float)rng.NextDouble() * 30f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 30f);
            }
            Box(secret, "CaveRoof", new Vector3(-34, 1.5f, 18), new Vector3(14f, 1f, 14f), rock, true);
            for (int i = 0; i < 9; i++)
                Prim(PrimitiveType.Sphere, secret, "CaveCrystal" + i, new Vector3(-30 - (float)rng.NextDouble() * 8f, -3.7f, 13.5f + (float)rng.NextDouble() * 9f),
                     new Vector3(0.3f, 0.9f, 0.3f), cold, false);
            RoomWarp(secret, "Warp_To_Temple", new Vector3(-38.5f, -4, 18), Vector3.left, sp, 7, _arrDesertTemple, Vector3.forward, hm);

            // --- Kitchen: counter, table, the fridge to the desert ---
            Box(h, "Counter", new Vector3(7.5f, 0.45f, 10.6f), new Vector3(8.4f, 0.9f, 0.9f), wood, true);
            Box(h, "KitchenTable", new Vector3(7f, 0.75f, 17f), new Vector3(1.4f, 0.08f, 2.2f), wood, true);
            PortalCabinet(h, "Fridge", new Vector3(11.0f, 0, 16f), Vector3.left, 1.0f, 2.1f, 0.85f, white, cold, false, _arrDesertOasis, sp, 7);

            // --- Back room: the grandfather clock to the Menger fractal ---
            Material clockBody = SolidMat("House_ClockWood", new Color(0.18f, 0.07f, 0.03f), 3, sp, 0.8f, 5f);
            PortalCabinet(h, "GrandfatherClock", new Vector3(-6f, 0, 29.25f), Vector3.back, 0.9f, 2.4f, 0.6f, clockBody, glow, false, _arrMenger, sp, 3);
            Box(h, "ClockHood", new Vector3(-6f, 2.85f, 29.6f), new Vector3(0.9f, 0.9f, 0.55f), clockBody, true);
            Transform face = HouseShard(h, "ClockFace", 5, new Vector3(-6f, 2.85f, 29.2f), Quaternion.identity, sm);
            face.localScale = Vector3.one * 0.6f;

            // --- Gallery: wardrobe to the Box fractal, lever, secret room ---
            Material wardrobe = SolidMat("House_Wardrobe", new Color(0.15f, 0.08f, 0.12f), 4, sp, 1.0f, 3f);
            PortalCabinet(h, "Wardrobe", new Vector3(-11.05f, 4f, 28f), Vector3.right, 1.3f, 2.4f, 0.8f, wardrobe, glow, false, _arrBox, sp, 2);
            // Sliding panel over the hole in the back wall (x -5.7..-4.3, y 4..6.4).
            GameObject panel = Box(h, "SlidingPanel", new Vector3(-5f, 5.2f, 29.8f), new Vector3(1.5f, 2.45f, 0.15f), wallM, true);
            MechDoor slide = FractalEditorUtil.AddUdonSharp<MechDoor>(panel);
            slide.openOffset = new Vector3(1.6f, 0, 0);
            FractalEditorUtil.SyncProxy(slide);
            GameObject leverBase = Box(h, "LeverBase", new Vector3(-3.2f, 5.1f, 29.8f), new Vector3(0.3f, 0.3f, 0.1f), wood, true);
            Transform leverArm = Child(leverBase.transform, "Pivot", Vector3.zero);
            Box(leverArm, "Arm", new Vector3(0, 0.9f, -1.5f), new Vector3(0.25f, 2f, 0.6f), glow, false);
            MechSwitch lsw = FractalEditorUtil.AddUdonSharp<MechSwitch>(leverBase);
            lsw.doors = new[] { slide };
            lsw.lever = leverArm;
            lsw.leverOnAngles = new Vector3(0, 0, -60f);
            FractalEditorUtil.SyncProxy(lsw);
            // A second switch inside, so nobody gets shut in.
            GameObject innerSw = Box(h, "LeverInside", new Vector3(-6.6f, 5.1f, 30.25f), new Vector3(0.3f, 0.3f, 0.1f), glow, true);
            MechSwitch isw = FractalEditorUtil.AddUdonSharp<MechSwitch>(innerSw);
            isw.doors = new[] { slide };
            FractalEditorUtil.SyncProxy(isw);
            // Secret room z 30..34, x -8..-2, floor y 4; the painting leads to the Bulb.
            Box(h, "SecretFloor", new Vector3(-5, 3.8f, 32.1f), new Vector3(6.3f, 0.4f, 4.2f), floorM, true);
            Box(h, "SecretWallW", new Vector3(-8, 6f, 32.1f), new Vector3(0.3f, 4f, 4.2f), wallM, true);
            Box(h, "SecretWallE", new Vector3(-2, 6f, 32.1f), new Vector3(0.3f, 4f, 4.2f), wallM, true);
            Box(h, "SecretWallN", new Vector3(-5, 6f, 34.15f), new Vector3(6.3f, 4f, 0.3f), wallM, true);
            Box(h, "SecretRoof", new Vector3(-5, 8.15f, 32.1f), new Vector3(6.3f, 0.3f, 4.2f), wallM, true);
            Prim(PrimitiveType.Sphere, h, "SecretLamp", new Vector3(-5, 7.6f, 32f), Vector3.one * 0.35f, glow, false);
            RoomWarp(h, "Painting_To_Bulb", new Vector3(-5, 4f, 33.6f), Vector3.forward, sp, 1, _arrBulb, Vector3.right, hm);

            // Era flips: the wallpaper is new, then rotten, then new again.
            Transform eraNew = Child(h, "Era_New", Vector3.zero);
            Transform eraOld = Child(h, "Era_Rotten", Vector3.zero);
            for (int i = 0; i < 6; i++)
            {
                float z = 11f + i * 1.8f;
                Box(eraNew, "Paper" + i, new Vector3(-11.83f, 2.2f, z), new Vector3(0.04f, 3.2f, 0.25f), glow, false);
                Box(eraOld, "Board" + i, new Vector3(-11.8f, 1.2f + (i % 3) * 0.8f, z), new Vector3(0.06f, 0.2f, 1.6f), wood, false).transform.localRotation = Quaternion.Euler(20f * ((i % 2) * 2 - 1), 0, 0);
            }

            // The roof and upstairs rooms, drifting away in pieces.
            ShatterDrift sd = BuildShardField(h, "Shards", sm, 30, new Vector3(0, 16f, 22f), new Vector3(16f, 8f, 14f), 606, 0.8f, 1.6f);
            sd.eraA = new[] { eraNew.gameObject };
            sd.eraB = new[] { eraOld.gameObject };
            FractalEditorUtil.SyncProxy(sd);
        }

        // ------------------------------------------------------------------
        // Space 7: the vast desert. Local frame `d`: +z away from the main
        // room. The "ever down" stairs (z 0..14) come out on the sand at
        // z 18, by a stone arch home. Dunes, obelisks, a decoy pyramid, a dusk
        // sky full of drifting house fragments, an oasis with a fridge home.
        // The real temple is underground: touch the glowing glyph on the
        // obelisk by the stone ring and the trapdoor slides open.
        // ------------------------------------------------------------------
        static void BuildDesert(Transform d)
        {
            const int sp = 7;
            Material sand = SolidMat("Desert_Sand", new Color(0.62f, 0.42f, 0.22f), 3, sp, 0.35f, 0.5f);
            Material stone = Cyber(SolidMat("Desert_Stone", new Color(0.40f, 0.30f, 0.20f), 3, sp, 0.9f, 1.5f), 0.5f);
            Material temple = Cyber(SolidMat("Desert_Temple", new Color(0.16f, 0.10f, 0.08f), 3, sp, 1.6f, 1f), 0.9f);
            Material glyph = Surface("Desert_Glyph", 2, sp, new Vector4(0, 1, 0, 2f), 0f, 4f);
            Material water = Surface("Desert_Water", 2, sp, new Vector4(1, 0, 1, 0.5f), 0f, 3f);
            Material leaf = SolidMat("Desert_Leaf", new Color(0.1f, 0.45f, 0.15f), 2, sp, 1.0f, 4f);
            Material white = SolidMat("Desert_Fridge", new Color(0.85f, 0.88f, 0.9f), 2, sp, 0.3f, 4f);
            Material sun = Surface("Desert_Sun", 3, sp, new Vector4(0, 1, 0, 0.3f), 0f, 4f);
            Material sky = Sky("Desert_Sky", 3);
            sky.SetColor("_SkyTop", new Color(0.10f, 0.03f, 0.12f));
            sky.SetColor("_SkyBottom", new Color(0.45f, 0.14f, 0.05f));
            EditorUtility.SetDirty(sky);
            Mats dm = PuzzleMats("Desert", 3, sp);

            Prim(PrimitiveType.Sphere, d, "SkyDome", new Vector3(0, 0, 200), Vector3.one * 1400f, sky, false);
            Prim(PrimitiveType.Sphere, d, "Sun", new Vector3(-150, 45, 600), Vector3.one * 90f, sun, false);

            // Sand, with a 3 x 6 m hole for the trapdoor (x 28.5..31.5, z 88.5..94.5).
            // It starts at z 15, past the end of the stairs hallway.
            Box(d, "Sand_S", new Vector3(0, -0.2f, 51.75f), new Vector3(600, 0.4f, 73.5f), sand, true);
            Box(d, "Sand_N", new Vector3(0, -0.2f, 354.75f), new Vector3(600, 0.4f, 520.5f), sand, true);
            Box(d, "Sand_W", new Vector3(-135.75f, -0.2f, 91.5f), new Vector3(328.5f, 0.4f, 6f), sand, true);
            Box(d, "Sand_E", new Vector3(165.75f, -0.2f, 91.5f), new Vector3(268.5f, 0.4f, 6f), sand, true);

            // Dunes (mesh colliders follow the squashed shape).
            System.Random rng = new System.Random(77);
            int made = 0, tries = 0;
            while (made < 16 && tries++ < 500)
            {
                Vector3 p = new Vector3((float)(rng.NextDouble() * 2 - 1) * 200f, -3f, 30f + (float)rng.NextDouble() * 330f);
                if (Mathf.Abs(p.x - 30f) < 45f && p.z > 50f && p.z < 170f) continue;   // temple area
                if (Mathf.Abs(p.x + 40f) < 50f && Mathf.Abs(p.z - 60f) < 50f) continue; // oasis
                if (Mathf.Abs(p.x) < 50f && p.z < 80f) continue;                         // arrival
                if (Mathf.Abs(p.x) < 80f && Mathf.Abs(p.z - 220f) < 80f) continue;       // pyramid
                GameObject dune = Prim(PrimitiveType.Sphere, d, "Dune" + made, p,
                    new Vector3(40f + (float)rng.NextDouble() * 50f, 10f + (float)rng.NextDouble() * 8f, 40f + (float)rng.NextDouble() * 50f), sand, false);
                dune.AddComponent<MeshCollider>();
                made++;
            }

            // Obelisks. The one by the stone ring has the glyph switch.
            Vector3[] obelisks = { new Vector3(14, 0, 40), new Vector3(-22, 0, 85), new Vector3(52, 0, 70), new Vector3(26, 0, 86), new Vector3(8, 0, 130) };
            GameObject glyphStone = null;
            for (int i = 0; i < obelisks.Length; i++)
            {
                Transform o = Child(d, "Obelisk" + i, obelisks[i]);
                Box(o, "Shaft", new Vector3(0, 4.5f, 0), new Vector3(1.6f, 9f, 1.6f), stone, true);
                Box(o, "Tip", new Vector3(0, 9.3f, 0), new Vector3(1.1f, 1.1f, 1.1f), glyph, false).transform.localRotation = Quaternion.Euler(45, 0, 45);
                for (int g = 0; g < 4; g++)
                    Box(o, "Glyph" + g, new Vector3(0, 3f + g * 1.4f, -0.82f), new Vector3(0.5f, 0.5f, 0.04f), glyph, false);
                if (i == 3)
                    glyphStone = Box(o, "GlyphSwitch", new Vector3(0, 1.4f, -0.85f), new Vector3(0.6f, 0.6f, 0.1f), glyph, true);
            }

            // Stone ring and trapdoor.
            Transform ring = Child(d, "StoneRing", new Vector3(30, 0, 91.5f));
            Box(ring, "RimW", new Vector3(-1.75f, 0.2f, 0), new Vector3(0.5f, 0.4f, 7f), stone, true);
            Box(ring, "RimE", new Vector3(1.75f, 0.2f, 0), new Vector3(0.5f, 0.4f, 7f), stone, true);
            Box(ring, "RimS", new Vector3(0, 0.2f, -3.25f), new Vector3(3f, 0.4f, 0.5f), stone, true);
            GameObject trap = Box(ring, "Trapdoor", new Vector3(0, -0.1f, 0), new Vector3(3f, 0.2f, 6f), stone, true);
            for (int g = 0; g < 3; g++)
                Box(trap.transform, "Mark" + g, new Vector3(0, 0.55f, -0.3f + g * 0.3f), new Vector3(0.5f, 0.1f, 0.05f), glyph, false);
            MechDoor trapDoor = FractalEditorUtil.AddUdonSharp<MechDoor>(trap);
            trapDoor.openOffset = new Vector3(3.3f, -0.25f, 0);
            trapDoor.speed = 0.6f;
            FractalEditorUtil.SyncProxy(trapDoor);
            if (glyphStone != null)
            {
                MechSwitch gs = FractalEditorUtil.AddUdonSharp<MechSwitch>(glyphStone);
                gs.doors = new[] { trapDoor };
                FractalEditorUtil.SyncProxy(gs);
            }

            // Underground: stairs (z 88.5 -> 94.5, down to y -6), cave
            // corridor (to z 110), stairs to y -9, the temple hall.
            Transform under = Child(d, "Underground", Vector3.zero);
            for (int i = 0; i < 20; i++)
            {
                float top = -(i + 1) * 0.3f;
                Box(under, "Stair" + i, new Vector3(30, top - 0.2f, 88.5f + (i + 0.5f) * 0.3f), new Vector3(3f, 0.4f, 0.32f), stone, true);
            }
            Box(under, "ShaftW", new Vector3(28.35f, -3.2f, 91.5f), new Vector3(0.3f, 6.4f, 6f), temple, true);
            Box(under, "ShaftE", new Vector3(31.65f, -3.2f, 91.5f), new Vector3(0.3f, 6.4f, 6f), temple, true);
            Box(under, "ShaftS", new Vector3(30, -3.2f, 88.35f), new Vector3(3.6f, 6.4f, 0.3f), temple, true);
            GameObject inside = Box(under, "GlyphSwitch_Inside", new Vector3(28.55f, -4.5f, 93.8f), new Vector3(0.1f, 0.5f, 0.5f), glyph, true);
            MechSwitch gi = FractalEditorUtil.AddUdonSharp<MechSwitch>(inside);
            gi.doors = new[] { trapDoor };
            FractalEditorUtil.SyncProxy(gi);

            Box(under, "CaveFloor", new Vector3(30, -6.2f, 102.25f), new Vector3(4.6f, 0.4f, 15.5f), temple, true);
            Box(under, "CaveCeiling", new Vector3(30, -1.9f, 102.25f), new Vector3(4.6f, 0.4f, 15.5f), temple, true);
            for (int i = 0; i < 16; i++)
            {
                float z = 95f + i;
                foreach (int side in new[] { -1, 1 })
                {
                    GameObject r = Box(under, "CaveRock" + i + "_" + (side < 0 ? "W" : "E"), new Vector3(30 + side * (2.2f + (float)rng.NextDouble() * 0.3f), -4f, z),
                                       new Vector3(0.8f, 4.4f, 1.2f), stone, true);
                    r.transform.localRotation = Quaternion.Euler((float)rng.NextDouble() * 10f, (float)rng.NextDouble() * 40f - 20f, (float)rng.NextDouble() * 10f);
                }
                if (i % 3 == 0) Prim(PrimitiveType.Sphere, under, "CaveGlow" + i, new Vector3(30 - 1.6f, -3.4f, z), new Vector3(0.2f, 0.4f, 0.2f), glyph, false);
            }
            for (int i = 0; i < 10; i++)
            {
                float top = -6f - (i + 1) * 0.3f;
                Box(under, "TempleStair" + i, new Vector3(30, top - 0.2f, 110f + (i + 0.5f) * 0.3f), new Vector3(4f, 0.4f, 0.32f), stone, true);
                Box(under, "TempleStairCeil" + i, new Vector3(30, top + 4.3f, 110f + (i + 0.5f) * 0.3f), new Vector3(4.6f, 0.4f, 0.32f), temple, true);
            }
            Box(under, "TempleStairW", new Vector3(27.85f, -6f, 111.5f), new Vector3(0.3f, 8f, 3f), temple, true);
            Box(under, "TempleStairE", new Vector3(32.15f, -6f, 111.5f), new Vector3(0.3f, 8f, 3f), temple, true);

            Transform hall = Child(under, "TempleHall", new Vector3(30, -9f, 113f));
            Box(hall, "Floor", new Vector3(0, -0.2f, 13.5f), new Vector3(24.6f, 0.4f, 27.3f), temple, true);
            Box(hall, "Ceiling", new Vector3(0, 8.2f, 13.5f), new Vector3(24.6f, 0.4f, 27.3f), temple, true);
            WallWithDoors(hall, "Front", new Vector3(0, 0, 0), false, 24.6f, 8f, 0.3f, new[] { 0f }, 4f, 4.2f, temple);
            Box(hall, "Back", new Vector3(0, 4f, 27.15f), new Vector3(24.6f, 8f, 0.3f), temple, true);
            Box(hall, "West", new Vector3(-12.15f, 4f, 13.5f), new Vector3(0.3f, 8f, 27.3f), temple, true);
            Box(hall, "East", new Vector3(12.15f, 4f, 13.5f), new Vector3(0.3f, 8f, 27.3f), temple, true);
            for (int i = 0; i < 5; i++)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    string sn = side < 0 ? "W" : "E";
                    Prim(PrimitiveType.Cylinder, hall, "Pillar" + i + sn, new Vector3(side * 6f, 4f, 4f + i * 4.5f), new Vector3(1.4f, 4f, 1.4f), stone, true);
                    Box(hall, "PillarGlyph" + i + sn, new Vector3(side * 6f, 2.2f, 4f + i * 4.5f - 0.72f), new Vector3(0.4f, 0.4f, 0.04f), glyph, false);
                }
                Box(hall, "WallGlyphW" + i, new Vector3(-11.98f, 5f, 4f + i * 4.5f), new Vector3(0.04f, 1.2f, 0.6f), glyph, false);
                Box(hall, "WallGlyphE" + i, new Vector3(11.98f, 5f, 4f + i * 4.5f), new Vector3(0.04f, 1.2f, 0.6f), glyph, false);
            }
            Box(hall, "Altar", new Vector3(0, 0.5f, 22.5f), new Vector3(4f, 1f, 2f), stone, true);
            Prim(PrimitiveType.Sphere, hall, "AltarOrb", new Vector3(0, 1.6f, 22.5f), Vector3.one * 0.8f, glyph, false);
            RoomWarp(hall, "Altar_To_House", new Vector3(0, 0, 25.5f), Vector3.forward, sp, 6, _arrHouseSecret, Vector3.back, dm);

            // Decoy pyramid (solid, nothing inside).
            for (int k = 0; k < 10; k++)
            {
                float s = 60f - k * 6f;
                Box(d, "Pyramid" + k, new Vector3(0, k * 3f + 1.5f, 220f), new Vector3(s, 3f, s), stone, true);
            }

            // Oasis with a fridge home (door left open).
            Transform oasis = Child(d, "Oasis", new Vector3(-40, 0, 60));
            Prim(PrimitiveType.Cylinder, oasis, "Pond", new Vector3(0, 0.02f, -6f), new Vector3(14f, 0.02f, 10f), water, false);
            for (int i = 0; i < 5; i++)
            {
                float a = i * 1.3f;
                Vector3 b = new Vector3(Mathf.Cos(a) * 9f, 0, -6f + Mathf.Sin(a) * 7f);
                GameObject trunk = Prim(PrimitiveType.Cylinder, oasis, "Palm" + i, b + new Vector3(0, 3f, 0), new Vector3(0.4f, 3f, 0.4f), stone, true);
                trunk.transform.localRotation = Quaternion.Euler(8f, a * 57f, 0);
                for (int l = 0; l < 6; l++)
                {
                    Quaternion q = Quaternion.Euler(25f, l * 60f, 0);
                    GameObject lf = Box(oasis, "Palm" + i + "_Leaf" + l, b + new Vector3(0, 6f, 0) + q * new Vector3(0, 0, 1.8f), new Vector3(0.6f, 0.08f, 4f), leaf, false);
                    lf.transform.localRotation = q;
                }
            }
            PortalCabinet(oasis, "Fridge", new Vector3(0, 0, 4.5f), Vector3.back, 1.0f, 2.1f, 0.85f, white, glyph, true, _arrHouseKitchen, sp, 6);

            // House fragments drifting across the dusk sky.
            BuildShardField(d, "Shards", MakeShardMats("Desert", sp), 26, new Vector3(0, 40f, 140f), new Vector3(120f, 25f, 110f), 707, 2f, 5f);
        }

        // Funhouse mirror material (for a VRC Mirror Reflection).
        // Sporadic cyber-psychedelic patches on a wall/pillar material (PsySurface).
        static Material Cyber(Material m, float amount, float patchSize = 2.5f)
        {
            m.SetFloat("_Cyber", amount);
            m.SetFloat("_CyberScale", patchSize);
            EditorUtility.SetDirty(m);
            return m;
        }

        // Every AddAmbientMusic source, handed to SpaceMusic at the end of Build().
        static readonly List<AudioSource> _ambientMusic = new List<AudioSource>();

        static void BuildSpaceMusic(Transform logic, NexusSpaceManager manager, Transform[] spaces)
        {
            AudioSource[] bySpace = new AudioSource[spaces.Length];
            foreach (AudioSource a in _ambientMusic)
            {
                if (a == null) continue;
                for (int i = 0; i < spaces.Length; i++)
                    if (a.transform.IsChildOf(spaces[i]) && bySpace[i] == null) { bySpace[i] = a; break; }
            }
            GameObject go = Child(logic, "SpaceMusic", Vector3.zero).gameObject;
            SpaceMusic sm = FractalEditorUtil.AddUdonSharp<SpaceMusic>(go);
            sm.manager = manager;
            sm.tracks = bySpace;
            FractalEditorUtil.SyncProxy(sm);
            _ambientMusic.Clear();
        }

        static Material WarpMirrorMat(string name, int space)
        {
            Material m = MatAsset("FractalWorld/WarpMirror", name);
            SetStencil(m, space);
            EditorUtility.SetDirty(m);
            return m;
        }

        // ------------------------------------------------------------------
        // Spaces 1-3: fractal chambers. The fractal is turned inside-out
        // around a core point (shader chamber mode), so its surface wraps all
        // around you like a cavern. The core point drifts, so the walls keep
        // reshaping. Sizes were checked numerically: the open space around
        // the centre is at least about 20 m (Bulb, Box) or 14 m (Menger).
        //   metresPerUnit: world metres per fractal unit.
        //   bound:         bounding radius of the fractal (fractal units).
        //   core, wander:  inversion point inside the solid, and its drift.
        // Quest / Android has no raymarching: it gets a sky dome and the
        // fractal mesh as a floating "heart" above the puzzle.
        // ------------------------------------------------------------------
        static void BuildChamber(Transform space, int id, string label, int fractalType, int palette, Vector3 centre,
                                 float metresPerUnit, float bound, Vector3 core, float wander, bool wanderAxis,
                                 float meshRadius, float fog)
        {
            const float volumeSize = 640f;
            Transform pc = Child(space, "PC_Only", Vector3.zero);
            Transform quest = Child(space, "Quest_Only", Vector3.zero);

            float zoom = volumeSize / metresPerUnit; // fractal units per object unit
            Material vol = Volume(label + "_Volume", fractalType, palette, centre / volumeSize, zoom, bound, true, fog);
            vol.SetFloat("_Chamber", 1f);
            vol.SetVector("_ChamberCore", core);
            vol.SetFloat("_ChamberWander", wander);
            vol.SetFloat("_ChamberWanderAxis", wanderAxis ? 1f : 0f);
            vol.SetFloat("_ChamberSpeed", 1f);
            vol.SetFloat("_Spin", 0.01f);
            // The room folds onto itself and breathes; roots grow up to the paths.
            vol.SetFloat("_Fold", 1f);
            vol.SetFloat("_FoldSpeed", 0.03f);
            vol.SetFloat("_Breathe", fractalType == 2 ? 0.12f : 0.2f);
            vol.SetFloat("_Roots", 1f);
            vol.SetFloat("_RootSpace", id);
            vol.SetFloat("_RootBlend", 4f);
            EditorUtility.SetDirty(vol);
            Prim(PrimitiveType.Cube, pc, label + "_FractalChamber", Vector3.zero, Vector3.one * volumeSize, vol, false);

            Material sky = Sky(label + "_Sky", palette);
            Prim(PrimitiveType.Sphere, quest, label + "_SkyDome", Vector3.zero, Vector3.one * 900f, sky, false);
            string meshName = fractalType == 0 ? "Mandelbulb" : (fractalType == 1 ? "Mandelbox" : "Menger");
            GameObject meshAsset = AssetDatabase.LoadAssetAtPath<GameObject>(FractalEditorUtil.Root + "/Meshes/" + meshName + ".obj");
            if (meshAsset != null)
            {
                GameObject m = (GameObject)PrefabUtility.InstantiatePrefab(meshAsset, quest);
                m.name = label + "_FractalHeart";
                m.transform.localPosition = centre + new Vector3(0, 18f, 0);
                m.transform.localScale = Vector3.one * (6f / meshRadius);
                Material mm = MeshMat(label + "_Mesh", palette);
                foreach (Renderer r in m.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = mm;
            }
        }

        // ------------------------------------------------------------------
        // Puzzle boxes. Each room: a hub at the Nexus door, three keys, a
        // pedestal that lights one lamp per key, a fall loop, and a reward.
        // Falling never kills you: you drop back in from above.
        // ------------------------------------------------------------------

        // BULB: "The door that turns you around".
        //  Key A, key B: islands that the shifting bridge reaches now and then.
        //  Key C: a floating island too high for the bridge. Only the warp
        //         frame on island B leads there.
        //  The frame on the hub turns you around: you walk out of it facing
        //  the way you came.
        //  Reward: a frame on the north pad that leads into the Box room.
        static void BuildBulbPuzzle()
        {
            const int id = 1;
            Mats m = PuzzleMats("Bulb", 1, id);
            Transform p = _proom[id];
            Vector3 o = RoomOffset[id];

            Box(p, "Hub", new Vector3(9.3f, -0.2f, 0), new Vector3(10, 0.4f, 10), m.pad, true);
            GameObject[] lights = Pedestal(p, new Vector3(6f, 0, -3.5f), m);
            Transform fall = Child(p, "FallTarget_Hub", new Vector3(9.3f, 10f, 0));

            Transform landA = Island(p, "IslandA", new Vector3(30, 3, 12), new Vector3(8, 0.6f, 8), m.pad);
            Transform landB = Island(p, "IslandB", new Vector3(34, -2, -10), new Vector3(8, 0.6f, 8), m.pad);
            Island(p, "IslandC", new Vector3(22, 12, -2), new Vector3(6, 0.6f, 6), m.pad);

            Transform keyA = Key(p, "KeyA", new Vector3(30, 4.2f, 13.5f), m.key);
            Transform keyB = Key(p, "KeyB", new Vector3(34, -0.8f, -8.5f), m.key);
            Transform keyC = Key(p, "KeyC", new Vector3(23, 13.2f, -2), m.key);

            // Island B -> island C.
            WarpFrame(p, "Warp_B_to_C", new Vector3(34, -2, -12.5f), Vector3.back,
                      Child(p, "Warp_B_to_C_Exit", new Vector3(20, 12, -2)), Vector3.right, id, m);
            // Hub frame that turns you around (exit = same place, reversed).
            WarpFrame(p, "Warp_TurnAround", new Vector3(11.5f, 0, -2.5f), Vector3.back,
                      Child(p, "Warp_TurnAround_Exit", new Vector3(11.5f, 0, -2.5f)), Vector3.forward, id, m);

            // Shifting bridge. It stays low (y <= 6), so island C is out of reach.
            ShiftingPath path = BuildShiftingPath(p, id, "Bulb", 1, new Vector3(15.5f, 0, 0), Vector3.right, false,
                o + new Vector3(16.5f, -6f, -18f), o + new Vector3(44f, 6f, 18f), new[] { landA, landB }, 26);
            Roots(p, id, path,
                new[] { new Vector3(9.3f, 0, 0), new Vector3(30, 3, 12), new Vector3(34, -2, -10), new Vector3(22, 12, -2), new Vector3(12, 0, 12) },
                new[] { 3f, 1.8f, 1.8f, 1.5f, 1.5f });

            // Reward: north bridge to a pad with a frame into the Box room.
            Box(p, "GateBridge", new Vector3(12, -0.2f, 7.25f), new Vector3(2.4f, 0.4f, 4.5f), m.pad, true);
            Box(p, "GatePad", new Vector3(12, -0.2f, 12), new Vector3(5, 0.4f, 5), m.pad, true);
            GameObject gate = RoomWarp(p, "Warp_To_Box", new Vector3(12, 0, 12), Vector3.forward, id, 2,
                                       Child(_proom[2], "Arrival_FromBulb", new Vector3(12, 0, 13.5f)), Vector3.forward, m);

            // Fold top stays below island C (12 m), so falling cannot skip its warp.
            MakePuzzle(p, id, new[] { keyA, keyB, keyC }, lights, new[] { gate }, -12f, fall, null, -1,
                       10f, o + new Vector3(24, 0, 0));
        }

        // BOX: "The endless bridge".
        //  Key A sits at the end of a straight bridge. Walk toward it and the
        //  bridge loops: you never get closer. (Walking back is fine.)
        //  The warp frame on island B puts you on the bridge past the loop.
        //  Key B, key C: islands that the shifting bridge reaches.
        //  Reward: a frame on the west pad that leads into the Menger room.
        static void BuildBoxPuzzle()
        {
            const int id = 2;
            Mats m = PuzzleMats("Box", 2, id);
            Transform p = _proom[id];
            Vector3 o = RoomOffset[id];

            Box(p, "Hub", new Vector3(0, -0.2f, 9.3f), new Vector3(10, 0.4f, 10), m.pad, true);
            GameObject[] lights = Pedestal(p, new Vector3(3.5f, 0, 6f), m);
            Transform fall = Child(p, "FallTarget_Hub", new Vector3(0, 10f, 9.3f));

            // Arrival pad for the gate from the Bulb room, and its bridge.
            Box(p, "BulbGatePad", new Vector3(12, -0.2f, 12), new Vector3(5, 0.4f, 5), m.pad, true);
            Box(p, "BulbGateBridge", new Vector3(7.25f, -0.2f, 12), new Vector3(4.5f, 0.4f, 2.4f), m.pad, true);

            // Endless bridge (z 14.3 -> 38) to island A.
            Box(p, "EndlessBridge", new Vector3(0, -0.2f, 26.15f), new Vector3(2.4f, 0.4f, 23.7f), m.pad, true);
            Island(p, "IslandA", new Vector3(0, 0, 41), new Vector3(6, 0.6f, 6), m.pad);
            Transform loopSrc = Child(p, "BridgeLoop", new Vector3(0, 0, 24));
            Transform loopDst = Child(p, "BridgeLoop_Exit", new Vector3(0, 0, 17));
            Portal(loopSrc, loopDst, 1.3f, 3.5f, id);

            Transform landB = Island(p, "IslandB", new Vector3(-16, 4, 30), new Vector3(7, 0.6f, 7), m.pad);
            Transform landC = Island(p, "IslandC", new Vector3(-16, -3, 18), new Vector3(7, 0.6f, 7), m.pad);

            Transform keyA = Key(p, "KeyA", new Vector3(0, 1.2f, 42), m.key);
            Transform keyB = Key(p, "KeyB", new Vector3(-16, 5.2f, 29), m.key);
            Transform keyC = Key(p, "KeyC", new Vector3(-16, -1.8f, 18), m.key);

            // Island B -> the far part of the endless bridge.
            WarpFrame(p, "Warp_B_to_Bridge", new Vector3(-16, 4, 32), Vector3.forward,
                      Child(p, "Warp_B_to_Bridge_Exit", new Vector3(0, 0, 30)), Vector3.forward, id, m);

            ShiftingPath path = BuildShiftingPath(p, id, "Box", 2, new Vector3(-6.2f, 0, 13f), Vector3.left, false,
                o + new Vector3(-30f, -6f, 12.5f), o + new Vector3(-6f, 10f, 38f), new[] { landB, landC }, 26);
            Roots(p, id, path,
                new[] { new Vector3(0, 0, 9.3f), new Vector3(0, 0, 41), new Vector3(-16, 4, 30), new Vector3(-16, -3, 18), new Vector3(0, 0, 30), new Vector3(12, 0, 12) },
                new[] { 3f, 1.8f, 1.8f, 1.8f, 1f, 1.5f });

            // Reward: west pad with a frame into the Menger room.
            Box(p, "GateBridge", new Vector3(-6.25f, -0.2f, 8), new Vector3(2.5f, 0.4f, 2.4f), m.pad, true);
            Box(p, "GatePad", new Vector3(-10, -0.2f, 8), new Vector3(5, 0.4f, 5), m.pad, true);
            GameObject gate = RoomWarp(p, "Warp_To_Menger", new Vector3(-10, 0, 8), Vector3.left, id, 3,
                                       Child(_proom[3], "Arrival_FromBox", new Vector3(-10, 0, 8.5f)), Vector3.back, m);

            // Fold drops never land past the bridge loop (or on island A), so
            // falling cannot skip the warp to key A.
            MakePuzzle(p, id, new[] { keyA, keyB, keyC }, lights, new[] { gate }, -12f, fall, null, -1,
                       12f, o + new Vector3(0, 0, 12));
            PuzzleBox pbBox = _puzzles[_puzzles.Count - 1];
            pbBox.foldBlockMin = o + new Vector3(-4f, 0, 23.5f);
            pbBox.foldBlockMax = o + new Vector3(4f, 0, 46f);
            FractalEditorUtil.SyncProxy(pbBox);
        }

        // MENGER: "Falling up".
        //  Key A sits on top of a tall column inside a staircase that never
        //  ends: climb four flights and you are back at the first one.
        //  The only way up is down: until you have key A, falling drops you
        //  onto the column.
        //  Key B: an island that the shifting bridge reaches.
        //  Key C: the small closet on the hub is bigger inside. Its back
        //         frame opens onto a wide island.
        //  Reward: a frame on the hub that leads back to the Bulb room.
        static void BuildMengerPuzzle()
        {
            const int id = 3;
            Mats m = PuzzleMats("Menger", 3, id);
            Transform p = _proom[id];
            Vector3 o = RoomOffset[id];

            Box(p, "Hub", new Vector3(-9.3f, -0.2f, 0), new Vector3(10, 0.4f, 10), m.pad, true);
            Box(p, "BoxGatePad", new Vector3(-10, -0.2f, 7.75f), new Vector3(5, 0.4f, 5.5f), m.pad, true);
            GameObject[] lights = Pedestal(p, new Vector3(-6f, 0, 3.5f), m);
            Transform fall = Child(p, "FallTarget_Hub", new Vector3(-9.3f, 10f, 0));

            // Endless staircase around a column (centre S, square ring of side 8).
            Vector3 s = new Vector3(-19.5f, 0, 0);
            PenroseStairs(p, s, 4f, 1.8f, m, id);
            Box(p, "Column", s + new Vector3(0, 4.5f, 0), new Vector3(3, 9, 3), m.pad, true);
            Transform keyA = Key(p, "KeyA", s + new Vector3(0, 9.7f, 0), m.key);
            Transform fallColumn = Child(p, "FallTarget_Column", s + new Vector3(0, 15f, 0));

            Transform landB = Island(p, "IslandB", new Vector3(-24, 2, -13), new Vector3(7, 0.6f, 7), m.pad);
            Transform keyB = Key(p, "KeyB", new Vector3(-24, 3.2f, -14), m.key);
            ShiftingPath path = BuildShiftingPath(p, id, "Menger", 3, new Vector3(-9.3f, 0, -6.2f), Vector3.back, false,
                o + new Vector3(-32f, -4f, -18f), o + new Vector3(-4.5f, 10f, -6.5f), new[] { landB }, 22);
            Roots(p, id, path,
                new[] { new Vector3(-9.3f, 0, 0), s, new Vector3(-24, 2, -13), new Vector3(-26, 8, 10), new Vector3(-10, 0, 7.75f) },
                new[] { 3f, 2.5f, 1.8f, 1.8f, 1.5f });

            // Closet: 3 x 3 m outside, door facing west, a frame at the back.
            Transform c = Child(p, "Closet", new Vector3(-6.2f, 0, -3f));
            Box(c, "Back", new Vector3(1.35f, 1.6f, 0), new Vector3(0.3f, 3.2f, 3f), m.pad, true);
            Box(c, "Left", new Vector3(0, 1.6f, -1.35f), new Vector3(3f, 3.2f, 0.3f), m.pad, true);
            Box(c, "Right", new Vector3(0, 1.6f, 1.35f), new Vector3(3f, 3.2f, 0.3f), m.pad, true);
            Box(c, "Roof", new Vector3(0, 3.35f, 0), new Vector3(3.2f, 0.3f, 3.2f), m.pad, true);
            Box(c, "FrontL", new Vector3(-1.35f, 1.6f, -1.1f), new Vector3(0.3f, 3.2f, 0.8f), m.pad, true);
            Box(c, "FrontR", new Vector3(-1.35f, 1.6f, 1.1f), new Vector3(0.3f, 3.2f, 0.8f), m.pad, true);
            Box(c, "FrontTop", new Vector3(-1.35f, 2.85f, 0), new Vector3(0.3f, 0.7f, 1.4f), m.pad, true);
            Island(p, "IslandC", new Vector3(-26, 8, 10), new Vector3(8, 0.6f, 8), m.pad);
            Transform keyC = Key(p, "KeyC", new Vector3(-28, 9.2f, 10), m.key);
            WarpFrame(c, "Warp_Closet", new Vector3(0.8f, 0, 0), Vector3.right,
                      Child(p, "Warp_Closet_Exit", new Vector3(-22.8f, 8, 10)), Vector3.left, id, m, 1.0f, 2.6f);

            // Reward: a frame back to the Bulb room (closes the loop of rooms).
            GameObject home = RoomWarp(p, "Warp_To_Bulb", new Vector3(-12.5f, 0, -1f), Vector3.left, id, 1,
                                       Child(_proom[1], "Arrival_FromMenger", new Vector3(8f, 0, 0)), Vector3.right, m);

            // Until key A: falling drops you on the column. After: the room folds
            // (fold top 7 m stays below island C at 8 m, so the closet still matters).
            MakePuzzle(p, id, new[] { keyA, keyB, keyC }, lights, new[] { home }, -10f, fall, fallColumn, 0,
                       7f, o + new Vector3(-12, 0, 0));
        }

        // ---------------- Puzzle building blocks ----------------

        struct Mats { public Material pad, key, veil, frame; }

        static Mats PuzzleMats(string label, int palette, int space)
        {
            Mats m;
            m.pad = Surface(label + "_Pad", palette, space, new Vector4(1, 0, 1, 0.3f), 0.004f);
            m.key = Surface(label + "_Key", 5, space, new Vector4(0, 1, 0, 3f), 0f, 3.5f);
            m.frame = Surface(label + "_WarpFrame", 5, space, new Vector4(0, 1, 0, 0.5f), 0f, 2.5f);
            Color veilA, veilB;
            PortalColorsForPalette(palette, out veilA, out veilB);
            m.veil = PortalVeilMat(label + "_Veil", veilA, veilB, space, space * 1.1f + palette * 0.7f);
            return m;
        }

        // A platform with its top at topCentre. Returns the landing point for
        // shifting paths (2 cm above the top, so the tiles do not flicker).
        static Transform Island(Transform parent, string name, Vector3 topCentre, Vector3 size, Material mat)
        {
            Box(parent, name, topCentre - new Vector3(0, size.y / 2f, 0), size, mat, true);
            return Child(parent, name + "_Land", topCentre + new Vector3(0, 0.02f, 0));
        }

        static Transform Key(Transform parent, string name, Vector3 pos, Material mat)
        {
            GameObject k = Prim(PrimitiveType.Sphere, parent, name, pos, Vector3.one * 0.6f, mat, false);
            Prim(PrimitiveType.Cube, k.transform, "Core", Vector3.zero, Vector3.one * 1.2f, mat, false);
            return k.transform;
        }

        // A pedestal with one lamp per key (lamps start hidden).
        static GameObject[] Pedestal(Transform parent, Vector3 floorPos, Mats m)
        {
            Box(parent, "Pedestal", floorPos + new Vector3(0, 0.5f, 0), new Vector3(1.8f, 1f, 0.8f), m.frame, true);
            GameObject[] lights = new GameObject[3];
            for (int i = 0; i < 3; i++)
                lights[i] = Prim(PrimitiveType.Sphere, parent, "KeyLamp" + i, floorPos + new Vector3(-0.55f + i * 0.55f, 1.25f, 0), Vector3.one * 0.35f, m.key, false);
            return lights;
        }

        // A frame on another room's pad that warps you into that room.
        static GameObject RoomWarp(Transform parent, string name, Vector3 pos, Vector3 forward, int fromSpace, int toSpace,
                                   Transform exit, Vector3 exitForward, Mats m)
        {
            GameObject g = WarpFrame(parent, name, pos, forward, exit, exitForward, fromSpace, m);
            SeamlessPortal sp = g.GetComponent<SeamlessPortal>();
            sp.destinationSpace = toSpace;
            FractalEditorUtil.SyncProxy(sp);
            return g;
        }

        // A free-standing frame with a glowing veil. Walking through it along
        // `forward` moves you to `exit`, facing exitForward. Position and
        // directions are local to the parents. Returns the frame.
        static GameObject WarpFrame(Transform parent, string name, Vector3 pos, Vector3 forward,
                                    Transform exit, Vector3 exitForward, int space, Mats m,
                                    float halfWidth = 1.1f, float height = 3f)
        {
            Transform t = Child(parent, name, pos);
            t.localRotation = Quaternion.LookRotation(forward, Vector3.up);
            Box(t, "PostL", new Vector3(-halfWidth - 0.1f, height / 2f, 0), new Vector3(0.2f, height + 0.2f, 0.3f), m.frame, true);
            Box(t, "PostR", new Vector3(halfWidth + 0.1f, height / 2f, 0), new Vector3(0.2f, height + 0.2f, 0.3f), m.frame, true);
            Box(t, "Lintel", new Vector3(0, height + 0.1f, 0), new Vector3(halfWidth * 2f + 0.4f, 0.2f, 0.3f), m.frame, true);
            Prim(PrimitiveType.Quad, t, "Veil", new Vector3(0, height / 2f, 0), new Vector3(halfWidth * 2f, height, 1), m.veil, false);
            AddDoorwayKineticAccents(t, t, halfWidth, height, 0f, 0.36f, m.frame, true, 0.55f, space * 1.3f + pos.x * 0.17f);
            exit.localRotation = Quaternion.LookRotation(exitForward, Vector3.up);
            Portal(t, exit, halfWidth, height, space);
            return t.gameObject;
        }

        static SeamlessPortal Portal(Transform source, Transform destination, float halfWidth, float height, int space)
        {
            if (source.rotation == Quaternion.identity && destination.rotation == Quaternion.identity)
            {
                source.rotation = Quaternion.LookRotation(Vector3.forward);
                destination.rotation = Quaternion.LookRotation(Vector3.forward);
            }
            SeamlessPortal portal = FractalEditorUtil.AddUdonSharp<SeamlessPortal>(source.gameObject);
            portal.destination = destination;
            portal.halfWidth = halfWidth;
            portal.height = height;
            portal.requiredSpace = space;
            FractalEditorUtil.SyncProxy(portal);
            _portals.Add(portal);
            return portal;
        }

        // A doorway between two rooms that stays shut (inactive) until the
        // puzzle is solved. The +Z side of `forward` is `front`.
        static GameObject Gate(Transform doors, string name, Vector3 pos, Vector3 forward, int front, int back)
        {
            Material frame = Surface("Door_Frame", 5, 0, new Vector4(0, 1, 0, 0.5f), 0.0f, 2.5f);
            Threshold(doors, name, pos, forward, front, back, 1.1f, 3f, frame);
            GameObject g = _thresholds[_thresholds.Count - 1].gameObject;
            g.SetActive(false);
            return g;
        }

        // Square spiral stairs around centre s: flights of 6 steps along the
        // four sides, each flight `rise` higher. Five flights are built; a
        // seamless portal at the start of the fifth drops you to the first.
        static void PenroseStairs(Transform parent, Vector3 s, float half, float rise, Mats m, int space)
        {
            Transform st = Child(parent, "EndlessStairs", Vector3.zero);
            Vector3[] corner =
            {
                s + new Vector3(half, 0, -half), s + new Vector3(-half, 0, -half),
                s + new Vector3(-half, 0, half), s + new Vector3(half, 0, half),
            };
            const float landing = 2.2f;
            const int steps = 6;
            float side = half * 2f;
            float run = (side - landing) / steps;
            for (int k = 0; k <= 5; k++)
            {
                Vector3 c = corner[k % 4] + Vector3.up * (k * rise);
                // Landing 0 ends 10 cm short of the hub's west edge.
                Box(st, "Landing" + k, c - new Vector3(0, 0.2f, 0), new Vector3(landing, 0.4f, landing), m.pad, true);
            }
            for (int k = 0; k <= 4; k++)
            {
                Vector3 a = corner[k % 4];
                Vector3 dir = (corner[(k + 1) % 4] - a).normalized;
                Quaternion rot = Quaternion.LookRotation(dir);
                for (int i = 1; i <= steps; i++)
                {
                    float along = landing / 2f + (i - 0.5f) * run;
                    float top = k * rise + i * (rise / steps);
                    GameObject step = Box(st, "Flight" + k + "_Step" + i, a + dir * along + Vector3.up * (top - 0.2f),
                                          new Vector3(landing, 0.4f, run + 0.02f), m.pad, true);
                    step.transform.rotation = rot;
                }
            }
            // Loop: the start of flight 4 is the start of flight 0, one turn up.
            Vector3 d0 = (corner[1] - corner[0]).normalized;
            Transform src = Child(st, "StairLoop", corner[0] + d0 * (landing / 2f) + Vector3.up * (4 * rise));
            Transform dst = Child(st, "StairLoop_Exit", corner[0] + d0 * (landing / 2f));
            src.rotation = Quaternion.LookRotation(d0);
            dst.rotation = Quaternion.LookRotation(d0);
            Portal(src, dst, landing / 2f, 3f, space);
        }

        // Fractal roots under platforms (surface top centres) and under the path.
        static void Roots(Transform p, int space, ShiftingPath path, Vector3[] tops, float[] radii)
        {
            Transform rootGo = Child(p, "FractalRoots", Vector3.zero);
            Transform[] anchors = new Transform[tops.Length];
            for (int i = 0; i < tops.Length; i++)
                anchors[i] = Child(rootGo, "Anchor" + i, tops[i] - new Vector3(0, 0.7f + radii[i], 0));
            FractalRoots fr = FractalEditorUtil.AddUdonSharp<FractalRoots>(rootGo.gameObject);
            fr.space = space;
            fr.fixedAnchors = anchors;
            fr.fixedRadius = radii;
            fr.path = path;
            fr.nodeStep = 2;
            fr.pathRadius = 0.55f;
            fr.pathDrop = 0.9f;
            FractalEditorUtil.SyncProxy(fr);
            _rootsList.Add(fr);
        }

        static void MakePuzzle(Transform p, int space, Transform[] keys, GameObject[] lights, GameObject[] unlock,
                               float fallY, Transform fall, Transform altFall, int altFallKey,
                               float foldTopY, Vector3 foldCentre)
        {
            foreach (GameObject l in lights) l.SetActive(false);
            foreach (GameObject u in unlock) u.SetActive(false);
            PuzzleBox pb = FractalEditorUtil.AddUdonSharp<PuzzleBox>(p.gameObject);
            pb.space = space;
            pb.keys = keys;
            pb.keyLights = lights;
            pb.unlockObjects = unlock;
            pb.fallY = fallY;
            pb.fallTarget = fall;
            pb.altFallTarget = altFall;
            pb.altFallKey = altFallKey;
            pb.foldTopY = foldTopY;
            pb.foldCentre = foldCentre;
            FractalEditorUtil.SyncProxy(pb);
            _puzzles.Add(pb);
        }

        // ------------------------------------------------------------------
        // Space 4: Plaza. Floor, sky dome, looping corridor, small booth.
        // ------------------------------------------------------------------
        static void BuildPlaza(Transform space, Transform doors)
        {
            Material floor = Surface("Plaza_Surface", 4, 4, new Vector4(1, 0, 1, 0.12f), 0.015f);
            Material sky = Sky("Plaza_Sky", 4);
            Material frame = Surface("Door_Frame", 5, 0, new Vector4(0, 1, 0, 0.5f), 0.0f, 2.5f);

            Box(space, "PlazaFloor", new Vector3(0, -0.2f, -36f), new Vector3(70, 0.4f, 65f), floor, true);
            Prim(PrimitiveType.Sphere, space, "PlazaSkyDome", new Vector3(0, 0, -36), Vector3.one * 420f, sky, false);

            // Looping corridor along +X. Walk forward forever; turn around and
            // the exit is always close. Teleport: 12 m back every 12 m.
            Material corr = Surface("Corridor_Surface", 1, 4, new Vector4(1, 0, 0, 1f / 6f), 0.07f);
            Transform c = Child(space, "LoopingCorridor", new Vector3(14, 0, -30));
            const float len = 96f;
            Box(c, "Floor", new Vector3(len / 2, -0.2f, 0), new Vector3(len, 0.4f, 3.6f), corr, true);
            Box(c, "Ceiling", new Vector3(len / 2, 3.7f, 0), new Vector3(len, 0.4f, 3.6f), corr, true);
            Box(c, "WallL", new Vector3(len / 2, 1.75f, 1.65f), new Vector3(len, 3.5f, 0.3f), corr, true);
            Box(c, "WallR", new Vector3(len / 2, 1.75f, -1.65f), new Vector3(len, 3.5f, 0.3f), corr, true);
            Box(c, "End", new Vector3(len, 1.75f, 0), new Vector3(0.3f, 3.5f, 3.6f), corr, true);
            Transform src = Child(c, "Portal_Source", new Vector3(24, 0, 0));
            src.localRotation = Quaternion.LookRotation(Vector3.right);
            Transform dst = Child(c, "Portal_Destination", new Vector3(12, 0, 0));
            dst.localRotation = Quaternion.LookRotation(Vector3.right);
            SeamlessPortal portal = FractalEditorUtil.AddUdonSharp<SeamlessPortal>(src.gameObject);
            portal.destination = dst;
            portal.halfWidth = 1.5f;
            portal.height = 3.5f;
            FractalEditorUtil.SyncProxy(portal);

            // Booth: 3 x 3 m outside. Its door opens on the Venue (space 5).
            Material booth = Surface("Booth_Surface", 5, 4, new Vector4(0, 1, 0, 0.5f), 0.015f, 2f);
            Transform b = Child(space, "Booth", new Vector3(-10, 0, -20));
            Box(b, "Back", new Vector3(0, 1.6f, -1.35f), new Vector3(3f, 3.2f, 0.3f), booth, true);
            Box(b, "Left", new Vector3(-1.35f, 1.6f, 0), new Vector3(0.3f, 3.2f, 3f), booth, true);
            Box(b, "Right", new Vector3(1.35f, 1.6f, 0), new Vector3(0.3f, 3.2f, 3f), booth, true);
            Box(b, "Roof", new Vector3(0, 3.35f, 0), new Vector3(3.2f, 0.3f, 3.2f), booth, true);
            Box(b, "FrontL", new Vector3(-1.1f, 1.6f, 1.35f), new Vector3(0.8f, 3.2f, 0.3f), booth, true);
            Box(b, "FrontR", new Vector3(1.1f, 1.6f, 1.35f), new Vector3(0.8f, 3.2f, 0.3f), booth, true);
            Box(b, "FrontTop", new Vector3(0, 2.85f, 1.35f), new Vector3(1.4f, 0.7f, 0.3f), booth, true);
            Threshold(doors, "Door_Booth_Venue", new Vector3(-10, 0, -18.65f), Vector3.forward, 4, 5, 0.7f, 2.5f, frame);
        }

        // ------------------------------------------------------------------
        // Space 5: Venue (inside the booth). 40 x 16 x 40 m hall.
        // ------------------------------------------------------------------
        static Transform[] BuildVenue(Transform space, out Transform totemBase)
        {
            Material wall = Cyber(Surface("Venue_Surface", 5, 5, new Vector4(0, 1, 0, 0.2f), 0.01f, 1.8f), 0.7f);
            Vector3 o = new Vector3(-10, 0, -38.8f); // hall centre at floor level; front wall centre at z = -18.65
            Transform v = Child(space, "Hall", o);
            Box(v, "Floor", new Vector3(0, -0.2f, 0), new Vector3(41, 0.4f, 41), wall, true);
            Box(v, "Ceiling", new Vector3(0, 16.2f, 0), new Vector3(41, 0.4f, 41), wall, true);
            Box(v, "WallBack", new Vector3(0, 8, -20.15f), new Vector3(41, 16, 0.3f), wall, true);
            Box(v, "WallLeft", new Vector3(-20.15f, 8, 0), new Vector3(0.3f, 16, 41), wall, true);
            Box(v, "WallRight", new Vector3(20.15f, 8, 0), new Vector3(0.3f, 16, 41), wall, true);
            WallWithDoor(v, "WallFront", new Vector3(0, 0, 20.15f), false, 40.6f, 16f, 0.3f, 1.4f, 2.5f, wall);

            // Projection screens. Feed them from a VRChat video player (see README).
            RenderTexture feed = LiveFeedTexture();
            Material scr = ScreenMat("Venue_Screen", feed);
            Prim(PrimitiveType.Quad, v, "Screen_Main", new Vector3(0, 8.5f, -19.9f), new Vector3(24, 13.5f, 1), scr, false)
                .transform.localRotation = Quaternion.LookRotation(Vector3.back);
            Prim(PrimitiveType.Quad, v, "Screen_Left", new Vector3(-19.9f, 7f, -4f), new Vector3(16, 9, 1), scr, false)
                .transform.localRotation = Quaternion.LookRotation(Vector3.left);
            Prim(PrimitiveType.Quad, v, "Screen_Right", new Vector3(19.9f, 7f, -4f), new Vector3(16, 9, 1), scr, false)
                .transform.localRotation = Quaternion.LookRotation(Vector3.right);

            // Stage with an audio-reactive Mandelbulb above it.
            Box(v, "Stage", new Vector3(0, 0.4f, -8f), new Vector3(12, 0.8f, 8), wall, true);
            Transform pc = Child(v, "PC_Only", Vector3.zero);
            Transform quest = Child(v, "Quest_Only", Vector3.zero);
            Material bulb = Volume("Venue_Bulb_Volume", 0, 5, Vector3.zero, 2.8f, 1.25f, false, 0.0f);
            bulb.SetFloat("_AudioGain", 1.5f);
            Prim(PrimitiveType.Cube, pc, "Venue_FractalVolume", new Vector3(0, 7.5f, -8f), Vector3.one * 13f, bulb, false);
            GameObject meshAsset = AssetDatabase.LoadAssetAtPath<GameObject>(FractalEditorUtil.Root + "/Meshes/Mandelbulb.obj");
            if (meshAsset != null)
            {
                GameObject m = (GameObject)PrefabUtility.InstantiatePrefab(meshAsset, quest);
                m.name = "Venue_FractalMesh";
                m.transform.localPosition = new Vector3(0, 7.5f, -8f);
                m.transform.localScale = Vector3.one * (5.5f / 1.2f);
                Material mm = MeshMat("Venue_Mesh", 5);
                foreach (Renderer r in m.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = mm;
            }

            // VR control totems: grab and lift to change Power, Hue, Glow, Twist.
            totemBase = Child(v, "TotemBase", new Vector3(0, 1.0f, -3.2f));
            Material tm = Surface("Totem", 5, 5, new Vector4(0, 1, 0, 3f), 0f, 3.5f);
            string[] labels = { "Totem_Power", "Totem_Hue", "Totem_Glow", "Totem_Twist" };
            Transform[] totems = new Transform[labels.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                GameObject t = Prim(PrimitiveType.Sphere, v, labels[i], new Vector3(-3f + i * 2f, 1.75f, -3.2f), Vector3.one * 0.3f, tm, true);
                Rigidbody rb = t.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.useGravity = false;
                FractalEditorUtil.AddComponentByName(t, "VRC.SDK3.Components.VRCPickup");
                FractalEditorUtil.AddComponentByName(t, "VRC.SDK3.Components.VRCObjectSync");
                totems[i] = t.transform;
            }
            return totems;
        }

        // ------------------------------------------------------------------
        // Shifting path. A chain of tiles under the space root (so the space
        // manager handles their stencil and colliders). ShiftingPath lays them
        // out at run time. In the editor they sit in a straight line.
        // ------------------------------------------------------------------
        // targets: optional island landing points the path steers to now and then.
        static ShiftingPath BuildShiftingPath(Transform space, int id, string label, int palette, Vector3 start, Vector3 forward,
                                      bool zeroG, Vector3 boundsMin, Vector3 boundsMax,
                                      Transform[] targets = null, int tileCount = 0)
        {
            int count = tileCount > 0 ? tileCount : (zeroG ? 30 : 24);
            float segLen = zeroG ? 4f : 3f;
            float width = zeroG ? 3f : 2.4f;
            const float thick = 0.25f;

            Material mat = Surface(label + "_Path", palette, id, new Vector4(0, 0, 1, 0.5f), zeroG ? 0.004f : 0.015f, 2.2f);
            Transform root = Child(space, "ShiftingPath", start);
            root.rotation = Quaternion.LookRotation(forward, Vector3.up);

            Transform[] tiles = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                Vector3 local = new Vector3(0, -thick / 2f, segLen * (i + 0.5f));
                GameObject t = Box(root, "Tile" + i.ToString("00"), local, new Vector3(width, thick, segLen + width), mat, true);
                tiles[i] = t.transform;
            }

            ShiftingPath path = FractalEditorUtil.AddUdonSharp<ShiftingPath>(root.gameObject);
            path.tiles = tiles;
            path.segmentLength = segLen;
            path.width = width;
            path.thickness = thick;
            path.zeroGravity = zeroG;
            path.slopeDegrees = zeroG ? 25f : 14f;
            path.maxPitch = 55f;
            path.boundsMin = boundsMin;
            path.boundsMax = boundsMax;
            path.shiftInterval = zeroG ? 4f : 5f;
            path.glideSpeed = 1.2f;
            path.lockAhead = zeroG ? 3 : 2;
            path.lockStart = 2;
            path.onPathDistance = zeroG ? 6f : 4f;
            path.targets = targets != null ? targets : new Transform[0];
            path.targetChance = 0.6f;
            path.targetRadius = 2.5f;
            // Puzzle bridges hold still a little longer, so you can time a crossing.
            if (targets != null && targets.Length > 0) path.shiftInterval = 6.5f;
            FractalEditorUtil.SyncProxy(path);
            return path;
        }

        // ------------------------------------------------------------------
        // Doorway (NexusThreshold, mask quad, animated frame + energy rim).
        // ------------------------------------------------------------------
        static void Threshold(Transform parent, string name, Vector3 pos, Vector3 forward, int front, int back,
                              float halfWidth, float height, Material frameMat, bool includeKeystone = true)
        {
            Transform t = Child(parent, name, pos);
            t.rotation = Quaternion.LookRotation(forward, Vector3.up);

            Material fromFront = Mask(name + "_SeenFromFront", StencilBase + back, 2);  // Cull Back
            Material fromBack = Mask(name + "_SeenFromBack", StencilBase + front, 1);   // Cull Front

            GameObject quad = Prim(PrimitiveType.Quad, t, "Mask", new Vector3(0, height / 2f, 0), new Vector3(halfWidth * 2f, height, 1), fromFront, false);
            quad.transform.localRotation = Quaternion.Euler(0, 180, 0); // visible side faces +Z

            Transform frame = Child(t, "Frame", Vector3.zero);
            Box(frame, "PostL", new Vector3(-halfWidth - 0.1f, height / 2f, 0), new Vector3(0.2f, height + 0.2f, 0.5f), frameMat, true);
            Box(frame, "PostR", new Vector3(halfWidth + 0.1f, height / 2f, 0), new Vector3(0.2f, height + 0.2f, 0.5f), frameMat, true);
            Box(frame, "Lintel", new Vector3(0, height + 0.1f, 0), new Vector3(halfWidth * 2f + 0.4f, 0.2f, 0.5f), frameMat, true);

            // Transparent additive animated energy rim (clear center preserves stencil view)
            Color rimA, rimB;
            PortalColorsForPalette((front + back * 2) % 6, out rimA, out rimB);
            Material rimMat = PortalRimMat(name + "_Rim", rimA, rimB, front * 1.13f + back * 0.71f);
            Prim(PrimitiveType.Quad, frame, "PortalRim", new Vector3(0, height / 2f, 0), new Vector3(halfWidth * 2f, height, 1), rimMat, false);

            // Kinetic sliding corner brackets, gliding jamb runners, and optional crown keystone
            AddDoorwayKineticAccents(frame, frame, halfWidth, height, 0f, 0.56f, frameMat, includeKeystone, 0.55f, front * 1.7f + back * 0.9f);

            NexusThreshold th = FractalEditorUtil.AddUdonSharp<NexusThreshold>(t.gameObject);
            th.frontSpace = front;
            th.backSpace = back;
            th.halfWidth = halfWidth;
            th.height = height;
            th.maskRenderer = quad.GetComponent<Renderer>();
            th.maskSeenFromFront = fromFront;
            th.maskSeenFromBack = fromBack;
            th.frameRoot = frame.gameObject;
            FractalEditorUtil.SyncProxy(th);
            _thresholds.Add(th);
        }

        // ------------------------------------------------------------------
        // Geometry helpers
        // ------------------------------------------------------------------
        static Transform Child(Transform parent, string name, Vector3 localPos)
        {
            GameObject g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            return g.transform;
        }

        static GameObject Prim(PrimitiveType type, Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat, bool keepCollider)
        {
            GameObject g = GameObject.CreatePrimitive(type);
            g.name = name;
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            g.transform.localScale = scale;
            g.GetComponent<Renderer>().sharedMaterial = mat;
            if (!keepCollider) Object.DestroyImmediate(g.GetComponent<Collider>());
            g.isStatic = false;
            return g;
        }

        static GameObject Box(Transform parent, string name, Vector3 localPos, Vector3 size, Material mat, bool collider)
        {
            return Prim(PrimitiveType.Cube, parent, name, localPos, size, mat, collider);
        }

        // A wall along X (alongX = false: wall lies in the XY plane at the given Z)
        // or along Z (alongX = true: wall lies in the ZY plane at the given X),
        // with a door hole in the middle.
        static void WallWithDoor(Transform parent, string name, Vector3 centreBottom, bool alongZ, float length, float height,
                                 float thick, float doorW, float doorH, Material mat)
        {
            Transform w = Child(parent, name, centreBottom);
            float side = (length - doorW) / 2f;
            float off = doorW / 2f + side / 2f;
            Vector3 axis = alongZ ? Vector3.forward : Vector3.right;
            Vector3 sizeSide = alongZ ? new Vector3(thick, height, side) : new Vector3(side, height, thick);
            Vector3 sizeTop = alongZ ? new Vector3(thick, height - doorH, doorW) : new Vector3(doorW, height - doorH, thick);
            Box(w, "SideA", axis * -off + Vector3.up * height / 2f, sizeSide, mat, true);
            Box(w, "SideB", axis * off + Vector3.up * height / 2f, sizeSide, mat, true);
            Box(w, "Top", Vector3.up * (doorH + (height - doorH) / 2f), sizeTop, mat, true);
        }

        // ------------------------------------------------------------------
        // Material helpers. Assets are rewritten on every build.
        // ------------------------------------------------------------------
        static Material MatAsset(string shaderName, string name)
        {
            Shader s = Shader.Find(shaderName);
            if (s == null) Debug.LogError("[FractalTraversal] Shader not found: " + shaderName);
            string path = FractalEditorUtil.MaterialFolder + "/" + name + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(s);
                AssetDatabase.CreateAsset(m, path);
            }
            else m.shader = s;
            m.enableInstancing = shaderName != "FractalWorld/FractalVolume";
            return m;
        }

        static void SetPalette(Material m, int p)
        {
            m.SetVector("_PalA", Palettes[p][0]);
            m.SetVector("_PalB", Palettes[p][1]);
            m.SetVector("_PalC", Palettes[p][2]);
            m.SetVector("_PalD", Palettes[p][3]);
        }

        static void SetStencil(Material m, int space)
        {
            m.SetInt("_StencilRef", StencilBase + space);
            m.SetFloat("_StencilComp", 8f);
        }

        static Material Surface(string name, int palette, int space, Vector4 pulse, float fog, float glow = 1.4f)
        {
            Material m = MatAsset("FractalWorld/PsySurface", name);
            SetPalette(m, palette);
            SetStencil(m, space);
            m.SetVector("_PulseDir", pulse);
            m.SetFloat("_FogDensity", fog);
            m.SetFloat("_LineGlow", glow);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Sky(string name, int palette)
        {
            Material m = MatAsset("FractalWorld/PsySky", name);
            SetPalette(m, palette);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material MeshMat(string name, int palette)
        {
            Material m = MatAsset("FractalWorld/MeshFallback", name);
            SetPalette(m, palette);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Mask(string name, int stencilRef, int cull)
        {
            Material m = MatAsset("FractalWorld/PortalMask", name);
            m.SetInt("_StencilRef", stencilRef);
            m.SetFloat("_Cull", cull);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void PortalColorsForPalette(int palette, out Color colA, out Color colB)
        {
            switch (Mathf.Abs(palette) % 6)
            {
                case 0: colA = new Color(0.25f, 0.95f, 0.85f); colB = new Color(0.75f, 0.20f, 1.00f); break;
                case 1: colA = new Color(1.00f, 0.30f, 0.75f); colB = new Color(0.25f, 0.65f, 1.00f); break;
                case 2: colA = new Color(0.20f, 0.90f, 1.00f); colB = new Color(0.45f, 1.00f, 0.55f); break;
                case 3: colA = new Color(1.00f, 0.72f, 0.22f); colB = new Color(1.00f, 0.22f, 0.55f); break;
                case 4: colA = new Color(0.60f, 0.35f, 1.00f); colB = new Color(0.15f, 1.00f, 0.90f); break;
                default: colA = new Color(0.95f, 0.28f, 0.95f); colB = new Color(0.25f, 0.92f, 1.00f); break;
            }
        }

        static Material PortalVeilMat(string name, Color colA, Color colB, int space, float phase = 0f)
        {
            Material m = MatAsset("FractalWorld/PortalVeil", name);
            m.SetColor("_ColorA", colA);
            m.SetColor("_ColorB", colB);
            m.SetColor("_CoreColor", new Color(0.02f, 0.01f, 0.06f, 1f));
            m.SetFloat("_Speed", 1.1f);
            m.SetFloat("_Swirl", 3.4f);
            m.SetFloat("_EdgeGlow", 1.9f);
            m.SetFloat("_AudioGain", 1.4f);
            m.SetFloat("_Phase", phase);
            m.SetFloat("_Cull", 0f);
            SetStencil(m, space);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material PortalRimMat(string name, Color colA, Color colB, float phase = 0f)
        {
            Material m = MatAsset("FractalWorld/PortalRim", name);
            m.SetColor("_ColorA", colA);
            m.SetColor("_ColorB", colB);
            m.SetFloat("_RimWidth", 0.105f);
            m.SetFloat("_Speed", 1.9f);
            m.SetFloat("_Intensity", 1.5f);
            m.SetFloat("_AudioGain", 1.3f);
            m.SetFloat("_Phase", phase);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void AddDoorwayKineticAccents(Transform animRoot, Transform visualParent, float halfWidth, float height,
                                             float zOffset, float frameDepth, Material accentMat, bool includeKeystone, float keystoneYOffset, float phase)
        {
            float bx = halfWidth + 0.14f;
            float topY = height + 0.14f;
            float botY = 0.22f;

            // Four corner kinetic brackets that breathe & flare open as a player approaches
            Transform bTL = Child(visualParent, "BracketTL", new Vector3(-bx, topY, zOffset));
            Box(bTL, "H", new Vector3(0.22f, 0.06f, 0f), new Vector3(0.48f, 0.10f, frameDepth), accentMat, false);
            Box(bTL, "V", new Vector3(-0.06f, -0.22f, 0f), new Vector3(0.10f, 0.48f, frameDepth), accentMat, false);

            Transform bTR = Child(visualParent, "BracketTR", new Vector3(bx, topY, zOffset));
            Box(bTR, "H", new Vector3(-0.22f, 0.06f, 0f), new Vector3(0.48f, 0.10f, frameDepth), accentMat, false);
            Box(bTR, "V", new Vector3(0.06f, -0.22f, 0f), new Vector3(0.10f, 0.48f, frameDepth), accentMat, false);

            Transform bBL = Child(visualParent, "BracketBL", new Vector3(-bx, botY, zOffset));
            Box(bBL, "H", new Vector3(0.16f, -0.06f, 0f), new Vector3(0.36f, 0.10f, frameDepth), accentMat, false);
            Box(bBL, "V", new Vector3(-0.06f, 0.18f, 0f), new Vector3(0.10f, 0.40f, frameDepth), accentMat, false);

            Transform bBR = Child(visualParent, "BracketBR", new Vector3(bx, botY, zOffset));
            Box(bBR, "H", new Vector3(-0.16f, -0.06f, 0f), new Vector3(0.36f, 0.10f, frameDepth), accentMat, false);
            Box(bBR, "V", new Vector3(0.06f, 0.18f, 0f), new Vector3(0.10f, 0.40f, frameDepth), accentMat, false);

            // Two vertical energy runners gliding along the inner doorway jambs
            float runX = halfWidth + 0.02f;
            float midY = height * 0.5f;
            GameObject rL = Box(visualParent, "RunnerL", new Vector3(-runX, midY, zOffset), new Vector3(0.08f, 0.55f, frameDepth), accentMat, false);
            GameObject rR = Box(visualParent, "RunnerR", new Vector3(runX, midY, zOffset), new Vector3(0.08f, 0.55f, frameDepth), accentMat, false);

            // Optional floating spinning crown diamond above the lintel
            Transform key = null;
            if (includeKeystone)
            {
                GameObject k = Box(visualParent, "Keystone", new Vector3(0f, height + keystoneYOffset, zOffset), new Vector3(0.28f, 0.28f, 0.28f), accentMat, false);
                k.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
                key = k.transform;
            }

            DoorwayAnimator anim = FractalEditorUtil.AddUdonSharp<DoorwayAnimator>(animRoot.gameObject);
            anim.cornerBrackets = new[] { bTL, bTR, bBL, bBR };
            anim.bracketDirs = new[]
            {
                new Vector3(-0.85f, 0.85f, 0f),
                new Vector3( 0.85f, 0.85f, 0f),
                new Vector3(-0.85f, 0.15f, 0f),
                new Vector3( 0.85f, 0.15f, 0f),
            };
            anim.runnerLeft = rL.transform;
            anim.runnerRight = rR.transform;
            anim.keystone = key;
            anim.detectRadius = 6.5f;
            anim.flareDistance = 0.16f;
            anim.runnerTravel = Mathf.Max(0.45f, height * 0.28f);
            anim.runnerSpeed = 1.45f;
            anim.phaseOffset = phase;
            FractalEditorUtil.SyncProxy(anim);
        }

        static Material Volume(string name, int fractalType, int palette, Vector3 centreObj, float zoom, float bound, bool background, float fog)
        {
            Material m = MatAsset("FractalWorld/FractalVolume", name);
            string[] kw = { "_FRACTAL_MANDELBULB", "_FRACTAL_MANDELBOX", "_FRACTAL_MENGER" };
            for (int i = 0; i < kw.Length; i++)
            {
                if (i == fractalType) m.EnableKeyword(kw[i]); else m.DisableKeyword(kw[i]);
            }
            m.SetFloat("_Fractal", fractalType);
            m.SetVector("_FractalCenter", centreObj);
            m.SetFloat("_FractalZoom", zoom);
            m.SetFloat("_BoundRadius", bound);
            m.SetFloat("_Background", background ? 1f : 0f);
            m.SetFloat("_FogDensity", fog);
            if (fractalType == 1) { m.SetFloat("_Iterations", 12); m.SetFloat("_Morph", 0.3f); }
            if (fractalType == 2) { m.SetFloat("_Iterations", 5); m.SetFloat("_Spin", 0.0f); }
            SetPalette(m, palette);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material ScreenMat(string name, Texture feed)
        {
            Material m = MatAsset("FractalWorld/LiveScreen", name);
            m.SetTexture("_MainTex", feed);
            SetPalette(m, 5);
            EditorUtility.SetDirty(m);
            return m;
        }

        static RenderTexture LiveFeedTexture()
        {
            string path = FractalEditorUtil.Generated + "/LiveFeed.renderTexture";
            RenderTexture rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(path);
            if (rt != null) return rt;
            rt = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32);
            rt.name = "LiveFeed";
            rt.useMipMap = false;
            AssetDatabase.CreateAsset(rt, path);
            return rt;
        }

        static void PlaceSpawn()
        {
            // On the dance floor, facing the DJ head.
            Transform spawn = Child(_root, "Spawn", new Vector3(0, 0, -11f));
            spawn.rotation = Quaternion.LookRotation(Vector3.forward);

            System.Type desc = FractalEditorUtil.FindType("VRC.SDK3.Components.VRCSceneDescriptor");
            Object d = desc != null ? Object.FindObjectOfType(desc) : null;
            if (d == null && desc != null)
            {
                string[] g = AssetDatabase.FindAssets("VRCWorld t:Prefab");
                if (g.Length > 0)
                {
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g[0]));
                    GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    d = inst.GetComponentInChildren(desc);
                }
            }
            if (d == null)
            {
                Debug.LogWarning("[FractalTraversal] No VRCWorld (scene descriptor) found. Add the VRCWorld prefab and set its spawn to FractalTraversalWorld/Spawn.");
                return;
            }
            Component dc = (Component)d;
            if (!FractalEditorUtil.SetMember(dc, "spawns", new[] { spawn }))
                Debug.LogWarning("[FractalTraversal] Set the VRCWorld spawn to FractalTraversalWorld/Spawn by hand.");
            FractalEditorUtil.SetMember(dc, "RespawnHeightY", -400f);
            EditorUtility.SetDirty(dc);
        }
    }
}
