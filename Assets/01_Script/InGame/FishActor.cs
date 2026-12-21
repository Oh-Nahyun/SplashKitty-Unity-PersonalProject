using SplashKitty.Core;
using SplashKitty.Data;
using UnityEngine;

namespace SplashKitty.InGame
{
    public class FishActor : MonoBehaviour
    {
        private enum State
        {
            /// <summary>
            /// 헤엄치는 중
            /// </summary>
            Swimming,

            /// <summary>
            /// 사라지는 중
            /// </summary>
            Leaving,

            /// <summary>
            /// 잡혀서 날아가는 중
            /// </summary>
            Flying,

            /// <summary>
            /// 고양이에게 매달린 중
            /// </summary>
            Clinging,
        }

        /// <summary>
        /// 등장 페이드인 시간 (초)
        /// </summary>
        private const float FadeInTime = 0.35f;

        /// <summary>
        /// 퇴장 페이드아웃 시간 (초)
        /// </summary>
        private const float LeaveTime = 0.6f;

        /// <summary>
        /// 퇴장하며 줄어드는 크기 비율
        /// </summary>
        private const float LeaveShrink = 0.3f;

        /// <summary>
        /// 잡혀서 고양이에게 날아가는 시간 (초)
        /// </summary>
        private const float FlyTime = 0.32f;

        /// <summary>
        /// 날아가기 시작할 때 크기 배율
        /// </summary>
        private const float FlyStartScale = 1.15f;

        /// <summary>
        /// 날아가기 끝날 때 크기 배율
        /// </summary>
        private const float FlyEndScale = 0.75f;

        /// <summary>
        /// 날아가는 포물선 높이 (유닛)
        /// </summary>
        private const float CatchArcHeight = 0.9f;

        /// <summary>
        /// 고양이에게 매달려 있는 시간 (초)
        /// </summary>
        private const float ClingTime = 0.55f;

        /// <summary>
        /// 매달린 뒤 사라지는 페이드아웃 시간 (초)
        /// </summary>
        private const float ClingFadeTime = 0.25f;

        /// <summary>
        /// 매달려 흔들리는 속도 (rad/s)
        /// </summary>
        private const float WiggleSpeed = 40f;

        /// <summary>
        /// 매달려 흔들리는 최대 각도 (deg)
        /// </summary>
        private const float WiggleAngle = 6f;

        /// <summary>
        /// 크기 등급 배율을 곱하기 전 기본 크기 배율
        /// </summary>
        private const float BaseVisualScale = 0.9f;

        /// <summary>
        /// 몸통 스프라이트의 화면상 폭 (유닛)
        /// </summary>
        private const float BodyWorldWidth = 1.1f;

        /// <summary>
        /// 스프라이트 폭 하한 (유닛)
        /// </summary>
        private const float MinSpriteWidth = 0.01f;

        /// <summary>
        /// 방향 전환 속도 (deg/s)
        /// </summary>
        private const float TurnSpeed = 220f;

        /// <summary>
        /// 한 번에 꺾는 최대 각도 (deg)
        /// </summary>
        private const float MaxTurnAngle = 80f;

        /// <summary>
        /// 방향 전환 간격 최솟값 (초)
        /// </summary>
        private const float MinTurnInterval = 0.8f;

        /// <summary>
        /// 방향 전환 간격 최댓값 (초)
        /// </summary>
        private const float MaxTurnInterval = 2.5f;

        /// <summary>
        /// 헤엄 속도 최솟값 (유닛/초)
        /// </summary>
        private const float MinSpeed = 0.6f;

        /// <summary>
        /// 헤엄 속도 최댓값 (유닛/초)
        /// </summary>
        private const float MaxSpeed = 1.3f;

        /// <summary>
        /// 중심으로 방향을 돌리는 연못 정규화 거리
        /// </summary>
        private const float TurnBackDistance = 0.85f;

        /// <summary>
        /// 헤엄칠 때 몸통 정렬 순서
        /// </summary>
        private const int SwimOrder = 1;

        /// <summary>
        /// 잡혀서 날아갈 때 몸통 정렬 순서
        /// </summary>
        private const int CaughtOrder = 9;

        /// <summary>
        /// 광채 크기
        /// </summary>
        private static readonly Vector3 GlowScale = new(1.6f, 1.0f, 1f);

        /// <summary>
        /// 몸통 렌더러
        /// </summary>
        private SpriteRenderer _body;

        /// <summary>
        /// 희귀 등급 광채 렌더러
        /// </summary>
        private SpriteRenderer _glow;

