using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

// Drop the whole "Texture3D Fog" folder into Assets, then use Tools > Texture3D Fog.
// Works in Unity 6 / URP; the pre-baked import path does not require compute shaders.
public class FogNoiseTools : EditorWindow
{
    int shapeResolution = 128;
    int detailResolution = 64;
    int seed = 1408;
    Vector4 shapeFrequencies = new Vector4(6, 10, 18, 30);
    Vector4 detailFrequencies = new Vector4(8, 14, 23, 30);

    [MenuItem("Tools/Texture3D Fog/Import Included Noise Textures")]
    public static void ImportIncludedNoise()
    {
        string root = FindRoot();
        if (root == null)
        {
            Debug.LogError("Texture3D Fog: Could not find Editor/FogNoiseTools.cs. Keep the folder together inside Assets.");
            return;
        }

        ImportRaw(root, "FogShapeNoise", 128);
        ImportRaw(root, "FogDetailNoise", 64);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Texture3D Fog: Included textures imported. Look under " + root + "/Generated.");
    }

    [MenuItem("Tools/Texture3D Fog/Generate Custom Noise...")]
    public static void OpenCustomGenerator()
    {
        GetWindow<FogNoiseTools>("Texture3D Fog");
    }

    void OnGUI()
    {
        EditorGUILayout.LabelField("3D Fog Noise", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("For the easiest setup, use 'Import Included Noise Textures'. That creates ready-to-use Texture3D assets with no GPU generation. The optional generator below makes different procedural variations with a compute shader.", MessageType.Info);

        if (GUILayout.Button("Import Included Noise Textures", GUILayout.Height(32)))
            ImportIncludedNoise();

        EditorGUILayout.Space(12);
        EditorGUILayout.LabelField("Optional: Generate your own", EditorStyles.boldLabel);
        seed = EditorGUILayout.IntField("Seed", seed);
        shapeResolution = EditorGUILayout.IntSlider("Shape Resolution", shapeResolution, 32, 256);
        detailResolution = EditorGUILayout.IntSlider("Detail Resolution", detailResolution, 16, 128);
        shapeFrequencies = EditorGUILayout.Vector4Field("Shape Channel Frequencies", shapeFrequencies);
        detailFrequencies = EditorGUILayout.Vector4Field("Detail Channel Frequencies", detailFrequencies);
        EditorGUILayout.HelpBox("R is the primary shape channel; G, B, A are progressively finer Worley noise. Use Wrap Mode: Repeat and Filter Mode: Trilinear, both are set automatically.", MessageType.None);

        EditorGUI.BeginDisabledGroup(!SystemInfo.supportsComputeShaders);
        if (GUILayout.Button("Generate Shape + Detail as Texture3D Assets", GUILayout.Height(32)))
            GenerateCustom();
        EditorGUI.EndDisabledGroup();

        if (!SystemInfo.supportsComputeShaders)
            EditorGUILayout.HelpBox("Compute shaders are unavailable. You can still import the two included texture assets.", MessageType.Warning);
    }

    static string FindRoot()
    {
        string[] guids = AssetDatabase.FindAssets("FogNoiseTools t:MonoScript");
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid).Replace('\\', '/');
            if (path.EndsWith("/Texture3D Fog/Editor/FogNoiseTools.cs", StringComparison.Ordinal))
                return path.Substring(0, path.Length - "/Editor/FogNoiseTools.cs".Length);
        }
        return null;
    }

    static void ImportRaw(string root, string name, int resolution)
    {
        string file = root + "/Source Data/" + name + "_" + resolution + "_RGBA.bytes";
        string output = root + "/Generated/" + name + ".asset";
        string absolutePath = Path.GetFullPath(file);
        if (!File.Exists(absolutePath))
        {
            Debug.LogError("Texture3D Fog: Missing source file: " + file);
            return;
        }
        byte[] bytes = File.ReadAllBytes(absolutePath);
        long expected = (long)resolution * resolution * resolution * 4;
        if (bytes.LongLength != expected)
        {
            Debug.LogError("Texture3D Fog: Unexpected byte count in " + file + " (expected " + expected + ").");
            return;
        }
        if (AssetDatabase.LoadAssetAtPath<Texture3D>(output) != null)
        {
            Debug.Log("Texture3D Fog: Skipped existing asset to preserve its references: " + output);
            return;
        }

        Texture3D texture = new Texture3D(resolution, resolution, resolution, TextureFormat.RGBA32, true);
        texture.name = name;
        texture.wrapMode = TextureWrapMode.Repeat;
        texture.filterMode = FilterMode.Trilinear;
        texture.SetPixelData(bytes, 0);
        texture.Apply(true, true);
        AssetDatabase.CreateAsset(texture, output);
        Debug.Log("Texture3D Fog: Created " + output);
    }

    void GenerateCustom()
    {
        string root = FindRoot();
        if (root == null)
        {
            Debug.LogError("Texture3D Fog: Could not locate the folder.");
            return;
        }
        ComputeShader shader = AssetDatabase.LoadAssetAtPath<ComputeShader>(root + "/Compute/FogNoise3D.compute");
        if (shader == null)
        {
            Debug.LogError("Texture3D Fog: Missing Compute/FogNoise3D.compute.");
            return;
        }
        try
        {
            EditorUtility.DisplayProgressBar("Texture3D Fog", "Generating shape noise", 0.2f);
            GenerateAndSave(shader, root, Mathf.Max(16, shapeResolution), shapeFrequencies, true);
            EditorUtility.DisplayProgressBar("Texture3D Fog", "Generating detail noise", 0.7f);
            GenerateAndSave(shader, root, Mathf.Max(16, detailResolution), detailFrequencies, false);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Texture3D Fog: Custom shape and detail noise generated.");
        }
        catch (Exception error)
        {
            Debug.LogException(error);
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    void GenerateAndSave(ComputeShader shader, string root, int resolution, Vector4 frequencies, bool shape)
    {
        RenderTexture volume = new RenderTexture(resolution, resolution, 0);
        volume.dimension = TextureDimension.Tex3D;
        volume.volumeDepth = resolution;
        volume.enableRandomWrite = true;
        volume.graphicsFormat = GraphicsFormat.R16G16B16A16_SFloat;
        volume.wrapMode = TextureWrapMode.Repeat;
        volume.filterMode = FilterMode.Trilinear;
        volume.Create();

        try
        {
            int kernel = shader.FindKernel("CSMain");
            shader.SetInt("_Resolution", resolution);
            shader.SetInt("_Seed", seed + (shape ? 0 : 5000));
            shader.SetInt("_Shape", shape ? 1 : 0);
            shader.SetVector("_Frequencies", frequencies);
            shader.SetTexture(kernel, "Result", volume);
            int groups = Mathf.CeilToInt(resolution / 8f);
            shader.Dispatch(kernel, groups, groups, groups);

            AsyncGPUReadbackRequest readback = AsyncGPUReadback.Request(volume, 0, TextureFormat.RGBA32);
            readback.WaitForCompletion();
            if (readback.hasError)
                throw new Exception("3D texture GPU readback failed. Try 'Import Included Noise Textures' instead.");

            Color32[] pixels = readback.GetData<Color32>().ToArray();
            if (pixels.Length != resolution * resolution * resolution)
                throw new Exception("Incorrect voxel count returned by GPU.");

            Texture3D texture = new Texture3D(resolution, resolution, resolution, TextureFormat.RGBA32, true);
            texture.name = shape ? "CustomFogShapeNoise" : "CustomFogDetailNoise";
            texture.wrapMode = TextureWrapMode.Repeat;
            texture.filterMode = FilterMode.Trilinear;
            texture.SetPixelData(pixels, 0);
            texture.Apply(true, true);

            string output = AssetDatabase.GenerateUniqueAssetPath(root + "/Generated/" + texture.name + ".asset");
            AssetDatabase.CreateAsset(texture, output);
            Debug.Log("Texture3D Fog: Created " + output);
        }
        finally
        {
            volume.Release();
            DestroyImmediate(volume);
        }
    }
}
