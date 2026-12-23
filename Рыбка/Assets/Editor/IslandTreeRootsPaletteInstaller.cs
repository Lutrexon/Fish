using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class IslandTreeRootsPaletteInstaller
{
    private const string OutputRoot = "Assets/Модели/ДеревьяПалитра";
    private const string MeshFolder = OutputRoot + "/Меши";
    private const string MaterialFolder = OutputRoot + "/Материалы";
    private const string ShaderName = "IslandTrees/VertexColorLit";

    private sealed class TreeTarget
    {
        public string Name;
        public bool IsPine;
        public float RootRadius;
        public float RootHeight;
        public float RootWidth;
        public string PrefabPath;
        public MeshFilter TrunkFilter;
        public MeshFilter CrownFilter;
        public MeshRenderer TrunkRenderer;
        public MeshRenderer CrownRenderer;
        public GameObject Contents;
    }

    [MenuItem("Инструменты/Остров/Добавить корни и исправить палитру деревьев")]
    public static void ApplyRootsAndPalette()
    {
        Shader shader = Shader.Find(ShaderName);
        if (shader == null)
        {
            EditorUtility.DisplayDialog("Шейдер ещё не готов",
                "Не найден " + ShaderName + ". Убедитесь, что IslandTreesVertexColorLit.shader находится в Assets/Shaders/IslandTrees и дождитесь окончания компиляции.", "OK");
            return;
        }

        EnsureFolder("Assets/Модели");
        EnsureFolder(OutputRoot);
        EnsureFolder(MeshFolder);
        EnsureFolder(MaterialFolder);

        TreeTarget broadleaf = null;
        TreeTarget pine = null;
        try
        {
            // Resolve and validate BOTH prefabs before writing either one.
            broadleaf = PrepareTarget("Дерево_Островное", false, .96f, .46f, .23f);
            pine = PrepareTarget("Ель_Островная", true, .62f, .34f, .17f);

            Material bark = CreateOrUpdateMaterial("M_IslandTree_Bark_Palette", shader,
                new Color32(255, 255, 255, 255), 0f, .20f, .10f);
            Material foliage = CreateOrUpdateMaterial("M_IslandTree_Foliage_Palette", shader,
                new Color32(255, 255, 255, 255), 0f, .16f, .16f);

            ApplyToTarget(broadleaf, bark, foliage);
            ApplyToTarget(pine, bark, foliage);
            // Save only after both prefab contents have passed validation and preparation.
            PrefabUtility.SaveAsPrefabAsset(broadleaf.Contents, broadleaf.PrefabPath);
            PrefabUtility.SaveAsPrefabAsset(pine.Contents, pine.PrefabPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[IslandTrees] Добавлены отдельные корни и обновлены Vertex Colors. Исходная геометрия крон и ветвей не пересоздавалась; исходные Mesh assets не перезаписывались.");
            EditorUtility.DisplayDialog("Готово",
                "Для двух существующих префабов добавлены корни и применена палитра.\\nКроны и ветви сохранены из исходных мешей.\\nСцена, Terrain, Lighting и список префабов не изменялись.", "OK");
        }
        finally
        {
            if (broadleaf != null && broadleaf.Contents != null) PrefabUtility.UnloadPrefabContents(broadleaf.Contents);
            if (pine != null && pine.Contents != null) PrefabUtility.UnloadPrefabContents(pine.Contents);
        }
    }

    private static TreeTarget PrepareTarget(string prefabName, bool isPine, float rootRadius, float rootHeight, float rootWidth)
    {
        string[] guids = AssetDatabase.FindAssets("t:Prefab");
        var matches = new List<string>();
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset != null && asset.name == prefabName) matches.Add(path);
        }

        if (matches.Count == 0)
            throw new Exception("Не найден prefab с корневым именем '" + prefabName + "'. Ничего не сохранено.");
        if (matches.Count > 1)
            throw new Exception("Найдено несколько prefab с именем '" + prefabName + "': " + string.Join(", ", matches.ToArray()) + ". Устраните неоднозначность; ничего не сохранено.");

        var target = new TreeTarget
        {
            Name = prefabName,
            IsPine = isPine,
            RootRadius = rootRadius,
            RootHeight = rootHeight,
            RootWidth = rootWidth,
            PrefabPath = matches[0]
        };

        target.Contents = PrefabUtility.LoadPrefabContents(target.PrefabPath);
        target.TrunkFilter = FindChild(target.Contents.transform, "Ствол и ветви")?.GetComponent<MeshFilter>();
        target.CrownFilter = FindChild(target.Contents.transform, "Крона")?.GetComponent<MeshFilter>();
        Transform trunk = FindChild(target.Contents.transform, "Ствол и ветви");
        Transform crown = FindChild(target.Contents.transform, "Крона");
        target.TrunkRenderer = trunk != null ? trunk.GetComponent<MeshRenderer>() : null;
        target.CrownRenderer = crown != null ? crown.GetComponent<MeshRenderer>() : null;

        if (target.TrunkFilter == null || target.CrownFilter == null ||
            target.TrunkFilter.sharedMesh == null || target.CrownFilter.sharedMesh == null ||
            target.TrunkRenderer == null || target.CrownRenderer == null)
        {
            PrefabUtility.UnloadPrefabContents(target.Contents);
            target.Contents = null;
            throw new Exception("В prefab '" + prefabName + "' отсутствует MeshFilter/MeshRenderer или назначенный Mesh у 'Ствол и ветви'/'Крона'. Ничего не сохранено.");
        }

        if (!target.TrunkFilter.sharedMesh.isReadable || !target.CrownFilter.sharedMesh.isReadable)
        {
            PrefabUtility.UnloadPrefabContents(target.Contents);
            target.Contents = null;
            throw new Exception("Меши prefab '" + prefabName + "' недоступны для чтения. Если это импортированные FBX, включите Read/Write в Model Import Settings и повторите. Префабы не сохранены.");
        }

        return target;
    }

    private static void ApplyToTarget(TreeTarget target, Material bark, Material foliage)
    {
        Mesh trunkCopy = InstantiateReadableMesh(target.TrunkFilter.sharedMesh, target.Name + "_Trunk_Palette");
        Mesh crownCopy = InstantiateReadableMesh(target.CrownFilter.sharedMesh, target.Name + "_Crown_Palette");

        PaintBark(trunkCopy);
        if (target.IsPine) PaintPineFoliage(crownCopy);
        else PaintBroadleafFoliage(crownCopy);

        Mesh savedTrunk = SaveMeshCopy(target.Name + "_Trunk_Palette.asset", trunkCopy);
        Mesh savedCrown = SaveMeshCopy(target.Name + "_Crown_Palette.asset", crownCopy);

        target.TrunkFilter.sharedMesh = savedTrunk;
        target.CrownFilter.sharedMesh = savedCrown;
        SetAllSubmeshMaterials(target.TrunkRenderer, savedTrunk.subMeshCount, bark);
        SetAllSubmeshMaterials(target.CrownRenderer, savedCrown.subMeshCount, foliage);

        Transform roots = FindChild(target.Contents.transform, "Корни");
        if (roots == null)
        {
            var rootObject = new GameObject("Корни");
            roots = rootObject.transform;
            roots.SetParent(target.Contents.transform, false);
        }

        roots.localPosition = Vector3.zero;
        roots.localRotation = Quaternion.identity;
        roots.localScale = Vector3.one;

        MeshFilter rootFilter = roots.GetComponent<MeshFilter>();
        if (rootFilter == null) rootFilter = roots.gameObject.AddComponent<MeshFilter>();
        MeshRenderer rootRenderer = roots.GetComponent<MeshRenderer>();
        if (rootRenderer == null) rootRenderer = roots.gameObject.AddComponent<MeshRenderer>();

        Mesh rootMesh = BuildRoots(target);
        rootFilter.sharedMesh = SaveMeshCopy(target.Name + "_Roots_Palette.asset", rootMesh);
        SetAllSubmeshMaterials(rootRenderer, rootFilter.sharedMesh.subMeshCount, bark);
        rootRenderer.shadowCastingMode = ShadowCastingMode.On;
        rootRenderer.receiveShadows = true;

        // Only the two intended child renderers and the new roots child are changed.
        target.TrunkRenderer.shadowCastingMode = ShadowCastingMode.On;
        target.TrunkRenderer.receiveShadows = true;
        target.CrownRenderer.shadowCastingMode = ShadowCastingMode.On;
        target.CrownRenderer.receiveShadows = true;

    }

    private static void SetAllSubmeshMaterials(MeshRenderer renderer, int submeshCount, Material material)
    {
        int count = Mathf.Max(1, submeshCount);
        Material[] materials = new Material[count];
        for (int i = 0; i < count; i++) materials[i] = material;
        renderer.sharedMaterials = materials;
    }

    private static Mesh InstantiateReadableMesh(Mesh source, string name)
    {
        Mesh copy = UnityEngine.Object.Instantiate(source);
        copy.name = name;
        return copy;
    }

    private static Mesh SaveMeshCopy(string fileName, Mesh generated)
    {
        string path = MeshFolder + "/" + fileName;
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(generated, path);
            return generated;
        }

        generated.name = existing.name;
        EditorUtility.CopySerialized(generated, existing);
        EditorUtility.SetDirty(existing);
        UnityEngine.Object.DestroyImmediate(generated);
        return existing;
    }

    private static void PaintBark(Mesh mesh)
    {
        Color main = Hex("#6E4730");
        Color sun = Hex("#8A5A3B");
        Color shade = Hex("#4D3222");
        Vector3[] vertices = mesh.vertices;
        Vector3[] normals = GetNormals(mesh);
        Bounds bounds = mesh.bounds;
        Color32[] colors = new Color32[vertices.Length];
        Vector3 sunDirection = new Vector3(-.45f, .35f, -.82f).normalized;

        for (int i = 0; i < vertices.Length; i++)
        {
            float height01 = Mathf.InverseLerp(bounds.min.y, bounds.max.y, vertices[i].y);
            float sunFacing = Mathf.Clamp01(Vector3.Dot(normals[i].normalized, sunDirection));
            Color color = Color.Lerp(main, sun, Mathf.Clamp01(sunFacing * .62f + height01 * .12f));
            if (height01 < .12f) color = Color.Lerp(shade, main, height01 / .12f);
            colors[i] = color;
        }
        mesh.colors32 = colors;
    }

    private static void PaintBroadleafFoliage(Mesh mesh)
    {
        Color sun = Hex("#A8D149");
        Color sunLight = Hex("#B8DA55");
        Color mid = Hex("#68A840");
        Color midAlt = Hex("#5E9C3B");
        Color shade = Hex("#32705C");
        Color shadeAlt = Hex("#3B7D66");

        Vector3[] vertices = mesh.vertices;
        Vector3[] normals = GetNormals(mesh);
        Bounds bounds = mesh.bounds;
        Color32[] colors = new Color32[vertices.Length];

        for (int i = 0; i < vertices.Length; i++)
        {
            float y = Mathf.InverseLerp(bounds.min.y, bounds.max.y, vertices[i].y);
            float up = normals[i].normalized.y;
            Color color;
            if (up > .48f || (y > .76f && up > .05f))
                color = Color.Lerp(sun, sunLight, Mathf.Clamp01((up + y) * .5f));
            else if (up < -.22f || y < .20f)
                color = Color.Lerp(shade, shadeAlt, Mathf.Clamp01((vertices[i].x + vertices[i].z) * .2f + .5f));
            else
                color = Color.Lerp(midAlt, mid, Mathf.Clamp01(up + .35f));
            colors[i] = color;
        }
        mesh.colors32 = colors;
    }

    private static void PaintPineFoliage(Mesh mesh)
    {
        Color sun = Hex("#8FB548");
        Color sunLight = Hex("#9EC252");
        Color mid = Hex("#3A7D58");
        Color midAlt = Hex("#2F6E4E");
        Color shade = Hex("#22524A");
        Color shadeAlt = Hex("#285A50");
        Color hidden = Hex("#234A3E");

        Vector3[] vertices = mesh.vertices;
        Vector3[] normals = GetNormals(mesh);
        Bounds bounds = mesh.bounds;
        float radialMax = Mathf.Max(bounds.extents.x, bounds.extents.z, .001f);
        Color32[] colors = new Color32[vertices.Length];

        for (int i = 0; i < vertices.Length; i++)
        {
            float y = Mathf.InverseLerp(bounds.min.y, bounds.max.y, vertices[i].y);
            float radial = new Vector2(vertices[i].x - bounds.center.x, vertices[i].z - bounds.center.z).magnitude / radialMax;
            float up = normals[i].normalized.y;
            Color color;

            // Vertices close to the central axis are hidden between tiers: force deep green,
            // never the old red-brown/black material color.
            if (radial < .19f)
                color = hidden;
            else if ((up > .42f && y > .28f) || y > .88f)
                color = Color.Lerp(sun, sunLight, Mathf.Clamp01((up + y) * .5f));
            else if (up < -.18f || y < .22f)
                color = Color.Lerp(shade, shadeAlt, Mathf.Clamp01((vertices[i].x - vertices[i].z) * .15f + .5f));
            else
                color = Color.Lerp(midAlt, mid, Mathf.Clamp01(up + .45f));
            colors[i] = color;
        }
        mesh.colors32 = colors;
    }

    private static Vector3[] GetNormals(Mesh mesh)
    {
        Vector3[] normals = mesh.normals;
        if (normals == null || normals.Length != mesh.vertexCount)
        {
            mesh.RecalculateNormals();
            normals = mesh.normals;
        }
        return normals;
    }

    private static Mesh BuildRoots(TreeTarget target)
    {
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        var colors = new List<Color>();
        int count = 5;
        float phase = target.IsPine ? .18f : .07f;

        for (int i = 0; i < count; i++)
        {
            float angle = phase + i * Mathf.PI * 2f / count + Mathf.Sin(i * 2.71f) * .12f;
            float length = target.RootRadius * (.88f + .12f * Mathf.Sin(i * 4.1f + .7f));
            float height = target.RootHeight * (.88f + .12f * Mathf.Cos(i * 3.2f));
            float width = target.RootWidth * (.90f + .10f * Mathf.Sin(i * 1.9f));
            Vector3 radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            Vector3 side = new Vector3(-radial.z, 0f, radial.x);

            // Three triangular cross-sections form a low, widening buttress that merges into the trunk.
            float[] distances = { .10f, length * .48f, length };
            float[] topY = { height, height * .48f, .035f };
            float[] halfWidths = { width * .45f, width, width * .56f };
            float[] bottomY = { .075f, .025f, .002f };
            int first = vertices.Count;

            for (int s = 0; s < 3; s++)
            {
                Vector3 center = radial * distances[s];
                vertices.Add(center + Vector3.up * topY[s]);
                vertices.Add(center - side * halfWidths[s] + Vector3.up * bottomY[s]);
                vertices.Add(center + side * halfWidths[s] + Vector3.up * bottomY[s]);

                Color c = s == 0 ? Hex("#8A5A3B") : (s == 1 ? Hex("#6E4730") : Hex("#4D3222"));
                colors.Add(c);
                colors.Add(Color.Lerp(c, Hex("#4D3222"), .18f));
                colors.Add(Color.Lerp(c, Hex("#4D3222"), .10f));
            }

            for (int s = 0; s < 2; s++)
            {
                int a = first + s * 3;
                int b = a + 3;
                AddQuad(triangles, a, b, a + 1, b + 1);
                AddQuad(triangles, a, a + 2, b, b + 2);
                AddQuad(triangles, a + 1, b + 1, a + 2, b + 2);
            }
            // Close the buried outer tip and the inner join.
            triangles.Add(first + 6); triangles.Add(first + 7); triangles.Add(first + 8);
            triangles.Add(first + 1); triangles.Add(first + 2); triangles.Add(first);
        }

        Mesh mesh = new Mesh();
        mesh.name = target.Name + "_Roots_Palette";
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.SetColors(colors);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void AddQuad(List<int> triangles, int a, int b, int c, int d)
    {
        triangles.Add(a); triangles.Add(b); triangles.Add(c);
        triangles.Add(c); triangles.Add(b); triangles.Add(d);
    }

    private static Material CreateOrUpdateMaterial(string name, Shader shader, Color tint, float metallic, float smoothness, float rim)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        material.shader = shader;
        material.name = name;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", tint);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        if (material.HasProperty("_WarmRimStrength")) material.SetFloat("_WarmRimStrength", rim);
        if (material.HasProperty("_AmbientLift")) material.SetFloat("_AmbientLift", .32f);
        if (material.HasProperty("_WarmRimColor")) material.SetColor("_WarmRimColor", Hex("#F4C78A"));
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Transform FindChild(Transform root, string childName)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            if (child.name == childName) return child;
        return null;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
        string folder = System.IO.Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, folder);
    }

    private static Color Hex(string hex)
    {
        Color color;
        ColorUtility.TryParseHtmlString(hex, out color);
        return color;
    }
}
