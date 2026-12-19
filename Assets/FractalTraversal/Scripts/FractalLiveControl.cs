// FractalLiveControl.cs (UdonSharp)
// Live performance control for the VRChat world.
// - 8 live parameters drive global shader floats (all FractalWorld shaders read them).
// - Inputs: MIDI (VRChat realtime MIDI on the performer's PC), grabbable
//   control totems (VR), and the Flash network event.
// - The performer's values are synced to everyone (manual sync, max 10 per second).
// - Only authorised players can change values (see controlMode).
// No player data is stored or sent anywhere. The allow list is only compared
// with the local player's display name.
//
// MIDI setup: add a VRC Midi Listener component, set its Behaviour to this
// UdonBehaviour, tick Note On, Note Off and Control Change. Start VRChat with
// --midi=<part of your device name> to pick the device.

using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon.Common.Interfaces;

[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class FractalLiveControl : UdonSharpBehaviour
{
    // Parameter order (index):
    // 0 Power  1 Morph  2 Glow  3 Hue  4 Zoom  5 Twist  6 Audio gain  7 Screen warp
    [HideInInspector] public string[] globalNames = new string[]
    {
        "_UdonFractalPower", "_UdonFractalMorph", "_UdonFractalGlow", "_UdonFractalHue",
        "_UdonFractalZoom", "_UdonFractalTwist", "_UdonFractalAudio", "_UdonFractalFeedback"
    };
    public float[] minValues = new float[] { -4f, 0f, 0f, 0f, -3f, -1f, -1f, 0f };
    public float[] maxValues = new float[] { 4f, 3f, 3f, 1f, 3f, 1f, 3f, 1f };
    [Tooltip("Start value of each parameter, 0..1 of its range.")]
    public float[] startNormalised = new float[] { 0.5f, 0f, 0f, 0f, 0.5f, 0.5f, 0.25f, 0f };

    [Header("Who can control")]
    [Tooltip("0 = anyone, 1 = instance master only, 2 = only names in the allow list")]
    public int controlMode = 2;
    public string[] allowedDisplayNames;

    [Header("MIDI")]
    [Tooltip("Control change number for each parameter (-1 = none).")]
    public int[] midiCC = new int[] { 1, 2, 3, 4, 5, 6, 7, 8 };
    [Tooltip("Notes from this number up select presets.")]
    public int presetBaseNote = 36;
    [Tooltip("Presets: 8 values per preset, each 0..1 of the range.")]
    public float[] presets = new float[]
    {
        0.5f, 0.0f, 0.1f, 0.00f, 0.5f, 0.5f, 0.25f, 0.0f,
        0.7f, 0.5f, 0.4f, 0.25f, 0.6f, 0.6f, 0.50f, 0.2f,
        0.3f, 0.8f, 0.6f, 0.50f, 0.4f, 0.3f, 0.75f, 0.5f,
        0.9f, 1.0f, 1.0f, 0.75f, 0.7f, 0.8f, 1.00f, 1.0f
    };
    [Tooltip("Any other note fires a glow flash for everyone.")]
    public float flashAmount = 2f;
    public float flashDecay = 4f;

    [Header("VR control totems (optional)")]
    [Tooltip("Pickup objects. Their height inside the range sets the parameter.")]
    public Transform[] totems;
    public int[] totemParameter;
    public Transform totemBase;
    public float totemRange = 1.5f;

    [Header("Smoothing")]
    public float smoothing = 8f;

    [UdonSynced] private float[] _target = new float[8];
    private float[] _applied = new float[8];
    private int[] _ids;
    private float _flash;
    private float _nextSend;
    private bool _dirty;

    private void Start()
    {
        _ids = new int[globalNames.Length];
        for (int i = 0; i < globalNames.Length; i++) _ids[i] = VRCShader.PropertyToID(globalNames[i]);
        for (int i = 0; i < 8; i++)
        {
            _target[i] = Mathf.Clamp01(startNormalised[i]);
            _applied[i] = _target[i];
        }
        ApplyGlobals();
    }

    public bool LocalCanControl()
    {
        VRCPlayerApi lp = Networking.LocalPlayer;
        if (!Utilities.IsValid(lp)) return false;
        if (controlMode == 0) return true;
        if (controlMode == 1) return lp.isMaster;
        if (allowedDisplayNames == null) return false;
        string me = lp.displayName;
        for (int i = 0; i < allowedDisplayNames.Length; i++)
        {
            if (allowedDisplayNames[i] == me) return true;
        }
        return false;
    }

    public void SetNormalised(int index, float value)
    {
        if (index < 0 || index >= 8) return;
        if (!LocalCanControl()) return;
        if (!Networking.IsOwner(gameObject)) Networking.SetOwner(Networking.LocalPlayer, gameObject);
        _target[index] = Mathf.Clamp01(value);
        _dirty = true;
    }

    // For the VR DJ booth (DJPad, DJFader).
    public float GetNormalised(int index)
    {
        if (index < 0 || index >= 8) return 0f;
        return _target[index];
    }

    public void Flash()
    {
        if (LocalCanControl()) SendCustomNetworkEvent(NetworkEventTarget.All, nameof(NetFlash));
    }

    public void ApplyPreset(int preset)
    {
        int count = presets.Length / 8;
        if (preset < 0 || preset >= count) return;
        for (int i = 0; i < 8; i++) SetNormalised(i, presets[preset * 8 + i]);
    }

    public override void MidiControlChange(int channel, int number, int value)
    {
        for (int i = 0; i < midiCC.Length && i < 8; i++)
        {
            if (midiCC[i] == number) SetNormalised(i, value / 127f);
        }
    }

    public override void MidiNoteOn(int channel, int number, int velocity)
    {
        if (velocity == 0) return; // some devices send note off as velocity 0
        int count = presets.Length / 8;
        int p = number - presetBaseNote;
        if (p >= 0 && p < count)
        {
            ApplyPreset(p);
            return;
        }
        if (LocalCanControl()) SendCustomNetworkEvent(NetworkEventTarget.All, nameof(NetFlash));
    }

    public void NetFlash()
    {
        _flash = flashAmount;
    }

    public override void OnDeserialization()
    {
        // Values arrive from the performer. Smoothing in Update does the rest.
    }

    private void Update()
    {
        // Totems: only the player who holds one (and owns it) reads it.
        if (totems != null && totemBase != null && LocalCanControl())
        {
            for (int i = 0; i < totems.Length; i++)
            {
                if (totems[i] == null || totemParameter == null || i >= totemParameter.Length) continue;
                if (!Networking.IsOwner(totems[i].gameObject)) continue;
                VRC.SDK3.Components.VRCPickup pickup = (VRC.SDK3.Components.VRCPickup)totems[i].GetComponent(typeof(VRC.SDK3.Components.VRCPickup));
                if (pickup == null || !pickup.IsHeld) continue;
                float h = totemBase.InverseTransformPoint(totems[i].position).y / Mathf.Max(0.01f, totemRange);
                SetNormalised(totemParameter[i], h);
            }
        }

        if (_dirty && Networking.IsOwner(gameObject) && Time.time >= _nextSend)
        {
            _dirty = false;
            _nextSend = Time.time + 0.1f;
            RequestSerialization();
        }

        float k = 1f - Mathf.Exp(-smoothing * Time.deltaTime);
        for (int i = 0; i < 8; i++) _applied[i] = Mathf.Lerp(_applied[i], _target[i], k);
        _flash = Mathf.Max(0f, _flash - flashDecay * Time.deltaTime * Mathf.Max(1f, _flash));
        ApplyGlobals();
    }

    private void ApplyGlobals()
    {
        if (_ids == null) return;
        for (int i = 0; i < 8 && i < _ids.Length; i++)
        {
            float v = Mathf.Lerp(minValues[i], maxValues[i], _applied[i]);
            if (i == 2) v += _flash;
            VRCShader.SetGlobalFloat(_ids[i], v);
        }
    }
}
