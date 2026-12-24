using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class УправлениеПоплавком : MonoBehaviour
{
    public ПереходникРыбалки переходник;
  
    public Удочка удочка;

    public Rigidbody поплавокRb;
    public Transform поплавокTransform;
    public Poplavok poplavok;

    [Header("Остров")]
    public Transform остров;
    public TerrainCollider colliderОстрова; // позиция острова
    public float минДистанция = 2f;     // минимальное расстояние до острова
    public float максДистанция = 10f;

    public List<Предмет> пойманныеПредметы = new List<Предмет>();
    public РасчетМастера расчет;
   
    public float высотаБроска = 2f; // вершина параболы
    public float времяБроска = 1f;   // длительность полета
    public bool Управление;

    public bool Фикс;
    public bool поймать;
    public ИнвентарьУлова улов;

    [Header("Параметры броска")]
    public float разбросУгол = 10f; // макс угол разброса в градусах
    public float силаБроскаМножитель = 1f; // множитель силы для настройки дальности
    public float смещениеЦели = 1f; // макс смещение по X/Z для рандома цели


    [Header("Полученные данные по поимке")]
    public List<float> полученныеВесы;
    public List<float> полученныеЦены;
    public СохранениеИгровыхОбъектов объектов;

    void FixedUpdate()
    {

        if (удочка == null) return;
     
        if (удочка.заброшено)
        {
            УправлятьПоложениемПоплавка();

           
        }
        else
        {
            удочка = null;

            Управление = false;
        }



       

        // Проверка слайдера на максимум с небольшим запасом
        if (переходник.СлайдерПоплавка.value >= 0.99f)
        {
            Debug.Log("Слайдер достиг почти единицы, вызываем Победа!");
            ПредПобеда();
            переходник.СлайдерПоплавка.value = 0f; // сброс
        }
    }

    public void УстановитьЦенуИВес(List<float> веса, List<float> цены)
    {
        полученныеВесы = веса;
        полученныеЦены = цены;

        улов.ЦенаИВес(веса, цены);


    }
    public void УстановитьПойманныеПредметы(List<Предмет> предметы)
    {
        пойманныеПредметы = предметы;


    }
    public void УправлятьПоложениемПоплавка()
    {

        if(Фикс == false)
        {
            удочка = переходник.удочка;
            поплавокRb = удочка.поплавокRb;
            поплавокTransform = удочка.поплавокTransform;
            пойманныеПредметы = расчет.пойманныеПредметы;


            poplavok = удочка.поплавок;
            poplavok.Клев = true;
            // Поплавок остаётся кинематическим: его высотой управляет Poplavok,
            // а горизонтальное притягивание совмещено с волнами в одном FixedUpdate.
            поплавокRb.velocity = Vector3.zero;
            поплавокRb.angularVelocity = Vector3.zero;
            поплавокRb.useGravity = false;
            поплавокRb.isKinematic = true;
            Фикс = true;
           

        }

       

            
       if(Управление == true)
        {
             


            Vector3 ближайшаяТочка = colliderОстрова.ClosestPoint(поплавокRb.position);
            ближайшаяТочка.y = поплавокRb.position.y; // оставляем высоту поплавка

            // ---- Рассчитываем цель дистанцию ----
            float цельDist = минДистанция + (максДистанция - минДистанция) * (1f - переходник.СлайдерПоплавка.value);

            // ---- Вектор от острова к поплавку ----
            Vector3 отОстрова = (поплавокRb.position - ближайшаяТочка);
            отОстрова.y = 0;
            float текDist = отОстрова.magnitude;

            // ---- Новая горизонтальная цель ----
            Vector3 направление = текDist > 0.001f ? отОстрова.normalized : Vector3.zero;
            Vector3 новаяПозиция = ближайшаяТочка + направление * цельDist;

            // Не двигаем Rigidbody напрямую: Poplavok совмещает это притягивание
            // с расчётом высоты волны, чтобы поплавок не зависал над водой.
            if (poplavok != null)
                poplavok.УстановитьГоризонтальнуюЦельМиниигры(новаяПозиция, 2f);
        }

    }

    public void ПредПобеда()
    {

        улов.ПоказатьУлов();
     


    }

    public void Победа()
    {
        if (поймать)
        {
            return;
        }
      

      
            if (поплавокRb == null || colliderОстрова == null) return;

            // --- 1. Дотягиваем поплавок до минимальной дистанции ---
            Vector3 ближайшаяТочка = colliderОстрова.ClosestPoint(поплавокRb.position);
            ближайшаяТочка.y = поплавокRb.position.y;

            Vector3 отОстрова = поплавокRb.position - ближайшаяТочка;
            отОстрова.y = 0;

            float текущаяDist = отОстрова.magnitude;

            if (текущаяDist > минДистанция)
            {
                Vector3 dir = отОстрова.normalized;
                Vector3 новая = ближайшаяТочка + dir * минДистанция;
                поплавокRb.MovePosition(новая);
            }

            // --- 2. Пустышка как стартовая точка ---
            GameObject пустышка = new GameObject("ПобедныйВыброс");
            пустышка.transform.position = поплавокRb.position;

            Vector3 центрОстрова = colliderОстрова.bounds.center;

        foreach (Предмет предмет in пойманныеПредметы)
        {
            GameObject prefab = предмет.Рыба ? предмет.ОбщийпредметДляРыбалки : предмет.Общийпредмет;
            if (prefab == null) continue;

            GameObject instance = Instantiate(prefab, пустышка.transform.position, Quaternion.identity);


          


            Rigidbody rbInstance = instance.GetComponent<Rigidbody>();
            if (rbInstance == null) rbInstance = instance.AddComponent<Rigidbody>();
            rbInstance.useGravity = true;
            rbInstance.isKinematic = false;

            // ⚡ Присваиваем вес и цену
            ПредметВМире предметВМире = instance.GetComponent<ПредметВМире>();
            if (предметВМире != null)
            {
                int индекс = пойманныеПредметы.IndexOf(предмет);

                float весПредмета = 0f;
                float ценаПредмета = 0f;

                if (индекс >= 0 && индекс < полученныеВесы.Count)
                    весПредмета = полученныеВесы[индекс];

                if (индекс >= 0 && индекс < полученныеЦены.Count)
                    ценаПредмета = полученныеЦены[индекс];

                предметВМире.вес = весПредмета;
                предметВМире.цена = ценаПредмета;

                
            }

            // --- Остальной код движения ---
            Vector3 randomOffset = new Vector3(
                Random.Range(-смещениеЦели, смещениеЦели),
                0f,
                Random.Range(-смещениеЦели, смещениеЦели)
            );

            Vector3 точкаНаГранице = colliderОстрова.ClosestPoint(
                поплавокRb.position + (центрОстрова - поплавокRb.position).normalized * 10f
            ) + randomOffset;

            точкаНаГранице.y = colliderОстрова.bounds.min.y + 0.1f;

            Vector3 скорость = РассчитатьСкорость_Идеальная(
                пустышка.transform.position,
                точкаНаГранице,
                высотаБроска
            ) * силаБроскаМножитель;

            float уголX = Random.Range(-разбросУгол, разбросУгол);
            float уголZ = Random.Range(-разбросУгол, разбросУгол);
            Quaternion randomRotation = Quaternion.Euler(0f, уголX, уголZ);
            скорость = randomRotation * скорость;

            rbInstance.velocity = скорость;
        }


        объектов.СохранитьОбъекты();

        // --- 6. Пустышка нам больше нахрен не нужна ---
        Destroy(пустышка);
            Управление = false;
        if (poplavok != null)
            poplavok.СброситьГоризонтальнуюЦельМиниигры();
        // очищаем список
        пойманныеПредметы.Clear();
             поймать = true;
            // возвращаем удочку
            удочка.Вернуть();

        
       
    }


  
    /// <summary>
    /// Рассчитывает стартовую скорость для параболического движения от start до end
    /// с заданной высотой apexHeight и временем полета time.
    /// </summary>
    private Vector3 РассчитатьСкорость_Идеальная(Vector3 start, Vector3 end, float apexHeight)
    {
        float g = Mathf.Abs(Physics.gravity.y);

        // --- 1. Высота вершины ---
        float h = apexHeight;

        // --- 2. Вертикальная скорость ---
        float Vy = Mathf.Sqrt(2f * g * h);

        // --- время до вершины ---
        float t_up = Vy / g;

        float y_delta = end.y - start.y;

        // --- время падения вниз ---
        float t_down = Mathf.Sqrt(2f * (h - y_delta) / g);

        float totalTime = t_up + t_down;

        // --- горизонтальная часть ---
        Vector3 horizontal = new Vector3(end.x - start.x, 0f, end.z - start.z);
        Vector3 Vxz = horizontal / totalTime;

        // --- итоговая скорость ---
        return new Vector3(Vxz.x, Vy, Vxz.z);
    }






}