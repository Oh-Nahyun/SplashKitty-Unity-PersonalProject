using UnityEngine;

namespace SplashKitty.InGame
{
    public class CatView : MonoBehaviour
    {
        /// <summary>
        /// 앞발 휘두르기 찌그러짐 시간 (초)
        /// </summary>
        private const float BounceTime = 0.18f;

        /// <summary>
        /// 앞발 휘두르기 최대 찌그러짐 비율
        /// </summary>
        private const float SquashAmount = 0.15f;

        /// <summary>
        /// 포획 뒤 웃는 얼굴 유지 시간 (초)
        /// </summary>
        private const float HappyTime = 0.7f;

        /// <summary>
        /// 스프라이트 크기 하한 (유닛)
        /// </summary>
        private const float MinSpriteSize = 0.01f;

        /// <summary>
        /// 고양이 얼굴 렌더러
        /// </summary>
        private SpriteRenderer _renderer;

        /// <summary>
        /// 평소 얼굴 스프라이트
        /// </summary>
        private Sprite _idle;

        /// <summary>
        /// 웃는 얼굴 스프라이트
        /// </summary>
        private Sprite _happy;

        /// <summary>
        /// 찌그러지지 않은 기본 크기 배율
        /// </summary>
        private float _baseScale;

        /// <summary>
        /// 찌그러짐 남은 시간 (초)
        /// </summary>
        private float _bounce;

        /// <summary>
        /// 웃는 얼굴 남은 시간 (초)
        /// </summary>
        private float _happyTimer;

        private void Update()
        {
            TickHappyFace();
            TickBounce();
        }

        public void Build(Sprite idle, Sprite happy, Color color, float worldSize, int sortingOrder)
        {
            _idle = idle != null ? idle : ProceduralSprites.Cat;
            _happy = happy;
            _renderer = gameObject.AddComponent<SpriteRenderer>();
            _renderer.sprite = _idle;
            _renderer.color = color;
            _renderer.sortingOrder = sortingOrder;
            FitToWorldSize(worldSize);
        }

        private void FitToWorldSize(float worldSize)
        {
            Vector3 spriteSize = _idle.bounds.size;
            float longestSide = Mathf.Max(MinSpriteSize, Mathf.Max(spriteSize.x, spriteSize.y));

            _baseScale = worldSize / longestSide;
            transform.localScale = Vector3.one * _baseScale;
        }

        public void SetSkin(Sprite idle, Sprite happy)
        {
            if (idle == null) return;

            _idle = idle;
            _happy = happy;
            _happyTimer = 0f;
            _renderer.sprite = _idle;
        }

        public void PlaySwipe() => _bounce = BounceTime;

        public void PlayCatch()
        {
            PlaySwipe();
            if (_happy == null) return;

            _happyTimer = HappyTime;
            _renderer.sprite = _happy;
        }

        private void TickHappyFace()
        {
            if (_happyTimer <= 0f) return;

            _happyTimer -= Time.deltaTime;
            if (_happyTimer <= 0f)
            {
                _renderer.sprite = _idle;
            }
        }

        private void TickBounce()
        {
            if (_bounce <= 0f) return;

            _bounce -= Time.deltaTime;
            float t = Mathf.Clamp01(_bounce / BounceTime);
            float squash = Mathf.Sin(t * Mathf.PI) * SquashAmount;
            transform.localScale = new Vector3(_baseScale * (1f + squash), _baseScale * (1f - squash), 1f);
        }
    }
}
