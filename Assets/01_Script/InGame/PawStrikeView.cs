using SplashKitty.Core;
using UnityEngine;

namespace SplashKitty.InGame
{
    public class PawStrikeView : MonoBehaviour
    {
        /// <summary>
        /// 고양이 정렬 순서 대비 팔, 올려 둔 앞발 정렬 순서 차이
        /// </summary>
        private const int ArmOrderOffset = 1;

        /// <summary>
        /// 고양이 정렬 순서 대비 발끝 정렬 순서 차이
        /// </summary>
        private const int HandOrderOffset = 2;

        /// <summary>
        /// 튜브에 올린 앞발 폭 (유닛)
        /// </summary>
        private const float RestWidth = 0.5f;

        /// <summary>
        /// 튜브에 올린 앞발 기울기 (deg)
        /// </summary>
        private const float RestTiltDeg = 8f;

        /// <summary>
        /// 뻗는 시간 (초)
        /// </summary>
        private const float ReachTime = 0.07f;

        /// <summary>
        /// 내리친 채 머무는 시간 (초)
        /// </summary>
        private const float HoldTime = 0.16f;

        /// <summary>
        /// 돌아오는 시간 (초)
        /// </summary>
        private const float ReturnTime = 0.14f;

        /// <summary>
        /// 뻗는 동안의 가속 곡선 지수
        /// </summary>
        private const float ReachEasePower = 0.6f;

        /// <summary>
        /// 끝나기 전 사라지는 시간 (초)
        /// </summary>
        private const float FadeOutTime = 0.06f;

        /// <summary>
        /// 기본 반경 기준 발끝 폭 (유닛)
        /// </summary>
        private const float HandWidth = 0.62f;

        /// <summary>
        /// 발끝 크기 기준 찰박 반경 (유닛)
        /// </summary>
        private const float BaseRadius = 0.9f;

        /// <summary>
        /// 발끝 크기 계산에 쓰는 최소 반경 비율
        /// </summary>
        private const float MinRadiusRatio = 0.2f;

        /// <summary>
        /// 팔이 발끝 안쪽으로 겹치는 길이의 발끝 폭 배수
        /// </summary>
        private const float ArmOverlap = 0.25f;

        /// <summary>
        /// 팔을 표시하는 최소 길이 (유닛)
        /// </summary>
        private const float MinArmLength = 0.02f;

        /// <summary>
        /// 내리친 뒤 발끝이 납작해지는 시간 (초)
        /// </summary>
        private const float SquashTime = 0.1f;

        /// <summary>
        /// 내리친 순간 발끝이 납작해지는 비율
        /// </summary>
        private const float SquashAmount = 0.14f;

        /// <summary>
        /// 스프라이트 크기 최솟값 (유닛)
        /// </summary>
        private const float MinSpriteSize = 0.01f;

        /// <summary>
        /// 튜브 기준 오른발 어깨 로컬 좌표
        /// </summary>
        private static readonly Vector2 ShoulderLocal = new(0.4f, -0.88f);

        /// <summary>
        /// 앞발 주인인 튜브
        /// </summary>
        private Transform _owner;

        /// <summary>
        /// 늘어나는 팔
        /// </summary>
        private SpriteRenderer _arm;

        /// <summary>
        /// 발끝
        /// </summary>
        private SpriteRenderer _hand;

        /// <summary>
        /// 튜브에 올린 왼쪽 앞발
        /// </summary>
        private SpriteRenderer _restLeft;

        /// <summary>
        /// 튜브에 올린 오른쪽 앞발
        /// </summary>
        private SpriteRenderer _restRight;

        /// <summary>
        /// 발끝 폭을 HandWidth로 맞추는 배율
        /// </summary>
        private float _handScale;

        /// <summary>
        /// 팔 스프라이트 폭 (유닛)
        /// </summary>
        private float _armUnitWidth;

