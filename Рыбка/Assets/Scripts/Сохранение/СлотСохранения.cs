using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;

[System.Serializable]
public class ИнфоСлота
{
    public string дата;
    public float времяИгры;
    public string имя;
}
public class СлотСохранения : MonoBehaviour
{
    public int номерСлота = 1; // задаётся в инспекторе

    public static string текущийПутьСлота;

    public TMP_Text текстНазвания;
    public TMP_Text текстДаты;
    public TMP_InputField полеВвода;
    [Header("UI Прогресса")]
    public Slider слайдерЗагрузки;
    public TMP_Text текстПрогресса;
    public Image фонСлота;
    public Color цветАктивногоСлота = Color.white;
    public Color цветПустогоСлота = Color.gray;
    public GameObject общийСлот;
    public СоздатьСлот создать;
    public РежимИгры режим;

    string имяФайлаИмени = "slot_name.txt";

    private GameObject НайтиНеактивныйОбъект(string имя)
    {
        GameObject[] всеОбъекты = Resources.FindObjectsOfTypeAll<GameObject>();
        foreach (GameObject obj in всеОбъекты)
        {
            if (obj.name == имя)
            {
                // Убедимся, что это реально объект сцены, а не prefab из Assets
                if (obj.scene.IsValid())
                    return obj;
            }
        }
        return null;
    }
    void Start()
    {
        // 🔹 Находим объект "Соз" и берём ссылку на СоздатьСлот
        if (создать == null)
        {
            GameObject objСоз = GameObject.Find("Соз");
            if (objСоз != null)
            {
                создать = objСоз.GetComponent<СоздатьСлот>();
                if (создать == null)
                    Debug.LogWarning("На объекте 'Соз' нет компонента СоздатьСлот!");
            }
            else
            {
                Debug.LogWarning("В сцене нет объекта с именем 'Соз'!");
            }
        }





        if (режим == null)
        {
            GameObject objСоз = GameObject.Find("РежимИгрыРыбалка");
            if (objСоз != null)
            {
                режим = objСоз.GetComponent<РежимИгры>();
                if (режим == null)
                    Debug.LogWarning("На объекте 'Соз' нет компонента СоздатьСлот!");
            }
            else
            {
                Debug.LogWarning("В сцене нет объекта с именем 'Соз'!");
            }
        }








        // 🔹 Находим слайдер загрузки

        GameObject objСлайдор = НайтиНеактивныйОбъект("Слайдор");
        if (objСлайдор != null)
        {
            слайдерЗагрузки = objСлайдор.GetComponent<Slider>();
            if (слайдерЗагрузки == null)
                Debug.LogWarning("На объекте 'Слайдор' нет компонента Slider!");
        }
        else
        {
            Debug.LogWarning("В сцене нет объекта с именем 'Слайдор'!");
        }

        GameObject objПрогресс = НайтиНеактивныйОбъект("Прогресс");
        if (objПрогресс != null)
        {
            текстПрогресса = objПрогресс.GetComponent<TMP_Text>();
            if (текстПрогресса == null)
                Debug.LogWarning("На объекте 'Прогресс' нет компонента TMP_Text!");
        }
        else
        {
            Debug.LogWarning("В сцене нет объекта с именем 'Прогресс'!");
        }



        // 🔹 Скрываем UI прогресса по умолчанию
        слайдерЗагрузки.gameObject.SetActive(false);
         текстПрогресса.gameObject.SetActive(false);

        полеВвода.characterLimit = 31;

        ЗагрузитьДату();
        ЗагрузитьИмя();
        ПроверитьАктивностьСлота();
    }
    private void OnEnable()
    {
         слайдерЗагрузки.gameObject.SetActive(false);
        текстПрогресса.gameObject.SetActive(false);

        ЗагрузитьДату();
        ЗагрузитьИмя();
        ПроверитьАктивностьСлота();

        ЯзыкСистемы.ЯзыкСменён += ОбновитьИмяПоЯзыку;
    }
    void ПроверитьАктивностьСлота()
    {
        string путьПапкиСохранений = Path.Combine(Application.dataPath, "../Миры");
        string папкаСлота = Path.Combine(путьПапкиСохранений, "Слот " + номерСлота);
        string путьИнфо = Path.Combine(папкаСлота, "slot_info.json");

        if (фонСлота == null) return;

        if (File.Exists(путьИнфо))
            фонСлота.color = цветАктивногоСлота;
        else
            фонСлота.color = цветПустогоСлота;
    }
    public void НажалиНаСлот()
    {
        string путьПапкиСохранений = Path.Combine(Application.dataPath, "../Миры");
        if (!Directory.Exists(путьПапкиСохранений))
            Directory.CreateDirectory(путьПапкиСохранений);

        string папкаСлота = Path.Combine(путьПапкиСохранений, "Слот " + номерСлота);
        string папкаСохранения = Path.Combine(папкаСлота, "Сохранение");

        if (!Directory.Exists(папкаСлота))
            Directory.CreateDirectory(папкаСлота);

        if (!Directory.Exists(папкаСохранения))
            Directory.CreateDirectory(папкаСохранения);

        // 🔹 Создаём slot_info.json если его нет
        string путьИнфо = Path.Combine(папкаСлота, "slot_info.json");
        if (!File.Exists(путьИнфо))
            СоздатьИнфоСлота(папкаСлота);

        текущийПутьСлота = папкаСохранения;

        
      

        режим.ЗапускОбычнойИгры("SampleScene");
    }

