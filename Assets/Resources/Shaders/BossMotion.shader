Shader "Saga/BossMotion"
{
    Properties
    {
        _MainTex ("Sheet", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Draw
            #pragma fragment Shade
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Vertex { float3 pos : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Fragment { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            Fragment Draw(Vertex v)
            {
                Fragment o;
                o.pos = TransformObjectToHClip(v.pos);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }
            half4 Shade(Fragment input) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                c.a *= input.color.a;
                // R=0 retains the destination under additive fire, runes and eye glow.
                return half4(c.rgb * c.a, c.a * input.color.r);
            }
            ENDHLSL
        }
    }
}
