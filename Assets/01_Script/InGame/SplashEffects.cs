using SplashKitty.Core;
using UnityEngine;

namespace SplashKitty.InGame
{
    public class SplashEffects : MonoBehaviour
    {
        private enum Kind
        {
            /// <summary>
            /// 찰박 가시 물보라
            /// </summary>
            Burst,

            /// <summary>
            /// 찰박 물결
            /// </summary>
            Ripple,

            /// <summary>
            /// 공명 금빛 고리
            /// </summary>
            EchoRing,

            /// <summary>
            /// 공명 보랏빛 파동
            /// </summary>
            EchoWave,

            /// <summary>
            /// 물 위 반짝임
            /// </summary>
            Sparkle,

            /// <summary>
            /// 고양이 튜브 주변 잔물결
            /// </summary>
            AmbientRipple,
        }

        private struct Effect
        {
            /// <summary>
            /// 효과를 그리는 렌더러
            /// </summary>
            public SpriteRenderer Renderer;

            /// <summary>
            /// 효과 종류
            /// </summary>
            public Kind Kind;

            /// <summary>
            /// 시작 뒤 지난 시간이며 음수면 지연 대기 (초)
            /// </summary>
            public float Age;

            /// <summary>
            /// 재생 시간 (초)
            /// </summary>
            public float Duration;

            /// <summary>
            /// 기준 크기 (유닛)
            /// </summary>
            public float Size;

            /// <summary>
            /// 재생 중 여부
            /// </summary>
            public bool IsActive;
        }

        /// <summary>
        /// 효과 렌더러 풀 크기
        /// </summary>
        private const int PoolSize = 72;

        /// <summary>
        /// 찰박 물보라 재생 시간 (초)
        /// </summary>
        private const float PawBurstDuration = 0.4f;

        /// <summary>
        /// 찰박 물결 재생 시간 (초)
        /// </summary>
        private const float PawRippleDuration = 0.9f;

        /// <summary>
        /// 찰박 두 번째 물결 지연 (초)
        /// </summary>
        private const float PawSecondRippleDelay = 0.12f;

        /// <summary>
        /// 대시 출발 물결 크기 (유닛)
        /// </summary>
        private const float WakeSize = 2.4f;

        /// <summary>
        /// 대시 출발 물결 재생 시간 (초)
        /// </summary>
        private const float WakeDuration = 1.2f;

        /// <summary>
        /// 공명 금빛 고리 재생 시간 (초)
        /// </summary>
        private const float EchoRingDuration = 0.55f;

        /// <summary>
        /// 공명 보랏빛 파동 재생 시간 (초)
        /// </summary>
        private const float EchoWaveDuration = 0.7f;

        /// <summary>
        /// 공명 첫 번째 파동 지연 (초)
        /// </summary>
        private const float EchoFirstWaveDelay = 0.06f;

        /// <summary>
        /// 공명 두 번째 파동 지연 (초)
        /// </summary>
        private const float EchoSecondWaveDelay = 0.16f;

        /// <summary>
        /// 공명 물보라 크기의 반경 배율
        /// </summary>
        private const float EchoBurstSizeRatio = 1.1f;

        /// <summary>
        /// 공명 물보라 재생 시간 (초)
        /// </summary>
        private const float EchoBurstDuration = 0.35f;

        /// <summary>
        /// 반짝임 생성 간격 최솟값 (초)
        /// </summary>
        private const float MinSparkleInterval = 0.12f;

        /// <summary>
        /// 반짝임 생성 간격 최댓값 (초)
        /// </summary>
        private const float MaxSparkleInterval = 0.3f;

        /// <summary>
        /// 반짝임 크기 최솟값 (유닛)
        /// </summary>
        private const float MinSparkleSize = 0.14f;

        /// <summary>
        /// 반짝임 크기 최댓값 (유닛)
        /// </summary>
        private const float MaxSparkleSize = 0.26f;

        /// <summary>
        /// 반짝임 재생 시간 최솟값 (초)
        /// </summary>
        private const float MinSparkleDuration = 1f;

        /// <summary>
        /// 반짝임 재생 시간 최댓값 (초)
        /// </summary>
        private const float MaxSparkleDuration = 1.8f;

        /// <summary>
        /// 반짝임 최대 알파
        /// </summary>
        private const float SparkleAlpha = 0.9f;

        /// <summary>
        /// 반짝임이 도는 각도 (deg)
        /// </summary>
        private const float SparkleSpin = 45f;

        /// <summary>
        /// 튜브 잔물결 생성 간격 (초)
        /// </summary>
        private const float AmbientRippleInterval = 1.4f;

        /// <summary>
        /// 튜브 잔물결 크기 (유닛)
        /// </summary>
        private const float AmbientRippleSize = 3.6f;

        /// <summary>
        /// 튜브 잔물결 재생 시간 (초)
        /// </summary>
        private const float AmbientRippleDuration = 2.6f;

        /// <summary>
        /// 튜브 잔물결 최대 알파
        /// </summary>
        private const float AmbientRippleAlpha = 0.35f;

        /// <summary>
        /// 찰박 물결 최대 알파
        /// </summary>
        private const float RippleAlpha = 0.85f;

