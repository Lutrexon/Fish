#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(НастройкаОтступовДанныхПредметаУлова))]
public sealed class НастройкаОтступовДанныхПредметаУловаEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUI.BeginChangeCheck();
        DrawPropertiesExcluding(serializedObject, "m_Script");
        bool changed = EditorGUI.EndChangeCheck();

        if (!changed)
        {
            serializedObject.ApplyModifiedProperties();
            return;
        }

        // Record исходные Transform до применения новых значений отступов.
        // Ctrl+Z возвращает и значения, и позиции пяти элементов.
        string[] names = { "название", "иконка", "ртс", "вес", "описание" };
        System.Collections.Generic.List<Object> undoObjects = new System.Collections.Generic.List<Object>();
        foreach (string name in names)
        {
            SerializedProperty property = serializedObject.FindProperty(name);
            if (property != null && property.objectReferenceValue != null)
                undoObjects.Add(property.objectReferenceValue);
        }

        if (undoObjects.Count > 0)
            Undo.RecordObjects(undoObjects.ToArray(), "Изменить отступы карточки улова");

        serializedObject.ApplyModifiedProperties();

        foreach (Object obj in targets)
        {
            НастройкаОтступовДанныхПредметаУлова component =
                obj as НастройкаОтступовДанныхПредметаУлова;
            if (component != null)
                component.ПрименитьОтступы();
        }
    }
}
#endif
