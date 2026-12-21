using UnityEngine;

public class ДубинкаУдар : MonoBehaviour
{
    [Header("Настройки урона")]
    public float урон = 25f;

    [Header("Ранение врага")]
    public float силаОтталкивания = 6f;
    public float времяСтанна = 0.7f;
    public Transform игрок;




    private void OnTriggerEnter(Collider other)
    {
        // 🛡️ УДАР ПО ЩИТУ
        if (other.CompareTag("Сталь"))
        {
            ЗвуковойЭфект.Instance.ПроигратьЗвук3Д(
                "УдарПоЩиту",
                transform.position
            );
            return;
        }

        // 👹 УДАР ПО ВРАГУ
        if (other.CompareTag("Враг"))
        {
            ВрагПолучениеУрона враг = other.GetComponent<ВрагПолучениеУрона>();
            if (враг != null)
            {
               
                // направление удара: от игрока к врагу
                Vector3 dir = (other.transform.position - transform.position);
                dir.y = 0f;

             

                враг.ПолучитьУрон(
                    игрок.transform,   // ✅ ИСТОЧНИК — ИГРОК
                    силаОтталкивания,
                    4.5f,
                    времяСтанна, урон
                );
            }
            return;
        }

        // 🐟 УДАР ПО РЫБЕ
        if (!other.CompareTag("Рыба"))
            return;

        МобЗдоровье хп = other.GetComponent<МобЗдоровье>();
        if (хп != null)
        {
            хп.Урон(урон, false, true);
        }


        СостояниеБейсбола бсб = other.GetComponent<СостояниеБейсбола>();
        if(бсб != null)
        {
            бсб.бейсбол = true;

        }



        Рыба рыбаСкрипт = other.GetComponent<Рыба>();
        if (рыбаСкрипт != null)
        {



            GameObject игрок = GameObject.Find("Player");
            if (игрок != null)
            {
                рыбаСкрипт.Оттолкнуть(
                    игрок.transform,
                    силаОтталкивания: 3,
                    кулдаун: 0.5f
                );
            }
        }
    }
}