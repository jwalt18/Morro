using UnityEngine;

// Background music for the whole game. Nothing to place in scenes:
// it creates itself before the first scene loads (like SaveManager) and survives scene changes.
// Plays a random track from Assets/Resources/Music, then a different random one when it ends.
// To add/remove songs, just add/remove audio files in that folder.
public class MusicPlayer : MonoBehaviour
{
    public static MusicPlayer Instance { get; private set; }

    [Range(0f, 1f)] public float volume = 0.45f;   // music under SFX; the settings slider (AudioListener) scales everything

    AudioClip[] tracks;
    AudioSource source;
    int lastIndex = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;
        new GameObject("MusicPlayer").AddComponent<MusicPlayer>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        source = gameObject.AddComponent<AudioSource>();
        source.spatialBlend = 0f;          // 2D: same volume everywhere, for both split-screen players
        source.playOnAwake = false;
        source.loop = false;               // we pick the next track ourselves
        source.ignoreListenerPause = true;

        tracks = Resources.LoadAll<AudioClip>("Music");
        if (tracks.Length == 0) Debug.LogWarning("[MusicPlayer] No tracks in Assets/Resources/Music.");
        PlayNext();
    }

    void Update()
    {
        source.volume = volume;
        // Track finished (and the window is focused: Unity stops audio while the game is in the background)
        if (!source.isPlaying && Application.isFocused) PlayNext();
    }

    public void PlayNext()
    {
        if (tracks == null || tracks.Length == 0) return;

        int i = Random.Range(0, tracks.Length);
        if (tracks.Length > 1 && i == lastIndex) i = (i + 1) % tracks.Length;   // never the same song twice in a row
        lastIndex = i;

        source.clip = tracks[i];
        source.Play();
    }
}
