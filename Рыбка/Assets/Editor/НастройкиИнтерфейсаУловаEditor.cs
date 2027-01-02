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
            foreach (Object obj in targets)
            {
                НастройкиИнтерфейсаУлова settings = obj as НастройкиИнтерфейсаУлова;
                if (settings == null) continue;
                RectTransform[] transforms = settings.GetComponentsInChildren<RectTransform>(true);
                if (transforms.Length > 0)
                    Undo.RecordObjects(transforms, "Изменить интерфейс улова");
            }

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
                if (settings == null) continue;
                RectTransform[] transforms = settings.GetComponentsInChildren<RectTransform>(true);
                if (transforms.Length > 0)
                    Undo.RecordObjects(transforms, "Применить настройки интерфейса улова");
                settings.ПрименитьНастройки();
            }
        }
    }
}
#endif
