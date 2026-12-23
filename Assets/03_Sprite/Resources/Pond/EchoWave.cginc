// 공명 셰이더가 함께 쓰는 색과 튀는 방울, 별. 좌표 1은 공명 반경
#ifndef SPLASHKITTY_ECHO_WAVE
#define SPLASHKITTY_ECHO_WAVE

// 무늬와 _Origin, _Splash(x: 지난 시간, y: 불투명도, z: 씨앗)를 함께 씀
#include "PawSplash.cginc"

// 공명은 잡는 범위를 보여 주므로 찰박보다 덜 납작하게 그림 (EchoWave.cs와 같음)
#define ECHO_ASPECT 0.85

// 방울과 별 최대 수 (EchoWave.cs와 같음)
#define DROP_COUNT 22
#define STAR_COUNT 10

static const float3 GOLD = float3(1.0, 0.70, 0.22);
static const float3 GOLD_LIGHT = float3(1.0, 0.95, 0.70);
static const float3 GOLD_DEEP = float3(0.84, 0.48, 0.12);
static const float3 VIOLET = float3(0.62, 0.45, 0.95);
static const float3 VIOLET_LIGHT = float3(0.93, 0.87, 1.0);
static const float3 VIOLET_DEEP = float3(0.43, 0.27, 0.77);
static const float3 STAR = float3(1.0, 0.77, 0.20);
static const float3 STAR_LIGHT = float3(1.0, 0.96, 0.72);
static const float3 STAR_DEEP = float3(0.88, 0.53, 0.10);

// xy: 자리, z: 반지름, w: 세로로 늘어난 비율
float4 _Drops[DROP_COUNT];
float _DropCount;
// xy: 자리, z: 크기, w: 돌아간 각도
float4 _Stars[STAR_COUNT];
float _StarCount;

// 모서리가 둥근 통통한 별까지의 거리 (안쪽 음수)
float StarDistance(float2 q)
{
    float angle = atan2(q.x, q.y);
    angle = abs(angle - TAU / 5 * round(angle / (TAU / 5)));
    float2 s = length(q) * float2(sin(angle), cos(angle));
    float2 tip = float2(0, 0.8), dent = 0.44 * float2(sin(TAU / 10), cos(TAU / 10));
    float2 edge = dent - tip, from = s - tip;
    float d = length(from - edge * saturate(dot(from, edge) / dot(edge, edge)));
    return (edge.x * from.y - edge.y * from.x < 0 ? -d : d) - 0.2;
}

// 속이 비치는 보랏빛 방울
void Drops(inout float4 result, float2 p, float soft)
{
    for (int n = 0; n < (int)_DropCount; n++)
    {
        float size = _Drops[n].z;
        float2 q = (p - _Drops[n].xy) / size;
        q.y /= _Drops[n].w;
        float d = length(q), edge = soft / size;
        if (d > 1 + edge) continue;

        float body = smoothstep(1 + edge, 1 - edge, d), rim = smoothstep(0.55, 0.98, d) * body;
        Over(result, lerp(VIOLET, VIOLET_LIGHT, 0.35), body * 0.38);
        Over(result, VIOLET_DEEP, rim * saturate(0.4 - q.y * 0.6) * 0.5);
        Over(result, VIOLET_LIGHT, rim * saturate(0.4 + q.y * 0.6) * 0.75);
        Over(result, 1, smoothstep(0.36, 0.16, length(q - float2(-0.3, 0.35))) * 0.9);
    }
}

// 유리처럼 테두리가 밝은 노란 별
void Stars(inout float4 result, float2 p, float soft)
{
    for (int n = 0; n < (int)_StarCount; n++)
    {
        float size = _Stars[n].z;
        float2 q = (p - _Stars[n].xy) / size;
        if (dot(q, q) > 1.7) continue;

        float turnSin, turnCos;
        sincos(_Stars[n].w, turnSin, turnCos);
        q = float2(turnCos * q.x - turnSin * q.y, turnSin * q.x + turnCos * q.y);
        float d = StarDistance(q), edge = soft / size;
        float body = smoothstep(edge, -edge, d), rim = smoothstep(-0.2, -0.04, d) * body;
        Over(result, lerp(STAR, STAR_LIGHT, saturate(0.3 + 0.35 * q.y)), body * 0.95);
        Over(result, STAR_DEEP, rim * saturate(0.45 - q.y * 0.7) * 0.6);
        Over(result, STAR_LIGHT, rim * saturate(0.7 + q.y * 0.7));
        Over(result, 1, smoothstep(0.22, 0.08, length((q - float2(-0.18, 0.26)) * float2(1, 1.4))) * 0.95);
    }
}

// 방울과 별을 불투명도에 맞춰 겹침. 별은 옅어지면 물색이 비쳐 연둣빛이 되므로 덜 옅게 함
void Particles(inout float4 result, float2 p, float soft)
{
    float4 drops = 0, stars = 0;
    Drops(drops, p, soft);
    Stars(stars, p, soft);
    result = (drops + result * (1 - drops.a)) * _Splash.y;
    stars *= lerp(1, _Splash.y, 0.6);
    result = stars + result * (1 - stars.a);
}

#endif
