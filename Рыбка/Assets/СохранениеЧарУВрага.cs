using System.Collections.Generic;
using System.IO;
using UnityEngine;

[System.Serializable]
public class ДанныеСлотаЧарВраг
{
    public string idЧары;
    public int тир;
    public float текущееВремя;
}

[System.Serializable]
public class ДанныеЧарВрага
{
    public string idОбъекта;
    public List<ДанныеСлотаЧарВраг> слоты = new List<ДанныеСлотаЧарВраг>();
}

[System.Serializable]
public class СохранениеЧарВрагов
{
    public List<ДанныеЧарВрага> все = new List<ДанныеЧарВрага>();
}

public class СохранениеЧарУВрага : MonoBehaviour, ISaveable
{

    public СохранениеИгровыхОбъектов системаОбъектов;

    private string путь;
    public List<Чары> базаЧар;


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


      
        путь = Path.Combine(папкаОбъектов, "enemy_chars.json");
    }

    public void Save()
    {
        СохранитьЧарыВрагов();
    }

    public void Load()
    {
        ЗагрузитьЧарыВрагов();
    }
    // ================== СОХРАНЕНИЕ ==================
    public void СохранитьЧарыВрагов()
    {
        if (системаОбъектов == null)
        {
            Debug.LogError("Нет ссылки на СохранениеИгровыхОбъектов");
            return;
        }

        СохранениеЧарВрагов данные = new СохранениеЧарВрагов();

        foreach (var obj in системаОбъектов.всеОбъектыНаСцене)
        {
            if (obj == null) continue;

            СистемаЧар системаЧар = obj.GetComponent<СистемаЧар>();
            if (системаЧар == null) continue;

            if (системаЧар.активныеСлоты.Count == 0) continue;

            ДанныеЧарВрага запись = new ДанныеЧарВрага();
            запись.idОбъекта = obj.IDОбъекта;

            foreach (var слот in системаЧар.активныеСлоты)
            {
                if (слот == null || слот.текущаяЧара == null) continue;

                ДанныеСлотаЧарВраг s = new ДанныеСлотаЧарВраг();
                s.idЧары = слот.текущаяЧара.name;
                s.тир = слот.ТекущийТир;
                s.текущееВремя = слот.текущееВремя;

                запись.слоты.Add(s);
            }

            данные.все.Add(запись);
        }

        string json = JsonUtility.ToJson(данные, true);
        File.WriteAllText(путь, json);

        Debug.Log("Чары врагов сохранены");
    }

    // ================== ЗАГРУЗКА ==================
    public void ЗагрузитьЧарыВрагов()
    {
        if (!File.Exists(путь))
        {
            Debug.Log("Нет файла чар врагов");
            return;
        }

        string json = File.ReadAllText(путь);
        СохранениеЧарВрагов данные = JsonUtility.FromJson<СохранениеЧарВрагов>(json);

        Dictionary<string, ДанныеЧарВрага> словарь = new Dictionary<string, ДанныеЧарВрага>();

        foreach (var d in данные.все)
            словарь[d.idОбъекта] = d;

        foreach (var obj in системаОбъектов.всеОбъектыНаСцене)
        {
            if (obj == null) continue;

            if (!словарь.ContainsKey(obj.IDОбъекта)) continue;

            СистемаЧар системаЧар = obj.GetComponent<СистемаЧар>();
            if (системаЧар == null) continue;

            var данныеЧар = словарь[obj.IDОбъекта];

            foreach (var слотДанных in данныеЧар.слоты)
            {
                Debug.Log("Пытаюсь загрузить чару: " + слотДанных.idЧары);

                Чары чара = базаЧар.Find(c => c.name == слотДанных.idЧары);

                if (чара == null)
                {
                    Debug.LogError("НЕ НАЙДЕНА ЧАРА: " + слотДанных.idЧары);
                    continue;
                }

                системаЧар.ДобавитьЧары(чара);

                // берём последний добавленный слот
                var слот = системаЧар.активныеСлоты[системаЧар.активныеСлоты.Count - 1];

                слот.ОбновитьВремя(слотДанных.текущееВремя);

                // потом тир правильно
                for (int i = 1; i < слотДанных.тир; i++)
                {
                    слот.ПовыситьТир();
                }
            }
        }

        Debug.Log("Чары врагов загружены");
    }
}