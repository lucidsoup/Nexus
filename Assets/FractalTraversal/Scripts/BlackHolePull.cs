// BlackHolePull.cs (UdonSharp)
// The galaxy's black hole. Inside pullRadius it drags the floating player
// in, harder the closer you get (through FractalFlight.externalPull). You
// can still fly out if you are quick. Cross the horizon and you are thrown
// out somewhere else (exit, in exitSpace).
// Local only.

using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class BlackHolePull : UdonSharpBehaviour
{
    public NexusSpaceManager manager;
    public FractalFlight flight;
    [Tooltip("The space this black hole is in.")]
    public int space = 10;
    public float pullRadius = 70f;
    [Tooltip("Pull speed (m/s) near the horizon.")]
    public float strength = 22f;
    public float horizon = 5f;
    public Transform exit;
    public int exitSpace = 0;
    [Tooltip("Optional low rumble that gets louder as you fall in.")]
    public AudioSource rumble;

    private bool _pulling;

    private void Update()
    {
        if (flight == null) return;
        VRCPlayerApi lp = Networking.LocalPlayer;
        if (!Utilities.IsValid(lp)) return;
        if (manager != null && manager.GetCurrentSpace() != space)
        {
            Release();
            return;
        }

        Vector3 head = lp.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position;
        Vector3 d = transform.position - head;
        float dist = d.magnitude;
        float scale = transform.lossyScale.x;
        float r = pullRadius * scale, h = horizon * scale;

        if (dist < h && exit != null)
        {
            Release();
            lp.TeleportTo(exit.position, exit.rotation);
            if (manager != null) manager.SetSpace(exitSpace);
            return;
        }
        if (dist < r)
        {
            float k = 1f - dist / r;
            float speed = Mathf.Min(strength * k * k * (1f + 4f * h / Mathf.Max(dist, h)), 45f);
            flight.externalPull = d / Mathf.Max(dist, 0.01f) * speed;
            _pulling = true;
            if (rumble != null)
            {
                if (!rumble.isPlaying) rumble.Play();
                rumble.volume = Mathf.Clamp01(k * 1.4f);
                rumble.pitch = 0.6f + k * 0.6f;
            }
        }
        else Release();
    }

    private void Release()
    {
        if (!_pulling) return;
        _pulling = false;
        flight.externalPull = Vector3.zero;
        if (rumble != null) rumble.Stop();
    }
}
