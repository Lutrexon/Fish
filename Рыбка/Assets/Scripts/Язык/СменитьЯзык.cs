using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Collections;

public class СменитьЯзык : MonoBehaviour
{
    public static СменитьЯзык инстанс { get; private set; }  // 🔹 добавляем синглтон

    [Header("Рамки кнопок")]
    public Image рамкаРус;
    public Image рамкаАнгл;

    [Header("Цвета")]
    public Color цветАктив;
    public Color цветСтарт;

    [Header("Дропдауны для обновления языка")]
    public List<ПунктикиДропДовн> пунктикиДропДовн = new List<ПунктикиДропДовн>();

  



    private IEnumerator Start()
    {
        // Ждём синглтон ЯзыкСистемы
        while (ЯзыкСистемы.инстанс == null)
            yield return null;


        // Загружаем сохранённый язык
        int сохранённый = PlayerPrefs.GetInt("Язык", 1);
        УстановитьЯзык((ЯзыкСистемы.Язык)сохранённый);
    }

    private void УстановитьЯзык(ЯзыкСистемы.Язык язык)
    {
        ЯзыкСистемы.инстанс.текущийЯзык = язык;
        ЯзыкСистемы.инстанс.ПереключитьЯзык();

        PlayerPrefs.SetInt("Язык", (int)язык);
        PlayerPrefs.Save();

        ОбновитьВсеДропДауны();
        ОбновитьРамки();
    }

    public void НаРусский()
    {
        if (ЯзыкСистемы.инстанс == null) return;

        УстановитьЯзык(ЯзыкСистемы.Язык.Русский);
    }

    public void НаАнглийский()
    {
        if (ЯзыкСистемы.инстанс == null) return;

        УстановитьЯзык(ЯзыкСистемы.Язык.English);
    }

    private void ОбновитьВсеДропДауны()
    {
        for (int i = 0; i < пунктикиДропДовн.Count; i++)
        {
            if (пунктикиДропДовн[i] != null)
                пунктикиДропДовн[i].ОбновитьЯзык();
        }
    }

    public void ОбновитьРамки()
    {
        bool рус = (ЯзыкСистемы.инстанс.текущийЯзык == ЯзыкСистемы.Язык.Русский);

        рамкаРус.color = рус ? цветАктив : цветСтарт;
        рамкаАнгл.color = рус ? цветСтарт : цветАктив;
    }
}