using SplashKitty.Core;
using UnityEngine;

namespace SplashKitty.InGame
{
    public class SplashEffects : MonoBehaviour
    {
        private enum Kind
        {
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
        /// 튜브 잔물결 최대 알파
        /// </summary>
        private const float AmbientRippleAlpha = 0.35f;

        /// <summary>
        /// 잔물결 정렬 순서 (물 표현 레이어 위 수면)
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

            for (int i = 0; i < PoolSize; i++)
            {
                TickEffect(ref _effects[i], dt);
            }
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
                case Kind.AmbientRipple:
                    fxTransform.localScale = AmbientRippleAspect * (fx.Size * Mathf.Lerp(1f, 2.6f, t));
                    fx.Renderer.color = Color.white.WithAlpha(AmbientRippleAlpha * (1f - t));
                    break;
            }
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
            PrepareRenderer(fx.Renderer, position);
        }

        private static void PrepareRenderer(SpriteRenderer fxRenderer, Vector2 position)
        {
            Transform fxTransform = fxRenderer.transform;

            fxRenderer.enabled = false;
            fxRenderer.sprite = ProceduralSprites.ThinRing;
            fxRenderer.sortingOrder = AmbientOrder;
            fxTransform.SetPositionAndRotation(position, Quaternion.identity);
        }
    }
}
