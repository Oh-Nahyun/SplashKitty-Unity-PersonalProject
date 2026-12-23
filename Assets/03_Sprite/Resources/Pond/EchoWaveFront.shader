// 공명에서 고양이 앞으로 튀는 방울과 별
Shader "SplashKitty/EchoWaveFront"
{
    Properties
    {
        [PerRendererData] _MainTex ("Unused", 2D) = "white" {}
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
            #pragma target 3.0
            #include "EchoWave.cginc"

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 local : TEXCOORD0;
            };

            v2f Vert(float4 vertex : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.local = (mul(unity_ObjectToWorld, vertex).xy - _Origin.xy) / _Origin.z;
                return o;
            }

            float4 Frag(v2f i) : SV_Target
            {
                float4 result = 0;
                Particles(result, i.local, max(fwidth(i.local.x), 0.003) * 1.1);
                return result;
            }
            ENDCG
        }
    }
}
