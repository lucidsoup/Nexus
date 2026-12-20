// SpaceMusic.cs (UdonSharp)
// One soundtrack per space. Only the space you are in plays; tracks
// crossfade when you cross into another dimension. tracks[i] = music for
// space i (leave empty for none, e.g. the main room with the DJ booth).
// The AudioSources must NOT be inside a space root (the portal system
// switches those on and off). Local only.

using UdonSharp;
using UnityEngine;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class SpaceMusic : UdonSharpBehaviour
{
    public NexusSpaceManager manager;
    public AudioSource[] tracks;
    [Tooltip("Seconds for a full fade.")]
    public float fadeTime = 2.5f;

    private float[] _base;

    private void Start()
    {
        _base = new float[tracks.Length];
        for (int i = 0; i < tracks.Length; i++)
        {
            if (tracks[i] == null) continue;
            _base[i] = tracks[i].volume;
            tracks[i].volume = 0f;
        }
    }

    private void Update()
    {
        if (manager == null) return;
        int cur = manager.GetCurrentSpace();
        float step = Time.deltaTime / Mathf.Max(0.1f, fadeTime);
        for (int i = 0; i < tracks.Length; i++)
        {
            AudioSource a = tracks[i];
            if (a == null) continue;
            float target = i == cur ? _base[i] : 0f;
            a.volume = Mathf.MoveTowards(a.volume, target, step * Mathf.Max(0.01f, _base[i]));
            if (a.volume > 0.001f) { if (!a.isPlaying) a.Play(); }
            else if (a.isPlaying) a.Stop();
        }
    }
}
