using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ОбменКоллайдерами : MonoBehaviour
{
    public МобЗдоровье рыбаЗдоровье;
    public BoxCollider Рыба;
    public bool отключить;

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if(рыбаЗдоровье.текущееХП <= 0 && !отключить)
        {
            отключить = true;
            Рыба.enabled = false;
            
        }
    }
}
