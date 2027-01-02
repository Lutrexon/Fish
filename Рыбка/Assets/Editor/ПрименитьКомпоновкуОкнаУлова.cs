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
        НастройкиРазмеровОконУлова settings = null;

        foreach (GameObject root in roots)
        {
            settings = root.GetComponentInChildren<НастройкиРазмеровОконУлова>(true);
            if (settings != null)
                break;
        }

        if (settings == null)
        {
            Debug.LogWarning("Не найден компонент НастройкиРазмеровОконУлова на объекте «Данные предмета».");
            return false;
        }

        Undo.RecordObject(settings, "Изменить размеры окон названия и описания");
        settings.ПрименитьНастройки();
        EditorUtility.SetDirty(settings);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return true;
    }
}
#endif
