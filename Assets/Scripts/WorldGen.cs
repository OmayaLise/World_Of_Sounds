using System.Collections;
using UnityEngine;

public class WorldGen : MonoBehaviour
{
    [Header("References")]
    public Terrain targetTerrain;
    public AudioSource audioSource;

    [Header("Analysis parameters")]
    public int sampleSize = 256;
    [Tooltip("need to be 2^n + 1 for Diamand Square")] public int targetResolution = 257;
    public FFTWindow fftWindow = FFTWindow.BlackmanHarris;

    [Header("Mapping / scaling")]
    [Range(0.1f, 2f)] public float heightScale = 0.5f;
    [Range(0.1f, 2f)] public float amplitudePower = 1.0f;

    [Header("Smoothing / post")]
    public int gaussianPasses = 4;
    public float gaussianSigma = 1.0f;
    public bool applyDiamondSquare = true;
    public int diamondSquareIterations = 8;

    [Header("Other")]
    [Range(0.1f, 60f)] public float secondAfterLoopWorldGen = 2f;
    public bool blendTerrain = false;

    // Blend
    private float[,] previousMap = null;
    private float[,] nextMap = null;
    private float time = 0.0f;
    private bool firstIteration = true;

    // Spiral mapping
    private Vector2Int[] spiralMap = null;
    private int spiralMapTargetResolution = 0;

    public GridCreator gridCreator;
    public float[] spectrumBuffer;
    void Start()
    {
        StartCoroutine(RunWorldGeneration());
    }

    void Update()
    {
        if (blendTerrain && previousMap != null && nextMap != null)
        {
            float[,] temp = new float[previousMap.GetLength(0), previousMap.GetLength(1)]; 
            for(int h = 0; h < previousMap.GetLength(0); h++)
            {
                for(int w = 0; w < previousMap.GetLength(1); w++)
                {
                    temp[h, w] = Mathf.Lerp(previousMap[h, w], nextMap[h, w], time / secondAfterLoopWorldGen);
                }
            }

            TerrainData td = targetTerrain.terrainData;
            td.SetHeights(0, 0, temp);

            time += Time.deltaTime;
            if (time >= secondAfterLoopWorldGen)
            {
                time = 0.0f;
                previousMap = null;
            }
        }
    }

    [ContextMenu("Run World Generation")]
    public IEnumerator RunWorldGeneration()
    {
        if (audioSource == null || targetTerrain == null)
        {
            Debug.LogError("World Generation: assign AudioSource and Terrain first");
            yield break;
        }

        Debug.Log("World Generation: Starting analysis...");

        float[,] heightMap = new float[targetResolution, targetResolution];

        // ---------------------------------------------------------------------------------------
        // ------------------------------------ ANALYSE SOUND ------------------------------------
        // ---------------------------------------------------------------------------------------

        spectrumBuffer = new float[sampleSize];
        int totalSamplesNeeded = targetResolution * targetResolution;
        int collected = 0;
        int safety = 0; // avoid infinit loop
        float clipLength = (audioSource.clip != null) ? audioSource.clip.length : 0f;

        while (collected < totalSamplesNeeded && audioSource.isPlaying && safety < totalSamplesNeeded * 2)
        {
            audioSource.GetSpectrumData(spectrumBuffer, 0, fftWindow);

            for (int i = 0; i < spectrumBuffer.Length && collected < totalSamplesNeeded; ++i)
            {
                Vector2Int c = LinearIndexToSpiralCoord(collected);
                heightMap[c.y, c.x] = spectrumBuffer[i];
                collected++;
            }

            safety++;
            yield return null;
        }

        // ---------------------------------------------------------------------------------------
        // ------------------------------------ POST PROCESS -------------------------------------
        // ---------------------------------------------------------------------------------------

        NormalizeHeightMap(heightMap);

         for (int p = 0; p < gaussianPasses; ++p)
             GaussianBlur(heightMap);

        if (applyDiamondSquare)
            DiamondSquare(heightMap);

        GaussianBlur(heightMap);

        // ---------------------------------------------------------------------------------------
        // ---------------------------------------- APPLY ----------------------------------------
        // ---------------------------------------------------------------------------------------

        ApplyToTerrain(heightMap);
        Debug.Log("World Generation: Done applying heightmap to terrain");


        if(gridCreator != null)
            gridCreator.RecomputeMeshData();


        // ---------------------------------------------------------------------------------------
        // ---------------------------------------- RESET ----------------------------------------
        // ---------------------------------------------------------------------------------------

        yield return new WaitForSeconds(secondAfterLoopWorldGen);
        Debug.Log("Reset");
        yield return StartCoroutine(RunWorldGeneration());
    }

