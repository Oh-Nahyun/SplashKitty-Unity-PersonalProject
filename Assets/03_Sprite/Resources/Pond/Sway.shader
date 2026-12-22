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
        _Axis ("Still Line Axis (0 horizontal line, 1 vertical line)", Float) = 0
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
            float _Axis;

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

            // 고정선(밑동, 가지, 줄기)에서 멀어질수록 크게 흔들림. 멀어지는 방향을 따라 물결처럼 번짐
            // _Axis 0: 가로 고정선, 위아래로 멀어질수록 좌우로 흔들림 (갈대, 늘어진 버들 줄기)
            // _Axis 1: 세로 고정선, 옆으로 멀어질수록 위아래로 흔들림 (옆으로 뻗은 나뭇가지)
            fixed4 Frag(v2f i) : SV_Target
            {
                float2 local = (i.uv - _CellMin.xy) / _CellSize.xy;
                bool vertical = _Axis > 0.5;
                float along = vertical ? local.x : local.y;
                float weight = saturate(abs(along - _Anchor) / _Reach);
                weight = weight * sqrt(weight);
                float t = _Time.y * _Speed + _Phase;
                float wave = sin(t - along * _Wave) * 0.75 + sin(t * 1.73 + along * _Wave * 0.6 + 1.3) * 0.25;
                float shift = wave * _Amplitude * weight;
                if (vertical) local.y -= shift; else local.x -= shift;
                // 화면 위쪽 끝에 잘려 붙은 그림은 아래로 흔들려도 위에 틈이 생기지 않게 맨 윗줄로 채움
                if (vertical) local.y = min(local.y, 0.999);
                if (local.x < 0 || local.x > 1 || local.y < 0 || local.y > 1) return 0;

                fixed4 col = tex2D(_MainTex, _CellMin.xy + local * _CellSize.xy) * i.color;
                col.rgb *= col.a;
                return col;
            }
            ENDCG
        }
    }
}
