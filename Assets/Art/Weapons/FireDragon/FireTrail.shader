// Burning strip left by the Fire Dragon's wave: separate flat flames that flicker in place.
// _Length = strip length / strip width, _Strength 1..0 shrinks the flames as the strip burns out.
Shader "Game/Weapon/FireTrail"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite (only its quad is used)", 2D) = "white" {}
        _Outline ("Outline", Color) = (0.102, 0.024, 0.071, 1)
        _Deep ("Deep red", Color) = (0.72, 0.16, 0.10, 1)
        _Mid ("Orange", Color) = (0.95, 0.42, 0.10, 1)
        _Hot ("Amber", Color) = (1, 0.71, 0.18, 1)
        _Core ("Cream", Color) = (1, 0.93, 0.72, 1)
        _Speed ("Flicker speed", Float) = 5
        _Rows ("Flames across", Float) = 2
        _Length ("Length to width", Float) = 3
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
                half4 _Deep;
                half4 _Mid;
                half4 _Hot;
                half4 _Core;
                float _Speed;
                float _Rows;
                float _Length;
                float _Strength;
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

            float Hash(float2 cell)
            {
                return frac(sin(dot(cell, float2(127.1, 311.7))) * 43758.5453);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 grid = float2(input.uv.x * _Length, input.uv.y) * _Rows;
                float2 cell = floor(grid);
                float time = _Time.y * _Speed;

                // One flame per cell, bigger than the cell, so neighbours merge into one burning patch.
                // heat is 1 in the middle of a flame, 0 at its edge.
                float heat = -1.0;
                for (int x = -1; x <= 1; x++)
                {
                    for (int y = -1; y <= 1; y++)
                    {
                        float2 other = cell + float2(x, y);

                        // Only cells inside the strip, so the flames are not cut by its border.
                        if (other.y < 0.0 || other.y >= _Rows || other.x < 0.0 || other.x + 1.0 > _Length * _Rows)
                            continue;

                        float seed = Hash(other);
                        float2 q = grid - other - 0.5 - (float2(seed, frac(seed * 7.3)) - 0.5) * 0.45;
                        float angle = atan2(q.y, q.x);
                        float spikes = 0.88 + 0.07 * sin(angle * 3.0 + time * 0.6 + seed * 20.0)
                            + 0.05 * sin(angle * 7.0 - time + seed * 50.0);
                        float pulse = 0.88 + 0.12 * sin(time + seed * 40.0);
                        float size = 0.95 * spikes * pulse * (0.7 + 0.3 * frac(seed * 3.7)) * _Strength;
                        heat = max(heat, 1.0 - length(q) / max(size, 0.001));
                    }
                }

                // A wavy rim keeps the merged flames from being cut straight by the quad.
                float2 rim = min(grid, float2(_Length * _Rows, _Rows) - grid);
                float wave = 0.10 + 0.06 * sin(grid.x * 4.0 + time) + 0.04 * sin(grid.x * 9.0 + grid.y * 5.0 - time);
                heat = min(heat, (min(rim.x, rim.y) - wave) * 1.6);

                half3 color = _Outline.rgb;
                color = lerp(color, _Deep.rgb, Edge(0.14, heat));
                color = lerp(color, _Mid.rgb, Edge(0.36, heat));
                color = lerp(color, _Hot.rgb, Edge(0.66, heat));
                return half4(color, Edge(0.0, heat));
            }
            ENDHLSL
        }
    }
}