        /// <summary>
        /// 현재 상태
        /// </summary>
        private State _state;

        /// <summary>
        /// 헤엄치는 연못 영역
        /// </summary>
        private PondArea _pond;

        /// <summary>
        /// 등장 뒤 지난 시간 (초)
        /// </summary>
        private float _age;

        /// <summary>
        /// 헤엄치다 퇴장하기까지의 시간 (초)
        /// </summary>
        private float _lifetime;

        /// <summary>
        /// 현재 상태로 바뀐 뒤 지난 시간 (초)
        /// </summary>
        private float _stateTime;

        /// <summary>
        /// 현재 진행 방향 (deg)
        /// </summary>
        private float _heading;

        /// <summary>
        /// 목표 진행 방향 (deg)
        /// </summary>
        private float _targetHeading;

        /// <summary>
        /// 헤엄 속도 (유닛/초)
        /// </summary>
        private float _speed;

        /// <summary>
        /// 다음 방향 전환까지 남은 시간 (초)
        /// </summary>
        private float _turnTimer;

        /// <summary>
        /// 크기 등급을 반영한 크기 배율
        /// </summary>
        private float _scale;

        /// <summary>
        /// 몸통 색
        /// </summary>
        private Color _bodyColor;

        /// <summary>
        /// 광채 색
        /// </summary>
        private Color _glowColor;

        /// <summary>
        /// 날아가기 시작한 위치
        /// </summary>
        private Vector3 _flyFrom;

        /// <summary>
        /// 매달릴 대상
        /// </summary>
        private Transform _clingAnchor;

        /// <summary>
        /// 매달릴 대상 기준 위치
        /// </summary>
        private Vector3 _clingOffset;

        /// <summary>
        /// 날아가기 시작할 때 각도 (deg)
        /// </summary>
        private float _flyRotationFrom;

        /// <summary>
        /// 매달렸을 때 각도 (deg)
        /// </summary>
        private float _clingRotation;

        /// <summary>
        /// 물고기 종 데이터
        /// </summary>
        public FishRow Fish { get; private set; }

        /// <summary>
        /// 크기 등급 인덱스
        /// </summary>
        public int SizeIndex { get; private set; }

        /// <summary>
        /// 잡을 수 있는지 여부
        /// </summary>
        public int Generation { get; private set; }

        public bool IsCatchable => _state == State.Swimming;

        /// <summary>
        /// 매달릴 월드 위치
        /// </summary>
        private Vector3 ClingPosition => _clingAnchor != null ? _clingAnchor.position + _clingOffset : _flyFrom + _clingOffset;

        public void Build()
        {
            _glow = CreateRenderer("Glow", ProceduralSprites.SoftCircle);
            _glow.transform.localScale = GlowScale;
            _body = CreateRenderer("Body", null);
        }

        private SpriteRenderer CreateRenderer(string childName, Sprite sprite)
        {
            GameObject go = new(childName);
            go.transform.SetParent(transform, false);
            SpriteRenderer spriteRenderer = go.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = sprite;
            return spriteRenderer;
        }

