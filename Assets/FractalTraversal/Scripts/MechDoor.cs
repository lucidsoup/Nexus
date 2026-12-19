// MechDoor.cs (UdonSharp)
// A door that slides and/or swings. Put it on the moving part (or on a hinge
// pivot that holds the door panel). Its closed pose is where it starts.
//   Sliding door, trapdoor:  set openOffset (local metres).
//   Bookcase, fridge door:   put it on a pivot at the hinge, set openAngles.
// MechSwitch calls Open, Close or Toggle.
//
// Local only. Nothing is synced: each player opens their own way through.

using UdonSharp;
using UnityEngine;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class MechDoor : UdonSharpBehaviour
{
    [Tooltip("Open pose, relative to the closed pose (local position).")]
    public Vector3 openOffset;
    [Tooltip("Open pose, relative to the closed pose (local rotation, degrees).")]
    public Vector3 openAngles;
    [Tooltip("Higher = faster.")]
    public float speed = 2f;
    public bool startOpen;

    private Vector3 _closedPos;
    private Quaternion _closedRot;
    private float _amount;
    private float _target;
    private bool _ready;

    private void Start()
    {
        _closedPos = transform.localPosition;
        _closedRot = transform.localRotation;
        _target = startOpen ? 1f : 0f;
        _amount = _target;
        _ready = true;
        Apply();
    }

    public void Open() { _target = 1f; }
    public void Close() { _target = 0f; }
    public void Toggle() { _target = _target > 0.5f ? 0f : 1f; }
    public bool IsOpen() { return _target > 0.5f; }

    private void Update()
    {
        if (!_ready || Mathf.Approximately(_amount, _target)) return;
        _amount = Mathf.MoveTowards(_amount, _target, speed * Time.deltaTime);
        Apply();
    }

    private void Apply()
    {
        // Smooth start and stop.
        float k = _amount * _amount * (3f - 2f * _amount);
        transform.localPosition = _closedPos + _closedRot * openOffset * k;
        transform.localRotation = _closedRot * Quaternion.Euler(openAngles * k);
    }
}
