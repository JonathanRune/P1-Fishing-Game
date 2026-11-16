
Shader "Custom/VolumetricFog"
{
    Properties
    {
        _Color("Color", Color) = (1, 1, 1, 1)
        _MaxDistance("Max Distance", Float) = 100
        _StepSize("Step Size", Range(0.1, 20)) = 1
        _DensityMultiplier("Density Multiplier", Range(0, 10)) = 1
        _NoiseOffset("Noise Offset", Float) = 0.5
        _FogNoise("Fog Noise", 3D) = "white" {}
        _NoiseTiling("Noise Tiling", Float) = 1
        _DensityThreshold("Density Threshold", Range(0, 1)) = 0.1
        [HDR]_LightContribution("Light Contribution", Color) = (1, 1, 1, 1)
        _LightScattering("Light Scattering", Range(0, 1)) = 0.2
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            ZTest Always
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            float4 _Color, _LightContribution;
            float _MaxDistance, _StepSize, _DensityMultiplier, _NoiseOffset;
            float _NoiseTiling, _DensityThreshold, _LightScattering;
            TEXTURE3D(_FogNoise);
            SAMPLER(sampler_FogNoise);

            // Box Collider fog zones
            float4x4 _FogWorldToLocal[8];
            float4 _FogBoxCenters[8];
            float4 _FogBoxSizes[8];
            float _FogSoftness;
            int _FogCount;

            float GetDensity(float3 pos)
            {
                float mask = 0;

                for (int i = 0; i < 8; i++)
                {
                    if (i >= _FogCount) break;

                    float3 localPos = mul(_FogWorldToLocal[i], float4(pos, 1)).xyz - _FogBoxCenters[i].xyz;
                    float3 normalizedPos = abs(localPos) / max(_FogBoxSizes[i].xyz * 0.5, 0.001);
                    float dist = max(normalizedPos.x, max(normalizedPos.y, normalizedPos.z));
                    float fade = 1 - smoothstep(1 - _FogSoftness, 1, dist);
                    mask = max(mask, fade);
                }

                if (mask <= 0) return 0;

                float noise = SAMPLE_TEXTURE3D_LOD(_FogNoise, sampler_FogNoise, frac(pos * 0.01 * _NoiseTiling), 0).r;
                return saturate((noise - _DensityThreshold) / max(0.001, 1 - _DensityThreshold)) * _DensityMultiplier * 0.06 * mask;
            }

            float GetScattering(float angle, float g)
            {
                g = min(g, 0.95);
                return (1 - g * g) / (4 * PI * pow(max(1 + g * g - 2 * g * angle, 0.001), 1.5));
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 uv = IN.texcoord;
                float4 col = SAMPLE_TEXTURE2D(_BlitTexture, sampler_LinearClamp, uv);
                float depth = SampleSceneDepth(uv);

                #if UNITY_REVERSED_Z
                    bool isSky = depth <= 0.0001;
                    float farDepth = 0.0001;
                #else
                    bool isSky = depth >= 0.9999;
                    depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, depth);
                    float farDepth = 0.9999;
                #endif

                float3 cameraPos = _WorldSpaceCameraPos;
                float3 rayDir = normalize(ComputeWorldSpacePosition(uv, farDepth, UNITY_MATRIX_I_VP) - cameraPos);
                float distanceLimit = _MaxDistance;

                if (!isSky)
                {
                    float3 surfacePos = ComputeWorldSpacePosition(uv, depth, UNITY_MATRIX_I_VP);
                    distanceLimit = min(distance(cameraPos, surfacePos), _MaxDistance);
                }

                float jitter = (InterleavedGradientNoise(uv * _BlitTexture_TexelSize.zw, 0) - 0.5) * _NoiseOffset * _StepSize;
                float travelled = 0;
                float transmittance = 1;
                float3 fogColor = 0;

                for (int i = 0; i < 128; i++)
                {
                    if (travelled >= distanceLimit || transmittance < 0.01) break;

                    float stepLength = min(_StepSize, distanceLimit - travelled);
                    float3 pos = cameraPos + rayDir * clamp(travelled + stepLength * 0.5 + jitter, 0, distanceLimit);
                    float density = GetDensity(pos);

                    if (density > 0)
                    {
                        Light light = GetMainLight(TransformWorldToShadowCoord(pos));
                        float sunlight = smoothstep(0.15, 0.85, light.shadowAttenuation);
                        density *= sunlight;

                        if (density > 0)
                        {
                            float phase = GetScattering(dot(rayDir, light.direction), _LightScattering);
                            float3 lighting = _Color.rgb * (0.5 + light.color.rgb * _LightContribution.rgb * phase * 12);
                            float opacity = 1 - exp(-density * stepLength);
                            fogColor += transmittance * lighting * opacity;
                            transmittance *= 1 - opacity;
                        }
                    }

                    travelled += stepLength;
                }

                return half4(col.rgb * transmittance + fogColor, col.a);
            }

            ENDHLSL
        }
    }
}
