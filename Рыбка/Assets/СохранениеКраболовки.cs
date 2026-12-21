using System.Collections.Generic;
using System.IO;
using UnityEngine;





[System.Serializable]
public class СохранениеНаживки
{
    public string предметID;
    public bool наживка;
    public float стоимость;
}

[System.Serializable]
public class ДанныеКраболовок
{
    public List<ДанныеОднаКраболовка> всеКраболовки = new List<ДанныеОднаКраболовка>();
}

[System.Serializable]
public class ДанныеОднаКраболовка
{
    public string УникальныйID;
    public List<СохранениеНаживки> наживки = new List<СохранениеНаживки>();
}

public class СохранениеКраболовки : MonoBehaviour, ISaveable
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

        if (!Directory.Exists(папкаОбъектов))
            Directory.CreateDirectory(папкаОбъектов);

        путьКФайлу = Path.Combine(папкаОбъектов, "crab_traps.json");
        Debug.Log("Файл краболовок: " + путьКФайлу);
    }


    public void Save()
    {
        СохранитьКраболовки();
    }

    public void Load()
    {
        ЗагрузитьКраболовки();
    }

    // ===========================
    // 🔴 СОХРАНЕНИЕ
    // ===========================
    public void СохранитьКраболовки()
    {
        if (сохранениеОбъектов == null)
        {
            Debug.LogError("Нет ссылки на СохранениеИгровыхОбъектов");
            return;
        }

        ДанныеКраболовок данные = new ДанныеКраболовок();

        foreach (var obj in сохранениеОбъектов.всеОбъектыНаСцене)
        {
            Transform к1 = obj.transform.Find("Полнота");
            if (к1 == null) continue;

            Краболовка краб = к1.GetComponent<Краболовка>();
            if (краб == null) continue;

            ДанныеОднаКраболовка запись = new ДанныеОднаКраболовка();
            запись.УникальныйID = obj.IDОбъекта;

            foreach (var н in краб.наживки)
            {
                if (н.предмет == null) continue;

                СохранениеНаживки sn = new СохранениеНаживки();
                sn.предметID = н.предмет.name;
                sn.наживка = н.наживка;
                sn.стоимость = н.стоимость;

                запись.наживки.Add(sn);
            }

            данные.всеКраболовки.Add(запись);
        }

        string json = JsonUtility.ToJson(данные, true);
        File.WriteAllText(путьКФайлу, json);

        Debug.Log("Краболовки сохранены");
    }

    // ===========================
    // 🔵 ЗАГРУЗКА
    // ===========================
    public void ЗагрузитьКраболовки()
    {
        if (!File.Exists(путьКФайлу))
        {
            Debug.Log("Нет файла краболовок");
            return;
        }

        string json = File.ReadAllText(путьКФайлу);
        ДанныеКраболовок данные = JsonUtility.FromJson<ДанныеКраболовок>(json);

        Dictionary<string, ДанныеОднаКраболовка> словарь = new Dictionary<string, ДанныеОднаКраболовка>();

        foreach (var к in данные.всеКраболовки)
            словарь[к.УникальныйID] = к;

        foreach (var obj in сохранениеОбъектов.всеОбъектыНаСцене)
        {
            if (!словарь.ContainsKey(obj.IDОбъекта))
                continue;

            Transform к1 = obj.transform.Find("Полнота");
            if (к1 == null) continue;

            Краболовка краб = к1.GetComponent<Краболовка>();
            if (краб == null) continue;

            краб.наживки.Clear();

            var сохранение = словарь[obj.IDОбъекта];

            foreach (var sn in сохранение.наживки)
            {
                Предмет предмет;

                if (sn.наживка)
                    предмет = Resources.Load<Предмет>(sn.предметID);
                else
                    предмет = Resources.Load<Предмет>("Grab/" + sn.предметID);

                if (предмет == null)
                    continue;

                Наживка н = new Наживка();
                н.предмет = предмет;
                н.наживка = sn.наживка;
                н.стоимость = sn.стоимость;

                краб.наживки.Add(н);
            }

            // обновляем визуал
            foreach (var визуал in краб.заполненности)
            {
                if (визуал != null)
                    визуал.Обновить(краб.наживки, Краболовка.max);
            }
        }

        Debug.Log("Краболовки загружены");
    }
}