// ShatterDrift.cs (UdonSharp)
// The house was shattered and pulled through time and space. This keeps
// its broken pieces moving:
//  - every shard drifts and tumbles slowly around where it was built,
//  - every few seconds one shard "time-slips": it lurches away, hangs
//    there, then drifts back,
//  - now and then the whole set flips era: eraA objects hide and eraB
//    objects show (for example fresh wallpaper <-> rotten boards), then back.
// Shards should be decoration only (no colliders): they move.
//
// Local only. Each player sees their own drift.

using UdonSharp;
using UnityEngine;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class ShatterDrift : UdonSharpBehaviour
{
    public Transform[] shards;
    [Tooltip("How far a shard wanders from home (metres).")]
    public float drift = 0.6f;
    [Tooltip("How far a shard tumbles (degrees). Small shards tumble further.")]
    public float tumble = 12f;
    public float speed = 0.25f;

    [Header("Time slips")]
    public float slipInterval = 6f;
    public float slipDistance = 4f;

    [Header("Era flips (optional)")]
    public GameObject[] eraA;
    public GameObject[] eraB;
    public float eraInterval = 23f;
    public float eraLength = 4f;

    private Vector3[] _home;
    private Quaternion[] _homeRot;
    private float[] _seed;
    private Vector3[] _slip;
    private int _slipShard = -1;
    private Vector3 _slipTarget;
    private float _slipStart;
    private float _nextSlip;
    private float _nextEra;
    private bool _eraFlipped;
    private bool _ready;

    private void Start()
    {
        if (shards == null) return;
        int n = shards.Length;
        _home = new Vector3[n];
        _homeRot = new Quaternion[n];
        _seed = new float[n];
        _slip = new Vector3[n];
        for (int i = 0; i < n; i++)
        {
            if (shards[i] == null) continue;
            _home[i] = shards[i].localPosition;
            _homeRot[i] = shards[i].localRotation;
            _seed[i] = i * 1.618f + Random.Range(0f, 6.28f);
        }
        _nextSlip = Time.time + Random.Range(1f, slipInterval);
        _nextEra = Time.time + eraInterval * Random.Range(0.5f, 1f);
        SetEra(false);
        _ready = true;
    }

    private void Update()
    {
        if (!_ready) return;
        float now = Time.time;
        float t = now * speed;

        // Time slip: pick a shard, lurch it out (0.6 s), hold, glide back (4 s).
        if (now >= _nextSlip)
        {
            _nextSlip = now + slipInterval * Random.Range(0.6f, 1.4f);
            _slipShard = Random.Range(0, shards.Length);
            _slipTarget = Random.onUnitSphere * slipDistance;
            _slipStart = now;
        }
        if (_slipShard >= 0)
        {
            float a = now - _slipStart;
            float k;
            if (a < 0.6f) k = Mathf.SmoothStep(0f, 1f, a / 0.6f);
            else if (a < 2f) k = 1f;
            else k = 1f - Mathf.SmoothStep(0f, 1f, (a - 2f) / 4f);
            _slip[_slipShard] = _slipTarget * k;
            if (a > 6f) { _slip[_slipShard] = Vector3.zero; _slipShard = -1; }
        }

        for (int i = 0; i < shards.Length; i++)
        {
            Transform s = shards[i];
            if (s == null) continue;
            float e = _seed[i];
            Vector3 off = new Vector3(Mathf.Sin(t * 1.3f + e), Mathf.Sin(t * 0.9f + e * 2f), Mathf.Cos(t * 1.1f + e * 3f)) * drift;
            s.localPosition = _home[i] + off + _slip[i];
            s.localRotation = _homeRot[i] * Quaternion.Euler(
                Mathf.Sin(t * 0.7f + e) * tumble, Mathf.Sin(t * 0.5f + e * 1.7f) * tumble, Mathf.Cos(t * 0.6f + e * 2.3f) * tumble);
        }

        // Era flips.
        if (now >= _nextEra)
        {
            _eraFlipped = !_eraFlipped;
            SetEra(_eraFlipped);
            _nextEra = now + (_eraFlipped ? eraLength : eraInterval * Random.Range(0.7f, 1.3f));
        }
    }

    private void SetEra(bool flipped)
    {
        if (eraA != null)
            for (int i = 0; i < eraA.Length; i++) if (eraA[i] != null) eraA[i].SetActive(!flipped);
        if (eraB != null)
            for (int i = 0; i < eraB.Length; i++) if (eraB[i] != null) eraB[i].SetActive(flipped);
    }
}
