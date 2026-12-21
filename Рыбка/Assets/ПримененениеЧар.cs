using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ПримененениеЧар : MonoBehaviour
{
    public СистемаЧар системаЧар;
    [Header("Тестовая чара")]
    public Чары чара;
    public КулДаунЧар кулдаунЧар;

    // Чтобы ловить только один объект игрока
   

    private void Start()
    {
        if (системаЧар == null)
        {
            GameObject игрок = GameObject.Find("СистемаЧарования"); // объект игрока
            if (игрок != null)
            {
                системаЧар = игрок.GetComponent<СистемаЧар>();
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        // Проверяем тег и чтобы мы не применяли чара дважды к одному объекту
        if (other.CompareTag("НашИгрок") && кулдаунЧар.МожноПрименять() )
        {
            системаЧар.ДобавитьЧары(чара);
            кулдаунЧар.ЗапуститьКулдаун();
          

        
        }
    }

 
}