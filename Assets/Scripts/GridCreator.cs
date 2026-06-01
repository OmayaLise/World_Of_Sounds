using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

public struct MeshData
{
    public MeshData(List<Vector3> vertices, List<int> triangles, List<Color> colors)
    {
        Vertices = vertices;
        Triangles = triangles;
        Colors = colors;
    }
    public List<Vector3> Vertices;
    public List<int> Triangles;
    public List<Color> Colors;
}

enum FunctionType
{
    Sphere,
    Random,
    Terrain,
}

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
public class GridCreator : MonoBehaviour
{
    MeshFilter meshFilter;
    MeshCollider meshCollider;

    float lastThreshold;
    [SerializeField, Range(0.05f, 0.95f)] float threshold = 0.25f;
    Vector3Int lastGridDimensions;
    [SerializeField] Vector3Int gridDimensions = Vector3Int.one * 10;

    FunctionType lastFunctionType;
    [SerializeField] FunctionType functionType = FunctionType.Terrain;

    float[] voxels;

    // Stats
    Stopwatch stopwatch;
    double generationTotalTime = 0d;
    int generationAmount = 0;

    public WorldGen worldGen;
    float[,] heightMap;
    [SerializeField] Color lowColor;
    [SerializeField] Color middleColor;
    [SerializeField] Color highColor;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        stopwatch = new Stopwatch();
        InitMeshFilter();
        RecomputeMeshData();
        lastThreshold = threshold;
        lastGridDimensions = gridDimensions;
        lastFunctionType = functionType;
    }

    void Update()
    {
        if (lastThreshold != threshold || lastGridDimensions != gridDimensions || lastFunctionType != functionType)
        {
            RecomputeMeshData();
        }
        lastThreshold = threshold;
        lastGridDimensions = gridDimensions;
        lastFunctionType = functionType;
    }

    void InitMeshFilter()
    {
        meshCollider = GetComponent<MeshCollider>();
        meshFilter = GetComponent<MeshFilter>();
        meshFilter.sharedMesh = new Mesh();
        meshFilter.sharedMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
    }

    void SetTerrainHeightValues()
    {
        float[,] tempMap = worldGen.GetHeightMap();
        if (tempMap == null)
            return;
        heightMap = new float[tempMap.GetLength(0), tempMap.GetLength(1)];
        for (int i = 0; i < tempMap.GetLength(0); i++)
        {
            for (int j = 0; j < tempMap.GetLength(1); j++)
            {
                heightMap[i, j] = tempMap[i, j];
            }
        }
        for (int i = 0; i < heightMap.GetLength(0); i++)
        {
            for (int j = 0; j < heightMap.GetLength(1); j++)
            {
                for (int k = 0; k < gridDimensions.z; k++)
                {
                    voxels[j + i * gridDimensions.x + k * gridDimensions.x * gridDimensions.y] = k * 1.0f / gridDimensions.z <= heightMap[j, i] ? 0.0f : 1.0f;
                }

            }
        }
    }

    public void RecomputeMeshData()
    {
        StartStopwatch();

        voxels = new float[gridDimensions.x * gridDimensions.y * gridDimensions.z];
        if (functionType == FunctionType.Terrain)
        {
            if (worldGen == null)
                return;

            SetTerrainHeightValues();

            if (heightMap == null)
                return;
        }
        else
        {
            SetGridValues(functionType == FunctionType.Sphere ? SphereMaker : RandomValue);
        }

        MeshData meshData = ComputeMeshVerticesAndTriangles();
        ApplyMeshData(meshData);

        StopStopwatch();
    }

    void StartStopwatch()
    {
        stopwatch.Reset();
        stopwatch.Start();
    }

    void StopStopwatch()
    {
        stopwatch.Stop();
        generationAmount++;
        double curTimeMilliseconds = stopwatch.Elapsed.TotalMilliseconds;
        generationTotalTime += curTimeMilliseconds;
        print("CurrentTime / AverageTime: " + curTimeMilliseconds + " / " + generationTotalTime / generationAmount);
    }

    float RandomValue(int i, int j, int k)
    {
        return UnityEngine.Random.Range(0.0f, 1.0f);
    }

    float SphereMaker(int i, int j, int k)
    {
        Vector3 centerCoords = new Vector3(gridDimensions.x / 2.0f, gridDimensions.y / 2.0f, gridDimensions.z / 2.0f);
        float greatestAxis = centerCoords.x > centerCoords.y && centerCoords.x > centerCoords.z ? centerCoords.x : centerCoords.y > centerCoords.z ? centerCoords.y : centerCoords.z;
        return 1.0f - Mathf.Min(Vector3.Distance(new Vector3(i, j, k), centerCoords) / greatestAxis, 1.0f);
    }

    void SetGridValues(Func<int, int, int, float> valueSetterFunction)
    {
        for (int k = 0; k < gridDimensions.z; k++)
        {
            for (int j = 0; j < gridDimensions.y; j++)
            {
                for (int i = 0; i < gridDimensions.x; i++)
                {
                    voxels[i + j * gridDimensions.x + k * gridDimensions.x * gridDimensions.y] = valueSetterFunction(i, j, k);
                }
            }
        }
    }

    int ComputeCubeIndex(int i, int j, int k)
    {
        int cubeIndex = 0;
        for (int l = 0; l < Tables.vertexCubePos.Length; l++)
        {
            Vector3Int curVertexOffset = Tables.vertexCubePos[l];
            float curVoxelValue = voxels[(i + curVertexOffset.x) + (j + curVertexOffset.y) * gridDimensions.x + (k + curVertexOffset.z) * gridDimensions.x * gridDimensions.y];
            if (curVoxelValue < threshold)
            {
                cubeIndex |= 1 << l;
            }
        }
        return cubeIndex;
    }

    int GetVertexId(int i, int j, int k, int edgeIndex, Dictionary<Vector3, int> vertexPosToId, List<Vector3> vertices, List<Color> colors)
    {
        Vector3 vertexPos = transform.position + new Vector3(i, j, k) + Tables.edgeCubePos[edgeIndex];
        if (vertexPosToId.ContainsKey(vertexPos) == false)
        {
            vertices.Add(vertexPos);
            if(worldGen != null)
                colors.Add(GetVertexColor(i, j, k, heightMap, worldGen.spectrumBuffer));
            else
                colors.Add(new Color(i * 1.0f / gridDimensions.x, j * 1.0f / gridDimensions.y, k * 1.0f / gridDimensions.z));

            vertexPosToId.Add(vertexPos, vertices.Count - 1);
        }
        return vertexPosToId[vertexPos];
    }

    void AddNewTriangle(List<int> verticesId, List<int> triangles)
    {
        for (int triangleIndex = 2; triangleIndex >= 0; triangleIndex--)
        {
            triangles.Add(verticesId[triangleIndex]);
        }
    }

    MeshData ComputeMeshVerticesAndTriangles()
    {
        MeshData meshData = new MeshData(new List<Vector3>(), new List<int>(), new List<Color>());
        Dictionary<Vector3, int> vertexPosToId = new Dictionary<Vector3, int>();
        for (int k = 0; k < gridDimensions.z - 1; k++)
        {
            for (int j = 0; j < gridDimensions.y - 1; j++)
            {
                for (int i = 0; i < gridDimensions.x - 1; i++)
                {
                    int cubeIndex = ComputeCubeIndex(i, j, k);
                    List<int> newTriangleVertices = new List<int>();
                    for (int l = 0; l < Tables.triangulation.GetLength(1); l++)
                    {
                        int edgeId = Tables.triangulation[cubeIndex, l];
                        if (edgeId < 0)
                            break;

                        int vertexId = GetVertexId(i, j, k, edgeId, vertexPosToId, meshData.Vertices, meshData.Colors);
                        newTriangleVertices.Add(vertexId);
                        if (newTriangleVertices.Count == 3)
                        {
                            AddNewTriangle(newTriangleVertices, meshData.Triangles);
                            newTriangleVertices.Clear();
                        }
                    }
                }
            }
        }
        return meshData;
    }

    void ApplyMeshData(MeshData meshData)
    {
        meshFilter.sharedMesh.Clear();
        meshFilter.sharedMesh.vertices = meshData.Vertices.ToArray();
        meshFilter.sharedMesh.triangles = meshData.Triangles.ToArray();
        meshFilter.sharedMesh.colors = meshData.Colors.ToArray();
        meshFilter.sharedMesh.RecalculateNormals();
        meshFilter.sharedMesh.RecalculateTangents();
        meshFilter.sharedMesh.RecalculateBounds();
        meshFilter.sharedMesh.name = "Vertices: " + meshData.Vertices.Count + " / Triangles: " + meshData.Triangles.Count;
        meshCollider.sharedMesh = meshFilter.sharedMesh;
    }

    Color GetVertexColor(int i, int j, int k, float[,] heightMap, float[] spectrum)
    {
        float heightValue = Mathf.Clamp01(heightMap[i, j] * 3f);

        Color baseColor;
        if (heightValue < 0.3f)
        {
            baseColor = Color.Lerp(lowColor, middleColor, Mathf.SmoothStep(0f, 1f, heightValue * 2f));
        }
        else
        {
            baseColor = Color.Lerp(middleColor, highColor, Mathf.SmoothStep(0f, 1f, (heightValue - 0.5f) * 2f));
        }

        float bass = AverageSpectrum(spectrum, 0, 10);
        float mid = AverageSpectrum(spectrum, 10, 50);
        float high = AverageSpectrum(spectrum, 50, spectrum.Length);

        Color.RGBToHSV(baseColor, out float hue, out float saturation, out float value);
        float hueShift = (bass + mid + high) * 0.03f;
        hue = Mathf.Repeat(hue + hueShift, 1f);
        saturation = Mathf.Lerp(0.4f, 0.9f, heightValue);

        return Color.HSVToRGB(hue, saturation, value);
    }

    float AverageSpectrum(float[] spectrum, int startIndex, int endIndex)
    {
        startIndex = Mathf.Clamp(startIndex, 0, spectrum.Length);
        endIndex = Mathf.Clamp(endIndex, 0, spectrum.Length);

        float sum = 0f;
        int count = 0;

        for (int i = startIndex; i < endIndex; i++)
        {
            sum += spectrum[i];
            count++;
        }

        if (count == 0) return 0f;
        return sum / count;
    }
}