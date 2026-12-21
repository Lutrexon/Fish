using System.Collections;
using System.Collections.Generic;
using UnityEngine;



[System.Serializable]
public struct ЗвуковыеЭфекты
{
    public string айди;
    public AudioClip[] звуки;
}
public class БиблиотекаЗвуков : MonoBehaviour
{
    public ЗвуковыеЭфекты[] эфекты;

    public AudioClip ПолучитьЗвук(string name)
    {
        foreach(var звук in эфекты)
        {
            if(звук.айди == name)
            {
                return звук.звуки[Random.Range(0, звук.звуки.Length)];
            }


          
        }
        return null;
    }
}
