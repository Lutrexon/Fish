using UnityEngine;
using UnityEngine.EventSystems;

public class СлотМенюВизуалПродавец : MonoBehaviour, IPointerClickHandler
{
    private ИнвентарьМенюПродавец родительИнвентаря;
    public СлотМеню слот;

    private void Awake()
    {
        родительИнвентаря = GetComponentInParent<ИнвентарьМенюПродавец>();

        if (родительИнвентаря == null)
            Debug.LogWarning("Не найден ИнвентарьМеню в родителях слота!");
        if (слот == null)
            Debug.LogWarning("Не найден СлотМеню на этом объекте!");
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (родительИнвентаря != null && слот != null)
        {
            родительИнвентаря.КупитьПредмет(слот);
        }
    }
}
