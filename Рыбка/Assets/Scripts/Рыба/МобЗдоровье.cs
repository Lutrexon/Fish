using UnityEngine;
using UnityEngine.UI; // для Slider
using System.Collections;

public class МобЗдоровье : MonoBehaviour
{
    [Header("Здоровье рыбы")]
    public float максХП = 100f;
    public float текущееХП;

    public bool мертв = false;
    public bool Щит = false;

    [Header("Кулдаун после получения урона")]
    public float времяКулдауна = 0.8f;
    private bool бессмертнаяОбычная = false; // флаг для кулдауна

  
    private bool бессмертнаяМалая = false;

    private float малыйКд = 0.2f;

    [Header("Слайдеры здоровья")]
    public Slider ХпБар;          // мгновенное обновление
    public Slider ХпБарКулдаун;
    public Slider ЩитБар;    // плавное с задержкой
    public float скоростьСниженияКулдауна = 2f; // скорость движения кулдаун-бара
    private Coroutine текущийКулдаунCoroutine = null;

    [Header("Щит")]
    public float максЩит = 50f;       // сколько всего урона может поглотить щит
    public float текущееЩит;
    [Range(0f, 1f)]
    public float коэффициентЩита = 0.5f; // сколько процентов урона поглощает щит (0.5 = 50%)
    public bool бессмертныйЩит = false;  // кулдаун для щита
    private float кулдаунЩита = 0.4f;      // пауза между ударами по щиту
    private Coroutine ОбновлениеЩитаCoroutine;
    void Start()
    {
        if (мертв)
        {
            if (ХпБар != null)
                ХпБар.gameObject.SetActive(false);
            if (ХпБарКулдаун != null)
                ХпБарКулдаун.gameObject.SetActive(false);
            ЩитБар.gameObject.SetActive(false);
        }
        // Ищем рекурсивно в дочках
        if (ХпБар == null)
            ХпБар = GetComponentInChildren<Slider>(true); // true = ищем даже в неактивных объектах
        if (ХпБарКулдаун == null)
        {
            Slider[] всеСлайдеры = GetComponentsInChildren<Slider>(true);
            foreach (var s in всеСлайдеры)
            {
                if (s.name == "ХпБарКулдаун")
                    ХпБарКулдаун = s;
            }
        }

        if (ХпБар != null)
            ХпБар.maxValue = максХП;
        if (ХпБарКулдаун != null)
            ХпБарКулдаун.maxValue = максХП;
        if (ЩитБар != null)
        {
            ЩитБар.maxValue = максЩит;
            ЩитБар.value = текущееЩит;
        }
        ОбновитьСлайдеры();
    }

    /// <summary>
    /// Получить урон
    /// </summary>
    /// 

   
        public void Урон(float dmg , bool безЗвука , bool малыйКулдаун )
    {
        if (мертв )
        {
            if (ХпБар != null)
                ХпБар.gameObject.SetActive(false);
            if (ХпБарКулдаун != null)
                ХпБарКулдаун.gameObject.SetActive(false);
            return;
        }
        if (малыйКулдаун)
        {
            if (бессмертнаяМалая) return;
        }
        else
        {
            if (бессмертнаяОбычная) return;
        }

        // ---- Щит сначала ----
        if (Щит && !бессмертныйЩит)
        {
            if (текущееЩит > 0)
            {
                if (!безЗвука)
                {
                    ЗвуковойЭфект.Instance.ПроигратьЗвук3Д("УдарПоЩиту", transform.position);
                }
               

                float уронПоЩиту = dmg * коэффициентЩита;
                float реальныйУронНаЩит = 0f; // добавляем переменную для дебага

                if (текущееЩит >= уронПоЩиту)
                {
                    // Щит съел весь урон
                    текущееЩит -= уронПоЩиту;
                    реальныйУронНаЩит = уронПоЩиту;
                    dmg = dmg * (1f - коэффициентЩита); // остаток урона для HP
                }
                else
                {
                    // Щит сгорел, остаток идёт в HP
                    реальныйУронНаЩит = текущееЩит; // сколько реально снялось с щита
                    float остаток = уронПоЩиту - текущееЩит;
                    текущееЩит = 0;
                    SetActiveShield(false);
                    dmg = Mathf.Max(0f, dmg - реальныйУронНаЩит); // остаток урона на HP
                }

                // ===== ДЕБАГ =====
                Debug.Log($"Щит получил урон: {реальныйУронНаЩит}, текущее значение щита: {текущееЩит}, остаток урона для HP: {dmg}");

                ОбновитьСлайдерЩита();
                StartCoroutine(ВременнаяНевосприимчивостьЩита());

                return; // щит обработан
            }
            else
            {
                ЩитБар.gameObject.SetActive(false);
                Щит = false;
            }
        }

        // ---- Основное здоровье ----
        if (dmg > 0 && !Щит)
        {
            if (!безЗвука)
            {
                ЗвуковойЭфект.Instance.ПроигратьЗвук3Д("УдарДубиной", transform.position);
            }
               
            текущееХП -= dmg;
            if (текущееХП < 0) текущееХП = 0;

            if (ХпБар != null)
                ХпБар.value = текущееХП;

            if (ХпБарКулдаун != null)
            {
                if (текущийКулдаунCoroutine != null)
                    StopCoroutine(текущийКулдаунCoroutine);

                текущийКулдаунCoroutine = StartCoroutine(ОбновлениеХпКулдаун(ХпБарКулдаун, текущееХП));
            }

            if (текущееХП <= 0)
                Сдохнуть();
            if (малыйКулдаун)
                StartCoroutine(МалыйКулдаун());
            else
                StartCoroutine(ОбычныйКулдаун());
        }
    }
 
