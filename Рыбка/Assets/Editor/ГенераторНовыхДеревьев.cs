using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Создаёт две новые low-poly модели для острова: лиственное дерево и ель.
/// Запуск: Инструменты -> Остров -> Создать новые деревья.
/// </summary>
public static class ГенераторНовыхДеревьев
{
    private const string Корень = "Assets/Модели/НовыеДеревья";
    private const string Префабы = Корень + "/Префабы";
    private const string Меши = Корень + "/Меши";
    private const string Материалы = Корень + "/Материалы";

    [MenuItem("Инструменты/Остров/АРХИВ — Полностью пересоздать деревья (заменяет меши)")]
    public static void Создать()
    {
        if (!EditorUtility.DisplayDialog(
            "Полная пересборка деревьев",
            "Эта архивная команда заново создаёт стволы и кроны и заменяет существующие префабы. Для точечного добавления корней и исправления палитры используйте команду «Добавить корни и исправить палитру деревьев». Продолжить полную пересборку?",
            "Да, пересоздать", "Отмена"))
            return;

        СоздатьПапку("Assets/Модели");
        СоздатьПапку(Корень);
        СоздатьПапку(Префабы);
        СоздатьПапку(Меши);
        СоздатьПапку(Материалы);

        СоздатьЛиственное();
        СоздатьЕль();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Новые деревья созданы: " + Префабы);
    }

