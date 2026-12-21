using UnityEngine;

public class ТелепортОтВылетов : MonoBehaviour
{
    [Header("Куда телепортировать игрока")]
    public Vector3 точкаТелепорта;
    public Vector3 точкаТелепортаОбычный;
    public Vector3 точкаТелепортаОбучение;

    [Header("Ссылка на игрока")]
    public CharacterController контроллерИгрока;

    public ГибельИгрокаПотеряКарт гибель;
    public МоделлерЛовли управление;
    public Удочка удочка;
    public СистемаСледованияПоЗдоровью система;
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            удочка = управление.активнаяУдочка;
               Vector3 pos = other.transform.position;
            ЗвуковойЭфект.Instance.ПроигратьЗвук3Д("УпалаВМоре", pos);

            гибель.ПотеряКарт();
            контроллерИгрока.enabled = false;
            контроллерИгрока.transform.position = точкаТелепорта;
            контроллерИгрока.enabled = true;
            управление.активнаяУдочка.Вернуть();
        }
    }

    public void Обучение()
    {

        контроллерИгрока.enabled = false;   // выключаем, иначе он отменит позицию
        контроллерИгрока.transform.position = точкаТелепортаОбучение;
        контроллерИгрока.enabled = true;    // включаем обратно


    }
    public void ОбычнаяИгра()
    {

        контроллерИгрока.enabled = false;   // выключаем, иначе он отменит позицию
        контроллерИгрока.transform.position = точкаТелепортаОбычный;
        контроллерИгрока.enabled = true;    // включаем обратно


    }
}