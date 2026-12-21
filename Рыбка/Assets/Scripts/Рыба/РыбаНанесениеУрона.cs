using UnityEngine;

public class РыбаНанесениеУрона : MonoBehaviour
{
    [Header("Настройки урона")]
    public float урон = 10f;
    public СистемаСледованияПоЗдоровью системаСледования;

  

    private void Start()
    {
        if (системаСледования == null)
        {
            GameObject игрок = GameObject.Find("Синий"); // объект игрока
            if (игрок != null)
            {
                системаСледования = игрок.GetComponent<СистемаСледованияПоЗдоровью>();
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (системаСледования != null)
            {
                системаСледования.НанесениеУрона(урон, true);
            }
        }
    }
}