Shader "Duskward/ForestEvening"
{
    Properties
    {
        [PerRendererData] _MainTex("Clearing", 2D) = "white" {}
        _Mist("Mist", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_Mist); SAMPLER(sampler_Mist);
            struct Attributes { float3 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(v.vertex);
                o.uv = v.uv;
                return o;
            }

            // All light positions use the original plate's top-left pixel coordinates.
            float Lamp(float2 d, float phase, float t)
            {
                float r2 = dot(d,d);
                float flicker = .53 + .22*sin(t*5.2+phase) + .15*sin(t*8.3+phase*3)
                              + .08*sin(t*14.7+phase*2) + .09*sin(t*2.3+phase*4);
                return flicker*(.27*exp2(-r2/3400) + .5*exp2(-r2/370));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                float t = _Time.y;
                float3 col = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv).rgb;
                float2 p = float2(uv.x, 1-uv.y)*float2(1672,941);
                float2 edge = abs(uv*2-1);
                float rim = smoothstep(.60,1.10,max(edge.x,edge.y)+.16*min(edge.x,edge.y));
                float fog = SAMPLE_TEXTURE2D(_Mist,sampler_Mist,uv*float2(1.25,2.0)-float2(.022,.008)*t).r;
                float wisps = SAMPLE_TEXTURE2D(_Mist,sampler_Mist,uv*float2(1.9,4.8)+float2(-.041,.012)*t).r;
                float veil = rim*smoothstep(.34,.71,fog*.67+wisps*.33);
                col = lerp(col,float3(.285,.083,.38),veil*.39);
                float light = Lamp(p-float2(186,220),.5,t)+Lamp(p-float2(166,800),2.4,t)
                            + Lamp(p-float2(1254,101),3.7,t)+Lamp(p-float2(1510,735),5.1,t)
                            + Lamp(p-float2(1597,647),1.6,t);
                col += float3(1,.41,.047)*light;
                return half4(col,1);
            }
            ENDHLSL
        }
    }
}
