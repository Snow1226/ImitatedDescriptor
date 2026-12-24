using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ImitatedSpatialAudioSource)), CanEditMultipleObjects]
public sealed class ImitatedSpatialAudioSourceEditor : Editor
{
    private bool advanced;

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("Gain"));
        var enabled = serializedObject.FindProperty("EnableSpatialization");
        var custom = serializedObject.FindProperty("UseAudioSourceVolumeCurve");
        bool useSource = !enabled.hasMultipleDifferentValues && !enabled.boolValue;
        bool keepCurve = !custom.hasMultipleDifferentValues && custom.boolValue;
        using (new EditorGUI.DisabledScope(useSource || keepCurve))
            EditorGUILayout.PropertyField(serializedObject.FindProperty("Far"));

        advanced = EditorGUILayout.Foldout(advanced, "Advanced Options", true);
        if (advanced)
        {
            using (new EditorGUI.IndentLevelScope())
            {
                using (new EditorGUI.DisabledScope(useSource || keepCurve))
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("Near"));
                using (new EditorGUI.DisabledScope(useSource))
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("VolumetricRadius"));
                EditorGUILayout.PropertyField(enabled);
                if (!useSource)
                    EditorGUILayout.PropertyField(custom, new GUIContent("Use AudioSource Volume Curve"));
            }
        }
        if (serializedObject.ApplyModifiedProperties() && Application.isPlaying)
            foreach (ImitatedSpatialAudioSource item in targets)
                if (item.isActiveAndEnabled) item.ApplySettings();

        var audio = (ImitatedSpatialAudioSource)target;
        if (!useSource && !keepCurve && (audio.Near >= audio.Far || audio.VolumetricRadius >= audio.Far))
            EditorGUILayout.HelpBox("Near と Volumetric Radius は Far 未満に設定してください。再生時に範囲内に制限します。", MessageType.Warning);
    }
}
