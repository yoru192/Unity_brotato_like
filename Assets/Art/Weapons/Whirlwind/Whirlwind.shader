// The Whirlwind's blades: crescents that chase each other around the hero, a second thinner ring inside.
// Flat colours and a dark outline, like the characters. _Strength 1..0 thins the blades as the storm ends.
Shader "Game/Weapon/Whirlwind"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite (only its quad is used)", 2D) = "white" {}
        _Outline ("Outline", Color) = (0.102, 0.05, 0.11, 1)
        _Shade ("Lavender", Color) = (0.56, 0.50, 0.74, 1)
        _Blade ("Steel", Color) = (0.87, 0.86, 0.95, 1)
        _Core ("Cream", Color) = (1, 0.95, 0.80, 1)
        _Speed ("Turns per second", Float) = 1.8
        _Strength ("Strength", Range(0, 1)) = 1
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
                half4 _Shade;
                half4 _Blade;
                half4 _Core;
                float _Speed;
                float _Strength;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            // A hard edge in the given units; the width is passed in, because the angle jumps at the seam.
            float Edge(float threshold, float value, float pixel)
            {
                return saturate((value - threshold) / max(pixel, 0.0001) + 0.5);
            }

            // One ring of crescents: the head leads, the tail gets thin and drifts inwards.
            half4 Ring(float r, float turn, float blades, float radius, float thickness, float pixel)
            {
                float u = frac(turn * blades);
                float head = sqrt(saturate((1.0 - u) / 0.12));
                float halfWidth = thickness * pow(u, 1.4) * head * _Strength;
                float middle = radius - 0.16 * (1.0 - u) * radius;

                // 1 in the middle of the blade, 0 at its edge.
                float side = (r - middle) / max(halfWidth, 0.0001);
                float edge = pixel / max(halfWidth, 0.0001);
                float d = 1.0 - abs(side);

                half3 color = _Outline.rgb;
                color = lerp(color, _Shade.rgb, Edge(0.24, d, edge));
                color = lerp(color, _Blade.rgb, Edge(0.24, d, edge) * Edge(-0.15, side, edge));
                color = lerp(color, _Core.rgb, Edge(0.24, d, edge) * Edge(0.35, side, edge));
                return half4(color, Edge(0.0, d, edge) * step(0.012, halfWidth));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2.0 - 1.0;
                float r = length(p);
                float pixel = fwidth(p.x);
                float turn = atan2(p.y, p.x) / 6.2831853;

                half4 outer = Ring(r, turn - _Time.y * _Speed, 3.0, 0.80, 0.20, pixel);
                half4 inner = Ring(r, turn - _Time.y * _Speed * 1.4 + 0.2, 2.0, 0.48, 0.10, pixel);
                half4 result = outer;
                result.rgb = lerp(inner.rgb, outer.rgb, outer.a);
                result.a = max(outer.a, inner.a);
                return result;
            }
            ENDHLSL
        }
    }
}
