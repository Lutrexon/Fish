using System.Collections.Generic;
using UnityEngine;
using System.IO;
using TMPro;
using UnityEngine.UI;
public class СоздатьСлот : MonoBehaviour
{
    [Header("Префаб слота")]
    public GameObject префабСлота;

    [Header("Контейнер для слотов")]
    public Transform контейнерСлотов;

    [Header("Имя файла для сохранения списка")]
    public string имяФайлаСписка = "slots_list.json";

    public Slider слайдерЗагрузки;
    public TMP_Text текстПрогресса;

    // Храним список слотов
    private List<int> слоты = new List<int>();

    private void Start()
    {
        // Загружаем список слотов при старте
        ЗагрузитьСлоты();
        // Воссоздаём слоты в контейнере
        foreach (int номер in слоты)
        {
            СоздатьСлотВоФрейме(номер);
        }
    }

    // Метод для добавления нового слота
    public void ДобавитьСлот()
    {
        int новыйНомер = НайтиСвободныйНомерСлота();
        слоты.Add(новыйНомер);

        СоздатьСлотВоФрейме(новыйНомер);

        СохранитьСлоты();
    }

    private void СоздатьСлотВоФрейме(int номерСлота)
    {
        // Спавним главный префаб
        GameObject новыйСлот = Instantiate(префабСлота, контейнерСлотов);

        // Находим дочерний объект "Вернутся"
        Transform вернутся = новыйСлот.transform.Find("Вернутся");
        if (вернутся == null)
        {
            Debug.LogError("В префабе нет дочернего объекта 'Вернутся'. Слот не найден.");
            return;
        }

        // Получаем компонент СлотСохранения внутри "Вернутся"
        СлотСохранения слотСкрипт = вернутся.GetComponent<СлотСохранения>();
        if (слотСкрипт == null)
        {
            Debug.LogError("Внутри 'Вернутся' нет компонента СлотСохранения!");
            return;
        }

        // Назначаем номер слота
        слотСкрипт.номерСлота = номерСлота;
        слотСкрипт.текстДаты.text = "???";
       



    }

    // Сохраняем список слотов
    public void СохранитьСлоты()
    {
        // Папка с мирами
        string путьПапкиСохранений = Path.Combine(Application.dataPath, "../Миры");
        if (!Directory.Exists(путьПапкиСохранений))
            Directory.CreateDirectory(путьПапкиСохранений);

        string путь = Path.Combine(путьПапкиСохранений, имяФайлаСписка);
        string json = JsonUtility.ToJson(new СписокСлотов { номера = слоты.ToArray() }, true);
        File.WriteAllText(путь, json);
      
    }

    private void ЗагрузитьСлоты()
    {
        string путьПапкиСохранений = Path.Combine(Application.dataPath, "../Миры");
        string путь = Path.Combine(путьПапкиСохранений, имяФайлаСписка);

        if (File.Exists(путь))
        {
            string json = File.ReadAllText(путь);
            СписокСлотов данные = JsonUtility.FromJson<СписокСлотов>(json);
            слоты = new List<int>(данные.номера);
            
        }
        else
        {
            слоты = new List<int>();
           
        }
    }
 

    /// <summary>
    /// Ищет минимальный свободный номер слота начиная с 1
    /// </summary>
    private int НайтиСвободныйНомерСлота()
    {
        int номер = 1;
        while (слоты.Contains(номер))
        {
            номер++; // увеличиваем, пока номер занят
        }
        return номер;
    }
    public void УдалитьНомерСлота(int номерСлота)
    {
        if (слоты.Contains(номерСлота))
        {
            слоты.Remove(номерСлота);
        }
    }
    [System.Serializable]
    private class СписокСлотов
    {
        public int[] номера;
    }
}