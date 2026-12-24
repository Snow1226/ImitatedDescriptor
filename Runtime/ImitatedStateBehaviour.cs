using UnityEngine;

public enum ImitatedBlendableLayer { Action, FX, Gesture, Additive }

public abstract class ImitatedStateBehaviour : StateMachineBehaviour
{
    public string debugString;

    public sealed override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (!animator.TryGetComponent<ImitatedDescriptor>(out var descriptor) || !descriptor.IsInitialized) return;
        if (!string.IsNullOrEmpty(debugString)) Debug.Log(debugString, animator);
        Apply(descriptor, stateInfo);
    }

    protected abstract void Apply(ImitatedDescriptor descriptor, AnimatorStateInfo state);

    protected static float Remap(float value, float min, float max, float low, float high)
        => Mathf.Lerp(low, high, Mathf.InverseLerp(min, max, value));
}
