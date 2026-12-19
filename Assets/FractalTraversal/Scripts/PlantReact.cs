// PlantReact.cs (UdonSharp)
// Alien plants that notice you.
//  - lookers: eye-stalks that turn to watch the nearest player's head.
//  - openers: pods/petals (pivots) that open while a player is near and
//    close again when you leave.
// Touch reactions (glow + note) come from CosmicTouch.
// Local only.

using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class PlantReact : UdonSharpBehaviour
{
    public Transform[] lookers;
    public float lookRadius = 9f;
    public Transform[] openers;
    [Tooltip("Open pose = closed pose rotated by this (local degrees).")]
    public Vector3 openAngles = new Vector3(-70f, 0f, 0f);
    public float openRadius = 4f;
    public float speed = 2f;

    private Quaternion[] _lookRest;
    private Quaternion[] _closed;
    private float[] _open;
    private bool _ready;

    private void Start()
    {
        _lookRest = new Quaternion[lookers.Length];
        for (int i = 0; i < lookers.Length; i++) if (lookers[i] != null) _lookRest[i] = lookers[i].rotation;
        _closed = new Quaternion[openers.Length];
        _open = new float[openers.Length];
        for (int i = 0; i < openers.Length; i++) if (openers[i] != null) _closed[i] = openers[i].localRotation;
        _ready = true;
    }

    private void Update()
    {
        if (!_ready) return;
        VRCPlayerApi lp = Networking.LocalPlayer;
        if (!Utilities.IsValid(lp)) return;
        Vector3 head = lp.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position;
        float dt = Time.deltaTime;

        for (int i = 0; i < lookers.Length; i++)
        {
            Transform t = lookers[i];
            if (t == null) continue;
            Vector3 d = head - t.position;
            Quaternion want = d.magnitude < lookRadius ? Quaternion.LookRotation(d.normalized, Vector3.up) : _lookRest[i];
            t.rotation = Quaternion.Slerp(t.rotation, want, 1f - Mathf.Exp(-dt * speed * 2f));
        }
        for (int i = 0; i < openers.Length; i++)
        {
            Transform t = openers[i];
            if (t == null) continue;
            float target = (head - t.position).magnitude < openRadius ? 1f : 0f;
            _open[i] = Mathf.MoveTowards(_open[i], target, dt * speed * 0.5f);
            float k = _open[i] * _open[i] * (3f - 2f * _open[i]);
            t.localRotation = _closed[i] * Quaternion.Euler(openAngles * k);
        }
    }
}
