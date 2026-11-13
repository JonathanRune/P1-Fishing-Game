using UnityEngine;

[ExecuteAlways]
public class LocalFogVolumes : MonoBehaviour
{
    public Transform[] fogLocations;
    [Range(0.01f, 0.95f)] public float edgeSoftness = 0.25f;

    Matrix4x4[] matrices = new Matrix4x4[8];
    Vector4[] centers = new Vector4[8];
    Vector4[] sizes = new Vector4[8];

    void OnEnable()
    {
        UpdateFog();
    }

    void Update()
    {
        UpdateFog();
    }

    void OnDisable()
    {
        Shader.SetGlobalInt("_FogCount", 0);
    }

    void UpdateFog()
    {
        int count = 0;

        if (fogLocations != null)
        {
            foreach (Transform location in fogLocations)
            {
                if (location == null) continue;

                BoxCollider box = location.GetComponent<BoxCollider>();
                if (box == null) continue;

                matrices[count] = location.worldToLocalMatrix;
                centers[count] = box.center;
                sizes[count] = box.size;
                count++;

                if (count >= 8) break;
            }
        }

        Shader.SetGlobalMatrixArray("_FogWorldToLocal", matrices);
        Shader.SetGlobalVectorArray("_FogBoxCenters", centers);
        Shader.SetGlobalVectorArray("_FogBoxSizes", sizes);
        Shader.SetGlobalFloat("_FogSoftness", edgeSoftness);
        Shader.SetGlobalInt("_FogCount", count);
    }
}