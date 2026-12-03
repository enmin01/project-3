using UnityEngine;

[DisallowMultipleComponent]
public sealed class CombatAudio : MonoBehaviour
{
    [Header("Original combat sound effects")]
    [SerializeField] private AudioClip[] pepperShots;
    [SerializeField] private AudioClip[] shotgunShots;
    [SerializeField] private AudioClip[] wetImpacts;
    [SerializeField] private AudioClip ultimateSequence;
    [Header("Volume")]
    [SerializeField, Range(0, 1)] private float masterVolume = .8f;
    [SerializeField, Range(0, 1)] private float gunVolume = .22f;
    [SerializeField, Range(0, 1)] private float shotgunVolume = .34f;
    [SerializeField, Range(0, 1)] private float impactVolume = .18f;
    [SerializeField, Range(0, 1)] private float ultimateVolume = .65f;

    // Fixed voice limits keep rapid fire and crowd hits from building up indefinitely.
    private AudioSource[] gunVoices, impactVoices;
    private AudioSource ultimateVoice;
    private int gunVoice, impactVoice, pepperVariant, shotgunVariant, impactVariant;
    private float lastGunAt = float.NegativeInfinity, lastImpactAt = float.NegativeInfinity;
    private bool paused;
    private FoodSurvival game;
    private readonly System.Random variation = new System.Random();

    private void Awake()
    {
        game = GetComponent<FoodSurvival>();
        if (pepperShots == null || pepperShots.Length == 0)
            pepperShots = Resources.LoadAll<AudioClip>("Audio/Combat/Pepper");
        if (shotgunShots == null || shotgunShots.Length == 0)
            shotgunShots = Resources.LoadAll<AudioClip>("Audio/Combat/Shotgun");
        if (wetImpacts == null || wetImpacts.Length == 0)
            wetImpacts = Resources.LoadAll<AudioClip>("Audio/Combat/Splat");
        if (ultimateSequence == null)
            ultimateSequence = Resources.Load<AudioClip>("Audio/Combat/Ultimate/DimensionSlash_Sequence");
        gunVoices = CreateVoices("Gun Audio", 2);
        impactVoices = CreateVoices("Wet Impact Audio", 4);
        ultimateVoice = CreateVoices("Dimension Slash Audio", 1)[0];
        ultimateVoice.priority = 40;
    }

    private AudioSource[] CreateVoices(string label, int count)
    {
        var voices = new AudioSource[count];
        var root = new GameObject(label);
        root.transform.SetParent(transform, false);
        for (int i = 0; i < count; i++)
        {
            var source = root.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0;
            source.dopplerLevel = 0;
            source.priority = label == "Gun Audio" ? 80 : 100;
            voices[i] = source;
        }
        return voices;
    }

    public void PlayGun(bool shotgun = false)
    {
        if (!CanPlay() || Time.unscaledTime - lastGunAt < .025f) return;
        AudioClip clip = shotgun ? Next(shotgunShots, ref shotgunVariant) : Next(pepperShots, ref pepperVariant);
        if (clip == null) return;
        lastGunAt = Time.unscaledTime;
        Play(gunVoices[gunVoice], clip, shotgun ? shotgunVolume : gunVolume, .96f, 1.04f, 0);
        gunVoice = (gunVoice + 1) % gunVoices.Length;
    }

    public void PlayImpact(Vector2 position, bool killed)
    {
        // Many pellets or a crowd hit in one instant share a single splat.
        if (!CanPlay() || Time.unscaledTime - lastImpactAt < .025f) return;
        AudioClip clip = Next(wetImpacts, ref impactVariant);
        if (clip == null) return;
        lastImpactAt = Time.unscaledTime;
        float pan = Mathf.Clamp((position.x - transform.position.x) / 10f, -.6f, .6f);
        Play(impactVoices[impactVoice], clip, impactVolume * (killed ? 1.2f : 1f),
            killed ? .84f : .95f, killed ? .93f : 1.08f, pan);
        impactVoice = (impactVoice + 1) % impactVoices.Length;
    }

    private bool CanPlay() => isActiveAndEnabled && !paused &&
        (game == null || (!game.IsTimeStopped && !game.Finished));

    public void PlayUltimate()
    {
        if (!isActiveAndEnabled || ultimateSequence == null || game == null || !game.IsTimeStopped) return;
        // This dedicated voice is deliberately outside the pools paused in LateUpdate.
        paused = true;
        SetPaused(gunVoices, true);
        SetPaused(impactVoices, true);
        ultimateVoice.Stop();
        ultimateVoice.clip = ultimateSequence;
        ultimateVoice.pitch = 1f; // Keep the baked slash/impact cues aligned with the animation.
        ultimateVoice.volume = masterVolume * ultimateVolume;
        ultimateVoice.panStereo = 0;
        ultimateVoice.Play();
    }

    public void StopUltimate()
    {
        if (ultimateVoice == null) return;
        ultimateVoice.Stop();
        ultimateVoice.clip = null;
    }

    private static AudioClip Next(AudioClip[] clips, ref int index)
    {
        if (clips == null || clips.Length == 0) return null;
        AudioClip clip = clips[index % clips.Length];
        index = (index + 1) % clips.Length;
        return clip;
    }

    private void Play(AudioSource source, AudioClip clip, float volume, float lowPitch, float highPitch, float pan)
    {
        source.Stop();
        source.clip = clip;
        source.pitch = Mathf.Lerp(lowPitch, highPitch, (float)variation.NextDouble());
        source.volume = volume * masterVolume * Mathf.Lerp(.94f, 1f, (float)variation.NextDouble());
        source.panStereo = pan;
        source.Play();
    }

    private void LateUpdate()
    {
        bool freeze = game != null && game.IsTimeStopped;
        if (freeze == paused) return;
        paused = freeze;
        SetPaused(gunVoices, freeze);
        SetPaused(impactVoices, freeze);
    }

    private static void SetPaused(AudioSource[] voices, bool freeze)
    {
        foreach (var source in voices)
            if (freeze) source.Pause(); else source.UnPause();
    }

    public void ResetSounds()
    {
        Stop(gunVoices);
        Stop(impactVoices);
        StopUltimate();
        lastGunAt = lastImpactAt = float.NegativeInfinity;
        paused = false;
    }

    private static void Stop(AudioSource[] voices)
    {
        if (voices == null) return;
        foreach (var source in voices)
        {
            source.Stop();
            source.clip = null;
        }
    }

    private void OnDisable() => ResetSounds();
}
