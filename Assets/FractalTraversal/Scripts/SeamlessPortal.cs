// SeamlessPortal.cs (UdonSharp)
// Invisible teleport plane. When the local player's head crosses this plane
// in the +Z direction inside the rectangle, the player moves to the same
// relative place at the destination transform. Head position, facing and
// velocity are kept, so the jump is not visible when the geometry around the
// two transforms matches (for example a looping corridor).
// Keep both transforms upright (rotation around Y only) and at scale 1.

using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class SeamlessPortal : UdonSharpBehaviour
{
    public Transform destination;
    public float halfWidth = 1.5f;
    public float height = 3.5f;

    [Header("Optional: change space after the jump (-1 = no change)")]
    public NexusSpaceManager manager;
    public int destinationSpace = -1;
    [Tooltip("Works only while this space is current (-1 = always). Needs the manager.")]
    public int requiredSpace = -1;

    [Header("Optional: a loop that lets you through after a few laps")]
    [Tooltip("0 = jump every time. Otherwise jump at most this many times, then let the player walk on. Resets when the player leaves requiredSpace.")]
    public int maxUses = 0;
    [Tooltip("Shown one at a time: index 0 at the start, the next one after each jump (the hallway ages a little more every lap).")]
    public GameObject[] cycleObjects;

    private int _uses;

    private float _prevZ;
    private bool _hasPrev;
    private float _cooldownUntil;

    private void Update()
    {
        if (destination == null) return;
        VRCPlayerApi lp = Networking.LocalPlayer;
        if (!Utilities.IsValid(lp)) return;
        if (requiredSpace >= 0 && manager != null && manager.GetCurrentSpace() != requiredSpace)
        {
            _hasPrev = false;
            if (_uses != 0) { _uses = 0; ShowCycle(0); }
            return;
        }
        if (maxUses > 0 && _uses >= maxUses) return;

        Vector3 head = lp.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position;
        Vector3 local = transform.InverseTransformPoint(head);
        float z = local.z;

        if (_hasPrev && Time.time >= _cooldownUntil)
        {
            bool inRect = Mathf.Abs(local.x) <= halfWidth && local.y >= -0.5f && local.y <= height + 0.5f;
            bool jumped = Mathf.Abs(z - _prevZ) > 2f;
            if (inRect && !jumped && _prevZ < 0f && z >= 0f)
            {
                Jump(lp);
                _hasPrev = false;
                return;
            }
        }
        _prevZ = z;
        _hasPrev = true;
    }

    private void Jump(VRCPlayerApi lp)
    {
        Quaternion delta = destination.rotation * Quaternion.Inverse(transform.rotation);
        Vector3 velocity = lp.GetVelocity();

        // Move the play space origin. This keeps the head exactly in place
        // relative to the portal, in VR and on desktop.
        VRCPlayerApi.TrackingData origin = lp.GetTrackingData(VRCPlayerApi.TrackingDataType.Origin);
        Vector3 originPos = origin.position;
        Quaternion originRot = origin.rotation;
        if (originPos == Vector3.zero && originRot == Quaternion.identity)
        {
            originPos = lp.GetPosition();
            originRot = lp.GetRotation();
        }

        Vector3 newPos = destination.TransformPoint(transform.InverseTransformPoint(originPos));
        Quaternion newRot = delta * originRot;
        lp.TeleportTo(newPos, newRot, VRC_SceneDescriptor.SpawnOrientation.AlignRoomWithSpawnPoint, false);
        lp.SetVelocity(delta * velocity);

        _cooldownUntil = Time.time + 0.25f;
        _uses++;
        ShowCycle(_uses);
        if (manager != null && destinationSpace >= 0) manager.SetSpace(destinationSpace);
    }

    private void ShowCycle(int index)
    {
        if (cycleObjects == null || cycleObjects.Length == 0) return;
        int k = Mathf.Min(index, cycleObjects.Length - 1);
        for (int i = 0; i < cycleObjects.Length; i++)
            if (cycleObjects[i] != null) cycleObjects[i].SetActive(i == k);
    }
}
