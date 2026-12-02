using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(RigidbodyConstraints))]
public class RigidbodyConstraintsDrawer : PropertyDrawer
{
    private static readonly string[] Options =
    {
        "Freeze Position X",
        "Freeze Position Y",
        "Freeze Position Z",
        "Freeze Rotation X",
        "Freeze Rotation Y",
        "Freeze Rotation Z"
    };

    public override void OnGUI(
        Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);

        bool previousMixedValue = EditorGUI.showMixedValue;
        EditorGUI.showMixedValue = property.hasMultipleDifferentValues;

        // RigidbodyConstraints 的六个位从第 1 位开始，数值为 2～64。
        // MaskField 的选项则从第 0 位开始，数值为 1～32。
        int mask = property.intValue >> 1;

        EditorGUI.BeginChangeCheck();
        mask = EditorGUI.MaskField(position, label, mask, Options);

        if (EditorGUI.EndChangeCheck())
        {
            property.intValue =
                (mask << 1) & (int)RigidbodyConstraints.FreezeAll;
        }

        EditorGUI.showMixedValue = previousMixedValue;
        EditorGUI.EndProperty();
    }
}