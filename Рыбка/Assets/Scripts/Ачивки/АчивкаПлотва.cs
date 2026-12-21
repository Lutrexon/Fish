using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class АчивкаПлотва : MonoBehaviour
{
    public Ачивка плотва;
    // Start is called before the first frame update
    private void OnTriggerEnter(Collider other)
    {

        if (other.CompareTag("Крыша"))
        {
            print(22);
            СистемаАчивок.Instance.ДобавитьПрогресс(плотва, 1);
        }

    }
}
