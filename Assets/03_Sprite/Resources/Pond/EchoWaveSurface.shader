// 공명이 물 위에 그리는 금빛 고리와 빛살, 고리를 따라 도는 물살, 빛 알갱이, 고양이 뒤로 튀는 방울과 별
Shader "SplashKitty/EchoWaveSurface"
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

        // 이름을 붙여 공명이 여럿이어도 화면은 프레임당 한 번만 읽음
        GrabPass { "_EchoWaveWater" }

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "EchoWave.cginc"

            // 도는 물살과 빛 알갱이 최대 수 (EchoWave.cs와 같음)
            #define SWOOSH_COUNT 4
            #define MOTE_COUNT 18

            sampler2D _EchoWaveWater;
            // 고리 반지름
            float _Front;
            // x: 머리 각도, y: 길이 (rad), z: 도는 반지름, w: 도는 방향
            float4 _Swooshes[SWOOSH_COUNT];
            // x: 굵기, y: 진하기
            float4 _SwooshShapes[SWOOSH_COUNT];
            float _SwooshCount;
            // xy: 자리, z: 크기, w: 진하기
            float4 _Motes[MOTE_COUNT];
            float _MoteCount;
            // xy: 방울이 떨어진 자리, z: 고리 반지름, w: 진하기
            float4 _Rings[DROP_COUNT];
            float _RingCount;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 local : TEXCOORD0;
                float4 grab : TEXCOORD1;
            };

            v2f Vert(float4 vertex : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.local = (mul(unity_ObjectToWorld, vertex).xy - _Origin.xy) / _Origin.z;
                o.grab = ComputeGrabScreenPos(o.pos);
                return o;
            }

            // 각이 지지 않는 부드러운 일그러짐
            float Warp(float angle)
            {
                float s = _Splash.z * 2.7;
                return (sin(angle * 2 + s) + sin(angle * 3 - s * 1.7) * 0.8 + sin(angle * 5 + s * 2.3) * 0.45) * 0.0147;
            }

            // 고리가 지나는 띠의 물을 일렁이게 함
            float4 Ripple(float2 dir, float x, float t, float2 grab, float2 perUnit)
            {
                float band = exp(-x * x / 0.03);
                float cover = smoothstep(0.03, 0.35, band) * (1 - smoothstep(0.4, 0.95, t)) * smoothstep(0, 0.03, t);
                if (cover <= 0) return 0;

                // 물결 높이 sin(17x)·exp(-x²/0.03)의 기울기
                float rise = (17 * cos(17 * x) - 66 * x * sin(17 * x)) * band;
                float2 slope = dir * float2(1, 1 / ECHO_ASPECT) * rise * 0.05;
                float3 color = tex2Dlod(_EchoWaveWater, float4(grab - slope * 0.07 * perUnit, 0, 0)).rgb;
                float light = dot(slope, normalize(float2(0.45, -1)));
                color = lerp(color, GOLD, 0.16);
                color = lerp(color, GOLD_LIGHT, saturate(light) * 0.55);
                color = lerp(color, color * lerp(1, GOLD_DEEP, 0.5), saturate(-light) * 0.4);
                return float4(color * cover, cover);
            }

            // 고리 안쪽의 물듦, 바깥으로 번지는 빛, 터지는 순간 가운데의 번쩍임
            void Glow(inout float4 result, float2 e, float r, float x, float t)
            {
                float life = (1 - smoothstep(0.12, 0.62, t)) * smoothstep(0, 0.03, t);
                UNITY_BRANCH
                if (life > 0)
                {
                    float inside = smoothstep(0.02, -0.02, x);
                    float wash = 0.62 + 0.6 * Fbm(e * 3 + Seed()) + 0.2 * (Noise(e * 40) - 0.5);
                    Over(result, GOLD, inside * (0.26 + 0.34 * smoothstep(_Front - 0.6, _Front, r)) * wash * life);
                    float spread = max(x, 0);
                    Over(result, lerp(GOLD, GOLD_LIGHT, 0.3), (1 - inside) * exp(-spread * spread / 0.035) * 0.5 * life);
                }

                Over(result, GOLD_LIGHT, exp(-r * r / 0.12) * exp(-t * 13) * 0.9);
            }

            // 두껍게 터졌다가 가늘어지고, 끝에 점선으로 부서지는 고리
            void Ring(inout float4 result, float2 e, float2 dir, float angle, float x, float t, float soft)
            {
                float width = (0.03 + 0.13 * exp(-t * 15)) * (0.7 + 0.6 * Fbm(dir * 2.3 + Seed()));
                if (abs(x) > width + soft + 0.03) return;

                float cell = angle * 20 / TAU + 0.35 * sin(angle * 3 + _Splash.z);
                float broken = smoothstep(0.32, 0.78, t) * 1.25 - 0.35 * (0.5 + 0.5 * sin(angle * 2 + 1.3 + _Splash.z));
                float dash = smoothstep(broken - 0.06, broken + 0.06, 1.02 - abs(frac(cell) * 2 - 1));
                float alpha = dash * smoothstep(0, 0.03, t) * (1 - smoothstep(0.7, 0.92, t))
                    * (0.8 + 0.35 * Noise(e * 34 + Seed()));
                Over(result, GOLD_DEEP, smoothstep(width + soft, width * 0.4, abs(x + 0.03)) * alpha * 0.6);
                Over(result, GOLD_LIGHT, smoothstep(width + soft, width * 0.4, abs(x)) * alpha);
            }

            // 여덟 방향으로 뻗는 빛살. 상하좌우가 더 김
            void Rays(inout float4 result, float r, float angle, float t, float soft)
            {
                float life = smoothstep(0, 0.03, t) * (1 - smoothstep(0.3, 0.5, t));
                if (life <= 0) return;

                float cell = round(angle / (TAU / 8));
                float isLong = abs(fmod(abs(cell), 2)) < 0.5 ? 1 : 0;
                float go = 1 - exp(-7 * t), shrink = lerp(0.93, 1, isLong);
                float from = (_Front + 0.05 + 0.26 * go) * shrink;
                float to = (_Front + 0.09 + 0.29 * go + (0.2 + 0.12 * isLong) * exp(-9 * t)) * shrink;
                float u = (r - from) / max(to - from, 1e-3);
                if (u < 0 || u > 1) return;

                float width = 0.026 * (0.75 + 0.25 * isLong) * sqrt(saturate(4 * u * (1 - u)));
                float gap = abs(sin(angle - cell * TAU / 8)) * r;
                Over(result, GOLD_LIGHT, smoothstep(width + soft, width * 0.3, gap) * life);
            }

            // 금빛 머리에서 살구, 분홍을 거쳐 보랏빛 꼬리로. 바로 섞으면 가운데가 탁해져서 중간색을 둠
            float3 TailColor(float k)
            {
                float3 head = float3(1.0, 0.84, 0.36), apricot = float3(1.0, 0.70, 0.56);
                float3 pink = float3(0.90, 0.58, 0.88), tail = float3(0.60, 0.40, 0.98);
                k *= 3;
                return k < 1 ? lerp(head, apricot, k) : k < 2 ? lerp(apricot, pink, k - 1) : lerp(pink, tail, k - 2);
            }

            // 고리를 따라 도는 물살
            void Swooshes(inout float4 result, float r, float warp, float angle, float soft)
            {
                for (int n = 0; n < (int)_SwooshCount; n++)
                {
                    float4 swoosh = _Swooshes[n];
                    float along = swoosh.x - angle;
                    along = (along - TAU * round(along / TAU)) * swoosh.w;
                    // 머리 0, 꼬리 끝 1
                    float u = along / swoosh.y;
                    if (u < -0.08 || u > 1) continue;

                    float width = _SwooshShapes[n].x * pow(saturate(1 - u), 0.7) * smoothstep(-0.08, 0.05, u);
                    float gap = abs(r + warp - swoosh.z - 0.05 * u);
                    float k = saturate((u - 0.04) / 0.78);
                    float3 color = TailColor(k);
                    float grain = 0.8 + 0.4 * Noise(float2(along * 9, r * 40));
                    Over(result, lerp(color, color * color, 0.45),
                        smoothstep(width * 2.2 + soft, width * 0.4, gap) * lerp(0.5, 0.6, k) * _SwooshShapes[n].y);
                    Over(result, lerp(color, 1, 0.55 * saturate(1 - u * 7)),
                        smoothstep(width + soft, width * 0.35, gap) * _SwooshShapes[n].y * grain);
                }
            }

            // 고리가 사라진 뒤까지 남는 빛 알갱이
            void Motes(inout float4 result, float2 e, float soft)
            {
                for (int n = 0; n < (int)_MoteCount; n++)
                {
                    float4 mote = _Motes[n];
                    float2 q = e - mote.xy;
                    float dd = dot(q, q), size = mote.z;
                    if (dd > size * size * 25) continue;

                    Over(result, lerp(GOLD, GOLD_LIGHT, 0.4), exp(-dd / (size * size * 5)) * 0.6 * mote.w);
                    Over(result, lerp(GOLD_LIGHT, 1, 0.5), smoothstep(size + soft, size * 0.5, sqrt(dd)) * mote.w);
                }
            }

            // 방울이 떨어진 자리의 작은 고리
            void Rings(inout float4 result, float2 e, float soft)
            {
                for (int n = 0; n < (int)_RingCount; n++)
                {
                    float gap = abs(length(e - _Rings[n].xy) - _Rings[n].z);
                    Over(result, GOLD_LIGHT, smoothstep(0.012 + soft, 0.003, gap) * _Rings[n].w);
                }
            }

            float4 Frag(v2f i) : SV_Target
            {
                float2 p = i.local;
                float2 e = float2(p.x, p.y / ECHO_ASPECT);
                float t = _Splash.x;
                float soft = max(fwidth(p.x), 0.003) * 1.1;
                float2 grab = i.grab.xy / i.grab.w;
                // 공명 좌표 1만큼이 화면에서 차지하는 크기
                float2 perUnit = float2(ddx(grab.x) / ddx(p.x), ddy(grab.y) / ddy(p.y));
                float r = length(e), angle = atan2(e.y, e.x);
                float2 dir = e / max(r, 1e-3);
                float warp = Warp(angle) * saturate(r * 1.8);
                // 고리에서 떨어진 거리 (안쪽 음수)
                float x = r + warp - _Front;

                float4 water = Ripple(dir, x, t, grab, perUnit);
                float4 result = 0;
                Glow(result, e, r, x, t);
                Ring(result, e, dir, angle, x, t, soft);
                Rays(result, r, angle, t, soft);
                Swooshes(result, r, warp, angle, soft);
                Motes(result, e, soft);
                Rings(result, e, soft);
                Particles(result, p, soft);
                // 일렁이는 물은 옅게 하지 않음. 옅어지면 원래 물과 겹쳐 두 겹으로 보임
                return result + water * (1 - result.a);
            }
            ENDCG
        }
    }
}
