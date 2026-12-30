// Shows the 3D hero's render texture in the 2D scene, like a sprite: transparent, no depth,
// sorted by its SortingGroup. The texture holds premultiplied colour (opaque model over a
// fully transparent background), hence Blend One OneMinusSrcAlpha. _Ambient copies the arena's
// global 2D light so the hero darkens with the sprites around it.
Shader "Duskward/Hero3D/Canvas"
{
    Properties
    {
        _MainTex ("Render texture", 2D) = "black" {}
        _Ambient ("Ambient light", Color) = (1,1,1,1)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            float4 _Ambient;
        CBUFFER_END

        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);

        struct CanvasAttributes
        {
            float4 positionOS : POSITION;
            float2 uv : TEXCOORD0;
        };

        struct CanvasVaryings
        {
            float4 positionCS : SV_POSITION;
            float2 uv : TEXCOORD0;
        };

        CanvasVaryings CanvasVert(CanvasAttributes input)
        {
            CanvasVaryings output;
            output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
            output.uv = input.uv;
            return output;
        }

        half4 CanvasFrag(CanvasVaryings input) : SV_Target
        {
            half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
            c.rgb *= _Ambient.rgb;
            return c;
        }
        ENDHLSL

        Pass
        {
            Name "Canvas2D"
            Tags { "LightMode" = "Universal2D" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex CanvasVert
            #pragma fragment CanvasFrag
            ENDHLSL
        }

        Pass
        {
            Name "CanvasForward"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex CanvasVert
            #pragma fragment CanvasFrag
            ENDHLSL
        }
    }
}
