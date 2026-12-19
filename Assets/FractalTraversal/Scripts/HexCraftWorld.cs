// HexCraftWorld.cs (UdonSharp)
// A block world made of hexagonal prisms. Break blocks with the Hex Pick,
// place new ones with the Hex Wand (HexTool.cs). Everyone shares the same
// world: each edit is an "op" in a synced list, and late joiners replay it.
//
// Grid (local to gridOrigin): pointy-top hexes with circumradius R in XZ,
// layers of height H in Y. Axial (q, r):
//   x = R * sqrt(3) * (q + r / 2),  z = R * 1.5 * r,  y = layer * H.
// Block pivots sit at the cell centre (y = layer * H + H / 2).
// Cell index = (q + Half) + (r + Half) * Span + layer * Span * Span.
// Op = cell * 16 + type * 2 + (place ? 1 : 0).

using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class HexCraftWorld : UdonSharpBehaviour
{
    public Transform gridOrigin;
    public float cellRadius = 0.6f;
    public float cellHeight = 0.6f;
    [Tooltip("The built terrain blocks.")]
    public Transform[] blocks;
    [Tooltip("Spare blocks for placing (start inactive).")]
    public Transform[] pool;
    [Tooltip("Block materials, by type.")]
    public Material[] typeMaterials;
    public AudioSource sfx;
    public AudioClip breakClip;
    public AudioClip placeClip;

    private const int Half = 24;
    private const int Span = 49;
    private const int Layers = 20;
    private const int MaxOps = 480;

    [UdonSynced] private int[] _ops = new int[MaxOps];
    [UdonSynced] private int _opCount;

    private int[] _cellBlock; // cell -> block index + 1
    private int[] _cellPool;  // cell -> pool index + 1
    private int[] _poolCell;  // pool index -> cell (-1 = free)
    private bool _ready;

    private void Start()
    {
        _cellBlock = new int[Span * Span * Layers];
        _cellPool = new int[Span * Span * Layers];
        _poolCell = new int[pool.Length];
        for (int i = 0; i < blocks.Length; i++)
        {
            int c = CellAt(blocks[i].position);
            if (c >= 0) _cellBlock[c] = i + 1;
        }
        for (int i = 0; i < pool.Length; i++) { _poolCell[i] = -1; pool[i].gameObject.SetActive(false); }
        _ready = true;
        Replay();
    }

    // ---- Called by the tools ----

    public bool IsBlock(Transform t)
    {
        return t != null && (t.name.StartsWith("Hex_") || t.name.StartsWith("HexP_"));
    }

    public void BreakAt(Vector3 blockPos)
    {
        int c = CellAt(blockPos);
        if (c < 0 || !Occupied(c)) return;
        Push(c * 16);
        Play(breakClip, blockPos);
    }

    public void PlaceAt(Vector3 point, int type)
    {
        int c = CellAt(point);
        if (c < 0 || Occupied(c)) return;
        // Not inside the local player.
        Vector3 me = Networking.LocalPlayer.GetPosition();
        Vector3 centre = CellCentre(c);
        if (new Vector2(me.x - centre.x, me.z - centre.z).magnitude < cellRadius * 0.9f && centre.y > me.y - cellHeight * 0.5f && centre.y < me.y + 1.8f) return;
        Push(c * 16 + (type & 7) * 2 + 1);
        Play(placeClip, centre);
    }

    // ---- Ops ----

    private void Push(int op)
    {
        if (!Networking.IsOwner(gameObject)) Networking.SetOwner(Networking.LocalPlayer, gameObject);
        if (_opCount >= MaxOps)
        {
            // Full: forget the oldest quarter (their effect is kept locally
            // by the current state, but late joiners will not see them).
            int drop = MaxOps / 4;
            for (int i = drop; i < MaxOps; i++) _ops[i - drop] = _ops[i];
            _opCount -= drop;
        }
        _ops[_opCount++] = op;
        Apply(op);
        RequestSerialization();
    }

    public override void OnDeserialization()
    {
        if (_ready) Replay();
    }

    private void Replay()
    {
        for (int i = 0; i < blocks.Length; i++) blocks[i].gameObject.SetActive(true);
        for (int i = 0; i < pool.Length; i++)
        {
            if (_poolCell[i] >= 0) _cellPool[_poolCell[i]] = 0;
            _poolCell[i] = -1;
            pool[i].gameObject.SetActive(false);
        }
        for (int i = 0; i < _opCount; i++) Apply(_ops[i]);
    }

    private void Apply(int op)
    {
        int c = op / 16;
        bool place = (op & 1) == 1;
        int type = (op / 2) & 7;
        if (c < 0 || c >= _cellBlock.Length) return;
        if (place)
        {
            if (Occupied(c)) return;
            int p = FreePool();
            if (p < 0) return;
            Transform b = pool[p];
            b.position = CellCentre(c);
            b.rotation = gridOrigin.rotation;
            if (typeMaterials != null && type < typeMaterials.Length)
            {
                MeshRenderer mr = b.GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterial = typeMaterials[type];
            }
            b.gameObject.SetActive(true);
            _poolCell[p] = c;
            _cellPool[c] = p + 1;
        }
        else
        {
            int bi = _cellBlock[c] - 1;
            if (bi >= 0 && blocks[bi].gameObject.activeSelf) { blocks[bi].gameObject.SetActive(false); return; }
            int pi = _cellPool[c] - 1;
            if (pi >= 0)
            {
                pool[pi].gameObject.SetActive(false);
                _poolCell[pi] = -1;
                _cellPool[c] = 0;
            }
        }
    }

    private bool Occupied(int c)
    {
        int bi = _cellBlock[c] - 1;
        if (bi >= 0 && blocks[bi].gameObject.activeSelf) return true;
        return _cellPool[c] > 0;
    }

    private int FreePool()
    {
        for (int i = 0; i < _poolCell.Length; i++) if (_poolCell[i] < 0) return i;
        return -1;
    }

    private void Play(AudioClip clip, Vector3 at)
    {
        if (sfx == null || clip == null) return;
        sfx.transform.position = at;
        sfx.pitch = Random.Range(0.85f, 1.2f);
        sfx.PlayOneShot(clip);
    }

    // ---- Grid maths ----

    public int CellAt(Vector3 world)
    {
        Vector3 l = gridOrigin.InverseTransformPoint(world);
        float fq = (0.57735027f * l.x - l.z / 3f) / cellRadius;
        float fr = (2f / 3f * l.z) / cellRadius;
        float fs = -fq - fr;
        int q = Mathf.RoundToInt(fq), r = Mathf.RoundToInt(fr), s = Mathf.RoundToInt(fs);
        float dq = Mathf.Abs(q - fq), dr = Mathf.Abs(r - fr), ds = Mathf.Abs(s - fs);
        if (dq > dr && dq > ds) q = -r - s;
        else if (dr > ds) r = -q - s;
        int layer = Mathf.FloorToInt(l.y / cellHeight);
        if (q < -Half || q > Half || r < -Half || r > Half || layer < 0 || layer >= Layers) return -1;
        return (q + Half) + (r + Half) * Span + layer * Span * Span;
    }

    public Vector3 CellCentre(int c)
    {
        int layer = c / (Span * Span);
        int rem = c - layer * Span * Span;
        int r = rem / Span - Half;
        int q = rem % Span - Half;
        Vector3 l = new Vector3(cellRadius * 1.7320508f * (q + r * 0.5f), layer * cellHeight + cellHeight * 0.5f, cellRadius * 1.5f * r);
        return gridOrigin.TransformPoint(l);
    }
}
