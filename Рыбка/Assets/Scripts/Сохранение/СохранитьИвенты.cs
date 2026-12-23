using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.IO;

public class СохранитьИвенты : MonoBehaviour
{
    public ИвентовыйСборник сборник;

    private string путьКФайлу;

    private IEnumerator Start()
    {
        // Сначала ИвентовыйСборник должен создать словарь состояний в своём Start().
        yield return null;
        ЗагрузитьИНТ();
    }

    private void Update()
    {
        if (сборник == null || string.IsNullOrEmpty(путьКФайлу)) return;

        // Обновляем остаток активного события в сохранении, чтобы повторная загрузка
        // не запускала дождь заново с полной длительностью.
        if (Time.unscaledTime >= следующееАвтосохранение)
        {
            следующееАвтосохранение = Time.unscaledTime + 1f;
            foreach (var state in сборник.состояния.Values)
            {
                if (state.активен)
                {
                    СохранитьИНТ();
                    break;
                }
            }
        }
    }

    private float следующееАвтосохранение;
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
        if (string.IsNullOrEmpty(путьКФайлу) || сборник == null || сборник.состояния == null)
            return;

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
        if (string.IsNullOrEmpty(путьКФайлу) || сборник == null || сборник.эвенты == null || !File.Exists(путьКФайлу))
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