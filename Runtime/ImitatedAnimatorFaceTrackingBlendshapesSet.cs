using UnityEngine;
using System.Collections.Generic;

public sealed class ImitatedAnimatorFaceTrackingBlendshapesSet : ImitatedStateBehaviour
{
    public enum SourceType { Value, Parameter }

    [System.Serializable]
    public class BlendSet
    {
        public SourceType type;
        public string sourceParameter;
        public string blendshapesSetName;
        [Range(0, 1)] public float weight = 1;
        public bool convertRange;
        public float sourceMin, sourceMax;
        [Range(0, 1)] public float destMin, destMax;
        [Range(0, 100)] public float lerpSpeed;
    }

    public List<BlendSet> blendSets = new List<BlendSet>();

    protected override void Apply(ImitatedDescriptor descriptor, AnimatorStateInfo state)
    {
        foreach (var entry in blendSets)
        {
            if (entry == null || string.IsNullOrEmpty(entry.blendshapesSetName)) continue;
            float weight = entry.weight;
            if (entry.type == SourceType.Parameter)
            {
                if (!descriptor.TryGetParameterType(entry.sourceParameter, out _)) continue;
                weight = descriptor.GetParameter(entry.sourceParameter);
                if (entry.convertRange)
                    weight = Remap(weight, entry.sourceMin, entry.sourceMax, entry.destMin, entry.destMax);
            }
            descriptor.SetFaceWeight(entry.blendshapesSetName, Mathf.Clamp01(weight), entry.lerpSpeed);
        }
    }
}
