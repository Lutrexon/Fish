using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Генерирует стилизованные островные деревья и заменяет ими старые Terrain tree prototypes,
/// сохраняя координаты существующих TreeInstance.
/// Unity 2022.3 / URP 14.
/// </summary>
public static class ГенераторНовыхДеревьев
{
    private const string Root = "Assets/Модели/ДеревьяОстрова";
    private const string MeshFolder = Root + "/Меши";
    private const string MaterialFolder = Root + "/Материалы";
    private const string PrefabFolder = Root + "/Префабы";
    private const string ShaderName = "IslandNature/VertexColorWind";

    private static readonly Color LeafTop = Hex("#B8D95B");
    private static readonly Color LeafSun = Hex("#9FC64B");
    private static readonly Color LeafMid = Hex("#83AE49");
    private static readonly Color LeafShade = Hex("#668F62");
    private static readonly Color PineTop = Hex("#A9CE68");
    private static readonly Color PineSun = Hex("#80B65B");
    private static readonly Color PineMid = Hex("#639A55");
    private static readonly Color PineShade = Hex("#527F60");
    private static readonly Color BarkLight = Hex("#B88762");
    private static readonly Color BarkMid = Hex("#987052");
    private static readonly Color BarkShade = Hex("#765D4C");
    private static readonly Color GroundColor = Hex("#A38B58");
    private static readonly Color StoneColor = Hex("#B5A58A");

    [MenuItem("Инструменты/Остров/Деревья/1. Создать новые модели")]
    public static void СоздатьМодели()
    {
        EnsureFolders();
        Shader shader = Shader.Find(ShaderName);
        if (shader == null)
        {
            Debug.LogError("Не найден шейдер " + ShaderName + ". Убедитесь, что IslandNatureVertexColorWind.shader находится в Assets.");
            return;
        }

        Material bark = MakeMaterial("Островная_кора", 0.92f, 0.18f, 0.3f);
        Material leaves = MakeMaterial("Островная_листва", 1f, 0.24f, 0.3f);
        Material pine = MakeMaterial("Островная_хвоя", 1f, 0.22f, 0.3f);
        Material ground = MakeMaterial("Островной_подлесок", 1f, 0.12f, 0.3f);

        CreateBroadleafVariant(0, bark, leaves, ground);
        CreateBroadleafVariant(1, bark, leaves, ground);
        CreateBroadleafVariant(2, bark, leaves, ground);
        CreatePineVariant(0, bark, pine, ground);
        CreatePineVariant(1, bark, pine, ground);
        CreatePineVariant(2, bark, pine, ground);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Созданы 3 варианта широколиственного дерева и 3 варианта островной ели: " + PrefabFolder);
    }

    [MenuItem("Инструменты/Остров/Деревья/2. Создать модели и обновить деревья на открытых Terrain")]
    public static void СоздатьИОбновитьTerrain()
    {
        СоздатьМодели();
        if (Shader.Find(ShaderName) == null) return;
        int replaced = ReplaceTerrainTrees();
        ApplyIslandLighting();
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkAllScenesDirty();
        if (replaced == 0)
            Debug.LogWarning("Не найдено деревьев Terrain с именами Tree_01 / Tree_02, broadleaf / pine. Проверьте имена Tree Prototypes на открытом Terrain.");
        else
            Debug.Log("Островные деревья назначены. Обновлено экземпляров Terrain: " + replaced +
                      ". Позиции сохранены, ели уменьшены, варианты распределены автоматически; для просмотра сохраните сцену.");
    }

    private static void EnsureFolders()
    {
        EnsureFolder("Assets/Модели");
        EnsureFolder(Root);
        EnsureFolder(MeshFolder);
        EnsureFolder(MaterialFolder);
        EnsureFolder(PrefabFolder);
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
        string name = System.IO.Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }

