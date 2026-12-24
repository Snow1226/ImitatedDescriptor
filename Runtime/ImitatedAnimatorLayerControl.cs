using UnityEngine;

public sealed class ImitatedAnimatorLayerControl : ImitatedStateBehaviour
{
    public ImitatedBlendableLayer playable;
    [Min(0)] public int layer = 1;
    [Range(0, 1)] public float goalWeight;
    [Min(0)] public float blendDuration;

    protected override void Apply(ImitatedDescriptor descriptor, AnimatorStateInfo state)
    {
        if (layer < 0) return;
        descriptor.BlendLayer(playable, layer, goalWeight, blendDuration);
    }
}
