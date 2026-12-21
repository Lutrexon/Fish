using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.IO;

[System.Serializable]
public class СохранениеЗолота
{
    public float золото;
}

public class СохранитьЦену : MonoBehaviour
{
    private string путьКФайлу;

    public УстановитьЦену системаЗолота;

    private void Awake()
    {
        if (string.IsNullOrEmpty(СлотСохранения.текущийПутьСлота))
        {
            
            return;
        }
        string папкаОбъектов = Path.Combine(СлотСохранения.текущийПутьСлота, "Окружение");

        // 👉 создаём папку если её нет
        if (!Directory.Exists(папкаОбъектов))
            Directory.CreateDirectory(папкаОбъектов);
        путьКФайлу = Path.Combine(папкаОбъектов, "money.json");

      
    }

    public void СохранитьЗолото()
    {
        if (системаЗолота == null)
        {
        
            return;
        }

        СохранениеЗолота данные = new СохранениеЗолота();
        данные.золото = системаЗолота.золото;

        string json = JsonUtility.ToJson(данные, true);

        File.WriteAllText(путьКФайлу, json);

       
    }

    public void ЗагрузитьЗолото()
    {
        if (!File.Exists(путьКФайлу))
        {
            
            return;
        }

        string json = File.ReadAllText(путьКФайлу);

        СохранениеЗолота данные = JsonUtility.FromJson<СохранениеЗолота>(json);

        системаЗолота.золото = данные.золото;
        системаЗолота.ОбновитьТекст();

      
    }

}
