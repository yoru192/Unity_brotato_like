// Where the Arrow Rain lands: a dashed ring and a faint disc that fills up until the first arrows hit.
// Cream, so it is not mistaken for an enemy's red or blue warning.
Shader "Game/Weapon/RainMark"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite (only its quad is used)", 2D) = "white" {}
        _Color ("Cream", Color) = (1, 0.90, 0.62, 1)
        _FillAlpha ("Disc alpha", Range(0, 1)) = 0.16
        _Dashes ("Dashes", Float) = 14
        _Speed ("Turns per second", Float) = 0.12
        _Progress ("Progress", Range(0, 1)) = 0.5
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
                half4 _Color;
                float _FillAlpha;
                float _Dashes;
                float _Speed;
                float _Progress;
                float _Strength;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            float Edge(float threshold, float value, float pixel)
            {
                return saturate((value - threshold) / max(pixel, 0.0001) + 0.5);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2.0 - 1.0;
                float r = length(p);
                float pixel = fwidth(p.x);

                float ring = Edge(0.93, r, pixel) * (1.0 - Edge(0.985, r, pixel));
                float turn = atan2(p.y, p.x) / 6.2831853 + _Time.y * _Speed;
                float dash = step(frac(turn * _Dashes), 0.62);
                float disc = 1.0 - Edge(0.93, r, pixel);
                float filled = 1.0 - Edge(0.93 * _Progress, r, pixel);

                float alpha = max(ring * dash * 0.85, disc * _FillAlpha * (0.45 + 0.55 * filled));
                return half4(_Color.rgb, alpha * _Strength);
            }
            ENDHLSL
        }
    }
}
