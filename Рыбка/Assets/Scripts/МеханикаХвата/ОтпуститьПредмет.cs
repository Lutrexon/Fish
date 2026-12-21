using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ОтпуститьПредмет : MonoBehaviour
{
    public Grabber grabber;
    public void Отпустить()
    {

        if (grabber.сохранённыеСлои.Count > 0)
        {
            foreach (var pair in grabber.сохранённыеСлои)
            {
                if (pair.Key != null)
                    pair.Key.gameObject.layer = pair.Value;
            }
        }

        grabber.сохранённыеСлои.Clear();
        // Вернуть настройки
        grabber.удерживаемыйRB.useGravity = true;
        grabber.удерживаемыйRB.drag = 0f;
        grabber.удерживаемыйRB.angularDrag = 0.05f;
        grabber.удерживаемыйRB.interpolation = RigidbodyInterpolation.None;
        grabber.удерживаемыйRB.collisionDetectionMode = CollisionDetectionMode.Discrete;
        grabber.удерживаемыйRB.constraints = RigidbodyConstraints.None;
        if (grabber.isIgnoringCollision && grabber.playerCollider != null && grabber.удерживаемыйКоллайдер != null)
        {
            Physics.IgnoreCollision(grabber.playerCollider, grabber.удерживаемыйКоллайдер, false);
            grabber.isIgnoringCollision = false;
        }

        grabber.удерживаемыйRB = null;
        grabber.удерживаемыйКоллайдер = null;


    }
}
