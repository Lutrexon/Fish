using System.Collections.Generic;
using UnityEngine;
using System.IO;

public class СохранитьИвенты : MonoBehaviour
{
    public ИвентовыйСборник сборник;

    private string путьКФайлу;

    private void Start()
    {
        ЗагрузитьИНТ();
    }
    void Awake()
    {
        if (string.IsNullOrEmpty(СлотСохранения.текущийПутьСлота))
        {
           
            return;
        }
        string папкаОбъектов = Path.Combine(СлотСохранения.текущийПутьСлота, "Окружение");

        // 👉 создаём папку если её нет
        if (!Directory.Exists(папкаОбъектов))
            Directory.CreateDirectory(папкаОбъектов);
        // Путь к файлу в текущем слоте
        путьКФайлу = Path.Combine(папкаОбъектов, "events.json");
       
    }

    public void СохранитьИНТ()
    {
        СохранениеИвентов save = new СохранениеИвентов();

        foreach (var пара in сборник.состояния)
        {
            var эвент = пара.Key;
            var state = пара.Value;

            ДанныеИвента d = new ДанныеИвента();

            d.id = эвент.id;
            d.активен = state.активен;
            d.срабатыванийСегодня = state.срабатыванийСегодня;
            d.следующийЧек = state.следующийЧек;
            d.осталосьЧасов = state.осталосьЧасов;

            save.эвенты.Add(d);
        }

        string json = JsonUtility.ToJson(save, true);
        File.WriteAllText(путьКФайлу, json);
    }
    public void ЗагрузитьИНТ()
    {
        if (!File.Exists(путьКФайлу))
            return;

        string json = File.ReadAllText(путьКФайлу);
        СохранениеИвентов save = JsonUtility.FromJson<СохранениеИвентов>(json);

        foreach (var data in save.эвенты)
        {
            foreach (var эвент in сборник.эвенты)
            {
                if (эвент.id != data.id)
                    continue;

                var state = сборник.состояния[эвент];

                state.активен = data.активен;
                state.срабатыванийСегодня = data.срабатыванийСегодня;
                state.следующийЧек = data.следующийЧек;
                state.осталосьЧасов = data.осталосьЧасов;

                if (state.активен)
                    сборник.ВосстановитьЭвент(эвент, state);
            }
        }
    }
}