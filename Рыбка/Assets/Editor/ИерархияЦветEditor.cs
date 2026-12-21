using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class ИерархияЦветEditor
{
    static ИерархияЦветEditor()
    {
        EditorApplication.hierarchyWindowItemOnGUI += OnHierarchyGUI;
    }

    static void OnHierarchyGUI(int instanceID, Rect rect)
    {
        GameObject obj = EditorUtility.InstanceIDToObject(instanceID) as GameObject;
        if (obj == null) return;

        ИеархияЦвет цвет = obj.GetComponent<ИеархияЦвет>();
        if (цвет == null) return;

        // фон
        EditorGUI.DrawRect(rect, цвет.фон);

        // текст
        EditorGUI.LabelField(
            rect,
            obj.name,
            new GUIStyle()
            {
                normal = new GUIStyleState()
                {
                    textColor = цвет.текст
                },
                fontStyle = цвет.жирный ? FontStyle.Bold : FontStyle.Normal
            }
        );
    }
}