        /// <summary>
        /// 공명 파동 최대 알파
        /// </summary>
        private const float EchoWaveAlpha = 0.8f;

        /// <summary>
        /// 물보라 무작위 회전 최댓값 (deg)
        /// </summary>
        private const float MaxBurstRotation = 30f;

        /// <summary>
        /// 물보라 정렬 순서
        /// </summary>
        private const int BurstOrder = 11;

        /// <summary>
        /// 공명 금빛 고리 정렬 순서
        /// </summary>
        private const int EchoRingOrder = 12;

        /// <summary>
        /// 찰박 물결, 공명 파동 정렬 순서
        /// </summary>
        private const int WaveOrder = 9;

        /// <summary>
        /// 배경 효과 정렬 순서
        /// </summary>
        private const int AmbientOrder = -5;

        /// <summary>
        /// 찰박 물보라 색
        /// </summary>
        private static readonly Color SplashColor = new(0.55f, 0.95f, 1f);

        /// <summary>
        /// 찰박 물결 색
        /// </summary>
        private static readonly Color RippleColor = new(0.8f, 1f, 1f);

        /// <summary>
        /// 공명 고리 색
        /// </summary>
        private static readonly Color EchoGold = new(1f, 0.86f, 0.35f);

        /// <summary>
        /// 공명 파동 색
        /// </summary>
        private static readonly Color EchoPurple = new(0.72f, 0.5f, 1f);

        /// <summary>
        /// 찰박 물결 가로, 세로 비율
        /// </summary>
        private static readonly Vector3 RippleAspect = new(1f, 0.8f, 1f);

        /// <summary>
        /// 공명 파동 가로, 세로 비율
        /// </summary>
        private static readonly Vector3 EchoWaveAspect = new(1f, 0.85f, 1f);

        /// <summary>
        /// 튜브 잔물결 가로, 세로 비율
        /// </summary>
        private static readonly Vector3 AmbientRippleAspect = new(1f, 0.7f, 1f);

        /// <summary>
        /// 고양이 기준 튜브 잔물결 위치
        /// </summary>
        private static readonly Vector3 AmbientRippleOffset = new(0f, -0.6f, 0f);

        /// <summary>
        /// 효과 풀
        /// </summary>
        private readonly Effect[] _effects = new Effect[PoolSize];

        /// <summary>
        /// 다음에 쓸 풀 인덱스
        /// </summary>
        private int _next;

        /// <summary>
        /// 튜브 잔물결 기준이 되는 메인 고양이
        /// </summary>
        private Transform _pawOrigin;

        /// <summary>
        /// 반짝임이 생기는 월드 영역
        /// </summary>
        private Rect _sparkleArea;

        /// <summary>
        /// 다음 반짝임까지 남은 시간 (초)
        /// </summary>
        private float _sparkleTimer;

        /// <summary>
        /// 다음 튜브 잔물결까지 남은 시간 (초)
        /// </summary>
        private float _ambientRippleTimer;

