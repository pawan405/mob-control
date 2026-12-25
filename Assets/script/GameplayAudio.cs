using UnityEngine;

public sealed class GameplayAudio : ScriptableObject
{
    internal enum Cue { GateReward, GateLoss, Bomb, HeavyImpact, Blade, Spike, Shot, Hit }

    [SerializeField] private AudioClip[] clips;
    [SerializeField, Range(0f, 1f)] private float effectsVolume = 0.7f;
    private static GameplayAudio catalog;
    private static AudioSource output;
    private static readonly float[] lastPlayed = new float[8];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetAudio()
    {
        catalog = null;
        output = null;
        for (int i = 0; i < lastPlayed.Length; i++) lastPlayed[i] = float.NegativeInfinity;
    }

    internal static void Play(Cue cue)
    {
        if (!catalog) catalog = Resources.Load<GameplayAudio>("GameplayAudio");
        int index = (int)cue;
        if (!catalog || catalog.clips == null || index >= catalog.clips.Length ||
            !catalog.clips[index]) return;

        float now = Time.unscaledTime;
        // Contacts from several runners in one physics step share one sound.
        if (now - lastPlayed[index] < 0.085f) return;
        lastPlayed[index] = now;

        if (!output)
        {
            var host = new GameObject("Gameplay SFX");
            DontDestroyOnLoad(host);
            output = host.AddComponent<AudioSource>();
            output.playOnAwake = false;
            output.spatialBlend = 0f;
        }
        output.PlayOneShot(catalog.clips[index], catalog.effectsVolume);
    }
}
