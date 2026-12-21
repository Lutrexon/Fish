using UnityEngine;
using System.IO;
using System.Collections.Generic;

[System.Serializable]
public class ДанныеСлотаЧар
{
    public string idЧары;
    public float длительность;
    public float текущееВремя;
    public int тир;
}

[System.Serializable]
public class ДанныеЧар
{
    public List<ДанныеСлотаЧар> слоты = new List<ДанныеСлотаЧар>();
}
public class СохранитьЧары : MonoBehaviour
{
    public List<Чары> базаЧар;
    private string путьКФайлу;
    public СистемаЧар системаЧар;

    private void Awake()
    {
        if (string.IsNullOrEmpty(СлотСохранения.текущийПутьСлота))
        {
        
            return;
        }
        string папкаОбъектов = Path.Combine(СлотСохранения.текущийПутьСлота, "Игрок");

        // 👉 создаём папку если её нет
        if (!Directory.Exists(папкаОбъектов))
            Directory.CreateDirectory(папкаОбъектов);
        путьКФайлу = Path.Combine(папкаОбъектов, "char.json");

       
    }
    public void Start()
    {
        Загрузить(системаЧар);
    }
    public void Сохранить(СистемаЧар система)
    {
        ДанныеЧар данные = new ДанныеЧар();

        foreach (var слот in система.активныеСлоты)
        {
            if (слот == null || слот.текущаяЧара == null)
                continue;

            ДанныеСлотаЧар д = new ДанныеСлотаЧар();
            д.idЧары = слот.текущаяЧара.name;
            д.длительность = слот.длительность;
            д.текущееВремя = слот.текущееВремя;
            д.тир = слот.ТекущийТир;

            данные.слоты.Add(д);
        }

        string json = JsonUtility.ToJson(данные, true);
        File.WriteAllText(путьКФайлу, json);

    
    }
    public void Загрузить(СистемаЧар система)
    {
        if (!File.Exists(путьКФайлу))
            return;

        string json = File.ReadAllText(путьКФайлу);
        ДанныеЧар данные = JsonUtility.FromJson<ДанныеЧар>(json);

        foreach (var д in данные.слоты)
        {
            Чары чара = базаЧар.Find(c => c.name == д.idЧары);

            if (чара == null)
            {
                continue;
            }

            система.ДобавитьЧары(чара);

            // берём последний добавленный слот
            var слот = система.активныеСлоты[система.активныеСлоты.Count - 1];

            слот.ОбновитьВремя(д.текущееВремя);

            // восстанавливаем тир
            for (int i = 1; i < д.тир; i++)
                слот.ПовыситьТир();
        }

        
    }
}

