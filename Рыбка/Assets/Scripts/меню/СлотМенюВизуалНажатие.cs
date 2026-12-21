using UnityEngine;
using UnityEngine.EventSystems;

public class СлотМенюВизуалНажатие : MonoBehaviour, IPointerClickHandler
{
    private ИнвентарьМеню родительИнвентаря;
    public СлотМеню слот;

    private void Awake()
    {
        родительИнвентаря = GetComponentInParent<ИнвентарьМеню>();

        if (родительИнвентаря == null)
            Debug.LogWarning("Не найден ИнвентарьМеню в родителях слота!");
        if (слот == null)
            Debug.LogWarning("Не найден СлотМеню на этом объекте!");
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (родительИнвентаря != null && слот != null)
        {
            родительИнвентаря.ПоказатьПояснения(слот);
        }
    }
}