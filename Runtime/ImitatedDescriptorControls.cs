using System;
using System.Collections.Generic;
using UnityEngine;
using Part = ImitatedAnimatorTrackingControl.Part;
using Tracking = ImitatedAnimatorTrackingControl.TrackingType;
using Slot = ImitatedBlendableLayer;

public sealed partial class ImitatedDescriptor
{
    // Hosts can supply a remote avatar and consume these controls without an SDK reference.
    public bool IsLocal { get; set; } = true;
    public bool LocomotionDisabled { get; private set; }
    public bool InPoseSpace { get; private set; }
    public Vector3 PoseHeadLocalPosition { get; private set; }
    public event Action<bool> LocomotionDisabledChanged;
    public event Action<bool, Vector3> PoseSpaceChanged;
    public event Action<Part, Tracking> TrackingChanged;
    public event Action<string, float> FaceWeightChanged;
    // Index -1 denotes the entire playable. Non-FX slots are controlled by the host.
    public event Action<Slot, int, float> LayerWeightChanged;

    private readonly Tracking[] trackingModes = new Tracking[10];
    private readonly Dictionary<string, float> faceWeights = new Dictionary<string, float>();
    private readonly Dictionary<(Slot, int), float> weights = new Dictionary<(Slot, int), float>();
    private bool pendingEnter;
    private float poseDelay = -1;

    private struct Fade
    {
        public string face;
        public Slot slot;
        public int index;
        public float start, goal, duration, elapsed;
    }
    private readonly List<Fade> fades = new List<Fade>();

    public Tracking GetTracking(Part part) => trackingModes[(int)part] == Tracking.Animation
        ? Tracking.Animation : Tracking.Tracking;

    internal void SetTracking(Part part, Tracking mode)
    {
        if (mode == Tracking.NoChange || GetTracking(part) == mode) return;
        trackingModes[(int)part] = mode;
        TrackingChanged?.Invoke(part, mode);
    }

    internal void SetLocomotionDisabled(bool disabled)
    {
        if (LocomotionDisabled == disabled) return;
        LocomotionDisabled = disabled;
        LocomotionDisabledChanged?.Invoke(disabled);
    }

    internal void SchedulePose(bool enter, float delay)
    {
        pendingEnter = enter;
        poseDelay = Mathf.Max(0, delay);
    }

    // Sample after animation has written the new head pose.
    private void UpdatePose()
    {
        if (poseDelay < 0) return;
        poseDelay -= Time.deltaTime;
        if (poseDelay > 0) return;
        poseDelay = -1;
        var animator = GetComponent<Animator>();
        var head = pendingEnter && animator && animator.isHuman
            ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
        PoseHeadLocalPosition = head ? transform.InverseTransformPoint(head.position) : Vector3.zero;
        InPoseSpace = pendingEnter;
        PoseSpaceChanged?.Invoke(InPoseSpace, PoseHeadLocalPosition);
    }

    public float GetFaceWeight(string name) => faceWeights.TryGetValue(name, out var weight) ? weight : 1;

    public float GetLayerWeight(Slot slot, int index = -1)
    {
        if (slot == Slot.FX && index >= 0 && layer.TryReadWeight(index, out float actual)) return actual;
        if (weights.TryGetValue((slot, index), out float value)) return value;
        return slot == Slot.Action ? 0 : 1;
    }

    internal void SetFaceWeight(string name, float goal, float speed)
    {
        float start = GetFaceWeight(name);
        BeginFade(new Fade { face = name, start = start, goal = goal,
            duration = speed > 0 ? Mathf.Abs(goal - start) / speed : 0 });
    }

    internal void BlendLayer(Slot slot, int index, float goal, float duration)
    {
        BeginFade(new Fade { slot = slot, index = index, start = GetLayerWeight(slot, index),
            goal = Mathf.Clamp01(goal), duration = duration });
    }

    private void BeginFade(Fade fade)
    {
        for (int i = fades.Count - 1; i >= 0; i--)
        {
            var old = fades[i];
            if (old.face == fade.face && old.slot == fade.slot && old.index == fade.index)
                fades.RemoveAt(i);
        }
        if (fade.duration > 0) fades.Add(fade);
        else ApplyWeight(fade, fade.goal);
    }

    private void ApplyWeight(Fade fade, float value)
    {
        if (fade.face != null)
        {
            faceWeights[fade.face] = value;
            FaceWeightChanged?.Invoke(fade.face, value);
            return;
        }
        weights[(fade.slot, fade.index)] = value;
        if (fade.slot == Slot.FX) layer.SetWeight(fade.index, value);
        LayerWeightChanged?.Invoke(fade.slot, fade.index, value);
    }

    private void UpdateFades(float delta)
    {
        for (int i = fades.Count - 1; i >= 0 && i < fades.Count; i--)
        {
            var fade = fades[i];
            fade.elapsed += delta;
            if (fade.elapsed >= fade.duration) fades.RemoveAt(i);
            else fades[i] = fade;
            ApplyWeight(fade, Mathf.Lerp(fade.start, fade.goal, fade.elapsed / fade.duration));
        }
    }

    private void ResetControls()
    {
        fades.Clear();
        weights.Clear();
        faceWeights.Clear();
        poseDelay = -1;
        SetLocomotionDisabled(false);
        for (int i = 0; i < trackingModes.Length; ++i) SetTracking((Part)i, Tracking.Tracking);
        PoseHeadLocalPosition = Vector3.zero;
        if (!InPoseSpace) return;
        InPoseSpace = false;
        PoseSpaceChanged?.Invoke(false, Vector3.zero);
    }
}
