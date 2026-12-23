Shader "SplashKitty/SunGlint"
{
    Properties
    {
        _Color ("Glint Color (alpha = strength)", Color) = (1, 0.93, 0.64, 0.56)
        _Tint ("Region Tint", Color) = (1, 1, 1, 1)
        _CellSize ("Cell Size (unit)", Vector) = (0.5, 0.19, 0, 0)
        _Density ("Glint Density", Range(0, 1)) = 0.23
        _Duration ("Glint Duration (sec)", Float) = 4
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
            #include "UnityCG.cginc"

            // 번진 빛이 사라지는 거리 (번짐 크기 배수)
            static const float HaloReach = 2.1;

            float4 _CellSize;
            fixed4 _Color;
            fixed4 _Tint;
            float _Density;
            float _Duration;

            struct appdata
            {
                // 빛 조각이 하나씩 자리 잡는 칸 번호
                float4 cell : POSITION;
                // 사각형 모서리 (-1 또는 1)
                float2 corner : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                // 빛 조각 중심에서 떨어진 거리 (유닛)
                float2 offset : TEXCOORD0;
                // 반너비, 반두께, 밝기, 모양 씨앗
                nointerpolation float4 shape : TEXCOORD1;
            };

            float Hash(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.zyx + 31.32);
                return frac((p.x + p.y) * p.z);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3 - 2 * f);
                float bottom = lerp(Hash(float3(i, 1)), Hash(float3(i + float2(1, 0), 1)), f.x);
                float top = lerp(Hash(float3(i + float2(0, 1), 1)), Hash(float3(i + 1, 1)), f.x);
                return lerp(bottom, top, f.y);
            }

            // 화면 중심이 0, 가장자리가 ±1인 좌표
            float2 ToView(float2 world)
            {
                return (world - _WorldSpaceCameraPos.xy) / unity_OrthoParams.xy;
            }

            // 햇빛이 연못을 비스듬히 가로지르는 길. 길 가운데일수록 빛이 자주 생김
            float PathDensity(float2 center)
            {
                float2 view = ToView(center);
                float offset = view.x + 0.12 + view.y * 0.55;
                float width = 0.27 + 0.1 * (Noise(center * 0.8) - 0.5);
                return exp(-offset * offset / (width * width)) * 1.05;
            }

            // 배경 붓결처럼 연못 둘레를 따라 기우는 각도 (rad)
            float FlowAngle(float2 center)
            {
                float2 view = ToView(center);
                return clamp(-0.95 * view.x * view.y, -0.5, 0.5);
            }

            // 끝이 가늘어지는 붓 자국 (q는 반너비, 반두께가 1인 좌표)
            float Stroke(float2 q, float pixel, float seed)
            {
                float wobble = (Noise(float2(q.x * 2.3 + seed * 17, q.y * 0.6 + seed * 5)) - 0.5) * 0.42;
                float profile = pow(saturate(1 - q.x * q.x), 0.75) * (1 + wobble);
                float inside = profile - abs(q.y + wobble * 0.35);
                return smoothstep(-pixel * 0.4, pixel * 1.6, inside) * step(abs(q.x), 1);
            }

            // 칸마다 다른 박자로 켜지고, 켜질 때마다 자리와 크기를 새로 뽑음. 꺼진 칸은 점으로 접어 그리지 않음
            v2f Vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);

                float2 id = v.cell.xy;
                float beat = _Time.y / (_Duration * (0.75 + 0.5 * Hash(float3(id, 4)))) + Hash(float3(id, 3));
                float turn = floor(beat);
                float t = frac(beat);
                float randomX = Hash(float3(id, turn + 11));
                float randomY = Hash(float3(id.yx + 7, turn + 23));
                float2 center = (id + 0.5 + (float2(randomX, randomY) - 0.5) * float2(0.9, 0.8)) * _CellSize.xy;
                if (Hash(float3(id + 13, turn + 37)) > PathDensity(center) * _Density) return o;

                float randomSize = Hash(float3(id.yx + 29, turn + 41));
                float big = randomSize * randomSize;
                float light = sin(t * UNITY_PI);
                // 천천히 밝아졌다 스러지고, 그사이 살짝만 일렁임
                light = saturate(light * light * (0.9 + 0.1 * sin(t * 9 + randomSize * 6)));

                float width = lerp(0.09, 0.32, big) * (0.45 + 0.55 * light);
                float thickness = lerp(0.017, 0.034, big) * (0.55 + 0.45 * light);
                float2 offset = v.corner * float2(width * 1.15, thickness * 3.2) * HaloReach;

                float angle = FlowAngle(center) + (randomX - 0.5) * 0.12;
                float s = sin(angle);
                float c = cos(angle);
                float2 local = offset + float2((t - 0.5) * 0.12, 0);
                float2 world = center + float2(c * local.x - s * local.y, s * local.x + c * local.y);

                o.pos = mul(UNITY_MATRIX_VP, float4(world, 0, 1));
                o.offset = offset;
                o.shape = float4(width, thickness, light, randomX);
                return o;
            }

            fixed4 Frag(v2f i) : SV_Target
            {
                float2 size = i.shape.xy;
                float light = i.shape.z;
                float pixel = 2 * unity_OrthoParams.y / _ScreenParams.y;
                float stroke = Stroke(i.offset / size, pixel / size.y, i.shape.w) * saturate(light * 1.6);
                float2 halo = i.offset / (size * float2(1.15, 3.2));

                float body = stroke * 0.88 * _Color.a;
                float glow = light * exp(-dot(halo, halo)) * 0.24 * _Color.a * (1 - body);
                // 미리 곱한 알파: 빛 조각은 흰빛이 돌게 덮고, 번진 빛은 밝게 더함
                float3 core = lerp(_Color.rgb, 1, 0.25 + 0.35 * stroke) * _Tint.rgb;
                return fixed4(core * body + _Color.rgb * _Tint.rgb * glow, body + glow * 0.35);
            }
            ENDCG
        }
    }
}
