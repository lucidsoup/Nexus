// MouthArchAnimator.cs (UdonSharp)
// Brings the six Main Room whimsical character-mouth doorways to life:
//  - Pupils track the local player's head smoothly (with googly wobble & spinning stars)
//  - Periodic natural blinking & sleepy eyelid wake-up on approach
//  - Idle breathing, brow bounces, tongue ripple, and ear/antenna/horn wiggle
//  - Welcoming "Aaah!" reaction as you walk up: upper lip, teeth, and brows lift
//    upward & outward so the doorway opens wider without obstructing passage.
// Local only (zero network overhead).

using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class MouthArchAnimator : UdonSharpBehaviour
{
    public int style;
    public float phaseOffset;
    public float detectRadius = 8.0f;

    [Header("Mouth & Face Parts")]
    public Transform[] upperLips;
    public Transform[] upperTeeth;
    public Transform tongue;
    public Transform tongueTip;
    public Transform[] eyes;
    public Transform[] pupils;
    public float[] pupilMaxOffset;
    public Transform[] lids;
    public Transform[] stars;
    public Transform[] brows;
    public Transform nose;
    public Transform[] cheeks;
    public Transform[] extras;

    private Vector3[] _lipPos;
    private Quaternion[] _lipRot;
    private Vector3[] _teethPos;
    private Vector3 _tonguePos;
    private Vector3 _tongueScale;
    private Vector3 _tongueTipPos;
    private Vector3 _tongueTipScale;
    private Vector3[] _eyeScale;
    private Vector3[] _pupilPos;
    private Vector3[] _pupilScale;
    private Vector3[] _lidPos;
    private Vector3[] _starPos;
    private Vector3[] _starScale;
    private Quaternion[] _starRot;
    private Vector3[] _browPos;
    private Quaternion[] _browRot;
    private Vector3 _nosePos;
    private Vector3 _noseScale;
    private Vector3[] _cheekPos;
    private Vector3[] _cheekScale;
    private Vector3[] _extraPos;
    private Quaternion[] _extraRot;

    private float _proximity;
    private float _nextBlinkTime;
    private float _blinkTimer;
    private float _starSpin;
    private bool _ready;

    private void Start()
    {
        if (upperLips != null)
        {
            _lipPos = new Vector3[upperLips.Length];
            _lipRot = new Quaternion[upperLips.Length];
            for (int i = 0; i < upperLips.Length; i++)
            {
                if (upperLips[i] != null)
                {
                    _lipPos[i] = upperLips[i].localPosition;
                    _lipRot[i] = upperLips[i].localRotation;
                }
            }
        }
        if (upperTeeth != null)
        {
            _teethPos = new Vector3[upperTeeth.Length];
            for (int i = 0; i < upperTeeth.Length; i++)
                if (upperTeeth[i] != null) _teethPos[i] = upperTeeth[i].localPosition;
        }
        if (tongue != null)
        {
            _tonguePos = tongue.localPosition;
            _tongueScale = tongue.localScale;
        }
        if (tongueTip != null)
        {
            _tongueTipPos = tongueTip.localPosition;
            _tongueTipScale = tongueTip.localScale;
        }
        if (eyes != null)
        {
            _eyeScale = new Vector3[eyes.Length];
            for (int i = 0; i < eyes.Length; i++)
                if (eyes[i] != null) _eyeScale[i] = eyes[i].localScale;
        }
        if (pupils != null)
        {
            _pupilPos = new Vector3[pupils.Length];
            _pupilScale = new Vector3[pupils.Length];
            for (int i = 0; i < pupils.Length; i++)
            {
                if (pupils[i] != null)
                {
                    _pupilPos[i] = pupils[i].localPosition;
                    _pupilScale[i] = pupils[i].localScale;
                }
            }
        }
        if (lids != null)
        {
            _lidPos = new Vector3[lids.Length];
            for (int i = 0; i < lids.Length; i++)
                if (lids[i] != null) _lidPos[i] = lids[i].localPosition;
        }
        if (stars != null)
        {
            _starPos = new Vector3[stars.Length];
            _starScale = new Vector3[stars.Length];
            _starRot = new Quaternion[stars.Length];
            for (int i = 0; i < stars.Length; i++)
            {
                if (stars[i] != null)
                {
                    _starPos[i] = stars[i].localPosition;
                    _starScale[i] = stars[i].localScale;
                    _starRot[i] = stars[i].localRotation;
                }
            }
        }
        if (brows != null)
        {
            _browPos = new Vector3[brows.Length];
            _browRot = new Quaternion[brows.Length];
            for (int i = 0; i < brows.Length; i++)
            {
                if (brows[i] != null)
                {
                    _browPos[i] = brows[i].localPosition;
                    _browRot[i] = brows[i].localRotation;
                }
            }
        }
        if (nose != null)
        {
            _nosePos = nose.localPosition;
            _noseScale = nose.localScale;
        }
        if (cheeks != null)
        {
            _cheekPos = new Vector3[cheeks.Length];
            _cheekScale = new Vector3[cheeks.Length];
            for (int i = 0; i < cheeks.Length; i++)
            {
                if (cheeks[i] != null)
                {
                    _cheekPos[i] = cheeks[i].localPosition;
                    _cheekScale[i] = cheeks[i].localScale;
                }
            }
        }
        if (extras != null)
        {
            _extraPos = new Vector3[extras.Length];
            _extraRot = new Quaternion[extras.Length];
            for (int i = 0; i < extras.Length; i++)
            {
                if (extras[i] != null)
                {
                    _extraPos[i] = extras[i].localPosition;
                    _extraRot[i] = extras[i].localRotation;
                }
            }
        }

        _nextBlinkTime = Time.time + 2.0f + (phaseOffset % 3.5f);
        _ready = true;
    }

    private void Update()
    {
        if (!_ready) return;

        float dt = Time.deltaTime;
        float t = Time.time + phaseOffset;

        // Player head in face local space (+Z is out into Main Room)
        Vector3 localHead = new Vector3(0f, 2.0f, 12f);
        bool hasPlayer = false;
        float wantProx = 0f;
        VRCPlayerApi lp = Networking.LocalPlayer;
        if (Utilities.IsValid(lp))
        {
            Vector3 worldHead = lp.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position;
            localHead = transform.InverseTransformPoint(worldHead);
            hasPlayer = true;

            // React strongest when player is in front of the face (+Z side)
            if (localHead.z > -0.5f)
            {
                float dist = Vector3.Distance(localHead, new Vector3(0f, 1.8f, 0.5f));
                if (dist < detectRadius)
                {
                    float norm = 1f - Mathf.Clamp01(dist / Mathf.Max(detectRadius, 0.1f));
                    wantProx = norm * norm * (3f - 2f * norm);
                }
            }
        }
        _proximity = Mathf.Lerp(_proximity, wantProx, 1f - Mathf.Exp(-dt * 4.5f));

        // 1) Natural blinking
        float blinkAmt = 0f;
        if (Time.time >= _nextBlinkTime)
        {
            _blinkTimer += dt;
            float dur = 0.22f;
            if (_blinkTimer >= dur)
            {
                _blinkTimer = 0f;
                _nextBlinkTime = Time.time + 3.4f + Mathf.Abs(Mathf.Sin(t * 1.73f)) * 3.0f;
            }
            else
            {
                blinkAmt = Mathf.Sin((_blinkTimer / dur) * Mathf.PI);
            }
        }

        float breath = Mathf.Sin(t * 1.6f);
        float openLift = 0.05f * breath + _proximity * 0.26f;

        // 2) Upper lip arch lifts & breathes open
        if (upperLips != null && _lipPos != null)
        {
            int n = upperLips.Length;
            float denom = Mathf.Max(1f, n - 1f);
            for (int i = 0; i < n; i++)
            {
                Transform seg = upperLips[i];
                if (seg == null) continue;
                float u = i / denom;
                float arch = Mathf.Sin(u * Mathf.PI); // strongest in center, anchored at corners
                float wave = Mathf.Sin(t * 2.6f + u * 5.0f) * 0.025f * arch;
                seg.localPosition = _lipPos[i] + new Vector3(0f, (openLift + wave) * (0.35f + 0.65f * arch), _proximity * 0.06f * arch);
            }
        }

        // 3) Upper teeth lift with the upper lip (keeping doorway wide open!)
        if (upperTeeth != null && _teethPos != null)
        {
            for (int i = 0; i < upperTeeth.Length; i++)
            {
                Transform tooth = upperTeeth[i];
                if (tooth == null) continue;
                float chatter = Mathf.Sin(t * 3.2f + i * 0.7f) * 0.015f;
                tooth.localPosition = _teethPos[i] + new Vector3(0f, openLift * 0.85f + chatter, 0f);
            }
        }

        // 4) Rolling tongue gently pulses & extends slightly like a welcome mat
        if (tongue != null)
        {
            float pulse = 0.03f * Mathf.Sin(t * 2.1f) + _proximity * 0.08f;
            tongue.localScale = new Vector3(_tongueScale.x * (1f + pulse * 0.35f), _tongueScale.y, _tongueScale.z * (1f + pulse));
            tongue.localPosition = _tonguePos + new Vector3(0f, 0f, _tongueScale.z * pulse * 0.5f);
            if (tongueTip != null)
            {
                tongueTip.localPosition = _tongueTipPos + new Vector3(0f, 0f, _tongueScale.z * pulse);
                tongueTip.localScale = new Vector3(_tongueTipScale.x * (1f + pulse * 0.35f), _tongueTipScale.y, _tongueTipScale.z);
            }
        }

        // 5) Eyes blink & pupils track the approaching player's head
        float eyeSquash = 1f - blinkAmt * 0.82f;
        if (eyes != null && _eyeScale != null)
        {
            for (int i = 0; i < eyes.Length; i++)
            {
                if (eyes[i] != null)
                    eyes[i].localScale = new Vector3(_eyeScale[i].x, _eyeScale[i].y * eyeSquash, _eyeScale[i].z);
            }
        }
        if (pupils != null && _pupilPos != null)
        {
            int maxLen = pupilMaxOffset != null ? pupilMaxOffset.Length : 0;
            for (int i = 0; i < pupils.Length; i++)
            {
                Transform p = pupils[i];
                if (p == null) continue;
                float maxOff = i < maxLen ? pupilMaxOffset[i] : 0.22f;

                Vector2 aim = Vector2.zero;
                if (hasPlayer && localHead.z > 0.2f)
                {
                    Vector3 toHead = localHead - _pupilPos[i];
                    float invZ = 1f / Mathf.Max(toHead.z, 2.2f);
                    aim = new Vector2(toHead.x * invZ, toHead.y * invZ) * (maxOff * 1.8f);
                }
                if (style == 0)
                {
                    // Googly eyes: playful asynchronous orbit + jiggle
                    float dir = (i % 2 == 0) ? 1f : -1.35f;
                    aim += new Vector2(Mathf.Cos(t * 2.1f * dir), Mathf.Sin(t * 2.7f * dir)) * (maxOff * 0.45f);
                }
                else
                {
                    aim += new Vector2(Mathf.Sin(t * 0.9f + i), Mathf.Cos(t * 0.7f + i)) * (maxOff * 0.12f);
                }

                if (aim.magnitude > maxOff) aim = aim.normalized * maxOff;
                Vector3 target = _pupilPos[i] + new Vector3(aim.x, aim.y, 0f);
                p.localPosition = Vector3.Lerp(p.localPosition, target, 1f - Mathf.Exp(-dt * 8.0f));
                p.localScale = new Vector3(_pupilScale[i].x, _pupilScale[i].y * eyeSquash, _pupilScale[i].z);
            }
        }

        // 6) Sleepy lids droop at idle, wake up when you approach, drop on blink
        if (lids != null && _lidPos != null)
        {
            float lidOffset = _proximity * 0.26f - blinkAmt * 0.42f + 0.03f * Mathf.Sin(t * 1.1f);
            for (int i = 0; i < lids.Length; i++)
                if (lids[i] != null) lids[i].localPosition = _lidPos[i] + new Vector3(0f, lidOffset, 0f);
        }

        // 7) Star pupils spin continuously (faster on approach)
        if (stars != null && _starRot != null)
        {
            _starSpin += dt * (45f + _proximity * 160f);
            for (int i = 0; i < stars.Length; i++)
            {
                if (stars[i] == null) continue;
                float dir = (i % 2 == 0) ? 1f : -1f;
                stars[i].localRotation = _starRot[i] * Quaternion.Euler(0f, 0f, _starSpin * dir);
                stars[i].localScale = new Vector3(_starScale[i].x, _starScale[i].y * eyeSquash, _starScale[i].z);
            }
        }

        // 8) Eyebrows bounce & raise in excitement on approach
        if (brows != null && _browPos != null)
        {
            float browLift = 0.05f * Mathf.Sin(t * 1.6f + 0.6f) + _proximity * 0.28f;
            float browTilt = _proximity * 7f;
            for (int i = 0; i < brows.Length; i++)
            {
                Transform b = brows[i];
                if (b == null) continue;
                float side = (brows.Length == 2) ? (i == 0 ? 1f : -1f) : 0f;
                b.localPosition = _browPos[i] + new Vector3(0f, browLift, 0f);
                b.localRotation = _browRot[i] * Quaternion.Euler(0f, 0f, side * browTilt);
            }
        }

        // 9) Nose sniff/bob & cheeks puff
        if (nose != null)
        {
            float nBob = 0.04f * Mathf.Sin(t * 2.2f) + _proximity * 0.12f;
            float nPuff = 1f + 0.04f * Mathf.Sin(t * 3.1f) + _proximity * 0.08f;
            nose.localPosition = _nosePos + new Vector3(0f, nBob, 0f);
            nose.localScale = _noseScale * nPuff;
        }
        if (cheeks != null && _cheekPos != null)
        {
            float cLift = 0.03f * breath + _proximity * 0.14f;
            float cPuff = 1f + 0.05f * Mathf.Sin(t * 2.0f) + _proximity * 0.14f;
            for (int i = 0; i < cheeks.Length; i++)
            {
                if (cheeks[i] == null) continue;
                cheeks[i].localPosition = _cheekPos[i] + new Vector3(0f, cLift, 0f);
                cheeks[i].localScale = _cheekScale[i] * cPuff;
            }
        }

        // 10) Extras: horns tilt, antennae sway, big ears wiggle
        if (extras != null && _extraRot != null)
        {
            for (int i = 0; i < extras.Length; i++)
            {
                Transform ex = extras[i];
                if (ex == null) continue;
                float dir = (i % 2 == 0) ? 1f : -1f;
                float sway = Mathf.Sin(t * (2.3f + _proximity * 1.5f) + i * 1.1f) * (6f + _proximity * 9f);
                ex.localRotation = _extraRot[i] * Quaternion.Euler(0f, 0f, sway * dir);

            }
        }
    }
}
