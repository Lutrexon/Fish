using System.Collections;
using System.Collections.Generic;
using UnityEngine;



public class МузыкальныйГромофон : MonoBehaviour
{

    public МоделлерЛовли моделлер;


    private void Start()
    {
       
            МузыкальныйМенеджер.Instance.Музыка("Main");
        Time.timeScale = 1f;



    }



}