        private void Awake()
        {
            for (int i = 0; i < PoolSize; i++)
            {
                _effects[i].Renderer = CreatePooledRenderer();
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            TickSparkles(dt);
            TickAmbientRipples(dt);
            for (int i = 0; i < PoolSize; i++)
            {
                TickEffect(ref _effects[i], dt);
            }
        }

        public void Initialize(Transform pawOrigin, Rect sparkleArea)
        {
            _pawOrigin = pawOrigin;
            _sparkleArea = sparkleArea;
        }

        public void PlayPawSplash(Vector2 position, float radius)
        {
            float diameter = radius * 2f;

            Spawn(Kind.Burst, position, diameter, PawBurstDuration, 0f);
            Spawn(Kind.Ripple, position, diameter, PawRippleDuration, 0f);
            Spawn(Kind.Ripple, position, diameter, PawRippleDuration, -PawSecondRippleDelay);
        }

        public void PlayWake(Vector2 position) => Spawn(Kind.AmbientRipple, position, WakeSize, WakeDuration, 0f);

        public void PlayEchoWave(Vector2 position, float radius)
        {
            float diameter = radius * 2f;

            Spawn(Kind.EchoRing, position, diameter, EchoRingDuration, 0f);
            Spawn(Kind.EchoWave, position, diameter, EchoWaveDuration, -EchoFirstWaveDelay);
            Spawn(Kind.EchoWave, position, diameter, EchoWaveDuration, -EchoSecondWaveDelay);
            Spawn(Kind.Burst, position, radius * EchoBurstSizeRatio, EchoBurstDuration, 0f);
        }

        private SpriteRenderer CreatePooledRenderer()
        {
            GameObject go = new("Fx");
            go.transform.SetParent(transform, false);
            SpriteRenderer pooledRenderer = go.AddComponent<SpriteRenderer>();
            pooledRenderer.enabled = false;
            return pooledRenderer;
        }

        private void TickSparkles(float dt)
        {
            if (_sparkleArea.width <= 0f) return;

            _sparkleTimer -= dt;
            if (_sparkleTimer > 0f) return;

            _sparkleTimer = Random.Range(MinSparkleInterval, MaxSparkleInterval);
            float x = Random.Range(_sparkleArea.xMin, _sparkleArea.xMax);
            float y = Random.Range(_sparkleArea.yMin, _sparkleArea.yMax);
            float size = Random.Range(MinSparkleSize, MaxSparkleSize);
            float duration = Random.Range(MinSparkleDuration, MaxSparkleDuration);
            Spawn(Kind.Sparkle, new Vector2(x, y), size, duration, 0f);
        }

        private void TickAmbientRipples(float dt)
        {
            if (_sparkleArea.width <= 0f || _pawOrigin == null) return;

            _ambientRippleTimer -= dt;
            if (_ambientRippleTimer > 0f) return;

            _ambientRippleTimer = AmbientRippleInterval;
            Vector2 position = _pawOrigin.position + AmbientRippleOffset;
            Spawn(Kind.AmbientRipple, position, AmbientRippleSize, AmbientRippleDuration, 0f);
        }

        private static void TickEffect(ref Effect fx, float dt)
        {
            if (!fx.IsActive) return;

            fx.Age += dt;
            if (fx.Age < 0f) return;

            float t = fx.Age / fx.Duration;
            if (t >= 1f)
            {
                fx.IsActive = false;
                fx.Renderer.enabled = false;
                return;
            }

            fx.Renderer.enabled = true;
            Apply(ref fx, t);
        }

        private static void Apply(ref Effect fx, float t)
        {
            Transform fxTransform = fx.Renderer.transform;
            float easeOut = 1f - (1f - t) * (1f - t);

            switch (fx.Kind)
            {
                case Kind.Burst:
                    fxTransform.localScale = Vector3.one * (fx.Size * Mathf.Lerp(0.45f, 1.15f, easeOut));
                    fx.Renderer.color = SplashColor.WithAlpha(1f - t * t);
                    break;
                case Kind.Ripple:
                    fxTransform.localScale = RippleAspect * (fx.Size * Mathf.Lerp(0.6f, 2.1f, easeOut));
                    fx.Renderer.color = RippleColor.WithAlpha(RippleAlpha * (1f - t));
                    break;
                case Kind.EchoRing:
                    fxTransform.localScale = Vector3.one * (fx.Size * Mathf.Lerp(0.15f, 1.05f, easeOut));
                    fx.Renderer.color = EchoGold.WithAlpha(1f - t * t);
                    break;
                case Kind.EchoWave:
                    fxTransform.localScale = EchoWaveAspect * (fx.Size * Mathf.Lerp(0.3f, 1.5f, easeOut));
                    fx.Renderer.color = EchoPurple.WithAlpha(EchoWaveAlpha * (1f - t));
                    break;
                case Kind.Sparkle:
                    ApplySparkle(fx, fxTransform, t);
                    break;
                case Kind.AmbientRipple:
                    fxTransform.localScale = AmbientRippleAspect * (fx.Size * Mathf.Lerp(1f, 2.6f, t));
                    fx.Renderer.color = Color.white.WithAlpha(AmbientRippleAlpha * (1f - t));
                    break;
            }
        }

        private static void ApplySparkle(in Effect fx, Transform fxTransform, float t)
        {
            float pulse = Mathf.Sin(t * Mathf.PI);

            fxTransform.localScale = Vector3.one * (fx.Size * pulse);
            fxTransform.rotation = Quaternion.Euler(0f, 0f, t * SparkleSpin);
            fx.Renderer.color = Color.white.WithAlpha(pulse * SparkleAlpha);
        }

        private void Spawn(Kind kind, Vector2 position, float size, float duration, float delay)
        {
            ref Effect fx = ref _effects[_next];
            _next = (_next + 1) % PoolSize;

            fx.Kind = kind;
            fx.Size = size;
            fx.Duration = duration;
            fx.Age = delay;
            fx.IsActive = true;
            PrepareRenderer(fx.Renderer, kind, position);
        }

        private static void PrepareRenderer(SpriteRenderer fxRenderer, Kind kind, Vector2 position)
        {
            Transform fxTransform = fxRenderer.transform;
            Quaternion rotation = kind == Kind.Burst
                ? Quaternion.Euler(0f, 0f, Random.Range(0f, MaxBurstRotation))
                : Quaternion.identity;

            fxRenderer.enabled = false;
            fxRenderer.sprite = GetSprite(kind);
            fxRenderer.sortingOrder = GetSortingOrder(kind);
            fxTransform.SetPositionAndRotation(position, rotation);
        }

        private static Sprite GetSprite(Kind kind) => kind switch
        {
            Kind.Burst => ProceduralSprites.SpikyBurst,
            Kind.EchoRing => ProceduralSprites.Ring,
            Kind.Sparkle => ProceduralSprites.Star,
            _ => ProceduralSprites.ThinRing,
        };

        private static int GetSortingOrder(Kind kind) => kind switch
        {
            Kind.Burst => BurstOrder,
            Kind.EchoRing => EchoRingOrder,
            Kind.EchoWave => WaveOrder,
            Kind.Ripple => WaveOrder,
            _ => AmbientOrder,
        };
    }
}