    private static Material MakeMaterial(string name, float tint, float wind, float speed)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find(ShaderName));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = Shader.Find(ShaderName);
        mat.name = name;
        mat.SetColor("_ColorTint", Color.white * tint);
        mat.SetFloat("_WindAmplitude", wind);
        mat.SetFloat("_WindSpeed", speed);
        mat.SetFloat("_WrapLighting", 0.42f);
        mat.SetFloat("_AmbientBoost", 1.18f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void CreateBroadleafVariant(int variant, Material bark, Material leaves, Material ground)
    {
        float scale = variant == 0 ? 1f : (variant == 1 ? 0.91f : 1.06f);
        float lean = variant == 1 ? -0.22f : (variant == 2 ? 0.18f : 0f);
        var trunk = new MeshBuilder();
        var crown = new MeshBuilder();
        var dressing = new MeshBuilder();

        trunk.TaperedTrunk(5.65f * scale, lean, 0.34f, 0.115f, BarkLight, BarkMid, BarkShade);
        trunk.Branch(new Vector3(0, 2.45f * scale, 0), new Vector3(-1.05f * scale + lean, 4.05f * scale, 0.18f), 0.16f, 0.045f);
        trunk.Branch(new Vector3(0, 2.65f * scale, 0), new Vector3(0.98f * scale + lean, 4.18f * scale, -0.2f), 0.15f, 0.04f);
        trunk.Branch(new Vector3(0, 2.95f * scale, 0), new Vector3(0.08f + lean, 4.4f * scale, 0.95f * scale), 0.12f, 0.035f);
        trunk.Branch(new Vector3(0, 3.05f * scale, 0), new Vector3(-0.1f + lean, 4.32f * scale, -0.92f * scale), 0.115f, 0.032f);

        Vector3[] centers =
        {
            new Vector3(0.00f, 4.55f, 0.00f),
            new Vector3(-0.88f, 4.45f, 0.10f),
            new Vector3(0.88f, 4.58f, -0.10f),
            new Vector3(0.12f, 4.55f, 0.86f),
            new Vector3(-0.12f, 4.62f, -0.84f),
            new Vector3(0.08f, 5.38f, 0.04f)
        };
        Vector3[] sizes =
        {
            new Vector3(1.25f, 1.12f, 1.16f),
            new Vector3(0.94f, 0.91f, 0.98f),
            new Vector3(1.00f, 0.96f, 0.94f),
            new Vector3(0.93f, 0.88f, 0.91f),
            new Vector3(0.90f, 0.90f, 0.92f),
            new Vector3(0.84f, 0.88f, 0.82f)
        };
        for (int i = 0; i < centers.Length; i++)
        {
            Vector3 c = centers[i];
            c.x += lean * Mathf.Clamp01(c.y / 5.5f);
            c *= scale;
            crown.Ellipsoid(c, sizes[i] * scale, 9, 6, 0.075f, LeafShade, LeafMid, LeafSun, LeafTop, 0.78f);
        }

        AddGroundDressing(dressing, scale, false);
        string suffix = variant == 0 ? "A" : (variant == 1 ? "B" : "C");
        SaveTree("Островное_Лиственное_" + suffix, trunk.Build("Лиственное_ствол_" + suffix),
            crown.Build("Лиственная_крона_" + suffix), dressing.Build("Подлесок_лиственный_" + suffix),
            bark, leaves, ground, 6.55f * scale, 0.32f);
    }

    private static void CreatePineVariant(int variant, Material bark, Material needles, Material ground)
    {
        float scale = variant == 0 ? 0.88f : (variant == 1 ? 0.82f : 0.94f);
        float lean = variant == 1 ? 0.14f : (variant == 2 ? -0.1f : 0f);
        float height = 6.45f * scale;
        var trunk = new MeshBuilder();
        var crown = new MeshBuilder();
        var dressing = new MeshBuilder();

        trunk.TaperedTrunk(height, lean, 0.25f, 0.045f, BarkLight, BarkMid, BarkShade);
        // Внутренний хвойный сердечник закрывает ствол между ярусами, не оставляя тёмных/рыжих щелей.
        crown.Cylinder(new Vector3(0, 0.95f * scale, 0), new Vector3(lean, height, 0),
            0.29f * scale, 0.035f * scale, 8, PineShade, PineMid, PineTop);
        float[] levels = { 1.38f, 2.28f, 3.18f, 4.08f, 4.92f, 5.65f };
        float[] radii = { 1.48f, 1.30f, 1.12f, 0.91f, 0.70f, 0.49f };
        for (int tier = 0; tier < levels.Length; tier++)
        {
            float radius = radii[tier] * scale;
            float y = levels[tier] * scale;
            crown.PineTier(new Vector3(lean * (y / height), y, 0), radius,
                (tier < 2 ? 0.82f : 0.72f) * scale, 12, tier * 0.41f,
                PineShade, PineMid, PineSun, PineTop, 0.82f);
        }
        crown.Ellipsoid(new Vector3(lean, height - 0.25f * scale, 0),
            new Vector3(0.25f, 0.62f, 0.25f) * scale, 7, 5, 0.04f,
            PineMid, PineSun, PineSun, PineTop, 0.9f);

        AddGroundDressing(dressing, scale, true);
        string suffix = variant == 0 ? "A" : (variant == 1 ? "B" : "C");
        SaveTree("Островная_Ель_" + suffix, trunk.Build("Ель_ствол_" + suffix),
            crown.Build("Ель_крона_" + suffix), dressing.Build("Подлесок_хвойный_" + suffix),
            bark, needles, ground, height + 0.25f * scale, 0.24f);
    }

    private static void AddGroundDressing(MeshBuilder builder, float scale, bool conifer)
    {
        // Низкий неровный островок почвы/мха, частично скрывающий стык ствола с травой.
        builder.Ellipsoid(new Vector3(0, 0.055f, 0), new Vector3(0.88f, 0.09f, 0.82f) * scale,
            10, 3, 0.12f, GroundColor, Hex("#82965A"), Hex("#9EAE60"), Hex("#B4BE68"), 0.05f);
        for (int i = 0; i < 5; i++)
        {
            float a = i * Mathf.PI * 2f / 5f + 0.3f;
            Vector3 p = new Vector3(Mathf.Cos(a) * 0.67f, 0.12f, Mathf.Sin(a) * 0.67f) * scale;
            Vector3 shrubSize = conifer ? new Vector3(0.25f, 0.18f, 0.24f) : new Vector3(0.28f, 0.2f, 0.25f);
            builder.Ellipsoid(p, shrubSize * scale, 6, 3, 0.1f,
                LeafShade, LeafMid, conifer ? PineSun : LeafSun, conifer ? PineTop : LeafTop, 0.18f);
        }
        for (int i = 0; i < 4; i++)
        {
            float a = i * 2.39996f;
            Vector3 p = new Vector3(Mathf.Cos(a) * 0.9f, 0.07f, Mathf.Sin(a) * 0.78f) * scale;
            builder.Ellipsoid(p, new Vector3(0.13f, 0.09f, 0.11f) * scale, 5, 3, 0.06f,
                StoneColor, Hex("#A69A83"), Hex("#BEB49D"), Hex("#C8BFA9"), 0f);
        }
    }

    private static void SaveTree(string name, Mesh trunk, Mesh crown, Mesh dressing,
        Material bark, Material foliage, Material ground, float height, float colliderRadius)
    {
        SaveMesh(name + "_Ствол", trunk);
        SaveMesh(name + "_Крона", crown);
        SaveMesh(name + "_Основание", dressing);

        GameObject root = new GameObject(name);
        CreateMeshPart(root.transform, "Ствол и ветви", trunk, bark);
        CreateMeshPart(root.transform, "Крона", crown, foliage);
        CreateMeshPart(root.transform, "Земля, мох и камни", dressing, ground);

        CapsuleCollider collider = root.AddComponent<CapsuleCollider>();
        collider.center = new Vector3(0, height * 0.34f, 0);
        collider.height = height * 0.68f;
        collider.radius = colliderRadius;

        string prefabPath = PrefabFolder + "/" + name + ".prefab";
        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        UnityEngine.Object.DestroyImmediate(root);
    }

    private static void SaveMesh(string name, Mesh mesh)
    {
        string path = MeshFolder + "/" + name + ".asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
    }

    private static void CreateMeshPart(Transform parent, string name, Mesh mesh, Material material)
    {
        GameObject part = new GameObject(name);
        part.transform.SetParent(parent, false);
        part.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = part.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.On;
        renderer.receiveShadows = true;
        renderer.lightProbeUsage = LightProbeUsage.BlendProbes;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
    }

    [MenuItem("Инструменты/Остров/Деревья/3. Настроить мягкий солнечный свет и дымку")]
    public static void ApplyIslandLighting()
    {
        // Мягкая небесная подсветка без почти чёрных провалов в тенях.
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Hex("#B9D7E5");
        RenderSettings.ambientEquatorColor = Hex("#C8D99B");
        RenderSettings.ambientGroundColor = Hex("#8F8A68");
        RenderSettings.ambientIntensity = 1.12f;

        // Сохраняем бирюзовую атмосферу горизонта, но делаем переход светлее и мягче.
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = Hex("#B9DCD7");
        RenderSettings.fogStartDistance = 70f;
        RenderSettings.fogEndDistance = 480f;

        Light[] lights = Resources.FindObjectsOfTypeAll<Light>();
        foreach (Light light in lights)
        {
            if (light == null || !light.gameObject.scene.IsValid() || light.type != LightType.Directional) continue;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.72f;
            EditorUtility.SetDirty(light);
        }
        Debug.Log("Применены мягкий трёхцветный ambient, светлая морская дымка и мягкие тени. Настройки Volume/Post Processing не менялись.");
    }

    private static int ReplaceTerrainTrees()
    {
        GameObject[] loaded = Resources.FindObjectsOfTypeAll<GameObject>();
        Terrain[] terrains = Array.ConvertAll(
            Array.FindAll(loaded, go => go != null && go.scene.IsValid() && go.GetComponent<Terrain>() != null),
            go => go.GetComponent<Terrain>());

        var processed = new HashSet<int>();
        int replacedCount = 0;
        foreach (Terrain terrain in terrains)
        {
            if (terrain == null || terrain.terrainData == null) continue;
            TerrainData data = terrain.terrainData;
            if (!processed.Add(data.GetInstanceID())) continue;

            TreePrototype[] oldPrototypes = data.treePrototypes;
            if (oldPrototypes == null || oldPrototypes.Length == 0) continue;
            var newPrototypes = new List<TreePrototype>();
            var remap = new Dictionary<int, int[]>();
            var replacedPrototypeIndices = new HashSet<int>();
            var grassClearZones = new List<Vector3>();

            for (int i = 0; i < oldPrototypes.Length; i++)
            {
                GameObject prefab = oldPrototypes[i].prefab;
                string oldName = prefab != null ? prefab.name.ToLowerInvariant() : "";
                bool broadleaf = oldName.Contains("tree_01") || oldName.Contains("broadleaf") || oldName.Contains("листвен");
                bool pine = oldName.Contains("tree_02") || oldName.Contains("pine") || oldName.Contains("conifer") || oldName.Contains("ель");

                if (broadleaf || pine)
                {
                    int start = newPrototypes.Count;
                    string prefix = broadleaf ? "Островное_Лиственное_" : "Островная_Ель_";
                    for (int v = 0; v < 3; v++)
                    {
                        string suffix = v == 0 ? "A" : (v == 1 ? "B" : "C");
                        GameObject replacement = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "/" + prefix + suffix + ".prefab");
                        if (replacement != null)
                            newPrototypes.Add(new TreePrototype { prefab = replacement, bendFactor = broadleaf ? 0.28f : 0.2f });
                    }
                    if (newPrototypes.Count > start)
                    {
                        remap[i] = new int[] { start, newPrototypes.Count - start };
                        replacedPrototypeIndices.Add(i);
                    }
                    else
                    {
                        int unchangedIndex = newPrototypes.Count;
                        newPrototypes.Add(oldPrototypes[i]);
                        remap[i] = new int[] { unchangedIndex, 1 };
                    }
                }
                else
                {
                    int unchangedIndex = newPrototypes.Count;
                    newPrototypes.Add(oldPrototypes[i]);
                    remap[i] = new int[] { unchangedIndex, 1 };
                }
            }

            if (replacedPrototypeIndices.Count == 0) continue;
            TreeInstance[] instances = data.treeInstances;
            for (int i = 0; i < instances.Length; i++)
            {
                TreeInstance instance = instances[i];
                if (!remap.TryGetValue(instance.prototypeIndex, out int[] target)) continue;
                int oldIndex = instance.prototypeIndex;
                int variant = 0;
                if (replacedPrototypeIndices.Contains(oldIndex))
                {
                    string sourceName = oldPrototypes[oldIndex].prefab != null
                        ? oldPrototypes[oldIndex].prefab.name.ToLowerInvariant() : "";
                    variant = Mathf.Clamp(Mathf.FloorToInt(Hash01(instance.position.x, instance.position.z, oldIndex) * target[1]), 0, target[1] - 1);
                    // Сохраняем исходную посадку, но делаем хвойные деревья компактнее.
                    bool isPine = sourceName.Contains("tree_02") || sourceName.Contains("pine") || sourceName.Contains("conifer") || sourceName.Contains("ель");
                    if (isPine)
                    {
                        instance.widthScale *= 0.82f;
                        instance.heightScale *= 0.82f;
                    }
                    grassClearZones.Add(new Vector3(instance.position.x, instance.position.z, isPine ? 1.05f : 0.92f));
                    replacedCount++;
                }
                instance.prototypeIndex = target[0] + variant;
                instances[i] = instance;
            }

            Undo.RecordObject(data, "Обновить островные деревья и расчистить траву");
            data.treePrototypes = newPrototypes.ToArray();
            data.SetTreeInstances(instances, false);
            ClearGrassAtTreeBases(data, grassClearZones);
            EditorUtility.SetDirty(data);
        }
        return replacedCount;
    }

    private static void ClearGrassAtTreeBases(TerrainData data, List<Vector3> zones)
    {
        if (zones == null || zones.Count == 0) return;
        DetailPrototype[] details = data.detailPrototypes;
        if (details == null || details.Length == 0) return;

        int width = data.detailWidth;
        int height = data.detailHeight;
        for (int layer = 0; layer < details.Length; layer++)
        {
            DetailPrototype prototype = details[layer];
            string detailName = prototype.prototype != null ? prototype.prototype.name :
                (prototype.prototypeTexture != null ? prototype.prototypeTexture.name : "");
            detailName = detailName.ToLowerInvariant();
            if (!detailName.Contains("grass") && !detailName.Contains("трава") && !detailName.Contains("tuft"))
                continue;

            int[,] map = data.GetDetailLayer(0, 0, width, height, layer);
            foreach (Vector3 zone in zones)
            {
                int centerX = Mathf.Clamp(Mathf.RoundToInt(zone.x * (width - 1)), 0, width - 1);
                int centerZ = Mathf.Clamp(Mathf.RoundToInt(zone.y * (height - 1)), 0, height - 1);
                int radiusX = Mathf.Max(1, Mathf.CeilToInt(zone.z / Mathf.Max(0.01f, data.size.x) * width));
                int radiusZ = Mathf.Max(1, Mathf.CeilToInt(zone.z / Mathf.Max(0.01f, data.size.z) * height));
                int minX = Mathf.Max(0, centerX - radiusX);
                int maxX = Mathf.Min(width - 1, centerX + radiusX);
                int minZ = Mathf.Max(0, centerZ - radiusZ);
                int maxZ = Mathf.Min(height - 1, centerZ + radiusZ);

                for (int z = minZ; z <= maxZ; z++)
                for (int x = minX; x <= maxX; x++)
                {
                    float dx = (x - centerX) / (float)radiusX;
                    float dz = (z - centerZ) / (float)radiusZ;
                    if (dx * dx + dz * dz <= 1f) map[z, x] = 0;
                }
            }
            data.SetDetailLayer(0, 0, layer, map);
        }
    }

    private static float Hash01(float x, float z, int seed)
    {
        float v = Mathf.Sin(x * 127.1f + z * 311.7f + seed * 74.7f) * 43758.5453f;
        return v - Mathf.Floor(v);
    }

    private static Color Hex(string value)
    {
        Color color;
        ColorUtility.TryParseHtmlString(value, out color);
        return color;
    }

    private sealed class MeshBuilder
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<Color> colors = new List<Color>();
        private readonly List<int> triangles = new List<int>();

        public void TaperedTrunk(float height, float lean, float bottomRadius, float topRadius,
            Color light, Color mid, Color shade)
        {
            Vector3[] centers =
            {
                new Vector3(0, 0, 0),
                new Vector3(lean * 0.15f, height * 0.16f, 0),
                new Vector3(lean * 0.45f, height * 0.55f, 0),
                new Vector3(lean, height, 0)
            };
            float[] radii = { bottomRadius * 1.42f, bottomRadius, Mathf.Lerp(bottomRadius, topRadius, 0.62f), topRadius };
            for (int i = 0; i < centers.Length - 1; i++)
                Cylinder(centers[i], centers[i + 1], radii[i], radii[i + 1], 9, shade, mid, light);
            // Корневые лапы, плавно расходящиеся в траву.
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2f / 5f;
                Vector3 end = new Vector3(Mathf.Cos(a) * bottomRadius * 2.15f, 0.045f, Mathf.Sin(a) * bottomRadius * 2.15f);
                Branch(new Vector3(0, 0.18f, 0), end, bottomRadius * 0.34f, 0.035f);
            }
        }

        public void Branch(Vector3 a, Vector3 b, float radiusA, float radiusB)
        {
            Cylinder(a, b, radiusA, radiusB, 6, BarkShade, BarkMid, BarkLight);
        }

        public void Cylinder(Vector3 a, Vector3 b, float ra, float rb, int sides, Color dark, Color middle, Color light)
        {
            Vector3 axis = (b - a).normalized;
            Vector3 tangent = Vector3.Cross(axis, Vector3.forward);
            if (tangent.sqrMagnitude < 0.001f) tangent = Vector3.Cross(axis, Vector3.right);
            tangent.Normalize();
            Vector3 bitangent = Vector3.Cross(axis, tangent).normalized;
            Vector3[] ringA = new Vector3[sides];
            Vector3[] ringB = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float angle = i * Mathf.PI * 2f / sides;
                float noise = 1f + Mathf.Sin(i * 12.31f) * 0.035f;
                Vector3 radial = tangent * Mathf.Cos(angle) + bitangent * Mathf.Sin(angle);
                ringA[i] = a + radial * ra * noise;
                ringB[i] = b + radial * rb * noise;
            }
            for (int i = 0; i < sides; i++)
            {
                int n = (i + 1) % sides;
                Color c0 = Color.Lerp(dark, middle, 0.45f + 0.35f * Mathf.Sin(i * 1.7f));
                Color c1 = Color.Lerp(middle, light, 0.28f + 0.45f * Mathf.Cos(i * 1.7f));
                Face(ringA[i], ringB[i], ringA[n], c0, c1, c0, Vector3.Lerp(a, b, 0.5f));
                Face(ringA[n], ringB[i], ringB[n], c0, c1, c1, Vector3.Lerp(a, b, 0.5f));
            }
        }

        public void Ellipsoid(Vector3 center, Vector3 scale, int segments, int rings, float irregularity,
            Color bottom, Color lower, Color upper, Color top, float wind)
        {
            Vector3[,] points = new Vector3[rings + 1, segments];
            Color[,] tint = new Color[rings + 1, segments];
            for (int y = 0; y <= rings; y++)
            {
                float v = y / (float)rings;
                float phi = Mathf.PI * v;
                for (int x = 0; x < segments; x++)
                {
                    float theta = x * Mathf.PI * 2f / segments;
                    float noise = 1f + Mathf.Sin(theta * 3f + phi * 4f) * irregularity
                        + Mathf.Cos(theta * 5f - phi * 2f) * irregularity * 0.4f;
                    Vector3 p = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta) * scale.x,
                        Mathf.Cos(phi) * scale.y, Mathf.Sin(phi) * Mathf.Sin(theta) * scale.z) * noise;
                    points[y, x] = center + p;
                    float h = Mathf.InverseLerp(-scale.y, scale.y, p.y);
                    Color col = h < 0.35f ? Color.Lerp(bottom, lower, h / 0.35f) :
                        (h < 0.78f ? Color.Lerp(lower, upper, (h - 0.35f) / 0.43f) : Color.Lerp(upper, top, (h - 0.78f) / 0.22f));
                    float sideLight = 0.92f + 0.08f * Mathf.Clamp01(Mathf.Cos(theta - 0.7f));
                    tint[y, x] = col * sideLight;
                }
            }
            for (int y = 0; y < rings; y++)
            for (int x = 0; x < segments; x++)
            {
                int n = (x + 1) % segments;
                Face(points[y, x], points[y + 1, x], points[y, n], tint[y, x], tint[y + 1, x], tint[y, n], center, wind);
                Face(points[y, n], points[y + 1, x], points[y + 1, n], tint[y, n], tint[y + 1, x], tint[y + 1, n], center, wind);
            }
        }

        public void PineTier(Vector3 center, float radius, float height, int segments, float phase,
            Color dark, Color middle, Color light, Color top, float wind)
        {
            float[] y = { height * 0.52f, height * 0.18f, -height * 0.18f, -height * 0.48f };
            float[] r = { radius * 0.18f, radius, radius * 0.88f, radius * 0.48f };
            Vector3[,] points = new Vector3[4, segments];
            Color[,] colors = new Color[4, segments];
            for (int ring = 0; ring < 4; ring++)
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments + phase;
                float variation = 0.94f + 0.06f * Mathf.Sin(i * 2.4f + phase * 7f);
                float droop = ring >= 2 ? Mathf.Pow(Mathf.Max(0, r[ring] / radius), 1.6f) * height * 0.12f : 0;
                points[ring, i] = center + new Vector3(Mathf.Cos(a) * r[ring] * variation, y[ring] - droop, Mathf.Sin(a) * r[ring] * variation);
                Color baseColor = ring == 0 ? top : (ring == 1 ? light : (ring == 2 ? middle : dark));
                colors[ring, i] = Color.Lerp(baseColor, light, Mathf.Clamp01(Mathf.Cos(a - 0.8f) * 0.18f + 0.12f));
            }
            for (int ring = 0; ring < 3; ring++)
            for (int i = 0; i < segments; i++)
            {
                int n = (i + 1) % segments;
                Vector3 outward = new Vector3(Mathf.Cos((i + 0.5f) * Mathf.PI * 2f / segments + phase), 0.12f,
                    Mathf.Sin((i + 0.5f) * Mathf.PI * 2f / segments + phase));
                Face(points[ring, i], points[ring + 1, i], points[ring, n], colors[ring, i], colors[ring + 1, i], colors[ring, n], center, wind);
                Face(points[ring, n], points[ring + 1, i], points[ring + 1, n], colors[ring, n], colors[ring + 1, i], colors[ring + 1, n], center + outward * radius, wind);
            }
        }

        private void Face(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc, Vector3 outward, float wind = 0.0f)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), ((a + b + c) / 3f) - outward) < 0f)
            {
                Vector3 p = b; b = c; c = p;
                Color col = cb; cb = cc; cc = col;
            }
            Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
            int start = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            normals.Add(normal); normals.Add(normal); normals.Add(normal);
            ca.a = wind; cb.a = wind; cc.a = wind;
            colors.Add(ca); colors.Add(cb); colors.Add(cc);
            triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
        }

        public Mesh Build(string name)
        {
            Mesh mesh = new Mesh();
            mesh.name = name;
            mesh.indexFormat = vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
