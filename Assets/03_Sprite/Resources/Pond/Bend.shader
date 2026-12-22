Shader "SplashKitty/Bend"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Head ("Still Point (uv x, head side)", Float) = 0.92
        _Wave ("Wave Height At Tail (uv y)", Float) = 0.1
        _Length ("Wave Count Along Body (radians)", Float) = 9.5
        _Phase ("Wave Phase (radians)", Float) = 0
        _Turn ("Turn Bend At Tail (uv y)", Float) = 0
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
            float _Head;
            float _Wave;
            float _Length;
            float _Phase;
            float _Turn;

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

            // 머리(오른쪽)는 거의 그대로, 꼬리(왼쪽)로 갈수록 크게 휘는 물결. 물결은 머리에서 꼬리로 흘러감
            // 그림 전체가 한 장이라 꺾이는 마디 없이 몸 전체가 부드럽게 구부러짐
            // 그림 위아래에 휘는 폭만큼 빈 여백이 있어야 잘리지 않음
            fixed4 Frag(v2f i) : SV_Target
            {
                float along = saturate((_Head - i.uv.x) / _Head);
                float envelope = along * sqrt(along);
                float shift = _Wave * envelope * sin(_Phase - along * _Length) + _Turn * along * along;
                float2 uv = float2(i.uv.x, i.uv.y - shift);
                if (uv.y < 0 || uv.y > 1) return 0;

                fixed4 col = tex2D(_MainTex, uv) * i.color;
                col.rgb *= col.a;
                return col;
            }
            ENDCG
        }
    }
}
