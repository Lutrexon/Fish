using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class АтакаВрага : MonoBehaviour
{
    [Header("Ссылки")]
    public ДвижениеВрага ДВрага;
    public Coroutine корутинаАтаки;
    [Header("FailSafe")]
    public float максимумВремениАтаки = 2.5f;
    public bool атакует = false;
    public float таймерКулдауна = 0f;
    [Header("Атака")]
    public float кулдаунАтаки = 1.2f;
    public void АтаковатьИгрока()
    {
        if (атакует || ДВрага == null || ДВрага.animator == null)
            return;
        корутинаАтаки = StartCoroutine(Атаковать());
    }
    IEnumerator Атаковать()
    {
        атакует = true;
        ДВрага.состояние = СостояниеВрага.Атака;

        float таймер = 0f;

        ДВрага.ПлавноСменитьАнимацию("Атака", 0.1f);

        // ждём входа в анимацию, но не вечно
        while (!ДВрага.animator.GetCurrentAnimatorStateInfo(0).IsName("Атака"))
        {
            таймер += Time.deltaTime;
            if (таймер >= максимумВремениАтаки)
                goto FORCE_EXIT;

            yield return null;
        }

        // ждём проигрывание клипа
        while (true)
        {
            var info = ДВрага.animator.GetCurrentAnimatorStateInfo(0);

            if (!info.IsName("Атака"))
                break;

            if (info.normalizedTime >= 1f)
                break;

            таймер += Time.deltaTime;
            if (таймер >= максимумВремениАтаки)
                break;

            yield return null;
        }

    FORCE_EXIT:

        // 🔥 ГАРАНТИРОВАННЫЙ ВЫХОД
        атакует = false;
        таймерКулдауна = кулдаунАтаки;
        корутинаАтаки = null;

        if (ДВрага.игрок == null)
        {
            ДВрага.состояние = СостояниеВрага.Покой;
            yield break;
        }

        float dist = Vector3.Distance(
            new Vector3(ДВрага.rb.position.x, 0, ДВрага.rb.position.z),
            new Vector3(ДВрага.игрок.position.x, 0, ДВрага.игрок.position.z)
        );

        ДВрага.состояние = dist <= ДВрага.минимальнаяДистанция
            ? СостояниеВрага.Покой
            : СостояниеВрага.Движение;
    }

}
