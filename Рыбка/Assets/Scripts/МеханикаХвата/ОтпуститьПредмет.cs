using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public class ОтпуститьПредмет : MonoBehaviour
{
    public Grabber grabber;

    [Header("Защита крупных предметов на Terrain")]
    [SerializeField, Min(0f), Tooltip("Небольшой зазор между нижней гранью предмета и поверхностью Terrain после отпускания.")]
    private float зазорНадTerrain = 0.03f;
    [SerializeField, Range(3, 9), Tooltip("Количество точек проверки поверхности под каждым коллайдером предмета.")]
    private int точностьПроверкиTerrain = 5;

    private void ПоднятьИзTerrainЕслиПересекается(Rigidbody rb)
    {
        if (rb == null)
            return;

        Terrain terrain = null;
        Terrain[] terrains = FindObjectsOfType<Terrain>();
        foreach (Terrain candidate in terrains)
        {
            if (candidate != null && candidate.CompareTag("Пол") && candidate.terrainData != null)
            {
                terrain = candidate;
                break;
            }
        }

        if (terrain == null)
        {
            GameObject остров = GameObject.Find("ОстровГлавный");
            if (остров != null)
                terrain = остров.GetComponent<Terrain>();
        }

        if (terrain == null || terrain.terrainData == null)
            return;

        TerrainData data = terrain.terrainData;
        Vector3 terrainPosition = terrain.transform.position;
        Vector3 terrainScale = terrain.transform.lossyScale;
        Vector3 terrainSize = data.size;
        float terrainWidth = terrainSize.x * terrainScale.x;
        float terrainLength = terrainSize.z * terrainScale.z;
        if (Mathf.Abs(terrainWidth) < 0.0001f || Mathf.Abs(terrainLength) < 0.0001f)
            return;

        Collider[] colliders = rb.GetComponentsInChildren<Collider>();
        float requiredLift = 0f;
        int samples = Mathf.Clamp(точностьПроверкиTerrain, 3, 9);

        foreach (Collider itemCollider in colliders)
        {
            if (itemCollider == null || !itemCollider.enabled || itemCollider.isTrigger)
                continue;

            Bounds bounds = itemCollider.bounds;
            float highestTerrainY = float.NegativeInfinity;

            // Сетка по всей площади коллайдера учитывает большие сундуки,
            // даже если их центр находится за пределами суши.
            for (int z = 0; z < samples; z++)
            {
                float worldZ = Mathf.Lerp(bounds.min.z, bounds.max.z, z / (float)(samples - 1));
                for (int x = 0; x < samples; x++)
                {
                    float worldX = Mathf.Lerp(bounds.min.x, bounds.max.x, x / (float)(samples - 1));
                    float u = (worldX - terrainPosition.x) / terrainWidth;
                    float v = (worldZ - terrainPosition.z) / terrainLength;

                    if (u < 0f || u > 1f || v < 0f || v > 1f)
                        continue;

                    float terrainY = terrainPosition.y +
                        data.GetInterpolatedHeight(u, v) * terrainScale.y;
                    highestTerrainY = Mathf.Max(highestTerrainY, terrainY);
                }
            }

            if (!float.IsNegativeInfinity(highestTerrainY))
            {
                float lift = highestTerrainY + зазорНадTerrain - bounds.min.y;
                requiredLift = Mathf.Max(requiredLift, lift);
            }
        }

        // Корректируем только проникновение внутрь Terrain, не опускаем предметы.
        if (requiredLift > 0f)
            rb.position += Vector3.up * requiredLift;
    }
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
        // Перед включением физики выводим крупный предмет из возможного
        // пересечения с поверхностью Terrain по всей площади его коллайдеров.
        Rigidbody отпускаемыйRB = grabber.удерживаемыйRB;
        ПоднятьИзTerrainЕслиПересекается(отпускаемыйRB);

        // При обычном отпускании предмет не должен сохранять скорость,
        // набранную системой следования за точкой удержания.
        отпускаемыйRB.velocity = Vector3.zero;
        отпускаемыйRB.angularVelocity = Vector3.zero;
        отпускаемыйRB.useGravity = true;
        отпускаемыйRB.drag = 0f;
        отпускаемыйRB.angularDrag = 0.05f;
        отпускаемыйRB.interpolation = RigidbodyInterpolation.Interpolate;
        // CCD предотвращает прохождение крупных предметов сквозь Terrain
        // при падении между физическими кадрами.
        отпускаемыйRB.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        отпускаемыйRB.constraints = RigidbodyConstraints.None;
        if (grabber.isIgnoringCollision && grabber.playerCollider != null && grabber.удерживаемыйКоллайдер != null)
        {
            Physics.IgnoreCollision(grabber.playerCollider, grabber.удерживаемыйКоллайдер, false);
            grabber.isIgnoringCollision = false;
        }

        grabber.удерживаемыйRB = null;
        grabber.удерживаемыйКоллайдер = null;


    }
}
