// DJHands.cs (UdonSharp)
// Shared helper for the VR DJ booth. Once per frame it reads the local
// player's fingertip positions (index finger tips, or the hands if the
// avatar has no finger bones). Pads, faders and decks ask it where the
// hands are. Desktop players use Interact on each control instead.

using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class DJHands : UdonSharpBehaviour
{
    [HideInInspector] public Vector3 left;
    [HideInInspector] public Vector3 right;
    [HideInInspector] public bool inVR;
    [Tooltip("Only read hands near the booth (saves work).")]
    public float activeRadius = 6f;

    private void Update()
    {
        VRCPlayerApi lp = Networking.LocalPlayer;
        if (!Utilities.IsValid(lp)) { inVR = false; return; }
        inVR = lp.IsUserInVR();
        if (!inVR) return;
        if ((lp.GetPosition() - transform.position).sqrMagnitude > activeRadius * activeRadius)
        {
            left = right = new Vector3(0f, -9999f, 0f);
            return;
        }
        left = Tip(lp, HumanBodyBones.LeftIndexDistal, VRCPlayerApi.TrackingDataType.LeftHand);
        right = Tip(lp, HumanBodyBones.RightIndexDistal, VRCPlayerApi.TrackingDataType.RightHand);
    }

    private Vector3 Tip(VRCPlayerApi lp, HumanBodyBones bone, VRCPlayerApi.TrackingDataType hand)
    {
        Vector3 p = lp.GetBonePosition(bone);
        if (p == Vector3.zero) p = lp.GetTrackingData(hand).position;
        return p;
    }

    // Is either fingertip inside this transform's unit box (local -0.5..0.5,
    // grown by `margin` metres)? Returns 0 none, 1 left, 2 right.
    public int Touching(Transform box, float margin)
    {
        if (!inVR) return 0;
        if (Inside(box, left, margin)) return 1;
        if (Inside(box, right, margin)) return 2;
        return 0;
    }

    public Vector3 Hand(int which)
    {
        return which == 1 ? left : right;
    }

    private bool Inside(Transform box, Vector3 p, float margin)
    {
        Vector3 l = box.InverseTransformPoint(p);
        Vector3 s = box.lossyScale;
        float mx = 0.5f + margin / Mathf.Max(s.x, 0.001f);
        float my = 0.5f + margin / Mathf.Max(s.y, 0.001f);
        float mz = 0.5f + margin / Mathf.Max(s.z, 0.001f);
        return Mathf.Abs(l.x) <= mx && Mathf.Abs(l.y) <= my && Mathf.Abs(l.z) <= mz;
    }
}
