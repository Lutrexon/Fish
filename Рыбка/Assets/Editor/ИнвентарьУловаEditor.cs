#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

[CustomEditor(typeof(ИнвентарьУлова))]
public sealed class ИнвентарьУловаEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.Space();
        EditorGUILayout.HelpBox(
            "Добавляет на этот же игровой объект два настраиваемых компонента и переносит в них текущие ссылки из ИнвентарьУлова. Старые поля пока остаются для безопасного перехода.",
            MessageType.Info);

        if (GUILayout.Button("Добавить и заполнить компоненты улова"))
            ДобавитьКомпоненты();
    }

    private void ДобавитьКомпоненты()
    {
        ИнвентарьУлова inventory = (ИнвентарьУлова)target;
        Undo.RecordObject(inventory, "Добавить компоненты улова");

        ДанныеКарточкиУлова card = inventory.GetComponent<ДанныеКарточкиУлова>();
        if (card == null)
            card = Undo.AddComponent<ДанныеКарточкиУлова>(inventory.gameObject);

        card.ЗаполнитьСсылки(inventory.иконкаUI, inventory.названиеUI,
            inventory.описаниеUI, inventory.редкость, inventory.вид,
            inventory.стоимость, inventory.вес, inventory.весобъект,
            inventory.цвет, inventory.описание, inventory.весомость);

        ГрафикУлова chart = inventory.GetComponent<ГрафикУлова>();
        if (chart == null)
            chart = Undo.AddComponent<ГрафикУлова>(inventory.gameObject);

        chart.графикParent = inventory.графикParent;
        chart.префабТочки = inventory.префабТочки;
        chart.количествоТочек = inventory.количествоТочек;
        chart.красный = inventory.красный;
        chart.золотой = inventory.золотой;
        chart.зелёный = inventory.зелёный;
        chart.названиеUI = inventory.названиеUI;

        EditorUtility.SetDirty(card);
        EditorUtility.SetDirty(chart);
        EditorSceneManager.MarkSceneDirty(inventory.gameObject.scene);
    }
}
#endif