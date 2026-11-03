Shader "Custom/Water Height Toon Foam"
{
    Properties
    {
        [Header(Wave Colors)]
        _LowColor ("Low Wave Color", Color) = (0.045, 0.29, 0.35, 1)
        _MidColor ("Middle Wave Color", Color) = (0.13, 0.52, 0.57, 1)
        _HighColor ("High Wave Color", Color) = (0.64, 0.88, 0.83, 1)

        [Header(Optional Layer Textures)]
        [NoScaleOffset] _LowTex ("Low Wave Texture", 2D) = "white" {}
        [NoScaleOffset] _MidTex ("Middle Wave Texture", 2D) = "white" {}
        [NoScaleOffset] _HighTex ("High Wave Texture", 2D) = "white" {}
        _TextureTiling ("Texture Tiling Per World Unit", Float) = 0.1

        [Header(World Height Transitions)]
        _LowBlendStart ("Low To Mid Start", Float) = -0.08
        _LowBlendEnd ("Low To Mid End", Float) = -0.02
        _HighBlendStart ("Mid To High Start", Float) = 0.02
        _HighBlendEnd ("Mid To High End", Float) = 0.08

        [Header(Toon Lighting)]
        _BrightShade ("Bright Band Tint", Color) = (1, 1, 1, 1)
        _MidShade ("Middle Band Tint", Color) = (0.75, 0.88, 0.92, 1)
        _DarkShade ("Dark Band Tint", Color) = (0.40, 0.65, 0.72, 1)
        _DarkThreshold ("Dark To Middle Threshold", Range(0, 1)) = 0.30
        _BrightThreshold ("Middle To Bright Threshold", Range(0, 1)) = 0.68
        _BandFeather ("Band Edge Softness", Range(0.001, 0.3)) = 0.025
        _ToonStrength ("Toon Shading Strength", Range(0, 1)) = 0.85
        _WaveNormalStrength ("Wave Normal Strength", Range(0.1, 20)) = 6
        _ShadowInfluence ("Cast Shadow Influence", Range(0, 1)) = 1

        [Header(Stylized Highlight)]
        _HighlightColor ("Highlight Color", Color) = (0.77, 1, 0.96, 1)
        _HighlightStrength ("Highlight Strength", Range(0, 2)) = 0.12
        _HighlightPower ("Highlight Sharpness", Range(1, 128)) = 32
        _HighlightThreshold ("Highlight Threshold", Range(0, 1)) = 0.7
        _HighlightSoftness ("Highlight Softness", Range(0.001, 0.3)) = 0.06

        [Header(Wave Height Outlines)]
        _WaveOutlineColor ("Wave Outline Color", Color) = (0.025, 0.13, 0.16, 1)
        _WaveOutlineOpacity ("Wave Outline Opacity", Range(0, 1)) = 0.75
        _WaveOutlineWidth ("Wave Outline Thickness (World Units)", Range(0.001, 0.05)) = 0.009
        _LowOutlineHeight ("Lower Outline Height (World Y)", Float) = -0.055
        _HighOutlineHeight ("Upper Outline Height (World Y)", Float) = 0.055
        _LowOutlineStrength ("Lower Outline Strength", Range(0, 1)) = 0.4
        _HighOutlineStrength ("Upper Outline Strength", Range(0, 1)) = 1

        [Header(Intersection Foam)]
        _FoamColor ("Foam Color", Color) = (0.93, 1, 0.97, 1)
        _FoamWidth ("Foam Width (View Depth Units)", Range(0.001, 2)) = 0.25
        _FoamOpacity ("Foam Opacity", Range(0, 1)) = 0.95
        _FoamSoftness ("Foam Edge Softness", Range(0.01, 1)) = 0.65
        _FoamNoiseScale ("Foam Noise Scale", Range(0.1, 30)) = 7
        _FoamNoiseStrength ("Foam Edge Variation", Range(0, 1)) = 0.4
        _FoamSpeed ("Foam Animation Speed", Range(0, 5)) = 0.5

        [Header(Rim Lighting)]
        _RimColor ("Rim Color", Color) = (0.55, 0.98, 0.93, 1)
        _RimStrength ("Rim Strength", Range(0, 1)) = 0.08
        _RimPower ("Rim Power", Range(0.5, 12)) = 4
    }

    SubShader
    {
        // water renders after opaque objects, so their scene depth can be sampled for intersection foam
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half fogFactor : TEXCOORD2;
                float4 screenPos : TEXCOORD3;
            };

            TEXTURE2D(_LowTex);
            SAMPLER(sampler_LowTex);
            TEXTURE2D(_MidTex);
            SAMPLER(sampler_MidTex);
            TEXTURE2D(_HighTex);
            SAMPLER(sampler_HighTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _LowColor;
                half4 _MidColor;
                half4 _HighColor;
                float _TextureTiling;
                float _LowBlendStart;
                float _LowBlendEnd;
                float _HighBlendStart;
                float _HighBlendEnd;
                half4 _BrightShade;
                half4 _MidShade;
                half4 _DarkShade;
                float _DarkThreshold;
                float _BrightThreshold;
                float _BandFeather;
                float _ToonStrength;
                float _WaveNormalStrength;
                float _ShadowInfluence;
                half4 _HighlightColor;
                float _HighlightStrength;
                float _HighlightPower;
                float _HighlightThreshold;
                float _HighlightSoftness;
                half4 _WaveOutlineColor;
                float _WaveOutlineOpacity;
                float _WaveOutlineWidth;
                float _LowOutlineHeight;
                float _HighOutlineHeight;
                float _LowOutlineStrength;
                float _HighOutlineStrength;
                half4 _FoamColor;
                float _FoamWidth;
                float _FoamOpacity;
                float _FoamSoftness;
                float _FoamNoiseScale;
                float _FoamNoiseStrength;
                float _FoamSpeed;
                half4 _RimColor;
                float _RimStrength;
                float _RimPower;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionCS = TransformWorldToHClip(OUT.positionWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                OUT.screenPos = ComputeScreenPos(OUT.positionCS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // farverne styres af bølgens world y-position
                float y = IN.positionWS.y;
                float2 uv = IN.positionWS.xz * _TextureTiling;
                half3 low = SAMPLE_TEXTURE2D(_LowTex, sampler_LowTex, uv).rgb * _LowColor.rgb;
                half3 mid = SAMPLE_TEXTURE2D(_MidTex, sampler_MidTex, uv).rgb * _MidColor.rgb;
                half3 high = SAMPLE_TEXTURE2D(_HighTex, sampler_HighTex, uv).rgb * _HighColor.rgb;

                float lowBlend = smoothstep(_LowBlendStart, max(_LowBlendEnd, _LowBlendStart + 0.0001), y);
                float highBlend = smoothstep(_HighBlendStart, max(_HighBlendEnd, _HighBlendStart + 0.0001), y);
                half3 waterColor = lerp(lerp(low, mid, lowBlend), high, highBlend);

                // forstærker bølgernes normaler kun i lyset, ikke i selve mesh'en
                float3 flatNormalWS = normalize(TransformObjectToWorldNormal(float3(0, 1, 0)));
                float3 meshNormalWS = normalize(IN.normalWS);
                float3 normalWS = normalize(flatNormalWS + (meshNormalWS - flatNormalWS) * _WaveNormalStrength);
                float3 viewWS = normalize(GetWorldSpaceViewDir(IN.positionWS));

                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    float4 shadowCoord = ComputeScreenPos(IN.positionCS);
                #else
                    float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                #endif

                Light mainLight = GetMainLight(shadowCoord);
                float NdotL = saturate(dot(normalWS, normalize(mainLight.direction)));
                float lighting = NdotL * lerp(1.0, mainLight.shadowAttenuation, _ShadowInfluence);

                // tre toon-lys niveauer: mørk, mellem og lys
                float midMask = smoothstep(_DarkThreshold - _BandFeather,
                                           _DarkThreshold + _BandFeather, lighting);
                float brightMask = smoothstep(_BrightThreshold - _BandFeather,
                                              _BrightThreshold + _BandFeather, lighting);
                half3 toonTint = lerp(_DarkShade.rgb, _MidShade.rgb, midMask);
                toonTint = lerp(toonTint, _BrightShade.rgb, brightMask);
                half3 color = waterColor * lerp(half3(1, 1, 1), toonTint, _ToonStrength);

                // små stiliserede glimt fra den primære lyskilde
                float3 halfwayWS = normalize(normalize(mainLight.direction) + viewWS);
                float spec = pow(saturate(dot(normalWS, halfwayWS)), _HighlightPower);
                float glint = smoothstep(_HighlightThreshold,
                                        min(1.0, _HighlightThreshold + _HighlightSoftness), spec);
                color += _HighlightColor.rgb * glint * _HighlightStrength * mainLight.shadowAttenuation;

                float rim = pow(1.0 - saturate(dot(normalWS, viewWS)), _RimPower);
                color += _RimColor.rgb * rim * _RimStrength;

                // tegner tynde konturlinjer der følger bølgernes world y-højde
                float halfWidth = max(_WaveOutlineWidth * 0.5, 0.0001);
                float antialias = max(fwidth(y), 0.00001) * 1.25;
                float lowLine = 1.0 - smoothstep(halfWidth, halfWidth + antialias, abs(y - _LowOutlineHeight));
                float highLine = 1.0 - smoothstep(halfWidth, halfWidth + antialias, abs(y - _HighOutlineHeight));
                float outlineMask = saturate(max(lowLine * _LowOutlineStrength,
                                                     highLine * _HighOutlineStrength)) * _WaveOutlineOpacity;
                color = lerp(color, _WaveOutlineColor.rgb, outlineMask);

                // finder overlap med opake objekter via kameraets dybdetekstur
                float2 screenUV = IN.screenPos.xy / IN.screenPos.w;
                float rawSceneDepth = SampleSceneDepth(screenUV);
                float sceneEyeDepth = LinearEyeDepth(rawSceneDepth, _ZBufferParams);
                float waterEyeDepth = IN.screenPos.w;
                float depthGap = sceneEyeDepth - waterEyeDepth;

                // små bevægende variationer i foam-kanten
                float2 noiseUV = IN.positionWS.xz * _FoamNoiseScale;
                float noiseTime = _Time.y * _FoamSpeed;
                float noise = 0.5 + 0.25 * sin(noiseUV.x + noiseTime + sin(noiseUV.y * 0.83))
                                  + 0.25 * sin(noiseUV.y * 1.27 - noiseTime * 0.7 + sin(noiseUV.x * 0.73));
                float foamWidth = max(0.001, _FoamWidth * (1 + (noise * 2 - 1) * _FoamNoiseStrength));
                float foamStart = foamWidth * (1 - _FoamSoftness);
                float foamMask = 1 - smoothstep(foamStart, foamWidth, depthGap);
                foamMask *= step(0, depthGap);
                color = lerp(color, _FoamColor.rgb, saturate(foamMask * _FoamOpacity));

                color = MixFog(color, IN.fogFactor);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
