// MirrorWarp.cs (UdonSharp)
// Funhouse mirrors. Every so often the mirrors in this world slide into a
// new random warp of your reflection: still you, just strange (stretched,
// rippling, swirled, split in a kaleidoscope, hue-shifted, ghost echoes...).
// The FractalWorld/WarpMirror shader reads these global values:
//   _UdonMirrorWarp  x = mode A, y = mode B, z = blend A->B, w = seed
// Local only: everyone gets their own random sequence.

using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class MirrorWarp : UdonSharpBehaviour
{
    [Tooltip("Number of warp modes in the shader (mode 0 = plain reflection).")]
    public int modeCount = 9;
    public float minHold = 8f;
    public float maxHold = 20f;
    public float blendTime = 2f;
    [Tooltip("Chance that the next look is the plain reflection.")]
    [Range(0f, 1f)] public float plainChance = 0.15f;

    private int _id;
    private float _a;
    private float _b;
    private float _seed;
    private float _blendStart = -100f;
    private float _next;

    private void Start()
    {
        _id = VRCShader.PropertyToID("_UdonMirrorWarp");
        _a = 0f;
        _b = 0f;
        _next = Time.time + Random.Range(2f, 5f);
        Push(1f);
    }

    private void Update()
    {
        float now = Time.time;
        if (now >= _next)
        {
            _a = _b;
            int m = Random.value < plainChance ? 0 : Random.Range(1, modeCount);
            if (m == (int)_a && modeCount > 2) m = 1 + (m % (modeCount - 1));
            _b = m;
            _seed = Random.Range(0f, 100f);
            _blendStart = now;
            _next = now + Random.Range(minHold, maxHold);
        }
        float k = Mathf.Clamp01((now - _blendStart) / Mathf.Max(0.01f, blendTime));
        Push(k * k * (3f - 2f * k));
    }

    private void Push(float blend)
    {
        VRCShader.SetGlobalVector(_id, new Vector4(_a, _b, blend, _seed));
    }
}
