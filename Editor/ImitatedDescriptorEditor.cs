using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Control = ImitatedExpressionsMenu.Control;
using ValueType = ImitatedExpressionParameters.ValueType;

[CustomEditor(typeof(ImitatedDescriptor))]
internal sealed class ImitatedDescriptorEditor : Editor
{
    private bool slots;
    private void Field(string name, string label) =>
        EditorGUILayout.PropertyField(serializedObject.FindProperty(name), new GUIContent(label));

    private void AssetField<T>(string name, string label) where T : ScriptableObject
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            Field(name, label);
            if (!GUILayout.Button("New", GUILayout.Width(48))) return;
            string path = EditorUtility.SaveFilePanelInProject("Create " + label, label, "asset", "");
            if (string.IsNullOrEmpty(path)) return;
            var asset = CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, AssetDatabase.GenerateUniqueAssetPath(path));
            serializedObject.FindProperty(name).objectReferenceValue = asset;
            EditorGUIUtility.PingObject(asset);
        }
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        var descriptor = (ImitatedDescriptor)target;
        EditorGUILayout.LabelField("Playable Layers", EditorStyles.boldLabel);
        using (new EditorGUI.DisabledScope(Application.isPlaying))
        {
            Field("fx", "FX");
            Field("fxMode", "FX Mode");
            if (descriptor.GetComponent<Animator>().runtimeAnimatorController)
                EditorGUILayout.HelpBox("Overlay keeps the current controller. ImitatedContact sends values through this descriptor in either mode.", MessageType.Info);
            slots = EditorGUILayout.Foldout(slots, "Other layers (settings only)", true);
            if (slots)
            {
                using (new EditorGUI.DisabledScope(true))
                    Field("locomotion", "Base / Locomotion (Unused)");
                Field("additive", "Additive");
                Field("gesture", "Gesture");
                Field("action", "Action");
            }
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Expressions", EditorStyles.boldLabel);
            AssetField<ImitatedExpressionsMenu>("expressionsMenu", "Menu");
            AssetField<ImitatedExpressionParameters>("expressionParameters", "Parameters");
            Field("saveId", "Save ID");
        }
        serializedObject.ApplyModifiedProperties();
        if (descriptor.expressionParameters)
        {
            var bits = descriptor.expressionParameters.CalcTotalCost();
            EditorGUILayout.LabelField("Sync budget (local only)", bits + " / 256 bits");
        }
        if (Application.isPlaying && GUILayout.Button("Reset Expression Parameters")) descriptor.ResetParameters();
    }
}

internal abstract class ImitatedListEditor : Editor
{
    protected SerializedProperty Field(SerializedProperty row, string field, string label)
    {
        var p = row.FindPropertyRelative(field);
        EditorGUILayout.PropertyField(p, new GUIContent(label), true);
        return p;
    }

    protected abstract void DrawRow(SerializedProperty row);
    protected abstract void Add();
    protected void DrawList(string property, string label, int max)
    {
        var list = serializedObject.FindProperty(property);
        for (int i = 0; i < list.arraySize; i++)
        {
            var row = list.GetArrayElementAtIndex(i);
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    var name = row.FindPropertyRelative("name").stringValue;
                    row.isExpanded = EditorGUILayout.Foldout(row.isExpanded, (i + 1) + ". " + name, true);
                    using (new EditorGUI.DisabledScope(i == 0))
                        if (GUILayout.Button("▲", GUILayout.Width(26))) list.MoveArrayElement(i, i - 1);
                    using (new EditorGUI.DisabledScope(i == list.arraySize - 1))
                        if (GUILayout.Button("▼", GUILayout.Width(26))) list.MoveArrayElement(i, i + 1);
                    if (GUILayout.Button("×", GUILayout.Width(26)))
                    {
                        list.DeleteArrayElementAtIndex(i);
                        break;
                    }
                }
                if (row.isExpanded) DrawRow(row);
            }
        }
        serializedObject.ApplyModifiedProperties();
        using (new EditorGUI.DisabledScope(list.arraySize >= max))
        {
            if (GUILayout.Button("Add " + label))
            {
                Undo.RecordObject(target, "Add " + label);
                Add();
                EditorUtility.SetDirty(target);
                serializedObject.Update();
                list = serializedObject.FindProperty(property);
                list.GetArrayElementAtIndex(list.arraySize - 1).isExpanded = true;
            }
        }
    }
}

