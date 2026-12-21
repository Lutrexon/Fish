using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Оглушение : MonoBehaviour
{
    [Header("Орбита")]
    public Transform орбита;
    public float скоростьОрбиты = 30f;

    [Header("Звезды")]
    public List<Transform> звезды = new List<Transform>();
    public float скоростьЗвезд = 60f;


    public void OnEnable()
    {
        StartCoroutine(КрутитьВечно());
    }
    void Start()
    {
        StartCoroutine(КрутитьВечно());
    }

    IEnumerator КрутитьВечно()
    {
        while (true)
        {
            // ===== ОРБИТА (Y) =====
            if (орбита != null)
            {
                орбита.Rotate(0f, -скоростьОрбиты * Time.deltaTime, 0f);
            }

            // ===== ЗВЕЗДЫ (Z) =====
            for (int i = 0; i < звезды.Count; i++)
            {
                if (звезды[i] != null)
                {
                    звезды[i].Rotate(0f, 0f, -скоростьЗвезд * Time.deltaTime);
                }
            }

            yield return null; // один кадр — минимальная нагрузка
        }
    }
}