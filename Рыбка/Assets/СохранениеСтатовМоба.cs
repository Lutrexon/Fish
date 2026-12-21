using System.Collections.Generic;
using System.IO;
using UnityEngine;

[System.Serializable]
public class ДанныеМобов
{
    public List<ДанныеОдинМоб> всеМобы = new List<ДанныеОдинМоб>();
}

[System.Serializable]
public class ДанныеОдинМоб
{
    public string УникальныйID;

    public float текущееХП;
    public float текущееЩит;
    public bool Щит;
    public bool мертв;

    public float таймерРанения;
    public bool вСтане;
    public bool оглушить;
}

public class СохранениеСтатовМоба : MonoBehaviour, ISaveable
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
        путьКФайлу = Path.Combine(папкаОбъектов, "mob_stats.json");
        Debug.Log("Файл мобов: " + путьКФайлу);
    }

    // ===========================
    // 🔴 СОХРАНЕНИЕ
    // ===========================

    public void Save()
    {
        СохранитьМобов();
    }

    public void Load()
    {
        ЗагрузитьМобов();
    }

    public void СохранитьМобов()
    {
        if (сохранениеОбъектов == null)
        {
            Debug.LogError("Нет ссылки на СохранениеИгровыхОбъектов");
            return;
        }

        ДанныеМобов данные = new ДанныеМобов();

        foreach (var obj in сохранениеОбъектов.всеОбъектыНаСцене)
        {
            МобЗдоровье моб = obj.GetComponent<МобЗдоровье>();
            if (моб == null) continue;

            ДанныеОдинМоб запись = new ДанныеОдинМоб();
            запись.УникальныйID = obj.IDОбъекта;

            запись.текущееХП = моб.текущееХП;
            запись.текущееЩит = моб.текущееЩит;
            запись.Щит = моб.Щит;
            запись.мертв = моб.мертв;

            ВрагПолучениеУрона урон = obj.GetComponent<ВрагПолучениеУрона>();
            if (урон != null)
            {
                запись.таймерРанения = урон.таймерРанения;
                запись.вСтане = урон.вСтане;
            }

            СтанХит стан = obj.GetComponent<СтанХит>();
            if (стан != null)
            {
                запись.оглушить = стан.оглушить;
            }

            данные.всеМобы.Add(запись);
        }

        string json = JsonUtility.ToJson(данные, true);
        File.WriteAllText(путьКФайлу, json);

        Debug.Log("Мобы сохранены");
    }

    // ===========================
    // 🔵 ЗАГРУЗКА
    // ===========================
    public void ЗагрузитьМобов()
    {
        if (!File.Exists(путьКФайлу))
        {
            Debug.Log("Нет файла мобов");
            return;
        }

        string json = File.ReadAllText(путьКФайлу);
        ДанныеМобов данные = JsonUtility.FromJson<ДанныеМобов>(json);

        Dictionary<string, ДанныеОдинМоб> словарь = new Dictionary<string, ДанныеОдинМоб>();

        foreach (var м in данные.всеМобы)
            словарь[м.УникальныйID] = м;

        foreach (var obj in сохранениеОбъектов.всеОбъектыНаСцене)
        {
            if (!словарь.ContainsKey(obj.IDОбъекта))
                continue;

            var сохранение = словарь[obj.IDОбъекта];

            МобЗдоровье моб = obj.GetComponent<МобЗдоровье>();
            if (моб != null)
            {
                моб.текущееХП = сохранение.текущееХП;
                моб.текущееЩит = сохранение.текущееЩит;
                моб.Щит = сохранение.Щит;
                моб.мертв = сохранение.мертв;
            }

            ВрагПолучениеУрона урон = obj.GetComponent<ВрагПолучениеУрона>();
            if (урон != null)
            {
                урон.таймерРанения = сохранение.таймерРанения;
                урон.вСтане = сохранение.вСтане;
            }

            СтанХит стан = obj.GetComponent<СтанХит>();
            if (стан != null)
            {
                стан.оглушить = сохранение.оглушить;
            }
        }

        Debug.Log("Мобы загружены");
    }
}