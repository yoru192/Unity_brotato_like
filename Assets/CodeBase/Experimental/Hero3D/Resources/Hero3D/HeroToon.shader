// Cel shading for the experimental 3D hero: two flat tones and a thick plum outline,
// so a 3D model reads like the flat, outlined 2D art (see docs/talon-art-brief.md).
// The 2D Renderer draws only "Universal2D" and "SRPDefaultUnlit" passes, a forward renderer
// draws "UniversalForward" and "SRPDefaultUnlit". The outline is the SRPDefaultUnlit pass.
Shader "Duskward/Hero3D/Toon"
{
    Properties
    {
        _BaseColor ("Color", Color) = (1,1,1,1)
        _BaseMap ("Texture", 2D) = "white" {}
        _ShadeColor ("Shadow multiplier", Color) = (0.62, 0.5, 0.66, 1)
        _ShadeThreshold ("Shadow threshold", Range(-1, 1)) = 0.05
        _ShadeSoftness ("Shadow edge softness", Range(0, 0.3)) = 0.015
        _LightDir ("Light direction (world)", Vector) = (-0.45, 0.75, -0.5, 0)
        _OutlineColor ("Outline color", Color) = (0.102, 0.024, 0.071, 1)
        _OutlineWidth ("Outline width (world units)", Float) = 0.05
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            float4 _BaseMap_ST;
            float4 _ShadeColor;
            float _ShadeThreshold;
            float _ShadeSoftness;
            float4 _LightDir;
            float4 _OutlineColor;
            float _OutlineWidth;
        CBUFFER_END

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        struct ToonAttributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
        };

        struct ToonVaryings
        {
            float4 positionCS : SV_POSITION;
            float2 uv : TEXCOORD0;
            float3 normalWS : TEXCOORD1;
        };

        ToonVaryings ToonVert(ToonAttributes input)
        {
            ToonVaryings output;
            output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
            output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
            output.normalWS = TransformObjectToWorldNormal(input.normalOS);
            return output;
        }

        half4 ToonFrag(ToonVaryings input) : SV_Target
        {
            half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
            float ndl = dot(normalize(input.normalWS), normalize(_LightDir.xyz));
            float lit = smoothstep(_ShadeThreshold - _ShadeSoftness, _ShadeThreshold + _ShadeSoftness, ndl);
            half3 color = albedo * lerp(_ShadeColor.rgb, half3(1, 1, 1), lit);
            return half4(color, 1);
        }
        ENDHLSL

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex OutlineVert
            #pragma fragment OutlineFrag

            struct OutlineAttributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            float4 OutlineVert(OutlineAttributes input) : SV_POSITION
            {
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                positionWS += normalWS * _OutlineWidth;
                return TransformWorldToHClip(positionWS);
            }

            half4 OutlineFrag() : SV_Target
            {
                return half4(_OutlineColor.rgb, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Toon2D"
            Tags { "LightMode" = "Universal2D" }
            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex ToonVert
            #pragma fragment ToonFrag
            ENDHLSL
        }

        Pass
        {
            Name "ToonForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex ToonVert
            #pragma fragment ToonFrag
            ENDHLSL
        }
    }
}
