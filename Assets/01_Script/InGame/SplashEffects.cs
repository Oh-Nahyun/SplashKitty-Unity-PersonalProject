using SplashKitty.Core;
using UnityEngine;

namespace SplashKitty.InGame
{
    public class SplashEffects : MonoBehaviour
    {
        private enum Kind
        {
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
        private const int PoolSize = 192;

        /// <summary>
        /// 대시 출발 물결 크기 (유닛)
        /// </summary>
        private const float WakeSize = 2.4f;

        /// <summary>
        /// 대시 출발 물결 재생 시간 (초)
        /// </summary>
        private const float WakeDuration = 1.2f;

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
        /// 튜브 잔물결 최대 알파
        /// </summary>
        private const float AmbientRippleAlpha = 0.35f;

        /// <summary>
        /// 반짝임, 잔물결 정렬 순서 (물 표현 레이어 위 수면)
        /// </summary>
        private const int AmbientOrder = 5;

        /// <summary>
        /// 튜브 잔물결 가로, 세로 비율
        /// </summary>
        private static readonly Vector3 AmbientRippleAspect = new(1f, 0.7f, 1f);

        /// <summary>
        /// 효과 풀
        /// </summary>
        private readonly Effect[] _effects = new Effect[PoolSize];

        /// <summary>
        /// 다음에 쓸 풀 인덱스
        /// </summary>
        private int _next;

        /// <summary>
        /// 반짝임이 생기는 월드 영역
        /// </summary>
        private Rect _sparkleArea;

        /// <summary>
        /// 다음 반짝임까지 남은 시간 (초)
        /// </summary>
        private float _sparkleTimer;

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

            for (int i = 0; i < PoolSize; i++)
            {
                TickEffect(ref _effects[i], dt);
            }
        }

        public void Initialize(Rect sparkleArea)
        {
            _sparkleArea = sparkleArea;
        }

        public void PlayWake(Vector2 position) => Spawn(Kind.AmbientRipple, position, WakeSize, WakeDuration, 0f);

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

        private void TickEffect(ref Effect fx, float dt)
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

        private void Apply(ref Effect fx, float t)
        {
            Transform fxTransform = fx.Renderer.transform;

            switch (fx.Kind)
            {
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

            fxRenderer.enabled = false;
            fxRenderer.sprite = GetSprite(kind);
            fxRenderer.sortingOrder = AmbientOrder;
            fxTransform.SetPositionAndRotation(position, Quaternion.identity);
        }

        private static Sprite GetSprite(Kind kind) => kind switch
        {
            Kind.Sparkle => ProceduralSprites.Star,
            _ => ProceduralSprites.ThinRing,
        };
    }
}
