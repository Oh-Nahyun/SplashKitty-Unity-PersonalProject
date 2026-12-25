// 찰박한 자리에서 물 위로 퍼지는 물결, 부서진 거품, 물방울이 떨어진 자리의 작은 고리
Shader "SplashKitty/PawSplashSurface"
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

        // 이름을 붙여 찰박이 여럿이어도 화면은 프레임당 한 번만 읽음. 튀는 물(PawSplashAir)도 이 화면에서 물색을 얻음
        GrabPass { "_PawSplashWater" }

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "PawSplash.cginc"

            // 물방울 최대 수 (PawSplash.cs와 같음)
            #define DROP_COUNT 14

            sampler2D _PawSplashWater;
            // xy: 물방울이 떨어진 자리, z: 고리 반지름, w: 진하기
            float4 _Rings[DROP_COUNT];
            float _RingCount;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 local : TEXCOORD0;
                float4 grab : TEXCOORD1;
                // 물보라 하나 안에서는 어디나 같은 값. 픽셀마다 다시 계산하지 않도록 넘겨받음
                // x: 물결 반지름, y: 물결 세기, z: 물결 불투명도
                nointerpolation float3 wave : TEXCOORD2;
                // x: 거품 반지름, y: 굵기, z: 문턱, w: 거품이 보일 수 있는 굵기 배율
                nointerpolation float4 lace : TEXCOORD3;
                // x: 거품 진하기, y: 그물 구멍 크기
                nointerpolation float2 laceFade : TEXCOORD4;
                // 두 겹의 호. x: 반지름, y: 진하기, z: 굵기 배율
                nointerpolation float3 inner : TEXCOORD5;
                nointerpolation float3 outer : TEXCOORD6;
            };

            float3 ArcRing(float ring, float t)
            {
                float k = saturate((t - ring * 0.16) / 1.05);
                return float3((0.35 + 2.05 * (1 - pow(1 - k, 2.2))) * (1 - ring * 0.14),
                    smoothstep(0, 0.08, k) * (1 - smoothstep(0.45, 1, k)), 1 - 0.45 * k);
            }

            // 무늬가 가장 진해도 문턱을 넘지 못하는 띠의 높이
            float LaceLeast(float limit)
            {
                return min((limit - 0.18) / 1.3, (limit - 0.415) / 0.9);
            }

            v2f Vert(float4 vertex : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.local = (mul(unity_ObjectToWorld, vertex).xy - _Origin.xy) / _Origin.z;
                o.grab = ComputeGrabScreenPos(o.pos);

                float t = _Splash.x, amount = _Splash.y;
                float fade = 1 - smoothstep(0.5, 1.25, t);
                o.wave = float3(0.25 + 2.1 * (1 - exp(-2.3 * t)), fade, saturate(fade * 3) * smoothstep(0, 0.05, t));

                // 시간이 갈수록 문턱이 높아지고 그물 구멍이 커짐
                float limit = (0.42 + 0.5 * saturate(t * 1.15)) / lerp(1, amount, 0.6);
                o.lace = float4((0.3 + 1.05 * (1 - exp(-4.8 * t))) * lerp(1, amount, 0.5),
                    lerp(0.24, 0.36, saturate(t * 1.4)), limit, BandReach(LaceLeast(limit)));
                o.laceFade = float2(1 - smoothstep(0.55, 1.1, t), lerp(0.15, 0.75, saturate(t * 2)));

                o.outer = ArcRing(0, t);
                o.inner = ArcRing(1, t);
                return o;
            }

            // 물결이 지나는 띠를 일렁이게 함. 띠만 덮어, 가까이 겹친 찰박이나 물살을 지우지 않음
            float4 Ripple(float2 e, float3 wave, float2 grab, float2 perUnit)
            {
                float r = length(e), offset = r - wave.x;
                // 일그러짐(0.175)을 더해도 띠(0.84)에 닿지 않는 자리
                if (abs(offset) > 1.015) return 0;

                float2 dir = e / max(r, 1e-3);
                float x = offset + (Fbm(dir * 1.6 + Seed()) - 0.5) * 0.35;
                float band = exp(-x * x / 0.18);
                float cover = smoothstep(0.02, 0.3, band) * wave.z;
                if (cover <= 0) return 0;

                float strength = (0.5 + Fbm(dir * 1.8 + Seed() + 9)) * wave.y;
                // 물결 높이 sin(13x)·exp(-x²/0.18)의 기울기
                float rise = (13 * cos(13 * x) - 11.3 * x * sin(13 * x)) * band;
                float2 slope = dir * float2(1, 1 / ASPECT) * rise * strength * 0.085;
                float3 color = tex2Dlod(_PawSplashWater, float4(grab - slope * 0.09 * perUnit, 0, 0)).rgb;
                float light = dot(slope, normalize(float2(0.45, -1)));
                // 연못마다 물색이 달라도 어울리도록 물색에서 밝기만 바꿈
                color = lerp(color, saturate(color * 1.18 + 0.26), saturate(light) * 0.55);
                color = lerp(color, color * float3(0.62, 0.74, 0.80), saturate(-light) * 0.28);
                return float4(color * cover, cover);
            }

            // 그물처럼 구멍이 뚫리며 흩어지는 거품. y는 거품 둘레의 옅은 물기
            float2 Lace(float2 e, float4 lace, float2 fade)
            {
                float r = length(e), limit = lace.z;
                // 거품이 보일 수 없는 자리는 무늬를 계산하지 않음
                if (fade.x <= 0 || abs(r - lace.x) > lace.y * lace.w + 0.35) return 0;

                float edge = (Fbm(e / max(r, 1e-3) * 3.4 + float2(r, -r) + Seed()) - 0.5) * 0.7;
                float x = (r + edge - lace.x) / lace.y;
                float band = exp(-x * x * 0.5);
                if (band < LaceLeast(limit)) return 0;

                float fine = Noise(e * 10 + Seed()) * 0.55 + Noise(e * 21 + Seed() + 3) * 0.45;
                float damp = smoothstep(limit - 0.34, limit + 0.1, band * 0.9 + (fine - 0.5) * 0.15);
                // 옅은 물기만 있는 자리는 그물을 계산하지 않음
                if (band * 1.3 + (fine - 0.5) * 0.3 < limit - 0.03) return float2(0, damp * fade.x);

                float2 bent = e + (float2(Noise(e * 2.2 + Seed()), Noise(e * 2.2 + Seed() + 31)) - 0.5) * 0.5;
                float web = abs(Fbm(bent * 3.4 + Seed() + 60) - 0.5) * 2;
                float body = band * (0.55 + 0.75 * Fbm(e * 2.4 + Seed())) + (fine - 0.5) * 0.3
                    - web * fade.y;
                return float2(smoothstep(limit - 0.03, limit + 0.1, body), damp) * fade.x;
            }

            // 끝이 가늘어지며 퍼지는 반투명한 호
            float Arcs(float2 e, float3 shape, float ring, float soft)
            {
                float r = length(e), result = 0;
                // 가장 많이 흔들린 호도 닿지 않는 자리
                if (shape.y <= 0 || abs(r - shape.x) > 0.3 + soft) return 0;

                float sway = (Fbm(e / max(r, 1e-3) * 1.7 + Seed()) - 0.5) * 0.26;
                if (abs(r - shape.x - sway) > 0.17 + soft) return 0;

                float angle = atan2(e.y, e.x);
                for (int arc = 0; arc < 4; arc++)
                {
                    float a = Hash(float2(ring * 3.7 + arc, _Splash.z + 5.1));
                    float b = Hash(float2(arc * 7.3 + _Splash.z, ring * 2.9));
                    float along = angle - ((arc + a * 0.6) * TAU / 4 + ring * 1.3 + _Splash.z);
                    along -= TAU * round(along / TAU);
                    float x = along / (0.62 + 0.42 * b);
                    float width = 0.045 * shape.z * (0.6 + 0.6 * a) * sqrt(saturate(1 - x * x));
                    float gap = abs(r - (shape.x + (a - 0.5) * 0.12 + along * 0.05 + sway));
                    result = max(result, smoothstep(width + soft, width * 0.35, gap) * step(0.004, width));
                }
                return result * shape.y;
            }

            float Rings(float2 p, float soft)
            {
                float result = 0;
                for (int n = 0; n < (int)_RingCount; n++)
                {
                    float2 e = (p - _Rings[n].xy) * float2(1, 1 / ASPECT);
                    result = max(result, smoothstep(0.022 + soft, 0.006, abs(length(e) - _Rings[n].z)) * _Rings[n].w);
                }
                return result;
            }

            float4 Frag(v2f i) : SV_Target
            {
                float2 p = i.local;
                float2 e = float2(p.x, p.y / ASPECT);
                float soft = max(fwidth(p.x), 0.004) * 1.1;
                float2 grab = i.grab.xy / i.grab.w;
                // 찰박 좌표 1만큼이 화면에서 차지하는 크기
                float2 perUnit = float2(ddx(grab.x) / ddx(p.x), ddy(grab.y) / ddy(p.y));
                float4 result = Ripple(e, i.wave, grab, perUnit);

                float2 foam = Lace(e, i.lace, i.laceFade);
                Over(result, 1, foam.y * 0.22);
                Over(result, 1, foam.x * 0.72);
                Over(result, 1, max(Arcs(e, i.outer, 0, soft), Arcs(e, i.inner, 1, soft)) * 0.5);
                Over(result, 1, Rings(p, soft));
                return result;
            }
            ENDCG
        }
    }
}