[CustomEditor(typeof(ImitatedExpressionParameters))]
internal sealed class ImitatedParametersEditor : ImitatedListEditor
{
    protected override void Add()
    {
        var asset = (ImitatedExpressionParameters)target;
        System.Array.Resize(ref asset.parameters, asset.parameters.Length + 1);
        asset.parameters[asset.parameters.Length - 1] = new ImitatedExpressionParameters.Parameter();
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        var asset = (ImitatedExpressionParameters)target;
        int cost = asset.CalcTotalCost();
        EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(), Mathf.Clamp01(cost / 256f), $"Sync budget   {cost} / 256 bits");
        if (cost > 256) EditorGUILayout.HelpBox("Above the VRChat reference budget. Values remain local.", MessageType.Warning);
        var names = new HashSet<string>();
        foreach (var p in asset.parameters)
            if (p != null && !string.IsNullOrEmpty(p.name) && !names.Add(p.name))
                EditorGUILayout.HelpBox("Duplicate parameter: " + p.name, MessageType.Warning);
        DrawList("parameters", "Parameter", 8192);
    }

    protected override void DrawRow(SerializedProperty row)
    {
        Field(row, "name", "Name");
        var type = (ValueType)Field(row, "valueType", "Type").enumValueIndex;
        var value = row.FindPropertyRelative("defaultValue");
        if (type == ValueType.Bool)
            value.floatValue = EditorGUILayout.Toggle("Default", value.floatValue != 0) ? 1 : 0;
        else
        {
            var flipped = Field(row, "flippedRepresentation", type == ValueType.Int ? "Signed" : "Unsigned").boolValue;
            var width = Field(row, "bitWidth", "Bits").intValue;
            int range = 1 << Mathf.Clamp(width, 1, 8);
            value.floatValue = type == ValueType.Float
                ? EditorGUILayout.Slider("Default", value.floatValue, flipped ? 0 : -1, 1)
                : EditorGUILayout.IntSlider("Default", Mathf.RoundToInt(value.floatValue),
                    flipped ? -range / 2 : 0, flipped ? range / 2 - 1 : range - 1);
        }
        Field(row, "saved", "Saved");
        if (Field(row, "networkSynced", "Synced (metadata)").boolValue && type == ValueType.Float &&
            Field(row, "useCustomLerpDuration", "Custom Lerp (metadata)").boolValue)
            Field(row, "customLerpDuration", "Seconds");
    }
}

[CustomEditor(typeof(ImitatedExpressionsMenu))]
internal sealed class ImitatedMenuEditor : ImitatedListEditor
{
    protected override void Add() => ((ImitatedExpressionsMenu)target).controls.Add(new Control());
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.LabelField("Controls", ((ImitatedExpressionsMenu)target).controls.Count + " / 8");
        DrawList("controls", "Control", ImitatedExpressionsMenu.MaxControls);
    }

    protected override void DrawRow(SerializedProperty row)
    {
        Field(row, "name", "Name");
        Field(row, "icon", "Icon");
        var type = (Control.ControlType)Field(row, "type", "Type").enumValueIndex;
        var key = Field(row.FindPropertyRelative("parameter"), "name", "Parameter");
        if (key.stringValue.Length > 0) Field(row, "value", "Value");
        else if (type == Control.ControlType.Button || type == Control.ControlType.Toggle)
            EditorGUILayout.HelpBox("Enter a parameter name.", MessageType.Warning);
        if (type == Control.ControlType.SubMenu) Field(row, "subMenu", "Sub Menu");
        int axes = type == Control.ControlType.RadialPuppet ? 1 :
            type == Control.ControlType.TwoAxisPuppet ? 2 : type == Control.ControlType.FourAxisPuppet ? 4 : 0;
        if (axes == 0) return;
        var subs = row.FindPropertyRelative("subParameters");
        if (subs.arraySize != axes) subs.arraySize = axes;
        string[] directions = { "Up", "Right", "Down", "Left" };
        for (int i = 0; i < axes; i++)
            Field(subs.GetArrayElementAtIndex(i), "name", axes == 1 ? "Radial" :
                axes == 2 ? (i == 0 ? "Horizontal" : "Vertical") : directions[i]);
        if (axes > 1) Field(row, "labels", "Labels (Up, Right, Down, Left)");
    }
}
