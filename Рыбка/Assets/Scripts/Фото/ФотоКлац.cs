using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ФотоКлац : MonoBehaviour
{
    [Header("Камера фотоаппарата")]
    public Camera фотоКамера;

    [Header("Фильтр объектов")]
    public LayerMask слойЦелей;

    [Header("Радиус проверки")]
    public float радиусПоиска = 50f;

    public Animator animator;

    [Header("Задержка перед фото")]
    public float задержкаФото = 0.3f;

    private bool вПроцессеФото = false;

    [Header("Энергия фото")]
    public СлайдерСтаминыФото стаминаФото;

    public ДубинкаУдар дубинка;
    public СохранениеИгровыхОбъектов объектов;


    [Header("Фото")]
    public int ширинаФото = 512;
    public int высотаФото = 512;
    public Image картинка;
    private RenderTexture renderTexture;
    private Texture2D фотоТекстура;
    public TMP_Text пусто;

    public СтопДляИнвентаря стоп;

    [Header("Несси")]
    public GameObject местоСпавна;
    public GameObject префабфотки;

    private void Update()
    {
        if (стоп.Стоп)
        {
            return;
        }
        if (Input.GetKeyDown(KeyCode.Mouse0))
        {
            if (!стаминаФото.Готово())
                return;

            стаминаФото.Потратить();

            ЗвуковойЭфект.Instance.ПроигратьЗвук3Д("Фото", transform.position);
            animator.CrossFade("Щелкнуть", 0.3f);

            StartCoroutine(ФотоСЗадержкой());
        }
    }

    public void OnEnable()
    {
    
        animator.CrossFade("Idle", 0.1f);


    }
    IEnumerator ФотоСЗадержкой()
    {
        вПроцессеФото = true;

        yield return new WaitForSeconds(задержкаФото);

        СделатьФото();

        вПроцессеФото = false;

        yield return new WaitForSeconds(0.35f);

        animator.CrossFade("Idle", 0.3f);

    }
    void СделатьФото()
    {
        StartCoroutine(СкринСЗадержкой());

        if (фотоКамера == null)
        {
            Debug.LogError("ФотоКлац: не назначена фотоКамера.", this);
            return;
        }

        // Проверяем все коллайдеры: у составных моделей коллайдеры часто находятся
        // на дочерних объектах, а слой назначен только корню префаба.
        Collider[] найдено = Physics.OverlapSphere(
            фотоКамера.transform.position,
            радиусПоиска,
            Physics.AllLayers,
            QueryTriggerInteraction.Collide
        );

        HashSet<Transform> ужеОбработаны = new HashSet<Transform>();

        foreach (Collider col in найдено)
        {
            if (col == null) continue;

            Transform корень = col.transform.root;
            if (ужеОбработаны.Contains(корень)) continue;

            // Если маска задана в инспекторе, принимаем как слой коллайдера,
            // так и слой корня. Нулевая маска означает «автоопределение».
            if (слойЦелей.value != 0)
            {
                bool слойПодходит =
                    (слойЦелей.value & (1 << col.gameObject.layer)) != 0 ||
                    (слойЦелей.value & (1 << корень.gameObject.layer)) != 0;
                if (!слойПодходит) continue;
            }

            if (!ОбъектВОбъективе(col.bounds.center)) continue;

            ужеОбработаны.Add(корень);
            Debug.Log("📸 В кадре: " + корень.name);

            bool этоНесси = ЕстьСлойВИерархии(корень, LayerMask.NameToLayer("Чудовище")) || ЕстьТегВИерархии(корень, "Несси");
            if (этоНесси)
            {
                if (местоСпавна != null && префабфотки != null)
                {
                    Instantiate(префабфотки, местоСпавна.transform.position, Quaternion.identity);
                    if (объектов != null)
                        объектов.СохранитьОбъекты();

                    Debug.Log("📸 Фото Несси создано!");
                }
                else
                {
                    Debug.LogError("ФотоКлац: не назначены местоСпавна или префабфотки.", this);
                }
                continue;
            }

            // Ищем логику на всём префабе, а не только на самом верхнем объекте:
            // коллайдеры и управляющие компоненты часто находятся на разных уровнях.
            СтанХит станХит = корень.GetComponentInChildren<СтанХит>(true);
            МобЗдоровье моб = корень.GetComponentInChildren<МобЗдоровье>(true);
            bool этоВраг =
                ЕстьСлойВИерархии(корень, LayerMask.NameToLayer("Враг")) ||
                ЕстьСлойВИерархии(корень, LayerMask.NameToLayer("Урон")) ||
                станХит != null;

            if (этоВраг)
            {
                if (станХит != null)
                {
                    станХит.ВключитьОглушение();
                    Debug.Log("💥 Оглушён: " + корень.name);
                }

                if (моб != null && дубинка != null)
                {
                    моб.Урон(дубинка.урон, true, true);
                    Debug.Log("💥 Фото нанесло эффект урона: " + моб.name);
                }
                continue;
            }

            if (ЕстьСлойВИерархии(корень, LayerMask.NameToLayer("Дубинка")))
            {
                СтанЭффектРыбаКраб эффект = корень.GetComponentInChildren<СтанЭффектРыбаКраб>(true);
                if (эффект != null)
                {
                    эффект.ОглушениеЭффект();
                    Debug.Log("💥 Оглушён эффектом: " + корень.name);
                }

                if (моб != null && дубинка != null)
                    моб.Урон(дубинка.урон, true, true);
            }
        }
    }

    bool ЕстьТегВИерархии(Transform цель, string тег)
    {
        if (цель == null || string.IsNullOrEmpty(тег)) return false;

        Transform[] всеДочерние = цель.GetComponentsInChildren<Transform>(true);
        foreach (Transform элемент in всеДочерние)
        {
            if (элемент.CompareTag(тег))
                return true;
        }

        return false;
    }

    bool ЕстьСлойВИерархии(Transform цель, int слой)
    {
        if (цель == null || слой < 0) return false;

        Transform текущий = цель;
        while (текущий != null)
        {
            if (текущий.gameObject.layer == слой)
                return true;
            текущий = текущий.parent;
        }

        return false;
    }

    IEnumerator СкринСЗадержкой()
    {
    

        yield return new WaitForSeconds(задержкаФото);

        КартинкаФотоаппарата();






    }
    public void КартинкаФотоаппарата()
    {
        // ===== RenderTexture =====
        if (renderTexture == null)
        {
            renderTexture = new RenderTexture(ширинаФото, высотаФото, 16);
            renderTexture.Create();
        }

        if (фотоТекстура == null)
        {
            фотоТекстура = new Texture2D(ширинаФото, высотаФото, TextureFormat.RGB24, false);
        }

        // ===== СОХРАНЯЕМ СОСТОЯНИЯ =====
        RenderTexture старыйRT = RenderTexture.active;
        RenderTexture стараяКамераRT = фотоКамера.targetTexture;

        int старыйCullingMask = фотоКамера.cullingMask;

        // ===== УБИРАЕМ СЛОЙ "Фотик" =====
        int слойФотика = LayerMask.NameToLayer("Фотик");
        if (слойФотика != -1)
        {
            фотоКамера.cullingMask &= ~(1 << слойФотика);
        }

        // ===== РЕНДЕР =====
        фотоКамера.targetTexture = renderTexture;
        RenderTexture.active = renderTexture;

        фотоКамера.Render();

        // ===== ЧТЕНИЕ ПИКСЕЛЕЙ =====
        фотоТекстура.ReadPixels(
            new Rect(0, 0, ширинаФото, высотаФото),
            0,
            0
        );
        фотоТекстура.Apply();

        // ===== ВОЗВРАЩАЕМ ВСЁ ОБРАТНО =====
        фотоКамера.cullingMask = старыйCullingMask;
        фотоКамера.targetTexture = стараяКамераRT;
        RenderTexture.active = старыйRT;

        // ===== В UI =====
        Sprite спрайтФото = Sprite.Create(
            фотоТекстура,
            new Rect(0, 0, ширинаФото, высотаФото),
            new Vector2(0.5f, 0.5f)
        );
        пусто.gameObject.SetActive(false);
        картинка.sprite = спрайтФото;
        картинка.enabled = true;
    }

    bool ОбъектВОбъективе(Vector3 точка)
    {
        Vector3 viewportPos = фотоКамера.WorldToViewportPoint(точка);

        if (viewportPos.z <= 0)
            return false;

        if (viewportPos.x < 0 || viewportPos.x > 1)
            return false;

        if (viewportPos.y < 0 || viewportPos.y > 1)
            return false;

        return true;
    }
}