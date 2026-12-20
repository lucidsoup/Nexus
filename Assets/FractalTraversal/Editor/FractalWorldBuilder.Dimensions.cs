// FractalWorldBuilder.Dimensions.cs
// Companion partial class to FractalWorldBuilder.cs.
// Builds the five expanded Nexus dimensions (Spaces 8..12) and wires their
// portals along Main Room Gallery Floor 2 (y = 12):
//   Space 8   The Cube      4x4 shifting cube-room maze (CubeShift)
//   Space 9   HexCraft      synced multiplayer hex-prism sandbox (HexCraftWorld, HexTool)
//   Space 10  The Galaxy    0-G flight, black hole gravity well, touchable stars/planets
//                           (BlackHolePull, CosmicTouch, FractalFlight)
//   Space 11  Chem Lab      interactive chemistry bench & flame tests
//                           (LabFlask, LabBottle, LabBurner, LabLoop, LabBoard)
//   Space 12  Alien Garden  head-tracking eye-stalks, blooming pods, touch spores
//                           (PlantReact, CosmicTouch)

using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace FractalTraversal.EditorTools
{
    public static partial class FractalWorldBuilder
    {
        // ------------------------------------------------------------------
        // Entry point called from FractalWorldBuilder.Build()
        // ------------------------------------------------------------------
        static void BuildExtraDimensions(Transform[] spaces)
        {
            Transform main = spaces[0];

            // Black hole ejection point: safely drops you above Main Room dance floor.
            Transform bhExit = Arrival(main, "Arrival_FromBlackHole", new Vector3(0, 1.5f, -10f), Vector3.forward);

            // Arrival points inside each new space (created first so gallery portals can target them).
            Transform arrCube = Arrival(spaces[8], "Arrival_Cube", new Vector3(6f, 0f, -4.6f), Vector3.forward);
            Transform arrHex = Arrival(spaces[9], "Arrival_HexCraft", new Vector3(0f, 1.3f, -6.5f), Vector3.forward);
            Transform arrGalaxy = Arrival(spaces[10], "Arrival_Galaxy", new Vector3(0f, 1.2f, -34f), Vector3.forward);
            Transform arrLab = Arrival(spaces[11], "Arrival_Lab", new Vector3(0f, 0f, -4.4f), Vector3.forward);
            Transform arrGarden = Arrival(spaces[12], "Arrival_Garden", new Vector3(0f, 0f, -12f), Vector3.forward);

            // Build the 5 labeled portal archways on Main Room Gallery Floor 2 (y = 12)
            // and get return arrival transforms in front of each archway.
            Transform[] back = BuildGalleryPortals(main,
                new[] { arrCube, arrHex, arrGalaxy, arrLab, arrGarden },
                new[] { 8, 9, 10, 11, 12 });

            BuildCube(spaces[8], back[0]);
            BuildHexCraft(spaces[9], back[1]);
            BuildGalaxy(spaces[10], back[2], arrGarden, bhExit);
            BuildLab(spaces[11], back[3]);
            BuildGarden(spaces[12], back[4], arrGalaxy);
        }

        // ------------------------------------------------------------------
        // Gallery Floor 2 (y = 12) Portal Hub inside Space 0 (Main Room).
        // Uses DimPortal (SeamlessPortal) so Spaces 8..12 stay inactive while
        // standing in the Main Room (keeps PC & Quest frame rates high).
        // ------------------------------------------------------------------
        static Transform[] BuildGalleryPortals(Transform mainSpace, Transform[] arrivals, int[] targetSpaces)
        {
            Transform hub = Child(mainSpace, "GalleryPortals", Vector3.zero);
            Transform[] returns = new Transform[5];

            string[] labels = { "THE CUBE", "HEXCRAFT", "GALAXY  (0-G)", "CHEM LAB", "ALIEN GARDEN" };
            int[] palettes = { 2, 3, 1, 2, 0 };
            Color[] colors =
            {
                new Color(0.20f, 0.95f, 0.85f),
                new Color(1.00f, 0.72f, 0.25f),
                new Color(0.85f, 0.35f, 1.00f),
                new Color(0.35f, 0.85f, 1.00f),
                new Color(0.45f, 1.00f, 0.55f),
            };

            // Positions along Gallery Floor 2 (y = 12, wall inner faces at +-18).
            // Clear of NE stairwell (x>12, z>12) and gallery corners.
            Vector3[] pos =
            {
                new Vector3(-17.8f, 12f, -6f),  // West wall, south side -> The Cube
                new Vector3(-17.8f, 12f,  6f),  // West wall, north side -> HexCraft
                new Vector3(-6f,    12f, -17.8f), // South wall, west -> Galaxy (0-G)
                new Vector3( 6f,    12f, -17.8f), // South wall, east -> Chem Lab
                new Vector3( 0f,    12f,  17.8f), // North wall, center -> Alien Garden
            };
            Vector3[] intoWall =
            {
                Vector3.left,
                Vector3.left,
                Vector3.back,
                Vector3.back,
                Vector3.forward,
            };

            for (int i = 0; i < 5; i++)
            {
                Material frameMat = Surface("GalleryPortalFrame_" + i, palettes[i], 0, new Vector4(0, 1, 0, 1.4f), 0f, 3.2f);
                Material innerMat = LiquidMat("GalleryPortalGlow_" + i, new Color(colors[i].r, colors[i].g, colors[i].b, 0.42f), 0, 1.6f);
                returns[i] = BuildPortalGate(hub, "Portal_" + targetSpaces[i], pos[i], intoWall[i],
                    labels[i], colors[i], frameMat, innerMat, arrivals[i], 0, targetSpaces[i]);
            }
            return returns;
        }

        // Builds a visible glowing portal archway + TMP label + outbound DimPortal
        // and returns an Arrival transform 1.4 m in front facing away from the portal.
        static Transform BuildPortalGate(Transform parent, string name, Vector3 pos, Vector3 intoPortal,
                                         string label, Color labelColor, Material frameMat, Material glowMat,
                                         Transform destination, int fromSpace, int toSpace)
        {
            Transform g = Frame(parent, name, pos, intoPortal);
            float hw = 1.15f, h = 2.75f;
            Box(g, "PostL", new Vector3(-hw - 0.1f, h / 2f, -0.05f), new Vector3(0.2f, h, 0.25f), frameMat, true);
            Box(g, "PostR", new Vector3( hw + 0.1f, h / 2f, -0.05f), new Vector3(0.2f, h, 0.25f), frameMat, true);
            Box(g, "Lintel", new Vector3(0f, h + 0.12f, -0.05f), new Vector3(hw * 2f + 0.4f, 0.24f, 0.28f), frameMat, true);

            // Animated swirling dimensional vortex curtain (PortalVeil shader)
            Color secCol = new Color(
                Mathf.Clamp01(1.05f - labelColor.r * 0.65f + 0.15f),
                Mathf.Clamp01(labelColor.b * 0.85f + 0.12f),
                Mathf.Clamp01(labelColor.g * 0.85f + 0.25f),
                1f);
            Material vortexMat = PortalVeilMat(name + "_Vortex_" + fromSpace + "_" + toSpace, labelColor, secCol, fromSpace, (fromSpace * 0.9f + toSpace * 1.15f));
            GameObject veil = Prim(PrimitiveType.Quad, g, "Veil", new Vector3(0f, h / 2f, -0.06f), new Vector3(hw * 2f, h, 1f), vortexMat, false);
            veil.transform.localRotation = Quaternion.LookRotation(Vector3.forward);

            // Kinetic corner brackets, gliding jamb runners, and spinning crown keystone above the label
            AddDoorwayKineticAccents(g, g, hw, h, -0.06f, 0.32f, frameMat, true, 1.12f, fromSpace * 0.9f + toSpace * 1.15f);

            // Label sits above lintel facing back toward the approaching player (-Z local).
            AddSign(g, "Label", new Vector3(0f, h + 0.58f, -0.15f), Quaternion.identity,
                label, 3.2f, new Vector2(3.6f, 0.8f), labelColor);

            Transform trigger = Frame(g, "Trigger", new Vector3(0f, 0f, -0.18f), Vector3.forward);
            DimPortal(trigger, destination, hw, h, fromSpace, toSpace);

            // Return arrival sits 1.4 m in front of the gate facing out (-Z local).
            return Arrival(g, "ReturnArrival", new Vector3(0f, 0f, -1.45f), Vector3.back);
        }

        // ------------------------------------------------------------------
        // Space 8: THE CUBE (CubeShift.cs)
        // 4x4 sliding grid of 15 cube rooms (spacing = 6 m). Entry vestibule
        // connects to slot 1's -Z side. Sci-Fi & CyberPop textures dress each
        // room differently; every hatch seals while a room slides.
        // ------------------------------------------------------------------
        static void BuildCube(Transform space, Transform backToGallery)
        {
            const int S = 8;
            const int Size = 4;
            const float Sp = 6f;
            const float Half = Sp * 0.5f; // 3 m
            const float WallT = 0.22f;
            const float DoorW = 2.0f;
            const float DoorH = 2.6f;

            Prim(PrimitiveType.Sphere, space, "CubeSky", Vector3.zero, Vector3.one * 300f, Sky("Cube_Sky", 2), false);

            Material vestMat = TexMat("Cube_VestWall", "External/SciFi/alienship-wall1.png", new Color(0.85f, 0.9f, 1f), S, 2f);
            Material floorMat = TexMat("Cube_Floor", "External/SciFi/tekfloor-wall-blue.png", new Color(0.85f, 0.9f, 0.95f), S, 2f);
            Material shutMat = Surface("Cube_Shutter", 2, S, new Vector4(0, 1, 0, 1.5f), 0.005f, 2.2f);
            Material trimMat = Surface("Cube_Trim", 5, S, new Vector4(1, 0, 0, 1.2f), 0f, 3.0f);
            Material backGlow = LiquidMat("Cube_BackGlow", new Color(0.25f, 0.95f, 0.85f, 0.45f), S, 1.6f);

            string[] roomTex =
            {
                "External/SciFi/engineering.png",
                "External/SciFi/engineering-core.png",
                "External/SciFi/alienship-wall1.png",
                "External/SciFi/ship-future.png",
                "External/SciFi/ship_warp.png",
                "External/CyberPop/CP_WallsA4.png",
                "External/CyberPop/Low-TownA5.png",
                "External/CyberPop/Mid-TownA5.png",
            };
            Color[] roomTints =
            {
                new Color(0.95f, 0.95f, 1.00f),
                new Color(0.75f, 1.00f, 0.95f),
                new Color(1.00f, 0.82f, 0.95f),
                new Color(1.00f, 0.92f, 0.72f),
                new Color(0.80f, 0.85f, 1.00f),
                new Color(1.00f, 0.88f, 0.80f),
                new Color(0.82f, 0.96f, 0.85f),
                new Color(0.92f, 0.82f, 1.00f),
            };
            Material[] roomMats = new Material[roomTex.Length];
            for (int i = 0; i < roomTex.Length; i++)
                roomMats[i] = TexMat("Cube_RoomMat_" + i, roomTex[i], roomTints[i], S, 1.5f);

            // Entry vestibule sitting immediately south (-Z) of slot 1 (x = 6, z = 0).
            Transform vest = Child(space, "Vestibule", new Vector3(Sp * 1f, 0f, -Sp));
            Box(vest, "Floor", new Vector3(0, -0.15f, 0), new Vector3(Sp, 0.3f, Sp), floorMat, true);
            Box(vest, "Ceiling", new Vector3(0, Sp - 0.15f, 0), new Vector3(Sp, 0.3f, Sp), vestMat, true);
            Box(vest, "WallW", new Vector3(-Half + WallT / 2f, Half, 0), new Vector3(WallT, Sp, Sp), vestMat, true);
            Box(vest, "WallE", new Vector3( Half - WallT / 2f, Half, 0), new Vector3(WallT, Sp, Sp), vestMat, true);
            Box(vest, "WallS", new Vector3(0, Half, -Half + WallT / 2f), new Vector3(Sp, Sp, WallT), vestMat, true);
            WallWithDoor(vest, "WallN", new Vector3(0, 0, Half - WallT / 2f), false, Sp, Sp, WallT, DoorW, DoorH, vestMat);

            GameObject entryShutter = Box(vest, "EntryShutter", new Vector3(0, DoorH / 2f, Half - 0.05f),
                new Vector3(DoorW + 0.06f, DoorH + 0.06f, 0.12f), shutMat, true);

            BuildPortalGate(vest, "ReturnToNexus", new Vector3(0f, 0f, -Half + 0.35f), Vector3.back,
                "NEXUS GALLERY", new Color(0.35f, 0.95f, 0.85f), trimMat, backGlow, backToGallery, S, 0);

            AddSign(vest, "CubeHint", new Vector3(0f, 3.6f, Half - 0.25f), Quaternion.identity,
                "THE CUBE\nHatches seal when a room shifts.", 2.2f, new Vector2(4.4f, 1.2f), new Color(0.75f, 1f, 0.95f));

            // 4x4 sliding grid origin at (0, 0, 0). Slots: i + j * 4.
            Transform gridOrigin = Child(space, "GridOrigin", Vector3.zero);
            int cellCount = Size * Size - 1; // 15 rooms, slot 15 empty
            Transform[] cells = new Transform[cellCount];
            GameObject[] shutters = new GameObject[cellCount * 4];

            for (int c = 0; c < cellCount; c++)
            {
                int i = c % Size, j = c / Size;
                Transform cell = Child(gridOrigin, "Cell_" + c, new Vector3(i * Sp, 0f, j * Sp));
                cells[c] = cell;
                Material wm = roomMats[c % roomMats.Length];

                Box(cell, "Floor", new Vector3(0, -0.12f, 0), new Vector3(Sp - 0.06f, 0.24f, Sp - 0.06f), floorMat, true);
                Box(cell, "Ceiling", new Vector3(0, Sp - 0.12f, 0), new Vector3(Sp - 0.06f, 0.24f, Sp - 0.06f), wm, true);

                // Four walls with hatches (side 0=+z, 1=+x, 2=-z, 3=-x).
                WallWithDoor(cell, "WallN", new Vector3(0, 0,  Half - WallT / 2f), false, Sp, Sp, WallT, DoorW, DoorH, wm);
                WallWithDoor(cell, "WallE", new Vector3( Half - WallT / 2f, 0, 0), true,  Sp, Sp, WallT, DoorW, DoorH, wm);
                WallWithDoor(cell, "WallS", new Vector3(0, 0, -Half + WallT / 2f), false, Sp, Sp, WallT, DoorW, DoorH, wm);
                WallWithDoor(cell, "WallW", new Vector3(-Half + WallT / 2f, 0, 0), true,  Sp, Sp, WallT, DoorW, DoorH, wm);

                shutters[c * 4 + 0] = Box(cell, "Shut_N", new Vector3(0, DoorH / 2f,  Half - 0.08f), new Vector3(DoorW + 0.04f, DoorH + 0.04f, 0.10f), shutMat, true);
                shutters[c * 4 + 1] = Box(cell, "Shut_E", new Vector3( Half - 0.08f, DoorH / 2f, 0), new Vector3(0.10f, DoorH + 0.04f, DoorW + 0.04f), shutMat, true);
                shutters[c * 4 + 2] = Box(cell, "Shut_S", new Vector3(0, DoorH / 2f, -Half + 0.08f), new Vector3(DoorW + 0.04f, DoorH + 0.04f, 0.10f), shutMat, true);
                shutters[c * 4 + 3] = Box(cell, "Shut_W", new Vector3(-Half + 0.08f, DoorH / 2f, 0), new Vector3(0.10f, DoorH + 0.04f, DoorW + 0.04f), shutMat, true);

                // Overhead room number & glowing ceiling strip.
                Box(cell, "LightStrip", new Vector3(0, Sp - 0.28f, 0), new Vector3(2.2f, 0.08f, 0.25f), trimMat, false);
                AddSign(cell, "Num", new Vector3(0, 3.6f, Half - 0.26f), Quaternion.identity,
                    "ROOM " + (c + 1).ToString("00"), 2.4f, new Vector2(2.4f, 0.6f), roomTints[c % roomTints.Length]);

                // Room 14 (far corner) holds an escape portal straight back to Nexus Gallery.
                if (c == cellCount - 1)
                {
                    Prim(PrimitiveType.Sphere, cell, "CoreBeacon", new Vector3(0, 2.2f, 0), Vector3.one * 0.65f, trimMat, false);
                    BuildPortalGate(cell, "EscapePortal", new Vector3(0, 0, 0.8f), Vector3.forward,
                        "CUBE EXIT", new Color(1f, 0.8f, 0.3f), trimMat, backGlow, backToGallery, S, 0);
                }
            }

            AudioSource moveAudio = Speaker(space, "CubeGrindAudio", LoadClip("Audio/Drone432.wav"), false);
            moveAudio.pitch = 0.55f;
            moveAudio.volume = 0.45f;

            GameObject ctrl = Child(space, "CubeShiftController", Vector3.zero).gameObject;
            CubeShift cs = FractalEditorUtil.AddUdonSharp<CubeShift>(ctrl);
            cs.cells = cells;
            cs.gridOrigin = gridOrigin;
            cs.size = Size;
            cs.spacing = Sp;
            cs.shutters = shutters;
            cs.entrySlot = 1;
            cs.entryShutter = entryShutter;
            cs.interval = 16f;
            cs.moveTime = 3.5f;
            cs.moveSound = moveAudio;
            FractalEditorUtil.SyncProxy(cs);

            AddAmbientMusic(space, "CubeMusic", "External/Music/Cubism.ogg", 0.22f);
        }

        // ------------------------------------------------------------------
        // Space 9: HEXCRAFT (HexCraftWorld.cs + HexTool.cs)
        // Multiplayer synced hexagonal prism sandbox. Builds a pointy-top hex
        // prism mesh asset, starter terrain island, 160 pooled blocks, 6
        // materials, and pickupable Hex Picks + Hex Wands.
        // ------------------------------------------------------------------
        static void BuildHexCraft(Transform space, Transform backToGallery)
        {
            const int S = 9;
            const float R = 0.6f;
            const float H = 0.6f;

            Prim(PrimitiveType.Sphere, space, "HexSky", Vector3.zero, Vector3.one * 400f, Sky("Hex_Sky", 3), false);

            Mesh hexMesh = HexPrismMesh(R, H);
            Material[] types =
            {
                SolidMat("Hex_Obsidian",  new Color(0.10f, 0.08f, 0.16f), 0, S, 1.4f, 1.5f),
                SolidMat("Hex_Violet",    new Color(0.28f, 0.08f, 0.45f), 1, S, 2.2f, 1.5f),
                SolidMat("Hex_AcidTeal",  new Color(0.06f, 0.34f, 0.36f), 2, S, 2.2f, 1.5f),
                SolidMat("Hex_EmberGold", new Color(0.45f, 0.24f, 0.06f), 3, S, 2.2f, 1.5f),
                SolidMat("Hex_Magenta",   new Color(0.48f, 0.08f, 0.32f), 5, S, 2.5f, 1.5f),
                TexMat("Hex_CyberSlate",  "External/CyberPop/Mid-TownA5.png", new Color(0.85f, 0.92f, 1.0f), S, 1f),
            };
            Material deckMat = Surface("Hex_Deck", 3, S, new Vector4(1, 0, 1, 0.6f), 0.004f, 1.8f);
            Material frameMat = Surface("Hex_Frame", 3, S, new Vector4(0, 1, 0, 1.4f), 0f, 3.0f);
            Material glowMat = LiquidMat("Hex_BackGlow", new Color(1.0f, 0.72f, 0.25f, 0.45f), S, 1.6f);

            // Safety catch floor & spawn platform south of the hex grid.
            Box(space, "SpawnDeck", new Vector3(0f, 0.95f, -7.2f), new Vector3(6.5f, 0.3f, 3.8f), deckMat, true);
            Box(space, "SafetyFloor", new Vector3(0f, -4f, 0f), new Vector3(90f, 0.5f, 90f), types[0], true);

            BuildPortalGate(space, "ReturnToNexus", new Vector3(0f, 1.1f, -8.8f), Vector3.back,
                "NEXUS GALLERY", new Color(1f, 0.75f, 0.3f), frameMat, glowMat, backToGallery, S, 0);

            AddSign(space, "HexInstructions", new Vector3(0f, 3.5f, -5.5f), Quaternion.identity,
                "HEXCRAFT\nPick: trigger breaks hexes  |  Wand: trigger places & cycles colours",
                2.0f, new Vector2(6.5f, 1.1f), new Color(1f, 0.88f, 0.55f));

            Transform gridOrigin = Child(space, "HexGridOrigin", new Vector3(0f, 0f, 2f));
            Transform blocksRoot = Child(gridOrigin, "Blocks", Vector3.zero);
            Transform poolRoot = Child(gridOrigin, "Pool", Vector3.zero);

            List<Transform> blockList = new List<Transform>();
            const int Radius = 5; // 91-cell hex disk base + hills/pillars (~170 blocks total)
            for (int q = -Radius; q <= Radius; q++)
            {
                for (int r = -Radius; r <= Radius; r++)
                {
                    int s = -q - r;
                    int dist = Mathf.Max(Mathf.Abs(q), Mathf.Max(Mathf.Abs(r), Mathf.Abs(s)));
                    if (dist > Radius) continue;

                    // Base layer 0 + stepped ring hills + 3 crystal spires.
                    int height = 1;
                    if (dist == Radius && ((q - r + 12) % 2 == 0)) height = 2;
                    if ((q == 3 && r == 0) || (q == -3 && r == 3) || (q == 0 && r == -3)) height = 4;
                    if (dist <= 1) height = 2;

                    for (int layer = 0; layer < height; layer++)
                    {
                        int matIdx = layer == 0 ? 0 : (layer >= 3 ? 4 : ((Mathf.Abs(q * 3 + r * 5) + layer) % 4) + 1);
                        Vector3 local = new Vector3(R * 1.7320508f * (q + r * 0.5f), layer * H + H * 0.5f, R * 1.5f * r);
                        Transform b = MakeHexBlock(blocksRoot, $"Hex_{q}_{r}_{layer}", local, hexMesh, types[matIdx]);
                        blockList.Add(b);
                    }
                }
            }

            // Pooled spare blocks for live player placement (start inactive).
            const int PoolSize = 160;
            Transform[] pool = new Transform[PoolSize];
            for (int i = 0; i < PoolSize; i++)
            {
                Transform pb = MakeHexBlock(poolRoot, "Pool_" + i, Vector3.zero, hexMesh, types[1]);
                pb.gameObject.SetActive(false);
                pool[i] = pb;
            }

            AudioSource sfx = Speaker(space, "HexSFX", null, false);
            GameObject worldGo = Child(space, "HexCraftController", Vector3.zero).gameObject;
            HexCraftWorld hw = FractalEditorUtil.AddUdonSharp<HexCraftWorld>(worldGo);
            hw.gridOrigin = gridOrigin;
            hw.cellRadius = R;
            hw.cellHeight = H;
            hw.blocks = blockList.ToArray();
            hw.pool = pool;
            hw.typeMaterials = types;
            hw.sfx = sfx;
            hw.breakClip = LoadClip("Audio/DJ/pad_kick.wav");
            hw.placeClip = LoadClip("Audio/DJ/pad_stab2.wav");
            FractalEditorUtil.SyncProxy(hw);

            // Tool pedestal with 2 Hex Picks & 2 Hex Wands.
            Box(space, "ToolPedestal", new Vector3(2.2f, 1.45f, -6.5f), new Vector3(1.8f, 0.7f, 0.8f), deckMat, true);
            MakeHexTool(space, "HexPick_1", new Vector3(1.6f, 2.0f, -6.5f), hw, false, types, frameMat);
            MakeHexTool(space, "HexPick_2", new Vector3(2.0f, 2.0f, -6.5f), hw, false, types, frameMat);
            MakeHexTool(space, "HexWand_1", new Vector3(2.4f, 2.0f, -6.5f), hw, true, types, frameMat);
            MakeHexTool(space, "HexWand_2", new Vector3(2.8f, 2.0f, -6.5f), hw, true, types, frameMat);

            AddAmbientMusic(space, "HexMusic", "External/Music/Synth_World.ogg", 0.24f);
        }

        static Transform MakeHexBlock(Transform parent, string name, Vector3 localPos, Mesh hexMesh, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.AddComponent<MeshFilter>().sharedMesh = hexMesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            MeshCollider mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = hexMesh;
            mc.convex = true;
            return go.transform;
        }

        static void MakeHexTool(Transform parent, string name, Vector3 pos, HexCraftWorld hw, bool isWand, Material[] types, Material handleMat)
        {
            GameObject go = Child(parent, name, pos).gameObject;
            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.14f, 0.14f, 0.52f);
            MakePickupable(go);

            GameObject handle = Prim(PrimitiveType.Cylinder, go.transform, "Handle", Vector3.zero, new Vector3(0.06f, 0.22f, 0.06f), handleMat, false);
            handle.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            GameObject tip = Prim(isWand ? PrimitiveType.Sphere : PrimitiveType.Cube, go.transform, "Tip",
                new Vector3(0f, 0f, 0.27f), isWand ? Vector3.one * 0.11f : new Vector3(0.24f, 0.06f, 0.06f),
                isWand ? types[1] : types[3], false);
            GameObject beam = Prim(PrimitiveType.Cube, go.transform, "Beam",
                new Vector3(0f, 0f, 4.28f), new Vector3(0.014f, 0.014f, 8.0f),
                isWand ? types[2] : types[4], false);

            HexTool tool = FractalEditorUtil.AddUdonSharp<HexTool>(go);
            tool.world = hw;
            tool.place = isWand;
            tool.range = 8f;
            tool.beam = beam;
            tool.tip = tip.GetComponent<Renderer>();
            tool.blockTypes = types.Length;
            FractalEditorUtil.SyncProxy(tool);
        }

        static Mesh HexPrismMesh(float r, float h)
        {
            string path = FractalEditorUtil.Generated + "/HexPrism.asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) return existing;

            Mesh m = new Mesh { name = "HexPrism" };
            float hy = h * 0.5f;
            List<Vector3> v = new List<Vector3>();
            List<Vector3> n = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> tris = new List<int>();

            Vector2[] ring = new Vector2[6];
            for (int i = 0; i < 6; i++)
            {
                // Pointy-top hex vertices: angles 30, 90, 150, 210, 270, 330 deg
                float a = (60f * i + 30f) * Mathf.Deg2Rad;
                ring[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
            }

            // Top cap
            int topC = v.Count;
            v.Add(new Vector3(0, hy, 0)); n.Add(Vector3.up); uv.Add(new Vector2(0.5f, 0.5f));
            for (int i = 0; i < 6; i++)
            {
                v.Add(new Vector3(ring[i].x, hy, ring[i].y));
                n.Add(Vector3.up);
                uv.Add(new Vector2(0.5f + ring[i].x / (2f * r), 0.5f + ring[i].y / (2f * r)));
            }
            for (int i = 0; i < 6; i++)
            {
                tris.Add(topC);
                tris.Add(topC + 1 + ((i + 1) % 6));
                tris.Add(topC + 1 + i);
            }

            // Bottom cap
            int botC = v.Count;
            v.Add(new Vector3(0, -hy, 0)); n.Add(Vector3.down); uv.Add(new Vector2(0.5f, 0.5f));
            for (int i = 0; i < 6; i++)
            {
                v.Add(new Vector3(ring[i].x, -hy, ring[i].y));
                n.Add(Vector3.down);
                uv.Add(new Vector2(0.5f + ring[i].x / (2f * r), 0.5f + ring[i].y / (2f * r)));
            }
            for (int i = 0; i < 6; i++)
            {
                tris.Add(botC);
                tris.Add(botC + 1 + i);
                tris.Add(botC + 1 + ((i + 1) % 6));
            }

            // Side quads
            for (int i = 0; i < 6; i++)
            {
                Vector2 a = ring[i], b = ring[(i + 1) % 6];
                Vector3 sn = new Vector3((a.x + b.x) * 0.5f, 0, (a.y + b.y) * 0.5f).normalized;
                int idx = v.Count;
                v.Add(new Vector3(a.x, -hy, a.y)); n.Add(sn); uv.Add(new Vector2(0, 0));
                v.Add(new Vector3(b.x, -hy, b.y)); n.Add(sn); uv.Add(new Vector2(1, 0));
                v.Add(new Vector3(b.x,  hy, b.y)); n.Add(sn); uv.Add(new Vector2(1, 1));
                v.Add(new Vector3(a.x,  hy, a.y)); n.Add(sn); uv.Add(new Vector2(0, 1));
                tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 1);
                tris.Add(idx); tris.Add(idx + 3); tris.Add(idx + 2);
            }

            m.SetVertices(v);
            m.SetNormals(n);
            m.SetUVs(0, uv);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        // ------------------------------------------------------------------
        // Space 10: THE GALAXY (0-G Flight + BlackHolePull + CosmicTouch)
        // Zero-gravity cosmos with a central black hole (drags you in, ejects
        // you back to Main Room), 24 touchable musical planets & stars, and a
        // portal to the Alien Garden.
        // ------------------------------------------------------------------
        static void BuildGalaxy(Transform space, Transform backToGallery, Transform gardenArrival, Transform bhExit)
        {
            const int S = 10;

            Prim(PrimitiveType.Sphere, space, "GalaxySky", Vector3.zero, Vector3.one * 750f, Sky("Galaxy_Sky", 1), false);

            Material deckMat = Surface("Galaxy_Deck", 1, S, new Vector4(0, 0, 1, 0.8f), 0f, 2.2f);
            Material frameMat = Surface("Galaxy_Frame", 5, S, new Vector4(0, 1, 0, 1.5f), 0f, 3.2f);
            Material backGlow = LiquidMat("Galaxy_BackGlow", new Color(0.85f, 0.35f, 1.0f, 0.45f), S, 1.6f);
            Material gardenGlow = LiquidMat("Galaxy_GardenGlow", new Color(0.35f, 1.0f, 0.55f, 0.45f), S, 1.6f);
            Material horizonMat = SolidMat("Galaxy_EventHorizon", Color.black, 0, S, 0f, 0.2f);
            Material diskMat = Surface("Galaxy_AccretionDisk", 3, S, new Vector4(1, 0, 1, 1.8f), 0f, 3.8f);
            Material flareMat = LiquidMat("Galaxy_StarFlare", new Color(1.0f, 0.92f, 0.65f, 0.55f), S, 2.2f);

            // Floating launch pad at z = -34.
            Box(space, "LaunchDeck", new Vector3(0f, 0f, -34f), new Vector3(8f, 0.3f, 8f), deckMat, true);
            BuildPortalGate(space, "ReturnToNexus", new Vector3(-2.2f, 0.15f, -37.5f), Vector3.back,
                "NEXUS GALLERY", new Color(0.85f, 0.45f, 1f), frameMat, backGlow, backToGallery, S, 0);
            BuildPortalGate(space, "ToAlienGarden", new Vector3(2.2f, 0.15f, -37.5f), Vector3.back,
                "ALIEN GARDEN", new Color(0.45f, 1f, 0.55f), frameMat, gardenGlow, gardenArrival, S, 12);

            AddSign(space, "GalaxyHint", new Vector3(0f, 3.8f, -30.5f), Quaternion.identity,
                "THE GALAXY (ZERO-G)\nFly freely. Touch stars to play chords. Beware the Black Hole!",
                2.1f, new Vector2(6.4f, 1.2f), new Color(0.92f, 0.72f, 1f));

            // Central Black Hole at (0, 8, 22).
            Transform bh = Child(space, "BlackHole", new Vector3(0f, 8f, 22f));
            Prim(PrimitiveType.Sphere, bh, "EventHorizon", Vector3.zero, Vector3.one * 9.5f, horizonMat, false);
            GameObject disk = Prim(PrimitiveType.Cylinder, bh, "AccretionDisk", Vector3.zero, new Vector3(28f, 0.18f, 28f), diskMat, false);
            disk.transform.localRotation = Quaternion.Euler(22f, 0f, -15f);
            GameObject halo = Prim(PrimitiveType.Cylinder, bh, "InnerRing", Vector3.zero, new Vector3(14f, 0.45f, 14f), frameMat, false);
            halo.transform.localRotation = Quaternion.Euler(-18f, 0f, 12f);

            AudioSource rumble = Speaker(bh, "BlackHoleRumble", LoadClip("Audio/Drone432.wav"), true);
            rumble.pitch = 0.45f;
            rumble.minDistance = 12f;
            rumble.maxDistance = 90f;
            rumble.volume = 0f; // BlackHolePull ramps volume as you approach

            BlackHolePull pull = FractalEditorUtil.AddUdonSharp<BlackHolePull>(bh.gameObject);
            pull.space = S;
            pull.pullRadius = 62f;
            pull.strength = 22f;
            pull.horizon = 5.2f;
            pull.exit = bhExit;
            pull.exitSpace = 0;
            pull.rumble = rumble;
            FractalEditorUtil.SyncProxy(pull);

            // 24 touchable planets & luminous stars orbiting the galaxy.
            Material[] planetMats =
            {
                TexMat("Galaxy_Planet1", "External/SciFi/alienplanet.png", Color.white, S, 1f),
                TexMat("Galaxy_Planet2", "External/SciFi/alienplanet2.png", Color.white, S, 1f),
                TexMat("Galaxy_Moon",    "External/SciFi/moonscape.png", new Color(0.9f, 0.92f, 1f), S, 1f),
                Surface("Galaxy_StarA", 5, S, new Vector4(0, 1, 0, 2f), 0f, 3.6f),
                Surface("Galaxy_StarB", 2, S, new Vector4(1, 0, 0, 2f), 0f, 3.6f),
                Surface("Galaxy_StarC", 3, S, new Vector4(0, 0, 1, 2f), 0f, 3.6f),
            };

            const int BodyCount = 24;
            Transform[] bodies = new Transform[BodyCount];
            GameObject[] flares = new GameObject[BodyCount];
            Transform cosmos = Child(space, "CelestialBodies", Vector3.zero);
            System.Random rng = new System.Random(4080);

            for (int i = 0; i < BodyCount; i++)
            {
                float ang = (i / (float)BodyCount) * Mathf.PI * 2f + (float)(rng.NextDouble() * 0.25);
                float dist = 16f + (i % 4) * 11f + (float)(rng.NextDouble() * 5f);
                float y = -6f + (float)(rng.NextDouble() * 28f);
                Vector3 p = new Vector3(Mathf.Cos(ang) * dist, y, -4f + Mathf.Sin(ang) * dist);
                bool isPlanet = i < 9;
                float dia = isPlanet ? (2.2f + (i % 3) * 1.1f) : (0.75f + (i % 3) * 0.35f);
                Material mat = isPlanet ? planetMats[i % 3] : planetMats[3 + (i % 3)];

                GameObject b = Prim(PrimitiveType.Sphere, cosmos, (isPlanet ? "Planet_" : "Star_") + i, p, Vector3.one * dia, mat, false);
                GameObject fl = Prim(PrimitiveType.Sphere, b.transform, "Flare", Vector3.zero, Vector3.one * 1.55f, flareMat, false);
                fl.SetActive(false);
                bodies[i] = b.transform;
                flares[i] = fl;
            }

            AudioSource chimeVoice = Speaker(space, "CosmicChimeVoice", null, false);
            chimeVoice.spatialBlend = 0.7f;
            chimeVoice.volume = 0.65f;

            GameObject touchGo = Child(space, "CosmicTouchController", Vector3.zero).gameObject;
            CosmicTouch ct = FractalEditorUtil.AddUdonSharp<CosmicTouch>(touchGo);
            ct.bodies = bodies;
            ct.flares = flares;
            ct.voice = chimeVoice;
            ct.chime = LoadClip("Audio/DJ/pad_stab1.wav");
            ct.reach = 0.35f;
            ct.space = S;
            ct.activeRadius = 350f;
            FractalEditorUtil.SyncProxy(ct);

            AddAmbientMusic(space, "GalaxyMusic", "External/Music/Nebula.ogg", 0.26f);
        }

        // ------------------------------------------------------------------
        // Space 11: CHEMISTRY LAB (LabFlask, LabBottle, LabBurner, LabLoop, LabBoard)
        // Interactive lab room with 4 flasks, all 16 labeled reagent bottles,
        // Bunsen burner + 7 flame-test salt dishes + 2 wire loops, and live
        // equation board.
        // ------------------------------------------------------------------
        static void BuildLab(Transform space, Transform backToGallery)
        {
            const int S = 11;

            Material wallMat = TexMat("Lab_Wall", "External/SciFi/medbay.png", new Color(0.92f, 0.96f, 1f), S, 2f);
            Material floorMat = TexMat("Lab_Floor", "External/SciFi/tekfloor-wall-blue.png", new Color(0.85f, 0.92f, 0.98f), S, 3f);
            Material benchMat = SolidMat("Lab_Bench", new Color(0.08f, 0.11f, 0.15f), 2, S, 0.9f, 2f);
            Material metalMat = SolidMat("Lab_Metal", new Color(0.32f, 0.36f, 0.42f), 2, S, 0.6f, 4f);
            Material glassMat = LiquidMat("Lab_Glass", new Color(0.82f, 0.94f, 1.0f, 0.24f), S, 0.35f);
            Material frameMat = Surface("Lab_Frame", 2, S, new Vector4(0, 1, 0, 1.4f), 0f, 2.8f);
            Material backGlow = LiquidMat("Lab_BackGlow", new Color(0.35f, 0.85f, 1.0f, 0.45f), S, 1.5f);

            // Room shell: 14m wide x 5m tall x 12m deep.
            Box(space, "Floor",   new Vector3(0, -0.15f, 0),  new Vector3(14f, 0.3f, 12f), floorMat, true);
            Box(space, "Ceiling", new Vector3(0,  5.0f,  0),  new Vector3(14f, 0.3f, 12f), wallMat, true);
            Box(space, "WallN",   new Vector3(0,  2.5f,  6f), new Vector3(14f, 5f, 0.25f), wallMat, true);
            Box(space, "WallS",   new Vector3(0,  2.5f, -6f), new Vector3(14f, 5f, 0.25f), wallMat, true);
            Box(space, "WallW",   new Vector3(-7f, 2.5f, 0),  new Vector3(0.25f, 5f, 12f), wallMat, true);
            Box(space, "WallE",   new Vector3( 7f, 2.5f, 0),  new Vector3(0.25f, 5f, 12f), wallMat, true);

            BuildPortalGate(space, "ReturnToNexus", new Vector3(0f, 0f, -5.65f), Vector3.back,
                "NEXUS GALLERY", new Color(0.45f, 0.9f, 1f), frameMat, backGlow, backToGallery, S, 0);

            // Big overhead reaction board on the North wall.
            Box(space, "BoardFrame", new Vector3(0f, 3.15f, 5.78f), new Vector3(6.6f, 2.5f, 0.14f), benchMat, false);
            TextMeshPro boardTitle = AddSign(space, "BoardTitle", new Vector3(0f, 3.95f, 5.68f), Quaternion.identity,
                "NEXUS CHEMISTRY LAB", 3.4f, new Vector2(6.2f, 0.65f), new Color(0.45f, 0.95f, 1f));
            TextMeshPro boardBody = AddSign(space, "BoardBody", new Vector3(0f, 2.85f, 5.68f), Quaternion.identity,
                "Pick up a reagent bottle and tip it over a flask (desktop: hold + click near flask).\nTip a flask upside down to empty it. Dip a wire loop in a salt dish and hold it in the burner flame!",
                1.95f, new Vector2(6.1f, 1.7f), new Color(0.92f, 0.96f, 1f));

            GameObject boardGo = Child(space, "LabBoardController", Vector3.zero).gameObject;
            LabBoard board = FractalEditorUtil.AddUdonSharp<LabBoard>(boardGo);
            board.title = boardTitle;
            board.body = boardBody;
            FractalEditorUtil.SyncProxy(board);

            // Recipe guide plaque on the West wall.
            Box(space, "RecipeFrame", new Vector3(-6.75f, 2.4f, 0.5f), new Vector3(0.12f, 2.6f, 4.6f), benchMat, false);
            AddSign(space, "RecipeText", new Vector3(-6.66f, 2.4f, 0.5f), Quaternion.Euler(0, -90f, 0),
                "TRY THESE REACTIONS\n\n" +
                "• Elephant Toothpaste: H2O2 30% + Soap + KI\n" +
                "• Iodine Clock: H2O2 3% + KI + Starch + Thiosulfate + Vinegar\n" +
                "• Acid-Base Fizz: Vinegar (or HCl) + Baking Soda\n" +
                "• pH Rainbow: Universal Ind. + HCl / NaOH\n" +
                "• Silver Mirror Salt: Silver Nitrate + NaCl\n" +
                "• Copper Displacement: Copper Sulfate + Iron Filings\n" +
                "• Flame Tests: Dip wire loop in any salt dish -> Burner!",
                1.55f, new Vector2(4.3f, 2.35f), new Color(0.85f, 0.98f, 0.92f));

            // Main center lab bench (y top = 0.95 m) + reagent shelf along North wall + sink on East.
            Box(space, "MainBench", new Vector3(-0.6f, 0.475f, 0.4f), new Vector3(4.8f, 0.95f, 1.3f), benchMat, true);
            Box(space, "ReagentBench", new Vector3(0f, 0.475f, 4.6f), new Vector3(7.6f, 0.95f, 1.1f), benchMat, true);
            Box(space, "ReagentShelf", new Vector3(0f, 1.38f, 5.0f), new Vector3(7.4f, 0.08f, 0.45f), metalMat, true);
            Box(space, "FlameBench", new Vector3(4.4f, 0.475f, 0.4f), new Vector3(2.8f, 0.95f, 1.3f), benchMat, true);
            Box(space, "SinkBasin", new Vector3(-4.8f, 0.45f, 0.4f), new Vector3(1.1f, 0.9f, 1.0f), metalMat, true);
            AddSign(space, "SinkLabel", new Vector3(-4.8f, 1.25f, 0.4f), Quaternion.identity, "SINK\n(Tip flask upside down)", 1.3f, new Vector2(1.4f, 0.5f), Color.cyan);

            AudioSource labSfx = Speaker(space, "LabSFX", null, false);
            labSfx.volume = 0.6f;

            // 4 Interactive Flasks on the main bench (uniform-scale roots for clean particles/foam/pickups).
            LabFlask[] flasks = new LabFlask[4];
            for (int i = 0; i < 4; i++)
            {
                float x = -2.1f + i * 1.0f;
                GameObject flaskGo = Child(space, "Flask_" + (i + 1), new Vector3(x, 0.95f, 0.4f)).gameObject;
                BoxCollider fbc = flaskGo.AddComponent<BoxCollider>();
                fbc.center = new Vector3(0f, 0.16f, 0f);
                fbc.size = new Vector3(0.22f, 0.32f, 0.22f);
                MakePickupable(flaskGo);

                Prim(PrimitiveType.Cylinder, flaskGo.transform, "Glass", new Vector3(0f, 0.16f, 0f), new Vector3(0.22f, 0.16f, 0.22f), glassMat, false);
                Transform mouth = Child(flaskGo.transform, "Mouth", new Vector3(0f, 0.32f, 0f));

                // Bottom-pivoted liquid parent scaled in Y by volume (0..1)
                Transform liqPivot = Child(flaskGo.transform, "LiquidPivot", new Vector3(0f, 0.02f, 0f));
                Material liqMat = LiquidMat("Lab_FlaskLiquid_" + i, new Color(0.75f, 0.85f, 0.95f, 0.35f), S, 0.7f);
                GameObject liqMesh = Prim(PrimitiveType.Cylinder, liqPivot, "LiquidMesh",
                    new Vector3(0f, 0.13f, 0f), new Vector3(0.19f, 0.13f, 0.19f), liqMat, false);

                Material solidMat = LiquidMat("Lab_FlaskSolid_" + i, new Color(0.95f, 0.95f, 0.95f, 0.95f), S, 0.2f);
                GameObject solidObj = Prim(PrimitiveType.Cylinder, flaskGo.transform, "Solid",
                    new Vector3(0f, 0.03f, 0f), new Vector3(0.18f, 0.02f, 0.18f), solidMat, false);

                Material foamMat = LiquidMat("Lab_FlaskFoam_" + i, new Color(1.0f, 0.92f, 0.75f, 0.88f), S, 0.5f);
                Transform foamPivot = Child(flaskGo.transform, "Foam", new Vector3(0f, 0.30f, 0f));
                Prim(PrimitiveType.Sphere, foamPivot, "FoamMesh", new Vector3(0f, 0.06f, 0f), new Vector3(0.11f, 0.11f, 0.11f), foamMat, false);

                GameObject bubGo = Child(flaskGo.transform, "Bubbles", new Vector3(0f, 0.14f, 0f)).gameObject;
                ParticleSystem ps = bubGo.AddComponent<ParticleSystem>();
                var mainPs = ps.main;
                mainPs.playOnAwake = false;
                mainPs.startLifetime = 0.85f;
                mainPs.startSpeed = 0.45f;
                mainPs.startSize = 0.03f;
                mainPs.startColor = new Color(0.9f, 0.97f, 1f, 0.75f);
                var shapePs = ps.shape;
                shapePs.shapeType = ParticleSystemShapeType.Circle;
                shapePs.radius = 0.07f;
                shapePs.rotation = new Vector3(-90f, 0f, 0f);
                var emissPs = ps.emission;
                emissPs.rateOverTime = 24f;
                ParticleSystemRenderer psr = bubGo.GetComponent<ParticleSystemRenderer>();
                psr.sharedMaterial = foamMat;

                LabFlask lf = FractalEditorUtil.AddUdonSharp<LabFlask>(flaskGo);
                lf.mouth = mouth;
                lf.liquid = liqPivot;
                lf.liquidRenderer = liqMesh.GetComponent<Renderer>();
                lf.bubbles = ps;
                lf.foam = foamPivot;
                lf.solid = solidObj.GetComponent<Renderer>();
                lf.board = board;
                lf.sfx = labSfx;
                lf.pourClip = LoadClip("Audio/DJ/pad_hat.wav");
                lf.fizzClip = LoadClip("Audio/DJ/pad_snare.wav");
                lf.foamClip = LoadClip("Audio/DJ/pad_clap.wav");
                FractalEditorUtil.SyncProxy(lf);
                flasks[i] = lf;
            }

            // All 16 Reagent Bottles (indices 0..15) arranged in 2 rows of 8 (uniform-scale roots).
            string[] reagentNames =
            {
                "H2O", "Vinegar", "NaHCO3", "Univ Ind",
                "Phenolphth", "NaOH", "HCl", "H2O2 30%+Soap",
                "KI", "CuSO4", "AgNO3", "NaCl",
                "Iron (Fe)", "Starch", "Thiosulfate", "H2O2 3%"
            };
            Color[] reagentCols =
            {
                new Color(0.55f, 0.85f, 1.0f), new Color(0.95f, 0.88f, 0.55f), new Color(0.92f, 0.95f, 0.98f), new Color(0.30f, 0.95f, 0.45f),
                new Color(0.98f, 0.45f, 0.82f), new Color(0.65f, 0.45f, 1.0f),  new Color(1.00f, 0.35f, 0.30f), new Color(1.00f, 0.72f, 0.25f),
                new Color(0.95f, 0.82f, 0.35f), new Color(0.15f, 0.55f, 1.0f), new Color(0.82f, 0.86f, 0.95f), new Color(0.88f, 0.92f, 0.96f),
                new Color(0.55f, 0.45f, 0.42f), new Color(0.96f, 0.96f, 0.88f), new Color(0.65f, 0.92f, 0.88f), new Color(0.80f, 0.92f, 1.0f),
            };
            Material streamMat = LiquidMat("Lab_PourStream", new Color(0.85f, 0.95f, 1f, 0.65f), S, 0.8f);

            for (int r = 0; r < 16; r++)
            {
                bool upper = r >= 8;
                int col = r % 8;
                float bx = -3.15f + col * 0.90f;
                float by = upper ? 1.42f : 0.95f;
                float bz = upper ? 4.95f : 4.45f;

                Material bMat = SolidMat("Lab_BottleMat_" + r, reagentCols[r] * 0.45f, (r % 5), S, 1.6f, 2f);
                GameObject bot = Child(space, "Bottle_" + r + "_" + reagentNames[r], new Vector3(bx, by, bz)).gameObject;
                BoxCollider bbc = bot.AddComponent<BoxCollider>();
                bbc.center = new Vector3(0f, 0.13f, 0f);
                bbc.size = new Vector3(0.12f, 0.26f, 0.12f);
                MakePickupable(bot);

                Prim(PrimitiveType.Cylinder, bot.transform, "Body", new Vector3(0f, 0.12f, 0f), new Vector3(0.11f, 0.12f, 0.11f), bMat, false);
                Prim(PrimitiveType.Cylinder, bot.transform, "Neck", new Vector3(0f, 0.25f, 0f), new Vector3(0.045f, 0.03f, 0.045f), glassMat, false);
                Transform spout = Child(bot.transform, "Spout", new Vector3(0f, 0.28f, 0f));
                GameObject stream = Prim(PrimitiveType.Cylinder, spout, "Stream",
                    new Vector3(0f, 0.09f, 0f), new Vector3(0.018f, 0.09f, 0.018f), streamMat, false);
                stream.SetActive(false);

                AddSign(bot.transform, "Tag", new Vector3(0f, 0.13f, -0.068f), Quaternion.identity,
                    reagentNames[r], 0.55f, new Vector2(0.32f, 0.14f), Color.white);

                LabBottle lb = FractalEditorUtil.AddUdonSharp<LabBottle>(bot);
                lb.reagent = r;
                lb.flasks = flasks;
                lb.spout = spout;
                lb.stream = stream;
                FractalEditorUtil.SyncProxy(lb);
            }

            // Flame Test Station (East Bench): Bunsen burner + 7 salt dishes + 2 wire loops.
            GameObject burnerBase = Child(space, "BunsenBurner", new Vector3(3.6f, 0.95f, 0.4f)).gameObject;
            Prim(PrimitiveType.Cylinder, burnerBase.transform, "Tube", new Vector3(0f, 0.14f, 0f), new Vector3(0.06f, 0.14f, 0.06f), metalMat, true);
            Prim(PrimitiveType.Cylinder, burnerBase.transform, "Foot", new Vector3(0f, 0.02f, 0f), new Vector3(0.18f, 0.02f, 0.18f), metalMat, false);
            Transform flamePoint = Child(burnerBase.transform, "FlamePoint", new Vector3(0f, 0.34f, 0f));
            Material flameMat = LiquidMat("Lab_BurnerFlame", new Color(0.25f, 0.45f, 1.0f, 0.85f), S, 2.4f);
            GameObject flameObj = Prim(PrimitiveType.Sphere, flamePoint, "Flame",
                Vector3.zero, new Vector3(0.09f, 0.19f, 0.09f), flameMat, false);

            LabBurner burner = FractalEditorUtil.AddUdonSharp<LabBurner>(burnerBase);
            burner.flamePoint = flamePoint;
            burner.flame = flameObj.GetComponent<Renderer>();
            burner.board = board;
            burner.showTime = 4.5f;
            FractalEditorUtil.SyncProxy(burner);

            string[] saltNames = { "Li", "Na", "K", "Cu", "Sr", "Ca", "Ba" };
            Transform[] dishes = new Transform[7];
            for (int s = 0; s < 7; s++)
            {
                float sx = 4.15f + (s % 4) * 0.38f;
                float sz = s < 4 ? 0.65f : 0.15f;
                GameObject dish = Prim(PrimitiveType.Cylinder, space, "SaltDish_" + saltNames[s],
                    new Vector3(sx, 0.97f, sz), new Vector3(0.16f, 0.02f, 0.16f), metalMat, true);
                AddSign(space, "SaltLbl_" + saltNames[s], new Vector3(sx, 1.08f, sz), Quaternion.identity,
                    saltNames[s], 0.9f, new Vector2(0.32f, 0.22f), new Color(1f, 0.95f, 0.7f));
                dishes[s] = dish.transform;
            }

            Material saltDotMat = LiquidMat("Lab_SaltDot", new Color(1f, 1f, 0.9f, 0.95f), S, 1.8f);
            for (int l = 0; l < 2; l++)
            {
                GameObject loopGo = Child(space, "WireLoop_" + (l + 1), new Vector3(3.25f + l * 0.22f, 1.02f, -0.05f)).gameObject;
                BoxCollider lbc = loopGo.AddComponent<BoxCollider>();
                lbc.size = new Vector3(0.05f, 0.05f, 0.36f);
                MakePickupable(loopGo);

                GameObject rod = Prim(PrimitiveType.Cylinder, loopGo.transform, "Rod", Vector3.zero, new Vector3(0.014f, 0.17f, 0.014f), metalMat, false);
                rod.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                Transform tip = Child(loopGo.transform, "Tip", new Vector3(0f, 0f, 0.18f));
                GameObject dot = Prim(PrimitiveType.Sphere, tip, "SaltDot", Vector3.zero, Vector3.one * 0.032f, saltDotMat, false);
                dot.SetActive(false);

                LabLoop ll = FractalEditorUtil.AddUdonSharp<LabLoop>(loopGo);
                ll.tip = tip;
                ll.dishes = dishes;
                ll.burner = burner;
                ll.saltDot = dot;
                FractalEditorUtil.SyncProxy(ll);
            }

            AddAmbientMusic(space, "LabMusic", "External/Music/Lullaby.ogg", 0.18f);
        }

        // ------------------------------------------------------------------
        // Space 12: ALIEN GARDEN (PlantReact.cs + CosmicTouch.cs)
        // Bioluminescent extraterrestrial conservatory with 14 head-tracking
        // eye-stalks, 18 proximity-opening petal pods, and 16 musical touch
        // spores under an alien moon sky.
        // ------------------------------------------------------------------
        static void BuildGarden(Transform space, Transform backToGallery, Transform galaxyArrival)
        {
            const int S = 12;

            Prim(PrimitiveType.Sphere, space, "GardenSky", Vector3.zero, Vector3.one * 450f, Sky("Garden_Sky", 2), false);

            Material soilMat = SolidMat("Garden_Soil", new Color(0.05f, 0.12f, 0.10f), 2, S, 1.1f, 0.8f);
            Material pathMat = Surface("Garden_Path", 0, S, new Vector4(0, 0, 1, 0.5f), 0.004f, 1.8f);
            Material pondMat = LiquidMat("Garden_Pond", new Color(0.10f, 0.85f, 0.92f, 0.55f), S, 1.6f);
            Material stalkMat = SolidMat("Garden_Stalk", new Color(0.08f, 0.28f, 0.22f), 2, S, 1.6f, 2f);
            Material eyeMat = Surface("Garden_Eye", 5, S, new Vector4(0, 1, 0, 2.5f), 0f, 3.5f);
            Material pupilMat = SolidMat("Garden_Pupil", Color.black, 0, S, 0f, 1f);
            Material petalMat = Surface("Garden_Petal", 1, S, new Vector4(0, 1, 0, 1.8f), 0f, 3.0f);
            Material sporeMat = Surface("Garden_Spore", 2, S, new Vector4(1, 0, 1, 2.2f), 0f, 3.6f);
            Material flareMat = LiquidMat("Garden_Flare", new Color(0.45f, 1.0f, 0.72f, 0.52f), S, 2.2f);
            Material frameMat = Surface("Garden_Frame", 2, S, new Vector4(0, 1, 0, 1.4f), 0f, 3.0f);
            Material backGlow = LiquidMat("Garden_BackGlow", new Color(0.45f, 1.0f, 0.55f, 0.45f), S, 1.6f);
            Material galGlow = LiquidMat("Garden_GalGlow", new Color(0.85f, 0.35f, 1.0f, 0.45f), S, 1.6f);
            Material moonMat = TexMat("Garden_AlienMoon", "External/SciFi/alienplanet.png", Color.white, S, 1f);

            // Meadow floor, glowing central pond, stepping path, overhead alien moon.
            Prim(PrimitiveType.Cylinder, space, "Meadow", new Vector3(0, -0.25f, 0), new Vector3(44f, 0.5f, 44f), soilMat, true);
            Prim(PrimitiveType.Cylinder, space, "GlowPond", new Vector3(0, 0.03f, 2f), new Vector3(9f, 0.08f, 9f), pondMat, false);
            Box(space, "PathWalk", new Vector3(0, 0.04f, -8.5f), new Vector3(3.2f, 0.08f, 11f), pathMat, true);
            Prim(PrimitiveType.Sphere, space, "AlienMoon", new Vector3(26f, 38f, 45f), Vector3.one * 18f, moonMat, false);

            BuildPortalGate(space, "ReturnToNexus", new Vector3(-2.5f, 0f, -14.8f), Vector3.back,
                "NEXUS GALLERY", new Color(0.45f, 1f, 0.55f), frameMat, backGlow, backToGallery, S, 0);
            BuildPortalGate(space, "ToGalaxy", new Vector3(2.5f, 0f, -14.8f), Vector3.back,
                "GALAXY  (0-G)", new Color(0.85f, 0.45f, 1f), frameMat, galGlow, galaxyArrival, S, 10);

            AddSign(space, "GardenHint", new Vector3(0f, 3.5f, -10.5f), Quaternion.identity,
                "ALIEN GARDEN\nWalk close to open the pods. Touch glowing spores to play music.",
                2.0f, new Vector2(6.4f, 1.1f), new Color(0.65f, 1f, 0.8f));

            // 14 Eye-stalks (lookers) arranged around the meadow & pond.
            Transform flora = Child(space, "AlienFlora", Vector3.zero);
            const int LookerCount = 14;
            Transform[] lookers = new Transform[LookerCount];
            for (int i = 0; i < LookerCount; i++)
            {
                float ang = (i / (float)LookerCount) * Mathf.PI * 2f;
                float rad = (i % 2 == 0) ? 6.8f : 12.5f;
                float h = 1.6f + (i % 3) * 0.65f;
                Vector3 basePos = new Vector3(Mathf.Cos(ang) * rad, 0f, 2f + Mathf.Sin(ang) * rad);
                Transform stalk = Child(flora, "EyeStalk_" + i, basePos);
                Prim(PrimitiveType.Cylinder, stalk, "Stem", new Vector3(0, h * 0.5f, 0), new Vector3(0.18f, h * 0.5f, 0.18f), stalkMat, true);

                Transform head = Child(stalk, "EyeHead", new Vector3(0, h + 0.25f, 0));
                Prim(PrimitiveType.Sphere, head, "Iris", Vector3.zero, Vector3.one * 0.52f, eyeMat, false);
                Prim(PrimitiveType.Sphere, head, "Pupil", new Vector3(0, 0, 0.22f), Vector3.one * 0.22f, pupilMat, false);
                lookers[i] = head;
            }

            // 6 Multi-petal alien pods (3 hinged petals each = 18 openers).
            List<Transform> openerList = new List<Transform>();
            for (int p = 0; p < 6; p++)
            {
                float ang = (p / 6f) * Mathf.PI * 2f + 0.35f;
                Vector3 podPos = new Vector3(Mathf.Cos(ang) * 9.5f, 0f, 2f + Mathf.Sin(ang) * 9.5f);
                Transform pod = Child(flora, "Pod_" + p, podPos);
                Prim(PrimitiveType.Cylinder, pod, "Base", new Vector3(0, 0.25f, 0), new Vector3(1.1f, 0.25f, 1.1f), stalkMat, true);
                Prim(PrimitiveType.Sphere, pod, "Heart", new Vector3(0, 0.7f, 0), Vector3.one * 0.55f, sporeMat, false);

                for (int k = 0; k < 3; k++)
                {
                    Transform hinge = Child(pod, "PetalHinge_" + k, new Vector3(0, 0.55f, 0));
                    hinge.localRotation = Quaternion.Euler(0, k * 120f, 0);
                    Transform pivot = Child(hinge, "Pivot", new Vector3(0, 0, 0.42f));
                    Prim(PrimitiveType.Cube, pivot, "Petal", new Vector3(0, 0.55f, 0), new Vector3(0.45f, 1.1f, 0.08f), petalMat, false);
                    openerList.Add(pivot);
                }
            }

            GameObject plantGo = Child(space, "PlantReactController", Vector3.zero).gameObject;
            PlantReact pr = FractalEditorUtil.AddUdonSharp<PlantReact>(plantGo);
            pr.lookers = lookers;
            pr.lookRadius = 10f;
            pr.openers = openerList.ToArray();
            pr.openAngles = new Vector3(-70f, 0f, 0f);
            pr.openRadius = 4.5f;
            pr.speed = 2.2f;
            FractalEditorUtil.SyncProxy(pr);

            // 16 Touchable bioluminescent spores (CosmicTouch).
            const int SporeCount = 16;
            Transform[] spores = new Transform[SporeCount];
            GameObject[] flares = new GameObject[SporeCount];
            Transform sporeRoot = Child(space, "TouchSpores", Vector3.zero);
            for (int i = 0; i < SporeCount; i++)
            {
                float ang = (i / (float)SporeCount) * Mathf.PI * 2f;
                float rad = (i % 2 == 0) ? 5.2f : 14.5f;
                float y = 1.1f + (i % 3) * 0.45f;
                Vector3 sp = new Vector3(Mathf.Cos(ang) * rad, y, 2f + Mathf.Sin(ang) * rad);
                GameObject b = Prim(PrimitiveType.Sphere, sporeRoot, "Spore_" + i, sp, Vector3.one * 0.42f, sporeMat, false);
                GameObject fl = Prim(PrimitiveType.Sphere, b.transform, "Flare", Vector3.zero, Vector3.one * 1.6f, flareMat, false);
                fl.SetActive(false);
                spores[i] = b.transform;
                flares[i] = fl;
            }

            AudioSource voice = Speaker(space, "GardenChimeVoice", null, false);
            voice.spatialBlend = 0.7f;
            voice.volume = 0.65f;

            GameObject ctGo = Child(space, "GardenTouchController", Vector3.zero).gameObject;
            CosmicTouch ct = FractalEditorUtil.AddUdonSharp<CosmicTouch>(ctGo);
            ct.bodies = spores;
            ct.flares = flares;
            ct.voice = voice;
            ct.chime = LoadClip("Audio/DJ/pad_stab3.wav");
            ct.reach = 0.25f;
            ct.space = S;
            ct.activeRadius = 120f;
            FractalEditorUtil.SyncProxy(ct);

            AddAmbientMusic(space, "GardenMusic", "External/Music/Sacred_Places.ogg", 0.24f);
        }

        // ------------------------------------------------------------------
        // Helpers for the new dimensions
        // ------------------------------------------------------------------
        static Material TexMat(string name, string relTexPath, Color tint, int space, float tile = 1f)
        {
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(FractalEditorUtil.Root + "/" + relTexPath);
            if (tex == null) return SolidMat(name, tint * 0.22f, space % 6, space, 1.2f, 2f);
            Material m = MatAsset("FractalWorld/TexSurface", name);
            m.SetTexture("_MainTex", tex);
            m.SetColor("_Color", tint);
            m.SetColor("_Emission", tint * 0.14f);
            m.SetVector("_Tile", new Vector4(tile, tile, 0f, 0f));
            SetStencil(m, space);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material LiquidMat(string name, Color color, int space, float glow = 0.7f)
        {
            Material m = MatAsset("FractalWorld/LabLiquid", name);
            m.SetColor("_Color", color);
            m.SetFloat("_Cloud", 0f);
            m.SetFloat("_Glow", glow);
            SetStencil(m, space);
            EditorUtility.SetDirty(m);
            return m;
        }

        static AudioClip LoadClip(string relPath)
        {
            return AssetDatabase.LoadAssetAtPath<AudioClip>(FractalEditorUtil.Root + "/" + relPath);
        }

        static void AddAmbientMusic(Transform parent, string name, string relClipPath, float volume)
        {
            AudioClip clip = LoadClip(relClipPath);
            if (clip == null) return;
            AudioSource s = Speaker(parent, name, clip, true);
            // SpaceMusic (Logic) plays only the current space's track, so
            // neighbouring spaces that are switched on for portal views stay quiet.
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.volume = volume;
            _ambientMusic.Add(s);
        }

        static void MakePickupable(GameObject go)
        {
            Rigidbody rb = go.GetComponent<Rigidbody>();
            if (rb == null) rb = go.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.isKinematic = true;
            FractalEditorUtil.AddComponentByName(go, "VRC.SDK3.Components.VRCPickup");
            FractalEditorUtil.AddComponentByName(go, "VRC.SDK3.Components.VRCObjectSync");
        }

        static TextMeshPro AddSign(Transform parent, string name, Vector3 localPos, Quaternion localRot,
                                   string text, float fontSize, Vector2 size, Color color)
        {
            GameObject go = Child(parent, name, localPos).gameObject;
            go.transform.localRotation = localRot;
            TextMeshPro tmp = go.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.enableWordWrapping = true;
            RectTransform rt = go.GetComponent<RectTransform>();
            if (rt != null) rt.sizeDelta = size;
            return tmp;
        }
    }
}