        /// <summary>
        /// 팔 스프라이트 길이 (유닛)
        /// </summary>
        private float _armUnitLength;

        /// <summary>
        /// 발끝 스프라이트 폭 (유닛)
        /// </summary>
        private float _handWidthUnits;

        /// <summary>
        /// 이번 찰박의 발끝 배율
        /// </summary>
        private float _handSize;

        /// <summary>
        /// 메인 고양이 대비 앞발 크기 배율
        /// </summary>
        private float _scale = 1f;

        /// <summary>
        /// 고양이 외형에 맞춘 앞발 털 색
        /// </summary>
        private Color _furColor = Color.white;

        /// <summary>
        /// 팔, 올려 둔 앞발 정렬 순서
        /// </summary>
        private int _armOrder;

        /// <summary>
        /// 내리칠 월드 위치
        /// </summary>
        private Vector3 _target;

        /// <summary>
        /// 뻗는 앞발 방향, 1이면 오른발
        /// </summary>
        private float _side;

        /// <summary>
        /// 찰박 시작 후 지난 시간 (초)
        /// </summary>
        private float _age = float.PositiveInfinity;

        /// <summary>
        /// 찰박 전체 시간 (초)
        /// </summary>
        private static float Duration => ReachTime + HoldTime + ReturnTime;

        /// <summary>
        /// 앞발을 뻗고 있는지 여부
        /// </summary>
        private bool IsPlaying => _age < Duration;

        private void LateUpdate()
        {
            if (_hand == null || !_hand.enabled) return;

            _age += Time.deltaTime;
            Apply();
        }

        public void Initialize(Transform owner, Sprite handOverride, Sprite armOverride, float scale,
            int catSortingOrder)
        {
            Sprite handSprite = handOverride != null ? handOverride : PawArt.Hand;
            Sprite armSprite = armOverride != null ? armOverride : PawArt.Arm;

            _owner = owner;
            _scale = scale;
            _armOrder = catSortingOrder + ArmOrderOffset;
            _handWidthUnits = Mathf.Max(MinSpriteSize, handSprite.bounds.size.x);
            _handScale = HandWidth * _scale / _handWidthUnits;
            _armUnitWidth = Mathf.Max(MinSpriteSize, armSprite.bounds.size.x);
            _armUnitLength = Mathf.Max(MinSpriteSize, armSprite.bounds.size.y);

            _arm = CreateRenderer("PawArm", armSprite, _armOrder);
            _hand = CreateRenderer("PawHand", handSprite, catSortingOrder + HandOrderOffset);

            _restLeft = CreateRestPaw("RestPawL", -1f);
            _restRight = CreateRestPaw("RestPawR", 1f);
        }

        public void SetFurColor(Color color)
        {
            _furColor = color;
            _arm.color = color;
            _hand.color = color;
            _restLeft.color = color;
            _restRight.color = color;
        }

        private SpriteRenderer CreateRenderer(string childName, Sprite sprite, int order)
        {
            SpriteRenderer renderer = new GameObject(childName).AddComponent<SpriteRenderer>();

            renderer.transform.SetParent(transform, false);
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            renderer.enabled = false;
            return renderer;
        }

        private SpriteRenderer CreateRestPaw(string childName, float side)
        {
            Sprite sprite = PawArt.Rest;
            SpriteRenderer renderer = new GameObject(childName).AddComponent<SpriteRenderer>();
            Transform tr = renderer.transform;

            tr.SetParent(_owner, false);
            tr.localPosition = ShoulderOffset(side);
            tr.localRotation = Quaternion.Euler(0f, 0f, -RestTiltDeg * side);
            tr.localScale = Vector3.one * (RestWidth * _scale / sprite.bounds.size.x);
            renderer.sprite = sprite;
            renderer.sortingOrder = _armOrder;
            return renderer;
        }

        public Vector3 OwnerPositionFor(Vector3 target, float side, float reach) =>
            target - ShoulderOffset(side) + Vector3.up * (reach * _scale);

