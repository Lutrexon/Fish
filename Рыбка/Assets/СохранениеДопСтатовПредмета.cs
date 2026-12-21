using System.Collections.Generic;
using System.IO;
using UnityEngine;

[System.Serializable]
public class ДанныеЗемли
{
    public List<ДанныеОдинОбъектПредмет> все = new List<ДанныеОдинОбъектПредмет>();
}

[System.Serializable]
public class ДанныеОдинОбъектПредмет
{
    public string УникальныйID;

    public bool земля;
    public bool рыба;
}

public class СохранениеДопСтатовПредмета : MonoBehaviour, ISaveable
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
        путьКФайлу = Path.Combine(папкаОбъектов, "ground_flags.json");
        Debug.Log("Файл земля/рыба: " + путьКФайлу);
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
            Debug.LogError("Нет ссылки на объекты");
            return;
        }

        ДанныеЗемли данные = new ДанныеЗемли();

        foreach (var obj in сохранениеОбъектов.всеОбъектыНаСцене)
        {
            ТегЗемляКасание земля = obj.GetComponent<ТегЗемляКасание>();
            if (земля == null) continue;

            ДанныеОдинОбъектПредмет запись = new ДанныеОдинОбъектПредмет();
            запись.УникальныйID = obj.IDОбъекта;

            запись.земля = земля.земля;
            запись.рыба = земля.рыба;

            данные.все.Add(запись);
        }

        string json = JsonUtility.ToJson(данные, true);
        File.WriteAllText(путьКФайлу, json);

        Debug.Log("Земля/рыба сохранены");
    }

    // ===========================
    // 🔵 ЗАГРУЗКА
    // ===========================
    public void Загрузить()
    {
        if (!File.Exists(путьКФайлу))
        {
            Debug.Log("Нет файла земля/рыба");
            return;
        }

        string json = File.ReadAllText(путьКФайлу);
        ДанныеЗемли данные = JsonUtility.FromJson<ДанныеЗемли>(json);

        Dictionary<string, ДанныеОдинОбъектПредмет> словарь = new Dictionary<string, ДанныеОдинОбъектПредмет>();

        foreach (var д in данные.все)
            словарь[д.УникальныйID] = д;

        foreach (var obj in сохранениеОбъектов.всеОбъектыНаСцене)
        {
            if (!словарь.ContainsKey(obj.IDОбъекта))
                continue;

            var сохранение = словарь[obj.IDОбъекта];

            ТегЗемляКасание земля = obj.GetComponent<ТегЗемляКасание>();
            if (земля == null) continue;

            земля.земля = сохранение.земля;
            земля.рыба = сохранение.рыба;
        }

        Debug.Log("Земля/рыба загружены");
    }
}