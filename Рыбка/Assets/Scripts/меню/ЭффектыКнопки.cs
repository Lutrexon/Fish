using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class ЭффектыКнопки : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
    public bool Юай = true;


    // Start is called before the first frame update
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (Юай)
        {
            ЗвуковойЭфект.Instance.ПроигратьЗвук2Д("НавелиМышку");
        }
        else
        {
            ЗвуковойЭфект.Instance.ПроигратьЗвук2Д("Мышка");
        }
    }

    // Этот метод сработает при клике на кнопку
    public void OnPointerClick(PointerEventData eventData)
    {
        if (Юай)
        {
            ЗвуковойЭфект.Instance.ПроигратьЗвук2Д("НажалиКнопку");
        }
        else
        {
            ЗвуковойЭфект.Instance.ПроигратьЗвук2Д("Нажатие");
        }
    }
}
