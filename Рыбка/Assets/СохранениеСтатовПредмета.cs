using System.Collections.Generic;
using System.IO;
using UnityEngine;

[System.Serializable]
public class ДанныеПредметов
{
    public List<ДанныеОдинПредмет> все = new List<ДанныеОдинПредмет>();
}

[System.Serializable]
public class ДанныеОдинПредмет
{
    public string УникальныйID;

    public int количество;
    public float цена;
    public float вес;
    public float урон;

    public float Прочность;

    public float ВремяГниения;
    public float ВремяГниенияМакс;

    public bool ужеВКраболовке;
    public bool Гниль;
    public bool гниениеЗапущено;
    public bool Свежий;
    public bool неПродаётся;
}

public class СохранениеСтатовПредмета : MonoBehaviour, ISaveable
{
    public СохранениеИгровыхОбъектов сохранениеОбъектов;

    private string путьКФайлу;

    private void Awake()
    {
        if (string.IsNullOrEmpty(СлотСохранения.текущийПутьСлота))
        {
          
            return;
        }
        string папкаОбъектов = Path.Combine(СлотСохранения.текущийПутьСлота, "Объект");

        // 👉 создаём папку если её нет
        if (!Directory.Exists(папкаОбъектов))
            Directory.CreateDirectory(папкаОбъектов);

        путьКФайлу = Path.Combine(папкаОбъектов, "item_stats.json");
        Debug.Log("Файл предметов: " + путьКФайлу);
    }
    public void Save()
    {
        Сохранить();
    }

    public void Load()
    {
        Загрузить();
    }
    // ===========================
    // 🔴 СОХРАНЕНИЕ
    // ===========================
    public void Сохранить()
    {
        if (сохранениеОбъектов == null)
        {
            Debug.LogError("Нет ссылки на СохранениеИгровыхОбъектов");
            return;
        }

        ДанныеПредметов данные = new ДанныеПредметов();

        foreach (var obj in сохранениеОбъектов.всеОбъектыНаСцене)
        {
            ПредметВМире предмет = obj.GetComponent<ПредметВМире>();
            if (предмет == null) continue;

            ДанныеОдинПредмет запись = new ДанныеОдинПредмет();
            запись.УникальныйID = obj.IDОбъекта;

            запись.цена = предмет.цена;
            запись.вес = предмет.вес;
            запись.урон = предмет.урон;
            запись.Прочность = предмет.Прочность;

            запись.ВремяГниения = предмет.ВремяГниения;

            var поле = typeof(ПредметВМире).GetField("ВремяГниенияМакс",
                System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Instance);

            if (поле != null)
                запись.ВремяГниенияМакс = (float)поле.GetValue(предмет);

            запись.ужеВКраболовке = предмет.ужеВКраболовке;
            запись.Гниль = предмет.Гниль;
            запись.гниениеЗапущено = предмет.гниениеЗапущено;
            запись.Свежий = предмет.Свежий;
            запись.неПродаётся = предмет.неПродаётся;

            данные.все.Add(запись);
        }

        string json = JsonUtility.ToJson(данные, true);
        File.WriteAllText(путьКФайлу, json);

        Debug.Log("Предметы сохранены");
    }

    // ===========================
    // 🔵 ЗАГРУЗКА
    // ===========================
    public void Загрузить()
    {
        if (!File.Exists(путьКФайлу))
        {
            Debug.Log("Нет файла предметов");
            return;
        }

        string json = File.ReadAllText(путьКФайлу);
        ДанныеПредметов данные = JsonUtility.FromJson<ДанныеПредметов>(json);

        Dictionary<string, ДанныеОдинПредмет> словарь = new Dictionary<string, ДанныеОдинПредмет>();

        foreach (var д in данные.все)
            словарь[д.УникальныйID] = д;

        foreach (var obj in сохранениеОбъектов.всеОбъектыНаСцене)
        {
            if (!словарь.ContainsKey(obj.IDОбъекта))
                continue;

            var сохранение = словарь[obj.IDОбъекта];

            ПредметВМире предмет = obj.GetComponent<ПредметВМире>();
            if (предмет == null) continue;

            предмет.цена = сохранение.цена;
            предмет.вес = сохранение.вес;
            предмет.урон = сохранение.урон;
            предмет.Прочность = сохранение.Прочность;

            предмет.ВремяГниения = сохранение.ВремяГниения;

            var поле = typeof(ПредметВМире).GetField("ВремяГниенияМакс",
                System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Instance);

            if (поле != null)
                поле.SetValue(предмет, сохранение.ВремяГниенияМакс);

            предмет.ужеВКраболовке = сохранение.ужеВКраболовке;
            предмет.Гниль = сохранение.Гниль;
            предмет.гниениеЗапущено = сохранение.гниениеЗапущено;
            предмет.Свежий = сохранение.Свежий;
            предмет.неПродаётся = сохранение.неПродаётся;
        }

        Debug.Log("Предметы загружены");
    }
}