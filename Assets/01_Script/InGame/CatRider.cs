using System;
using UnityEngine;

namespace SplashKitty.InGame
{
    public class CatRider : MonoBehaviour
    {
        /// <summary>
        /// 최소 대시 시간 (초)
        /// </summary>
        private const float MinDashTime = 0.06f;

        /// <summary>
        /// 최대 대시 시간 (초)
        /// </summary>
        private const float MaxDashTime = 0.22f;

        /// <summary>
        /// 이동 없이 바로 내리치는 거리 (유닛)
        /// </summary>
        private const float StandStillDistance = 0.15f;


        /// <summary>
        /// 출발 지점에 물결이 생기는 최소 이동 거리 (유닛)
        /// </summary>
        private const float WakeDistance = 1.2f;

        /// <summary>
        /// 탈것을 흔들고 옮기는 부모
        /// </summary>
        private FloatBobbing _float;

        /// <summary>
        /// 고양이 얼굴
        /// </summary>
        private CatView _cat;

        /// <summary>
        /// 앞발 내리치기 표시
        /// </summary>
        private PawStrikeView _paw;

        /// <summary>
        /// 대시 물결 효과
        /// </summary>
        private SplashEffects _splashes;

        /// <summary>
        /// 대시로 갈 수 있는 월드 범위
        /// </summary>
        private Rect _bounds;

        /// <summary>
        /// 대시 속도 (유닛/초)
        /// </summary>
        private float _dashSpeed;

        /// <summary>
        /// 대시 도착 후 내리칠 찰박 예약 여부
        /// </summary>
        private bool _isStrikePending;

        /// <summary>
        /// 예약된 찰박 지점
        /// </summary>
        private Vector2 _pendingPoint;

        /// <summary>
        /// 예약된 찰박 앞발 방향, 1이면 오른발
        /// </summary>
        private float _pendingSide;

        /// <summary>
        /// 예약된 찰박 반경 (유닛)
        /// </summary>
        private float _pendingRadius;

        /// <summary>
        /// 예약된 찰박 주체
        /// </summary>
        private CatchKind _pendingKind;

        /// <summary>
        /// 예약된 찰박까지 남은 시간 (초)
        /// </summary>
        private float _pendingTimer;
        private float _duration;
        private float _since = 1f;

        private void LateUpdate()
        {
            float phase = _isStrikePending ? Mathf.Clamp01(1 - _pendingTimer / _duration) : 0;
            float reach = _isStrikePending ? PawStrikeView.Extension(phase) : PawStrikeView.Recovery(_since);
            _paw.Pose(_pendingSide, reach, Mathf.Sin(phase * Mathf.PI), 0);
        }

        /// <summary>
        /// 앞발이 물에 닿은 순간 알림, 지점 / 주체 / 반경 (유닛)
        /// </summary>
        public event Action<Vector2, CatchKind, float> Struck;

        /// <summary>
        /// 고양이 얼굴
        /// </summary>
        public CatView Cat => _cat;


        /// <summary>
        /// 탈것 현재 위치
        /// </summary>
        public Vector3 Position => _float.Origin;

        /// <summary>
        /// 대시 중이라 다음 찰박을 기다리는지 여부
        /// </summary>
        public bool IsDashing => _isStrikePending;

        private void Update()
        {
            _since += Time.deltaTime;
            if (!_isStrikePending) return;

            _pendingTimer -= Time.deltaTime;
            if (_pendingTimer <= 0f)
            {
                Strike();
            }
        }

        public void Initialize(FloatBobbing floatRoot, CatView cat, PawStrikeView paw, SplashEffects splashes, Rect bounds,
            float dashSpeed)
        {
            _float = floatRoot;
            _cat = cat;
            _paw = paw;
            _splashes = splashes;
            _bounds = bounds;
            _dashSpeed = dashSpeed;
        }

        public void RequestStrike(Vector2 point, CatchKind kind, float radius)
        {
            if (_isStrikePending)
            {
                Strike();
            }

            Vector3 from = _float.Origin;
            float side = point.x >= from.x ? 1f : -1f;
            if (point.x > _bounds.xMax) side = 1;
            if (point.x < _bounds.xMin) side = -1;
            Vector3 tip = new Vector3(side * _paw.ContactX, _paw.ContactY, 0);
            Vector3 offset = _paw.transform.localPosition + tip * _paw.transform.localScale.x;
            Vector3 target = ClampToBounds((Vector3)point - offset, from.z);
            float dashTime = DashTo(from, target);

            _isStrikePending = true;
            _pendingPoint = point;
            _pendingSide = side;
            _pendingRadius = radius;
            _pendingKind = kind;
            _pendingTimer = _duration = dashTime;
            if (dashTime <= 0f)
            {
                Strike();
            }
        }

        private Vector3 ClampToBounds(Vector3 desired, float z)
        {
            float x = Mathf.Clamp(desired.x, _bounds.xMin, _bounds.xMax);
            float y = Mathf.Clamp(desired.y, _bounds.yMin, _bounds.yMax);

            return new Vector3(x, y, z);
        }

        private float DashTo(Vector3 from, Vector3 target)
        {
            float distance = Vector2.Distance(from, target);

            if (distance <= StandStillDistance) return 0f;

            float dashTime = Mathf.Clamp(distance / _dashSpeed, MinDashTime, MaxDashTime);

            _float.MoveTo(target, dashTime);
            if (distance > WakeDistance)
            {
                _splashes.PlayWake(_cat.transform.position);
            }

            return dashTime;
        }

        private void Strike()
        {
            _isStrikePending = false;
            _since = 0;
            _cat.PlaySwipe();
            Struck?.Invoke(_pendingPoint, _pendingKind, _pendingRadius);
        }
    }
}
