Shader "ProjectAether/URP/AnimeCelLit"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base Map (Albedo)", 2D) = "white" {}
        [MainColor]   _BaseColor ("Base Tint", Color) = (1, 1, 1, 1)
        _ShadowColor ("Shadow Tint", Color) = (0.62, 0.58, 0.72, 1)
        _ShadowThreshold ("Cel Shadow Threshold", Range(-0.5, 0.8)) = 0.05
        _ShadowSmoothness ("Cel Shadow Feather", Range(0.001, 0.25)) = 0.04
        _RimColor ("Rim Light Color", Color) = (1, 0.96, 0.9, 1)
        _RimPower ("Rim Sharpness", Range(1.0, 12.0)) = 4.5
        _RimStrength ("Rim Strength", Range(0.0, 1.5)) = 0.45
        _OutlineColor ("Outline Color", Color) = (0.14, 0.11, 0.18, 1)
        _OutlineWidth ("Outline Width (World)", Range(0.0, 0.02)) = 0.004
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        // Pass 1: Mobile-friendly 2-Band Cel-Shading + Rim Light (SRP Batcher compatible)
        Pass
        {
            Name "AnimeCelForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4  _BaseColor;
                half4  _ShadowColor;
                half   _ShadowThreshold;
                half   _ShadowSmoothness;
                half4  _RimColor;
                half   _RimPower;
                half   _RimStrength;
                half4  _OutlineColor;
                float  _OutlineWidth;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv          : TEXCOORD0;
                float3 normalWS    : TEXCOORD1;
                float3 positionWS  : TEXCOORD2;
                float  fogFactor   : TEXCOORD3;
            };

            Varyings Vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionHCS = posInputs.positionCS;
                OUT.positionWS  = posInputs.positionWS;
                OUT.normalWS    = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv          = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.fogFactor   = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 Frag(Varyings IN) : SV_Target
            {
                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor;

                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                half3 normalWS = normalize(IN.normalWS);
                half ndotl = dot(normalWS, mainLight.direction) * mainLight.shadowAttenuation;

                // Crisp 2-band anime toon ramp (zero ddx/ddy for mobile tile-GPU safety)
                half litBand = smoothstep(
                    _ShadowThreshold - _ShadowSmoothness,
                    _ShadowThreshold + _ShadowSmoothness,
                    ndotl
                );

                half3 shaded = lerp(albedo.rgb * _ShadowColor.rgb, albedo.rgb * mainLight.color, litBand);

                // View-dependent Fresnel rim light weighted toward lit side
                half3 viewDirWS = GetWorldSpaceNormalizeViewDir(IN.positionWS);
                half rim = pow(saturate(1.0h - dot(normalWS, viewDirWS)), _RimPower) * _RimStrength * litBand;

                half3 finalRgb = shaded + rim * _RimColor.rgb;
                finalRgb = MixFog(finalRgb, IN.fogFactor);
                return half4(finalRgb, 1.0h);
            }
            ENDHLSL
        }

        // Pass 2: Inverted-Hull Anime Outline (disable on LOD2/LOD3 materials for mobile savings)
        Pass
        {
            Name "AnimeOutline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front

            HLSLPROGRAM
            #pragma vertex VertOutline
            #pragma fragment FragOutline
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4  _BaseColor;
                half4  _ShadowColor;
                half   _ShadowThreshold;
                half   _ShadowSmoothness;
                half4  _RimColor;
                half   _RimPower;
                half   _RimStrength;
                half4  _OutlineColor;
                float  _OutlineWidth;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float  fogFactor   : TEXCOORD0;
            };

            Varyings VertOutline(Attributes IN)
            {
                Varyings OUT;
                float3 extrudedOS = IN.positionOS.xyz + normalize(IN.normalOS) * _OutlineWidth;
                VertexPositionInputs posInputs = GetVertexPositionInputs(extrudedOS);
                OUT.positionHCS = posInputs.positionCS;
                OUT.fogFactor   = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 FragOutline(Varyings IN) : SV_Target
            {
                half3 rgb = MixFog(_OutlineColor.rgb, IN.fogFactor);
                return half4(rgb, 1.0h);
            }
            ENDHLSL
        }
    }
}
