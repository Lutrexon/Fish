using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SeaweedIslandSpawnerWindow : EditorWindow
{
    private const string IslandName = "ОстровГлавный";
    private const string SeaweedFolder = "Assets/Models/Seaweed";
    private const string PrefabFolder = "Assets/Models/Seaweed/Prefabs";
    private const string GeneratedRootName = "Водоросли_ОстровГлавный";

    [SerializeField] private float mainWaterHeight = -2.42f;
    [SerializeField] private float lowerBandOffset = -0.65f;
    [SerializeField] private float upperBandOffset = 0.35f;
    [SerializeField] private float heightJitter = 0.16f;
    [SerializeField] private float shoreOffset = 2.0f;
    [SerializeField] private float contourTolerance = 0.35f;
    [SerializeField] private int plantCount = 84;
    [SerializeField] private float minScale = 0.72f;
    [SerializeField] private float maxScale = 1.28f;
    [SerializeField] private int randomSeed = 2026;

    private static readonly SeaweedDefinition[] Definitions =
    {
        new SeaweedDefinition("Seaweed_Tall_Kelp", 1.00f),
        new SeaweedDefinition("Seaweed_Branching", 0.82f),
        new SeaweedDefinition("Seaweed_Fan", 0.90f)
    };

    [MenuItem("Tools/Environment/Водоросли/Настроить и разместить вокруг ОстровГлавный")]
    private static void Open()
    {
        GetWindow<SeaweedIslandSpawnerWindow>("Водоросли острова");
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Расположение водорослей", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Инструмент найдёт Terrain с именем «ОстровГлавный», создаст три prefab-ассета из OBJ-моделей и расставит их кольцом за береговой линией. Повторный запуск заменит только созданную им группу.",
            MessageType.Info);

        EditorGUILayout.LabelField("Высоты (мировая координата Y)", EditorStyles.boldLabel);
        mainWaterHeight = EditorGUILayout.FloatField("Основная высота Y", mainWaterHeight);
        lowerBandOffset = EditorGUILayout.FloatField("Нижний ярус: смещение", lowerBandOffset);
        upperBandOffset = EditorGUILayout.FloatField("Верхний ярус: смещение", upperBandOffset);
        heightJitter = EditorGUILayout.Slider("Случайный разброс высоты", heightJitter, 0f, 0.8f);

        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField("Кольцо вокруг берега", EditorStyles.boldLabel);
        shoreOffset = EditorGUILayout.Slider("Отступ от берега", shoreOffset, 0f, 12f);
        contourTolerance = EditorGUILayout.Slider("Допуск поиска береговой линии", contourTolerance, 0.05f, 2f);
        plantCount = EditorGUILayout.IntSlider("Количество водорослей", plantCount, 12, 240);

        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField("Вариативность моделей", EditorStyles.boldLabel);
        minScale = EditorGUILayout.Slider("Минимальный размер", minScale, 0.3f, 1.5f);
        maxScale = EditorGUILayout.Slider("Максимальный размер", maxScale, 0.5f, 2.0f);
        randomSeed = EditorGUILayout.IntField("Seed", randomSeed);

        EditorGUILayout.Space(10);
        using (new EditorGUI.DisabledScope(minScale > maxScale))
        {
            if (GUILayout.Button("Создать префабы и разместить водоросли", GUILayout.Height(34)))
                Generate();
        }
    }

    private void Generate()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            EditorUtility.DisplayDialog("Водоросли", "Сначала открой игровую сцену SampleScene.", "OK");
            return;
        }

        GameObject island = FindInScene(scene, IslandName);
        if (island == null)
        {
            EditorUtility.DisplayDialog("Водоросли", "В открытой сцене не найден объект «ОстровГлавный».", "OK");
            return;
        }

        Terrain terrain = island.GetComponent<Terrain>();
        if (terrain == null)
            terrain = island.GetComponentInChildren<Terrain>(true);

        if (terrain == null || terrain.terrainData == null)
        {
            EditorUtility.DisplayDialog("Водоросли", "У объекта «ОстровГлавный» не найден Terrain или TerrainData.", "OK");
            return;
        }

        EnsurePrefabFolder();
        GameObject[] prefabs = CreateOrUpdatePrefabs();
        if (prefabs == null)
            return;

        Transform oldRoot = FindInScene(scene, GeneratedRootName)?.transform;
        if (oldRoot != null)
            Undo.DestroyObjectImmediate(oldRoot.gameObject);

        GameObject root = new GameObject(GeneratedRootName);
        Undo.RegisterCreatedObjectUndo(root, "Создать группу водорослей");
        SceneManager.MoveGameObjectToScene(root, scene);

        System.Random random = new System.Random(randomSeed);
        TerrainData data = terrain.terrainData;
        Vector3 terrainPosition = terrain.transform.position;
        Vector3 terrainScale = terrain.transform.lossyScale;
        float sizeX = data.size.x * terrainScale.x;
        float sizeZ = data.size.z * terrainScale.z;
        Vector3 center = terrainPosition + new Vector3(sizeX * 0.5f, 0f, sizeZ * 0.5f);

        int spawned = 0;
        for (int i = 0; i < plantCount; i++)
        {
            float angle = (i * 137.507764f + NextFloat(random, -7f, 7f)) * Mathf.Deg2Rad;
            float edgeDistance = FindShoreDistance(terrain, center, angle, sizeX, sizeZ, mainWaterHeight, contourTolerance);
            if (edgeDistance <= 0f)
                continue;

            float distance = edgeDistance + shoreOffset + NextFloat(random, -0.6f, 0.8f);
            Vector3 position = center + new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);

            float band = random.NextDouble() < 0.22 ? lowerBandOffset :
                         random.NextDouble() < 0.17 ? upperBandOffset : 0f;
            position.y = mainWaterHeight + band + NextFloat(random, -heightJitter, heightJitter);

            int variant = random.Next(prefabs.Length);
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[variant], scene);
            if (instance == null)
                continue;

            Undo.RegisterCreatedObjectUndo(instance, "Разместить водоросль");
            instance.name = Definitions[variant].Name;
            instance.transform.SetParent(root.transform, true);
            instance.transform.SetPositionAndRotation(
                position,
                Quaternion.Euler(NextFloat(random, -4f, 4f), NextFloat(random, 0f, 360f), NextFloat(random, -4f, 4f)));

            float scale = NextFloat(random, minScale, maxScale) * Definitions[variant].BaseScale;
            instance.transform.localScale = Vector3.one * scale;
            spawned++;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = root;
        EditorUtility.DisplayDialog(
            "Водоросли размещены",
            "Создано prefab-ассетов: 3\nРазмещено экземпляров: " + spawned +
            "\n\nСцена помечена как изменённая. Сохрани её сочетанием Ctrl+S.",
            "Отлично");
    }

    private GameObject[] CreateOrUpdatePrefabs()
    {
        GameObject[] result = new GameObject[Definitions.Length];

        for (int i = 0; i < Definitions.Length; i++)
        {
            string modelPath = SeaweedFolder + "/" + Definitions[i].Name + ".obj";
            string prefabPath = PrefabFolder + "/" + Definitions[i].Name + ".prefab";
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);

            if (model == null)
            {
                EditorUtility.DisplayDialog("Не найдена модель", "Не удалось загрузить модель:\n" + modelPath, "OK");
                return null;
            }

            GameObject temporary = (GameObject)PrefabUtility.InstantiatePrefab(model);
            if (temporary == null)
            {
                EditorUtility.DisplayDialog("Ошибка префаба", "Не удалось создать временный экземпляр " + model.name, "OK");
                return null;
            }

            temporary.name = Definitions[i].Name;
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(temporary, prefabPath);
            DestroyImmediate(temporary);

            if (saved == null)
            {
                EditorUtility.DisplayDialog("Ошибка префаба", "Не удалось сохранить prefab:\n" + prefabPath, "OK");
                return null;
            }

            result[i] = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return result;
    }

    private static float FindShoreDistance(Terrain terrain, Vector3 center, float angle, float sizeX, float sizeZ, float waterLevel, float tolerance)
    {
        float cos = Mathf.Cos(angle);
        float sin = Mathf.Sin(angle);
        float halfX = sizeX * 0.5f;
        float halfZ = sizeZ * 0.5f;
        float maxDistanceX = Mathf.Abs(cos) < 0.0001f ? float.PositiveInfinity : halfX / Mathf.Abs(cos);
        float maxDistanceZ = Mathf.Abs(sin) < 0.0001f ? float.PositiveInfinity : halfZ / Mathf.Abs(sin);
        float maxDistance = Mathf.Min(maxDistanceX, maxDistanceZ);
        float step = Mathf.Clamp(Mathf.Min(sizeX, sizeZ) / 300f, 0.5f, 2.0f);
        bool wasAboveWater = false;
        float lastAboveDistance = 0f;

        for (float distance = 0f; distance <= maxDistance; distance += step)
        {
            float x = center.x + cos * distance;
            float z = center.z + sin * distance;
            float u = Mathf.Clamp01((x - terrain.transform.position.x) / sizeX);\n            float v = Mathf.Clamp01((z - terrain.transform.position.z) / sizeZ);\n            float worldHeight = terrain.transform.position.y + terrain.terrainData.GetInterpolatedHeight(u, v) * terrain.transform.lossyScale.y;

            if (worldHeight >= waterLevel - tolerance)
            {
                wasAboveWater = true;
                lastAboveDistance = distance;
            }
            else if (wasAboveWater)
            {
                return Mathf.Max(0f, (lastAboveDistance + distance) * 0.5f);
            }
        }

        // If the terrain's edge is above the configured water plane, use its boundary as the shoreline fallback.
        return maxDistance > 0f ? maxDistance : 0f;
    }

    private static GameObject FindInScene(Scene scene, string objectName)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == objectName)
                return root;

            Transform[] children = root.GetComponentsInChildren<Transform>(true);
            foreach (Transform child in children)
                if (child.name == objectName)
                    return child.gameObject;
        }

        return null;
    }

    private static void EnsurePrefabFolder()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Models/Seaweed"))
            AssetDatabase.CreateFolder("Assets/Models", "Seaweed");

        if (!AssetDatabase.IsValidFolder(PrefabFolder))
            AssetDatabase.CreateFolder(SeaweedFolder, "Prefabs");
    }

    private static float NextFloat(System.Random random, float min, float max)
    {
        return min + (float)random.NextDouble() * (max - min);
    }

    private sealed class SeaweedDefinition
    {
        public readonly string Name;
        public readonly float BaseScale;

        public SeaweedDefinition(string name, float baseScale)
        {
            Name = name;
            BaseScale = baseScale;
        }
    }
}
