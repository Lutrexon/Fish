#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class ПрименитьКомпоновкуОкнаУлова
{
    private const string КлючАвтоприменения = "Fish.CatchWindowLayout.WindowSizesOnly.v2";

    static ПрименитьКомпоновкуОкнаУлова()
    {
        EditorSceneManager.sceneOpened += ПриОткрытииСцены;
        EditorApplication.delayCall += ПрименитьКАктивнойСцене;
    }

    private static void ПриОткрытииСцены(Scene scene, OpenSceneMode mode)
    {
        EditorApplication.delayCall += () => ПрименитьАвтоматическиОдинРаз(scene);
    }

    private static void ПрименитьКАктивнойСцене()
    {
        ПрименитьАвтоматическиОдинРаз(SceneManager.GetActiveScene());
    }

    private static void ПрименитьАвтоматическиОдинРаз(Scene scene)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || !ПодходящаяСцена(scene))
            return;

        string key = КлючАвтоприменения + scene.path;
        if (EditorPrefs.GetBool(key, false))
            return;

        if (ПрименитьТолькоРазмерыОкон(scene))
        {
            EditorPrefs.SetBool(key, true);
            Debug.Log("Окна названия и описания предмета обновлены в Edit Mode. Остальные элементы карточки не изменялись.");
        }
    }

    [MenuItem("Fish/Обновить размеры окон названия и описания")]
    private static void ПрименитьИзМеню()
    {
        ПрименитьТолькоРазмерыОкон(SceneManager.GetActiveScene());
    }

    private static bool ПодходящаяСцена(Scene scene)
    {
        return scene.IsValid() && scene.isLoaded &&
            scene.path.EndsWith("/SampleScene.unity", StringComparison.OrdinalIgnoreCase);
    }

    private static bool ПрименитьТолькоРазмерыОкон(Scene scene)
    {
        if (!ПодходящаяСцена(scene))
            return false;

        GameObject[] roots = scene.GetRootGameObjects();
        КомпоновкаДанныхПредметаУлова layout = null;

        foreach (GameObject root in roots)
        {
            layout = root.GetComponentInChildren<КомпоновкаДанныхПредметаУлова>(true);
            if (layout != null)
                break;
        }

        if (layout == null)
        {
            Debug.LogWarning("Не найден компонент КомпоновкаДанныхПредметаУлова на объекте «Данные предмета».");
            return false;
        }

        Undo.RecordObject(layout, "Изменить размеры окон названия и описания");
        layout.ПрименитьРазмерыОкон();
        EditorUtility.SetDirty(layout);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return true;
    }
}
#endif
