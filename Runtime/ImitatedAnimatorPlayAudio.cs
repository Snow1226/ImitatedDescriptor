using System;
using UnityEngine;
using Random = UnityEngine.Random;

[HelpURL("https://creators.vrchat.com/avatars/state-behaviors/#animator-play-audio")]
public sealed class ImitatedAnimatorPlayAudio : StateMachineBehaviour
{
    public enum Order { Random, UniqueRandom, Roundabout, Parameter }
    public enum ApplySettings { AlwaysApply, ApplyIfStopped, NeverApply }

    [Tooltip("AudioSource path relative to the Animator. Leave empty for the root.")]
    public string SourcePath = "";
    public Order PlaybackOrder;
    public string ParameterName = "";
    public AudioClip[] Clips = Array.Empty<AudioClip>();
    public ApplySettings ClipsApplySettings = ApplySettings.ApplyIfStopped;
    public Vector2 Volume = Vector2.one;
    public ApplySettings VolumeApplySettings = ApplySettings.ApplyIfStopped;
    public Vector2 Pitch = Vector2.one;
    public ApplySettings PitchApplySettings = ApplySettings.ApplyIfStopped;
    public bool Loop;
    public ApplySettings LoopApplySettings = ApplySettings.ApplyIfStopped;
    [Range(0, 60)] public float DelayInSeconds;
    public bool PlayOnEnter = true;
    public bool StopOnEnter = true;
    public bool PlayOnExit;
    public bool StopOnExit;

    // Unity creates a separate behaviour instance for each Animator.
    [NonSerialized] private AudioClip previous;
    [NonSerialized] private int nextIndex;
    [NonSerialized] private bool missingSource;

    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (!Application.isPlaying) return;
        var source = Resolve(animator);
        if (source) Enter(animator, source);
    }

    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (!Application.isPlaying || (!StopOnExit && !PlayOnExit)) return;
        var source = Resolve(animator);
        if (source) Exit(source);
    }

    private void Exit(AudioSource source)
    {
        if (StopOnExit) source.Stop();
        if (PlayOnExit && source.isActiveAndEnabled && source.clip) source.Play();
    }

    private AudioSource Resolve(Animator animator)
    {
        var root = animator.transform;
        var path = SourcePath?.Trim('/');
        var node = string.IsNullOrEmpty(path) ? root : root.Find(path);
        var source = node ? node.GetComponent<AudioSource>() : null;
        if (!source && !missingSource)
            Debug.LogWarning($"Imitated Animator Play Audio: AudioSource not found at {root.name}/{SourcePath}", animator);
        missingSource = !source;
        return source;
    }

    private void Enter(Animator animator, AudioSource source)
    {
        if (StopOnEnter) source.Stop();
        // Use the same initial playback state for every setting, even when the clip changes.
        bool playing = source.isPlaying;
        if (ShouldApply(ClipsApplySettings, playing) && Clips != null && Clips.Length > 0)
        {
            var clip = SelectClip(animator);
            if (clip)
            {
                source.clip = clip;
                previous = clip;
            }
        }
        if (ShouldApply(VolumeApplySettings, playing)) source.volume = Sample(Volume, 0, 1);
        if (ShouldApply(PitchApplySettings, playing)) source.pitch = Sample(Pitch, -3, 3);
        if (ShouldApply(LoopApplySettings, playing)) source.loop = Loop;

        if (!PlayOnEnter || !source.isActiveAndEnabled || !source.clip) return;
        float delay = Mathf.Clamp(DelayInSeconds, 0, 60);
        if (delay > 0) source.PlayDelayed(delay);
        else source.Play();
    }

    private static bool ShouldApply(ApplySettings mode, bool playing) =>
        mode == ApplySettings.AlwaysApply || (mode == ApplySettings.ApplyIfStopped && !playing);

    private static float Sample(Vector2 limits, float min, float max)
    {
        float a = Mathf.Clamp(limits.x, min, max);
        float b = Mathf.Clamp(limits.y, min, max);
        return a == b ? a : Random.Range(Mathf.Min(a, b), Mathf.Max(a, b));
    }

    private AudioClip SelectClip(Animator animator)
    {
        if (PlaybackOrder == Order.Parameter)
        {
            int index = ReadIndex(animator);
            return Clips[index >= 0 && index < Clips.Length ? index : 0];
        }
        if (PlaybackOrder == Order.Roundabout)
        {
            for (int i = 0; i < Clips.Length; i++)
            {
                nextIndex %= Clips.Length;
                var clip = Clips[nextIndex++];
                if (clip) return clip;
            }
            return null;
        }

        // Uniform selection without an allocation or an unbounded retry loop.
        AudioClip selected = null, fallback = null;
        int eligible = 0;
        foreach (var clip in Clips)
        {
            if (!clip) continue;
            fallback = clip;
            if (PlaybackOrder == Order.UniqueRandom && clip == previous) continue;
            if (Random.Range(0, ++eligible) == 0) selected = clip;
        }
        return selected ? selected : fallback;
    }

    private int ReadIndex(Animator animator)
    {
        if (string.IsNullOrEmpty(ParameterName)) return 0;
        var descriptor = animator.GetComponent<ImitatedDescriptor>();
        if (descriptor && descriptor.isActiveAndEnabled && descriptor.IsInitialized &&
            descriptor.TryGetParameterType(ParameterName, out var type))
            return type == AnimatorControllerParameterType.Int ?
                Mathf.RoundToInt(descriptor.GetParameter(ParameterName)) : 0;

        if (!animator.runtimeAnimatorController) return 0;
        int hash = Animator.StringToHash(ParameterName);
        for (int i = 0; i < animator.parameterCount; i++)
        {
            var p = animator.GetParameter(i);
            if (p.nameHash == hash && p.type == AnimatorControllerParameterType.Int)
                return animator.GetInteger(hash);
        }
        return 0;
    }
}
