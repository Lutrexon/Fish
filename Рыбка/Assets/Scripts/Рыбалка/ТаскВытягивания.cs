using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ТаскВытягивания : MonoBehaviour
{
    [Header("Настройки задания")]
    public Camera playerCamera;
    public float уголВверх = 30f;        // угол вверх
    public float уголВниз = 30f;         // угол вниз
    public float уголПоворота = 30f;     // угол для влево/вправо относительно стартового
    public float скоростьПлавности = 1f; // макс скорость движения камеры за кадр

    private float стартовыйУголX;
    private float стартовыйУголY;
    private float предыдущийУголX;
    private float предыдущийУголY;

    private bool выполненоВверх = false;
    private bool выполненоВниз = false;
    private bool выполненоВлево = false;
    private bool выполненоВправо = false;



    private float прогрессВверх = 0f;
    private float прогрессВниз = 0f;
    private float прогрессВлево = 0f;
    private float прогрессВправо = 0f;

    [Header("Настройки задания")]
    public float минУголВлево = 50f;
    public float максУголВлево = 70f;
    public float минУголВправо = 50f;
    public float максУголВправо = 70f;



    void Start()
    {
        if (playerCamera == null) playerCamera = Camera.main;

        стартовыйУголX = playerCamera.transform.eulerAngles.x;
        стартовыйУголY = playerCamera.transform.eulerAngles.y;

        предыдущийУголX = стартовыйУголX;
        предыдущийУголY = стартовыйУголY;
    }

    void Update()
    {
        float текущийУголX = playerCamera.transform.eulerAngles.x;
        float текущийУголY = playerCamera.transform.eulerAngles.y;

        // Переводим углы 0-360 в -180..180
        if (текущийУголX > 180f) текущийУголX -= 360f;
        if (текущийУголY > 180f) текущийУголY -= 360f;

      

        // Разница углов за кадр (скорость движения камеры)
        float скоростьX = текущийУголX - предыдущийУголX;
        float скоростьY = текущийУголY - предыдущийУголY;

        // Проверка на плавность
        bool плавноX = Mathf.Abs(скоростьX) <= скоростьПлавности;
        bool плавноY = Mathf.Abs(скоростьY) <= скоростьПлавности;

        // Вверх
        if (!выполненоВверх)
        {
            float delta = стартовыйУголX - текущийУголX; // насколько поднялась камера
            if (delta > уголВверх && плавноX)
            {
                выполненоВверх = true;
                прогрессВверх = delta; // сохраняем достигнутый прогресс
            }
        }

        // Вниз
        if (!выполненоВниз)
        {
            float delta = текущийУголX - стартовыйУголX;
            if (delta > уголПоворота && плавноX)
            {
                выполненоВниз = true;
                прогрессВниз = delta; // сохраняем, чтобы потом использовать как старт для нового задания
            }
        }

        // Влево
        if (!выполненоВлево)
        {
            float разницаY = Mathf.DeltaAngle(стартовыйУголY, текущийУголY); // учитываем 0..360
            float absРазница = Mathf.Abs(разницаY);
            if (разницаY < 0 && absРазница >= минУголВлево && absРазница <= максУголВлево && плавноY)
            {
                выполненоВлево = true;
                прогрессВлево = absРазница;
            }
        }

        // Вправо
        if (!выполненоВправо)
        {
            float разницаY = Mathf.DeltaAngle(стартовыйУголY, текущийУголY);
            if (разницаY > 0 && разницаY >= минУголВправо && разницаY <= максУголВправо && плавноY)
            {
                выполненоВправо = true;
                прогрессВправо = разницаY;
            }
        }


        предыдущийУголX = текущийУголX;
        предыдущийУголY = текущийУголY;
    }

    // Методы для системы мастера
    public bool ВыполненоВверх()
    {
        if (выполненоВверх)
        {
            выполненоВверх = false; // сброс после фиксации успеха
            Debug.Log("Задание: камера вверх выполнено");
            return true;
        }
        return false;
    }

    public bool ВыполненоВниз()
    {
        if (выполненоВниз)
        {
            выполненоВниз = false;
            Debug.Log("Задание: камера вниз выполнено");
            return true;
        }
        return false;
    }

    public bool ВыполненоВлево()
    {
        if (выполненоВлево)
        {
            выполненоВлево = false;
            Debug.Log("Задание: поворот налево выполнено");
            return true;
        }
        return false;
    }

    public bool ВыполненоВправо()
    {
        if (выполненоВправо)
        {
            выполненоВправо = false;
            Debug.Log("Задание: поворот направо выполнено");
            return true;
        }
        return false;
    }


    public void НачатьНовоеЗадание()
    {
        // учитываем предыдущий прогресс по каждой оси
      
        стартовыйУголY = playerCamera.transform.eulerAngles.y - прогрессВлево + прогрессВправо;

        if (стартовыйУголY > 180f) стартовыйУголY -= 360f;

        предыдущийУголY = стартовыйУголY;

        выполненоВверх = выполненоВниз = выполненоВлево = выполненоВправо = false;
    }

    public void СброситьСтартовыеУглы()
    {
        float y = playerCamera.transform.eulerAngles.y;
        if (y > 180f) y -= 360f;

        // ❌ X не фиксируем вообще
        стартовыйУголY = y;
        предыдущийУголY = y;

        // Обнуляем вертикаль, чтобы она не влияла
        стартовыйУголX = 0f;
        предыдущийУголX = 0f;

        прогрессВверх = 0f;
        прогрессВниз = 0f;
        прогрессВлево = 0f;
        прогрессВправо = 0f;

        выполненоВверх = false;
        выполненоВниз = false;
        выполненоВлево = false;
        выполненоВправо = false;
    }

}