    private static void СоздатьПапку(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
        string name = System.IO.Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent)) СоздатьПапку(parent);
        AssetDatabase.CreateFolder(parent, name);
    }

    private static Material Материал(string имя, Color цвет)
    {
        string path = Материалы + "/" + имя + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.name = имя;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", цвет);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", цвет);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.08f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void СохранитьМодель(string имя, Mesh ствол, Mesh крона, Material кора, Material листва, float высота)
    {
        string trunkPath = Меши + "/" + имя + "_Trunk.asset";
        string crownPath = Меши + "/" + имя + "_Crown.asset";
        AssetDatabase.CreateAsset(ствол, trunkPath);
        AssetDatabase.CreateAsset(крона, crownPath);

        var root = new GameObject(имя);
        root.transform.position = Vector3.zero;

        СоздатьЧасть(root.transform, "Ствол и ветви", ствол, кора);
        СоздатьЧасть(root.transform, "Крона", крона, листва);

        var collider = root.AddComponent<CapsuleCollider>();
        collider.center = new Vector3(0f, высота * 0.38f, 0f);
        collider.height = высота * 0.76f;
        collider.radius = 0.28f;

        PrefabUtility.SaveAsPrefabAsset(root, Префабы + "/" + имя + ".prefab");
        Object.DestroyImmediate(root);
    }

    private static void СоздатьЧасть(Transform parent, string имя, Mesh mesh, Material material)
    {
        var go = new GameObject(имя);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        renderer.receiveShadows = true;
    }

    private static void СоздатьЛиственное()
    {
        var trunk = new MeshBuilder();
        var crown = new MeshBuilder();

        trunk.Cylinder(new Vector3(0, 0, 0), new Vector3(0.02f, 4.35f, 0), 0.34f, 0.13f, 8);
        trunk.Cylinder(new Vector3(0, 1.9f, 0), new Vector3(-1.25f, 4.25f, 0.2f), 0.17f, 0.055f, 6);
        trunk.Cylinder(new Vector3(0, 2.45f, 0), new Vector3(1.15f, 4.55f, -0.25f), 0.15f, 0.05f, 6);
        trunk.Cylinder(new Vector3(0, 2.8f, 0), new Vector3(0.1f, 4.9f, 1.15f), 0.13f, 0.045f, 6);
        trunk.Cylinder(new Vector3(0, 3.0f, 0), new Vector3(-0.15f, 4.75f, -1.05f), 0.12f, 0.04f, 6);

        crown.Blob(new Vector3(0, 5.2f, 0), new Vector3(1.75f, 1.45f, 1.55f), 8, 5, 0.13f);
        crown.Blob(new Vector3(-1.05f, 4.8f, 0.1f), new Vector3(1.1f, 1.15f, 1.15f), 7, 5, 0.16f);
        crown.Blob(new Vector3(1.0f, 5.05f, -0.18f), new Vector3(1.15f, 1.2f, 1.05f), 7, 5, 0.14f);
        crown.Blob(new Vector3(0.1f, 5.15f, 1.0f), new Vector3(1.15f, 1.1f, 0.95f), 7, 5, 0.12f);
        crown.Blob(new Vector3(-0.15f, 5.65f, -0.9f), new Vector3(1.05f, 1.05f, 1.0f), 7, 5, 0.15f);
        crown.Blob(new Vector3(0.1f, 6.15f, 0.0f), new Vector3(0.95f, 0.95f, 0.9f), 7, 5, 0.12f);

        СохранитьМодель("Дерево_Островное", trunk.Build("Дерево_Островное_Ствол"),
            crown.Build("Дерево_Островное_Крона"),
            Материал("Кора_Тёплая_Тёмная", new Color(0.29f, 0.205f, 0.145f)),
            Материал("Листва_Оливковая", new Color(0.245f, 0.355f, 0.19f)), 7.2f);
    }

    private static void СоздатьЕль()
    {
        var trunk = new MeshBuilder();
        var crown = new MeshBuilder();
        trunk.Cylinder(Vector3.zero, new Vector3(0.04f, 8.1f, 0), 0.28f, 0.035f, 8);

        // Неровные ярусы ветвей с разной длиной: силуэт не выглядит ровным конусом.
        float[] levels = { 1.35f, 2.25f, 3.2f, 4.15f, 5.1f, 6.0f, 6.85f };
        float[] lengths = { 2.15f, 2.0f, 1.8f, 1.55f, 1.3f, 1.0f, 0.72f };
        for (int tier = 0; tier < levels.Length; tier++)
        {
            int count = tier < 2 ? 7 : 6;
            for (int i = 0; i < count; i++)
            {
                float angle = (i * 360f / count) + tier * 23f;
                float rad = angle * Mathf.Deg2Rad;
                float variation = 0.82f + Mathf.Abs(Mathf.Sin(i * 17.3f + tier * 4.1f)) * 0.28f;
                float len = lengths[tier] * variation;
                Vector3 start = new Vector3(Mathf.Cos(rad) * 0.08f, levels[tier], Mathf.Sin(rad) * 0.08f);
                Vector3 end = new Vector3(Mathf.Cos(rad) * len, levels[tier] - 0.24f, Mathf.Sin(rad) * len);
                trunk.Cylinder(start, end, 0.105f - tier * 0.009f, 0.025f, 5);
                Vector3 mid = Vector3.Lerp(start, end, 0.58f);
                crown.Blob(mid + Vector3.down * 0.12f,
                    new Vector3(len * 0.48f, 0.34f, len * 0.43f), 7, 4, 0.19f);
                crown.Blob(end + Vector3.down * 0.12f,
                    new Vector3(0.48f, 0.32f, 0.46f), 7, 4, 0.17f);
            }
            crown.Blob(new Vector3(0, levels[tier] + 0.05f, 0),
                new Vector3(lengths[tier] * 0.48f, 0.36f, lengths[tier] * 0.48f), 7, 4, 0.16f);
        }
        crown.Blob(new Vector3(0.02f, 7.45f, 0), new Vector3(0.34f, 0.85f, 0.34f), 7, 5, 0.08f);

        СохранитьМодель("Ель_Островная", trunk.Build("Ель_Островная_Ствол"),
            crown.Build("Ель_Островная_Крона"),
            Материал("Кора_Ели", new Color(0.255f, 0.19f, 0.135f)),
            Материал("Хвоя_Тёмная_Хвойная", new Color(0.145f, 0.285f, 0.235f)), 8.3f);
    }

    private sealed class MeshBuilder
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<int> triangles = new List<int>();

        public void Cylinder(Vector3 a, Vector3 b, float radiusA, float radiusB, int sides)
        {
            Vector3 axis = (b - a).normalized;
            Vector3 tangent = Vector3.Cross(axis, Vector3.forward);
            if (tangent.sqrMagnitude < 0.001f) tangent = Vector3.Cross(axis, Vector3.right);
            tangent.Normalize();
            Vector3 bitangent = Vector3.Cross(axis, tangent).normalized;
            int start = vertices.Count;
            for (int ring = 0; ring < 2; ring++)
            {
                Vector3 center = ring == 0 ? a : b;
                float radius = ring == 0 ? radiusA : radiusB;
                for (int i = 0; i < sides; i++)
                {
                    float angle = (i / (float)sides) * Mathf.PI * 2f;
                    float wobble = 1f + Mathf.Sin(i * 12.31f + ring * 2.7f) * 0.055f;
                    vertices.Add(center + (tangent * Mathf.Cos(angle) + bitangent * Mathf.Sin(angle)) * radius * wobble);
                }
            }
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                int a0 = start + i, a1 = start + next;
                int b0 = start + sides + i, b1 = start + sides + next;
                triangles.Add(a0); triangles.Add(b0); triangles.Add(a1);
                triangles.Add(a1); triangles.Add(b0); triangles.Add(b1);
            }
        }

        public void Blob(Vector3 center, Vector3 scale, int segments, int rings, float irregularity)
        {
            int start = vertices.Count;
            for (int y = 0; y <= rings; y++)
            {
                float v = y / (float)rings;
                float phi = Mathf.PI * v;
                for (int x = 0; x <= segments; x++)
                {
                    float u = x / (float)segments;
                    float theta = u * Mathf.PI * 2f;
                    float noise = 1f + Mathf.Sin(theta * 3f + phi * 4f) * irregularity
                        + Mathf.Cos(theta * 5f - phi * 2f) * irregularity * 0.45f;
                    Vector3 p = new Vector3(
                        Mathf.Sin(phi) * Mathf.Cos(theta) * scale.x,
                        Mathf.Cos(phi) * scale.y,
                        Mathf.Sin(phi) * Mathf.Sin(theta) * scale.z) * noise;
                    vertices.Add(center + p);
                }
            }
            int stride = segments + 1;
            for (int y = 0; y < rings; y++)
            for (int x = 0; x < segments; x++)
            {
                int a = start + y * stride + x;
                int b = a + stride;
                triangles.Add(a); triangles.Add(b); triangles.Add(a + 1);
                triangles.Add(a + 1); triangles.Add(b); triangles.Add(b + 1);
            }
        }

        public Mesh Build(string meshName)
        {
            var mesh = new Mesh();
            mesh.name = meshName;
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
