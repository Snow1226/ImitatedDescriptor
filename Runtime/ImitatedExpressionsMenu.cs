using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Imitated Descriptor/Expressions Menu", fileName = "Expressions Menu")]
public sealed class ImitatedExpressionsMenu : ScriptableObject
{
    public const int MaxControls = 8;

    [Serializable]
    public sealed class Control
    {
        public enum ControlType { Button, Toggle, SubMenu, TwoAxisPuppet, FourAxisPuppet, RadialPuppet }
        [Serializable] public sealed class Parameter { public string name; }
        [Serializable] public sealed class Label { public string name; public Texture2D icon; }

        public string name;
        public Texture2D icon;
        public ControlType type;
        public Parameter parameter = new Parameter();
        public float value = 1;
        public ImitatedExpressionsMenu subMenu;
        public Parameter[] subParameters = Array.Empty<Parameter>();
        public Label[] labels = Array.Empty<Label>();

        public int AxisCount => type == ControlType.RadialPuppet ? 1 :
            type == ControlType.TwoAxisPuppet ? 2 : type == ControlType.FourAxisPuppet ? 4 : 0;
    }

    public List<Control> controls = new List<Control>();
}
