using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections;

public class СлотМенюВизуал : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public ИнвентарьМеню родительИнвентаря;
    public ИнвентарьМенюПокупатель родительИнвентаряМагазин;
    public ИнвентарьМенюПродавец продавец;
    public СлотМеню слот;

    [Header("Объект, который увеличивать")]
    public Transform цельДляМасштабирования; // <-- сюда можно drag & drop любой объект

    private Vector3 исходныйРазмер;
    public Vector3 масштабПриНаведении = new Vector3(1.2f, 1.2f, 1f);
    public float времяАнимации = 0.2f;
    public bool Магазинный;
    public bool Продавец;

    private Coroutine анимация;

    private void OnEnable()
    {
        цельДляМасштабирования.localScale = исходныйРазмер;
    }
    private void Awake()
    {
        родительИнвентаря = GetComponentInParent<ИнвентарьМеню>();
        if (Продавец)
        {
            продавец = GetComponentInParent<ИнвентарьМенюПродавец>();


           
        }
        if (Магазинный)
        {
            родительИнвентаряМагазин = GetComponentInParent<ИнвентарьМенюПокупатель>();

           

        }
        if (родительИнвентаря == null)
            Debug.LogWarning("Не найден ИнвентарьМеню в родителях слота!");
        if (слот == null)
            Debug.LogWarning("Не найден СлотМеню на этом объекте!");
        if (цельДляМасштабирования == null)
            цельДляМасштабирования = transform; // по умолчанию сам слот

        исходныйРазмер = цельДляМасштабирования.localScale;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        ЗапуститьАнимацию(масштабПриНаведении);

        if (Продавец)
        {
            продавец?.ПоказатьПодсказку(слот);
            return;
        }
        if (Магазинный)
        {
            родительИнвентаряМагазин?.ПоказатьПодсказку(слот);



        }
        else
        {
            родительИнвентаря?.ПоказатьПодсказку(слот);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        ЗапуститьАнимацию(исходныйРазмер);

        if (Продавец)
        {
            продавец?.СкрытьПодсказку();
            return;
        }
        if (Магазинный)
        {
            родительИнвентаряМагазин?.СкрытьПодсказку();



        }
        else
        {
            родительИнвентаря?.СкрытьПодсказку();
        }
    }

    private void ЗапуститьАнимацию(Vector3 цель)
    {
        if (анимация != null)
            StopCoroutine(анимация);

        анимация = StartCoroutine(АнимироватьРазмер(цель));
    }

    private IEnumerator АнимироватьРазмер(Vector3 цель)
    {
        Vector3 старт = цельДляМасштабирования.localScale;
        float время = 0f;

        while (время < времяАнимации)
        {
            цельДляМасштабирования.localScale = Vector3.Lerp(старт, цель, время / времяАнимации);
            время += Time.unscaledDeltaTime; // <-- ключевое изменение
            yield return null;
        }

        цельДляМасштабирования.localScale = цель;
    }
}