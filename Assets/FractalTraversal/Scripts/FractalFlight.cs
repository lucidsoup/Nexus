// FractalFlight.cs (UdonSharp)
// Free flight for the zero-gravity fractal spaces. NexusSpaceManager turns it
// on and off. Local only.
// Desktop: WASD = fly where you look, Space = up, C or Left Ctrl = down,
//          hold left mouse = boost.
// VR:      left stick = fly where you look, right stick up/down = up/down,
//          jump = up, hold trigger (Use) = boost.
// With no input, the player keeps a slow drift in the last direction.

using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon.Common;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class FractalFlight : UdonSharpBehaviour
{
    public float flySpeed = 5f;
    public float boostMultiplier = 4f;
    [Tooltip("How fast the speed follows the input. Higher = snappier.")]
    public float responsiveness = 3f;
    [Tooltip("Drift speed (m/s) with no input. 0 = stop.")]
    public float idleDrift = 0.3f;

    [Tooltip("Extra velocity added on top of flight (set each frame by BlackHolePull).")]
    [HideInInspector] public Vector3 externalPull;

    private bool _enabled;
    private float _h, _v, _lookV;
    private bool _up, _boost;
    private Vector3 _vel;
    private Vector3 _lastDir = Vector3.forward;

    public void SetFlightEnabled(bool on)
    {
        _enabled = on;
        if (!on) _vel = Vector3.zero;
    }

    public override void InputMoveHorizontal(float value, UdonInputEventArgs args) { _h = value; }
    public override void InputMoveVertical(float value, UdonInputEventArgs args) { _v = value; }
    public override void InputLookVertical(float value, UdonInputEventArgs args) { _lookV = value; }
    public override void InputJump(bool value, UdonInputEventArgs args) { _up = value; }
    public override void InputUse(bool value, UdonInputEventArgs args) { _boost = value; }

    private void Update()
    {
        if (!_enabled) return;
        VRCPlayerApi lp = Networking.LocalPlayer;
        if (!Utilities.IsValid(lp)) return;

        Quaternion head = lp.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).rotation;
        float vertical = _up ? 1f : 0f;
        if (Input.GetKey(KeyCode.C) || Input.GetKey(KeyCode.LeftControl)) vertical -= 1f;
        if (lp.IsUserInVR() && Mathf.Abs(_lookV) > 0.3f) vertical += _lookV;

        Vector3 dir = head * new Vector3(_h, 0f, _v) + Vector3.up * vertical;
        if (dir.sqrMagnitude > 1f) dir.Normalize();

        Vector3 target;
        if (dir.sqrMagnitude < 0.01f)
        {
            target = _lastDir * idleDrift;
        }
        else
        {
            _lastDir = dir.normalized;
            target = dir * flySpeed * (_boost ? boostMultiplier : 1f);
        }
        _vel = Vector3.Lerp(_vel, target, 1f - Mathf.Exp(-responsiveness * Time.deltaTime));
        lp.SetVelocity(_vel + externalPull);
    }
}