        public void Spawn(FishRow fish, Sprite sprite, int sizeIndex, float sizeScale, Color bodyColor, Color? glowColor,
            Vector2 position, float lifetime, PondArea pond, float randomA, float randomB)
        {
            Generation++;
            Fish = fish;
            SizeIndex = sizeIndex;
            _pond = pond;
            _lifetime = lifetime;
            _age = 0f;
            _state = State.Swimming;
            _scale = BaseVisualScale * sizeScale;
            _bodyColor = bodyColor;
            _glowColor = glowColor ?? Color.clear;
            _glow.enabled = glowColor.HasValue;
            SetSortingOrder(SwimOrder);
            SetBodySprite(sprite);
            _heading = randomA * 360f;
            _targetHeading = _heading;
            _speed = Mathf.Lerp(MinSpeed, MaxSpeed, randomB) / Mathf.Sqrt(sizeScale);
            _turnTimer = Mathf.Lerp(MinTurnInterval, MaxTurnInterval, randomB);
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, _heading));
            transform.localScale = Vector3.one * _scale;
            ApplyAlpha(0f);
        }

        private void SetBodySprite(Sprite sprite)
        {
            _body.sprite = sprite != null ? sprite : ProceduralSprites.Fish;
            float spriteWidth = Mathf.Max(MinSpriteWidth, _body.sprite.bounds.size.x);
            _body.transform.localScale = Vector3.one * (BodyWorldWidth / spriteWidth);
        }

        public bool Tick(float deltaTime, float random)
        {
            _age += deltaTime;
            _stateTime += deltaTime;
            switch (_state)
            {
                case State.Swimming:
                    return TickSwimming(deltaTime, random);
                case State.Leaving:
                    return TickLeaving(deltaTime, random);
                case State.Flying:
                    return TickFlying();
                case State.Clinging:
                    return TickClinging();
                default:
                    return false;
            }
        }

        private bool TickSwimming(float deltaTime, float random)
        {
            Swim(deltaTime, random);
            ApplyAlpha(Mathf.Clamp01(_age / FadeInTime));
            if (_age >= _lifetime)
            {
                BeginLeave();
            }
            return true;
        }

        private bool TickLeaving(float deltaTime, float random)
        {
            float t = Mathf.Clamp01(_stateTime / LeaveTime);

            Swim(deltaTime, random);
            transform.localScale = Vector3.one * (_scale * (1f - LeaveShrink * t));
            ApplyAlpha(1f - t);
            return t < 1f;
        }

        private bool TickFlying()
        {
            float t = Mathf.Clamp01(_stateTime / FlyTime);
            float eased = 1f - (1f - t) * (1f - t);
            Vector3 position = Vector3.Lerp(_flyFrom, ClingPosition, eased);
            float rotation = Mathf.LerpAngle(_flyRotationFrom, _clingRotation, eased);

            position.y += Mathf.Sin(t * Mathf.PI) * CatchArcHeight;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, rotation));
            transform.localScale = Vector3.one * (_scale * Mathf.Lerp(FlyStartScale, FlyEndScale, t));
            ApplyAlpha(1f);
            if (t >= 1f)
            {
                _state = State.Clinging;
                _stateTime = 0f;
            }
            return true;
        }

        private bool TickClinging()
        {
            float wiggle = Mathf.Sin(_stateTime * WiggleSpeed) * WiggleAngle * (1f - _stateTime / ClingTime);
            float fadeStart = ClingTime - ClingFadeTime;
            float alpha = _stateTime < fadeStart ? 1f : 1f - (_stateTime - fadeStart) / ClingFadeTime;

            transform.SetPositionAndRotation(ClingPosition, Quaternion.Euler(0f, 0f, _clingRotation + wiggle));
            ApplyAlpha(alpha);
            return _stateTime < ClingTime;
        }

        private void Swim(float deltaTime, float random)
        {
            _turnTimer -= deltaTime;
            if (_turnTimer <= 0f)
            {
                _targetHeading = _heading + Mathf.Lerp(-MaxTurnAngle, MaxTurnAngle, random);
                _turnTimer = Mathf.Lerp(MinTurnInterval, MaxTurnInterval, random);
            }

            Vector2 position = transform.position;
            if (_pond.NormalizedDistance(position) > TurnBackDistance)
            {
                TurnTowardPondCenter(position);
            }

            _heading = Mathf.MoveTowardsAngle(_heading, _targetHeading, TurnSpeed * deltaTime);
            float rad = _heading * Mathf.Deg2Rad;
            Vector2 velocity = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * _speed;
            transform.SetPositionAndRotation(position + velocity * deltaTime, Quaternion.Euler(0f, 0f, _heading));
        }

        private void TurnTowardPondCenter(Vector2 position)
        {
            Vector2 toCenter = _pond.Center - position;
            _targetHeading = Mathf.Atan2(toCenter.y, toCenter.x) * Mathf.Rad2Deg;
        }

        public void BeginLeave()
        {
            if (_state != State.Swimming) return;

            _state = State.Leaving;
            _stateTime = 0f;
        }

        public void BeginCatch(Transform anchor, Vector3 offset, float clingRotation)
        {
            _state = State.Flying;
            _stateTime = 0f;
            _flyFrom = transform.position;
            _clingAnchor = anchor;
            _clingOffset = offset;
            _flyRotationFrom = _heading;
            _clingRotation = clingRotation;
            SetSortingOrder(CaughtOrder);
        }

        public void ResetForPool()
        {
            _clingAnchor = null;
            transform.rotation = Quaternion.identity;
        }

        private void SetSortingOrder(int bodyOrder)
        {
            _body.sortingOrder = bodyOrder;
            _glow.sortingOrder = bodyOrder - 1;
        }

        private void ApplyAlpha(float alpha)
        {
            _body.color = _bodyColor.WithAlpha(alpha);
            _glow.color = _glowColor.WithAlpha(_glowColor.a * alpha);
        }
    }
}