    private Vector2Int LinearIndexToSpiralCoord(int index)
    {
        if (spiralMap == null || spiralMapTargetResolution != targetResolution)
            BuildSpiralMap();

        return spiralMap[index];
    }

    private void BuildSpiralMap()
    {
        spiralMapTargetResolution = targetResolution;
        spiralMap = new Vector2Int[targetResolution * targetResolution];

        int left = 0, top = 0, right = targetResolution - 1, bottom = targetResolution - 1;
        int idx = 0;

        int safety = 0;
        int maxSafety = targetResolution * targetResolution * 2;

        while (true)
        {
            safety++;

            // left -> right
            for (int x = left; x <= right; ++x)
            {
                spiralMap[idx++] = new Vector2Int(x, top);
                if (safety > maxSafety)
                    break;
            }
            if (++top > bottom)
                break;

            // top -> bottom
            for (int y = top; y <= bottom; ++y)
            {
                spiralMap[idx++] = new Vector2Int(right, y);
                if (safety > maxSafety)
                    break;
            }
            if (--right < left)
                break;

            // right -> left
            for (int x = right; x >= left; --x)
            {
                spiralMap[idx++] = new Vector2Int(x, bottom);
                if (safety > maxSafety)
                    break;
            }
            if (--bottom < top)
                break;

            // bottom -> top
            for (int y = bottom; y >= top; --y)
            {
                spiralMap[idx++] = new Vector2Int(left, y);
                if (safety > maxSafety)
                    break;
            }
            if (++left > right)
                break;
        }
    }

    private void NormalizeHeightMap(float[,] map)
    {
        int w = map.GetLength(1), h = map.GetLength(0);
        float min = float.MaxValue, max = float.MinValue;

        for (int y = 0; y < h; ++y)
        {
            for (int x = 0; x < w; ++x)
            {
                float v = map[y, x];
                if (v < min)
                    min = v;
                if (v > max)
                    max = v;
            }
        }

        float range = max - min;
        if (range <= .001f) // avoid divide by 0
            range = .001f;

        for (int y = 0; y < h; ++y)
        {
            for (int x = 0; x < w; ++x)
            {
                float v = (map[y, x] - min) / range; // 0..1
                if (amplitudePower != 1.0f)
                    v = Mathf.Pow(v, amplitudePower);
                map[y, x] = v;
            }
        }
    }

    private void GaussianBlur(float[,] map)
    {
        if (gaussianSigma <= 0.1f)
            return;

        int w = map.GetLength(1), h = map.GetLength(0);

        // build 1D kernel
        int radius = Mathf.CeilToInt(gaussianSigma * 2.5f);
        int len = radius * 2 + 1;
        float[] kernel = new float[len];
        float sum = 0f;
        for (int i = -radius; i <= radius; ++i)
        {
            float v = Mathf.Exp(-(i * i) / (2f * gaussianSigma * gaussianSigma));
            kernel[i + radius] = v;
            sum += v;
        }
        for (int i = 0; i < len; ++i)
            kernel[i] /= sum;

        // temp buffer
        float[,] temp = new float[h, w];

        // horizontal pass
        for (int y = 0; y < h; ++y)
        {
            for (int x = 0; x < w; ++x)
            {
                float acc = 0f;
                for (int k = -radius; k <= radius; ++k)
                {
                    int sx = Mathf.Clamp(x + k, 0, w - 1);
                    acc += map[y, sx] * kernel[k + radius];
                }
                temp[y, x] = acc;
            }
        }
        // vertical pass
        for (int y = 0; y < h; ++y)
        {
            for (int x = 0; x < w; ++x)
            {
                float acc = 0f;
                for (int k = -radius; k <= radius; ++k)
                {
                    int sy = Mathf.Clamp(y + k, 0, h - 1);
                    acc += temp[sy, x] * kernel[k + radius];
                }
                map[y, x] = acc;
            }
        }
    }

