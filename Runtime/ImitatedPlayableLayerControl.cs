using UnityEngine;

public sealed class ImitatedPlayableLayerControl : ImitatedStateBehaviour
{
    public ImitatedBlendableLayer layer;
    [Range(0, 1)] public float goalWeight;
    [Min(0)] public float blendDuration;

    protected override void Apply(ImitatedDescriptor descriptor, AnimatorStateInfo state)
    {
        descriptor.BlendLayer(layer, -1, goalWeight, blendDuration);
    }
}
