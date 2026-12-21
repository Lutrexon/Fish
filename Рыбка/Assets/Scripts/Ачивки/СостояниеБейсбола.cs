using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class СостояниеБейсбола : MonoBehaviour
{

    public bool бейсбол;
    public bool бейсболвыполнен;
    private МобЗдоровье здоровье;

    public Ачивка сплэшхит;

    private void Start()
    {
        здоровье = GetComponent<МобЗдоровье>();
    }
    private void OnCollisionEnter(Collision collision)
    {
     

        if (collision.collider.CompareTag("Пол"))
        {
          
            бейсбол = false;
        }

    }

   


    private void OnTriggerEnter(Collider other)

    {
        if(здоровье.текущееХП <= 0)
        {
            return;
        }
        if (other.CompareTag("Вода"))
        {
            if (бейсбол)
            {
                if (!бейсболвыполнен)
                {
                    бейсболвыполнен = true;
                    СистемаАчивок.Instance.ДобавитьПрогресс(сплэшхит, 1);
                    print("Сплэш-хит");
                }
               
            }
          


        }
    }
}
