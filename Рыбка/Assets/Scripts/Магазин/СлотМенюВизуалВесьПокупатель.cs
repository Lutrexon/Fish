using UnityEngine;
using UnityEngine.EventSystems;

public class СлотМенюВизуалВесьПокупатель : MonoBehaviour, IPointerClickHandler
{

    public ИнвентарьМенюПокупатель родительИнвентаряМагазин;
    public СлотМеню слот;

    private void Awake()
    {
        родительИнвентаряМагазин = GetComponentInParent<ИнвентарьМенюПокупатель>();

        if (родительИнвентаряМагазин == null)
            Debug.LogWarning("Не найден ИнвентарьМеню в родителях слота!");
        if (слот == null)
            Debug.LogWarning("Не найден СлотМеню на этом объекте!");
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        // Проверяем только левую кнопку мыши
        if (eventData.button != PointerEventData.InputButton.Right)
            return;

        if (родительИнвентаряМагазин != null && слот != null)
        {
            родительИнвентаряМагазин.ПродатьВсеПредметы(слот);
        }
    }
}
