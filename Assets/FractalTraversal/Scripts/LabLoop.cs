// LabLoop.cs (UdonSharp)
// Nichrome wire loop for flame tests. Touch the tip to a salt dish to pick
// up some salt, then hold the tip in the burner flame. Rinse it by dipping
// it in another dish. Needs a VRC Pickup on the same object.

using UdonSharp;
using UnityEngine;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class LabLoop : UdonSharpBehaviour
{
    public Transform tip;
    [Tooltip("Salt dishes; index = salt (see LabBurner).")]
    public Transform[] dishes;
    public LabBurner burner;
    [Tooltip("Shows the salt on the loop.")]
    public GameObject saltDot;

    private int _salt = -1;
    private float _cool;

    private void Start() { if (saltDot != null) saltDot.SetActive(false); }

    private void Update()
    {
        if (tip == null) return;
        Vector3 p = tip.position;
        for (int i = 0; i < dishes.Length; i++)
        {
            if (dishes[i] != null && (dishes[i].position - p).magnitude < 0.09f)
            {
                _salt = i;
                if (saltDot != null) saltDot.SetActive(true);
            }
        }
        if (_salt >= 0 && burner != null && burner.flamePoint != null && Time.time > _cool
            && (burner.flamePoint.position - p).magnitude < 0.12f)
        {
            _cool = Time.time + 2f;
            burner.Show(_salt);
        }
    }
}
