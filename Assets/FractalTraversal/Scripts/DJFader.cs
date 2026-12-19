// DJFader.cs (UdonSharp)
// A fader or crossfader on the VR DJ mixer. In VR, put a fingertip on the
// track and slide: the knob follows your finger. On desktop, Interact steps
// it 0 -> 0.25 -> 0.5 -> 0.75 -> 1 -> 0.
// Only the performer can move it. Modes:
//   liveParam >= 0:   drives that FractalLiveControl parameter (synced there).
//   otherwise:        a mixer fader. Its value is synced here, and it sets
//                     the volume of the decks (channel fader or crossfader).
// The track is this transform: its local Z runs from -0.5 (value 0) to +0.5.

using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class DJFader : UdonSharpBehaviour
{
    public DJHands hands;
    public FractalLiveControl live;
    public int liveParam = -1;
    [Tooltip("The knob. It is moved along the track (child of this transform).")]
    public Transform knob;
    [Tooltip("Mixer mode: the decks that read this fader.")]
    public DJDeck[] decks;

    [UdonSynced] public float value = 0.75f;
    private float _lastSent;
    private bool _pending;

    private void Start()
    {
        if (liveParam >= 0 && live != null) value = live.GetNormalised(liveParam);
        UpdateKnob();
    }

    public override void Interact()
    {
        if (!CanControl()) return;
        float v = Mathf.Round(value * 4f) / 4f + 0.25f;
        if (v > 1.001f) v = 0f;
        SetValue(v);
    }

    private void Update()
    {
        if (liveParam >= 0 && live != null) value = live.GetNormalised(liveParam);
        if (hands != null && hands.inVR)
        {
            int h = hands.Touching(transform, 0.03f);
            if (h != 0 && CanControl())
            {
                float z = transform.InverseTransformPoint(hands.Hand(h)).z;
                float v = Mathf.Clamp01(z + 0.5f);
                if (Mathf.Abs(v - value) > 0.005f) SetValue(v);
            }
        }
        UpdateKnob();
    }

    private bool CanControl()
    {
        return live != null && live.LocalCanControl();
    }

    private void SetValue(float v)
    {
        value = Mathf.Clamp01(v);
        if (liveParam >= 0)
        {
            live.SetNormalised(liveParam, value);
            return;
        }
        if (!Networking.IsOwner(gameObject)) Networking.SetOwner(Networking.LocalPlayer, gameObject);
        _pending = true;
        ApplyToDecks();
    }

    // At most 10 network updates per second; the last move is always sent.
    private void LateUpdate()
    {
        if (!_pending || Time.time - _lastSent < 0.1f) return;
        if (!Networking.IsOwner(gameObject)) { _pending = false; return; }
        _lastSent = Time.time;
        _pending = false;
        RequestSerialization();
    }

    public override void OnDeserialization()
    {
        ApplyToDecks();
    }

    private void ApplyToDecks()
    {
        if (decks == null) return;
        for (int i = 0; i < decks.Length; i++)
            if (decks[i] != null) decks[i].RefreshVolume();
    }

    private void UpdateKnob()
    {
        if (knob != null) knob.localPosition = new Vector3(0f, knob.localPosition.y, value - 0.5f);
    }
}
