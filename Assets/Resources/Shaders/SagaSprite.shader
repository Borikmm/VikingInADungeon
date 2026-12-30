Shader "Saga/Detail Sprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _DetailBias ("Detail bias", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DrawSprite
            #pragma fragment SampleSprite
            #pragma multi_compile_instancing
            #pragma multi_compile_local _ FROZEN_DECK
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
            };
            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 tint : COLOR;
            };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _DetailBias;
            CBUFFER_END

            Varyings DrawSprite(Attributes vertex)
            {
                UNITY_SETUP_INSTANCE_ID(vertex);
                SetUpSpriteInstanceProperties();
                vertex.positionOS = UnityFlipSprite(vertex.positionOS, unity_SpriteProps.xy);
                Varyings result = CommonUnlitVertex(vertex);
                result.tint = vertex.color * _Color * unity_SpriteColor;
                return result;
            }

            half4 SampleSprite(Varyings input) : SV_Target
            {
                half4 surface = SAMPLE_TEXTURE2D_BIAS(_MainTex, sampler_MainTex, input.uv, _DetailBias);
                #if FROZEN_DECK
                    surface.rgb = lerp(surface.bgr, surface.rrr, half3(.28, .36, 0));
                #endif
                return input.tint * surface;
            }
            ENDHLSL
        }
    }
}
