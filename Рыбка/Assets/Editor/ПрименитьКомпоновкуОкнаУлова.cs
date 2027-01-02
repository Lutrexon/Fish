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
    private static bool автоматическоеПрименениеЗапланировано;
    private const string КлючАвтоприменения = "Fish.CatchWindowLayout.Applied.";

    static ПрименитьКомпоновкуОкнаУлова()
    {
        EditorSceneManager.sceneOpened += ПриОткрытииСцены;
        EditorApplication.delayCall += ПрименитьКАктивнойСцене;
    }

    private static void ПриОткрытииСцены(Scene scene, OpenSceneMode mode)
    {
        if (автоматическоеПрименениеЗапланировано || !ПодходящаяСцена(scene))
            return;

        автоматическоеПрименениеЗапланировано = true;
        EditorApplication.delayCall += () =>
        {
            автоматическоеПрименениеЗапланировано = false;
            ПрименитьАвтоматическиОдинРаз(scene);
        };
    }

    private static void ПрименитьКАктивнойСцене()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (ПодходящаяСцена(scene))
            ПрименитьАвтоматическиОдинРаз(scene);
    }

    private static void ПрименитьАвтоматическиОдинРаз(Scene scene)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || !ПодходящаяСцена(scene))
            return;

        string key = КлючАвтоприменения + scene.path;
        if (EditorPrefs.GetBool(key, false))
            return;

        Применить(scene);
        EditorPrefs.SetBool(key, true);
        Debug.Log("Компоновка окна «Ваш улов» автоматически применена и сохранена в сцене в Edit Mode.");
    }

    [MenuItem("Fish/Применить компоновку окна улова")]
    private static void ПрименитьИзМеню()
    {
        Применить(SceneManager.GetActiveScene());
    }

    private static bool ПодходящаяСцена(Scene scene)
    {
        return scene.IsValid() && scene.isLoaded &&
            scene.path.EndsWith("/SampleScene.unity", StringComparison.OrdinalIgnoreCase);
    }

    private static void Применить(Scene scene)
    {
        if (!ПодходящаяСцена(scene))
            return;

        Transform fishing = НайтиВГлубину(scene, "Рыбалка");
        if (fishing == null)
            return;

        // Один общий контейнер для всех данных предмета.
        Transform dataRoot = НайтиДочерний(fishing, "Данные предмета");
        if (dataRoot == null)
        {
            dataRoot = СоздатьКонтейнер("Данные предмета", fishing);
            НастроитьRect(dataRoot as RectTransform, Vector2.zero, new Vector2(820f, 780f));
            dataRoot.localScale = Vector3.one * 1.5f;
        }

        Transform title = НайтиДочерний(fishing, "Название улова");
        Transform titlePanel = НайтиДочерний(title, "Panel");
        Transform titleFrame = НайтиДочернийПоНачалу(fishing, "Рамка (Название");

        Transform iconBackground = НайтиДочернийПоНачалу(fishing, "Фон иконки");
        Transform iconFrame = НайтиДочернийПоНачалу(fishing, "Рамка (Фон иконки");
        Transform icon = НайтиДочернийПоНачалу(fishing, "Иконка предмета");
        Transform mainContainer = НайтиДочерний(dataRoot, "Основная группа");
        if (mainContainer == null)
            mainContainer = СоздатьКонтейнер("Основная группа", dataRoot);

        Transform descriptionContainer = НайтиДочерний(dataRoot, "Контейнер описания");
        if (descriptionContainer == null)
            descriptionContainer = СоздатьКонтейнер("Контейнер описания", dataRoot);

        Transform iconContainer = НайтиДочерний(mainContainer, "Контейнер иконки");
        if (iconContainer == null)
            iconContainer = СоздатьКонтейнер("Контейнер иконки", mainContainer);

        Transform rts = НайтиДочернийПоНачалу(fishing, "Панель редкости");
        Transform rtsFrame = НайтиДочернийПоНачалу(fishing, "Рамка (Панель редкости");
        Transform weight = НайтиДочерний(fishing, "Вес улова");

        Transform description = НайтиДочерний(fishing, "Описание улова");
        Transform descriptionPanel = НайтиДочерний(description, "Panel");
        Transform descriptionFrame = НайтиДочерний(description, "Золотая рамка описания");
        Transform chart = НайтиДочерний(fishing, "График улова");

        // Основная группа и описание — два независимых контейнера внутри Данные предмета.
        ПереместитьВКонтейнер(mainContainer, dataRoot);
        ПереместитьВКонтейнер(descriptionContainer, dataRoot);
        ПереместитьВКонтейнер(title, mainContainer);
        ПереместитьВКонтейнер(iconContainer, mainContainer);
        ПереместитьВКонтейнер(rts, mainContainer);
        ПереместитьВКонтейнер(weight, mainContainer);
        ПереместитьВКонтейнер(description, descriptionContainer);

        ПереместитьВКонтейнер(iconBackground, iconContainer);
        ПереместитьВКонтейнер(iconFrame, iconContainer);
        ПереместитьВКонтейнер(icon, iconContainer);

        // РТС и её декоративная рамка находятся в одном Grid-контейнере.
        if (rtsFrame != null)
        {
            LayoutElement frameLayout = ПолучитьИлиДобавить<LayoutElement>(rtsFrame.gameObject);
            Undo.RecordObject(frameLayout, "Исключить рамку из Grid Layout");
            frameLayout.ignoreLayout = true;
        }

        GridLayoutGroup grid = ПолучитьИлиДобавить<GridLayoutGroup>(rts != null ? rts.gameObject : null);
        if (grid != null)
        {
            Undo.RecordObject(grid, "Настроить горизонтальную сетку редкости, цены и типа");
            grid.enabled = true;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            grid.cellSize = new Vector2(180f, 62f);
            grid.spacing = new Vector2(4f, 0f);
            grid.padding = new RectOffset(10, 10, 10, 10);
            grid.childAlignment = TextAnchor.MiddleCenter;
        }

        // Размеры фиксируются в сцене; расстояния рассчитывает компонент на Данные предмета.
        НастроитьRect(title as RectTransform, Vector2.zero, new Vector2(500f, 80f));
        НастроитьRect(titlePanel as RectTransform, Vector2.zero, new Vector2(500f, 80f));
        НастроитьRect(НайтиTMPRect(titlePanel), Vector2.zero, new Vector2(460f, 56f));
        НастроитьРамкуВнутриПанели(titleFrame as RectTransform, titlePanel as RectTransform, 10f);
        Отключить<ContentSizeFitter>(title);
        Отключить<HorizontalLayoutGroup>(title);

        НастроитьRect(iconContainer as RectTransform, Vector2.zero, new Vector2(150f, 150f));
        НастроитьRect(iconBackground as RectTransform, Vector2.zero, new Vector2(140f, 140f));
        НастроитьRect(iconFrame as RectTransform, Vector2.zero, new Vector2(148f / 0.59f, 148f / 0.59f));
        if (iconFrame != null) iconFrame.localScale = Vector3.one * 0.59f;
        НастроитьRect(icon as RectTransform, Vector2.zero, new Vector2(112f, 112f));
        if (iconBackground != null) iconBackground.SetAsFirstSibling();
        if (iconFrame != null) iconFrame.SetAsLastSibling();
        if (icon != null) icon.SetAsLastSibling();

        НастроитьRect(rts as RectTransform, Vector2.zero, new Vector2(600f, 82f));
        НастроитьРамкуВнутриПанели(rtsFrame as RectTransform, rts as RectTransform, 10f);

        НастроитьRect(weight as RectTransform, Vector2.zero, new Vector2(360f, 72f));
        Transform weightPanel = НайтиДочерний(weight, "Panel");
        Transform weightFrame = НайтиДочерний(weight, "Рамка (5)");
        НастроитьRect(weightPanel as RectTransform, Vector2.zero, new Vector2(340f, 58f));
        НастроитьРамкуВнутриПанели(weightFrame as RectTransform, weightPanel as RectTransform, 10f);
        НастроитьRect(НайтиДочерний(weight, "Вес") as RectTransform,
            new Vector2(12f, 0f), new Vector2(270f, 52f));

        НастроитьRect(description as RectTransform, Vector2.zero, new Vector2(760f, 200f));
        НастроитьRect(descriptionPanel as RectTransform, Vector2.zero, new Vector2(740f, 180f));
        НастроитьРамкуВнутриПанели(descriptionFrame as RectTransform, descriptionPanel as RectTransform, 10f);
        НастроитьRect(НайтиTMPRect(descriptionPanel), new Vector2(0f, -8f), new Vector2(680f, 136f));
        Отключить<HorizontalLayoutGroup>(descriptionPanel);

        КомпоновкаДанныхПредметаУлова layout = ПолучитьИлиДобавить<КомпоновкаДанныхПредметаУлова>(dataRoot.gameObject);
        if (layout != null)
        {
            SerializedObject so = new SerializedObject(layout);
            so.FindProperty("основнойКонтейнер").objectReferenceValue = mainContainer as RectTransform;
            so.FindProperty("контейнерОписания").objectReferenceValue = descriptionContainer as RectTransform;
            so.FindProperty("название").objectReferenceValue = title as RectTransform;
            so.FindProperty("иконка").objectReferenceValue = iconContainer as RectTransform;
            so.FindProperty("панельХарактеристик").objectReferenceValue = rts as RectTransform;
            so.FindProperty("вес").objectReferenceValue = weight as RectTransform;
            so.FindProperty("описание").objectReferenceValue = description as RectTransform;
            so.ApplyModifiedPropertiesWithoutUndo();
            layout.ПрименитьКомпоновку();
            EditorUtility.SetDirty(layout);
        }

        // График остаётся отдельным элементом и не входит в карточку данных предмета.
        НастроитьRect(chart as RectTransform, new Vector2(998.1639f, 463.15018f), new Vector2(600f, 500f));

        НастроитьИзображение(titlePanel);
        НастроитьИзображение(descriptionPanel);
        НастроитьИзображение(descriptionFrame);
        НастроитьИзображение(rts);
        НастроитьИзображение(НайтиДочерний(weight, "Panel"));
        НастроитьИзображение(НайтиДочерний(weight, "Рамка (5)"));

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Окно «Ваш улов»: единый контейнер данных, Grid Layout Group (3 колонки) и масштаб 1.5 применены в Edit Mode.");
    }

    private static Transform СоздатьКонтейнер(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, "Создать контейнер окна улова");
        go.layer = 5;
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    private static T ПолучитьИлиДобавить<T>(GameObject target) where T : Component
    {
        if (target == null) return null;
        T component = target.GetComponent<T>();
        if (component == null)
        {
            component = Undo.AddComponent<T>(target);
        }
        return component;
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
        {
            if (child.name == name) return child;
            Transform nested = НайтиДочерний(child, name);
            if (nested != null) return nested;
        }
        return null;
    }

    private static Transform НайтиДочернийПоНачалу(Transform parent, string prefix)
    {
        if (parent == null) return null;
        foreach (Transform child in parent)
        {
            if (child.name.StartsWith(prefix, StringComparison.Ordinal)) return child;
            Transform nested = НайтиДочернийПоНачалу(child, prefix);
            if (nested != null) return nested;
        }
        return null;
    }

    private static void ПереместитьВКонтейнер(Transform child, Transform parent)
    {
        if (child == null || parent == null) return;
        Undo.RecordObject(child, "Переместить элемент окна улова");
        child.SetParent(parent, false);
    }

    private static void НастроитьРамкуВнутриПанели(RectTransform frame, RectTransform panel, float выступ)
    {
        if (frame == null || panel == null) return;
        Undo.RecordObject(frame, "Поместить рамку поверх панели и совместить контуры");
        frame.SetParent(panel, false);
        frame.anchorMin = Vector2.zero;
        frame.anchorMax = Vector2.one;
        frame.pivot = new Vector2(0.5f, 0.5f);
        frame.anchoredPosition = Vector2.zero;
        Vector2 расширение = panel.rect.size * ((1f / 0.59f - 1f) * 0.5f) +
            Vector2.one * (выступ / 0.59f);
        frame.offsetMin = -расширение;
        frame.offsetMax = расширение;
        frame.localScale = Vector3.one * 0.59f;
        frame.localRotation = Quaternion.identity;
        frame.SetAsLastSibling();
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
