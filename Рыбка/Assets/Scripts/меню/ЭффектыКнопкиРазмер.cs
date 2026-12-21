using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections;
public class ЭффектыКнопкиРазмер : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Transform цельДляМасштабирования; // <-- сюда можно drag & drop любой объект
    private Vector3 исходныйРазмер;
    public Vector3 масштабПриНаведении = new Vector3(1.2f, 1.2f, 1f);
    public float времяАнимации = 0.2f;

    private Coroutine анимация;

    private void OnEnable()
    {
        цельДляМасштабирования.localScale = исходныйРазмер;
    }
    private void Awake()
    {
       
        if (цельДляМасштабирования == null)
            цельДляМасштабирования = transform; // по умолчанию сам слот

        исходныйРазмер = цельДляМасштабирования.localScale;
    }
    public void OnPointerEnter(PointerEventData eventData)
    {
        ЗапуститьАнимацию(масштабПриНаведении);
       
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        ЗапуститьАнимацию(исходныйРазмер);
       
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
