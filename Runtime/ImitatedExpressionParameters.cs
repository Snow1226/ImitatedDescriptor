using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Imitated Descriptor/Expression Parameters", fileName = "Expression Parameters")]
public sealed class ImitatedExpressionParameters : ScriptableObject
{
    public const int MaxCost = 256;
    public enum ValueType { Int, Float, Bool }

    [Serializable]
    public sealed class Parameter
    {
        public string name;
        public ValueType valueType;
        public float defaultValue;
        public bool saved = true;
        [Tooltip("Metadata for the sync budget. Values are local to this player.")]
        public bool networkSynced = true;
        [Range(1, 8)] public int bitWidth = 8;
        [Tooltip("Use signed Int or unsigned Float instead of the default range.")]
        public bool flippedRepresentation;
        public bool useCustomLerpDuration;
        [Range(0, 300)] public float customLerpDuration;

        public int Bits => valueType == ValueType.Bool ? 1 : Mathf.Clamp(bitWidth, 1, 8);
        public float Normalize(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return 0;
            if (valueType == ValueType.Bool) return value != 0 ? 1 : 0;
            if (valueType == ValueType.Float) return Mathf.Clamp(value, flippedRepresentation ? 0 : -1, 1);
            int range = 1 << Bits;
            return flippedRepresentation
                ? Mathf.Clamp(Mathf.Round(value), -range / 2, range / 2 - 1)
                : Mathf.Clamp(Mathf.Round(value), 0, range - 1);
        }
    }

    public Parameter[] parameters = Array.Empty<Parameter>();

    public int CalcTotalCost()
    {
        int bits = 0;
        foreach (var p in parameters)
            if (p != null && !string.IsNullOrEmpty(p.name) && p.networkSynced) bits += p.Bits;
        return bits;
    }

    public Parameter FindParameter(string key)
    {
        foreach (var p in parameters)
            if (p != null && p.name == key) return p;
        return null;
    }
}
