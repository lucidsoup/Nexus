// DJPad.cs (UdonSharp)
// One drum pad on the VR DJ controller. Tap it with a fingertip in VR, or
// Interact on desktop. Only the performer (FractalLiveControl's allow list)
// can play it. What it does, for every player:
//   - plays `sample` on the booth speaker,
//   - preset >= 0: applies that visual preset,
//   - flash: flashes the visuals.
// The pad dips and lights up when hit.

using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon.Common.Interfaces;

[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class DJPad : UdonSharpBehaviour
{
    public DJHands hands;
    public FractalLiveControl live;
    public AudioSource speaker;
    public AudioClip sample;
    public int preset = -1;
    public bool flash;
    [Tooltip("Lit while the pad is down.")]
    public GameObject glow;

    private bool _touching;
    private float _lit;
    private Vector3 _restPos;

    private void Start()
    {
        _restPos = transform.localPosition;
        if (glow != null) glow.SetActive(false);
    }

    public override void Interact()
    {
        Hit();
    }

    private void Update()
    {
        if (hands != null && hands.inVR)
        {
            bool t = hands.Touching(transform, 0.02f) != 0;
            if (t && !_touching) Hit();
            _touching = t;
        }
        if (_lit > 0f)
        {
            _lit -= Time.deltaTime;
            if (_lit <= 0f)
            {
                transform.localPosition = _restPos;
                if (glow != null) glow.SetActive(false);
            }
        }
    }

    private void Hit()
    {
        if (live == null || !live.LocalCanControl()) return;
        if (preset >= 0) live.ApplyPreset(preset);
        if (flash) live.Flash();
        SendCustomNetworkEvent(NetworkEventTarget.All, nameof(NetHit));
    }

    public void NetHit()
    {
        if (speaker != null && sample != null) speaker.PlayOneShot(sample);
        _lit = 0.15f;
        transform.localPosition = _restPos - transform.localRotation * Vector3.up * 0.01f;
        if (glow != null) glow.SetActive(true);
    }
}
