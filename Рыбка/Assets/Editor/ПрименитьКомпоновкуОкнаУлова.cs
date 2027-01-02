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

        // Один общий контейнер для всех данных предмета.
        Transform dataRoot = НайтиДочерний(fishing, "Данные предмета");
        if (dataRoot == null)
            dataRoot = СоздатьКонтейнер("Данные предмета", fishing);

        НастроитьRect(dataRoot as RectTransform, Vector2.zero, new Vector2(820f, 780f));
        dataRoot.localScale = Vector3.one * 1.5f;

        Transform title = НайтиДочерний(fishing, "Название улова");
        Transform titlePanel = НайтиДочерний(title, "Panel");
        Transform titleFrame = НайтиДочернийПоНачалу(fishing, "Рамка (Название");

        Transform iconBackground = НайтиДочернийПоНачалу(fishing, "Фон иконки");
        Transform iconFrame = НайтиДочернийПоНачалу(fishing, "Рамка (Фон иконки");
        Transform icon = НайтиДочернийПоНачалу(fishing, "Иконка предмета");
        Transform iconContainer = НайтиДочерний(dataRoot, "Контейнер иконки");
        if (iconContainer == null)
            iconContainer = СоздатьКонтейнер("Контейнер иконки", dataRoot);

        Transform infoContainer = НайтиДочерний(fishing, "Контейнер информации");
        if (infoContainer == null)
            infoContainer = СоздатьКонтейнер("Контейнер информации", dataRoot);

        Transform rts = НайтиДочернийПоНачалу(fishing, "Панель редкости");
        Transform rtsFrame = НайтиДочернийПоНачалу(fishing, "Рамка (Панель редкости");
        Transform weight = НайтиДочерний(fishing, "Вес улова");

        Transform description = НайтиДочерний(fishing, "Описание улова");
        Transform descriptionPanel = НайтиДочерний(description, "Panel");
        Transform chart = НайтиДочерний(fishing, "График улова");

        // Все элементы, относящиеся к карточке предмета, становятся потомками одного root.
        ПереместитьВКонтейнер(title, dataRoot);
        ПереместитьВКонтейнер(titleFrame, dataRoot);
        ПереместитьВКонтейнер(iconContainer, dataRoot);
        ПереместитьВКонтейнер(infoContainer, dataRoot);
        ПереместитьВКонтейнер(description, dataRoot);

        ПереместитьВКонтейнер(iconBackground, iconContainer);
        ПереместитьВКонтейнер(iconFrame, iconContainer);
        ПереместитьВКонтейнер(icon, iconContainer);

        // РТС и её декоративная рамка находятся в одном Grid-контейнере.
        ПереместитьВКонтейнер(rts, infoContainer);
        ПереместитьВКонтейнер(weight, infoContainer);
        ПереместитьВКонтейнер(rtsFrame, rts);
        if (rtsFrame != null)
        {
            LayoutElement frameLayout = ПолучитьИлиДобавить<LayoutElement>(rtsFrame.gameObject);
            Undo.RecordObject(frameLayout, "Исключить рамку из Grid Layout");
            frameLayout.ignoreLayout = true;
            rtsFrame.SetAsFirstSibling();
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
            grid.cellSize = new Vector2(220f, 54f);
            grid.spacing = new Vector2(8f, 0f);
            grid.padding = new RectOffset(12, 12, 9, 9);
            grid.childAlignment = TextAnchor.MiddleCenter;
            grid.childControlWidth = false;
            grid.childControlHeight = false;
            grid.childForceExpandWidth = false;
            grid.childForceExpandHeight = false;
        }

        // Название: вверху карточки, ниже — иконка, характеристики и описание.
        НастроитьRect(title as RectTransform, new Vector2(0f, 310f), new Vector2(560f, 96f));
        НастроитьRect(titlePanel as RectTransform, Vector2.zero, new Vector2(560f, 96f));
        НастроитьRect(НайтиTMPRect(titlePanel), Vector2.zero, new Vector2(520f, 64f));
        НастроитьRect(titleFrame as RectTransform, new Vector2(0f, 310f), new Vector2(576f, 108f));
        Отключить<ContentSizeFitter>(title);
        Отключить<HorizontalLayoutGroup>(title);
        if (titleFrame != null) titleFrame.SetAsFirstSibling();

        НастроитьRect(iconContainer as RectTransform, new Vector2(0f, 120f), new Vector2(150f, 150f));
        НастроитьRect(iconBackground as RectTransform, Vector2.zero, new Vector2(140f, 140f));
        НастроитьRect(iconFrame as RectTransform, Vector2.zero, new Vector2(148f, 148f));
        НастроитьRect(icon as RectTransform, Vector2.zero, new Vector2(112f, 112f));
        if (iconBackground != null) iconBackground.SetAsFirstSibling();
        if (iconFrame != null) iconFrame.SetAsLastSibling();
        if (icon != null) icon.SetAsLastSibling();

        НастроитьRect(infoContainer as RectTransform, new Vector2(0f, -60f), new Vector2(780f, 190f));
        НастроитьRect(rts as RectTransform, new Vector2(0f, 48f), new Vector2(720f, 72f));
        НастроитьRect(rtsFrame as RectTransform, Vector2.zero, new Vector2(740f, 88f));
        НастроитьRect(weight as RectTransform, new Vector2(0f, -48f), new Vector2(360f, 72f));
        НастроитьRect(НайтиДочерний(weight, "Panel") as RectTransform,
            Vector2.zero, new Vector2(360f, 72f));
        НастроитьRect(НайтиДочерний(weight, "Рамка (5)") as RectTransform,
            Vector2.zero, new Vector2(372f, 84f));
        НастроитьRect(НайтиДочерний(weight, "Вес") as RectTransform,
            new Vector2(12f, 0f), new Vector2(270f, 52f));

        НастроитьRect(description as RectTransform, new Vector2(0f, -300f), new Vector2(760f, 200f));
        НастроитьRect(descriptionPanel as RectTransform, Vector2.zero, new Vector2(760f, 200f));
        НастроитьRect(НайтиTMPRect(descriptionPanel), new Vector2(0f, -8f), new Vector2(700f, 150f));
        Отключить<HorizontalLayoutGroup>(descriptionPanel);

        // График остаётся отдельным элементом и не входит в карточку данных предмета.
        НастроитьRect(chart as RectTransform, new Vector2(998.1639f, 463.15018f), new Vector2(600f, 500f));

        НастроитьИзображение(titlePanel);
        НастроитьИзображение(descriptionPanel);
        НастроитьИзображение(rts);
        НастроитьИзображение(НайтиДочерний(weight, "Panel"));
        НастроитьИзображение(НайтиДочерний(weight, "Рамка (5)"));

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        примененоВЭтойСессии = true;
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
