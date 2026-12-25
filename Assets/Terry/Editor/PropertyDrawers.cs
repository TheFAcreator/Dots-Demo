using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(HideIfAttribute))]
public class HideIfDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        HideIfAttribute hide = (HideIfAttribute)attribute;

        SerializedProperty condition = property.serializedObject.FindProperty(property.propertyPath.Replace(property.name, hide.boolName));

        if (condition.boolValue == hide.value)
            return;

        EditorGUI.PropertyField(position, property, label);
    }

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        HideIfAttribute hide = (HideIfAttribute)attribute;

        SerializedProperty condition = property.serializedObject.FindProperty(property.propertyPath.Replace(property.name, hide.boolName));

        if (condition.boolValue == hide.value)
            return 0;

        return EditorGUIUtility.singleLineHeight;
    }
}

[CustomPropertyDrawer(typeof(ReadOnlyIfAttribute))]
public class ReadOnlyDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        ReadOnlyIfAttribute readOnly = (ReadOnlyIfAttribute)attribute;
        SerializedProperty condition = property.serializedObject.FindProperty(property.propertyPath.Replace(property.name, readOnly.name));

        bool previousGuiState = GUI.enabled;

        if ((readOnly.value == null && condition.boxedValue == null) ||
            readOnly.equals == condition.boxedValue.ToString().Equals(readOnly.value?.ToString()))
        {
            GUI.enabled = false;
        }

        EditorGUI.PropertyField(position, property, label, true);

        GUI.enabled = previousGuiState;
    }

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        return EditorGUI.GetPropertyHeight(property, label, true);
    }
}