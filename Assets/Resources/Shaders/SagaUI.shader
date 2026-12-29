Shader "Saga/Detail UI"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _DetailBias ("Detail bias", Float) = 0
        _StencilComp ("Stencil comparison", Float) = 8
        _Stencil ("Stencil reference", Float) = 0
        _StencilOp ("Stencil operation", Float) = 0
        _StencilWriteMask ("Stencil write mask", Float) = 255
        _StencilReadMask ("Stencil read mask", Float) = 255
        _ColorMask ("Color mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Clip alpha", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex DrawImage
            #pragma fragment SampleImage
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _DetailBias;
            half4 _Color;
            half4 _TextureSampleAdd;
            float4 _ClipRect;
            float _UIMaskSoftnessX, _UIMaskSoftnessY;

            struct ImageVertex
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 tint : COLOR;
                #ifdef UNITY_UI_CLIP_RECT
                    float4 mask : TEXCOORD1;
                #endif
            };

            ImageVertex DrawImage(appdata_full vertex)
            {
                ImageVertex result;
                result.position = UnityObjectToClipPos(vertex.vertex);
                result.uv = vertex.texcoord.xy;
                result.tint = vertex.color * _Color;
                #ifdef UNITY_UI_CLIP_RECT
                    float4 bounds = clamp(_ClipRect, -2e10, 2e10);
                    float2 pixel = result.position.w / abs(mul((float2x2)UNITY_MATRIX_P, _ScreenParams.xy));
                    float2 softness = float2(_UIMaskSoftnessX, _UIMaskSoftnessY);
                    result.mask.xy = vertex.vertex.xy * 2 - bounds.xy - bounds.zw;
                    result.mask.zw = rcp(softness + abs(pixel) * 4);
                #endif
                return result;
            }

            half4 SampleImage(ImageVertex input) : SV_Target
            {
                half4 pixel = tex2Dbias(_MainTex, float4(input.uv, 0, _DetailBias));
                half4 color = (pixel + _TextureSampleAdd) * input.tint;
                #ifdef UNITY_UI_CLIP_RECT
                    float2 inside = _ClipRect.zw - _ClipRect.xy - abs(input.mask.xy);
                    half2 coverage = saturate(inside * input.mask.zw);
                    color.a *= coverage.x * coverage.y;
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                    clip(color.a - .001h);
                #endif
                color.rgb *= color.a;
                return color;
            }
            ENDCG
        }
    }
}
