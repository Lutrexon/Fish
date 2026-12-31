using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Reflection;

[CustomEditor(typeof(ХаркиТекст))]
public class ХаркиТекстEditor : Editor
{
    private string полеДанных = "";
    private string отображаемоеИмя = "";
    private КатегорияПоказателяUI категория = КатегорияПоказателяUI.Персонаж;
    private float минимум = 0f;
    private float максимум = 100f;
    private string формат = "{0:0}%";

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("Создание показателя в панели", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Сначала добавь числовое поле в компонент Характеристики. Затем укажи его имя и категорию. Кнопка создаст строку интерфейса в выбранном разделе и добавит её в список показателей.", MessageType.Info);
        полеДанных = EditorGUILayout.TextField("Поле в Характеристики", полеДанных);
        отображаемоеИмя = EditorGUILayout.TextField("Название в панели", отображаемоеИмя);
        категория = (КатегорияПоказателяUI)EditorGUILayout.EnumPopup("Категория", категория);
        минимум = EditorGUILayout.FloatField("Минимум", минимум);
        максимум = EditorGUILayout.FloatField("Максимум", максимум);
        формат = EditorGUILayout.TextField("Формат значения", формат);
        using (new EditorGUI.DisabledScope(!МожноСоздать()))
        {
            if (GUILayout.Button("Добавить показатель в категорию", GUILayout.Height(30))) СоздатьПоказатель();
        }
    }

    private bool МожноСоздать()
    {
        return !string.IsNullOrWhiteSpace(полеДанных) && максимум > минимум && НайтиПолеХарактеристик(полеДанных) != null;
    }

    private static MemberInfo НайтиПолеХарактеристик(string имя)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        Type type = typeof(Характеристики);
        FieldInfo field = type.GetField(имя, flags);
        if (field != null && (field.FieldType == typeof(float) || field.FieldType == typeof(int) || field.FieldType == typeof(double))) return field;
        PropertyInfo property = type.GetProperty(имя, flags);
        if (property != null && property.CanRead && (property.PropertyType == typeof(float) || property.PropertyType == typeof(int) || property.PropertyType == typeof(double))) return property;
        return null;
    }

    private void СоздатьПоказатель()
    {
        ХаркиТекст компонент = (ХаркиТекст)target;
        string имя = string.IsNullOrWhiteSpace(отображаемоеИмя) ? полеДанных.Trim() : отображаемоеИмя.Trim();
        string префикс;
        string имяКонтента;
        switch (категория)
        {
            case КатегорияПоказателяUI.Рыба: префикс = "02_Рыба"; имяКонтента = "02_Рыба_Content"; break;
            case КатегорияПоказателяUI.УдочкаСнасти: префикс = "03_Снасти"; имяКонтента = "03_Снасти_Content"; break;
            case КатегорияПоказателяUI.Локация: префикс = "04_Локация"; имяКонтента = "04_Локация_Content"; break;
            default: префикс = "01_Персонаж"; имяКонтента = "01_Персонаж_Content"; break;
        }
        GameObject контент = GameObject.Find(имяКонтента);
        GameObject шаблон = GameObject.Find("01_Персонаж_Строка_Шарм");
        if (контент == null || шаблон == null)
        {
            EditorUtility.DisplayDialog("Не удалось создать показатель", "Не найдена категория Content или строка-шаблон в SampleScene. Проверь объекты " + имяКонтента + " и 01_Персонаж_Строка_Шарм.", "OK");
            return;
        }
        GameObject строка = Instantiate(шаблон, контент.transform);
        Undo.RegisterCreatedObjectUndo(строка, "Добавить показатель характеристик");
        строка.name = префикс + "_Строка_" + имя;
        foreach (Transform child in строка.GetComponentsInChildren<Transform>(true))
        {
            if (child == строка.transform) continue;
            child.name = child.name.Replace("01_Персонаж", префикс).Replace("Шарм", имя);
        }
        TMP_Text подпись = null;
        TMP_Text значение = null;
        foreach (TMP_Text text in строка.GetComponentsInChildren<TMP_Text>(true))
        {
            if (text.gameObject.name.Contains("_Текст_")) подпись = text;
            else if (text.gameObject.name.Contains("_Процент_")) значение = text;
        }
        Slider slider = строка.GetComponentInChildren<Slider>(true);
        if (подпись == null || значение == null || slider == null)
        {
            Undo.DestroyObjectImmediate(строка);
            EditorUtility.DisplayDialog("Ошибка шаблона", "В строке-шаблоне должны быть TMP_Text для подписи и значения, а также Slider.", "OK");
            return;
        }
        подпись.text = имя;
        значение.text = "0%";
        EditorUtility.SetDirty(подпись);
        EditorUtility.SetDirty(значение);
        SerializedObject serialized = new SerializedObject(компонент);
        SerializedProperty list = serialized.FindProperty("показатели");
        int index = list.arraySize;
        list.InsertArrayElementAtIndex(index);
        SerializedProperty item = list.GetArrayElementAtIndex(index);
        item.FindPropertyRelative("полеДанных").stringValue = полеДанных.Trim();
        item.FindPropertyRelative("категория").enumValueIndex = (int)категория;
        item.FindPropertyRelative("текстЗначения").objectReferenceValue = значение;
        item.FindPropertyRelative("слайдер").objectReferenceValue = slider;
        item.FindPropertyRelative("минимум").floatValue = минимум;
        item.FindPropertyRelative("максимум").floatValue = максимум;
        item.FindPropertyRelative("форматЗначения").stringValue = string.IsNullOrWhiteSpace(формат) ? "{0:0.#}" : формат;
        item.FindPropertyRelative("уменьшатьШрифтПриДлинномЗначении").boolValue = true;
        item.FindPropertyRelative("длинаДляКомпактногоШрифта").intValue = 4;
        item.FindPropertyRelative("обычныйРазмерШрифта").floatValue = 12.5f;
        item.FindPropertyRelative("компактныйРазмерШрифта").floatValue = 10f;
        serialized.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(строка.scene);
        Selection.activeGameObject = строка;
        полеДанных = "";
        отображаемоеИмя = "";
    }
}
