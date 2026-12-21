using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ЗапуститьМузыкуДляМеню : MonoBehaviour
{
    public bool Музык;
    // Start is called before the first frame update
    void Start()
    {
        if (Музык)
        {
            if (МузыкальныйМенеджер.Instance != null)
                Time.timeScale = 1f;
            МузыкальныйМенеджер.Instance.Музыка("Меню");

        }
       

    }
    void OnEnable()
    {
        if (Музык)
            StartCoroutine(WaitAndPlay());
    }

    IEnumerator WaitAndPlay()
    {
        // ждём пока менеджер появится
        while (МузыкальныйМенеджер.Instance == null)
            yield return null;

        Time.timeScale = 1f;
        МузыкальныйМенеджер.Instance.Музыка("Меню");

        // ждём 0.2 секунды и запускаем ещё раз,
        // чтобы точно пробило даже при быстрых переходах сцен
        yield return new WaitForSeconds(0.4f);
        МузыкальныйМенеджер.Instance.Музыка("Меню");
        yield return new WaitForSeconds(0.4f);
        МузыкальныйМенеджер.Instance.Музыка("Меню");
        yield return new WaitForSeconds(0.4f);
        МузыкальныйМенеджер.Instance.Музыка("Меню");
    }
    public void Запуск()
    {
      
        МузыкальныйМенеджер.Instance.Музыка("Меню");
        Time.timeScale = 1f;


    }
    // Update is called once per frame
    void Update()
    {
        
    }
}
