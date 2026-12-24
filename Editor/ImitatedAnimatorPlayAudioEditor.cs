using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Audio = ImitatedAnimatorPlayAudio;

[CustomEditor(typeof(ImitatedAnimatorPlayAudio)), CanEditMultipleObjects]
internal sealed class ImitatedAnimatorPlayAudioEditor : Editor
{
    private SerializedProperty Field(string key) => serializedObject.FindProperty(key);
    private string pathError;

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        var source = (AudioSource)EditorGUILayout.ObjectField("Pick Audio Source", null, typeof(AudioSource), true);
        if (source)
        {
            var descriptor = source.GetComponentInParent<ImitatedDescriptor>(true);
            var root = descriptor ? descriptor.transform : source.GetComponentInParent<Animator>(true)?.transform;
            pathError = root ? null : "The AudioSource must be under an Animator or Imitated Descriptor.";
            if (root) Field(nameof(Audio.SourcePath)).stringValue =
                AnimationUtility.CalculateTransformPath(source.transform, root);
        }
        EditorGUILayout.PropertyField(Field(nameof(Audio.SourcePath)));
        if (pathError != null) EditorGUILayout.HelpBox(pathError, MessageType.Warning);
        else EditorGUILayout.HelpBox("Drop an AudioSource above to fill its relative path. An empty path uses the Animator root.", MessageType.Info);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Audio Clips", EditorStyles.boldLabel);
        bool clipsEnabled = Policy(nameof(Audio.ClipsApplySettings), "Apply Clips");
        using (new EditorGUI.DisabledScope(!clipsEnabled))
        {
            var order = Field(nameof(Audio.PlaybackOrder));
            EditorGUILayout.PropertyField(order);
            if (order.enumValueIndex == (int)Audio.Order.Parameter) DrawParameter();
            EditorGUILayout.PropertyField(Field(nameof(Audio.Clips)), true);
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Audio Source", EditorStyles.boldLabel);
        DrawRange(nameof(Audio.Volume), nameof(Audio.VolumeApplySettings), 0, 1);
        DrawRange(nameof(Audio.Pitch), nameof(Audio.PitchApplySettings), -3, 3);
        bool loopEnabled = Policy(nameof(Audio.LoopApplySettings), "Apply Loop");
        using (new EditorGUI.DisabledScope(!loopEnabled)) EditorGUILayout.PropertyField(Field(nameof(Audio.Loop)));

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Playback", EditorStyles.boldLabel);
        Actions("On Enter", nameof(Audio.StopOnEnter), nameof(Audio.PlayOnEnter));
        using (new EditorGUI.DisabledScope(!Field(nameof(Audio.PlayOnEnter)).boolValue))
            EditorGUILayout.PropertyField(Field(nameof(Audio.DelayInSeconds)), new GUIContent("Enter Delay (s)"));
        Actions("On Exit", nameof(Audio.StopOnExit), nameof(Audio.PlayOnExit));
        serializedObject.ApplyModifiedProperties();
    }

    private bool Policy(string key, string label)
    {
        var p = Field(key);
        EditorGUILayout.PropertyField(p, new GUIContent(label));
        return p.hasMultipleDifferentValues || p.enumValueIndex != (int)Audio.ApplySettings.NeverApply;
    }

    private void DrawRange(string key, string policy, float min, float max)
    {
        bool enabled = Policy(policy, "Apply " + key);
        using (new EditorGUI.DisabledScope(!enabled))
        {
            var p = Field(key);
            var limits = p.vector2Value;
            EditorGUI.BeginChangeCheck();
            limits = EditorGUILayout.Vector2Field(key + " (Min / Max)", limits);
            EditorGUILayout.MinMaxSlider(ref limits.x, ref limits.y, min, max);
            if (EditorGUI.EndChangeCheck())
                p.vector2Value = new Vector2(Mathf.Clamp(Mathf.Min(limits.x, limits.y), min, max),
                    Mathf.Clamp(Mathf.Max(limits.x, limits.y), min, max));
        }
    }

    private void Actions(string label, string stop, string play)
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.PrefixLabel(label);
            Toggle(stop, "Stop");
            Toggle(play, "Play");
        }
    }

    private void Toggle(string key, string label)
    {
        var field = Field(key);
        bool mixed = EditorGUI.showMixedValue;
        EditorGUI.showMixedValue = field.hasMultipleDifferentValues;
        EditorGUI.BeginChangeCheck();
        bool value = EditorGUILayout.ToggleLeft(label, field.boolValue, GUILayout.MinWidth(48));
        if (EditorGUI.EndChangeCheck()) field.boolValue = value;
        EditorGUI.showMixedValue = mixed;
    }

    private void DrawParameter()
    {
        var parameter = Field(nameof(Audio.ParameterName));
        EditorGUILayout.PropertyField(parameter);
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(AssetDatabase.GetAssetPath(target));
        if (!controller) return;
        var names = controller.parameters.Where(p => p.type == AnimatorControllerParameterType.Int)
            .Select(p => p.name).ToArray();
        if (names.Length == 0) return;
        int current = System.Array.IndexOf(names, parameter.stringValue);
        int next = EditorGUILayout.Popup("Controller Int", current, names);
        if (next >= 0 && next != current) parameter.stringValue = names[next];
    }
}
