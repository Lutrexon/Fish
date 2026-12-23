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

        Collider[] найдено = Physics.OverlapSphere(
            фотоКамера.transform.position,
            радиусПоиска,
            слойЦелей
        );



        HashSet<Transform> ужеОбработаны = new HashSet<Transform>();

        foreach (Collider col in найдено)
        {
            Transform корень = col.transform.root;

            if (ужеОбработаны.Contains(корень))
                continue;

            if (!ОбъектВОбъективе(корень))
                continue;

            ужеОбработаны.Add(корень);

            Debug.Log("📸 В кадре (ROOT): " + корень.name);

            int layer = корень.gameObject.layer;



            if (layer == LayerMask.NameToLayer("Чудовище"))
            {
                if (местоСпавна != null && префабфотки != null)
                {
               

                    // Создаём фотку в месте спавна
                    Instantiate(префабфотки, местоСпавна.transform.position, Quaternion.identity);
                    объектов.СохранитьОбъекты();
                    Debug.Log("📸 Фото Несси создано!");
                }
               
            }


            if (layer == LayerMask.NameToLayer("Враг") ||
                layer == LayerMask.NameToLayer("Урон"))
            {
                if (корень.TryGetComponent<СтанХит>(out var станХит))
                {

                    станХит.ВключитьОглушение();
                    Debug.Log("💥 Оглушён: " + корень.name);
                }
                if (корень.TryGetComponent<МобЗдоровье>(out var моб))
                {

                    моб.Урон(дубинка.урон, true, true);
                    Debug.Log("💥 Оглушён: " + моб.name);
                }
            }

            if(layer == LayerMask.NameToLayer("Дубинка"))
            {
                if (корень.TryGetComponent<СтанЭффектРыбаКраб>(out var станХит))
                {

                    станХит.ОглушениеЭффект();
                    Debug.Log("💥 Оглушён: " + корень.name);
                }
                if (корень.TryGetComponent<МобЗдоровье>(out var моб))
                {

                    моб.Урон(дубинка.урон, true, true);
                    Debug.Log("💥 Оглушён: " + моб.name);
                }


            }

       



        }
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

    bool ОбъектВОбъективе(Transform цель)
    {
        Vector3 viewportPos = фотоКамера.WorldToViewportPoint(цель.position);

        if (viewportPos.z <= 0)
            return false;

        if (viewportPos.x < 0 || viewportPos.x > 1)
            return false;

        if (viewportPos.y < 0 || viewportPos.y > 1)
            return false;

        return true;
    }
}