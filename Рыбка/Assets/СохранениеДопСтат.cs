using System.Collections.Generic;
using System.IO;
using UnityEngine;

[System.Serializable]
public class ДанныеДопСтатов
{
    public List<ДанныеОдинОбъект> все = new List<ДанныеОдинОбъект>();
}

[System.Serializable]
public class ДанныеОдинОбъект
{
    public string УникальныйID;

    public bool вПроцессеПоявления;
    public bool появился;

    public List<string> активныеШмотки;
}

public class СохранениеДопСтат : MonoBehaviour, ISaveable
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
        путьКФайлу = Path.Combine(папкаОбъектов, "extra_stats.json");
        Debug.Log("Файл доп статов: " + путьКФайлу);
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

        ДанныеДопСтатов данные = new ДанныеДопСтатов();

        foreach (var obj in сохранениеОбъектов.всеОбъектыНаСцене)
        {
            ДанныеОдинОбъект запись = new ДанныеОдинОбъект();
            запись.УникальныйID = obj.IDОбъекта;

            // --- ВРАГ ПОЯВЛЕНИЕ ---
            ВрагПоявление враг = obj.GetComponent<ВрагПоявление>();
            if (враг != null)
            {
                запись.вПроцессеПоявления = враг.вПроцессеПоявления;
                запись.появился = враг.появился;
            }

            // --- ШМОТ ---
            Transform t1 = obj.transform.Find("Череп");
            Transform t2 = t1 != null ? t1.Find("Череп") : null;

            if (t2 != null)
            {
                СколькоСтоитШмот шмот = t2.GetComponent<СколькоСтоитШмот>();

                if (шмот != null)
                {
                    запись.активныеШмотки = new List<string>();

                    foreach (var objShmot in шмот.активныеШмотки)
                    {
                        if (objShmot != null)
                            запись.активныеШмотки.Add(objShmot.name);
                    }
                }
            }

            данные.все.Add(запись);
        }

        string json = JsonUtility.ToJson(данные, true);
        File.WriteAllText(путьКФайлу, json);

        Debug.Log("Доп статы сохранены");
    }

    // ===========================
    // 🔵 ЗАГРУЗКА
    // ===========================
    public void Загрузить()
    {
        if (!File.Exists(путьКФайлу))
        {
            Debug.Log("Нет файла доп статов");
            return;
        }

        string json = File.ReadAllText(путьКФайлу);
        ДанныеДопСтатов данные = JsonUtility.FromJson<ДанныеДопСтатов>(json);

        Dictionary<string, ДанныеОдинОбъект> словарь = new Dictionary<string, ДанныеОдинОбъект>();

        foreach (var д in данные.все)
            словарь[д.УникальныйID] = д;

        foreach (var obj in сохранениеОбъектов.всеОбъектыНаСцене)
        {
            if (!словарь.ContainsKey(obj.IDОбъекта))
                continue;

            var сохранение = словарь[obj.IDОбъекта];

            // --- ВРАГ ПОЯВЛЕНИЕ ---
            ВрагПоявление враг = obj.GetComponent<ВрагПоявление>();
            if (враг != null)
            {
                враг.вПроцессеПоявления = сохранение.вПроцессеПоявления;
                враг.появился = сохранение.появился;
            }

            // --- ШМОТ ---
            Transform t1 = obj.transform.Find("Череп");
            Transform t2 = t1 != null ? t1.Find("Череп") : null;

            if (t2 != null)
            {
                СколькоСтоитШмот шмот = t2.GetComponent<СколькоСтоитШмот>();

                if (шмот != null)
                {
                    шмот.активныеШмотки.Clear();

                    if (сохранение.активныеШмотки != null)
                    {
                        foreach (string имя in сохранение.активныеШмотки)
                        {
                            GameObject найден = шмот.шмотки.Find(x => x.name == имя);

                            if (найден != null)
                            {
                                найден.SetActive(true);
                                шмот.активныеШмотки.Add(найден);
                            }
                        }
                    }
                }
            }
        }

        Debug.Log("Доп статы загружены");
    }
}