    private IEnumerator ВременнаяНевосприимчивостьЩита()
    {
        бессмертныйЩит = true;
        yield return new WaitForSeconds(кулдаунЩита);
        бессмертныйЩит = false;
    }
    private IEnumerator МалыйКулдаун()
    {
        бессмертнаяМалая = true;
        yield return new WaitForSeconds(малыйКд);
        бессмертнаяМалая = false;
    }

    private IEnumerator ОбычныйКулдаун()
    {
        бессмертнаяОбычная = true;
        yield return new WaitForSeconds(времяКулдауна);
        бессмертнаяОбычная = false;
    }
    // Включение/выключение визуала щита
    private void SetActiveShield(bool активен)
    {
        if (ЩитБар == null) return;

        CanvasGroup cg = ЩитБар.GetComponent<CanvasGroup>();
        if (cg == null)
            cg = ЩитБар.gameObject.AddComponent<CanvasGroup>();

        cg.alpha = активен ? 1f : 0f;
        ЩитБар.gameObject.SetActive(активен);

        foreach (Transform t in ЩитБар.transform)
        {
            CanvasGroup childCg = t.GetComponent<CanvasGroup>();
            if (childCg == null)
                childCg = t.gameObject.AddComponent<CanvasGroup>();
            childCg.alpha = активен ? 1f : 0f;
            t.gameObject.SetActive(активен);
        }
    }

    // Обновляем слайдеры при старте или после лечения
    private void ОбновитьСлайдеры()
    {
       
        if (ХпБар != null)
            ХпБар.value = текущееХП;
        if (ХпБарКулдаун != null)
            ХпБарКулдаун.value = текущееХП;
     
    }
    private void ОбновитьСлайдерЩита()
    {
        if (ЩитБар != null)
        {
            ЩитБар.maxValue = максЩит;
            ЩитБар.value = текущееЩит;
        }
       
    }

    /// <summary>
    /// Лечение
    /// </summary>
    public void Хил(float heal)
    {
        if (мертв) return;

        текущееХП += heal;
        if (текущееХП > максХП)
            текущееХП = максХП;

        ОбновитьСлайдеры();
    }

    void Сдохнуть()
    {
        мертв = true;
        if (ХпБар != null)
            ХпБар.gameObject.SetActive(false);
        if (ХпБарКулдаун != null)
            ХпБарКулдаун.gameObject.SetActive(false);
        // тут можно отключить движение, включить анимацию смерти и т.д.
    }

    private IEnumerator ВременнаяНевосприимчивость()
    {
        бессмертнаяОбычная = true;
        yield return new WaitForSeconds(времяКулдауна);
        бессмертнаяОбычная = false;
    }

 

    // Плавное уменьшение с кулдауном
    private IEnumerator ОбновлениеХпКулдаун(Slider кулдаунБар, float цель)
    {
        // Ждем небольшой кулдаун перед началом плавного движения
        yield return new WaitForSeconds(0.5f);

        while (!Mathf.Approximately(кулдаунБар.value, цель))
        {
            // Lerp к цели с заданной скоростью
            кулдаунБар.value = Mathf.MoveTowards(кулдаунБар.value, цель, скоростьСниженияКулдауна * Time.deltaTime);
            yield return null;
        }
    }
}