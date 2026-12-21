using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ВзятьПредмет : MonoBehaviour
{
  
    public Grabber grabber;
    public РучнаяЗаглушка ручнаяЗаглушка;

    public GameObject пол; // ссылка на объект пола
    void Update()
    {
        if (grabber.удерживаемыйRB != null)
        {
            Transform предмет = grabber.удерживаемыйRB.transform;

            // Пускаем луч вниз от предмета
            if (Physics.Raycast(предмет.position, Vector3.down, out RaycastHit hit, 100f))
            {
                float высотаНадПолом = hit.distance; // расстояние до поверхности под предметом

                int defaultLayer = LayerMask.NameToLayer("Default");

                // если высота от 0.7 до 0.8 → все дочери Default
                if (высотаНадПолом >= 0.7f && высотаНадПолом <= 100f)
                {
                    foreach (Transform child in предмет.GetComponentsInChildren<Transform>(true))
                    {
                        child.gameObject.layer = defaultLayer;
                    }
                }
                // если высота от 0.1 до 0.6 → восстанавливаем оригинальные слои
                else if (высотаНадПолом >= 0.1f && высотаНадПолом <= 0.6f)
                {
                    foreach (var kvp in grabber.сохранённыеСлои)
                    {
                        if (kvp.Key != null)
                            kvp.Key.gameObject.layer = kvp.Value;
                    }
                }
            }

            grabber.удерживаемыйRB.velocity = Vector3.zero;
            grabber.удерживаемыйRB.angularVelocity = Vector3.zero;

            // сохраняем текущее вращение как базовое
            grabber.сохранённоеВращение = grabber.удерживаемыйRB.rotation;


        }
    }

    public void ПопробоватьВзять()
    {
        if (ручнаяЗаглушка.заглушкаДляСбора)
            return;

        if (!grabber.можноВзять)
            return;

        if (grabber.удерживаемыйRB != null)
            return;

        Rigidbody rb = grabber.текущийRB;
        Collider col = grabber.текущийКоллайдер;

        grabber.удерживаемыйRB = rb;
        grabber.удерживаемыйКоллайдер = col;

        // сохраняем слои
        grabber.сохранённыеСлои.Clear();
        foreach (Transform child in rb.GetComponentsInChildren<Transform>(true))
        {
            grabber.сохранённыеСлои[child] = child.gameObject.layer;
        }

        rb.useGravity = false;
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.drag = 0f;
        rb.angularDrag = 0.05f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.constraints = RigidbodyConstraints.None;
    }




}
