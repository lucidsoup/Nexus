// DoorwayAnimator.cs (UdonSharp)
// Animates doorway frame kinetic accents (sliding corner brackets, gliding
// jamb energy runners, and optional floating crown keystone) with smooth
// ambient motion and proximity flare-open response when a player approaches.
// Local only (zero network overhead).

using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class DoorwayAnimator : UdonSharpBehaviour
{
    [Header("Kinetic frame parts")]
    public Transform[] cornerBrackets;
    public Vector3[] bracketDirs;
    public Transform runnerLeft;
    public Transform runnerRight;
    public Transform keystone;

    [Header("Motion tuning")]
    public float detectRadius = 6.5f;
    public float flareDistance = 0.16f;
    public float runnerTravel = 0.85f;
    public float runnerSpeed = 1.4f;
    public float phaseOffset = 0f;

    private Vector3[] _bracketRestPos;
    private Vector3[] _bracketRestScale;
    private Vector3 _runnerLRest;
    private Vector3 _runnerRRest;
    private Vector3 _runnerLScale;
    private Vector3 _runnerRScale;
    private Vector3 _keystoneRestPos;
    private Quaternion _keystoneRestRot;
    private float _proximity;
    private float _spinAngle;
    private float _runnerPhase;
    private bool _ready;

    private void Start()
    {
        if (cornerBrackets != null)
        {
            int n = cornerBrackets.Length;
            _bracketRestPos = new Vector3[n];
            _bracketRestScale = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                if (cornerBrackets[i] != null)
                {
                    _bracketRestPos[i] = cornerBrackets[i].localPosition;
                    _bracketRestScale[i] = cornerBrackets[i].localScale;
                }
            }
        }
        if (runnerLeft != null)
        {
            _runnerLRest = runnerLeft.localPosition;
            _runnerLScale = runnerLeft.localScale;
        }
        if (runnerRight != null)
        {
            _runnerRRest = runnerRight.localPosition;
            _runnerRScale = runnerRight.localScale;
        }
        if (keystone != null)
        {
            _keystoneRestPos = keystone.localPosition;
            _keystoneRestRot = keystone.localRotation;
        }
        _runnerPhase = phaseOffset;
        _spinAngle = phaseOffset * 57.3f;
        _ready = true;
    }

    private void Update()
    {
        if (!_ready) return;

        float dt = Time.deltaTime;
        float t = Time.time + phaseOffset;

        // Smooth proximity factor (0 = far, 1 = standing right at doorway)
        float wantProx = 0f;
        VRCPlayerApi lp = Networking.LocalPlayer;
        if (Utilities.IsValid(lp))
        {
            Vector3 head = lp.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position;
            Vector3 center = transform.position + Vector3.up * 1.4f;
            float dist = Vector3.Distance(head, center);
            if (dist < detectRadius)
            {
                float norm = 1f - Mathf.Clamp01(dist / Mathf.Max(detectRadius, 0.1f));
                wantProx = norm * norm * (3f - 2f * norm);
            }
        }
        _proximity = Mathf.Lerp(_proximity, wantProx, 1f - Mathf.Exp(-dt * 5.0f));

        // 1) Corner brackets: gentle breathing at idle, flare outward on approach
        if (cornerBrackets != null && _bracketRestPos != null)
        {
            int n = cornerBrackets.Length;
            int dirLen = bracketDirs != null ? bracketDirs.Length : 0;
            float idleBreath = 0.03f * Mathf.Sin(t * 1.9f);
            float push = idleBreath + _proximity * flareDistance;
            float scaleBoost = 1f + 0.04f * Mathf.Sin(t * 2.4f) + _proximity * 0.14f;

            for (int i = 0; i < n; i++)
            {
                Transform b = cornerBrackets[i];
                if (b == null) continue;
                Vector3 dir = i < dirLen ? bracketDirs[i] : Vector3.up;
                b.localPosition = _bracketRestPos[i] + dir * push;
                b.localScale = _bracketRestScale[i] * scaleBoost;
            }
        }

        // 2) Jamb energy runners gliding in opposite vertical phase
        _runnerPhase += dt * runnerSpeed * (1f + _proximity * 1.6f);
        float yWave = Mathf.Sin(_runnerPhase) * runnerTravel;
        float stretch = 1f + _proximity * 0.35f + 0.08f * Mathf.Abs(Mathf.Cos(_runnerPhase));
        if (runnerLeft != null)
        {
            runnerLeft.localPosition = _runnerLRest + new Vector3(0f, yWave, 0f);
            runnerLeft.localScale = new Vector3(_runnerLScale.x, _runnerLScale.y * stretch, _runnerLScale.z);
        }
        if (runnerRight != null)
        {
            runnerRight.localPosition = _runnerRRest + new Vector3(0f, -yWave, 0f);
            runnerRight.localScale = new Vector3(_runnerRScale.x, _runnerRScale.y * stretch, _runnerRScale.z);
        }

        // 3) Floating crown keystone bobbing & spinning above the lintel
        if (keystone != null)
        {
            _spinAngle += dt * (42f + _proximity * 110f);
            float bob = Mathf.Sin(t * 2.2f) * 0.09f + _proximity * 0.14f;
            float tilt = Mathf.Sin(t * 1.3f) * 14f;
            keystone.localPosition = _keystoneRestPos + new Vector3(0f, bob, 0f);
            keystone.localRotation = _keystoneRestRot * Quaternion.Euler(tilt, _spinAngle, 0f);
        }
    }
}
