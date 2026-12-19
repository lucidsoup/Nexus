// MechSwitch.cs (UdonSharp)
// A switch: a lever, a pulled book, a glyph, a fridge handle, a mirror button.
// Interact (click / grab-use) toggles it. In plate mode it presses itself when
// the local player stands on it.
// - doors:          each MechDoor toggles (or opens, in plate mode).
// - toggleObjects:  each GameObject turns on/off (mirror, hidden passage).
// - lever:          optional part that tilts to show the state.
// The collider must be on this object for Interact to work.
//
// Local only. Nothing is synced.

using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class MechSwitch : UdonSharpBehaviour
{
    public MechDoor[] doors;
    public GameObject[] toggleObjects;
    public Transform lever;
    public Vector3 leverOnAngles = new Vector3(-50f, 0f, 0f);

    [Header("Pressure plate (optional)")]
    public bool plate;
    public float plateRadius = 1.2f;

    private bool _on;
    private Quaternion _leverOff;

    private void Start()
    {
        if (lever != null) _leverOff = lever.localRotation;
        if (plate) DisableInteractive = true;
    }

    public override void Interact()
    {
        Flip();
    }

    private void Update()
    {
        if (!plate || _on) return;
        VRCPlayerApi lp = Networking.LocalPlayer;
        if (!Utilities.IsValid(lp)) return;
        Vector3 d = lp.GetPosition() - transform.position;
        if (Mathf.Abs(d.y) < 1f && new Vector2(d.x, d.z).magnitude < plateRadius) Flip();
    }

    private void Flip()
    {
        _on = !_on;
        if (doors != null)
        {
            for (int i = 0; i < doors.Length; i++)
            {
                if (doors[i] == null) continue;
                if (plate) doors[i].Open(); else doors[i].Toggle();
            }
        }
        if (toggleObjects != null)
        {
            for (int i = 0; i < toggleObjects.Length; i++)
                if (toggleObjects[i] != null) toggleObjects[i].SetActive(!toggleObjects[i].activeSelf);
        }
        if (lever != null) lever.localRotation = _on ? _leverOff * Quaternion.Euler(leverOnAngles) : _leverOff;
    }
}
