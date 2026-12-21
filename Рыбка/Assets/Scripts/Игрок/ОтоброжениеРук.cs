using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ОтоброжениеРук : MonoBehaviour
{
    public РучнаяЗаглушка заглушка;
    public GameObject Рука1;
    public GameObject Рука2;
    public Grabber grabber;
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (заглушка.заглушкаДляСбора)
        {
            Рука1.SetActive(false);
            Рука2.SetActive(false);
        }
        if (заглушка.заглушкаДляСбора == false)
        {
            Рука1.SetActive(true);
            Рука2.SetActive(true);
        }
        if (grabber.удерживаемыйRB != null)
        {
            Рука1.SetActive(false);
        }
       
    }
}
