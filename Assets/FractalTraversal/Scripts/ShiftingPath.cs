// ShiftingPath.cs (UdonSharp)
// A walkway that keeps rerouting itself. The path is a chain of tiles that
// starts at this transform (heading along its +Z). At intervals, every part
// of the path ahead of the local player picks a new random route, and the
// tiles glide to their new places. The tile under the player and a few
// tiles ahead are locked, so the ground never moves under your feet.
//
// Gravity spaces: the path turns left and right and climbs in gentle ramps.
// Zero-gravity spaces: the path also pitches up and down through the fractal.
//
// Local only. Nothing is synced. Each player sees their own path, the same as
// each player has their own current space.

using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class ShiftingPath : UdonSharpBehaviour
{
    [Header("Tiles (one per segment, in path order)")]
    public Transform[] tiles;
    public float segmentLength = 3f;
    public float width = 2.4f;
    public float thickness = 0.25f;

    [Header("Shape")]
    [Tooltip("True = the path also pitches up and down (for flight spaces).")]
    public bool zeroGravity;
    [Tooltip("Gravity: ramp angle. Zero gravity: pitch change per segment.")]
    public float slopeDegrees = 14f;
    [Tooltip("Zero gravity: the largest total pitch of the path.")]
    public float maxPitch = 55f;
    [Tooltip("World-space box that the path stays inside.")]
    public Vector3 boundsMin = new Vector3(-50, 0, -50);
    public Vector3 boundsMax = new Vector3(50, 20, 50);

    [Header("Shifting")]
    [Tooltip("Mean seconds between reroutes.")]
    public float shiftInterval = 5f;
    [Tooltip("How fast the tiles glide to a new route. Higher = faster.")]
    public float glideSpeed = 1.2f;
    [Tooltip("Tiles ahead of the player that never move.")]
    public int lockAhead = 2;
    [Tooltip("Tiles at the start of the path that never move (keeps the entrance stable).")]
    public int lockStart = 2;
    [Tooltip("The player counts as on the path when this close to it (metres).")]
    public float onPathDistance = 4f;

    [Header("Puzzle targets (optional)")]
    [Tooltip("Island landing points (top surface centre). Some reroutes steer the path to one of them; the rest of the path then folds away.")]
    public Transform[] targets;
    [Range(0f, 1f)] public float targetChance = 0.6f;
    [Tooltip("The path has arrived when its end is this close to the target (metres, horizontal).")]
    public float targetRadius = 2.5f;

    // Nodes: N + 1 points. Segment j goes from node j to node j + 1.
    private Vector3[] _cur;
    private Vector3[] _tgt;
    private float[] _yaw;
    private float[] _pitch;
    private int _n;
    private float _baseYaw;
    private float _nextShift;
    private bool _moving;
    private bool _ready;

    private void Start()
    {
        _n = tiles.Length;
        if (_n == 0) return;
        _cur = new Vector3[_n + 1];
        _tgt = new Vector3[_n + 1];
        _yaw = new float[_n];
        _pitch = new float[_n];

        Vector3 f = transform.forward;
        _baseYaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
        _tgt[0] = transform.position;

        // The first locked tiles go straight out from the entrance.
        int straight = Mathf.Clamp(lockStart, 1, _n);
        for (int j = 0; j < straight; j++)
        {
            _yaw[j] = _baseYaw;
            _pitch[j] = 0f;
            _tgt[j + 1] = _tgt[j] + Dir(_baseYaw, 0f) * segmentLength;
        }
        Generate(straight, PickTarget());
        for (int i = 0; i <= _n; i++) _cur[i] = _tgt[i];
        _ready = true;
        ApplyTiles();
        ScheduleShift();
    }

    private void OnEnable()
    {
        // Reroute soon after the player comes into (or looks into) this space.
        if (_ready) _nextShift = Time.time + 1f;
    }

    private void Update()
    {
        if (!_ready) return;

        if (Time.time >= _nextShift)
        {
            Shift();
            ScheduleShift();
        }

        if (_moving)
        {
            float k = 1f - Mathf.Exp(-glideSpeed * Time.deltaTime);
            float maxGap = 0f;
            for (int i = 0; i <= _n; i++)
            {
                _cur[i] = Vector3.Lerp(_cur[i], _tgt[i], k);
                float gap = (_tgt[i] - _cur[i]).sqrMagnitude;
                if (gap > maxGap) maxGap = gap;
            }
            if (maxGap < 0.0001f)
            {
                for (int i = 0; i <= _n; i++) _cur[i] = _tgt[i];
                _moving = false;
            }
            ApplyTiles();
        }
    }

    // For FractalRoots: the visible node positions (N + 1 of them).
    public int GetNodeCount()
    {
        return _ready ? _n + 1 : 0;
    }

    public Vector3 GetNode(int i)
    {
        return _cur[i];
    }

    private void ScheduleShift()
    {
        _nextShift = Time.time + shiftInterval * Random.Range(0.7f, 1.3f);
    }

    // Reroute every segment that is not locked.
    private void Shift()
    {
        int first = lockStart;
        int p = PlayerSegment();
        if (p >= 0) first = Mathf.Max(first, p + 1 + lockAhead);
        if (first >= _n) return;
        // Locked tiles stop where they are now, even if they were still gliding.
        for (int i = 0; i <= first; i++) _tgt[i] = _cur[i];
        Generate(first, PickTarget());
        _moving = true;
    }

    // Returns a target index to steer to, or -1 for a random tangle.
    // Never picks the island the player is standing on.
    private int PickTarget()
    {
        if (targets == null || targets.Length == 0) return -1;
        if (Random.value > targetChance) return -1;
        int skip = -1;
        VRCPlayerApi lp = Networking.LocalPlayer;
        if (Utilities.IsValid(lp))
        {
            Vector3 pos = lp.GetPosition();
            for (int i = 0; i < targets.Length; i++)
            {
                if (targets[i] == null) continue;
                Vector3 d = targets[i].position - pos;
                d.y = 0f;
                if (d.magnitude < targetRadius + 4f) skip = i;
            }
        }
        int pick = Random.Range(0, targets.Length);
        if (pick == skip) pick = (pick + 1) % targets.Length;
        if (pick == skip || targets[pick] == null) return -1;
        return pick;
    }

    // Index of the segment nearest the local player, or -1 if the player is
    // not on or near the path.
    private int PlayerSegment()
    {
        VRCPlayerApi lp = Networking.LocalPlayer;
        if (!Utilities.IsValid(lp)) return -1;
        Vector3 pos = lp.GetPosition();
        int best = -1;
        float bestD = onPathDistance * onPathDistance;
        for (int j = 0; j < _n; j++)
        {
            // Use the current (visible) positions: that is where the player stands.
            Vector3 a = _cur[j];
            Vector3 ab = _cur[j + 1] - a;
            float len2 = ab.sqrMagnitude;
            float t = len2 > 0.0001f ? Mathf.Clamp01(Vector3.Dot(pos - a, ab) / len2) : 0f;
            float d = (a + ab * t - pos).sqrMagnitude;
            if (d < bestD) { bestD = d; best = j; }
        }
        return best;
    }

    // Random walk from segment `from` to the end. Each step tries a few turns
    // and keeps the first one that stays in bounds and clear of the rest of
    // the path. If none fits, it turns toward the centre of the bounds.
    // With a target (>= 0), the walk steers to it instead: turns of up to 90
    // degrees in 45 degree steps, and ramps that end level with the island.
    // When it arrives, the rest of the nodes fold onto the end point, so the
    // spare tiles shrink away.
    private void Generate(int from, int target)
    {
        Vector3 centre = (boundsMin + boundsMax) * 0.5f;
        float clear2 = segmentLength * 0.99f;
        clear2 *= clear2;
        bool steer = target >= 0;
        Vector3 goal = steer ? targets[target].position : Vector3.zero;

        for (int j = from; j < _n; j++)
        {
            float prevYaw = j > 0 ? _yaw[j - 1] : _baseYaw;
            float prevPitch = j > 0 ? _pitch[j - 1] : 0f;
            Vector3 start = _tgt[j];

            if (steer)
            {
                Vector3 to = goal - start;
                float want = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                float turn = Mathf.Clamp(Mathf.DeltaAngle(prevYaw, want), -90f, 90f);
                float sYaw = prevYaw + Mathf.Round(turn / 45f) * 45f;
                float sPitch = Mathf.Asin(Mathf.Clamp(to.y / segmentLength, -1f, 1f)) * Mathf.Rad2Deg;
                sPitch = Mathf.Clamp(sPitch, -slopeDegrees, slopeDegrees);
                _yaw[j] = sYaw;
                _pitch[j] = sPitch;
                Vector3 sNext = start + Dir(sYaw, sPitch) * segmentLength;
                _tgt[j + 1] = sNext;

                Vector3 flat = goal - sNext;
                flat.y = 0f;
                if (flat.magnitude < targetRadius && Mathf.Abs(goal.y - sNext.y) < 0.05f)
                {
                    for (int k = j + 2; k <= _n; k++) _tgt[k] = sNext;
                    for (int k = j + 1; k < _n; k++) { _yaw[k] = sYaw; _pitch[k] = 0f; }
                    return;
                }
                continue;
            }

            bool found = false;

            for (int attempt = 0; attempt < 8 && !found; attempt++)
            {
                float yaw = prevYaw + YawStep();
                float pitch;
                if (zeroGravity)
                {
                    pitch = Mathf.Clamp(prevPitch + PitchStep(), -maxPitch, maxPitch);
                }
                else
                {
                    // Ramps only on straight segments, so corners stay flat.
                    pitch = (yaw == prevYaw) ? PitchStep() : 0f;
                }

                Vector3 next = start + Dir(yaw, pitch) * segmentLength;
                if (!InBounds(next)) continue;

                bool clear = true;
                for (int m = 0; m < j; m++)
                {
                    if ((_tgt[m] - next).sqrMagnitude < clear2) { clear = false; break; }
                }
                if (!clear) continue;

                _yaw[j] = yaw;
                _pitch[j] = pitch;
                _tgt[j + 1] = next;
                found = true;
            }

            if (!found)
            {
                Vector3 to = centre - start;
                float yaw = Mathf.Round(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg / 45f) * 45f;
                float pitch = 0f;
                if (zeroGravity)
                {
                    float flat = new Vector2(to.x, to.z).magnitude;
                    pitch = Mathf.Clamp(Mathf.Atan2(to.y, flat) * Mathf.Rad2Deg, -maxPitch, maxPitch);
                }
                _yaw[j] = yaw;
                _pitch[j] = pitch;
                _tgt[j + 1] = start + Dir(yaw, pitch) * segmentLength;
            }
        }
    }

    private float YawStep()
    {
        // Straight is most likely, then 45 degree bends, then right angles.
        int r = Random.Range(0, 8);
        if (r < 3) return 0f;
        if (r == 3) return 45f;
        if (r == 4) return -45f;
        if (r == 5) return 90f;
        if (r == 6) return -90f;
        return 0f;
    }

    private float PitchStep()
    {
        int r = Random.Range(0, 4);
        if (r == 2) return slopeDegrees;
        if (r == 3) return -slopeDegrees;
        return 0f;
    }

    private bool InBounds(Vector3 p)
    {
        return p.x >= boundsMin.x && p.x <= boundsMax.x
            && p.y >= boundsMin.y && p.y <= boundsMax.y
            && p.z >= boundsMin.z && p.z <= boundsMax.z;
    }

    private Vector3 Dir(float yaw, float pitch)
    {
        return Quaternion.Euler(-pitch, yaw, 0f) * Vector3.forward;
    }

    // Each tile spans its two nodes. It is one width longer than the segment,
    // so the tiles overlap and fill the outer side of each corner. Every other
    // tile sits 1 cm higher, so the overlaps do not flicker.
    private void ApplyTiles()
    {
        for (int j = 0; j < _n; j++)
        {
            Transform t = tiles[j];
            if (t == null) continue;
            Vector3 a = _cur[j];
            Vector3 d = _cur[j + 1] - a;
            float len = d.magnitude;
            // Folded-away tiles hide (and their colliders go with them).
            bool show = len >= 0.05f;
            if (t.gameObject.activeSelf != show) t.gameObject.SetActive(show);
            if (!show) continue;
            Quaternion rot = Quaternion.LookRotation(d / len, Vector3.up);
            Vector3 up = rot * Vector3.up;
            float lift = (j % 2 == 0) ? 0f : 0.01f;
            t.position = a + d * 0.5f + up * (lift - thickness * 0.5f);
            t.rotation = rot;
            t.localScale = new Vector3(width, thickness, len + width);
        }
    }
}
