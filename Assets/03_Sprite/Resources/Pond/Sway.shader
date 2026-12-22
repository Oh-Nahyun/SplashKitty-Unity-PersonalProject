Shader "SplashKitty/Sway"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _CellMin ("Cell UV Min", Vector) = (0, 0, 0, 0)
        _CellSize ("Cell UV Size", Vector) = (1, 1, 0, 0)
        _Anchor ("Still Line (cell uv y)", Float) = 1
        _Reach ("Distance To Full Sway (cell uv)", Float) = 1
        _Amplitude ("Sway Width (cell uv x)", Float) = 0.02
        _Speed ("Sway Speed", Float) = 1.2
        _Wave ("Wave Along Height", Float) = 3
        _Phase ("Phase", Float) = 0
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

            sampler2D _MainTex;
            float4 _CellMin;
            float4 _CellSize;
            float _Anchor;
            float _Reach;
            float _Amplitude;
            float _Speed;
            float _Wave;
            float _Phase;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            v2f Vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            // 고정선(밑동, 가지)에서 멀어질수록 크게 좌우로 흔들림. 높이를 따라 물결처럼 번짐
            fixed4 Frag(v2f i) : SV_Target
            {
                float2 local = (i.uv - _CellMin.xy) / _CellSize.xy;
                float weight = saturate(abs(local.y - _Anchor) / _Reach);
                weight = weight * sqrt(weight);
                float t = _Time.y * _Speed + _Phase;
                float wave = sin(t - local.y * _Wave) * 0.75 + sin(t * 1.73 + local.y * _Wave * 0.6 + 1.3) * 0.25;
                local.x -= wave * _Amplitude * weight;
                if (local.x < 0 || local.x > 1) return 0;

                fixed4 col = tex2D(_MainTex, _CellMin.xy + local * _CellSize.xy) * i.color;
                col.rgb *= col.a;
                return col;
            }
            ENDCG
        }
    }
}
