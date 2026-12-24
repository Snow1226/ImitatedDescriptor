using UnityEngine;

public sealed class ImitatedAnimatorLocomotionControl : ImitatedStateBehaviour
{
    public bool disableLocomotion;

    protected override void Apply(ImitatedDescriptor descriptor, AnimatorStateInfo state)
    {
        descriptor.SetLocomotionDisabled(disableLocomotion);
    }
}
