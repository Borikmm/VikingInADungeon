Shader "Saga/Boss arena"
{
    Properties
    {
        [PerRendererData] _MainTex ("Background", 2D) = "white" {}
        _Ice ("Ice", Float) = 0
        _Phase ("Phase", Float) = 1
        _Entry ("Entry", Float) = 0
        _Victory ("Victory", Float) = 1000000
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Opaque" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Paint
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Ice, _Phase, _Entry, _Victory;

            float Motes(float2 p, float t, float speed)
            {
                float2 grid = p * float2(37, 18);
                grid.y += speed * t;
                float seed = frac(52.982 * frac(dot(floor(grid), float2(.06711, .00583))));
                float2 center = float2(.5 + .32 * sin(t * 1.6 + seed * 31), .2 + seed * .6);
                float2 d = frac(grid) - center;
                return smoothstep(.57, 1, seed) * (1 - smoothstep(.012, .073, length(d)));
            }

            half4 Paint(v2f_img input) : SV_Target
            {
                float t = max(0, _Time.y - _Entry);
                float win = smoothstep(0, 1.35, _Time.y - _Victory);
                float rage = step(2.5, _Phase) * (1 - win);
                float2 uv = input.uv;
                float2 p = float2(abs(uv.x - .5), uv.y);
                half3 col = tex2D(_MainTex, uv).rgb;
                if (_Ice > .5)
                {
                    float storm = Motes(uv + float2(t * (.008 + .04 * rage), 0), t, 1.1 + 3 * rage);
                    float mist = smoothstep(.26, .5, p.x) * (.5 + .5 * sin(uv.x * 23 + uv.y * 8 + t * .6));
                    float crack = saturate(1 - length((p - float2(0, .87)) * float2(9, 6)));
                    float flash = crack * (.18 + .09 * sin(t * 2) + step(1.5, _Phase) * .38);
                    col += half3(.39, .87, 1) * (flash + mist * .13 + storm * (.6 + rage * .4)) * (1 - win);
                }
                else
                {
                    float opening = 1 - smoothstep(0, .54, t) + win;
                    float arch = smoothstep(.78, .81, p.y) * (1 - smoothstep(.125, .13, p.x));
                    float gap = arch * (1 - smoothstep(.082 * opening, .082 * opening + .003, p.x));
                    col = lerp(col, half3(.018, .035, .04) + half3(.29, .11, .025) * pow(saturate(1 - p.x * 7), 4), gap);
                    float2 fire = (p - float2(.369, .215)) * float2(10, 5);
                    float glow = saturate(1 - dot(fire, fire)) * (.19 + .08 * sin(17*t) + .21 * rage + saturate(1 - t));
                    float sparks = Motes(uv, t, -2 - rage * 2) * saturate(1 - abs(fire.x)) * smoothstep(.2, .28, p.y);
                    float glint = saturate(1 - abs(frac(t * .37) * 1.6 - .3 - uv.x - uv.y * .24) * 20);
                    float brass = glint * col.r * smoothstep(.66, .84, p.y) * step(1.5, _Phase) * (1 - rage);
                    col += half3(1, .52, .12) * (glow + sparks * (.28 + rage) + brass);
                }
                return half4(col, 1);
            }
            ENDCG
        }
    }
}
