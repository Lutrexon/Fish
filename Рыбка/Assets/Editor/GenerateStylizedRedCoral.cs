using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class GenerateStylizedRedCoral
{
    private const string Root = "Assets/Models/Corals";
    private static readonly string[] MaterialNames = { "Coral_Red_Deep", "Coral_Red_Main", "Coral_Red_Light", "Coral_Red_Tips", "Coral_Red_Base" };
    private static readonly Color[] Colors =
    {
        new Color(0.42f, 0.035f, 0.055f),
        new Color(0.78f, 0.075f, 0.105f),
        new Color(0.94f, 0.20f, 0.22f),
        new Color(1.0f, 0.34f, 0.32f),
        new Color(0.34f, 0.055f, 0.065f)
    };

    private sealed class MeshData
    {
        public readonly List<Vector3> Vertices = new List<Vector3>();
        public readonly List<int>[] Triangles = { new List<int>(), new List<int>(), new List<int>(), new List<int>(), new List<int>() };

        public void AddTriangle(int a, int b, int c, int material)
        {
            Triangles[material].Add(a);
            Triangles[material].Add(b);
            Triangles[material].Add(c);
        }
    }

    [MenuItem("Tools/Environment/Create Stylized Red Coral")]
    public static void Create()
    {
        EnsureFolder("Assets/Models");
        EnsureFolder(Root);

        Material[] materials = new Material[MaterialNames.Length];
        for (int i = 0; i < materials.Length; i++)
        {
            string path = Root + "/" + MaterialNames[i] + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Colors[i]);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Colors[i]);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            materials[i] = mat;
        }

        MeshData data = new MeshData();
        // Central trunk and a fan of gently curved branches.
        AddTube(data, new[] { V(0,0,.08f), V(.02f,0,.38f), V(0,.02f,.72f), V(-.04f,.03f,1.02f) }, new[] { .19f,.16f,.12f,.085f }, 0, 8);
        AddTube(data, new[] { V(-.02f,.02f,.67f), V(-.23f,.01f,.86f), V(-.42f,.02f,1.10f), V(-.50f,.02f,1.40f) }, new[] { .12f,.095f,.065f,.035f }, 1, 7);
        AddTube(data, new[] { V(-.31f,.02f,.98f), V(-.57f,.04f,1.08f), V(-.72f,.05f,1.30f) }, new[] { .075f,.052f,.028f }, 1, 7);
        AddTube(data, new[] { V(-.44f,.02f,1.16f), V(-.30f,-.02f,1.34f), V(-.28f,-.03f,1.55f) }, new[] { .06f,.04f,.025f }, 2, 7);
        AddTube(data, new[] { V(0,.02f,.78f), V(.23f,.01f,.96f), V(.42f,.03f,1.19f), V(.48f,.03f,1.48f) }, new[] { .12f,.09f,.06f,.032f }, 1, 7);
        AddTube(data, new[] { V(.30f,.02f,1.03f), V(.57f,.04f,1.13f), V(.70f,.05f,1.35f) }, new[] { .07f,.05f,.027f }, 1, 7);
        AddTube(data, new[] { V(.41f,.03f,1.16f), V(.30f,-.03f,1.37f), V(.32f,-.04f,1.58f) }, new[] { .06f,.04f,.024f }, 2, 7);
        AddTube(data, new[] { V(0,.02f,.91f), V(.02f,0,1.18f), V(.02f,0,1.43f), V(0,0,1.72f) }, new[] { .105f,.075f,.05f,.025f }, 2, 7);
        AddTube(data, new[] { V(-.02f,.01f,.48f), V(-.23f,-.16f,.65f), V(-.36f,-.18f,.86f) }, new[] { .09f,.06f,.028f }, 1, 7);
        AddTube(data, new[] { V(.02f,.02f,.53f), V(.22f,-.16f,.72f), V(.35f,-.18f,.92f) }, new[] { .085f,.055f,.026f }, 1, 7);

        AddTip(data, V(-.50f,.02f,1.42f)); AddTip(data, V(-.72f,.05f,1.31f));
        AddTip(data, V(-.28f,-.03f,1.56f)); AddTip(data, V(.48f,.03f,1.50f));
        AddTip(data, V(.70f,.05f,1.36f)); AddTip(data, V(.32f,-.04f,1.59f));
        AddTip(data, V(0,0,1.74f)); AddTip(data, V(-.36f,-.18f,.87f)); AddTip(data, V(.35f,-.18f,.93f));
        AddBlob(data, V(0,0,.10f), new Vector3(.24f,.20f,.13f), 4);

        Mesh mesh = new Mesh { name = "Coral_Red_Mesh", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(data.Vertices);
        mesh.subMeshCount = materials.Length;
        for (int i = 0; i < materials.Length; i++) mesh.SetTriangles(data.Triangles[i], i);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        AssetDatabase.DeleteAsset(Root + "/Coral_Red_Mesh.asset");
        AssetDatabase.CreateAsset(mesh, Root + "/Coral_Red_Mesh.asset");

        GameObject coral = new GameObject("Coral_Red");
        coral.AddComponent<MeshFilter>().sharedMesh = mesh;
        coral.AddComponent<MeshRenderer>().sharedMaterials = materials;
        PrefabUtility.SaveAsPrefabAsset(coral, Root + "/Coral_Red.prefab");
        Object.DestroyImmediate(coral);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Coral_Red.prefab");
        EditorGUIUtility.PingObject(Selection.activeObject);
        Debug.Log("Stylized red coral created at " + Root + "/Coral_Red.prefab");
    }

    private static Vector3 V(float x, float y, float z) { return new Vector3(x,y,z); }

    private static void AddTube(MeshData d, Vector3[] points, float[] radii, int material, int sides)
    {
        int[][] rings = new int[points.Length][];
        for (int i = 0; i < points.Length; i++)
        {
            Vector3 tangent = points[Mathf.Min(i+1, points.Length-1)] - points[Mathf.Max(i-1, 0)];
            tangent.Normalize();
            Vector3 reference = Mathf.Abs(tangent.z) < .88f ? Vector3.forward : Vector3.up;
            Vector3 u = Vector3.Cross(tangent, reference).normalized;
            Vector3 v = Vector3.Cross(tangent, u).normalized;
            rings[i] = new int[sides];
            for (int j = 0; j < sides; j++)
            {
                float a = 2f * Mathf.PI * j / sides;
                Vector3 p = points[i] + radii[i] * (Mathf.Cos(a)*u + Mathf.Sin(a)*v);
                rings[i][j] = d.Vertices.Count;
                d.Vertices.Add(p);
            }
        }
        for (int i = 0; i < rings.Length-1; i++)
            for (int j = 0; j < sides; j++)
            {
                int a = rings[i][j], b = rings[i][(j+1)%sides];
                int c = rings[i+1][(j+1)%sides], e = rings[i+1][j];
                d.AddTriangle(a,b,c,material); d.AddTriangle(a,c,e,material);
            }
        for (int j = 1; j < sides-1; j++)
        {
            d.AddTriangle(rings[0][0], rings[0][j+1], rings[0][j], material);
            int last = rings.Length-1;
            d.AddTriangle(rings[last][0], rings[last][j], rings[last][j+1], material);
        }
    }

    private static void AddTip(MeshData d, Vector3 center)
    {
        AddBlob(d, center, new Vector3(.06f,.06f,.07f), 3);
    }

    // Subdivided octahedron: deliberately faceted, not a smooth realistic sphere.
    private static void AddBlob(MeshData d, Vector3 center, Vector3 scale, int material)
    {
        Vector3[] v = {
            Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back
        };
        int[,] faces = {
            {0,4,3},{0,2,4},{0,5,2},{0,3,5},
            {1,3,4},{1,4,2},{1,2,5},{1,5,3}
        };
        Dictionary<long,int> midpoint = new Dictionary<long,int>();
        List<Vector3> points = new List<Vector3>(v);
        List<int> tris = new List<int>();
        for (int f=0; f<8; f++)
        {
            int a=faces[f,0], b=faces[f,1], c=faces[f,2];
            int ab=Mid(a,b,points,midpoint), bc=Mid(b,c,points,midpoint), ca=Mid(c,a,points,midpoint);
            tris.AddRange(new[] { a,ab,ca, ab,b,bc, ca,bc,c, ab,bc,ca });
        }
        int start = d.Vertices.Count;
        foreach (Vector3 p in points) d.Vertices.Add(center + Vector3.Scale(p.normalized, scale));
        for (int i=0;i<tris.Count;i+=3) d.AddTriangle(start+tris[i],start+tris[i+1],start+tris[i+2],material);
    }

    private static int Mid(int a, int b, List<Vector3> points, Dictionary<long,int> cache)
    {
        int lo=Mathf.Min(a,b), hi=Mathf.Max(a,b);
        long key=((long)lo<<32)|(uint)hi;
        if (cache.TryGetValue(key,out int index)) return index;
        index=points.Count; points.Add((points[a]+points[b]).normalized); cache[key]=index; return index;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace("\\","/");
        string name = System.IO.Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }
}