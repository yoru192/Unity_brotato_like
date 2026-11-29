// Bat screech projectile: a few crescent arcs that open toward the flight direction (+X of the sprite)
// and keep running from the tail to the front, with a slight wobble, a bright core and soft edges.
// Unlit, additive. Put it on a SpriteRenderer with a full-rect quad sprite; the sprite colour tints it.
Shader "Game/Enemy/SonicWave"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite (only its quad is used)", 2D) = "white" {}
        [HDR] _EdgeColor ("Edge Color", Color) = (0.55, 0.3, 1, 1)
        [HDR] _CoreColor ("Core Color", Color) = (1, 0.9, 1, 1)
        _RingCount ("Ring Count", Range(1, 6)) = 3
        _RingWidth ("Ring Width", Range(0.05, 0.5)) = 0.22
        _Speed ("Ring Speed", Float) = 2.2
        _ArcAngle ("Arc Half Angle (deg)", Range(10, 90)) = 58
        _Wobble ("Wobble", Range(0, 0.1)) = 0.03
        _Intensity ("Intensity", Range(0, 4)) = 1.6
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
            "CanUseSpriteAtlas" = "True"
        }

        Blend SrcAlpha One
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
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _EdgeColor;
                half4 _CoreColor;
                float _RingCount;
                float _RingWidth;
                float _Speed;
                float _ArcAngle;
                float _Wobble;
                float _Intensity;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // -1..1 across the quad, +X = flight direction. The arcs are centred on the back edge.
                float2 p = input.uv * 2.0 - 1.0;
                float2 q = p - float2(-1.0, 0.0);
                float r = length(q);
                float theta = atan2(q.y, q.x);
                float time = _Time.y;

                r += sin(theta * 9.0 + time * 14.0) * _Wobble;

                // Rings move outward (forward) over time; distance 0..2 holds about _RingCount of them.
                float phase = frac(r * _RingCount * 0.5 - time * _Speed);
                float band = smoothstep(_RingWidth, 0.0, abs(phase - 0.5));
                float core = band * band * band * band;

                float halfAngle = radians(_ArcAngle);
                float arc = smoothstep(halfAngle, halfAngle * 0.55, abs(theta));

                float fadeIn = smoothstep(0.2, 0.65, r);
                float fadeOut = smoothstep(2.0, 1.55, r);
                float front = lerp(0.35, 1.0, saturate((r - 0.3) / 1.4));

                half alpha = band * arc * fadeIn * fadeOut * front * input.color.a;
                half3 color = lerp(_EdgeColor.rgb, _CoreColor.rgb, core) * _Intensity * input.color.rgb;
                return half4(color, saturate(alpha));
            }
            ENDHLSL
        }
    }
}
