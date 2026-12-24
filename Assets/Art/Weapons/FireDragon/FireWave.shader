// The Fire Dragon's wave: a crescent of flame that bulges toward the flight direction (+X of the sprite),
// with tongues licking backwards. Flat colours and a dark outline, like the characters.
Shader "Game/Weapon/FireWave"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite (only its quad is used)", 2D) = "white" {}
        _Outline ("Outline", Color) = (0.102, 0.024, 0.071, 1)
        _Deep ("Deep red", Color) = (0.72, 0.16, 0.10, 1)
        _Mid ("Orange", Color) = (0.95, 0.42, 0.10, 1)
        _Hot ("Amber", Color) = (1, 0.71, 0.18, 1)
        _Core ("Cream", Color) = (1, 0.93, 0.72, 1)
        _Speed ("Flicker speed", Float) = 9
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _Outline;
                half4 _Deep;
                half4 _Mid;
                half4 _Hot;
                half4 _Core;
                float _Speed;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            // A hard edge one pixel wide: flat colours without gradients.
            float Edge(float threshold, float value)
            {
                return saturate((value - threshold) / max(fwidth(value), 0.0001) + 0.5);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2.0 - 1.0;
                float t = _Time.y * _Speed;

                // The front bulges forward; the flame gets thinner toward the tips.
                float taper = 1.0 - p.y * p.y;
                float front = 0.92 - 1.05 * p.y * p.y;
                float tongues = 0.55 + 0.30 * abs(sin(p.y * 6.5 + t)) + 0.15 * sin(p.y * 15.0 - t * 1.6);
                float thickness = max(taper, 0.001) * (0.55 + 0.95 * tongues);

                // 0 at the front edge, 1 at the end of the tongue.
                float d = (front - p.x) / thickness;
                float shape = Edge(0.0, d) * Edge(0.0, 1.0 - d) * Edge(0.04, taper);

                half3 color = _Outline.rgb;
                color = lerp(color, _Hot.rgb, Edge(0.07, d));
                color = lerp(color, _Core.rgb, Edge(0.15, d));
                color = lerp(color, _Hot.rgb, Edge(0.30, d));
                color = lerp(color, _Mid.rgb, Edge(0.50, d));
                color = lerp(color, _Deep.rgb, Edge(0.74, d));
                color = lerp(color, _Outline.rgb, Edge(0.91, d));
                color = lerp(_Outline.rgb, color, Edge(0.14, taper));
                return half4(color, shape);
            }
            ENDHLSL
        }
    }
}
