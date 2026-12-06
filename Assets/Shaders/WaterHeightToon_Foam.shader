Shader "Custom/Water Height Toon Foam"
{
    Properties
    {
        // bølgeindstillingerne styres af planegen
        [HideInInspector] _GPUWaveEnabled ("GPU Wave Enabled", Float) = 0
        [HideInInspector] _GPUWaveParams ("GPU Wave Params", Vector) = (0, 0, 0, 0)
        [HideInInspector] _GPUWaveCenter ("GPU Wave Center", Vector) = (0, 0, 0, 0)
        [HideInInspector] _GPUWavePrimary ("GPU Wave Primary", Vector) = (0, 0, 0, 0)
        [HideInInspector] _GPUWaveSecondary ("GPU Wave Secondary", Vector) = (0, 0, 0, 0)
        [HideInInspector] _GPUWaveDetail ("GPU Wave Detail", Vector) = (0, 0, 0, 0)
        [HideInInspector] _GPUWaveFastNormals ("GPU Wave Fast Normals", Float) = 0
        [HideInInspector] _GPUWaveGrid ("GPU Wave Grid", Vector) = (1, 1, 50, 50)

        [Header(Wave Colors)]
        _LowColor ("Low Wave Color", Color) = (0.075, 0.486, 0.569, 1)
        _MidColor ("Middle Wave Color", Color) = (0.165, 0.718, 0.780, 1)
        _HighColor ("High Wave Color", Color) = (0.514, 0.871, 0.863, 1)

        [Header(Optional Layer Textures)]
        [NoScaleOffset] _LowTex ("Low Wave Texture", 2D) = "white" {}
        [NoScaleOffset] _MidTex ("Middle Wave Texture", 2D) = "white" {}
        [NoScaleOffset] _HighTex ("High Wave Texture", 2D) = "white" {}
        _TextureTiling ("Texture Tiling Per World Unit", Float) = 0.1

        [Header(World Height Transitions)]
        _LowBlendStart ("Low To Mid Start", Float) = -0.7
        _LowBlendEnd ("Low To Mid End", Float) = 0.09
        _HighBlendStart ("Mid To High Start", Float) = 0.08
        _HighBlendEnd ("Mid To High End", Float) = 0.25

        [Header(Toon Lighting)]
        _BrightShade ("Bright Band Tint", Color) = (1, 1, 1, 1)
        _MidShade ("Middle Band Tint", Color) = (0.75, 0.88, 0.92, 1)
        _DarkShade ("Dark Band Tint", Color) = (0.40, 0.65, 0.72, 1)
        _DarkThreshold ("Dark To Middle Threshold", Range(0, 1)) = 0.30
        _BrightThreshold ("Middle To Bright Threshold", Range(0, 1)) = 0.68
        _BandFeather ("Band Edge Softness", Range(0.001, 0.3)) = 0.045
        _ToonStrength ("Toon Shading Strength", Range(0, 1)) = 0.55
        _WaveNormalStrength ("Wave Normal Strength", Range(0.1, 20)) = 2
        _ShadowInfluence ("Cast Shadow Influence", Range(0, 1)) = 1

        [Header(Stylized Highlight)]
        _HighlightColor ("Highlight Color", Color) = (0.77, 1, 0.96, 1)
        _HighlightStrength ("Highlight Strength", Range(0, 2)) = 0.25
        _HighlightPower ("Highlight Sharpness", Range(1, 128)) = 20
        _HighlightThreshold ("Highlight Threshold", Range(0, 1)) = 0.7
        _HighlightSoftness ("Highlight Softness", Range(0.001, 0.3)) = 0.06

        [Header(Wave Height Outlines)]
        _WaveOutlineColor ("Wave Outline Color", Color) = (0.69, 0.95, 0.95, 1)
        _WaveOutlineOpacity ("Wave Outline Opacity", Range(0, 1)) = 0.15
        _WaveOutlineWidth ("Wave Outline Thickness", Range(0.001, 0.05)) = 0.005
        _LowOutlineHeight ("Lower Outline Height", Float) = -0.055
        _HighOutlineHeight ("Upper Outline Height", Float) = 0.055
        _LowOutlineStrength ("Lower Outline Strength", Range(0, 1)) = 0.15
        _HighOutlineStrength ("Upper Outline Strength", Range(0, 1)) = 0.30

        [Header(Animated Surface Streaks)]
        _SurfaceLineColor ("Surface Streak Color", Color) = (0.83, 1, 0.96, 1)
        _SurfaceLineStrength ("Surface Streak Strength", Range(0, 1)) = 0.18
        _SurfacePatternScale ("Surface Streak Density", Range(0.05, 4)) = 0.65
        _SurfacePatternSpeed ("Surface Streak Speed", Range(0, 5)) = 0.6

        [Header(Animated Refraction and Sunlight)]
        [Normal][NoScaleOffset] _RefractionNormal ("Water Normal Map", 2D) = "bump" {}
        _RefractionScale ("Normal Map Tiling", Range(0.01, 5)) = 0.5
        _RefractionSpeed ("Normal Movement Speed", Range(0, 2)) = 0.08
        _RefractionNormalStrength ("Normal Strength", Range(0, 3)) = 0.8
        _RefractionStrength ("Refraction Distortion", Range(0, 0.1)) = 0.04
        _RefractionBlend ("Refraction Visibility", Range(0, 1)) = 0.85
        _VisibilityStart ("Clear Water Depth", Range(0, 20)) = 2
        _VisibilityEnd ("Opaque Water Depth", Range(0, 30)) = 6
        _SunGlintColor ("Sun Glint Color", Color) = (1, 0.98, 0.85, 1)
        _SunGlintStrength ("Sun Glint Strength", Range(0, 3)) = 0.8
        _SunGlintSharpness ("Sun Glint Sharpness", Range(4, 256)) = 90

        [Header(Shallow Water)]
        _ShallowColor ("Shallow Water Color", Color) = (0.35, 0.85, 0.78, 1)
        _ShallowStrength ("Depth Based Shallow Strength", Range(0, 1)) = 0.65
        _ShallowDepthStart ("Shallow Depth Start", Float) = 0.15
        _ShallowDepthEnd ("Shallow Depth End", Float) = 3

        [Header(Optional Island Shallow Gradient)]
        _IslandCenter ("Island Center World XYZ", Vector) = (0, 0, 0, 0)
        _IslandRadius ("Island Shallow Radius", Float) = 5
        _IslandFade ("Island Shallow Fade Distance", Float) = 8
        _IslandShallowStrength ("Island Shallow Strength", Range(0, 1)) = 0

        [Header(Distant Water Color)]
        _FarColor ("Distant Water Color", Color) = (0.13, 0.54, 0.72, 1)
        _FarColorStrength ("Distant Water Color Strength", Range(0, 1)) = 0.3
        _FarColorStart ("Distant Water Start", Float) = 20
        _FarColorEnd ("Distant Water End", Float) = 100

        [Header(Intersection Foam)]
        _FoamColor ("Foam Color", Color) = (0.93, 1, 0.97, 1)
        _FoamWidth ("Foam Width", Range(0.001, 2)) = 0.25
        _FoamOpacity ("Foam Opacity", Range(0, 1)) = 0.95
        _FoamSoftness ("Foam Edge Softness", Range(0.01, 1)) = 0.65
        _FoamNoiseScale ("Foam Noise Scale", Range(0.1, 30)) = 7
        _FoamNoiseStrength ("Foam Edge Variation", Range(0, 1)) = 0.4
        _FoamSpeed ("Foam Animation Speed", Range(0, 5)) = 0.5
        _FoamOuterWidth ("Foam Broken Edge Width", Range(0, 2)) = 0.3
        _FoamOuterStrength ("Foam Broken Edge Strength", Range(0, 1)) = 0.55

        [Header(Rim Lighting)]
        _RimColor ("Rim Color", Color) = (0.55, 0.98, 0.93, 1)
        _RimStrength ("Rim Strength", Range(0, 1)) = 0.08
        _RimPower ("Rim Power", Range(0.5, 12)) = 4
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForwardOnly" }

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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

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
                float baseWaterHeight : TEXCOORD4;
            };

            TEXTURE2D(_LowTex);
            SAMPLER(sampler_LowTex);
            TEXTURE2D(_MidTex);
            SAMPLER(sampler_MidTex);
            TEXTURE2D(_HighTex);
            SAMPLER(sampler_HighTex);
            TEXTURE2D(_RefractionNormal);
            SAMPLER(sampler_RefractionNormal);

            CBUFFER_START(UnityPerMaterial)
                float _GPUWaveEnabled;
                float _GPUWaveFastNormals;
                float4 _GPUWaveParams;
                float4 _GPUWaveCenter;
                float4 _GPUWavePrimary;
                float4 _GPUWaveSecondary;
                float4 _GPUWaveDetail;
                float4 _GPUWaveGrid;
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
                half4 _SurfaceLineColor;
                float _SurfaceLineStrength;
                float _SurfacePatternScale;
                float _SurfacePatternSpeed;
                float _RefractionScale;
                float _RefractionSpeed;
                float _RefractionNormalStrength;
                float _RefractionStrength;
                float _RefractionBlend;
                float _VisibilityStart;
                float _VisibilityEnd;
                half4 _SunGlintColor;
                float _SunGlintStrength;
                float _SunGlintSharpness;
                half4 _ShallowColor;
                float _ShallowStrength;
                float _ShallowDepthStart;
                float _ShallowDepthEnd;
                float4 _IslandCenter;
                float _IslandRadius;
                float _IslandFade;
                float _IslandShallowStrength;
                half4 _FarColor;
                float _FarColorStrength;
                float _FarColorStart;
                float _FarColorEnd;
                half4 _FoamColor;
                float _FoamWidth;
                float _FoamOpacity;
                float _FoamSoftness;
                float _FoamNoiseScale;
                float _FoamNoiseStrength;
                float _FoamSpeed;
                float _FoamOuterWidth;
                float _FoamOuterStrength;
                half4 _RimColor;
                float _RimStrength;
                float _RimPower;
            CBUFFER_END

            // samme bølgefunktion som planegen bruger til højdemålinger på cpu'en
            float GetGPUWaveHeight(float2 position)
            {
                float2 relative = position - _GPUWaveCenter.xy;
                float distortion = sin(relative.x * 0.17 + relative.y * 0.11) * _GPUWaveParams.z;
                distortion += sin(relative.x * 0.09 - relative.y * 0.23) * _GPUWaveParams.z * 0.5;
                float radialDistance = length(relative) + distortion;

                float primaryPosition = lerp(dot(position, _GPUWavePrimary.xy), -radialDistance, _GPUWaveParams.y);
                float secondaryPosition = lerp(dot(position, _GPUWaveSecondary.xy), -radialDistance, _GPUWaveParams.y);
                float detailPosition = lerp(dot(position, _GPUWaveDetail.xy), -radialDistance, _GPUWaveParams.y);
                float time = _GPUWaveParams.w;

                float primary = sin(primaryPosition * _GPUWavePrimary.z - time);
                float secondary = sin(secondaryPosition * _GPUWaveSecondary.z - time * 1.3 + 1.7);
                float detail = sin(detailPosition * _GPUWaveDetail.z - time * 1.8 + 2.3);
                float totalStrength = _GPUWavePrimary.w + _GPUWaveSecondary.w + _GPUWaveDetail.w;

                if (totalStrength <= 0.0)
                    return 0.0;

                float combined = primary * _GPUWavePrimary.w + secondary * _GPUWaveSecondary.w + detail * _GPUWaveDetail.w;
                return combined / totalStrength * _GPUWaveParams.x;
            }

            // beregner kanten mellem to punkter på det deformerede mesh
            float3 GPUWaveEdge(float3 baseWS, float centerHeight, float3 offsetOS, float3 localUp)
            {
                float3 offsetWS = mul((float3x3)GetObjectToWorldMatrix(), offsetOS);
                float height = GetGPUWaveHeight((baseWS + offsetWS).xz);
                return offsetOS + localUp * (height - centerHeight);
            }

            // genskaber normalerne ud fra trekanterne omkring hvert punkt
            // bruger samme trekantmønster og afstand mellem punkter som det gamle mesh
            float3 GetGPUWaveNormal(float3 positionOS, float3 baseWS, float centerHeight)
            {
                float dx = _GPUWaveGrid.x;
                float dz = _GPUWaveGrid.y;
                float3 localUp = mul((float3x3)GetWorldToObjectMatrix(), float3(0, 1, 0));

                float3 n = GPUWaveEdge(baseWS, centerHeight, float3(0, 0, dz), localUp);
                float3 ne = GPUWaveEdge(baseWS, centerHeight, float3(dx, 0, dz), localUp);
                float3 e = GPUWaveEdge(baseWS, centerHeight, float3(dx, 0, 0), localUp);
                float3 s = GPUWaveEdge(baseWS, centerHeight, float3(0, 0, -dz), localUp);
                float3 sw = GPUWaveEdge(baseWS, centerHeight, float3(-dx, 0, -dz), localUp);
                float3 w = GPUWaveEdge(baseWS, centerHeight, float3(-dx, 0, 0), localUp);

                // ved kanten tæller kun de trekanter der faktisk findes
                bool hasN = positionOS.z < _GPUWaveGrid.w - dz * 0.5;
                bool hasS = positionOS.z > -_GPUWaveGrid.w + dz * 0.5;
                bool hasE = positionOS.x < _GPUWaveGrid.z - dx * 0.5;
                bool hasW = positionOS.x > -_GPUWaveGrid.z + dx * 0.5;
                float3 normalOS = float3(0, 0, 0);

                if (hasN && hasE) normalOS += cross(n, ne) + cross(ne, e);
                if (hasE && hasS) normalOS += cross(e, s);
                if (hasS && hasW) normalOS += cross(s, sw) + cross(sw, w);
                if (hasW && hasN) normalOS += cross(w, n);

                if (dot(normalOS, normalOS) <= 1e-20)
                    return TransformObjectToWorldNormal(float3(0, 1, 0));

                return TransformObjectToWorldNormal(normalize(normalOS));
            }

            // beregner både højden og bølgens hældning uden at måle nabopunkter
            float3 GetGPUWaveHeightAndGradient(float2 position)
            {
                float2 relative = position - _GPUWaveCenter.xy;
                float2 a = float2(0.17, 0.11);
                float2 b = float2(0.09, -0.23);
                float angleA = dot(relative, a);
                float angleB = dot(relative, b);
                float sinA, cosA, sinB, cosB;
                sincos(angleA, sinA, cosA);
                sincos(angleB, sinB, cosB);
                float radius = length(relative);
                float radialDistance = radius + (sinA + sinB * 0.5) * _GPUWaveParams.z;

                // hældningen af afstanden er retningen væk fra midten
                // ved selve midten bruger vi nul så vi undgår division med nul
                float2 radialGradient = relative / max(radius, 0.00001);
                radialGradient += (cosA * a + cosB * b * 0.5) * _GPUWaveParams.z;

                float inward = _GPUWaveParams.y;
                float time = _GPUWaveParams.w;
                float phase1 = lerp(dot(position, _GPUWavePrimary.xy), -radialDistance, inward) * _GPUWavePrimary.z - time;
                float phase2 = lerp(dot(position, _GPUWaveSecondary.xy), -radialDistance, inward) * _GPUWaveSecondary.z - time * 1.3 + 1.7;
                float phase3 = lerp(dot(position, _GPUWaveDetail.xy), -radialDistance, inward) * _GPUWaveDetail.z - time * 1.8 + 2.3;
                float s1, c1, s2, c2, s3, c3;
                sincos(phase1, s1, c1);
                sincos(phase2, s2, c2);
                sincos(phase3, s3, c3);

                float totalStrength = _GPUWavePrimary.w + _GPUWaveSecondary.w + _GPUWaveDetail.w;
                if (totalStrength <= 0.0)
                    return float3(0, 0, 0);

                float scale = _GPUWaveParams.x / totalStrength;
                float height = (s1 * _GPUWavePrimary.w + s2 * _GPUWaveSecondary.w + s3 * _GPUWaveDetail.w) * scale;

                // cosinus fortæller hvor hurtigt sinus ændrer sig i hver retning
                float2 gradient = c1 * _GPUWavePrimary.w * _GPUWavePrimary.z * lerp(_GPUWavePrimary.xy, -radialGradient, inward);
                gradient += c2 * _GPUWaveSecondary.w * _GPUWaveSecondary.z * lerp(_GPUWaveSecondary.xy, -radialGradient, inward);
                gradient += c3 * _GPUWaveDetail.w * _GPUWaveDetail.z * lerp(_GPUWaveDetail.xy, -radialGradient, inward);
                return float3(height, gradient * scale);
            }

            // omregner hældningen til en normal som bruges af den eksisterende belysning
            float3 GetAnalyticWaveNormal(float2 gradient)
            {
                float3 localUp = mul((float3x3)GetWorldToObjectMatrix(), float3(0, 1, 0));
                float3 worldX = mul((float3x3)GetObjectToWorldMatrix(), float3(1, 0, 0));
                float3 worldZ = mul((float3x3)GetObjectToWorldMatrix(), float3(0, 0, 1));
                float3 tangentX = float3(1, 0, 0) + localUp * dot(gradient, worldX.xz);
                float3 tangentZ = float3(0, 0, 1) + localUp * dot(gradient, worldZ.xz);
                float3 normalOS = cross(tangentZ, tangentX);
                return TransformObjectToWorldNormal(normalize(normalOS));
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;

                OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.baseWaterHeight = OUT.positionWS.y;

                // flytter vandets punkter på gpu'en i stedet for på cpu'en
                if (_GPUWaveEnabled > 0.5)
                {
                    if (_GPUWaveFastNormals > 0.5)
                    {
                        float3 wave = GetGPUWaveHeightAndGradient(OUT.positionWS.xz);
                        OUT.normalWS = GetAnalyticWaveNormal(wave.yz);
                        OUT.positionWS.y += wave.x;
                    }
                    else
                    {
                        float height = GetGPUWaveHeight(OUT.positionWS.xz);
                        OUT.normalWS = GetGPUWaveNormal(IN.positionOS.xyz, OUT.positionWS, height);
                        OUT.positionWS.y += height;
                    }
                }

                OUT.positionCS = TransformWorldToHClip(OUT.positionWS);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                OUT.screenPos = ComputeScreenPos(OUT.positionCS);

                return OUT;
            }

            float HasOpaqueGeometry(float rawDepth)
            {
                // fjerner skyboxen fra refraction
                #if UNITY_REVERSED_Z
                    return step(0.0001, rawDepth);
                #else
                    return 1.0 - step(0.9999, rawDepth);
                #endif
            }

            float3 GetSceneWorldPosition(float2 screenUV, float rawDepth)
            {
                // genskaber verdenspositionen ud fra kameraets depth texture
                float ndcDepth = rawDepth;

                #if !UNITY_REVERSED_Z
                    ndcDepth = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, rawDepth);
                #endif

                return ComputeWorldSpacePosition(
                    screenUV,
                    ndcDepth,
                    UNITY_MATRIX_I_VP
                );
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // beregner den præcise bølgehøjde pr. pixel, uafhængigt af mesh-opløsningen
                // bruges kun til farveovergange og konturer, ikke til vandets geometri
                float y = IN.positionWS.y;
                if (_GPUWaveEnabled > 0.5)
                    y = IN.baseWaterHeight + GetGPUWaveHeight(IN.positionWS.xz);
                float2 uv = IN.positionWS.xz * _TextureTiling;

                half3 low = SAMPLE_TEXTURE2D(_LowTex, sampler_LowTex, uv).rgb * _LowColor.rgb;
                half3 mid = SAMPLE_TEXTURE2D(_MidTex, sampler_MidTex, uv).rgb * _MidColor.rgb;
                half3 high = SAMPLE_TEXTURE2D(_HighTex, sampler_HighTex, uv).rgb * _HighColor.rgb;

                float lowBlend = smoothstep(_LowBlendStart, max(_LowBlendEnd, _LowBlendStart + 0.0001), y);
                float highBlend = smoothstep(_HighBlendStart, max(_HighBlendEnd, _HighBlendStart + 0.0001), y);

                half3 waterColor = lerp(lerp(low, mid, lowBlend), high, highBlend);

                // to normal maps bevæger sig i forskellige retninger
                float2 normalUV = IN.positionWS.xz * _RefractionScale;
                float scrollTime = _Time.y * _RefractionSpeed;

                float2 uvA = normalUV + float2(scrollTime, scrollTime * 0.37);
                float2 uvB = normalUV * 0.83 + float2(-scrollTime * 0.73, scrollTime * 0.52);

                float3 normalA = UnpackNormal(SAMPLE_TEXTURE2D(_RefractionNormal, sampler_RefractionNormal, uvA));
                float3 normalB = UnpackNormal(SAMPLE_TEXTURE2D(_RefractionNormal, sampler_RefractionNormal, uvB));

                float2 ripple = (normalA.xy + normalB.xy) * 0.5;

                float3 flatNormalWS = normalize(TransformObjectToWorldNormal(float3(0, 1, 0)));
                float3 meshNormalWS = normalize(IN.normalWS);

                // grundbelysningen bruger kun mesh-normalen
                float3 baseNormalWS = normalize(
                    flatNormalWS + (meshNormalWS - flatNormalWS) * _WaveNormalStrength
                );

                // normal maps påvirker refraction og solglimt
                float3 normalWS = normalize(
                    baseNormalWS + float3(ripple.x, 0.0, ripple.y) * _RefractionNormalStrength
                );

                float3 viewWS = normalize(GetWorldSpaceViewDir(IN.positionWS));

                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    float4 shadowCoord = ComputeScreenPos(IN.positionCS);
                #else
                    float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                #endif

                Light mainLight = GetMainLight(shadowCoord);

                float NdotL = saturate(dot(baseNormalWS, normalize(mainLight.direction)));
                float lighting = NdotL * lerp(1.0, mainLight.shadowAttenuation, _ShadowInfluence);

                float midMask = smoothstep(
                    _DarkThreshold - _BandFeather,
                    _DarkThreshold + _BandFeather,
                    lighting
                );

                float brightMask = smoothstep(
                    _BrightThreshold - _BandFeather,
                    _BrightThreshold + _BandFeather,
                    lighting
                );

                half3 toonTint = lerp(_DarkShade.rgb, _MidShade.rgb, midMask);
                toonTint = lerp(toonTint, _BrightShade.rgb, brightMask);

                half3 color = waterColor * lerp(
                    half3(1, 1, 1),
                    toonTint,
                    _ToonStrength
                );

                // highlights bruger de animerede normal maps
                float3 halfwayWS = normalize(normalize(mainLight.direction) + viewWS);

                float spec = pow(
                    saturate(dot(normalWS, halfwayWS)),
                    _HighlightPower
                );

                float glint = smoothstep(
                    _HighlightThreshold,
                    min(1.0, _HighlightThreshold + _HighlightSoftness),
                    spec
                );

                color += _HighlightColor.rgb
                    * glint
                    * _HighlightStrength
                    * mainLight.shadowAttenuation;

                float rim = pow(
                    1.0 - saturate(dot(baseNormalWS, viewWS)),
                    _RimPower
                );

                color += _RimColor.rgb * rim * _RimStrength;

                // bølgehøjde-konturer
                float halfWidth = max(_WaveOutlineWidth * 0.5, 0.0001);
                float antialias = max(fwidth(y), 0.00001) * 1.25;

                float lowLine = 1.0 - smoothstep(
                    halfWidth,
                    halfWidth + antialias,
                    abs(y - _LowOutlineHeight)
                );

                float highLine = 1.0 - smoothstep(
                    halfWidth,
                    halfWidth + antialias,
                    abs(y - _HighOutlineHeight)
                );

                float outlineMask = saturate(
                    max(
                        lowLine * _LowOutlineStrength,
                        highLine * _HighOutlineStrength
                    )
                ) * _WaveOutlineOpacity;

                color = lerp(color, _WaveOutlineColor.rgb, outlineMask);

                // animerede overfladestriber
                float2 p = IN.positionWS.xz * _SurfacePatternScale;

                float waveA = sin(
                    (p.x * 0.84 + p.y * 0.45) * 6.283185
                    - _Time.y * _SurfacePatternSpeed
                );

                float waveB = sin(
                    (p.x * -0.35 + p.y * 0.92) * 7.9
                    + _Time.y * _SurfacePatternSpeed * 0.65
                );

                float waveC = sin(
                    (p.x * 0.25 + p.y * 0.96) * 4.2
                    - _Time.y * _SurfacePatternSpeed * 0.42
                );

                float crestA = smoothstep(0.82, 0.98, waveA)
                    * smoothstep(-0.1, 0.55, waveB);

                float crestB = smoothstep(0.9, 0.99, waveC)
                    * (1.0 - smoothstep(0.1, 0.7, waveB));

                float surfacePattern = saturate(crestA + crestB * 0.4);

                color = lerp(
                    color,
                    _SurfaceLineColor.rgb,
                    surfacePattern * _SurfaceLineStrength
                );

                // læser scenens dybde bag vandet
                float2 screenUV = IN.screenPos.xy / IN.screenPos.w;

                float rawSceneDepth = SampleSceneDepth(screenUV);
                float sceneEyeDepth = LinearEyeDepth(rawSceneDepth, _ZBufferParams);
                float waterEyeDepth = IN.screenPos.w;

                float depthGap = sceneEyeDepth - waterEyeDepth;
                float validDepth = step(0.001, depthGap);
                float hasGeometry = HasOpaqueGeometry(rawSceneDepth);

                // lavt vand får lysere farve
                float shallowDepth = 1.0 - smoothstep(
                    _ShallowDepthStart,
                    max(_ShallowDepthEnd, _ShallowDepthStart + 0.001),
                    max(0.0, depthGap)
                );

                shallowDepth *= validDepth * hasGeometry * _ShallowStrength;

                float islandDistance = distance(
                    IN.positionWS.xz,
                    _IslandCenter.xz
                );

                float islandShallow = 1.0 - smoothstep(
                    _IslandRadius,
                    _IslandRadius + max(0.001, _IslandFade),
                    islandDistance
                );

                float shallowMask = saturate(
                    max(
                        shallowDepth,
                        islandShallow * _IslandShallowStrength
                    )
                );

                color = lerp(color, _ShallowColor.rgb, shallowMask);

                // forvrænger screen uv med normal maps
                float2 distortedUV = saturate(
                    screenUV + ripple * _RefractionStrength
                );

                float rawDistortedDepth = SampleSceneDepth(distortedUV);
                float distortedDepth = LinearEyeDepth(rawDistortedDepth, _ZBufferParams);

                float distortedHasGeometry = HasOpaqueGeometry(rawDistortedDepth);

                // reducerer distortion hvis den rammer objekter foran vandet
                float distortionSafety = smoothstep(
                    0.0,
                    0.3,
                    distortedDepth - waterEyeDepth
                );

                distortionSafety *= distortedHasGeometry;

                float2 finalUV = lerp(
                    screenUV,
                    distortedUV,
                    distortionSafety
                );

                // læser dybden ved den faktiske refracted uv
                float finalRawDepth = SampleSceneDepth(finalUV);
                float finalEyeDepth = LinearEyeDepth(finalRawDepth, _ZBufferParams);

                float finalHasGeometry = HasOpaqueGeometry(finalRawDepth);
                float finalValidDepth = step(
                    0.001,
                    finalEyeDepth - waterEyeDepth
                );

                half3 refractedScene = SampleSceneColor(finalUV);

                // beregner hvor langt objektet er under vandets y-position
                float verticalDepth = 0.0;

                if (finalHasGeometry > 0.5 && finalValidDepth > 0.5)
                {
                    float3 underwaterWorldPos = GetSceneWorldPosition(
                        finalUV,
                        finalRawDepth
                    );

                    verticalDepth = max(
                        0.0,
                        IN.positionWS.y - underwaterWorldPos.y
                    );
                }

                // objekter fades ud baseret på lodret dybde
                float visibility = 1.0 - smoothstep(
                    _VisibilityStart,
                    max(_VisibilityEnd, _VisibilityStart + 0.001),
                    verticalDepth
                );

                // refraction vises kun hvor der faktisk er geometri under vandet
                float refractionVisibility = _RefractionBlend
                    * visibility
                    * hasGeometry
                    * validDepth
                    * finalHasGeometry
                    * finalValidDepth;

                color = lerp(
                    color,
                    refractedScene,
                    saturate(refractionVisibility)
                );

                // solglimt bruger normal maps uden at mørkne vandet
                float sunSpec = pow(
                    saturate(dot(normalWS, halfwayWS)),
                    _SunGlintSharpness
                );

                color += _SunGlintColor.rgb
                    * sunSpec
                    * _SunGlintStrength
                    * mainLight.shadowAttenuation;

                // mørkere havfarve længere væk
                float cameraDistance = distance(
                    IN.positionWS.xz,
                    _WorldSpaceCameraPos.xz
                );

                float farMask = smoothstep(
                    _FarColorStart,
                    max(_FarColorEnd, _FarColorStart + 0.001),
                    cameraDistance
                );

                color = lerp(
                    color,
                    _FarColor.rgb,
                    farMask * _FarColorStrength
                );

                // skum omkring opake objekter der skærer vandet
                float2 noiseUV = IN.positionWS.xz * _FoamNoiseScale;
                float noiseTime = _Time.y * _FoamSpeed;

                float noise = 0.5
                    + 0.25 * sin(
                        noiseUV.x + noiseTime + sin(noiseUV.y * 0.83)
                    )
                    + 0.25 * sin(
                        noiseUV.y * 1.27 - noiseTime * 0.7
                        + sin(noiseUV.x * 0.73)
                    );

                float foamWidth = max(
                    0.001,
                    _FoamWidth * (
                        1.0 + (noise * 2.0 - 1.0) * _FoamNoiseStrength
                    )
                );

                float foamStart = foamWidth * (1.0 - _FoamSoftness);

                float foamCore = 1.0 - smoothstep(
                    foamStart,
                    foamWidth,
                    depthGap
                );

                float foamOuter = smoothstep(
                    foamWidth * 0.7,
                    foamWidth,
                    depthGap
                );

                foamOuter *= 1.0 - smoothstep(
                    foamWidth,
                    foamWidth + max(0.001, _FoamOuterWidth),
                    depthGap
                );

                foamOuter *= smoothstep(
                    0.58,
                    0.82,
                    noise
                ) * _FoamOuterStrength;

                float foamMask = saturate(foamCore + foamOuter)
                    * validDepth
                    * hasGeometry
                    * _FoamOpacity;

                color = lerp(
                    color,
                    _FoamColor.rgb,
                    foamMask
                );

                color = MixFog(color, IN.fogFactor);

                return half4(color, 1);
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
