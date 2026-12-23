using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class ЭффектыКнопки : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
    public bool Юай = true;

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

    // В торговых меню звук клика отключён: там его заменяют
    // звуки успешной покупки/продажи или отказа.
    public void OnPointerClick(PointerEventData eventData)
    {
        if (GetComponentInParent<ИнвентарьМенюПродавец>() != null ||
            GetComponentInParent<ИнвентарьМенюПокупатель>() != null)
        {
            return;
        }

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
