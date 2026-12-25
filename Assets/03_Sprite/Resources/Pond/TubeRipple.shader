// 튜브 둘레의 물이 일렁이며 퍼지는 물결. 이미 그려진 물 화면을 읽어 굽히고, 빛과 그늘과 반투명한 선을 얹음
Shader "SplashKitty/TubeRipple"
{
    Properties
    {
        [PerRendererData] _MainTex ("Unused", 2D) = "white" {}
        [PerRendererData] _Seed ("Shape Seed", Float) = 0
        _Size ("Quad Size (tube units)", Vector) = (400, 260, 0, 0)
        _Bend ("Bend (water below the surface)", Float) = 3.5
        _Light ("Light Strength", Range(0, 1)) = 0.38
        _Shade ("Shade Strength", Range(0, 1)) = 0.15
        _Line ("Line Opacity", Range(0, 1)) = 0.42
        _Falloff ("Falloff (higher fades sooner)", Float) = 1.5
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        // 이름을 붙여 고양이가 여럿이어도 화면은 프레임당 한 번만 읽음
        GrabPass { "_TubeRippleWater" }

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            #define TAU 6.28318530718

            // 비스듬히 내려다본 물결 타원의 세로 비율
            #define ASPECT 0.62

            // 튜브에 가려 그리지 않는 안쪽 반지름과, 물결이 사라지는 바깥 반지름 (튜브 좌표)
            #define INNER 72.0
            #define OUTER 192.0

            // 격자점마다 난수를 구워 둔 반복 텍스처 (SplashNoise.cs)
            #define NOISE_SIZE 256

            sampler2D _TubeRippleWater;
            sampler2D _SplashNoise;
            float4 _Size;
            float _Seed;
            float _Bend;
            float _Light;
            float _Shade;
            float _Line;
            float _Falloff;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 local : TEXCOORD0;
                float4 grab : TEXCOORD1;
            };

            v2f Vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.local = (v.uv - 0.5) * _Size.xy;
                o.grab = ComputeGrabScreenPos(o.pos);
                return o;
            }

            float Hash(float2 p)
            {
                float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973));
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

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

            // 자리마다의 일렁임. 방향마다 반지름과 세기가 달라 자로 그은 원이 되지 않음
            struct Ripple
            {
                float radius, warp, strength, chop, fade;
            };

            // strength: 가까운 자리끼리는 거의 같아 가운데에서 구한 값을 넘겨받음
            Ripple Sample(float2 p, float strength)
            {
                Ripple o;
                float2 e = float2(p.x, p.y / ASPECT);
                float r = length(e);
                float2 dir = e / max(r, 1e-3);
                float2 seed = _Seed * float2(7.7, 3.1);
                float t = _Time.y;
                float2 flow = float2(cos(t * 0.5), sin(t * 0.5)) * 0.15;

                o.radius = r;
                o.warp = (Fbm(dir * 1.7 + seed + flow) - 0.5) * 30 + (Noise(e * 0.045 + seed - flow * 2) - 0.5) * 16;
                o.strength = strength;
                o.chop = (Noise(float2(e.x * 0.055 + t * 0.35, e.y * 0.075 - t * 0.3) + seed) - 0.5) * 1.3;
                o.fade = smoothstep(74, 98, r) * (1 - smoothstep(112, 186, r));
                return o;
            }

            float Strength(float2 p)
            {
                float2 e = float2(p.x, p.y / ASPECT);
                float t = _Time.y;
                return 0.35 + smoothstep(0.25, 0.7, Fbm(e / max(length(e), 1e-3) * 1.5 + _Seed * float2(7.7, 3.1) + 11
                    - float2(cos(t * 0.5), sin(t * 0.5)) * 0.15));
            }

            // 물결 높이
            float Height(Ripple s, float spacing, float rough)
            {
                float phase = ((s.radius + s.warp * rough) / spacing - _Time.y * 0.8) * TAU;
                float wave = sin(phase) * 0.8 + sin(phase * 2 + 1.2) * 0.2;
                return (wave * s.strength + s.chop * rough) * s.fade;
            }

            // 일렁임은 세 자리에서 한 번씩만 구하고, 굵기가 다른 두 물결이 함께 씀
            #define GAP 1.5

            float2 Slope(Ripple center, Ripple right, Ripple up, float spacing, float rough)
            {
                float h = Height(center, spacing, rough);
                return float2(Height(right, spacing, rough) - h, Height(up, spacing, rough) - h) / GAP * spacing / TAU;
            }

            // 끝이 가늘어지는 반투명한 호 여러 가닥이 퍼지며 옅어짐
            float Lines(float r, float angle, float sway, float soft)
            {
                float t = _Time.y, result = 0;
                for (int ring = 0; ring < 4; ring++)
                {
                    float cycle = t * 0.27 + ring / 4.0;
                    float k = frac(cycle);
                    float id = floor(cycle) * 4 + ring + _Seed;
                    float life = smoothstep(0, 0.15, k) * (1 - smoothstep(0.55, 1, k));
                    // 가장 많이 흔들린 호(가닥 4.5, 휨 5, 굵기 5)도 닿지 않는 자리
                    if (life <= 0 || abs(r - 84 - 88 * k - sway) > 15 + soft) continue;

                    float turn = id * 1.9 + t * 0.10 * (ring % 2 ? 1 : -1);
                    for (int arc = 0; arc < 4; arc++)
                    {
                        float a = Hash(float2(id * 3.7 + arc, 5.1)), b = Hash(float2(arc * 7.3, id * 2.9));
                        float along = angle - ((arc + a * 0.7) * TAU / 4 + turn);
                        along -= TAU * round(along / TAU);
                        float x = along / (0.42 + 0.45 * b);
                        float width = lerp(4.2, 2.6, k) * (0.6 + 0.6 * a) * sqrt(saturate(1 - x * x)) * life;
                        float radius = 84 + 88 * k + (a - 0.5) * 9 + along * 3 + sway;
                        result = max(result, smoothstep(width + soft, width * 0.35, abs(r - radius))
                            * step(0.15, width) * (0.35 + 0.65 * life));
                    }
                }
                return result;
            }

            fixed4 Frag(v2f i) : SV_Target
            {
                float2 p = i.local;
                float2 e = float2(p.x, p.y / ASPECT);
                float r = length(e);
                float2 grab = i.grab.xy / i.grab.w;
                // 튜브 좌표 1만큼이 화면에서 차지하는 크기
                float2 perUnit = float2(ddx(grab.x) / ddx(p.x), ddy(grab.y) / ddy(p.y));
                float soft = max(fwidth(r), 0.6);
                // 튜브에 가린 안쪽과 물결이 닿지 않는 바깥은 계산하지 않음
                if (r <= INNER || r >= OUTER) return 0;

                // 튜브 바로 옆이 가장 진하고, 멀어질수록 투명해짐
                float cover = smoothstep(INNER, 84, r) * pow(saturate((OUTER - r) / (OUTER - 88)), _Falloff);

                // 물 아래는 완만한 물결로만 굽혀, 지나가는 물고기가 꺾여 보이지 않게 함
                float strength = Strength(p);
                Ripple center = Sample(p, strength), right = Sample(p + float2(GAP, 0), strength),
                    up = Sample(p + float2(0, GAP), strength);
                float2 bend = -Slope(center, right, up, 46, 0.45) * _Bend * cover;
                float3 color = tex2Dlod(_TubeRippleWater, float4(grab + bend * perUnit, 0, 0)).rgb;

                float2 slope = Slope(center, right, up, 30, 1);
                float light = dot(slope, normalize(float2(0.45, -1)));
                // 연못마다 물색이 달라도 어울리도록 물색에서 밝기만 바꿈
                float3 bright = saturate(color * 1.18 + 0.26);
                float3 deep = color * float3(0.62, 0.74, 0.80);
                color = lerp(color, bright, saturate(light) * _Light);
                color = lerp(color, deep, saturate(-light) * _Shade);
                color = lerp(color, 1, Lines(r, atan2(e.y, e.x), slope.y * 2, soft) * _Line);
                return fixed4(color, cover);
            }
            ENDCG
        }
    }
}
