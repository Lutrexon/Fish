using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class БроситьПредмет : MonoBehaviour
{
    public Grabber grabber;

    public void Бросить()
    {
        if (grabber == null || grabber.удерживаемыйRB == null)
            return;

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

        if (grabber.isIgnoringCollision && grabber.playerCollider != null && grabber.удерживаемыйКоллайдер != null)
        {
            Physics.IgnoreCollision(grabber.playerCollider, grabber.удерживаемыйКоллайдер, false);
            grabber.isIgnoringCollision = false;
        }

        Rigidbody rb = grabber.удерживаемыйRB;

        rb.useGravity = true;
        rb.drag = 0f;
        rb.angularDrag = 0.05f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        // Не переключаемся обратно на Discrete: брошенный объект также может пройти сквозь Terrain.
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.constraints = RigidbodyConstraints.None;

        ЗащитаОтПровалаВTerrain защита = rb.GetComponent<ЗащитаОтПровалаВTerrain>();
        if (защита == null)
            защита = rb.gameObject.AddComponent<ЗащитаОтПровалаВTerrain>();
        защита.ПроверитьИИсправитьСейчас();

        Vector3 сила = transform.forward * grabber.силаБроска;
        rb.AddForce(сила, ForceMode.Impulse);

        grabber.удерживаемыйRB = null;
        grabber.удерживаемыйКоллайдер = null;
    }
}