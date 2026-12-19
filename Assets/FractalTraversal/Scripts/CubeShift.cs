// CubeShift.cs (UdonSharp)
// A grid of cube rooms that keeps rearranging itself, like a sliding
// puzzle: one slot is always empty, and every `interval` seconds a room
// next to it slides in. While a room moves, every hatch seals; when it
// stops, hatches open only between rooms that touch. A hatch with nothing
// behind it stays shut. Rooms with a player inside never move.
//
// Slots: i + j * size, slot centre = gridOrigin + (i, 0, j) * spacing.
// Shutters: shutters[cell * 4 + side], side 0 = +z, 1 = +x, 2 = -z, 3 = -x.
// Active shutter = closed hatch.
// Synced: the owner decides the moves, everyone animates them.

using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class CubeShift : UdonSharpBehaviour
{
    public Transform[] cells;
    public Transform gridOrigin;
    public int size = 4;
    public float spacing = 6f;
    public GameObject[] shutters;
    [Tooltip("Slot whose -z side opens onto the entry vestibule.")]
    public int entrySlot = 1;
    [Tooltip("The vestibule's own hatch (active = closed).")]
    public GameObject entryShutter;
    public float interval = 18f;
    public float moveTime = 4f;
    [Tooltip("Plays at the moving room (grinding).")]
    public AudioSource moveSound;

    [UdonSynced] public int[] slotCell = new int[0];
    [UdonSynced] private int _movingCell = -1;
    [UdonSynced] private int _fromSlot;
    [UdonSynced] private int _toSlot;
    [UdonSynced] private int _serial;

    private int _lastSerial = -1;
    private bool _animating;
    private float _moveStart;
    private float _next;

    private void Start()
    {
        int n = size * size;
        if (slotCell == null || slotCell.Length != n)
        {
            slotCell = new int[n];
            for (int s = 0; s < n; s++) slotCell[s] = s < cells.Length ? s : -1;
        }
        if (Networking.IsOwner(gameObject)) RequestSerialization();
        _next = Time.time + interval;
        Snap();
        RefreshHatches();
    }

    private void Update()
    {
        if (Networking.IsOwner(gameObject) && !_animating && Time.time >= _next)
        {
            _next = Time.time + interval;
            TryMove();
        }
        if (!_animating) return;

        float k = Mathf.Clamp01((Time.time - _moveStart) / moveTime);
        k = k * k * (3f - 2f * k);
        if (_movingCell >= 0 && _movingCell < cells.Length && cells[_movingCell] != null)
            cells[_movingCell].position = Vector3.Lerp(SlotPos(_fromSlot), SlotPos(_toSlot), k);
        if (k >= 1f)
        {
            _animating = false;
            Snap();
            RefreshHatches();
        }
    }

    private void TryMove()
    {
        int n = size * size;
        int empty = -1;
        for (int s = 0; s < n; s++) if (slotCell[s] < 0) { empty = s; break; }
        if (empty < 0) return;

        // Slots with a player inside (any player) are not moved.
        bool[] busy = new bool[n];
        VRCPlayerApi[] players = new VRCPlayerApi[VRCPlayerApi.GetPlayerCount()];
        VRCPlayerApi.GetPlayers(players);
        for (int p = 0; p < players.Length; p++)
        {
            if (!Utilities.IsValid(players[p])) continue;
            int s = SlotAt(players[p].GetPosition());
            if (s >= 0) busy[s] = true;
        }

        int ei = empty % size, ej = empty / size;
        int[] cand = new int[4];
        int count = 0;
        if (ei > 0) cand[count++] = empty - 1;
        if (ei < size - 1) cand[count++] = empty + 1;
        if (ej > 0) cand[count++] = empty - size;
        if (ej < size - 1) cand[count++] = empty + size;
        int start = Random.Range(0, 4);
        for (int t = 0; t < count; t++)
        {
            int from = cand[(start + t) % count];
            if (busy[from] || slotCell[from] < 0) continue;
            _movingCell = slotCell[from];
            _fromSlot = from;
            _toSlot = empty;
            slotCell[empty] = _movingCell;
            slotCell[from] = -1;
            _serial++;
            RequestSerialization();
            Begin();
            return;
        }
    }

    public override void OnDeserialization()
    {
        if (_serial != _lastSerial && _movingCell >= 0 && _lastSerial >= 0)
        {
            Begin();
        }
        else
        {
            _lastSerial = _serial;
            if (!_animating) { Snap(); RefreshHatches(); }
        }
    }

    private void Begin()
    {
        _lastSerial = _serial;
        _animating = true;
        _moveStart = Time.time;
        // Seal everything while the maze moves.
        if (shutters != null)
            for (int i = 0; i < shutters.Length; i++) if (shutters[i] != null) shutters[i].SetActive(true);
        if (entryShutter != null) entryShutter.SetActive(true);
        if (moveSound != null && _movingCell >= 0 && _movingCell < cells.Length)
        {
            moveSound.transform.position = cells[_movingCell].position;
            moveSound.Play();
        }
    }

    private Vector3 SlotPos(int s)
    {
        return gridOrigin.TransformPoint(new Vector3((s % size) * spacing, 0f, (s / size) * spacing));
    }

    private int SlotAt(Vector3 world)
    {
        Vector3 l = gridOrigin.InverseTransformPoint(world);
        if (l.y < -0.5f || l.y > spacing) return -1;
        int i = Mathf.RoundToInt(l.x / spacing), j = Mathf.RoundToInt(l.z / spacing);
        if (i < 0 || j < 0 || i >= size || j >= size) return -1;
        return i + j * size;
    }

    private void Snap()
    {
        if (slotCell == null) return;
        for (int s = 0; s < slotCell.Length; s++)
        {
            int c = slotCell[s];
            if (c >= 0 && c < cells.Length && cells[c] != null) cells[c].position = SlotPos(s);
        }
    }

    private void RefreshHatches()
    {
        if (shutters == null || slotCell == null) return;
        int n = size * size;
        for (int s = 0; s < n; s++)
        {
            int c = slotCell[s];
            if (c < 0 || c * 4 + 3 >= shutters.Length) continue;
            int i = s % size, j = s / size;
            SetShut(c, 0, !(j < size - 1 && slotCell[s + size] >= 0));
            SetShut(c, 1, !(i < size - 1 && slotCell[s + 1] >= 0));
            SetShut(c, 2, !((j > 0 && slotCell[s - size] >= 0) || s == entrySlot));
            SetShut(c, 3, !(i > 0 && slotCell[s - 1] >= 0));
        }
        if (entryShutter != null) entryShutter.SetActive(slotCell[entrySlot] < 0);
    }

    private void SetShut(int cell, int side, bool shut)
    {
        GameObject g = shutters[cell * 4 + side];
        if (g != null) g.SetActive(shut);
    }
}
