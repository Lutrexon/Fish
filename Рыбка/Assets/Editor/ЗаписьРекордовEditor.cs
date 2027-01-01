using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[CustomEditor(typeof(ЗаписьРекордов))]
public class ЗаписьРекордовEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.Space(10);
        EditorGUILayout.HelpBox(
            "Создаёт шапку, вкладки, область карточек, полосу прокрутки и футер непосредственно в открытой сцене. После создания размеры и расположение можно менять через RectTransform.",
            MessageType.Info);

        ЗаписьРекордов журнал = (ЗаписьРекордов)target;
        using (new EditorGUI.DisabledScope(Application.isPlaying))
        {
            if (GUILayout.Button("Создать окно журнала в Edit Mode", GUILayout.Height(32)))
            {
                if (журнал.transform == null) return;

                Object корень = ЖурналКорень(журнал);
                Undo.RegisterFullObjectHierarchyUndo(
                    корень, "Создать окно журнала улова");

                журнал.СоздатьИнтерфейсВРедакторе();

                EditorUtility.SetDirty(журнал);
                EditorUtility.SetDirty(корень);
                if (журнал.gameObject.scene.IsValid())
                    EditorSceneManager.MarkSceneDirty(журнал.gameObject.scene);

                SceneView.RepaintAll();
            }
        }
    }

    private static Object ЖурналКорень(ЗаписьРекордов журнал)
    {
        if (журнал == null || журнал.контейнерСлотов == null ||
            журнал.контейнерСлотов.parent == null ||
            журнал.контейнерСлотов.parent.parent == null)
            return журнал;
        return журнал.контейнерСлотов.parent.parent.gameObject;
    }
}
