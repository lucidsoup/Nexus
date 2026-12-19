// LabBottle.cs (UdonSharp)
// A reagent bottle. Pick it up and tip it over a flask: it pours (one
// "measure" each time). Desktop: hold it and press Use near a flask.
// Needs a VRC Pickup (and VRC Object Sync) on the same object.

using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class LabBottle : UdonSharpBehaviour
{
    [Tooltip("Reagent index (see LabFlask).")]
    public int reagent;
    public LabFlask[] flasks;
    public Transform spout;
    [Tooltip("Shown while pouring.")]
    public GameObject stream;

    private bool _held;
    private float _cool;

    private void Start() { if (stream != null) stream.SetActive(false); }

    public override void OnPickup() { _held = true; }
    public override void OnDrop() { _held = false; if (stream != null) stream.SetActive(false); }

    public override void OnPickupUseDown()
    {
        LabFlask f = Nearest(1.2f, false);
        if (f != null) f.AddReagent(reagent);
    }

    private void Update()
    {
        if (!_held) return;
        bool tipped = transform.up.y < -0.15f;
        if (stream != null) stream.SetActive(tipped);
        if (!tipped || Time.time < _cool) return;
        LabFlask f = Nearest(0.14f, true);
        if (f != null)
        {
            _cool = Time.time + 0.9f;
            f.AddReagent(reagent);
        }
    }

    // below = only flasks whose mouth is under the spout.
    private LabFlask Nearest(float radius, bool below)
    {
        Vector3 s = spout != null ? spout.position : transform.position;
        LabFlask best = null;
        float bestD = radius;
        for (int i = 0; i < flasks.Length; i++)
        {
            LabFlask f = flasks[i];
            if (f == null || f.mouth == null) continue;
            Vector3 d = s - f.mouth.position;
            float dist;
            if (below)
            {
                if (d.y < -0.05f || d.y > 0.6f) continue;
                dist = new Vector2(d.x, d.z).magnitude;
            }
            else dist = d.magnitude;
            if (dist < bestD) { bestD = dist; best = f; }
        }
        return best;
    }
}
