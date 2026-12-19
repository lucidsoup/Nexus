// LabBurner.cs (UdonSharp)
// Bunsen burner for flame tests. Dip the wire loop (LabLoop) in a salt dish,
// then hold it in the flame: the flame takes the metal's colour for a few
// seconds and the board explains why. Synced, so everyone sees it.
//
// Salts: 0 lithium, 1 sodium, 2 potassium, 3 copper, 4 strontium,
//        5 calcium, 6 barium.

using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class LabBurner : UdonSharpBehaviour
{
    public Transform flamePoint;
    public Renderer flame;
    public LabBoard board;
    public float showTime = 4f;

    [UdonSynced] private int _salt = -1;
    [UdonSynced] private int _serial;

    private int _seen;
    private float _until;
    private Color _cur;
    private Color _plain = new Color(0.25f, 0.45f, 1f, 0.8f);

    private void Start()
    {
        _cur = _plain;
        _seen = _serial;
    }

    public void Show(int salt)
    {
        if (!Networking.IsOwner(gameObject)) Networking.SetOwner(Networking.LocalPlayer, gameObject);
        _salt = salt;
        _serial++;
        RequestSerialization();
        Begin();
    }

    public override void OnDeserialization()
    {
        if (_serial != _seen) Begin();
    }

    private void Begin()
    {
        _seen = _serial;
        _until = Time.time + showTime;
        if (board == null || _salt < 0 || _salt > 6) return;
        string[] metal = { "Lithium", "Sodium", "Potassium", "Copper", "Strontium", "Calcium", "Barium" };
        string[] colour = { "crimson red", "bright yellow-orange", "lilac (pale violet)", "blue-green", "deep red", "orange-red", "pale apple green" };
        string[] nm = { "671 nm", "589 nm (the sodium D lines, like old street lights)", "766 nm + 404 nm", "about 510-530 nm", "about 640-690 nm", "about 620 nm", "about 524 nm" };
        board.Show("Flame test: " + metal[_salt] + " - " + colour[_salt],
            "The heat lifts the metal's electrons to higher energy levels. When they fall back, they give out light of exact colours (" + nm[_salt] + "). Every element has its own fingerprint of colours: that is how we know what stars are made of.");
    }

    private void Update()
    {
        Color target = _plain;
        if (Time.time < _until && _salt >= 0) target = SaltColour(_salt);
        _cur = Color.Lerp(_cur, target, 1f - Mathf.Exp(-Time.deltaTime * 6f));
        if (flame != null) flame.material.SetColor("_Color", _cur);
    }

    private Color SaltColour(int s)
    {
        if (s == 0) return new Color(0.9f, 0.05f, 0.2f, 1f);
        if (s == 1) return new Color(1f, 0.72f, 0.1f, 1f);
        if (s == 2) return new Color(0.75f, 0.55f, 1f, 1f);
        if (s == 3) return new Color(0.1f, 0.9f, 0.6f, 1f);
        if (s == 4) return new Color(1f, 0.08f, 0.08f, 1f);
        if (s == 5) return new Color(1f, 0.4f, 0.1f, 1f);
        return new Color(0.6f, 1f, 0.35f, 1f);
    }
}
