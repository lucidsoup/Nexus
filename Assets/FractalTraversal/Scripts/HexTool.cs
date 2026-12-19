// HexTool.cs (UdonSharp)
// The Hex Pick (breaks blocks) and the Hex Wand (places blocks). Pick it up
// and press Use (VR trigger / desktop left click) to fire along the tool's
// forward axis (up to `range` metres).
// Wand: each placement cycles to the next block type; the tip shows which.
// Needs a VRC Pickup on the same object (and VRC Object Sync to share where it is).

using UdonSharp;
using UnityEngine;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class HexTool : UdonSharpBehaviour
{
    public HexCraftWorld world;
    [Tooltip("True = wand (place). False = pick (break).")]
    public bool place;
    public float range = 8f;
    [Tooltip("Shown while held: a thin beam along the aim.")]
    public GameObject beam;
    [Tooltip("Wand: the tip shows the current block type.")]
    public Renderer tip;
    public int blockTypes = 6;

    private int _type;

    private void Start()
    {
        if (beam != null) beam.SetActive(false);
        ShowType();
    }

    public override void OnPickup() { if (beam != null) beam.SetActive(true); }
    public override void OnDrop() { if (beam != null) beam.SetActive(false); }

    public override void OnPickupUseDown()
    {
        if (world == null) return;
        RaycastHit hit;
        // Ignore players (layers 9, 10) and mirror reflections (18).
        int mask = ~((1 << 9) | (1 << 10) | (1 << 18));
        if (!Physics.Raycast(transform.position, transform.forward, out hit, range, mask, QueryTriggerInteraction.Ignore)) return;
        if (place)
        {
            world.PlaceAt(hit.point + hit.normal * world.cellHeight * 0.4f, _type);
            _type = (_type + 1) % Mathf.Max(1, blockTypes);
            ShowType();
        }
        else if (world.IsBlock(hit.collider.transform))
        {
            world.BreakAt(hit.collider.transform.position);
        }
    }

    private void ShowType()
    {
        if (!place || tip == null || world == null || world.typeMaterials == null) return;
        if (_type < world.typeMaterials.Length) tip.sharedMaterial = world.typeMaterials[_type];
    }
}
