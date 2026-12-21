using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class БроситьПредмет : MonoBehaviour
{
    public Grabber grabber;


    public void Бросить()
    {
        ЗвуковойЭфект.Instance.ПроигратьЗвук3Д("Кинуть", transform.position);
        if (grabber.сохранённыеСлои.Count > 0)
        {
            foreach (var pair in grabber.сохранённыеСлои)
            {
                if (pair.Key != null)
                    pair.Key.gameObject.layer = pair.Value;
            }
        }

        grabber.сохранённыеСлои.Clear();
        if (grabber.удерживаемыйRB == null) return;

        if (grabber.isIgnoringCollision && grabber.playerCollider != null && grabber.удерживаемыйКоллайдер != null)
        {
            Physics.IgnoreCollision(grabber.playerCollider, grabber.удерживаемыйКоллайдер, false);
            grabber.isIgnoringCollision = false;
        }

        // Сохраним ссылку локально потому что ниже её обнулим
        Rigidbody rb = grabber.удерживаемыйRB;

        // Вернуть настройки
        rb.useGravity = true;
        rb.drag = 0f;
        rb.angularDrag = 0.05f;
        rb.interpolation = RigidbodyInterpolation.None;
        rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
        rb.constraints = RigidbodyConstraints.None;

        // Импульс
        Vector3 сила = transform.forward * grabber.силаБроска;
        rb.AddForce(сила, ForceMode.Impulse);

        grabber.удерживаемыйRB = null;
        grabber.удерживаемыйКоллайдер = null;
    }
}
