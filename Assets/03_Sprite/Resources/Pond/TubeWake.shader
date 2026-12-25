// 튜브가 물을 가르며 지나간 자리. 양옆으로 옅은 물거품이 일었다가 벌어지며 흩어지고, 작은 물방울이 튐
Shader "SplashKitty/TubeWake"
{
    Properties
    {
        [PerRendererData] _MainTex ("Unused", 2D) = "white" {}
        [PerRendererData] _Origin ("Start (world xy), World Per Unit", Vector) = (0, 0, 1, 0)
        [PerRendererData] _Head ("Tube From Start (surface units)", Vector) = (0, 1, 0, 0)
        [PerRendererData] _Dash ("Time, Duration, Seed", Vector) = (0, 0.2, 0, 0)
        _Bend ("Bend (water below the surface)", Float) = 3.2
        _Light ("Light Strength", Range(0, 1)) = 0.42
        _Shade ("Shade Strength", Range(0, 1)) = 0.18
        _Foam ("Foam Opacity", Range(0, 1)) = 0.52
        _Mist ("Soft Foam Opacity", Range(0, 1)) = 0.2
        _Drops ("Droplet Opacity", Range(0, 1)) = 0.6
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        // 튜브 물결보다 먼저 그려지므로, 물결이 읽는 화면과 섞이지 않게 이름을 따로 씀
        GrabPass { "_TubeWakeWater" }

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            // 비스듬히 내려다본 물 표면의 세로 비율
            #define ASPECT 0.62

            // 튀는 물방울 수 (TubeWake.cs와 같음)
            #define DROP_COUNT 18

            // 한 물살을 밀어낼 수 있는 더 나중 물살 수 (TubeWake.cs와 같음)
            #define SWEEP_COUNT 8

            // 격자점마다 난수를 구워 둔 반복 텍스처 (SplashNoise.cs)
            #define NOISE_SIZE 256

            sampler2D _TubeWakeWater;
            sampler2D _SplashNoise;
            float4 _Origin;
            float4 _Head;
            float4 _Dash;
            // xy: 진행 방향 기준 위치, z: 반지름. 떠 있는 것만 앞에서부터 채움
            float4 _Droplets[DROP_COUNT];
            float _DropletCount;
            // 이 물살 위를 나중에 지나간 튜브의 자리. xy: 출발 위치 (월드), z: 튜브 좌표 1의 월드 크기, w: 이동 거리
            float4 _SweepPath[SWEEP_COUNT];
            // xy: 진행 방향, z: 도착한 뒤 벌어진 폭
            float4 _SweepShape[SWEEP_COUNT];
            float _SweepCount;
            float _Bend;
            float _Light;
            float _Shade;
            float _Foam;
            float _Mist;
            float _Drops;

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 local : TEXCOORD0;
                float4 grab : TEXCOORD1;
            };

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * f * (f * (f * 6 - 15) + 10);
                // 네 격자점의 값을 섞는 일은 텍스처의 선형 보간에 맡김
                return tex2Dlod(_SplashNoise, float4((i + f + 0.5) / NOISE_SIZE, 0, 0)).r;
            }

            float Fbm(float2 p)
            {
                return Noise(p) * 0.62 + Noise(p * 2.13 + 7.7) * 0.38;
            }

            // 도착한 뒤 지난 시간
            float Rest()
            {
                return max(0, _Dash.x - _Dash.y);
            }

            // 물 표면 좌표를 진행 방향(y)과 옆 방향(x)으로 돌림
            float2 Track(float2 surface, float2 forward)
            {
                return float2(dot(surface, float2(-forward.y, forward.x)), dot(surface, forward));
            }

            // 거품 띠 가운데에서 떨어진 거리. 뒤로 갈수록, 시간이 갈수록 양옆으로 벌어짐
            float BandOffset(float2 track, float reach)
            {
                return abs(track.x) - (74 + 0.18 * max(0, reach - track.y) + 40 * (1 - exp(-Rest() * 2)));
            }

            // 뒤쪽 끝부터 사라지고, 튜브 앞으로는 넘어가지 않음
            float Along(float s, float reach)
            {
                float retreat = Rest() * 0.45;
                return smoothstep(retreat - 0.1, retreat + 0.62, s / reach) * (1 - smoothstep(reach - 10, reach + 80, s));
            }

            float BandWidth()
            {
                return lerp(13, 24, saturate(Rest()));
            }

            // 짧게 움직이면 옅게, 도착한 뒤에는 서서히 사라짐
            float Life(float reach)
            {
                return (1 - smoothstep(0.35, 1.25, Rest())) * smoothstep(30, 150, reach);
            }

            // 화면에 나란한 큰 사각형 대신, 거품 띠와 물방울만 덮도록 진행 방향으로 돌린 사다리꼴로 그림
            v2f Vert(appdata v)
            {
                float reach = max(length(_Head.xy), 1);
                float2 forward = _Head.xy / reach;
                float back = (Rest() * 0.45 - 0.1) * reach, front = reach + 80;
                // 띠가 보이는 가장 옅은 진하기(0.01)까지의 거리
                float band = BandWidth() * 3.1;
                float tail = BandOffset(float2(0, back), reach), head = BandOffset(float2(0, reach), reach);
                // BandOffset은 띠까지의 거리에 음수를 붙인 값
                tail = band - tail;
                head = band - head;
                for (int n = 0; n < (int)_DropletCount; n++)
                {
                    float3 drop = _Droplets[n].xyz;
                    float room = drop.z + 6;
                    back = min(back, drop.y - room);
                    front = max(front, drop.y + room);
                    tail = max(tail, abs(drop.x) + room);
                    head = max(head, abs(drop.x) + room);
                }

                float2 corner = sign(v.vertex.xy);
                float side = corner.x * (corner.y > 0 ? head : tail) * step(1e-3, Life(reach));
                float along = corner.y > 0 ? front : back;
                float2 surface = float2(-forward.y, forward.x) * side + forward * along;

                v2f o;
                o.local = float2(surface.x, surface.y * ASPECT);
                o.pos = mul(UNITY_MATRIX_VP, float4(_Origin.xy + o.local * _Origin.z, unity_ObjectToWorld._m23, 1));
                o.grab = ComputeGrabScreenPos(o.pos);
                return o;
            }

            // 나중에 지나간 튜브가 쓸고 간 자리는 0, 그 바깥은 1
            float Unswept(float2 world)
            {
                float result = 1;
                for (int n = 0; n < (int)_SweepCount; n++)
                {
                    float4 path = _SweepPath[n], shape = _SweepShape[n];
                    float2 e = (world - path.xy) / path.z;
                    float2 track = Track(float2(e.x, e.y / ASPECT), shape.xy);
                    float nearest = clamp(track.y, 0, path.w);
                    float width = 78 + 0.18 * (path.w - nearest) + shape.z;
                    // 양 끝은 튜브 크기만큼만 둥글게 덮음
                    float edge = length(float2(track.x, (track.y - nearest) * width / 84)) - width;
                    result *= smoothstep(-10, 8, edge);
                    if (result <= 0) break;
                }
                return result;
            }

            float Height(float2 p, float2 forward, float reach, float2 seed)
            {
                float2 e = float2(p.x, p.y / ASPECT);
                float2 track = Track(e, forward);
                float x = BandOffset(track, reach);
                return exp(-x * x / 500) * (1 + (Fbm(e * 0.05 + seed) - 0.5) * 3) * Along(track.y, reach);
            }

            float Droplets(float2 track, float soft)
            {
                float result = 0;
                for (int n = 0; n < (int)_DropletCount; n++)
                {
                    float3 drop = _Droplets[n].xyz;
                    float shape = 1 - smoothstep(drop.z - soft, drop.z + soft, length(track - drop.xy));
                    result = max(result, shape);
                }
                return result;
            }

            fixed4 Frag(v2f i) : SV_Target
            {
                float2 p = i.local;
                float2 e = float2(p.x, p.y / ASPECT);
                float reach = max(length(_Head.xy), 1);
                float2 forward = _Head.xy / reach;
                float2 track = Track(e, forward);
                float2 grab = i.grab.xy / i.grab.w;
                // 튜브 좌표 1만큼이 화면에서 차지하는 크기
                float2 perUnit = float2(ddx(grab.x) / ddx(p.x), ddy(grab.y) / ddy(p.y));
                float soft = max(fwidth(e.x), 0.6);
                float rest = Rest();
                float life = Life(reach);

                float x = BandOffset(track, reach);
                float width = BandWidth();
                float band = exp(-x * x / (2 * width * width)) * Along(track.y, reach);
                // 거품 띠 둘레만 덮어, 다른 고양이의 물살과 겹쳐도 서로 지우지 않음
                float cover = smoothstep(0.01, 0.12, band) * saturate(life * 4);
                UNITY_BRANCH
                if (cover > 0) cover *= Unswept(_Origin.xy + p * _Origin.z);
                float drops = Droplets(track, soft) * _Drops * life;
                if (cover + drops <= 0) return 0;

                float3 color = 1;

                // 무거운 계산은 거품 띠가 지나는 픽셀에서만 함
                UNITY_BRANCH
                if (cover > 0)
                {
                    float2 seed = _Dash.z * float2(7.7, 3.1);
                    const float gap = 1.5;
                    float h = Height(p, forward, reach, seed);
                    float2 slope = float2(Height(p + float2(gap, 0), forward, reach, seed) - h,
                        Height(p + float2(0, gap), forward, reach, seed) - h) / gap * 4.6 * life;
                    color = tex2Dlod(_TubeWakeWater, float4(grab - slope * _Bend * perUnit, 0, 0)).rgb;
                    float light = dot(slope, normalize(float2(0.45, -1)));
                    // 연못마다 물색이 달라도 어울리도록 물색에서 밝기만 바꿈
                    float3 bright = saturate(color * 1.18 + 0.26);
                    float3 deep = color * float3(0.62, 0.74, 0.80);
                    color = lerp(color, bright, saturate(light) * _Light);
                    color = lerp(color, deep, saturate(-light) * _Shade);

                    // 시간이 갈수록 문턱이 높아지고 구멍이 뚫려 거품이 조각조각 흩어짐
                    float amount = band * (0.45 + Fbm(e * 0.045 + seed) * 0.9) + Noise(e * 0.16 + seed) * 0.12 - 0.06;
                    float limit = 0.52 + 0.42 * saturate(rest * 1.1);
                    float edge = soft * 0.03;
                    float holes = smoothstep(0.35, 0.75, Fbm(e * 0.085 + seed + 40)) * saturate(rest * 1.5 + 0.12) * 0.75;
                    float foam = max(smoothstep(limit - edge, limit + edge + 0.05, amount - holes) * _Foam,
                        smoothstep(limit - 0.3, limit + 0.05, amount) * _Mist);
                    color = lerp(color, 1, foam * life);
                }

                float alpha = 1 - (1 - cover) * (1 - drops);
                return fixed4((color * cover * (1 - drops) + drops) / max(alpha, 1e-4), alpha);
            }
            ENDCG
        }
    }
}
