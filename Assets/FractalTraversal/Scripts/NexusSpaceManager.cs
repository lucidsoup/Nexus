// NexusSpaceManager.cs (UdonSharp)
// Non-Euclidean space system. Many "spaces" share the same world coordinates.
// Only one space is real for the local player (the current space). Spaces on
// the other side of a doorway (NexusThreshold) draw only inside that doorway,
// by stencil. All other spaces are switched off.
//
// Each space is one root GameObject. Every renderer under the root must use a
// material with _StencilRef and _StencilComp (all FractalWorld shaders have
// them). Renderers without them are hidden while their space is not current.
//
// Local only. Nothing is synced. Each player has their own current space.

using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class NexusSpaceManager : UdonSharpBehaviour
{
    [Header("Spaces (array index = space id)")]
    public GameObject[] spaceRoots;
    [Tooltip("True = zero gravity and free flight in this space.")]
    public bool[] spaceZeroGravity;
    public int startSpace = 0;

    [Header("Doorways")]
    public NexusThreshold[] thresholds;

    [Header("Optional")]
    public FractalFlight flight;

    [Header("Render settings")]
    public int stencilBase = 70;
    public int currentQueue = 2000;
    public int maskedQueue = 2100;
    [Range(0.1f, 1f)] public float maskedFractalQuality = 0.6f;

    private Material[] _mats;
    private int[] _matSpace;
    private int _matCount;
    private Renderer[] _plain;
    private int[] _plainSpace;
    private int _plainCount;
    private Collider[] _cols;
    private int[] _colSpace;
    private int _colCount;
    private bool[] _neighbour;
    private int _current = -1;
    private float _defaultGravity = 1f;
    private bool _ready;

    private void Start()
    {
        VRCPlayerApi lp = Networking.LocalPlayer;
        if (Utilities.IsValid(lp)) _defaultGravity = lp.GetGravityStrength();
        Collect();
        SetSpace(startSpace);
    }

    private void Collect()
    {
        int n = spaceRoots.Length;
        _neighbour = new bool[n];

        // Pass 1: count.
        int matCount = 0, plainCount = 0, colCount = 0;
        for (int s = 0; s < n; s++)
        {
            if (spaceRoots[s] == null) continue;
            Renderer[] rs = spaceRoots[s].GetComponentsInChildren<Renderer>(true);
            for (int r = 0; r < rs.Length; r++)
            {
                Material[] ms = rs[r].materials;
                bool plain = false;
                for (int m = 0; m < ms.Length; m++)
                {
                    if (ms[m] != null && ms[m].HasProperty("_StencilComp")) matCount++;
                    else plain = true;
                }
                if (plain) plainCount++;
            }
            colCount += spaceRoots[s].GetComponentsInChildren<Collider>(true).Length;
        }

        _mats = new Material[matCount];
        _matSpace = new int[matCount];
        _plain = new Renderer[plainCount];
        _plainSpace = new int[plainCount];
        _cols = new Collider[colCount];
        _colSpace = new int[colCount];

        // Pass 2: fill.
        for (int s = 0; s < n; s++)
        {
            if (spaceRoots[s] == null) continue;
            Renderer[] rs = spaceRoots[s].GetComponentsInChildren<Renderer>(true);
            for (int r = 0; r < rs.Length; r++)
            {
                Material[] ms = rs[r].materials; // per-renderer instances, runtime only
                bool plain = false;
                for (int m = 0; m < ms.Length; m++)
                {
                    if (ms[m] != null && ms[m].HasProperty("_StencilComp"))
                    {
                        ms[m].SetFloat("_StencilRef", stencilBase + s);
                        _mats[_matCount] = ms[m];
                        _matSpace[_matCount] = s;
                        _matCount++;
                    }
                    else plain = true;
                }
                if (plain)
                {
                    _plain[_plainCount] = rs[r];
                    _plainSpace[_plainCount] = s;
                    _plainCount++;
                }
            }
            Collider[] cs = spaceRoots[s].GetComponentsInChildren<Collider>(true);
            for (int c = 0; c < cs.Length; c++)
            {
                _cols[_colCount] = cs[c];
                _colSpace[_colCount] = s;
                _colCount++;
            }
        }
        _ready = true;
    }

    public int GetCurrentSpace()
    {
        return _current;
    }

    public void SetSpace(int space)
    {
        if (!_ready) return;
        if (space < 0 || space >= spaceRoots.Length) return;
        _current = space;

        for (int s = 0; s < _neighbour.Length; s++) _neighbour[s] = false;
        for (int t = 0; t < thresholds.Length; t++)
        {
            // Locked puzzle gates are inactive. They do not count yet.
            if (thresholds[t] == null || !thresholds[t].gameObject.activeInHierarchy) continue;
            int other = thresholds[t].OtherSide(space);
            if (other >= 0 && other < _neighbour.Length) _neighbour[other] = true;
        }

        for (int s = 0; s < spaceRoots.Length; s++)
        {
            if (spaceRoots[s] != null) spaceRoots[s].SetActive(s == space || _neighbour[s]);
        }

        for (int i = 0; i < _matCount; i++)
        {
            bool cur = _matSpace[i] == space;
            Material m = _mats[i];
            m.SetFloat("_StencilComp", cur ? 8f : 3f); // 8 = Always, 3 = Equal
            m.renderQueue = cur ? currentQueue : maskedQueue;
            if (m.HasProperty("_StateQuality")) m.SetFloat("_StateQuality", cur ? 1f : maskedFractalQuality);
        }
        for (int i = 0; i < _plainCount; i++) _plain[i].enabled = _plainSpace[i] == space;
        for (int i = 0; i < _colCount; i++) _cols[i].enabled = _colSpace[i] == space;

        for (int t = 0; t < thresholds.Length; t++)
        {
            if (thresholds[t] != null && thresholds[t].gameObject.activeInHierarchy) thresholds[t].Refresh(space);
        }

        bool zeroG = spaceZeroGravity != null && space < spaceZeroGravity.Length && spaceZeroGravity[space];
        VRCPlayerApi lp = Networking.LocalPlayer;
        if (Utilities.IsValid(lp)) lp.SetGravityStrength(zeroG ? 0f : _defaultGravity);
        if (flight != null) flight.SetFlightEnabled(zeroG);
    }

    public override void OnPlayerRespawn(VRCPlayerApi player)
    {
        if (Utilities.IsValid(player) && player.isLocal) SetSpace(startSpace);
    }
}
