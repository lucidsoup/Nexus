// NexusThreshold.cs (UdonSharp)
// One doorway between two spaces. The +Z side of this transform is the
// "front" space. The -Z side is the "back" space. Keep the scale at 1.
// When the local player's head crosses the doorway plane inside the door
// rectangle, the manager switches the current space.

using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class NexusThreshold : UdonSharpBehaviour
{
    public NexusSpaceManager manager;
    public int frontSpace = 1;
    public int backSpace = 0;

    [Header("Door rectangle (metres, local space, bottom centre at origin)")]
    public float halfWidth = 1.1f;
    public float height = 3f;

    [Header("Visuals")]
    [Tooltip("Quad with the PortalMask shader. Its visible side faces +Z.")]
    public Renderer maskRenderer;
    [Tooltip("Mask seen from the front side: Cull Back, ref = back space.")]
    public Material maskSeenFromFront;
    [Tooltip("Mask seen from the back side: Cull Front, ref = front space.")]
    public Material maskSeenFromBack;
    [Tooltip("Door frame. Shown only when one side of this door is current.")]
    public GameObject frameRoot;

    private float _prevZ;
    private bool _hasPrev;

    public int OtherSide(int space)
    {
        if (space == frontSpace) return backSpace;
        if (space == backSpace) return frontSpace;
        return -1;
    }

    public void Refresh(int space)
    {
        bool active = space == frontSpace || space == backSpace;
        if (frameRoot != null) frameRoot.SetActive(active);
        if (maskRenderer != null)
        {
            maskRenderer.gameObject.SetActive(active);
            if (active) maskRenderer.sharedMaterial = (space == frontSpace) ? maskSeenFromFront : maskSeenFromBack;
        }
        _hasPrev = false;
    }

    private void Update()
    {
        if (manager == null) return;
        VRCPlayerApi lp = Networking.LocalPlayer;
        if (!Utilities.IsValid(lp)) return;
        int cur = manager.GetCurrentSpace();
        if (cur != frontSpace && cur != backSpace)
        {
            _hasPrev = false;
            return;
        }

        Vector3 head = lp.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position;
        Vector3 local = transform.InverseTransformPoint(head);
        float z = local.z;

        if (_hasPrev)
        {
            bool inDoor = Mathf.Abs(local.x) <= halfWidth && local.y >= -0.5f && local.y <= height + 0.5f;
            bool jumped = Mathf.Abs(z - _prevZ) > 2f; // teleport, not a step
            if (inDoor && !jumped)
            {
                if (_prevZ < 0f && z >= 0f && cur == backSpace)
                {
                    manager.SetSpace(frontSpace);
                }
                else if (_prevZ > 0f && z <= 0f && cur == frontSpace)
                {
                    manager.SetSpace(backSpace);
                }
            }
        }
        _prevZ = z;
        _hasPrev = true;
    }
}
