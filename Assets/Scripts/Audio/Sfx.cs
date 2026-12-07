using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// One-line sound effects from anywhere:  Sfx.Play("impactPunch_medium", position);
// "group" = the start of the file names in Assets/Resources/SFX/Impacts (e.g. impactPunch_medium_000..004);
// a random variant is picked each time so repeated hits don't sound identical.
public static class Sfx
{
    static readonly Dictionary<string, AudioClip[]> groups = new Dictionary<string, AudioClip[]>();
    static AudioClip[] all;

    public static void Play(string group, Vector3 position, float volume = 1f)
    {
        if (all == null) all = Resources.LoadAll<AudioClip>("SFX/Impacts");
        if (!groups.TryGetValue(group, out var clips))
        {
            clips = all.Where(c => c.name.StartsWith(group)).ToArray();
            groups[group] = clips;
        }
        if (clips.Length == 0) return;

        // A throwaway AudioSource: partly 3D (so left/right placement is felt) but with a large
        // min distance, so a hit 6-8 m from the camera is still loud enough.
        var go = new GameObject("Sfx " + group);
        go.transform.position = position;
        var src = go.AddComponent<AudioSource>();
        src.clip = clips[Random.Range(0, clips.Length)];
        src.volume = volume;
        src.pitch = Random.Range(0.93f, 1.07f);
        src.spatialBlend = 0.6f;
        src.minDistance = 10f;
        src.Play();
        Object.Destroy(go, src.clip.length / src.pitch + 0.1f);
    }
}