        private Vector3 ShoulderOffset(float side) =>
            new(ShoulderLocal.x * side * _scale, ShoulderLocal.y * _scale, 0f);

        public void Play(Vector3 target, float side, float radius)
        {
            if (_hand == null) return;

            SetRestVisible(RestPawOf(_side), true);
            _target = target;
            _side = side;
            _age = 0f;
            _handSize = _handScale * Mathf.Sqrt(Mathf.Max(MinRadiusRatio, radius / (BaseRadius * _scale)));
            Apply();
        }

        private void Apply()
        {
            if (!IsPlaying)
            {
                ShowRestPawsOnly();
                return;
            }

            Vector3 shoulder = GetShoulder(_side);
            Vector3 tip = Vector3.Lerp(shoulder, _target, CalculateExtend());
            Vector3 toShoulder = shoulder - tip;
            float length = toShoulder.magnitude;
            Vector2 up = length > 0.0001f ? (Vector2)(toShoulder / length) : Vector2.up;
            float angle = Mathf.Atan2(up.y, up.x) * Mathf.Rad2Deg - 90f;
            Quaternion rotation = Quaternion.Euler(0f, 0f, angle);

            PlaceHand(tip, rotation);
            PlaceArm(tip, shoulder, up, rotation);
            SetRestVisible(RestPawOf(_side), false);
            ApplyFadeOut();
        }

        private void ShowRestPawsOnly()
        {
            _arm.enabled = false;
            _hand.enabled = false;
            SetRestVisible(_restLeft, true);
            SetRestVisible(_restRight, true);
        }

        private Vector3 GetShoulder(float side) =>
            _owner.TransformPoint(ShoulderOffset(side));

        private float CalculateExtend()
        {
            if (_age < ReachTime) return Mathf.Pow(_age / ReachTime, ReachEasePower);
            if (_age < ReachTime + HoldTime) return 1f;

            float returnProgress = (_age - ReachTime - HoldTime) / ReturnTime;

            return 1f - returnProgress * returnProgress;
        }

        private void PlaceHand(Vector3 tip, Quaternion rotation)
        {
            float squash = CalculateSquash();
            Transform handTr = _hand.transform;

            handTr.SetPositionAndRotation(tip, rotation);
            handTr.localScale = new Vector3(_handSize * (1f + squash), _handSize * (1f - squash), 1f);
            _hand.enabled = true;
        }

        private float CalculateSquash()
        {
            float afterHit = _age - ReachTime;

            if (afterHit <= 0f || afterHit >= SquashTime) return 0f;

            return (1f - afterHit / SquashTime) * SquashAmount;
        }

        private void PlaceArm(Vector3 tip, Vector3 shoulder, Vector2 up, Quaternion rotation)
        {
            Vector3 armStart = tip + (Vector3)(up * (ArmOverlap * _handSize * _handWidthUnits));
            float armLength = Vector3.Dot(shoulder - armStart, up);
            float armWidthScale = _handSize * (_handWidthUnits / _armUnitWidth);

            _arm.enabled = armLength > MinArmLength;
            if (!_arm.enabled) return;

            Transform armTr = _arm.transform;

            armTr.SetPositionAndRotation(armStart, rotation);
            armTr.localScale = new Vector3(armWidthScale, armLength / _armUnitLength, 1f);
        }

        private void ApplyFadeOut()
        {
            float alpha = _age > Duration - FadeOutTime ? (Duration - _age) / FadeOutTime : 1f;
            Color color = _furColor.WithAlpha(Mathf.Clamp01(alpha));

            _hand.color = color;
            _arm.color = color;
        }

        private SpriteRenderer RestPawOf(float side) => side > 0f ? _restRight : _restLeft;

        private static void SetRestVisible(SpriteRenderer rest, bool visible)
        {
            if (rest != null && rest.enabled != visible)
            {
                rest.enabled = visible;
            }
        }
    }
}
