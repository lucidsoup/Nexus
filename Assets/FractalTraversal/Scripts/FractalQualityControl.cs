// FractalQualityControl.cs (UdonSharp)
// Interact to cycle the fractal quality: Low, Medium, High.
// Sets the global shader float _UdonFractalQuality for this player only.
// Set "level" to 0 (Low) for the Quest / Android build.

using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class FractalQualityControl : UdonSharpBehaviour
{
    [Tooltip("0 = Low, 1 = Medium, 2 = High")]
    public int level = 2;
    public float[] levelValues = new float[] { 0.35f, 0.65f, 1f };
    [Tooltip("One object per level. The first (level + 1) objects are shown.")]
    public GameObject[] levelIndicators;

    private int _id;

    private void Start()
    {
        _id = VRCShader.PropertyToID("_UdonFractalQuality");
        Apply();
    }

    public override void Interact()
    {
        level = (level + 1) % levelValues.Length;
        Apply();
    }

    private void Apply()
    {
        level = Mathf.Clamp(level, 0, levelValues.Length - 1);
        VRCShader.SetGlobalFloat(_id, levelValues[level]);
        if (levelIndicators == null) return;
        for (int i = 0; i < levelIndicators.Length; i++)
        {
            if (levelIndicators[i] != null) levelIndicators[i].SetActive(i <= level);
        }
    }
}
