// FractalRoots.cs (UdonSharp)
// Makes the fractal grow up to the walkways. While this room is the current
// space, it sends up to 16 anchor points to the chamber shader as global
// values (_UdonRoot0 .. _UdonRoot15). The shader grows a root from the cavern
// floor up to each anchor and blends it into the fractal walls.
// Anchors: fixed ones (hub, islands) plus every few nodes of a shifting
// path, so the roots follow the path as it moves.
//
// Local only. Nothing is synced.

using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class FractalRoots : UdonSharpBehaviour
{
    public NexusSpaceManager manager;
    public int space = 1;

    [Header("Fixed anchors (the top of each root, below the floor)")]
    public Transform[] fixedAnchors;
    public float[] fixedRadius;

    [Header("Shifting path")]
    public ShiftingPath path;
    [Tooltip("A root under every n-th path node.")]
    public int nodeStep = 2;
    public float pathRadius = 0.55f;
    [Tooltip("Root top below the path surface (metres).")]
    public float pathDrop = 0.9f;

    private const int Max = 16;
    private int[] _ids;
    private int _spaceId;

    private void Start()
    {
        _ids = new int[Max];
        for (int i = 0; i < Max; i++) _ids[i] = VRCShader.PropertyToID("_UdonRoot" + i);
        _spaceId = VRCShader.PropertyToID("_UdonRootSpace");
    }

    private void Update()
    {
        if (manager == null || manager.GetCurrentSpace() != space) return;

        int k = 0;
        if (fixedAnchors != null)
        {
            for (int i = 0; i < fixedAnchors.Length && k < Max; i++)
            {
                if (fixedAnchors[i] == null) continue;
                float r = (fixedRadius != null && i < fixedRadius.Length) ? fixedRadius[i] : 1f;
                Vector3 p = fixedAnchors[i].position;
                VRCShader.SetGlobalVector(_ids[k], new Vector4(p.x, p.y, p.z, r));
                k++;
            }
        }

        if (path != null)
        {
            int n = path.GetNodeCount();
            Vector3 last = new Vector3(1e6f, 1e6f, 1e6f);
            int step = Mathf.Max(1, nodeStep);
            for (int i = step; i < n && k < Max; i += step)
            {
                Vector3 p = path.GetNode(i);
                // Folded-away nodes sit on top of each other: one root is enough.
                if ((p - last).sqrMagnitude < 1f) continue;
                last = p;
                VRCShader.SetGlobalVector(_ids[k], new Vector4(p.x, p.y - pathDrop, p.z, pathRadius));
                k++;
            }
        }

        for (; k < Max; k++) VRCShader.SetGlobalVector(_ids[k], Vector4.zero);
        VRCShader.SetGlobalFloat(_spaceId, space);
    }
}