    private void DiamondSquare(float[,] map)
    {
        // Check targetResolution => need to be 2^n + 1
        int check = 1;
        while (check < targetResolution - 1)
            check = (check << 1); // binary shift to left => multiply by 2

        if (check != targetResolution - 1)
        {
            Debug.LogWarning("World Generation - Diamond Square: targetResolution is not 2^n + 1");
            return;
        }

        float[,] ds = (float[,])map.Clone();
        System.Random rnd = new System.Random(12345);
        float scale = 0.5f;

        int step = targetResolution - 1;
        for (int it = 0; it < diamondSquareIterations && step > 1; ++it)
        {
            // diamond
            for (int y = 0; y < targetResolution - 1; y += step)
            {
                for (int x = 0; x < targetResolution - 1; x += step)
                {
                    // 4 corners of the square
                    float a = ds[y, x];
                    float b = ds[y, x + step];
                    float c = ds[y + step, x];
                    float d = ds[y + step, x + step];

                    float avg = (a + b + c + d) * 0.25f;
                    float offset = ((float)rnd.NextDouble() * 2f - 1f) * scale;
                    ds[y + step / 2, x + step / 2] = Mathf.Clamp01(avg + offset);
                }
            }

            // square
            for (int y = 0; y < targetResolution; y += step / 2)
            {
                for (int x = (y + step / 2) % step; x < targetResolution; x += step)
                {
                    float s = 0f;
                    int c = 0;

                    // get orthogonal neighbors
                    if (x - step / 2 >= 0)
                    {
                        s += ds[y, x - step / 2];
                        c++;
                    }
                    if (x + step / 2 < targetResolution)
                    {
                        s += ds[y, x + step / 2];
                        c++;
                    }
                    if (y - step / 2 >= 0)
                    {
                        s += ds[y - step / 2, x];
                        c++;
                    }
                    if (y + step / 2 < targetResolution)
                    {
                        s += ds[y + step / 2, x];
                        c++;
                    }

                    float avg = s / Mathf.Max(1, c); // avoid divide by 0
                    float offset = ((float)rnd.NextDouble() * 2f - 1f) * scale;
                    ds[y, x] = Mathf.Clamp01(avg + offset);
                }
            }
            step /= 2;
            scale *= 0.5f;
        }

        for (int y = 0; y < targetResolution; ++y)
        {
            for (int x = 0; x < targetResolution; ++x)
                map[y, x] = Mathf.Clamp01((map[y, x] + ds[y, x]) * 0.5f);
        }
    }

    private void ApplyToTerrain(float[,] map)
    {
        int h = map.GetLength(0), w = map.GetLength(1);
        TerrainData td = targetTerrain.terrainData;
        int tdRes = td.heightmapResolution;

        float[,] res = new float[tdRes, tdRes];
        for (int y = 0; y < tdRes; ++y)
        {
            for (int x = 0; x < tdRes; ++x)
            {
                int sx = Mathf.Clamp(Mathf.RoundToInt(x * (w - 1) / (float)(tdRes - 1)), 0, w - 1);
                int sy = Mathf.Clamp(Mathf.RoundToInt(y * (h - 1) / (float)(tdRes - 1)), 0, h - 1);
                res[y, x] = map[sy, sx] * heightScale;
            }
        }

        if (firstIteration || !blendTerrain)
        {
            nextMap = res;
            td.SetHeights(0, 0, res);
            firstIteration = false;
            return;
        }

        previousMap = nextMap;
        nextMap = res;
    }

    public float[,] GetHeightMap()
    {
        return nextMap;
    }
}