    void ЗагрузитьДату()
    {
        string путьПапкиСохранений = Path.Combine(Application.dataPath, "../Миры");
        string папкаСлота = Path.Combine(путьПапкиСохранений, "Слот " + номерСлота);
        string путь = Path.Combine(папкаСлота, "slot_info.json");

        if (File.Exists(путь))
        {
            string json = File.ReadAllText(путь);
            ИнфоСлота инфо = JsonUtility.FromJson<ИнфоСлота>(json);

            if (текстДаты != null)
                текстДаты.text = инфо.дата;
        }
        else
        {
            // Если файла нет — ставим пустое или дефолтное значение
            if (текстДаты != null)
                текстДаты.text = "???";
        }
    }
    void СоздатьИнфоСлота(string папкаСлота)
    {
       


           ИнфоСлота инфо = new ИнфоСлота();
      
        инфо.дата = System.DateTime.Now.ToString("dd.MM.yyyy HH:mm");
        инфо.времяИгры = 0;

        string json = JsonUtility.ToJson(инфо, true);

        string путь = Path.Combine(папкаСлота, "slot_info.json");
        File.WriteAllText(путь, json);

      
    }
    public void УдалитьСлот()
    {
        if (создать != null)
        {
            // Удаляем номер слота из списка
            создать.УдалитьНомерСлота(номерСлота);
            создать.СохранитьСлоты();
        }

        // Удаляем визуальный объект
        Destroy(общийСлот);

        // Сбросим UI
        текстДаты.text = "???";

        string путьПапкиСохранений = Path.Combine(Application.dataPath, "../Миры");
        string папкаСлота = Path.Combine(путьПапкиСохранений, "Слот " + номерСлота);
        string путьСохраненияСлота = Path.Combine(папкаСлота, "Сохранение");

        // Если удаляется активный слот, не оставляем статический путь на
        // уже удалённую папку: следующий новый слот не должен унаследовать его.
        if (!string.IsNullOrEmpty(текущийПутьСлота) &&
            string.Equals(
                Path.GetFullPath(текущийПутьСлота).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                Path.GetFullPath(путьСохраненияСлота).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                System.StringComparison.OrdinalIgnoreCase))
        {
            текущийПутьСлота = null;
        }

        if (Directory.Exists(папкаСлота))
        {
            Directory.Delete(папкаСлота, true);
           
        }
        else
        {
            Debug.Log("Слот не существует: " + папкаСлота);
        }

        ПроверитьАктивностьСлота();
    }
    public static void СделатьСкриншотСлота()
    {
        if (string.IsNullOrEmpty(текущийПутьСлота))
        {
            Debug.LogError("Путь слота не задан!");
            return;
        }

        string путь = Path.Combine(текущийПутьСлота, "slot_preview.png");

        ScreenCapture.CaptureScreenshot(путь);

        Debug.Log("Скриншот слота сохранён: " + путь);
    }
    public void Имя()
    {
        полеВвода.gameObject.SetActive(true);
        полеВвода.text = текстНазвания.text;
        полеВвода.ActivateInputField();
    }
    public void ПодтвердитьИмя()
    {
        string новоеИмя = полеВвода.text.Trim();
        if (новоеИмя.Length > 31)
            новоеИмя = новоеИмя.Substring(0, 31);

        if (новоеИмя == "")
            новоеИмя = "Слот сохранения (" + номерСлота + ")";

        текстНазвания.text = новоеИмя;

        string путьПапкиСохранений = Path.Combine(Application.dataPath, "../Миры");
        string папкаСлота = Path.Combine(путьПапкиСохранений, "Слот " + номерСлота);
        if (!Directory.Exists(папкаСлота))
            Directory.CreateDirectory(папкаСлота);

        string путьИмени = Path.Combine(папкаСлота, имяФайлаИмени);
        File.WriteAllText(путьИмени, новоеИмя);

        // 🔹 Если slot_info.json не существует — создаём его
        string путьИнфо = Path.Combine(папкаСлота, "slot_info.json");
        if (!File.Exists(путьИнфо))
            СоздатьИнфоСлота(папкаСлота);

        // 🔹 Обновляем дату на UI сразу
        ЗагрузитьДату();

        полеВвода.gameObject.SetActive(false);
    }


