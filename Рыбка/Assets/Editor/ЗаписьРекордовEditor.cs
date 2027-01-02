using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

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

[InitializeOnLoad]
internal static class ЗаписьРекордовАвтосборкаВРедакторе
{
    static ЗаписьРекордовАвтосборкаВРедакторе()
    {
        EditorSceneManager.sceneOpened += ПриОткрытииСцены;
        EditorApplication.delayCall += СобратьВОткрытыхСценах;
    }

    private static void ПриОткрытииСцены(Scene scene, OpenSceneMode mode)
    {
        СобратьВОднойСцене(scene);
    }

    private static void СобратьВОткрытыхСценах()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        for (int i = 0; i < SceneManager.sceneCount; i++)
            СобратьВОднойСцене(SceneManager.GetSceneAt(i));
    }

    private static void СобратьВОднойСцене(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded ||
            EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            ЗаписьРекордов[] журналы =
                root.GetComponentsInChildren<ЗаписьРекордов>(true);

            foreach (ЗаписьРекордов журнал in журналы)
            {
                if (журнал == null)
                    continue;

                // Подключаем новые контейнеры на тот же объект, не трогая старые поля.
                bool добавленыКомпоненты = false;
                if (журнал.GetComponent<ХранилищеРекордов>() == null)
                {
                    Undo.AddComponent<ХранилищеРекордов>(журнал.gameObject);
                    добавленыКомпоненты = true;
                }
                if (журнал.GetComponent<ИнтерфейсЖурналаРекордов>() == null)
                {
                    Undo.AddComponent<ИнтерфейсЖурналаРекордов>(журнал.gameObject);
                    добавленыКомпоненты = true;
                }
                if (добавленыКомпоненты)
                {
                    EditorUtility.SetDirty(журнал.gameObject);
                    EditorSceneManager.MarkSceneDirty(scene);
                }

                if (журнал.контейнерСлотов == null ||
                    журнал.контейнерСлотов.parent == null ||
                    журнал.контейнерСлотов.parent.parent == null)
                    continue;

                Transform корень = журнал.контейнерСлотов.parent.parent;

                // Метод идемпотентен: при каждом открытии сцены он не перестраивает
                // уже существующую шапку, а чинит RectTransform/Mask и обновляет preview.
                журнал.СоздатьИнтерфейсВРедакторе();
                EditorUtility.SetDirty(журнал);
                EditorUtility.SetDirty(корень.gameObject);
                EditorSceneManager.MarkSceneDirty(scene);
            }
        }
    }
}
