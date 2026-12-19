// LabFlask.cs (UdonSharp)
// A flask for the chemistry lab. Bottles (LabBottle) pour reagents into it;
// it works out what real chemistry would happen and shows it: colour, pH
// indicators, fizzing gas, precipitates, foam, the iodine clock. The lab
// board (LabBoard) explains the reaction with its equation.
// Tip the flask upside down to empty it (into the sink, ideally).
// Contents are synced, so everyone sees the same experiment.
//
// Reagents (bit index):
//  0 water            1 vinegar (acetic acid)   2 baking soda (NaHCO3)
//  3 universal ind.   4 phenolphthalein          5 NaOH (0.1 M)
//  6 HCl (0.1 M)      7 H2O2 30% + dish soap     8 potassium iodide (KI)
//  9 copper sulfate   10 silver nitrate          11 table salt (NaCl)
//  12 iron filings    13 starch                  14 sodium thiosulfate
//  15 H2O2 3%
// All of it is simulated: nothing here is a recipe for anything dangerous.

using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class LabFlask : UdonSharpBehaviour
{
    public Transform mouth;
    [Tooltip("Liquid body: a child scaled in Y by the volume (pivot at the bottom).")]
    public Transform liquid;
    public Renderer liquidRenderer;
    public ParticleSystem bubbles;
    [Tooltip("Foam that swells out of the flask (elephant toothpaste).")]
    public Transform foam;
    [Tooltip("Solid that forms at the bottom (precipitate or copper).")]
    public Renderer solid;
    public LabBoard board;
    public AudioSource sfx;
    public AudioClip pourClip;
    public AudioClip fizzClip;
    public AudioClip foamClip;

    [UdonSynced] private int _contents;
    [UdonSynced] private float _volume;
    [UdonSynced] private int _serial;

    private int _seen = -1;
    private Color _colour = new Color(0.75f, 0.85f, 0.95f, 0.3f);
    private Color _target;
    private float _cloud;
    private float _cloudTarget;
    private float _foam;
    private bool _foaming;
    private float _clockAt = -1f;
    private float _ironAt = -1f;
    private Vector3 _liquidScale;
    private float _emptyCool;

    private void Start()
    {
        if (liquid != null) _liquidScale = liquid.localScale;
        if (foam != null) foam.gameObject.SetActive(false);
        if (solid != null) solid.gameObject.SetActive(false);
        _target = _colour;
        Evaluate(false);
    }

    // ---- Called by bottles ----

    public void AddReagent(int index)
    {
        if (!Networking.IsOwner(gameObject)) Networking.SetOwner(Networking.LocalPlayer, gameObject);
        _contents |= 1 << index;
        _volume = Mathf.Min(1f, _volume + 0.2f);
        _serial++;
        RequestSerialization();
        if (sfx != null && pourClip != null) sfx.PlayOneShot(pourClip);
        Evaluate(true);
    }

    public void Empty()
    {
        if (!Networking.IsOwner(gameObject)) Networking.SetOwner(Networking.LocalPlayer, gameObject);
        _contents = 0;
        _volume = 0f;
        _serial++;
        RequestSerialization();
        Evaluate(false);
    }

    public override void OnDeserialization()
    {
        if (_serial != _seen) Evaluate(true);
    }

    private void Update()
    {
        // Upside down: pour it out (the holder decides).
        if (_volume > 0f && transform.up.y < -0.3f && Networking.IsOwner(gameObject) && Time.time > _emptyCool)
        {
            _emptyCool = Time.time + 1f;
            Empty();
        }

        // Timed reactions.
        if (_clockAt > 0f && Time.time >= _clockAt)
        {
            _clockAt = -1f;
            _target = new Color(0.02f, 0.02f, 0.12f, 0.95f);
            if (board != null) board.Show("Iodine clock: NOW", "The thiosulfate has run out. Free iodine meets starch: blue-black, all at once.\nChange the amounts and the delay changes: that is reaction kinetics.");
        }
        if (_ironAt > 0f && Time.time >= _ironAt)
        {
            _ironAt = -1f;
            _target = new Color(0.45f, 0.62f, 0.4f, 0.6f);
            if (solid != null) { solid.gameObject.SetActive(true); solid.material.SetColor("_Color", new Color(0.7f, 0.3f, 0.15f, 1f)); }
        }

        _colour = Color.Lerp(_colour, _target, 1f - Mathf.Exp(-Time.deltaTime * 2.5f));
        _cloud = Mathf.MoveTowards(_cloud, _cloudTarget, Time.deltaTime * 0.5f);
        if (liquidRenderer != null)
        {
            liquidRenderer.material.SetColor("_Color", _colour);
            liquidRenderer.material.SetFloat("_Cloud", _cloud);
        }
        if (liquid != null)
        {
            liquid.gameObject.SetActive(_volume > 0.01f);
            liquid.localScale = new Vector3(_liquidScale.x, _liquidScale.y * Mathf.Max(0.01f, _volume), _liquidScale.z);
        }
        if (foam != null)
        {
            if (_foaming) _foam = Mathf.Min(1f, _foam + Time.deltaTime * 0.35f);
            else _foam = Mathf.Max(0f, _foam - Time.deltaTime * 0.08f);
            foam.gameObject.SetActive(_foam > 0.01f);
            foam.localScale = new Vector3(1f + _foam * 1.5f, 0.2f + _foam * 6f, 1f + _foam * 1.5f);
            if (_foam >= 1f) _foaming = false;
        }
    }

    // ---- Chemistry ----

    private bool Has(int i) { return (_contents & (1 << i)) != 0; }

    private void Evaluate(bool announce)
    {
        _seen = _serial;
        _clockAt = -1f;
        _ironAt = -1f;
        _cloudTarget = 0f;
        _foaming = false;
        if (solid != null) solid.gameObject.SetActive(false);
        if (bubbles != null) bubbles.Stop();

        if (_contents == 0)
        {
            _target = new Color(0.75f, 0.85f, 0.95f, 0.3f);
            if (announce && board != null) board.Show("Empty flask", "Pick up a bottle and tip it over the flask (desktop: hold it and click near the flask).");
            return;
        }

        // pH from what is in there (roughly equal amounts).
        int acid = (Has(6) ? 3 : 0) + (Has(1) ? 1 : 0);
        int bas = (Has(5) ? 3 : 0) + (Has(2) ? 1 : 0);
        float pH = Mathf.Clamp(7f + (bas - acid) * 2.5f, 1f, 13f);
        string pHs = "pH " + pH.ToString("0");

        Color c = new Color(0.75f, 0.85f, 0.95f, 0.3f);
        if (Has(1)) c = new Color(0.95f, 0.9f, 0.7f, 0.35f);
        if (Has(13)) c = new Color(0.92f, 0.92f, 0.88f, 0.5f);
        if (Has(9)) c = new Color(0.1f, 0.4f, 0.95f, 0.7f);
        if (Has(3)) c = Universal(pH);
        if (Has(4) && pH >= 8.2f) c = new Color(0.95f, 0.1f, 0.6f, 0.8f);
        _target = c;

        string title = "Mixture";
        string body = Names() + "\n" + pHs;
        bool iodine = Has(8) && (Has(15) || Has(7));

        if (Has(7) && Has(8))
        {
            _foaming = true;
            _target = new Color(0.85f, 0.65f, 0.3f, 0.7f);
            title = "Elephant toothpaste";
            body = "2 H<sub>2</sub>O<sub>2</sub> -> 2 H<sub>2</sub>O + O<sub>2</sub> (gas)\nIodide ions (from KI) are a catalyst: they speed up the breakdown of hydrogen peroxide. The soap traps the oxygen as foam. The flask gets warm: the reaction is exothermic. (The yellow-brown tint is a little iodine.)";
            if (sfx != null && foamClip != null) sfx.PlayOneShot(foamClip);
        }
        else if (iodine && Has(13) && Has(14) && acid > 0)
        {
            _clockAt = Time.time + 4f + 2f * (Has(0) ? 1f : 0f);
            _target = new Color(0.9f, 0.9f, 0.85f, 0.4f);
            title = "Iodine clock (wait for it...)";
            body = "H<sub>2</sub>O<sub>2</sub> + 2 I<sup>-</sup> + 2 H<sup>+</sup> -> I<sub>2</sub> + 2 H<sub>2</sub>O\nThiosulfate turns the iodine straight back: I<sub>2</sub> + 2 S<sub>2</sub>O<sub>3</sub><sup>2-</sup> -> 2 I<sup>-</sup> + S<sub>4</sub>O<sub>6</sub><sup>2-</sup>\nWhen the thiosulfate runs out, iodine meets starch...";
        }
        else if (iodine && Has(13))
        {
            _target = new Color(0.02f, 0.02f, 0.12f, 0.95f);
            title = "Iodine + starch";
            body = "Hydrogen peroxide oxidises iodide to iodine (I<sub>2</sub>). Iodine slips inside the coiled starch molecule: a deep blue-black complex. It is the classic test for starch.";
        }
        else if (Has(2) && (Has(1) || Has(6)))
        {
            if (bubbles != null) bubbles.Play();
            if (sfx != null && fizzClip != null) sfx.PlayOneShot(fizzClip);
            title = "Acid + carbonate: fizz";
            body = Has(6)
                ? "NaHCO<sub>3</sub> + HCl -> NaCl + H<sub>2</sub>O + CO<sub>2</sub> (gas)"
                : "NaHCO<sub>3</sub> + CH<sub>3</sub>COOH -> CH<sub>3</sub>COONa + H<sub>2</sub>O + CO<sub>2</sub> (gas)";
            body += "\nThe bubbles are carbon dioxide. " + pHs;
        }
        else if (Has(9) && Has(12))
        {
            _ironAt = Time.time + 3f;
            title = "Displacement: iron + copper sulfate";
            body = "Fe + CuSO<sub>4</sub> -> FeSO<sub>4</sub> + Cu\nIron is more reactive than copper, so it takes copper's place. Red-brown copper coats the iron; the blue fades to pale green iron(II) sulfate.";
        }
        else if (Has(10) && (Has(11) || Has(6)))
        {
            _cloudTarget = 1f;
            _target = new Color(0.95f, 0.95f, 0.95f, 0.85f);
            title = "Precipitate: silver chloride";
            body = (Has(11) ? "AgNO<sub>3</sub> + NaCl -> AgCl (s) + NaNO<sub>3</sub>" : "AgNO<sub>3</sub> + HCl -> AgCl (s) + HNO<sub>3</sub>")
                 + "\nSilver chloride does not dissolve: a white cloud forms. In light it slowly turns grey-violet (the chemistry behind old photographic film).";
        }
        else if (Has(9) && Has(5))
        {
            _cloudTarget = 1f;
            _target = new Color(0.45f, 0.7f, 1f, 0.85f);
            title = "Precipitate: copper(II) hydroxide";
            body = "CuSO<sub>4</sub> + 2 NaOH -> Cu(OH)<sub>2</sub> (s) + Na<sub>2</sub>SO<sub>4</sub>\nA pale blue jelly-like solid.";
        }
        else if (Has(5) && Has(6))
        {
            title = "Neutralisation";
            body = "HCl + NaOH -> NaCl + H<sub>2</sub>O\nAcid + base -> salt + water. Equal amounts: about pH 7." + (Has(3) || Has(4) ? "\nWatch the indicator." : "");
        }
        else if (Has(3))
        {
            title = "Universal indicator: " + pHs;
            body = "Red (strong acid) - orange - yellow - green (neutral, pH 7) - blue - purple (strong base).\n" + Names();
        }
        else if (Has(4))
        {
            title = "Phenolphthalein: " + pHs;
            body = "Colourless in acid and neutral water, pink above about pH 8.2.\n" + Names();
        }

        if (announce && board != null) board.Show(title, body);
    }

    private Color Universal(float pH)
    {
        if (pH < 3.5f) return new Color(0.9f, 0.1f, 0.1f, 0.8f);
        if (pH < 5.5f) return new Color(1f, 0.5f, 0.1f, 0.8f);
        if (pH < 6.5f) return new Color(1f, 0.9f, 0.15f, 0.8f);
        if (pH < 7.5f) return new Color(0.2f, 0.8f, 0.25f, 0.8f);
        if (pH < 9.5f) return new Color(0.15f, 0.4f, 0.95f, 0.8f);
        return new Color(0.5f, 0.15f, 0.8f, 0.8f);
    }

    private string Names()
    {
        string[] n = { "water", "vinegar", "baking soda", "universal indicator", "phenolphthalein", "NaOH", "HCl",
                       "H2O2 30% + soap", "KI", "copper sulfate", "silver nitrate", "salt", "iron", "starch", "thiosulfate", "H2O2 3%" };
        string s = "Contains: ";
        bool first = true;
        for (int i = 0; i < 16; i++)
        {
            if (!Has(i)) continue;
            s += (first ? "" : ", ") + n[i];
            first = false;
        }
        return s;
    }
}
