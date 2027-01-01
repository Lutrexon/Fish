using System.Collections.Generic;
using TMPro;
using UnityEngine;

[System.Serializable]
public class Рекорд
{
    public Предмет предмет;
    public float вес;
    public float цена;
    public GameObject слот; // UI элемент
}

public class ЗаписьРекордов : MonoBehaviour
{
    [Header("UI")]
    public Transform контейнерСлотов; // Parent для слотов
    public GameObject префабСлота;    // Префаб слота рекорда

    [Header("Список рекордов")]
    public List<Рекорд> рекорды = new List<Рекорд>();

    [Header("Поиск")]
    public TMP_InputField полеПоиска;
    void Start()
    {
        if (полеПоиска != null)
            полеПоиска.onValueChanged.AddListener(ФильтрПоиска);
    }

    private void ФильтрПоиска(string текст)
    {
        текст = текст.ToLower().Trim();

        foreach (var рекорд in рекорды)
        {
            if (рекорд.слот == null) continue;

            string имя = рекорд.предмет != null ? рекорд.предмет.текущееНазвание.ToLower() : "";

            bool подходит = имя.Contains(текст);

            рекорд.слот.SetActive(подходит);
        }
    }
    public void ДобавитьИлиОбновитьРекорд(Предмет предмет, float вес, float цена)
    {
        if (предмет == null || предмет.вид != Вид.Рыба)
            return;

        Рекорд рекорд = рекорды.Find(r => r.предмет == предмет);

        // ---------- ПЕРВЫЙ РАЗ ----------
        if (рекорд == null)
        {
            Рекорд новый = new Рекорд
            {
                предмет = предмет,
                вес = вес,
                цена = цена
            };

            рекорды.Add(новый);

            GameObject слотObj = Instantiate(префабСлота, контейнерСлотов);
            слотObj.SetActive(true); // ← ВАЖНО
            новый.слот = слотObj;

            var ui = слотObj.GetComponent<СлотИнвентаряРекорды>();
            ui.Установить(предмет, вес, цена);

            ui.ПоказатьНовуюРыбу(); // 🔴 Новая рыба
            return;
        }

        // ---------- ПОВТОР ----------
        bool новыйРекорд = цена > рекорд.цена;

        // обновляем сами значения
        рекорд.вес = Mathf.Max(рекорд.вес, вес);
        рекорд.цена = Mathf.Max(рекорд.цена, цена);

        var слотUI = рекорд.слот.GetComponent<СлотИнвентаряРекорды>();
        слотUI.ОбновитьКл(рекорд.вес, рекорд.цена);

      


        if (новыйРекорд)
            слотUI.ПоказатьНовыйРекорд(); // 🟡 Новый рекорд
        else
            слотUI.СкрытьМетки(); // ❌ вообще без текста
    }

}
