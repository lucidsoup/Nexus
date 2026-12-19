// PuzzleBox.cs (UdonSharp)
// One non-Euclidean puzzle room. Works only while its space is the current
// space of the local player.
// - Keys: walk into a key orb to take it. A light turns on at the pedestal.
// - When all keys are taken, the "unlock" objects turn on (for example the
//   gate doorway to the next room) and the space manager refreshes.
// - Fall loop: if you fall below fallY, you drop back in from above a
//   landing point. Until key altFallKey is taken, you land at altFallTarget
//   instead (a place that can only be reached by falling).
//
// Local only. Nothing is synced. Each player solves the room for themselves.

using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class PuzzleBox : UdonSharpBehaviour
{
    public NexusSpaceManager manager;
    public int space = 1;

    [Header("Keys")]
    public Transform[] keys;
    [Tooltip("One per key. Turned on when that key is taken.")]
    public GameObject[] keyLights;
    public float pickupRadius = 1.6f;

    [Header("Reward")]
    [Tooltip("Turned on when all keys are taken.")]
    public GameObject[] unlockObjects;

    [Header("Fall loop")]
    public float fallY = -12f;
    [Tooltip("Where you drop back in. Put it 8-12 m above a floor.")]
    public Transform fallTarget;
    [Tooltip("Optional: while key altFallKey is not taken, you drop in here instead.")]
    public Transform altFallTarget;
    public int altFallKey = -1;
    [Tooltip("Vertical fold: you drop back in from this height at the spot where you fell (or the nearest spot toward foldCentre that has ground). 0 = off.")]
    public float foldTopY = 0f;
    public Vector3 foldCentre;
    [Tooltip("Fold drops never land inside this area (x and z only). Keeps puzzle steps from being skipped. Min = Max = off.")]
    public Vector3 foldBlockMin;
    public Vector3 foldBlockMax;

    private bool[] _taken;
    private int _count;
    private bool _solved;
    private Vector3[] _home;

    private void Start()
    {
        int n = keys == null ? 0 : keys.Length;
        _taken = new bool[n];
        _home = new Vector3[n];
        for (int i = 0; i < n; i++)
        {
            if (keys[i] != null) _home[i] = keys[i].position;
        }
        if (keyLights != null)
        {
            for (int i = 0; i < keyLights.Length; i++)
                if (keyLights[i] != null) keyLights[i].SetActive(false);
        }
        if (unlockObjects != null)
        {
            for (int i = 0; i < unlockObjects.Length; i++)
                if (unlockObjects[i] != null) unlockObjects[i].SetActive(false);
        }
    }

    private void Update()
    {
        if (manager == null || manager.GetCurrentSpace() != space) return;
        VRCPlayerApi lp = Networking.LocalPlayer;
        if (!Utilities.IsValid(lp)) return;
        Vector3 pos = lp.GetPosition();
        Vector3 head = lp.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position;
        float t = Time.time;

        // Keys bob and spin. Take one by touching it with your body or head.
        for (int i = 0; i < _taken.Length; i++)
        {
            if (_taken[i] || keys[i] == null) continue;
            keys[i].position = _home[i] + Vector3.up * (0.15f * Mathf.Sin(t * 1.7f + i * 2.1f));
            keys[i].rotation = Quaternion.Euler(t * 40f, t * 70f + i * 90f, 0f);
            Vector3 k = keys[i].position;
            if ((k - pos).magnitude < pickupRadius || (k - head).magnitude < pickupRadius) Take(i);
        }

        if (pos.y < fallY) FallLoop(lp);
    }

    private void Take(int i)
    {
        _taken[i] = true;
        keys[i].gameObject.SetActive(false);
        if (keyLights != null && i < keyLights.Length && keyLights[i] != null) keyLights[i].SetActive(true);
        _count++;
        if (!_solved && _count >= _taken.Length) Solve();
    }

    private void Solve()
    {
        _solved = true;
        if (unlockObjects != null)
        {
            for (int i = 0; i < unlockObjects.Length; i++)
                if (unlockObjects[i] != null) unlockObjects[i].SetActive(true);
        }
        // Rebuild the neighbour list, so a new gate shows the room behind it.
        // Again one frame later, after the gate's own behaviour has started.
        manager.SetSpace(space);
        SendCustomEventDelayedFrames(nameof(RefreshSpace), 2);
    }

    public void RefreshSpace()
    {
        if (manager != null && manager.GetCurrentSpace() == space) manager.SetSpace(space);
    }

    private void FallLoop(VRCPlayerApi lp)
    {
        Transform target = fallTarget;
        bool alt = altFallTarget != null && altFallKey >= 0 && altFallKey < _taken.Length && !_taken[altFallKey];
        if (alt) target = altFallTarget;

        // The room folds onto itself vertically: out of the floor, in from
        // the ceiling, above the same spot (or a little nearer the centre).
        if (!alt && foldTopY > fallY)
        {
            Vector3 pos = lp.GetPosition();
            Vector3 v = lp.GetVelocity();
            for (int s = 0; s < 4; s++)
            {
                Vector3 xz = Vector3.Lerp(new Vector3(pos.x, 0f, pos.z), new Vector3(foldCentre.x, 0f, foldCentre.z), s / 3f);
                Vector3 from = new Vector3(xz.x, foldTopY, xz.z);
                RaycastHit hit;
                if (Physics.Raycast(from, Vector3.down, out hit, foldTopY - fallY))
                {
                    Vector3 h = hit.point;
                    bool blocked = h.x >= foldBlockMin.x && h.x <= foldBlockMax.x && h.z >= foldBlockMin.z && h.z <= foldBlockMax.z;
                    if (blocked) continue;
                    lp.TeleportTo(from, lp.GetRotation());
                    lp.SetVelocity(new Vector3(v.x * 0.5f, Mathf.Max(v.y, -6f), v.z * 0.5f));
                    return;
                }
            }
        }

        if (target == null) return;
        lp.TeleportTo(target.position, lp.GetRotation());
        lp.SetVelocity(Vector3.zero);
    }
}
