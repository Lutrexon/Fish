using System;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

[CustomPropertyDrawer(typeof(ПоказательХарактеристикиUI))]
public class ПоказательХарактеристикиUIDrawer : PropertyDrawer
{
    private const float ВысотаПоля = 18f;
    private const float Отступ = 3f;

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        if (!property.isExpanded) return ВысотаПоля + Отступ;
        return ВысотаПоля + Отступ + 12 * (ВысотаПоля + Отступ) + 26f + Отступ;
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        ОчиститьСкопированныеСсылкиПриДобавлении(property);
        EditorGUI.BeginProperty(position, label, property);
        Rect line = new Rect(position.x, position.y, position.width, ВысотаПоля);
        property.isExpanded = EditorGUI.Foldout(line, property.isExpanded, label, true);
        if (property.isExpanded)
        {
            EditorGUI.indentLevel++;
            line.y += ВысотаПоля + Отступ;
            string[] names = { "полеДанных", "название", "категория", "текстЗначения", "слайдер", "минимум", "максимум", "форматЗначения", "уменьшатьШрифтПриДлинномЗначении", "длинаДляКомпактногоШрифта", "обычныйРазмерШрифта", "компактныйРазмерШрифта" };
            string[] labels = { "Поле данных", "Название", "Категория", "Текст значения", "Слайдер", "Минимум", "Максимум", "Формат значения", "Уменьшать шрифт при длинном значении", "Длина для компактного шрифта", "Обычный размер шрифта", "Компактный размер шрифта" };
            for (int i = 0; i < names.Length; i++)
            {
                SerializedProperty child = property.FindPropertyRelative(names[i]);
                if (child == null) continue;
                line.height = ВысотаПоля;
                EditorGUI.PropertyField(line, child, new GUIContent(labels[i]), true);
                line.y += ВысотаПоля + Отступ;
            }

            SerializedProperty field = property.FindPropertyRelative("полеДанных");
            SerializedProperty min = property.FindPropertyRelative("минимум");
            SerializedProperty max = property.FindPropertyRelative("максимум");
            bool valid = field != null && !string.IsNullOrWhiteSpace(field.stringValue) &&
                min != null && max != null && max.floatValue > min.floatValue &&
                НайтиЧисловоеПоле(field.stringValue) != null;
            using (new EditorGUI.DisabledScope(!valid))
            {
                line.height = 24f;
                if (GUI.Button(line, "Добавить показатель в категорию"))
                    СоздатьСтроку(property);
            }
            EditorGUI.indentLevel--;
        }
        EditorGUI.EndProperty();
    }

    private static void ОчиститьСкопированныеСсылкиПриДобавлении(SerializedProperty property)
    {
        string path = property.propertyPath;
        int marker = path.LastIndexOf(".Array.data[", StringComparison.Ordinal);
        if (marker < 0) return;
        int start = marker + ".Array.data[".Length;
        int end = path.IndexOf(']', start);
        int index;
        if (end < 0 || !int.TryParse(path.Substring(start, end - start), out index) || index <= 0) return;
        SerializedProperty list = property.serializedObject.FindProperty(path.Substring(0, marker));
        if (list == null || index >= list.arraySize) return;
        SerializedProperty current = list.GetArrayElementAtIndex(index);
        SerializedProperty previous = list.GetArrayElementAtIndex(index - 1);
        SerializedProperty currentText = current.FindPropertyRelative("текстЗначения");
        SerializedProperty previousText = previous.FindPropertyRelative("текстЗначения");
        SerializedProperty currentSlider = current.FindPropertyRelative("слайдер");
        SerializedProperty previousSlider = previous.FindPropertyRelative("слайдер");
        if (currentText != null && previousText != null && currentSlider != null && previousSlider != null &&
            currentText.objectReferenceValue == previousText.objectReferenceValue &&
            currentSlider.objectReferenceValue == previousSlider.objectReferenceValue &&
            currentText.objectReferenceValue != null && currentSlider.objectReferenceValue != null)
        {
            currentText.objectReferenceValue = null;
            currentSlider.objectReferenceValue = null;
            property.serializedObject.ApplyModifiedProperties();
        }
    }

    private static MemberInfo НайтиЧисловоеПоле(string имя)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        Type type = typeof(Характеристики);
        FieldInfo field = type.GetField(имя, flags);
        if (field != null && ЧисловойТип(field.FieldType)) return field;
        PropertyInfo prop = type.GetProperty(имя, flags);
        return prop != null && prop.CanRead && ЧисловойТип(prop.PropertyType) ? prop : null;
    }

    private static bool ЧисловойТип(Type type)
    {
        return type == typeof(float) || type == typeof(int) || type == typeof(double);
    }

    private static void СоздатьСтроку(SerializedProperty property)
    {
        string поле = property.FindPropertyRelative("полеДанных").stringValue.Trim();
        string имя = property.FindPropertyRelative("название").stringValue.Trim();
        if (string.IsNullOrEmpty(имя)) имя = поле;
        КатегорияПоказателяUI категория = (КатегорияПоказателяUI)property.FindPropertyRelative("категория").enumValueIndex;

        string имяКатегории = "Персонаж";
        if (категория == КатегорияПоказателяUI.Рыба) имяКатегории = "Рыба";
        else if (категория == КатегорияПоказателяUI.УдочкаСнасти) имяКатегории = "Удочка";
        else if (категория == КатегорияПоказателяUI.Локация) имяКатегории = "Локация";

        GameObject content = НайтиВКатегории(имяКатегории, "Scroll/Viewport/Content");
        GameObject template = НайтиВКатегории("Персонаж", "Scroll/Viewport/Content/Шарм");
        if (content == null || template == null)
        {
            EditorUtility.DisplayDialog("Не удалось создать показатель",
                "Не найдены Content выбранной категории или строка-шаблон «Шарм» в открытой сцене.", "OK");
            return;
        }

        GameObject row = UnityEngine.Object.Instantiate(template);
        Undo.RegisterCreatedObjectUndo(row, "Добавить показатель характеристик");
        row.transform.SetParent(content.transform, false);

        TMP_Text labelText = null;
        TMP_Text valueText = null;
        foreach (TMP_Text tmp in row.GetComponentsInChildren<TMP_Text>(true))
        {
            string objectName = tmp.gameObject.name;
            if (objectName == "Name") labelText = tmp;
            else if (objectName == "Value") valueText = tmp;
        }
        Slider slider = row.GetComponentInChildren<Slider>(true);
        if (labelText == null || valueText == null || slider == null)
        {
            Undo.DestroyObjectImmediate(row);
            EditorUtility.DisplayDialog("Ошибка шаблона",
                "В строке-шаблоне не найдены TMP для подписи/значения или Slider.", "OK");
            return;
        }

        labelText.text = имя;
        valueText.text = "0%";
        EditorUtility.SetDirty(labelText);
        EditorUtility.SetDirty(valueText);

        // Дочерние объекты уже имеют короткие семантические имена:
        // Icon, Name, Value, Slider, Fill Area и Fill.
        row.name = имя;

        property.FindPropertyRelative("текстЗначения").objectReferenceValue = valueText;
        property.FindPropertyRelative("слайдер").objectReferenceValue = slider;
        property.serializedObject.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(row.scene);
        Selection.activeGameObject = row;
    }

    private static GameObject НайтиВКатегории(string имяКатегории, string путь)
    {
        GameObject корень = НайтиОбъект("Категории");
        if (корень == null) return null;

        Transform найденный = корень.transform.Find(имяКатегории + "/" + путь);
        return найденный != null ? найденный.gameObject : null;
    }

    private static GameObject НайтиОбъект(string name)
    {
        foreach (GameObject go in Resources.FindObjectsOfTypeAll<GameObject>())
            if (go.scene.IsValid() && go.name == name) return go;
        return null;
    }
}