    private void OnDisable()
    {
        ЯзыкСистемы.ЯзыкСменён -= ОбновитьИмяПоЯзыку;
    }

    private void ОбновитьИмяПоЯзыку()
    {
        // если игрок не менял имя, обновляем его под текущий язык
        string путьПапкиСохранений = Path.Combine(Application.dataPath, "../Миры");
        string папкаСлота = Path.Combine(путьПапкиСохранений, "Слот " + номерСлота);
        string путь = Path.Combine(папкаСлота, имяФайлаИмени);

        if (File.Exists(путь))
        {
            string прочитанноеИмя = File.ReadAllText(путь);
            bool имяНеМенялось = прочитанноеИмя == $"Слот сохранения ({номерСлота})" ||
                                  прочитанноеИмя == $"Save slot ({номерСлота})";

            if (имяНеМенялось)
                ЗагрузитьИмя(); // подтягиваем новое имя по языку
        }
    }
    void ЗагрузитьИмя()
    {
        string путьПапкиСохранений = Path.Combine(Application.dataPath, "../Миры");
        string папкаСлота = Path.Combine(путьПапкиСохранений, "Слот " + номерСлота);
        string путь = Path.Combine(папкаСлота, имяФайлаИмени);

        bool имяСуществует = File.Exists(путь);
        string прочитанноеИмя = имяСуществует ? File.ReadAllText(путь) : "";

        // Проверяем, менял ли игрок имя (если файл пустой или совпадает с дефолтным)
        bool имяНеМенялось = !имяСуществует || прочитанноеИмя == "" ||
            прочитанноеИмя == $"Слот сохранения ({номерСлота})" ||
            прочитанноеИмя == $"Save slot ({номерСлота})";

        if (имяНеМенялось)
        {
            // Подставляем дефолтное имя по текущему языку
            if (ЯзыкСистемы.инстанс != null &&
                ЯзыкСистемы.инстанс.текущийЯзык == ЯзыкСистемы.Язык.English)
                текстНазвания.text = $"Save slot ({номерСлота})";
            else
                текстНазвания.text = $"Слот сохранения ({номерСлота})";
        }
        else
        {
            текстНазвания.text = прочитанноеИмя; // имя игрока
        }
    }

}