// 찰박 물살 셰이더가 함께 쓰는 좌표와 무늬. 좌표 1은 찰박 반경
#ifndef SPLASHKITTY_PAW_SPLASH
#define SPLASHKITTY_PAW_SPLASH

#include "UnityCG.cginc"

#define TAU 6.28318530718

// 비스듬히 내려다본 물 표면의 세로 비율 (PawSplash.cs와 같음)
#define ASPECT 0.64

// xy: 찰박 자리 (월드), z: 찰박 반경 (월드)
float4 _Origin;
// x: 지난 시간 (초), y: 거품 양, z: 씨앗
float4 _Splash;

float2 Seed()
{
    return _Splash.z * float2(7.7, 3.1) + 50;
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
    return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x),
        lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
}

float Fbm(float2 p)
{
    return Noise(p) * 0.62 + Noise(p * 2.13 + 7.7) * 0.38;
}

// 앞에 그린 색 위에 겹침 (알파를 미리 곱한 색)
void Over(inout float4 result, float3 color, float alpha)
{
    alpha = saturate(alpha);
    result = float4(color * alpha, alpha) + result * (1 - alpha);
}

#endif
