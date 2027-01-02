#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

[InitializeOnLoad]
public static class ПрименитьКомпоновкуОкнаУлова
{
    private static bool примененоВЭтойСессии;

    static ПрименитьКомпоновкуОкнаУлова()
    {
        EditorSceneManager.sceneOpened += ПриОткрытииСцены;
        EditorApplication.delayCall += ПрименитьКАктивнойСцене;
    }

    private static void ПриОткрытииСцены(Scene scene, OpenSceneMode mode)
    {
        if (ПодходящаяСцена(scene))
            EditorApplication.delayCall += () => Применить(scene);
    }

    [MenuItem("Fish/Применить компоновку окна улова")]
    private static void ПрименитьИзМеню()
    {
        примененоВЭтойСессии = false;
        Применить(SceneManager.GetActiveScene());
    }

    private static void ПрименитьКАктивнойСцене()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (ПодходящаяСцена(scene))
            Применить(scene);
    }

    private static bool ПодходящаяСцена(Scene scene)
    {
        return scene.IsValid() && scene.isLoaded &&
            scene.path.EndsWith("/SampleScene.unity", StringComparison.OrdinalIgnoreCase);
    }

    private static void Применить(Scene scene)
    {
        if (примененоВЭтойСессии || !ПодходящаяСцена(scene))
            return;

        Transform fishing = НайтиВГлубину(scene, "Рыбалка");
        if (fishing == null)
            return;

        Transform container = НайтиДочерний(fishing, "Контейнер информации");
        if (container == null)
        {
            GameObject go = new GameObject("Контейнер информации", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, "Создать контейнер информации улова");
            go.layer = 5;
            go.transform.SetParent(fishing, false);
            container = go.transform;
        }

        RectTransform containerRect = container as RectTransform;
        НастроитьRect(containerRect, new Vector2(0f, 260f), new Vector2(780f, 190f));

        Transform rts = НайтиДочернийПоНачалу(fishing, "Панель редкости");
        Transform rtsFrame = НайтиДочернийПоНачалу(fishing, "Рамка (Панель редкости");
        Transform weight = НайтиДочерний(fishing, "Вес улова");

        ПереместитьВКонтейнер(rts, container);
        ПереместитьВКонтейнер(rtsFrame, container);
        ПереместитьВКонтейнер(weight, container);

        НастроитьRect(rts as RectTransform, new Vector2(0f, 48f), new Vector2(720f, 72f));
        НастроитьRect(rtsFrame as RectTransform, new Vector2(0f, 48f), new Vector2(740f, 88f));

        НастроитьRect(НайтиДочерний(rts, "Редкость") as RectTransform,
            new Vector2(-235f, 0f), new Vector2(220f, 54f));
        НастроитьRect(НайтиДочерний(rts, "Стоимость") as RectTransform,
            Vector2.zero, new Vector2(220f, 54f));
        НастроитьRect(НайтиДочерний(rts, "Тип") as RectTransform,
            new Vector2(235f, 0f), new Vector2(220f, 54f));

        НастроитьRect(weight as RectTransform, new Vector2(0f, -48f), new Vector2(360f, 72f));
        НастроитьRect(НайтиДочерний(weight, "Panel") as RectTransform,
            Vector2.zero, new Vector2(360f, 72f));
        НастроитьRect(НайтиДочерний(weight, "Рамка (5)") as RectTransform,
            Vector2.zero, new Vector2(372f, 84f));
        НастроитьRect(НайтиДочерний(weight, "Вес") as RectTransform,
            new Vector2(12f, 0f), new Vector2(270f, 52f));

        Transform title = НайтиДочерний(fishing, "Название улова");
        Transform titlePanel = НайтиДочерний(title, "Panel");
        Transform titleFrame = НайтиДочерний(fishing, "Рамка (Название улова)");
        НастроитьRect(title as RectTransform, new Vector2(-3.4f, 700f), new Vector2(560f, 96f));
        НастроитьRect(titlePanel as RectTransform, Vector2.zero, new Vector2(560f, 96f));
        НастроитьRect(НайтиTMPRect(titlePanel), Vector2.zero, new Vector2(520f, 64f));
        НастроитьRect(titleFrame as RectTransform, new Vector2(0f, 700f), new Vector2(576f, 108f));
        Отключить<ContentSizeFitter>(title);
        Отключить<HorizontalLayoutGroup>(title);

        Transform iconBackground = НайтиДочернийПоНачалу(fishing, "Фон иконки");
        Transform iconFrame = НайтиДочернийПоНачалу(fishing, "Рамка (Фон иконки");
        Transform icon = НайтиДочернийПоНачалу(fishing, "Иконка предмета");
        НастроитьRect(iconBackground as RectTransform, new Vector2(0f, 490f), new Vector2(140f, 140f));
        НастроитьRect(iconFrame as RectTransform, new Vector2(0f, 490f), new Vector2(140f, 140f));
        НастроитьRect(icon as RectTransform, new Vector2(0f, 490f), new Vector2(112f, 112f));

        Transform description = НайтиДочерний(fishing, "Описание улова");
        Transform descriptionPanel = НайтиДочерний(description, "Panel");
        НастроитьRect(description as RectTransform, new Vector2(0f, -160f), new Vector2(760f, 240f));
        НастроитьRect(descriptionPanel as RectTransform, Vector2.zero, new Vector2(760f, 240f));
        НастроитьRect(НайтиTMPRect(descriptionPanel), new Vector2(0f, -8f), new Vector2(700f, 190f));
        Отключить<HorizontalLayoutGroup>(descriptionPanel);

        Transform chart = НайтиДочерний(fishing, "График улова");
        НастроитьRect(chart as RectTransform, new Vector2(998.1639f, 463.15018f), new Vector2(600f, 500f));

        НастроитьИзображение(titlePanel);
        НастроитьИзображение(descriptionPanel);
        НастроитьИзображение(rts);
        НастроитьИзображение(НайтиДочерний(weight, "Panel"));
        НастроитьИзображение(НайтиДочерний(weight, "Рамка (5)"));

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        примененоВЭтойСессии = true;
        Debug.Log("Окно «Ваш улов»: контейнер и размеры панелей применены в SampleScene (Edit Mode).");
    }

    private static RectTransform НайтиTMPRect(Transform parent)
    {
        if (parent == null) return null;
        TMP_Text text = parent.GetComponentInChildren<TMP_Text>(true);
        return text != null ? text.rectTransform : null;
    }

    private static Transform НайтиВГлубину(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform found = НайтиДочерний(root.transform, name);
            if (found != null) return found;
            foreach (Transform child in root.transform)
            {
                found = НайтиВГлубину(child, name);
                if (found != null) return found;
            }
        }
        return null;
    }

    private static Transform НайтиВГлубину(Transform parent, string name)
    {
        if (parent.name == name) return parent;
        foreach (Transform child in parent)
        {
            Transform found = НайтиВГлубину(child, name);
            if (found != null) return found;
        }
        return null;
    }

    private static Transform НайтиДочерний(Transform parent, string name)
    {
        if (parent == null) return null;
        foreach (Transform child in parent)
            if (child.name == name) return child;
        return null;
    }

    private static Transform НайтиДочернийПоНачалу(Transform parent, string prefix)
    {
        if (parent == null) return null;
        foreach (Transform child in parent)
            if (child.name.StartsWith(prefix, StringComparison.Ordinal)) return child;
        return null;
    }

    private static void ПереместитьВКонтейнер(Transform child, Transform parent)
    {
        if (child == null || parent == null) return;
        Undo.RecordObject(child, "Переместить элемент окна улова");
        child.SetParent(parent, false);
    }

    private static void НастроитьRect(RectTransform rect, Vector2 position, Vector2 size)
    {
        if (rect == null) return;
        Undo.RecordObject(rect, "Настроить компоновку окна улова");
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
    }

    private static void Отключить<T>(Transform target) where T : Behaviour
    {
        if (target == null) return;
        T component = target.GetComponent<T>();
        if (component != null && component.enabled)
        {
            Undo.RecordObject(component, "Отключить конфликтующую авторазметку");
            component.enabled = false;
        }
    }

    private static void НастроитьИзображение(Transform target)
    {
        if (target == null) return;
        Image image = target.GetComponent<Image>();
        if (image != null)
        {
            Undo.RecordObject(image, "Настроить фон окна улова");
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;
        }
    }
}
#endif
