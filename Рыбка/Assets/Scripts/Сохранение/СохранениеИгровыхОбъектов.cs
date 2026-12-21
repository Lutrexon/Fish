using System.Collections.Generic;
using System.IO;
using UnityEngine;

[System.Serializable]
public class СохранениеОбъекта
{
    public string УникальныйID;
    public string ТипID;
    public string IDОбъекта;
    public Vector3 Позиция;
}

[System.Serializable]
public class СохранениеВсехОбъектов
{
    public List<СохранениеОбъекта> всеОбъекты = new List<СохранениеОбъекта>();
}

public class СохранениеИгровыхОбъектов : MonoBehaviour
{
    [Header("Список всех объектов на сцене (для инспектора)")]
    public List<СохраняемыйОбъект> всеОбъектыНаСцене = new List<СохраняемыйОбъект>();
    [Header("Префабы для спавна объектов по ID (обязательно настоящие prefab)")]
    public List<СохраняемыйОбъект> префабы;
    public SaveManager saveManager;

    private string путьКФайлу;

  

    private void Awake()
    {
        if (string.IsNullOrEmpty(СлотСохранения.текущийПутьСлота))
            return;

        string папкаОбъектов = Path.Combine(СлотСохранения.текущийПутьСлота, "Объект");

        // 👉 создаём папку если её нет
        if (!Directory.Exists(папкаОбъектов))
            Directory.CreateDirectory(папкаОбъектов);

        путьКФайлу = Path.Combine(папкаОбъектов, "scene_objects.json");

        Debug.Log("Файл объектов этого слота: " + путьКФайлу);
    }




    private void Start()
    {
        ОбновитьСписокОбъектов();
        ЗагрузитьОбъекты();
    }

    private List<СохраняемыйОбъект> ПолучитьВсеОбъектыНаСцене()
    {
        return new List<СохраняемыйОбъект>(FindObjectsOfType<СохраняемыйОбъект>());
    }

    public void ОбновитьСписокОбъектов()
    {
        всеОбъектыНаСцене = ПолучитьВсеОбъектыНаСцене();
    }

    public void СохранитьОбъекты()
    {
        ОбновитьСписокОбъектов();

        СохранениеВсехОбъектов данные = new СохранениеВсехОбъектов();

        foreach (var obj in всеОбъектыНаСцене)
        {
            if (string.IsNullOrEmpty(obj.IDОбъекта))
            {
                obj.IDОбъекта = System.Guid.NewGuid().ToString();
            }

            СохранениеОбъекта save = new СохранениеОбъекта
            {
                УникальныйID = obj.IDОбъекта,
                ТипID = obj.ТипID,
                Позиция = obj.ПолучитьПозицию()
            };

          

            данные.всеОбъекты.Add(save);
        }
        saveManager.SaveAll();
        string json = JsonUtility.ToJson(данные, true);
        File.WriteAllText(путьКФайлу, json);

        Debug.Log("Объекты сохранены: " + путьКФайлу);
    }

    public void ЗагрузитьОбъекты()
    {
        if (!File.Exists(путьКФайлу))
        {
            Debug.Log("Файл сохранения объектов не найден.");
            return;
        }

        string json = File.ReadAllText(путьКФайлу);
        СохранениеВсехОбъектов данные = JsonUtility.FromJson<СохранениеВсехОбъектов>(json);

        Dictionary<string, СохранениеОбъекта> сохраненные = new Dictionary<string, СохранениеОбъекта>();
        foreach (var obj in данные.всеОбъекты)
            сохраненные[obj.УникальныйID] = obj;

        List<СохраняемыйОбъект> текущиеОбъекты = ПолучитьВсеОбъектыНаСцене();

        Dictionary<string, СохраняемыйОбъект> объектыНаСцене = new Dictionary<string, СохраняемыйОбъект>();
        foreach (var obj in текущиеОбъекты)
            объектыНаСцене[obj.IDОбъекта] = obj;

        foreach (var с in сохраненные.Values)
        {
            if (объектыНаСцене.ContainsKey(с.УникальныйID))
            {
                объектыНаСцене[с.УникальныйID].УстановитьПозицию(с.Позиция);
            }
            else
            {
                var prefab = префабы.Find(p => p.ТипID == с.ТипID);

                if (prefab != null)
                {
                    СохраняемыйОбъект spawned = Instantiate(prefab, с.Позиция, Quaternion.identity);
                    spawned.IDОбъекта = с.УникальныйID;

                  

                    всеОбъектыНаСцене.Add(spawned);
                    Debug.Log("Создан объект с ID " + с.УникальныйID);
                }
                else
                {
                    Debug.LogWarning("Нет префаба для ID " + с.ТипID);
                }
            }
        }

        foreach (var obj in текущиеОбъекты)
        {
            if (!сохраненные.ContainsKey(obj.IDОбъекта))
            {
                Debug.Log("Удаляем объект с ID " + obj.IDОбъекта);
                Destroy(obj.gameObject);
            }
        }
      
        ОбновитьСписокОбъектов();
        saveManager.LoadAll();
    }

    public string СгенерироватьУникальныйID()
    {
        HashSet<string> существующиеID = new HashSet<string>();

        foreach (var obj in ПолучитьВсеОбъектыНаСцене())
        {
            if (!string.IsNullOrEmpty(obj.IDОбъекта))
                существующиеID.Add(obj.IDОбъекта);
        }

        string новыйID;

        do
        {
            новыйID = System.Guid.NewGuid().ToString();
        }
        while (существующиеID.Contains(новыйID));

        return новыйID;
    }

    public void УдалитьОбъектыСердца()
    {
        List<СохраняемыйОбъект> дляУдаления = new List<СохраняемыйОбъект>();

        foreach (var obj in всеОбъектыНаСцене)
        {
            if (obj.ТипID == "Сердце")
            {
                дляУдаления.Add(obj);
            }
        }

        foreach (var obj in дляУдаления)
        {
            Debug.Log("Удаляем объект Сердце с ID: " + obj.IDОбъекта);

            всеОбъектыНаСцене.Remove(obj);

            if (obj != null && obj.gameObject != null)
                Destroy(obj.gameObject);
        }

        СохранитьОбъекты();
    }
}