#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Одноразовая настройка размеров центральной карточки и читаемости TMP.
/// Не меняет цвета, внешний вид графика или глобальные Canvas Scaler.
/// Размеры окон названия и описания принадлежат компоненту
/// НастройкиРазмеровОконУлова и НастройкиИнтерфейсаУлова на объекте «Данные предмета».
/// </summary>
[InitializeOnLoad]
public static class ПрименитьЭталонРазмеровОкнаУлова
{
    private const string Ключ = "Fish.CatchWindow.ReferenceLayout.v12";

    static ПрименитьЭталонРазмеровОкнаУлова()
    {
        EditorSceneManager.sceneOpened += ПриОткрытииСцены;
        EditorApplication.delayCall += ПрименитьКАктивнойСцене;
    }

    private static void ПриОткрытииСцены(Scene scene, OpenSceneMode mode)
    {
        EditorApplication.delayCall += () => ПрименитьОдинРаз(scene);
    }

    private static void ПрименитьКАктивнойСцене()
    {
        ПрименитьОдинРаз(SceneManager.GetActiveScene());
    }

    private static void ПрименитьОдинРаз(Scene scene)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || !ПодходящаяСцена(scene))
            return;

        string key = Ключ + scene.path;
        if (EditorPrefs.GetBool(key, false))
            return;

        if (Применить(scene))
        {
            EditorPrefs.SetBool(key, true);
            Debug.Log("Эталонные размеры центральной карточки улова применены и сохранены в Edit Mode.");
        }
    }

    [MenuItem("Fish/Применить эталонные размеры карточки улова")]
    private static void ПрименитьИзМеню()
    {
        Применить(SceneManager.GetActiveScene());
    }

    private static bool ПодходящаяСцена(Scene scene)
    {
        return scene.IsValid() && scene.isLoaded &&
            scene.path.EndsWith("/SampleScene.unity", StringComparison.OrdinalIgnoreCase);
    }

    private static bool Применить(Scene scene)
    {
        if (!ПодходящаяСцена(scene))
            return false;

        Transform fishing = Найти(scene, "Рыбалка");
        if (fishing == null)
            return false;

        Transform dataRoot = Найти(fishing, "Данные предмета");
        Transform main = Найти(dataRoot, "Основная группа");
        Transform descriptionContainer = Найти(dataRoot, "Контейнер описания");
        Transform title = Найти(fishing, "Название улова");
        Transform catchHeading = НайтиПоНачалу(fishing, "Ваш улов надпись");
        Transform titlePanel = Найти(title, "Panel");
        Transform titleFrame = НайтиПоНачалу(title, "Рамка (Название");
        Transform icon = Найти(main, "Контейнер иконки");
        Transform iconBackground = НайтиПоНачалу(icon, "Фон иконки");
        Transform iconFrame = НайтиПоНачалу(icon, "Рамка (Фон иконки");
        Transform iconImage = НайтиПоНачалу(icon, "Иконка предмета");
        Transform rts = НайтиПоНачалу(fishing, "Панель редкости");
        Transform rtsFrame = НайтиПоНачалу(rts, "Рамка (Панель редкости");
        Transform weight = Найти(fishing, "Вес улова");
        Transform weightPanel = Найти(weight, "Panel");
        Transform weightText = Найти(weight, "Вес");
        Transform weightFrame = Найти(weight, "Рамка (5)");
        Transform description = Найти(fishing, "Описание улова");
        Transform descriptionPanel = Найти(description, "Panel");
        Transform descriptionFrame = Найти(description, "Золотая рамка описания");

        if (dataRoot == null || main == null || title == null || titlePanel == null ||
            icon == null || rts == null || weight == null || description == null ||
            descriptionPanel == null)
            return false;

        // ContentSizeFitter у корня описания схлопывал высоту после исключения рамки из LayoutGroup.
        ContentSizeFitter descriptionFitter = description.GetComponent<ContentSizeFitter>();
        if (descriptionFitter != null)
        {
            Undo.RecordObject(descriptionFitter, "Отключить схлопывание окна описания");
            descriptionFitter.enabled = false;
        }

        Undo.RecordObject(main, "Компоновка центральной колонки улова");
        НастроитьКонтейнер(main as RectTransform, new Vector2(820f, 340f), new Vector2(0f, 350f), new Vector2(0.5f, 1f));
        НастроитьПозицию(title as RectTransform, new Vector2(0f, -29f));
        НастроитьПозицию(icon as RectTransform, new Vector2(0f, -110f));
        НастроитьПозицию(rts as RectTransform, new Vector2(0f, -190f));
        НастроитьПозицию(weight as RectTransform, new Vector2(0f, -254f));
        НастроитьЦентрирование(titlePanel as RectTransform);
        НастроитьЦентрирование(descriptionPanel as RectTransform);
        if (descriptionContainer != null)
            НастроитьПозицию(descriptionContainer as RectTransform, new Vector2(0f, 59f));

        // Слот предмета: около 72 px на экране при Reference Resolution 1920x1080.
        НастроитьРазмер(icon as RectTransform, new Vector2(80f, 80f));
        НастроитьСлотИконки(icon as RectTransform, iconFrame as RectTransform,
            iconBackground as RectTransform, iconImage as RectTransform);
        НастроитьРамку(rtsFrame as RectTransform, new Vector2(406f, 58f));
        if (rtsFrame != null)
        {
            if (rtsFrame.parent != rts) rtsFrame.SetParent(rts, false);
            НастроитьРастягиваемыйСлой(rtsFrame as RectTransform, 0f);
            ИсключитьИзАвторазметки(rtsFrame);
            rtsFrame.SetAsLastSibling();
        }
        // Рамка веса становится внешним слоем, тёмная панель и текст размещаются внутри.

        // РТС: горизонтальная строка с фиксированными ширинами детей.
        НастроитьРазмер(rts as RectTransform, new Vector2(400f, 52f));
        GridLayoutGroup grid = rts.GetComponent<GridLayoutGroup>();
        if (grid != null)
        {
            Undo.RecordObject(grid, "Отключить сетку РТС");
            grid.enabled = false;
        }
        HorizontalLayoutGroup horizontal = rts.GetComponent<HorizontalLayoutGroup>();
        if (horizontal == null)
        {
            horizontal = Undo.AddComponent<HorizontalLayoutGroup>(rts.gameObject);
            // Undo.AddComponent может вернуть null при ошибке редакторного добавления.
            if (horizontal == null)
                horizontal = rts.GetComponent<HorizontalLayoutGroup>();
        }

        if (horizontal == null)
        {
            Debug.LogError($"Не удалось создать HorizontalLayoutGroup на объекте «{rts.name}». Проверьте объект панели РТС и повторите миграцию.", rts);
            return false;
        }

        Undo.RecordObject(horizontal, "Настроить горизонтальную строку РТС");
        horizontal.padding = new RectOffset(16, 16, 6, 6);
        horizontal.spacing = 20f;
        horizontal.childAlignment = TextAnchor.MiddleCenter;
        horizontal.childControlWidth = true;
        horizontal.childControlHeight = true;
        horizontal.childForceExpandWidth = false;
        horizontal.childForceExpandHeight = false;

        НастроитьЭлементРТС(Найти(rts, "Редкость"), 100f);
        НастроитьЭлементРТС(Найти(rts, "Стоимость"), 70f);
        НастроитьЭлементРТС(Найти(rts, "Тип"), 100f);

        // Вес: компактная плашка, а не растянутая полоса.
        НастроитьРазмер(weight as RectTransform, new Vector2(160f, 48f));
        НастроитьРазмер(weightPanel as RectTransform, new Vector2(154f, 42f));
        НастроитьРазмер(weightText as RectTransform, new Vector2(144f, 32f));
        НастроитьВнешнююПлашку(weight as RectTransform, weightFrame as RectTransform,
            weightPanel as RectTransform, weightText as RectTransform, 3f, 5f);

        // Внутренние отступы title/description. Размеры самих окон меняет только компонент на Данные предмета.
        НастроитьОтступы(titlePanel, new RectOffset(16, 16, 6, 6));
        LayoutElement titleSize = titlePanel.GetComponent<LayoutElement>();
        if (titleSize == null)
            titleSize = Undo.AddComponent<LayoutElement>(titlePanel.gameObject);
        Undo.RecordObject(titleSize, "Зафиксировать минимальную высоту заголовка");
        titleSize.minHeight = 52f;
        titleSize.preferredHeight = 52f;
        titleSize.flexibleHeight = 0f;
        НастроитьОтступы(descriptionPanel, new RectOffset(12, 12, 10, 10));
        LayoutElement descriptionSize = descriptionPanel.GetComponent<LayoutElement>();
        if (descriptionSize == null)
            descriptionSize = Undo.AddComponent<LayoutElement>(descriptionPanel.gameObject);
        Undo.RecordObject(descriptionSize, "Задать минимальную высоту описания");
        descriptionSize.minHeight = 72f;
        descriptionSize.preferredHeight = -1f;
        descriptionSize.flexibleHeight = 0f;

        НастроитьTMP(НайтиTMP(titlePanel), 26f, true, false, TextAlignmentOptions.Center, Vector4.zero);
        НастроитьTMP(НайтиTMP(rts, "Редкость"), 20f, false, false, TextAlignmentOptions.Center, Vector4.zero);
        НастроитьTMP(НайтиTMP(rts, "Стоимость"), 20f, false, false, TextAlignmentOptions.Center, Vector4.zero);
        НастроитьTMP(НайтиTMP(rts, "Тип"), 20f, false, false, TextAlignmentOptions.Center, Vector4.zero);
        НастроитьTMP(НайтиTMP(weight), 21f, false, false, TextAlignmentOptions.Center, Vector4.zero);
        НастроитьTMP(НайтиTMP(descriptionPanel), 18f, false, true, TextAlignmentOptions.Center, Vector4.zero);

        Image iconComponent = iconImage != null ? iconImage.GetComponent<Image>() : null;
        if (iconComponent != null)
        {
            Undo.RecordObject(iconComponent, "Сохранить пропорции иконки предмета");
            iconComponent.preserveAspect = true;
        }

        // Настройки рамок и отступов остаются в отдельном компоненте интерфейса.
        НастройкиИнтерфейсаУлова interfaceSettings =
            dataRoot.GetComponent<НастройкиИнтерфейсаУлова>();
        if (interfaceSettings == null)
            interfaceSettings = Undo.AddComponent<НастройкиИнтерфейсаУлова>(dataRoot.gameObject);
        if (interfaceSettings == null)
        {
            Debug.LogError("Не удалось создать НастройкиИнтерфейсаУлова на объекте «Данные предмета».", dataRoot);
            return false;
        }

        SerializedObject interfaceSerialized = new SerializedObject(interfaceSettings);
        Назначить(interfaceSerialized, "название", title);
        Назначить(interfaceSerialized, "контейнерИконки", icon);
        Назначить(interfaceSerialized, "фонИконкиПредмета", iconBackground);
        Назначить(interfaceSerialized, "описание", description as RectTransform);
        Назначить(interfaceSerialized, "панельХарактеристик", rts);
        Назначить(interfaceSerialized, "вес", weight);
        Назначить(interfaceSerialized, "вашУлов", catchHeading as RectTransform);
        Назначить(interfaceSerialized, "рамкаИконки", iconFrame);
        Назначить(interfaceSerialized, "рамкаРТС", rtsFrame);
        Назначить(interfaceSerialized, "рамкаВеса", weightFrame);
                Назначить(interfaceSerialized, "панельВеса", weightPanel);
        Назначить(interfaceSerialized, "размерРамкиИконки", new Vector2(150f, 150f));
        Назначить(interfaceSerialized, "размерРамкиРТС", new Vector2(720f, 72f));
        Назначить(interfaceSerialized, "размерРамкиВеса", new Vector2(360f, 72f));
        interfaceSerialized.ApplyModifiedPropertiesWithoutUndo();

        // Адаптивные размеры двух текстовых окон настраиваются отдельным компонентом.
        НастройкиРазмеровОконУлова windowSettings =
            dataRoot.GetComponent<НастройкиРазмеровОконУлова>();
        if (windowSettings == null)
            windowSettings = Undo.AddComponent<НастройкиРазмеровОконУлова>(dataRoot.gameObject);
        if (windowSettings == null)
        {
            Debug.LogError("Не удалось создать НастройкиРазмеровОконУлова на объекте «Данные предмета».", dataRoot);
            return false;
        }

        SerializedObject windowSerialized = new SerializedObject(windowSettings);
        Назначить(windowSerialized, "основнойКонтейнер", main as RectTransform);
        Назначить(windowSerialized, "название", title as RectTransform);
        Назначить(windowSerialized, "панельНазвания", titlePanel as RectTransform);
        Назначить(windowSerialized, "рамкаНазвания", titleFrame as RectTransform);
        Назначить(windowSerialized, "текстНазвания", НайтиTMP(titlePanel));
        Назначить(windowSerialized, "контейнерОписания", descriptionContainer as RectTransform);
        Назначить(windowSerialized, "описание", description as RectTransform);
        Назначить(windowSerialized, "панельОписания", descriptionPanel as RectTransform);
        Назначить(windowSerialized, "рамкаОписания", descriptionFrame as RectTransform);
        Назначить(windowSerialized, "текстОписания", НайтиTMP(descriptionPanel));
        Назначить(windowSerialized, "минимальнаяШиринаНазвания", 254.7096f);
        Назначить(windowSerialized, "максимальнаяШиринаНазвания", 472f);
        Назначить(windowSerialized, "минимальнаяШиринаОписания", 400f);
        Назначить(windowSerialized, "минимальныйШрифтНазвания", 18f);
        Назначить(windowSerialized, "максимальныйШрифтНазвания", 26f);
        Назначить(windowSerialized, "минимальныйШрифтОписания", 12f);
        Назначить(windowSerialized, "максимальныйШрифтОписания", 18f);
        Назначить(windowSerialized, "максимальнаяШиринаОписания", 680f);
        Назначить(windowSerialized, "минимальнаяВысотаОписания", 72f);
        Назначить(windowSerialized, "максимальнаяВысотаОписания", 150f);
        Назначить(windowSerialized, "внутренниеОтступыОписания", 26f);
        windowSerialized.ApplyModifiedPropertiesWithoutUndo();

        ПодготовитьРамку(titleFrame);
        ПодготовитьРамку(descriptionFrame);
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(title as RectTransform);
        LayoutRebuilder.ForceRebuildLayoutImmediate(description as RectTransform);
        Canvas.ForceUpdateCanvases();
        interfaceSettings.ПрименитьНастройки();
        windowSettings.ПрименитьНастройки();

        Canvas.ForceUpdateCanvases();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return true;
    }

    private static void НастроитьВнешнююПлашку(RectTransform root, RectTransform frame,
        RectTransform panel, RectTransform content, float frameInset, float contentInset)
    {
        if (root == null || frame == null || panel == null || content == null)
            return;

        if (frame.parent != root) frame.SetParent(root, false);
        if (panel.parent != root) panel.SetParent(root, false);
        if (content.parent != panel) content.SetParent(panel, false);

        НастроитьРастягиваемыйСлой(panel, frameInset);
        НастроитьРастягиваемыйСлой(content, contentInset);
        НастроитьРастягиваемыйСлой(frame, 0f);
        frame.SetAsLastSibling();
        ИсключитьИзАвторазметки(frame);

        Image frameImage = frame.GetComponent<Image>();
        if (frameImage != null && frameImage.sprite != null && frameImage.sprite.border.sqrMagnitude > 0f)
        {
            frameImage.type = Image.Type.Sliced;
            frameImage.pixelsPerUnitMultiplier = 1f;
        }
    }

    private static void НастроитьСлотИконки(RectTransform slot, RectTransform frame,
        RectTransform background, RectTransform itemImage)
    {
        if (slot == null || frame == null || background == null || itemImage == null)
            return;

        if (frame.parent != slot) frame.SetParent(slot, false);
        if (background.parent != slot) background.SetParent(slot, false);
        if (itemImage.parent != background) itemImage.SetParent(background, false);

        НастроитьРастягиваемыйСлой(background, 3f);
        НастроитьРастягиваемыйСлой(itemImage, 5f);
        НастроитьРастягиваемыйСлой(frame, 0f);
        frame.SetAsLastSibling();
        ИсключитьИзАвторазметки(frame);

        Image frameImage = frame.GetComponent<Image>();
        if (frameImage != null && frameImage.sprite != null && frameImage.sprite.border.sqrMagnitude > 0f)
        {
            frameImage.type = Image.Type.Sliced;
            frameImage.pixelsPerUnitMultiplier = 1f;
        }

        Image icon = itemImage.GetComponent<Image>();
        if (icon != null)
        {
            Undo.RecordObject(icon, "Сохранить пропорции иконки");
            icon.preserveAspect = true;
        }
    }

    private static void НастроитьРастягиваемыйСлой(RectTransform rect, float inset)
    {
        Undo.RecordObject(rect, "Растянуть слой карточки улова");
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
        rect.anchoredPosition3D = Vector3.zero;
    }

    private static void ПодготовитьРамку(Transform frame)
    {
        if (frame == null) return;
        ИсключитьИзАвторазметки(frame);
        frame.SetAsLastSibling();
    }

    private static void ИсключитьИзАвторазметки(Transform frame)
    {
        if (frame == null) return;
        LayoutElement element = frame.GetComponent<LayoutElement>();
        if (element == null)
        {
            element = Undo.AddComponent<LayoutElement>(frame.gameObject);
            if (element == null)
                element = frame.GetComponent<LayoutElement>();
        }
        if (element == null)
        {
            Debug.LogError($"Не удалось исключить рамку «{frame.name}» из авторазметки.", frame);
            return;
        }
        Undo.RecordObject(element, "Исключить рамку из авторазметки");
        element.ignoreLayout = true;
    }

    private static void Назначить(SerializedObject so, string propertyName, Transform value)
    {
        SerializedProperty property = so.FindProperty(propertyName);
        if (property != null)
            property.objectReferenceValue = value;
    }

    private static void Назначить(SerializedObject so, string propertyName, TMP_Text value)
    {
        SerializedProperty property = so.FindProperty(propertyName);
        if (property != null)
            property.objectReferenceValue = value;
    }

    private static void Назначить(SerializedObject so, string propertyName, RectTransform value)
    {
        SerializedProperty property = so.FindProperty(propertyName);
        if (property != null)
            property.objectReferenceValue = value;
    }

    private static void Назначить(SerializedObject so, string propertyName, Vector2 value)
    {
        SerializedProperty property = so.FindProperty(propertyName);
        if (property != null) property.vector2Value = value;
    }

    private static void Назначить(SerializedObject so, string propertyName, float value)
    {
        SerializedProperty property = so.FindProperty(propertyName);
        if (property != null) property.floatValue = value;
    }

    private static void НастроитьЭлементРТС(Transform target, float width)
    {
        if (target == null) return;
        RectTransform rect = target as RectTransform;
        if (rect != null) НастроитьРазмер(rect, new Vector2(width, 40f));
        LayoutElement element = target.GetComponent<LayoutElement>();
        if (element == null)
        {
            element = Undo.AddComponent<LayoutElement>(target.gameObject);
            if (element == null)
                element = target.GetComponent<LayoutElement>();
        }
        if (element == null)
        {
            Debug.LogError($"Не удалось создать LayoutElement на объекте «{target.name}».", target);
            return;
        }

        Undo.RecordObject(element, "Задать размер элемента РТС");
        element.minWidth = width;
        element.preferredWidth = width;
        element.flexibleWidth = 0f;
        element.minHeight = 40f;
        element.preferredHeight = 40f;
        element.flexibleHeight = 0f;
    }

    private static void НастроитьКонтейнер(RectTransform rect, Vector2 size, Vector2 position, Vector2 pivot)
    {
        if (rect == null) return;
        Undo.RecordObject(rect, "Настроить центральную колонку");
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void НастроитьЦентрирование(RectTransform rect)
    {
        if (rect == null) return;
        Undo.RecordObject(rect, "Центрировать подложку внутри окна");
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
    }

    private static void НастроитьПозицию(RectTransform rect, Vector2 position)
    {
        if (rect == null) return;
        Undo.RecordObject(rect, "Расположить элемент центральной колонки");
        rect.anchoredPosition = position;
    }

    private static void НастроитьРазмер(RectTransform rect, Vector2 size)
    {
        if (rect == null) return;
        Undo.RecordObject(rect, "Настроить размер элемента улова");
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
    }

    private static void НастроитьРамку(RectTransform frame, Vector2 visibleSize)
    {
        if (frame == null) return;
        Undo.RecordObject(frame, "Подогнать рамку РТС/веса");
        frame.anchorMin = frame.anchorMax = new Vector2(0.5f, 0.5f);
        frame.pivot = new Vector2(0.5f, 0.5f);
        frame.anchoredPosition = Vector2.zero;
        float scale = Mathf.Max(0.001f, Mathf.Abs(frame.localScale.x));
        frame.sizeDelta = visibleSize / scale;
        Image image = frame.GetComponent<Image>();
        if (image != null && image.sprite != null && image.sprite.border.sqrMagnitude > 0f)
        {
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1f;
        }
    }

    private static void НастроитьОтступы(Transform target, RectOffset padding)
    {
        if (target == null) return;
        HorizontalLayoutGroup group = target.GetComponent<HorizontalLayoutGroup>();
        if (group == null) return;
        Undo.RecordObject(group, "Настроить внутренние отступы панели");
        group.padding = padding;
        group.childAlignment = TextAnchor.MiddleCenter;
        group.childForceExpandWidth = true;
        group.childForceExpandHeight = true;
    }

    private static void НастроитьTMP(TMP_Text text, float size, bool bold, bool wrapping,
        TextAlignmentOptions alignment, Vector4 margin)
    {
        if (text == null) return;
        Undo.RecordObject(text, "Настроить читаемость TMP");
        text.fontSize = size;
        text.enableAutoSizing = false;
        text.fontWeight = bold ? FontWeight.Bold : FontWeight.Regular;
        text.enableWordWrapping = wrapping;
        text.alignment = alignment;
        text.overflowMode = TextOverflowModes.Overflow;
        text.margin = margin;
    }

    private static TMP_Text НайтиTMP(Transform parent, string childName = null)
    {
        Transform target = string.IsNullOrEmpty(childName) ? parent : Найти(parent, childName);
        return target != null ? target.GetComponentInChildren<TMP_Text>(true) : null;
    }

    private static Transform Найти(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform found = Найти(root.transform, name);
            if (found != null) return found;
        }
        return null;
    }

    private static Transform Найти(Transform parent, string name)
    {
        if (parent == null) return null;
        if (parent.name == name) return parent;
        foreach (Transform child in parent)
        {
            Transform found = Найти(child, name);
            if (found != null) return found;
        }
        return null;
    }

    private static Transform НайтиПоНачалу(Transform parent, string prefix)
    {
        if (parent == null) return null;
        foreach (Transform child in parent)
        {
            if (child.name.StartsWith(prefix, StringComparison.Ordinal))
                return child;
            Transform found = НайтиПоНачалу(child, prefix);
            if (found != null) return found;
        }
        return null;
    }
}
#endif
