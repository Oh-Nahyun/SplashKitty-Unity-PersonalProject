Shader "SplashKitty/WaterSurface"
{
    Properties
    {
        [PerRendererData] _MainTex ("Unused", 2D) = "white" {}
        _Tint ("Water Tint", Color) = (0.06, 0.52, 0.56, 0.24)
        _Highlight ("Caustic Highlight", Color) = (0.86, 1, 0.96, 0.22)
        _Scale ("Caustic Scale (per unit)", Float) = 0.3
        _Speed ("Caustic Speed", Float) = 0.35
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            fixed4 _Tint;
            fixed4 _Highlight;
            float _Scale;
            float _Speed;

            struct appdata
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 world : TEXCOORD0;
                fixed4 color : COLOR;
            };

            v2f Vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xy;
                o.color = v.color;
                return o;
            }

            // 물 밑 바닥에 일렁이는 빛 그물 (타일 반복되는 코스틱)
            float Caustic(float2 uv, float time)
            {
                const float tau = 6.28318530718;
                float2 p = fmod(uv * tau, tau) - 250.0;
                float2 i = p;
                float c = 1.0;
                const float intensity = 0.005;
                for (int n = 0; n < 4; n++)
                {
                    float t = time * (1.0 - 3.5 / (n + 1.0));
                    i = p + float2(cos(t - i.x) + sin(t + i.y), sin(t - i.y) + cos(t + i.x));
                    c += 1.0 / length(float2(p.x / (sin(i.x + t) / intensity), p.y / (cos(i.y + t) / intensity)));
                }
                c /= 4.0;
                c = 1.17 - pow(c, 1.4);
                return saturate(pow(abs(c), 8.0));
            }

            fixed4 Frag(v2f i) : SV_Target
            {
                float2 uv = frac(i.world * _Scale);
                float light = Caustic(uv, _Time.y * _Speed + 23.0);
                float tintAlpha = _Tint.a * i.color.a;
                float lightAlpha = light * _Highlight.a * i.color.a;
                // 미리 곱한 알파: 물빛으로 살짝 덮고 코스틱은 밝게 더한 뒤 지역 색으로 물들임
                fixed3 rgb = (_Tint.rgb * tintAlpha + _Highlight.rgb * lightAlpha) * i.color.rgb;
                return fixed4(rgb, tintAlpha);
            }
            ENDCG
        }
    }
}
