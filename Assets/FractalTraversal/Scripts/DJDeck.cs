// DJDeck.cs (UdonSharp)
// One deck of the VR DJ booth: a looping track on its own speaker, a
// spinning platter, and a play button.
// - Play button: tap (VR) or Interact (desktop) to start or stop the deck.
// - Platter: touch it and move your finger around it to scratch / bend the
//   pitch. Let go and the pitch glides back to normal.
// - Volume = channel fader x crossfader (side A or B).
// Only the performer can play it. Play state and pitch sync to everyone.

using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class DJDeck : UdonSharpBehaviour
{
    public DJHands hands;
    public FractalLiveControl live;
    public AudioSource speaker;
    public Transform platter;
    public Transform playButton;
    public GameObject playLight;
    public DJFader channelFader;
    public DJFader crossfader;
    [Tooltip("0 = side A (crossfader at 0), 1 = side B.")]
    public int side;

    [UdonSynced] private bool _playing;
    [UdonSynced] private float _pitch = 1f;

    private bool _buttonTouch;
    private int _scratchHand;
    private float _lastAngle;
    private float _lastSent;
    private bool _pending;

    private void Start()
    {
        Apply();
    }

    public override void Interact()
    {
        TogglePlay();
    }

    private bool CanControl()
    {
        return live != null && live.LocalCanControl();
    }

    private void TogglePlay()
    {
        if (!CanControl()) return;
        TakeOwner();
        _playing = !_playing;
        RequestSerialization();
        Apply();
    }

    private void TakeOwner()
    {
        if (!Networking.IsOwner(gameObject)) Networking.SetOwner(Networking.LocalPlayer, gameObject);
    }

    private void Update()
    {
        bool owner = Networking.IsOwner(gameObject);

        if (hands != null && hands.inVR)
        {
            if (playButton != null)
            {
                bool t = hands.Touching(playButton, 0.02f) != 0;
                if (t && !_buttonTouch) TogglePlay();
                _buttonTouch = t;
            }
            if (platter != null && CanControl())
            {
                int h = hands.Touching(platter, 0.04f);
                if (h != 0)
                {
                    Vector3 l = platter.InverseTransformPoint(hands.Hand(h));
                    float a = Mathf.Atan2(l.x, l.z) * Mathf.Rad2Deg;
                    if (_scratchHand == h)
                    {
                        float d = Mathf.DeltaAngle(_lastAngle, a);
                        TakeOwner();
                        owner = true;
                        _pitch = Mathf.Clamp(1f + d * 0.08f, 0.2f, 2f);
                        _pending = true;
                    }
                    _scratchHand = h;
                    _lastAngle = a;
                }
                else _scratchHand = 0;
            }
        }

        // The owner lets the pitch glide back to 1 when not scratching.
        if (owner && _scratchHand == 0 && Mathf.Abs(_pitch - 1f) > 0.01f)
        {
            _pitch = Mathf.MoveTowards(_pitch, 1f, Time.deltaTime * 1.5f);
            _pending = true;
        }
        if (owner && _pending && Time.time - _lastSent > 0.1f)
        {
            _lastSent = Time.time;
            _pending = false;
            RequestSerialization();
        }

        if (speaker != null) speaker.pitch = _playing ? _pitch : 1f;
        if (platter != null && _playing)
            platter.Rotate(Vector3.up, 200f * _pitch * Time.deltaTime, Space.Self); // ~33 rpm
    }

    public override void OnDeserialization()
    {
        Apply();
    }

    public void RefreshVolume()
    {
        if (speaker == null) return;
        float ch = channelFader != null ? channelFader.value : 1f;
        float x = crossfader != null ? crossfader.value : 0.5f;
        // Equal-power crossfade.
        float cross = side == 0 ? Mathf.Cos(x * Mathf.PI * 0.5f) : Mathf.Sin(x * Mathf.PI * 0.5f);
        speaker.volume = ch * cross;
    }

    private void Apply()
    {
        RefreshVolume();
        if (playLight != null) playLight.SetActive(_playing);
        if (speaker == null) return;
        if (_playing && !speaker.isPlaying) speaker.Play();
        if (!_playing && speaker.isPlaying) speaker.Stop();
    }
}
