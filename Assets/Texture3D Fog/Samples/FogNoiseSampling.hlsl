// Example for use INSIDE your own URP HLSL shader. This is not a complete fog renderer.
// Declare the following in a Unity shader and expose Texture3D properties in Properties:
// _FogShapeNoise("Shape Noise", 3D) = "white" {}
// _FogDetailNoise("Detail Noise", 3D) = "white" {}

TEXTURE3D(_FogShapeNoise);
SAMPLER(sampler_FogShapeNoise);
TEXTURE3D(_FogDetailNoise);
SAMPLER(sampler_FogDetailNoise);

float FogNoiseDensity(float3 worldPosition, float3 windOffset, float shapeTiling,
                      float detailTiling, float densityThreshold, float detailStrength)
{
    float3 position = worldPosition * shapeTiling + windOffset;
    float4 shape = SAMPLE_TEXTURE3D_LOD(_FogShapeNoise, sampler_FogShapeNoise, position, 0);
    float4 detail = SAMPLE_TEXTURE3D_LOD(_FogDetailNoise, sampler_FogDetailNoise,
                                          worldPosition * detailTiling + windOffset * 1.4, 0);

    float baseDensity = dot(shape, float4(0.70, 0.17, 0.09, 0.04));
    float erosion = (1.0 - dot(detail, float4(0.55, 0.25, 0.15, 0.05))) * detailStrength;
    return saturate(baseDensity - erosion - densityThreshold);
}

// In the fog raymarch loop: float density = FogNoiseDensity(sampleWorldPos, _Time.y * windSpeed,
//                                                           shapeTiling, detailTiling, threshold, detailStrength);
// Then integrate opacity: transmittance *= exp(-density * _StepSize * _DensityMultiplier);
