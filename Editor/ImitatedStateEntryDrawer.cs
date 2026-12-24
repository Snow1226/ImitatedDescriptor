#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(ImitatedAvatarParameterDriver.Parameter))]
[CustomPropertyDrawer(typeof(ImitatedAnimatorFaceTrackingBlendshapesSet.BlendSet))]
public sealed class ImitatedStateEntryDrawer : PropertyDrawer
{
    private static IEnumerable<string> Fields(SerializedProperty entry)
    {
        yield return "type";
        int type = entry.FindPropertyRelative("type").enumValueIndex;
        bool face = entry.FindPropertyRelative("blendshapesSetName") != null;
        yield return face ? "blendshapesSetName" : "name";
        if (face && type == 0) yield return "weight";
        else if (!face && type < 2) yield return "value";
        else if (!face && type == 2)
        {
            yield return "valueMin";
            yield return "valueMax";
            yield return "chance";
            yield return "preventRepeats";
        }
        else
        {
            yield return face ? "sourceParameter" : "source";
            yield return "convertRange";
            if (entry.FindPropertyRelative("convertRange").boolValue)
            {
                yield return "sourceMin";
                yield return "sourceMax";
                yield return "destMin";
                yield return "destMax";
            }
        }
        if (face) yield return "lerpSpeed";
    }

    private static float Step => EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        float height = 0;
        foreach (var field in Fields(property)) height += Step;
        return height;
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);
        position.height = EditorGUIUtility.singleLineHeight;
        foreach (var field in Fields(property))
        {
            var child = property.FindPropertyRelative(field);
            string caption = field == "chance" ? "Chance (Bool)" :
                field == "preventRepeats" ? "Prevent Repeats (Int)" : child.displayName;
            EditorGUI.PropertyField(position, child, new GUIContent(caption));
            position.y += Step;
        }
        EditorGUI.EndProperty();
    }
}
#endif
