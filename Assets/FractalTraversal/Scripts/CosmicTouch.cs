// CosmicTouch.cs (UdonSharp)
// Touchable things: stars, planets, alien plants. Reach out and touch one
// (VR: either hand; desktop: walk or fly into it) and it flares, swells and
// rings a note. Each body has its own pitch on a pentatonic scale.
// One script handles many bodies (cheaper than one script each).
// Local only: everyone hears their own touches.

using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class CosmicTouch : UdonSharpBehaviour
{
    public Transform[] bodies;
    [Tooltip("Optional: turned on while the body glows (a halo, a light).")]
    public GameObject[] flares;
    public AudioSource voice;
    public AudioClip chime;
    public float reach = 0.12f;
    [Tooltip("Only works while this space is current (-1 = always).")]
    public NexusSpaceManager manager;
    public int space = -1;
    [Tooltip("Skip the check when the player is farther than this from every body's centre (saves work).")]
    public float activeRadius = 400f;

    private float[] _glow;
    private Vector3[] _base;
    private float[] _cool;
    private bool _ready;

    private void Start()
    {
        if (bodies == null) return;
        int n = bodies.Length;
        _glow = new float[n];
        _cool = new float[n];
        _base = new Vector3[n];
        for (int i = 0; i < n; i++) if (bodies[i] != null) _base[i] = bodies[i].localScale;
        if (flares != null)
            for (int i = 0; i < flares.Length; i++) if (flares[i] != null) flares[i].SetActive(false);
        _ready = true;
    }

    private void Update()
    {
        if (!_ready) return;
        if (space >= 0 && manager != null && manager.GetCurrentSpace() != space) return;
        VRCPlayerApi lp = Networking.LocalPlayer;
        if (!Utilities.IsValid(lp)) return;
        if ((lp.GetPosition() - transform.position).sqrMagnitude > activeRadius * activeRadius) return;

        bool vr = lp.IsUserInVR();
        Vector3 a, b;
        if (vr)
        {
            a = lp.GetTrackingData(VRCPlayerApi.TrackingDataType.LeftHand).position;
            b = lp.GetTrackingData(VRCPlayerApi.TrackingDataType.RightHand).position;
        }
        else
        {
            a = lp.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position;
            b = lp.GetPosition() + Vector3.up * 0.9f;
        }
        float t = Time.time;
        float dt = Time.deltaTime;

        for (int i = 0; i < bodies.Length; i++)
        {
            Transform body = bodies[i];
            if (body == null) continue;
            Vector3 c = body.position;
            float r = body.lossyScale.x * 0.5f; // spheres: radius = half the scale
            float reachHere = vr ? reach : reach + 0.35f;
            float da = (a - c).magnitude - r, db = (b - c).magnitude - r;
            if ((da < reachHere || db < reachHere) && t >= _cool[i])
            {
                _cool[i] = t + 0.6f;
                _glow[i] = 1f;
                if (flares != null && i < flares.Length && flares[i] != null) flares[i].SetActive(true);
                if (voice != null && chime != null)
                {
                    voice.transform.position = c;
                    voice.pitch = Note(i);
                    voice.PlayOneShot(chime);
                }
            }
            if (_glow[i] > 0f)
            {
                _glow[i] = Mathf.Max(0f, _glow[i] - dt * 0.8f);
                body.localScale = _base[i] * (1f + 0.18f * _glow[i]);
                if (_glow[i] <= 0f && flares != null && i < flares.Length && flares[i] != null) flares[i].SetActive(false);
            }
        }
    }

    // Major pentatonic across three octaves.
    private float Note(int i)
    {
        int step = i % 15;
        int oct = step / 5;
        int deg = step % 5;
        int semi = deg == 0 ? 0 : deg == 1 ? 2 : deg == 2 ? 4 : deg == 3 ? 7 : 9;
        return Mathf.Pow(2f, (oct * 12 + semi - 12) / 12f);
    }
}
