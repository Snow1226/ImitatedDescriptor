using UnityEngine;
using System.Collections.Generic;

public sealed class ImitatedAvatarParameterDriver : ImitatedStateBehaviour
{
    public enum ChangeType { Set, Add, Random, Copy }

    [System.Serializable]
    public class Parameter
    {
        public ChangeType type;
        public string name, source;
        public float value, valueMin, valueMax = 1;
        [Range(0, 1)] public float chance = 1;
        public bool preventRepeats, convertRange;
        public float sourceMin, sourceMax, destMin, destMax;

        internal float PickInteger(float previous)
        {
            int min = Mathf.CeilToInt(Mathf.Min(valueMin, valueMax));
            int max = Mathf.FloorToInt(Mathf.Max(valueMin, valueMax));
            if (max <= min) return min;
            if (preventRepeats && previous >= min && previous <= max)
            {
                int result = Random.Range(min, max);
                return result >= previous ? result + 1 : result;
            }
            return Random.Range(min, max == int.MaxValue ? max : max + 1);
        }
    }

    public bool localOnly;
    public List<Parameter> parameters = new List<Parameter>();

    protected override void Apply(ImitatedDescriptor descriptor, AnimatorStateInfo state)
    {
        if (localOnly && !descriptor.IsLocal) return;
        foreach (var p in parameters)
        {
            if (p == null || !descriptor.TryGetParameterType(p.name, out var type)) continue;
            float value = p.value;
            switch (p.type)
            {
                case ChangeType.Add:
                    value += descriptor.GetParameter(p.name);
                    break;
                case ChangeType.Copy:
                    if (!descriptor.TryGetParameterType(p.source, out _)) continue;
                    value = descriptor.GetParameter(p.source);
                    if (p.convertRange) value = Remap(value, p.sourceMin, p.sourceMax, p.destMin, p.destMax);
                    if (type == AnimatorControllerParameterType.Int) value = Mathf.Floor(value);
                    break;
                case ChangeType.Random:
                    if (type == AnimatorControllerParameterType.Int)
                        value = p.PickInteger(descriptor.GetParameter(p.name));
                    else if (type == AnimatorControllerParameterType.Float)
                        value = Random.Range(p.valueMin, p.valueMax);
                    else value = p.chance >= 1 || Random.value < p.chance ? 1 : 0;
                    break;
            }
            descriptor.SetParameter(p.name, value);
        }
    }
}
