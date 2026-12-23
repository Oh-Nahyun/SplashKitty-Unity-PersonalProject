// 물속에서 고개를 들고 나오는 등장 연출과 화면에 튄 물방울 (카메라 후처리)
Shader "SplashKitty/Surfacing"
{
    Properties
    {
        _MainTex ("Scene", 2D) = "white" {}
    }

    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex;
    float4 _MainTex_TexelSize;

    // 물방울 입체감: 아래쪽 안쪽은 밝고 위 테두리는 어둡게, 왼쪽 위 반짝임. drops.xy: 볼록한 방향, z: 물방울 덮임
    float3 ShadeDrops(float3 color, float3 drops)
    {
        float r = length(drops.xy);
        float rim = drops.z * smoothstep(0.55, 1.0, r);
        float shade = dot(drops.xy, normalize(float2(-0.4, 1.0)));
        color *= 1.0 - rim * saturate(shade * 0.8 + 0.25) * 0.42;
        color += rim * saturate(-shade) * 0.30;
        color += drops.z * smoothstep(0.30, 0.12, length(drops.xy - float2(-0.38, 0.45))) * 0.75;
        return color;
    }
    ENDCG

    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always

        // 0: 최종 합성
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Frag
            #pragma target 3.0

            sampler2D _BlurTex;
            float4 _WaterColor;
            // x: 좌우 이동, y: 상하 이동, z: 확대 배율, w: 기울기 (rad)
            float4 _View;
            float _Clock;
            float _Aspect;
            float _Line;
            float _Drain;
            float _Murk;
            float _Wet;
            float _Focus;

            float Hash(float2 p)
            {
                float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973));
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float2 Hash2(float2 p)
            {
                return float2(Hash(p), Hash(p + 71.7));
            }

            float Noise(float2 p)
            {
                float2 cell = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float bottom = lerp(Hash(cell), Hash(cell + float2(1, 0)), f.x);
                float top = lerp(Hash(cell + float2(0, 1)), Hash(cell + float2(1, 1)), f.x);
                return lerp(bottom, top, f.y);
            }

            // 고개를 드는 시선 이동 (확대로 생긴 여백 안에서만 움직임)
            float2 ToView(float2 uv)
            {
                float2 p = (uv - 0.5) * float2(_Aspect, 1.0);
                float s = sin(_View.w);
                float c = cos(_View.w);
                p = float2(p.x * c - p.y * s, p.x * s + p.y * c) / _View.z;
                return p / float2(_Aspect, 1.0) + 0.5 + _View.xy;
            }

            // 화면에 맺힌 물방울 한 겹. xy: 볼록한 방향, z: 물방울 덮임
            float3 Beads(float2 p, float scale, float seed, float maxRadius, float density)
            {
                p *= scale;
                float2 cell = floor(p);
                float2 random = Hash2(cell + seed);
                float2 random2 = Hash2(cell + seed + 19.3);
                // 젖은 정도가 줄면 물방울마다 다른 때에 쪼그라들며 마름
                float life = smoothstep(random2.x * 0.75, random2.x * 0.75 + 0.25, _Wet) * step(random2.y, density);
                float radius = maxRadius * lerp(0.35, 1.0, random.x * random.y * 1.6) * life;
                float2 d = frac(p) - 0.5 - (random - 0.5) * (1.0 - 2.0 * maxRadius);
                // 완전한 원이 아니라 아래로 살짝 처지고 울퉁불퉁한 물방울
                d.y *= d.y > 0.0 ? 0.82 : 1.05;
                float2 bulge = d / max(radius, 0.001);
                float wobble = 0.09 * sin(atan2(d.y, d.x) * 3.0 + random.x * 6.28);
                float r = length(bulge) + wobble;
                float mask = smoothstep(1.0, 0.86, r) * step(0.001, radius);
                return float3(bulge * mask, mask);
            }

            // 화면을 타고 흘러내리는 물방울과 지나간 물길
            float3 Runners(float2 p, float columns, float seed)
            {
                p.x *= columns;
                float column = floor(p.x);
                float random = Hash(float2(column, seed));
                float speed = 0.30 + 0.45 * random;
                // 멈칫거리며 미끄러짐
                float slide = _Clock * speed + 0.10 * sin(_Clock * (2.0 + random * 2.0) + random * 20.0);
                float y = p.y * 1.05 + random * 9.0 + slide;
                float cell = floor(y);
                float2 h = Hash2(float2(column, cell + seed));
                float alive = smoothstep(h.x * 0.8, h.x * 0.8 + 0.2, _Wet) * step(h.y, 0.7);
                float bend = 0.10 * sin(p.y * 9.0 + random * 6.28) + 0.05 * sin(p.y * 23.0 + h.x * 6.28);
                float x = frac(p.x) - 0.5 - (h.y - 0.35) * 0.45 - bend;
                float fy = frac(y) - 0.16;
                float width = lerp(0.13, 0.2, h.x) * alive;

                float2 bulge = float2(x, fy * columns / 1.05 * (fy > 0.0 ? 0.6 : 0.95)) / max(width, 0.001);
                float head = smoothstep(1.0, 0.82, length(bulge)) * step(0.001, width);

                // 위로 갈수록 가늘어지며 끊기는 물길
                float along = saturate(fy / 0.72);
                float trailWidth = width * 0.62 * (1.0 - along);
                float broken = smoothstep(0.15, 0.5, Noise(float2(column * 5.0, p.y * 26.0)) + 0.55 - along);
                float side = x / max(trailWidth, 0.001);
                float trail = smoothstep(1.0, 0.6, abs(side)) * step(0.0, fy) * step(0.004, trailWidth) * broken;

                float2 normal = lerp(float2(side * trail * 0.28, 0.0), bulge, head);
                return float3(normal, max(head, trail * 0.75));
            }

            // 떠오르는 기포 한 겹. x: 테두리와 반짝임, y: 덮임
            float2 Bubbles(float2 p, float scale, float speed, float seed)
            {
                p *= scale;
                float column = floor(p.x);
                float y = p.y - _Clock * speed * (0.7 + 0.6 * Hash(float2(column, seed))) + Hash(float2(column, seed + 4.0)) * 9.0;
                float2 cell = float2(column, floor(y));
                float2 random = Hash2(cell + seed);
                float radius = lerp(0.05, 0.2, random.x * random.x) * step(random.y, 0.42);
                float2 d = float2(frac(p.x) - 0.5 - 0.22 * sin(_Clock * 3.0 + random.x * 6.28), frac(y) - 0.5);
                float r = length(d) / max(radius, 0.001);
                float body = smoothstep(1.0, 0.88, r);
                float rim = body * smoothstep(0.55, 0.98, r);
                float glint = smoothstep(0.34, 0.12, length(d / max(radius, 0.001) - float2(-0.4, 0.42)));
                return float2(rim * 0.75 + glint, body) * step(0.001, radius);
            }

            float3 Underwater(float2 uv, float2 p, float below)
            {
                float t = _Clock;
                float2 wobble = float2(
                    sin(p.y * 9.0 + t * 2.1) + 0.6 * sin(p.y * 17.0 - t * 2.9 + p.x * 4.0),
                    cos(p.x * 8.0 + t * 1.7) + 0.6 * sin(p.x * 15.0 + t * 2.4 + p.y * 5.0));
                float3 scene = tex2D(_BlurTex, ToView(uv + wobble * 0.007)).rgb;

                // 깊을수록 어둡고 위쪽 수면에 가까울수록 밝은 물빛
                float up = saturate(1.0 - below * 0.8);
                float3 deep = _WaterColor.rgb * lerp(0.42, 0.98, up * up);
                float3 color = lerp(scene * lerp(float3(1, 1, 1), _WaterColor.rgb * 1.7, 0.6), deep, _Murk * lerp(1.0, 0.72, up));

                // 수면에서 비스듬히 내려오는 빛줄기
                float2 source = float2(p.x - 0.25 * _Aspect, 1.55 - p.y);
                float angle = source.x / source.y;
                float rays = Noise(float2(angle * 9.0 + t * 0.35, t * 0.25)) * Noise(float2(angle * 21.0 - t * 0.5, 4.0 + t * 0.3));
                rays = smoothstep(0.18, 0.7, rays) * smoothstep(1.0, 0.1, below);
                color += rays * float3(0.62, 0.95, 0.88) * 0.42;

                float2 bubbles = Bubbles(p, 5.0, 2.2, 3.0) * 0.8;
                bubbles = max(bubbles, Bubbles(p, 10.0, 3.2, 17.0) * 0.6);
                bubbles = max(bubbles, Bubbles(p, 19.0, 4.4, 41.0) * 0.45);
                color += bubbles.y * 0.06 + bubbles.x * float3(0.75, 0.98, 0.95) * 0.6;
                // 물 밖과 구분되도록 물속은 한 톤 가라앉힘
                return color * 0.82;
            }

            float3 Surfaced(float2 uv, float2 p)
            {
                // 막 나왔을 때 화면 전체를 덮고 갈래갈래 흘러내리는 물막
                float fingers = Noise(float2(p.x * 7.0, 3.0)) * 0.34 + Noise(float2(p.x * 19.0, 8.0)) * 0.14;
                float edge = _Drain + fingers - uv.y;
                float film = smoothstep(0.0, 0.10, edge);
                float2 flow = float2(p.x * 13.0, p.y * 2.6 + _Clock * 2.6);
                float n = Noise(flow);
                float2 slope = float2(Noise(flow + float2(0.25, 0)) - n, Noise(flow + float2(0, 0.25)) - n);
                float lip = film * smoothstep(0.16, 0.04, edge);

                float3 drops = Runners(p, 6.0, 5.0);
                float3 layer = Runners(p + 0.37, 10.0, 23.0);
                drops = lerp(drops, layer, step(drops.z, layer.z));
                layer = Beads(p, 5.5, 2.0, 0.34, 0.30);
                drops = lerp(drops, layer, step(drops.z, layer.z));
                layer = Beads(p + 0.21, 11.0, 31.0, 0.34, 0.34);
                drops = lerp(drops, layer, step(drops.z, layer.z));
                layer = Beads(p + 0.43, 24.0, 57.0, 0.28, 0.26);
                drops = lerp(drops, layer, step(drops.z, layer.z));
                // 물막이 지나간 자리에만 물방울이 남음
                drops *= 1.0 - film;

                float2 bend = -drops.xy * 0.045 + slope * film * 0.10 + float2(0, 0.035) * lip;
                float2 view = ToView(uv + bend / float2(_Aspect, 1.0));
                float3 sharp = tex2D(_MainTex, view).rgb;
                float3 soft = tex2D(_BlurTex, view).rgb;
                // 물방울 안은 또렷하고, 젖은 화면은 초점이 서서히 돌아옴
                float3 color = lerp(sharp, soft, saturate(max(_Focus * (1.0 - drops.z), film * 0.38)));

                color = lerp(color, color * 0.97 + _WaterColor.rgb * 0.07, film);
                color += film * smoothstep(0.62, 0.92, n) * 0.14 + lip * 0.16;

                return ShadeDrops(color, drops);
            }

            float4 Frag(v2f_img i) : SV_Target
            {
                float2 uv = i.uv;
                float2 p = float2(uv.x * _Aspect, uv.y);
                float t = _Clock;

                // 출렁이는 수면선
                float wave = 0.030 * sin(p.x * 4.2 + t * 3.4) + 0.016 * sin(p.x * 9.7 - t * 4.6) + 0.007 * sin(p.x * 23.0 + t * 7.0);
                float below = _Line + wave + (uv.x - 0.5) * _View.w * 2.2 - uv.y;
                float water = smoothstep(-0.003, 0.003, below);

                // 수면선 바로 근처는 물이 렌즈에 말려 올라가 상이 크게 휨
                float cling = exp(-abs(below) * 26.0);
                float2 bent = uv + float2(0, cling * 0.05);

                float3 color = 0;
                if (water < 0.999) color = Surfaced(bent, p);
                if (water > 0.001) color = lerp(color, Underwater(bent, p, max(below, 0.0)), water);

                // 수면 테두리의 밝은 띠와 거품
                float2 q = float2(p.x, below);
                float foam = Noise(q * float2(46, 90) + float2(t * 1.5, t * 6.0)) * 0.6 + Noise(q * float2(110, 190) - float2(t * 2.0, 0)) * 0.4;
                float reach = 0.018 + 0.075 * Noise(float2(p.x * 6.0 - t * 0.8, t * 0.9));
                float band = saturate(1.0 - below / reach) * water;
                color += smoothstep(0.62, 0.95, foam * 0.75 + band * 0.55) * band * 0.7;
                color += exp(-abs(below) * 150.0) * float3(0.85, 1.0, 0.97) * 0.62;
                color *= 1.0 - 0.16 * exp(-abs(below - 0.028) * 70.0);

                return float4(saturate(color), 1.0);
            }
            ENDCG
        }

        // 1: 흐림 (축소하며 반복)
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment FragBlur

            float _BlurStep;

            float4 FragBlur(v2f_img i) : SV_Target
            {
                float2 s = _MainTex_TexelSize.xy * _BlurStep;
                float4 c = tex2D(_MainTex, i.uv) * 4.0;
                c += tex2D(_MainTex, i.uv + s * float2(1, 1)) + tex2D(_MainTex, i.uv + s * float2(-1, 1));
                c += tex2D(_MainTex, i.uv + s * float2(1, -1)) + tex2D(_MainTex, i.uv + s * float2(-1, -1));
                c += (tex2D(_MainTex, i.uv + s * float2(1.4, 0)) + tex2D(_MainTex, i.uv - s * float2(1.4, 0))
                    + tex2D(_MainTex, i.uv + s * float2(0, 1.4)) + tex2D(_MainTex, i.uv - s * float2(0, 1.4))) * 2.0;
                return c / 16.0;
            }
            ENDCG
        }

        // 2: 화면에 튄 물방울 몇 개
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment FragDrops
            #pragma target 3.0

            #define MAX_DROPS 12

            // xy: 중심, z: 반지름, w: 모양 씨앗
            float4 _Drops[MAX_DROPS];
            // xy: 튄 방향, z: 늘어난 정도, w: 지나간 물길 길이
            float4 _DropShapes[MAX_DROPS];
            float _Aspect;

            float3 LensDrop(float2 p, float4 drop, float4 shape)
            {
                float radius = max(drop.z, 0.0001);
                float2 d = p - drop.xy;

                // 위로 갈수록 가늘어지는 물길
                float along = saturate(d.y / max(shape.w, 0.0001));
                float side = d.x / (radius * 0.55 * (1.0 - along) + 0.0001);
                float trail = smoothstep(1.0, 0.6, abs(side)) * step(0.0, d.y) * step(d.y, shape.w);

                // 튄 방향으로 늘어났다가 둥글어지고, 아래로 살짝 처지는 울퉁불퉁한 물방울
                d -= shape.xy * dot(d, shape.xy) * shape.z / (1.0 + shape.z);
                d.y *= d.y > 0.0 ? 0.84 : 1.05;
                float2 bulge = d / radius;
                float angle = atan2(d.y, d.x);
                float r = length(bulge) + 0.07 * sin(angle * 3.0 + drop.w) + 0.035 * sin(angle * 5.0 - drop.w * 2.0);
                float head = smoothstep(1.0, 0.9, r);

                float2 normal = lerp(float2(side * trail * 0.28, 0.0), bulge, head);
                return float3(normal, max(head, trail * 0.6)) * step(0.0005, drop.z);
            }

            float4 FragDrops(v2f_img i) : SV_Target
            {
                float2 p = float2(i.uv.x * _Aspect, i.uv.y);
                float3 drops = 0;

                for (int n = 0; n < MAX_DROPS; n++)
                {
                    float3 drop = LensDrop(p, _Drops[n], _DropShapes[n]);
                    drops = lerp(drops, drop, step(drops.z, drop.z));
                }

                float2 bend = -drops.xy * 0.045 / float2(_Aspect, 1.0);
                float3 color = tex2D(_MainTex, i.uv + bend).rgb;
                return float4(saturate(ShadeDrops(color, drops)), 1.0);
            }
            ENDCG
        }
    }
}
