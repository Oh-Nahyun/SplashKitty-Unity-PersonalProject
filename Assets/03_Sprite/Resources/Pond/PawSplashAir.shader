// 찰박한 자리에서 튀어 오르는 얇은 물 왕관, 부서지는 물살, 투명한 물방울. 앞발을 사이에 두고 앞쪽과 뒤쪽으로 나눠 그림
Shader "SplashKitty/PawSplashAir"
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
            #include "PawSplash.cginc"

            // 왕관 갈래와 물방울 최대 수 (PawSplash.cs와 같음)
            #define TONGUE_COUNT 11
            #define DROP_COUNT 14

            // PawSplashSurface가 같은 프레임에 먼저 읽어 둔 물 화면
            sampler2D _PawSplashWater;
            // 1: 앞발보다 앞쪽, -1: 뒤쪽
            float _Side;
            // x: 반지름, y: 물막 높이, z: 두께 비율, w: 진하기 (0이면 없음)
            float4 _Crown;
            // xy: 갈래가 시작하는 자리, zw: 끝
            float4 _Tongues[TONGUE_COUNT];
            // xy: 갈래 가운데, z: 끝에 맺힌 방울 반지름, w: 갈래가 왕관 모양에 닿는 반지름
            float4 _TongueShapes[TONGUE_COUNT];
            float _TongueCount;
            // xy: 자리, z: 반지름, w: 늘어난 정도
            float4 _Drops[DROP_COUNT];
            // xy: 날아가는 방향, z: 뾰족하게 늘어난 배율
            float4 _DropDirections[DROP_COUNT];
            float _DropCount;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 local : TEXCOORD0;
                nointerpolation float3 water : TEXCOORD1;
            };

            v2f Vert(float4 vertex : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.local = (mul(unity_ObjectToWorld, vertex).xy - _Origin.xy) / _Origin.z;

                // 찰박한 자리 둘레 네 곳의 평균을 물색으로 씀
                float4 center = ComputeGrabScreenPos(mul(UNITY_MATRIX_VP, float4(_Origin.xy, 0, 1)));
                float3 sum = 0;
                for (int n = 0; n < 4; n++)
                {
                    float angle = n * TAU / 4 + 0.6;
                    float2 uv = center.xy / center.w + float2(cos(angle), sin(angle) * 1.7) * 0.035;
                    sum += tex2Dlod(_PawSplashWater, float4(uv, 0, 0)).rgb;
                }
                o.water = sum / 4;
                return o;
            }

            // 물이 이어지듯 두 모양을 부드럽게 합침
            float Join(float a, float b, float k)
            {
                float h = saturate(0.5 + 0.5 * (b - a) / k);
                return lerp(b, a, h) - k * h * (1 - h);
            }

            // 양 끝 굵기가 다른 물줄기
            float Stream(float2 p, float2 a, float2 b, float ra, float rb)
            {
                float2 pa = p - a, ba = b - a;
                float h = saturate(dot(pa, ba) / max(dot(ba, ba), 1e-5));
                return length(pa - ba * h) - lerp(ra, rb, h);
            }

            // 얇은 물막과 갈래를 합친 왕관까지의 거리. mask는 이쪽(앞 또는 뒤)에 속하는 정도
            float Crown(float2 p, float soft, out float mask)
            {
                float radius = _Crown.x, wall = _Crown.y, thin = _Crown.z;
                float tongues = 9;
                for (int n = 0; n < (int)_TongueCount; n++)
                {
                    float4 tongue = _Tongues[n], shape = _TongueShapes[n];
                    float2 away = p - shape.xy;
                    if (dot(away, away) > shape.w * shape.w) continue;

                    float stream = min(Stream(p, tongue.xy, shape.xy, 0.085 * thin, 0.044 * thin),
                        Stream(p, shape.xy, tongue.zw, 0.044 * thin, 0.036));
                    tongues = min(tongues, min(stream, length(p - tongue.zw) - shape.z));
                }

                // 물막의 아래 둘레와 위 둘레 사이에 있으면 안쪽
                float low = length(float2(p.x, p.y / ASPECT)) - radius;
                float high = length(float2(p.x, (p.y - wall) / ASPECT)) - radius * 1.16;
                // 갈래가 없고 둘레가 가장 많이 일그러져도 물막이 닿지 않는 자리
                mask = 0;
                if (tongues > 8 && low * high > 0 && min(abs(low) - 0.07, abs(high) - 0.14) * 0.74 > soft + 0.034) return 1;

                float2 middle = float2(p.x, (p.y - wall * 0.5) / ASPECT);
                float wobble = (Fbm(middle / max(length(middle), 1e-3) * 2.4 + Seed()) - 0.5) * 0.14;
                low += wobble;
                high += wobble * 2;
                float nearest = min(abs(low), abs(high)) * 0.74;
                float film = (low * high < 0 ? -nearest : nearest) - 0.034 * thin;

                mask = max(smoothstep(0.02, -0.02, (p.y - wall * 0.5) * _Side), smoothstep(0.05, -0.01, tongues));
                return Join(film, tongues, 0.11);
            }

            // 결이 바깥으로 뻗고 가장자리가 거칠게 찢어지는 흰 물살
            float Froth(float2 p, float t, float amount)
            {
                float2 e = float2(p.x, p.y / ASPECT);
                float r = length(e);
                float front = (0.28 + 0.92 * (1 - exp(-6.5 * t))) * lerp(1, amount, 0.4);
                float width = lerp(0.20, 0.27, saturate(t * 2));
                float limit = (0.5 + 0.5 * saturate(t * 1.7)) / amount;
                // 무늬가 가장 진해도 문턱을 넘지 못하는 자리는 계산하지 않음
                if (abs(r - front) > width * BandReach((limit - 0.53) / 1.25) + 0.375) return 0;

                float ray = Fbm(e / max(r, 1e-3) * 4.4 + float2(r * 1.2, -r) + Seed());
                float x = (r + (ray - 0.5) * 0.75 - front) / width;
                float band = exp(-x * x * 0.5) * (0.55 + ray * 0.7);
                if (band < limit - 0.53) return 0;

                float fine = Noise(e * 11 + Seed()) * 0.5 + Noise(e * 23 + Seed() + 5) * 0.5;
                float web = abs(Fbm(e * 4.2 + Seed() + 20 + t * 0.8) - 0.5) * 2;
                float body = band + (fine - 0.5) * 0.62 - web * lerp(0.05, 0.55, saturate(t * 2.6));
                return (smoothstep(limit - 0.03, limit + 0.14, body) * 0.72
                    + smoothstep(limit - 0.22, limit + 0.1, body) * 0.28) * (1 - smoothstep(0.28, 0.58, t));
            }

            // 속은 비치고 가장자리에만 물색이 모이는 물방울
            void Droplets(inout float4 result, float2 p, float3 water, float3 pale, float soft)
            {
                float3 wet = saturate(lerp(dot(water, 0.333).xxx, water, 1.7));
                for (int n = 0; n < (int)_DropCount; n++)
                {
                    float size = _Drops[n].z, stretch = _Drops[n].w;
                    float2 q = p - _Drops[n].xy, forward = _DropDirections[n].xy;
                    float reach = (size + soft) * _DropDirections[n].z;
                    if (dot(q, q) > reach * reach) continue;

                    float2 body = float2(dot(q, float2(-forward.y, forward.x)), dot(q, forward));
                    // 날아가는 쪽은 둥글고 뒤쪽은 뾰족함
                    body.y /= 1 + 0.6 * stretch;
                    body.x *= 1 + 1.1 * stretch * saturate(-body.y / size);
                    if (body.y < 0) body.y *= 1 - 0.25 * stretch;
                    float r = length(body) / size;
                    float inside = smoothstep(soft, -soft, (r - 1) * size);
                    float side = dot(q / size, float2(-0.6, 0.8));
                    Over(result, lerp(wet, 1, 0.35), inside * (0.15 + 0.12 * r * r * r));
                    Over(result, lerp(wet, pale, 0.3), inside * smoothstep(0.55, 1, r) * (0.14 + 0.24 * saturate(side)));
                    // 아래 오른쪽은 물방울을 통과한 빛, 위 왼쪽은 반사된 빛
                    Over(result, 1, inside * smoothstep(0.45, 0.8, r) * (1 - smoothstep(0.86, 1, r)) * saturate(-side * 1.5) * 0.42);
                    float2 glint = (q - float2(-0.32, 0.38) * size) * float2(1, 1.35);
                    Over(result, 1, smoothstep(size * 0.2 + soft, size * 0.2 - soft, length(glint)) * 0.8);
                }
            }

            float4 Frag(v2f i) : SV_Target
            {
                float2 p = i.local;
                float t = _Splash.x;
                float soft = max(fwidth(p.x), 0.004) * 1.1;
                float3 water = i.water, pale = saturate(water * 0.55 + 0.5);
                float4 result = 0;

                float froth = 0;
                float half_ = smoothstep(0.03, -0.03, p.y * _Side);
                UNITY_BRANCH
                if (half_ > 0 && t < 0.58) froth = Froth(p - float2(0, _Side > 0 ? 0.03 : 0.05), t, _Splash.y) * half_;

                // 뒤쪽은 물살 앞에 왕관이, 앞쪽은 왕관 앞에 물살이 옴
                if (_Side < 0) Over(result, 1, froth * 0.62);

                UNITY_BRANCH
                if (_Crown.w > 0)
                {
                    float mask;
                    float d = Crown(p, soft, mask);
                    float inside = smoothstep(soft, -soft, d);
                    float alpha = inside * mask * _Crown.w;
                    UNITY_BRANCH
                    if (alpha > 0)
                    {
                        float streak = smoothstep(0.5, 0.8, Noise(float2(p.x * 13, p.y * 2.6) + Seed()));
                        float glint = smoothstep(0.42, 0.72, Fbm(p * 2.3 + Seed() + 70));
                        Over(result, lerp(lerp(water, pale, 0.55), 1, 0.35 * streak), alpha * (0.26 + 0.22 * streak));
                        Over(result, lerp(pale, 1, 0.25 + 0.5 * glint),
                            alpha * smoothstep(-0.036, -0.004, d) * (0.29 + 0.33 * glint));
                    }
                }

                if (_Side > 0) Over(result, 1, froth * 0.74);
                Droplets(result, p, water, pale, soft);
                return result;
            }
            ENDCG
        }
    }
}
