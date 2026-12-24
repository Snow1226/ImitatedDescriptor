using UnityEngine;

public sealed class ImitatedAnimatorTemporaryPoseSpace : ImitatedStateBehaviour
{
    public bool enterPoseSpace;
    public bool fixedDelay = true;
    [Min(0)] public float delayTime;

    protected override void Apply(ImitatedDescriptor descriptor, AnimatorStateInfo state)
    {
        descriptor.SchedulePose(enterPoseSpace, fixedDelay ? delayTime : delayTime * state.length);
    }
}
