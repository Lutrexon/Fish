using System.Collections.Generic;
using UnityEngine;

public class GPUGrasses : MonoBehaviour
{
    [Header("Меш + Материал")]
    public Mesh grassMesh;
    public Material grassMaterial;

    [Header("Количество травы")]
    public int instanceCount = 200000;
    public float radius = 50f;

    [Header("Scale")]
    public float minScale = 0.8f;
    public float maxScale = 1.4f;

    ComputeBuffer argsBuffer;
    ComputeBuffer matrixBuffer;

    uint[] args = new uint[5];

    void Start()
    {
        InitIndirect();
    }

    void InitIndirect()
    {
        // ---------- ARGS BUFFER ----------
        args[0] = (uint)grassMesh.GetIndexCount(0); // index count
        args[1] = (uint)instanceCount;              // instance count
        args[2] = (uint)grassMesh.GetIndexStart(0); // start index
        args[3] = (uint)grassMesh.GetBaseVertex(0); // base vertex
        args[4] = 0;

        argsBuffer = new ComputeBuffer(1, args.Length * sizeof(uint), ComputeBufferType.IndirectArguments);
        argsBuffer.SetData(args);

        // ---------- MATRIX BUFFER ----------
        matrixBuffer = new ComputeBuffer(instanceCount, sizeof(float) * 16);

        Matrix4x4[] matrices = new Matrix4x4[instanceCount];

        for (int i = 0; i < instanceCount; i++)
        {
            Vector2 rnd = Random.insideUnitCircle * radius;
            Vector3 pos = new Vector3(rnd.x, 0, rnd.y) + transform.position;

            float scale = Random.Range(minScale, maxScale);
            Quaternion rot = Quaternion.Euler(0, Random.Range(0, 360), 0);

            matrices[i] = Matrix4x4.TRS(pos, rot, Vector3.one * scale);
        }

        matrixBuffer.SetData(matrices);

        // передаём буфер в материал
        grassMaterial.SetBuffer("_Matrices", matrixBuffer);
    }

    void Update()
    {
        Graphics.DrawMeshInstancedIndirect(grassMesh, 0, grassMaterial,
            new Bounds(transform.position, new Vector3(radius * 2, 50, radius * 2)),
            argsBuffer
        );
    }

    void OnDestroy()
    {
        if (argsBuffer != null) argsBuffer.Release();
        if (matrixBuffer != null) matrixBuffer.Release();
    }
}