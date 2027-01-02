#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(НастройкиИнтерфейсаУлова))]
[CanEditMultipleObjects]
public sealed class НастройкиИнтерфейсаУловаEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUI.BeginChangeCheck();
        DrawPropertiesExcluding(serializedObject, "m_Script");
        bool changed = EditorGUI.EndChangeCheck();

        if (changed)
        {
            List<Object> undoObjects = new List<Object>();
            string[] fields =
            {
                "основнойКонтейнер", "контейнерОписания", "название", "иконка",
                "панельХарактеристик", "вес", "описание", "вашУлов",
                "рамкаНазвания", "рамкаИконки", "рамкаРТС", "рамкаВеса",
                "рамкаОписания", "панельНазвания", "панельИконки", "панельВеса",
                "панельОписания"
            };

            foreach (string field in fields)
            {
                SerializedProperty property = serializedObject.FindProperty(field);
                if (property != null && property.objectReferenceValue != null)
                    undoObjects.Add(property.objectReferenceValue);
            }
            if (undoObjects.Count > 0)
                Undo.RecordObjects(undoObjects.ToArray(), "Изменить интерфейс улова");

            serializedObject.ApplyModifiedProperties();
            foreach (Object obj in targets)
            {
                НастройкиИнтерфейсаУлова settings = obj as НастройкиИнтерфейсаУлова;
                if (settings != null) settings.ПрименитьНастройки();
            }
        }
        else
        {
            serializedObject.ApplyModifiedProperties();
        }

        EditorGUILayout.Space();
        if (GUILayout.Button("Применить настройки интерфейса улова"))
        {
            foreach (Object obj in targets)
            {
                НастройкиИнтерфейсаУлова settings = obj as НастройкиИнтерфейсаУлова;
                if (settings != null) settings.ПрименитьНастройки();
            }
        }
    }
}
#endif
