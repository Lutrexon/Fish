using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections;

public class ЭффектыКнопкиРазмер : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Transform цельДляМасштабирования;
    private Vector3 исходныйРазмер;
    private Vector2 исходнаяПозиция;
    private RectTransform цельRect;

    public Vector3 масштабПриНаведении = new Vector3(1.2f, 1.2f, 1f);
    public float времяАнимации = 0.2f;
    public bool равномерноеМасштабированиеUI = true;

    private Coroutine анимация;

    private void Awake()
    {
        if (цельДляМасштабирования == null)
            цельДляМасштабирования = transform;

        исходныйРазмер = цельДляМасштабирования.localScale;
        цельRect = цельДляМасштабирования as RectTransform;

        if (цельRect != null)
            исходнаяПозиция = цельRect.anchoredPosition;
    }

    private void OnEnable()
    {
        if (цельДляМасштабирования == null) return;
        цельДляМасштабирования.localScale = исходныйРазмер;
        if (цельRect != null)
            цельRect.anchoredPosition = исходнаяПозиция;
    }

    private void OnDisable()
    {
        if (анимация != null)
        {
            StopCoroutine(анимация);
            анимация = null;
        }
        if (цельДляМасштабирования != null)
            цельДляМасштабирования.localScale = исходныйРазмер;
        if (цельRect != null)
            цельRect.anchoredPosition = исходнаяПозиция;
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
        if (цельДляМасштабирования == null) return;
        if (анимация != null)
            StopCoroutine(анимация);
        анимация = StartCoroutine(АнимироватьРазмер(цель));
    }

    private IEnumerator АнимироватьРазмер(Vector3 цель)
    {
        if (цельRect != null && равномерноеМасштабированиеUI)
            цель = new Vector3(цель.x, цель.x, 1f);

        Vector3 старт = цельДляМасштабирования.localScale;
        Vector3 предыдущийРазмер = старт;
        float длительность = Mathf.Max(0.01f, времяАнимации);
        float время = 0f;

        Vector3 центрОтносительноPivot = Vector3.zero;
        if (цельRect != null)
        {
            Rect rect = цельRect.rect;
            Vector2 pivot = цельRect.pivot;
            центрОтносительноPivot = new Vector3(
                (0.5f - pivot.x) * rect.width,
                (0.5f - pivot.y) * rect.height,
                0f);
        }

        while (время < длительность)
        {
            Vector3 новыйРазмер = Vector3.Lerp(старт, цель, время / длительность);
            цельДляМасштабирования.localScale = новыйРазмер;

            if (цельRect != null)
            {
                Vector3 изменениеЦентра = Vector3.Scale(
                    новыйРазмер - предыдущийРазмер,
                    центрОтносительноPivot);
                Vector3 сдвигРодителя = цельRect.localRotation * изменениеЦентра;
                цельRect.anchoredPosition -= new Vector2(сдвигРодителя.x, сдвигРодителя.y);
            }

            предыдущийРазмер = новыйРазмер;
            время += Time.unscaledDeltaTime;
            yield return null;
        }

        if (цельRect != null)
        {
            Vector3 финальноеИзменение = Vector3.Scale(
                цель - предыдущийРазмер,
                центрОтносительноPivot);
            Vector3 финальныйСдвиг = цельRect.localRotation * финальноеИзменение;
            цельRect.anchoredPosition -= new Vector2(финальныйСдвиг.x, финальныйСдвиг.y);
        }

        цельДляМасштабирования.localScale = цель;

        if (цельRect != null && Vector3.Distance(цель, исходныйРазмер) < 0.0001f)
            цельRect.anchoredPosition = исходнаяПозиция;

        анимация = null;
    }
}
