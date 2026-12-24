using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(AudioSource))]
[AddComponentMenu("Imitated Descriptor/Imitated Spatial Audio Source")]
public sealed class ImitatedSpatialAudioSource : MonoBehaviour
{
    [Range(0, 10), Tooltip("Additional gain in dB. Avatar maximum is 10 dB.")]
    public float Gain = 10f;
    [Range(0.01f, 40f), Tooltip("Distance in metres where the generated volume curve reaches silence.")]
    public float Far = 40f;
    [Min(0), Tooltip("Distance in metres before attenuation begins.")]
    public float Near;
    [Min(0), Tooltip("Approximate source radius in metres, simulated using distance-dependent spread.")]
    public float VolumetricRadius;
    public bool EnableSpatialization = true;
    [Tooltip("Keep the AudioSource rolloff curve and distance settings.")]
    public bool UseAudioSourceVolumeCurve;

    private AudioSource source;
    private bool spatialize;
    private float minDistance, maxDistance;
    private AudioRolloffMode rolloff;
    private AnimationCurve volumeCurve, blendCurve, spreadCurve;
    private volatile float gainMultiplier = 1f;

    private void OnEnable()
    {
        source = GetComponent<AudioSource>();
        if (!source) return;
        spatialize = source.spatialize;
        minDistance = source.minDistance;
        maxDistance = source.maxDistance;
        rolloff = source.rolloffMode;
        volumeCurve = source.GetCustomCurve(AudioSourceCurveType.CustomRolloff);
        blendCurve = source.GetCustomCurve(AudioSourceCurveType.SpatialBlend);
        spreadCurve = source.GetCustomCurve(AudioSourceCurveType.Spread);
        ApplySettings();
    }

    private void OnDisable()
    {
        gainMultiplier = 1f;
        if (source) Restore();
        source = null;
    }

    private void Restore()
    {
        source.spatialize = spatialize;
        source.minDistance = 0;
        source.maxDistance = maxDistance;
        source.minDistance = minDistance;
        source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, volumeCurve);
        source.rolloffMode = rolloff;
        source.SetCustomCurve(AudioSourceCurveType.SpatialBlend, blendCurve);
        source.SetCustomCurve(AudioSourceCurveType.Spread, spreadCurve);
    }

    public void ApplySettings()
    {
        if (!source) return;
        gainMultiplier = Mathf.Pow(10f, Mathf.Clamp(Gain, 0f, 10f) / 20f);
        Restore();
        if (!EnableSpatialization)
        {
            source.spatialize = false;
            return;
        }

        // Unity's 3D panning also works in players without a spatializer plug-in.
        source.spatialize = !string.IsNullOrEmpty(AudioSettings.GetSpatializerPluginName());
        source.spatialBlend = 1f;
        if (!UseAudioSourceVolumeCurve)
        {
            float far = Mathf.Clamp(Far, .01f, 40f);
            float near = Mathf.Clamp(Near, 0f, far - .001f);
            source.minDistance = 0f;
            source.maxDistance = far;
            source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, Falloff(near, far));
            source.rolloffMode = AudioRolloffMode.Custom;
        }

        float radius = Mathf.Clamp(VolumetricRadius, 0f, source.maxDistance - .001f);
        if (radius > 0f)
        {
            float edge = radius / source.maxDistance;
            // Spread curve values are normalized to one full turn.
            var spread = new AnimationCurve(new Keyframe(0, 1), new Keyframe(edge, .5f));
            for (int i = 1; i <= 24; i++)
            {
                float t = Mathf.Lerp(edge, 1f, i * i / 576f);
                spread.AddKey(t, Mathf.Asin(Mathf.Clamp01(edge / t)) / Mathf.PI);
            }
            source.SetCustomCurve(AudioSourceCurveType.Spread, spread);
        }
    }

    private static AnimationCurve Falloff(float near, float far)
    {
        // Inverse-square intensity corresponds to inverse-distance sample amplitude.
        // Use more samples near the source and fade the final 10% to silence.
        var curve = new AnimationCurve(new Keyframe(0f, 1f));
        if (near > 0f) curve.AddKey(near / far, 1f);
        for (int i = 1; i <= 48; i++)
        {
            float t = i * i / 2304f;
            float amplitude = 1f / (1f + (far - near) * t);
            curve.AddKey(Mathf.Lerp(near / far, 1f, t),
                amplitude * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(.9f, 1f, t)));
        }
        return curve;
    }

    // The mixer thread must not call Unity APIs. Leave AudioSource.volume available
    // for animation and ImitatedAnimatorPlayAudio, including gains above unity.
    private void OnAudioFilterRead(float[] data, int channels)
    {
        float multiplier = gainMultiplier;
        if (multiplier == 1f) return;
        for (int i = 0; i < data.Length; ++i) data[i] *= multiplier;
    }

    private void OnDrawGizmosSelected()
    {
        if (!EnableSpatialization) return;
        var old = Gizmos.color;
        if (!UseAudioSourceVolumeCurve)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, Near);
            Gizmos.color = new Color(1f, .5f, .1f);
            Gizmos.DrawWireSphere(transform.position, Far);
        }
        if (VolumetricRadius > 0f)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, VolumetricRadius);
        }
        Gizmos.color = old;
    }
}
