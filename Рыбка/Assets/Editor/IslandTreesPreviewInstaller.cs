using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class IslandTreesPreviewInstaller
{
    private const string Root = "Assets/Модели/НовыеДеревья";
    private const string MeshDir = Root + "/Меши";
    private const string MatDir = Root + "/Материалы";
    private const string BroadPrefab = Root + "/Префабы/Дерево_Островное.prefab";
    private const string PinePrefab = Root + "/Префабы/Ель_Островная.prefab";
    private const string FoliageShaderName = "IslandTrees/VertexColorLit";

    [MenuItem("Инструменты/Остров/Обновить только две модели деревьев")]
    public static void RebuildTwoPrefabs()
    {
        EnsureFolder("Assets/Модели");
        EnsureFolder(Root);
        EnsureFolder(MeshDir);
        EnsureFolder(MatDir);
        EnsureFolder(Root + "/Префабы");

        Shader shader = Shader.Find(FoliageShaderName);
        if (shader == null)
        {
            EditorUtility.DisplayDialog("Не найден шейдер",
                "Сначала добавьте IslandTreesVertexColorLit.shader в Assets/Shaders/IslandTrees и дождитесь компиляции.", "OK");
            return;
        }

        Material bark = GetOrCreateMaterial("M_IslandTree_Bark", shader, Color.white);
        Material leaves = GetOrCreateMaterial("M_IslandTree_Foliage", shader, Color.white);

        Mesh broadTrunk = BuildBroadleafTrunk();
        Mesh broadCrown = BuildBroadleafCrown();
        Mesh pineTrunk = BuildPineTrunk();
        Mesh pineCrown = BuildPineCrown();

        SaveMeshInPlace(MeshDir + "/Дерево_Островное_Trunk.asset", broadTrunk);
        SaveMeshInPlace(MeshDir + "/Дерево_Островное_Crown.asset", broadCrown);
        SaveMeshInPlace(MeshDir + "/Ель_Островная_Trunk.asset", pineTrunk);
        SaveMeshInPlace(MeshDir + "/Ель_Островная_Crown.asset", pineCrown);

        UpdateExistingPrefab(BroadPrefab, broadTrunk, broadCrown, bark, leaves, 5.2f, 0.32f);
        UpdateExistingPrefab(PinePrefab, pineTrunk, pineCrown, bark, leaves, 8.5f, 0.27f);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[IslandTrees] Обновлены только меши и материалы двух существующих префабов. Сцена, Terrain, Lighting и массив префабов не изменялись.");
        EditorUtility.DisplayDialog("Готово",
            "Обновлены Дерево_Островное и Ель_Островная.\nСуществующие префабы сохранены; сцена и освещение не менялись.", "OK");
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
        string name = System.IO.Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }

    private static Material GetOrCreateMaterial(string name, Shader shader, Color tint)
    {
        string path = MatDir + "/" + name + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = shader;
        mat.name = name;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void SaveMeshInPlace(string path, Mesh generated)
    {
        Mesh old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (old == null) AssetDatabase.CreateAsset(generated, path);
        else
        {
            generated.name = old.name;
            EditorUtility.CopySerialized(generated, old);
            EditorUtility.SetDirty(old);
            Object.DestroyImmediate(generated);
        }
    }

    private static void UpdateExistingPrefab(string path, Mesh trunk, Mesh crown, Material bark, Material leaves, float height, float radius)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) throw new System.Exception("Не найден существующий префаб: " + path);

        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            Transform trunkPart = FindChild(root.transform, "Ствол и ветви");
            Transform crownPart = FindChild(root.transform, "Крона");
            if (trunkPart == null || crownPart == null)
                throw new System.Exception("В префабе " + root.name + " не найдены дочерние объекты 'Ствол и ветви' и 'Крона'. Префаб не сохранён.");

            trunkPart.localPosition = Vector3.zero;
            crownPart.localPosition = Vector3.zero;
            AssignMeshAndMaterial(trunkPart.gameObject, trunk, bark);
            AssignMeshAndMaterial(crownPart.gameObject, crown, leaves);

            CapsuleCollider capsule = root.GetComponent<CapsuleCollider>();
            if (capsule != null)
            {
                capsule.direction = 1;
                capsule.center = new Vector3(0f, height * 0.48f, 0f);
                capsule.height = height * 0.96f;
                capsule.radius = radius;
            }

            // Root Transform deliberately remains untouched: existing terrain instances keep their pivot and scale.
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    private static Transform FindChild(Transform root, string childName)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            if (child.name == childName) return child;
        return null;
    }

    private static void AssignMeshAndMaterial(GameObject go, Mesh mesh, Material material)
    {
        MeshFilter filter = go.GetComponent<MeshFilter>();
        if (filter == null) filter = go.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;
        MeshRenderer renderer = go.GetComponent<MeshRenderer>();
        if (renderer == null) renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        renderer.receiveShadows = true;
    }

    private static Mesh BuildBroadleafTrunk()
    {
        var b = new Builder();
        b.Cylinder(new Vector3(0, .08f, 0), new Vector3(.10f, 4.35f, .02f), .37f, .13f, 7,
            new Color(0.58f, .34f, .19f), new Color(.78f, .51f, .29f));
        b.Cylinder(new Vector3(-.03f, 2.45f, 0), new Vector3(-1.10f, 4.15f, .10f), .16f, .045f, 6,
            new Color(.55f, .31f, .18f), new Color(.76f, .47f, .25f));
        b.Cylinder(new Vector3(.02f, 2.65f, .02f), new Vector3(1.05f, 4.35f, -.15f), .15f, .045f, 6,
            new Color(.55f, .31f, .18f), new Color(.76f, .47f, .25f));
        b.Cylinder(new Vector3(.02f, 2.8f, 0), new Vector3(.05f, 4.55f, 1.0f), .13f, .04f, 6,
            new Color(.55f, .31f, .18f), new Color(.76f, .47f, .25f));
        b.Cylinder(new Vector3(.02f, 2.75f, 0), new Vector3(-.12f, 4.45f, -1.0f), .13f, .04f, 6,
            new Color(.55f, .31f, .18f), new Color(.76f, .47f, .25f));
        for (int i = 0; i < 5; i++)
        {
            float a = i * Mathf.PI * 2f / 5f + .2f;
            Vector3 end = new Vector3(Mathf.Cos(a) * .85f, .10f, Mathf.Sin(a) * .85f);
            b.Cylinder(new Vector3(0, .28f, 0), end, .22f, .035f, 5,
                new Color(.53f, .31f, .18f), new Color(.72f, .45f, .26f));
        }
        return b.Build("Дерево_Островное_Trunk");
    }

    private static Mesh BuildBroadleafCrown()
    {
        var b = new Builder();
        Color sun = new Color(.72f, .85f, .29f);
        Color mid = new Color(.49f, .72f, .27f);
        Color shade = new Color(.27f, .55f, .43f);
        b.Blob(new Vector3(0, 4.85f, 0), new Vector3(1.55f, 1.05f, 1.38f), 8, 5, sun, mid, shade);
        b.Blob(new Vector3(-1.02f, 4.55f, .05f), new Vector3(.94f, .83f, .96f), 8, 5, sun, mid, shade);
        b.Blob(new Vector3(1.02f, 4.70f, -.12f), new Vector3(.98f, .88f, .92f), 8, 5, sun, mid, shade);
        b.Blob(new Vector3(.08f, 4.75f, 1.00f), new Vector3(.94f, .80f, .84f), 8, 5, sun, mid, shade);
        b.Blob(new Vector3(-.12f, 5.45f, -.82f), new Vector3(.91f, .88f, .91f), 8, 5, sun, mid, shade);
        b.Blob(new Vector3(.08f, 5.65f, .02f), new Vector3(.75f, .72f, .76f), 8, 5, sun, mid, shade);
        return b.Build("Дерево_Островное_Crown");
    }

    private static Mesh BuildPineTrunk()
    {
        var b = new Builder();
        b.Cylinder(Vector3.zero, new Vector3(.02f, 8.15f, 0), .28f, .035f, 7,
            new Color(.43f, .27f, .16f), new Color(.67f, .42f, .23f));
        return b.Build("Ель_Островная_Trunk");
    }

    private static Mesh BuildPineCrown()
    {
        var b = new Builder();
        Color sun = new Color(.68f, .77f, .34f);
        Color mid = new Color(.34f, .57f, .40f);
        Color shade = new Color(.19f, .42f, .39f);
        float[] y = { 1.10f, 2.25f, 3.40f, 4.55f, 5.70f, 6.80f };
        float[] r = { 2.05f, 1.83f, 1.58f, 1.32f, 1.03f, .70f };
        for (int tier = 0; tier < y.Length; tier++)
        {
            int count = 7;
            for (int i = 0; i < count; i++)
            {
                float a = (i * Mathf.PI * 2f / count) + tier * .29f;
                float variation = .88f + .12f * Mathf.Sin(i * 5.7f + tier * 2.3f);
                Vector3 start = new Vector3(Mathf.Cos(a) * .10f, y[tier], Mathf.Sin(a) * .10f);
                Vector3 end = new Vector3(Mathf.Cos(a) * r[tier] * variation, y[tier] - .28f, Mathf.Sin(a) * r[tier] * variation);
                b.ConeBranch(start, end, .22f - tier * .018f, sun, mid, shade);
            }
            // Short overlapping skirt ring hides the central trunk between branch tiers.
            b.Blob(new Vector3(0, y[tier] - .04f, 0),
                new Vector3(r[tier] * .53f, .36f, r[tier] * .53f), 7, 3, sun, mid, shade);
        }
        b.Blob(new Vector3(.01f, 7.55f, 0), new Vector3(.34f, .82f, .34f), 7, 4, sun, mid, shade);
        return b.Build("Ель_Островная_Crown");
    }

    private sealed class Builder
    {
        private readonly List<Vector3> v = new List<Vector3>();
        private readonly List<int> t = new List<int>();
        private readonly List<Color> c = new List<Color>();

        public void Cylinder(Vector3 a, Vector3 z, float ra, float rz, int sides, Color lower, Color upper)
        {
            Vector3 axis = (z - a).normalized;
            Vector3 tangent = Vector3.Cross(axis, Vector3.forward);
            if (tangent.sqrMagnitude < .001f) tangent = Vector3.Cross(axis, Vector3.right);
            tangent.Normalize();
            Vector3 bitangent = Vector3.Cross(axis, tangent).normalized;
            int first = v.Count;
            for (int ring = 0; ring < 2; ring++)
            {
                Vector3 center = ring == 0 ? a : z;
                float radius = ring == 0 ? ra : rz;
                Color baseColor = ring == 0 ? lower : upper;
                for (int i = 0; i < sides; i++)
                {
                    float ang = i * Mathf.PI * 2f / sides;
                    float facet = .92f + .08f * Mathf.Sin(i * 4.13f + ring);
                    v.Add(center + (tangent * Mathf.Cos(ang) + bitangent * Mathf.Sin(ang)) * radius * facet);
                    c.Add(baseColor * (i % 3 == 0 ? 1.06f : (i % 3 == 1 ? .96f : 1f)));
                }
            }
            for (int i = 0; i < sides; i++)
            {
                int n = (i + 1) % sides;
                int a0 = first + i, a1 = first + n, b0 = first + sides + i, b1 = first + sides + n;
                t.Add(a0); t.Add(a1); t.Add(b0); t.Add(a1); t.Add(b1); t.Add(b0);
            }
        }

        public void ConeBranch(Vector3 start, Vector3 end, float radius, Color sun, Color mid, Color shade)
        {
            Vector3 axis = (end - start).normalized;
            Vector3 side = Vector3.Cross(axis, Vector3.up).normalized;
            if (side.sqrMagnitude < .01f) side = Vector3.right;
            Vector3 up = Vector3.Cross(side, axis).normalized;
            int first = v.Count;
            const int sides = 5;
            for (int ring = 0; ring < 2; ring++)
            {
                Vector3 center = ring == 0 ? start : end;
                float rr = ring == 0 ? radius : .012f;
                for (int i = 0; i < sides; i++)
                {
                    float a = i * Mathf.PI * 2f / sides;
                    v.Add(center + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * rr);
                    c.Add(i % 3 == 0 ? sun : (i % 3 == 1 ? mid : shade));
                }
            }
            for (int i = 0; i < sides; i++)
            {
                int n = (i + 1) % sides;
                t.Add(first + i); t.Add(first + n); t.Add(first + sides + i);
                t.Add(first + n); t.Add(first + sides + n); t.Add(first + sides + i);
            }
        }

        public void Blob(Vector3 center, Vector3 scale, int segments, int rings, Color sun, Color mid, Color shade)
        {
            int first = v.Count;
            for (int y = 0; y <= rings; y++)
            {
                float phi = Mathf.PI * y / rings;
                for (int x = 0; x <= segments; x++)
                {
                    float theta = Mathf.PI * 2f * x / segments;
                    float noise = 1f + Mathf.Sin(theta * 3f + phi * 4f) * .075f + Mathf.Cos(theta * 5f - phi * 2f) * .035f;
                    Vector3 p = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta) * scale.x,
                        Mathf.Cos(phi) * scale.y, Mathf.Sin(phi) * Mathf.Sin(theta) * scale.z) * noise;
                    v.Add(center + p);
                    float vertical = p.y / Mathf.Max(.001f, scale.y);
                    c.Add(vertical > .25f ? sun : (vertical > -.35f ? mid : shade));
                }
            }
            int stride = segments + 1;
            for (int y = 0; y < rings; y++)
                for (int x = 0; x < segments; x++)
                {
                    int a = first + y * stride + x;
                    int d = a + stride;
                    t.Add(a); t.Add(d); t.Add(a + 1);
                    t.Add(a + 1); t.Add(d); t.Add(d + 1);
                }
        }

        public Mesh Build(string name)
        {
            Mesh mesh = new Mesh();
            mesh.name = name;
            mesh.SetVertices(v);
            mesh.SetTriangles(t, 0);
            mesh.SetColors(c);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}