using System;
using System.Collections.Generic;
using SplashKitty.Data;
using SplashKitty.OutGame;
using UnityEngine;

namespace SplashKitty.InGame
{
    public class PawInput : MonoBehaviour
    {
        /// <summary>
        /// 대시 속도 (유닛/초)
        /// </summary>
        private const float DashSpeed = 16f;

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
        /// 어깨에서 내리치는 지점까지 기본 거리 (유닛)
        /// </summary>
        private const float PawReach = 1.0f;

        /// <summary>
        /// 출발 지점에 물결이 생기는 최소 이동 거리 (유닛)
        /// </summary>
        private const float WakeDistance = 1.2f;

        /// <summary>
        /// 찰박 범위 안 물고기 목록
        /// </summary>
        private readonly List<FishActor> _hits = new(16);

        /// <summary>
        /// 클릭 위치를 월드 좌표로 바꾸는 카메라
        /// </summary>
        private Camera _camera;

        /// <summary>
        /// 게임 시스템 묶음
        /// </summary>
        private GameContext _context;

        /// <summary>
        /// 물고기 생성기
        /// </summary>
        private FishSpawner _spawner;

        /// <summary>
        /// 포획 처리기
        /// </summary>
        private CatchService _catchService;

        /// <summary>
        /// 물보라 효과
        /// </summary>
        private SplashEffects _splashes;

        /// <summary>
        /// 앞발 내리치기 표시
        /// </summary>
        private PawStrikeView _paw;

        /// <summary>
        /// 공명 충전기
        /// </summary>
        private EchoResonance _echo;

        /// <summary>
        /// 메인 고양이
        /// </summary>
        private CatView _cat;

        /// <summary>
        /// 메인 고양이를 태운 튜브
        /// </summary>
        private FloatBobbing _catFloat;

        /// <summary>
        /// 메인 고양이가 대시로 갈 수 있는 월드 범위
        /// </summary>
        private Rect _catBounds;

        /// <summary>
        /// 화면 좌표가 UI 위인지 판단하는 함수
        /// </summary>
        private Func<Vector2, bool> _isPointerOverUi;

        /// <summary>
        /// 업그레이드 전 앞발 반경 (유닛)
        /// </summary>
        private float _baseRadius;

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
        /// 예약된 찰박까지 남은 시간 (초)
        /// </summary>
        private float _pendingTimer;

        /// <summary>
        /// 업그레이드를 반영한 앞발 반경 (유닛)
        /// </summary>
        private float PawRadius =>
            _baseRadius * (1f + (float)(_context.Upgrades.GetEffect(UpgradeEffectType.PawRadius) / 100d));

        private void Update()
        {
            if (_context == null || Time.timeScale <= 0f) return;

            TickPendingStrike();

            if (!Input.GetMouseButtonDown(0)) return;

            Vector2 screen = Input.mousePosition;

            if (_isPointerOverUi != null && _isPointerOverUi(screen)) return;

            FinishPendingStrikeOnRapidClick();
            BeginDash(_camera.ScreenToWorldPoint(screen));
        }

        public void Initialize(Camera targetCamera, GameContext context, FishSpawner spawner, CatchService catchService,
            SplashEffects splashes, PawStrikeView paw, EchoResonance echo, CatView cat, FloatBobbing catFloat,
            Rect catBounds, Func<Vector2, bool> isPointerOverUi)
        {
            _camera = targetCamera;
            _context = context;
            _spawner = spawner;
            _catchService = catchService;
            _splashes = splashes;
            _paw = paw;
            _echo = echo;
            _cat = cat;
            _catFloat = catFloat;
            _catBounds = catBounds;
            _isPointerOverUi = isPointerOverUi;
            _baseRadius = (float)context.Tables.GetConst(GameConstKeys.BasePawRadius, 0.9);
        }

        private void TickPendingStrike()
        {
            if (!_isStrikePending) return;

            _pendingTimer -= Time.deltaTime;
            if (_pendingTimer <= 0f)
            {
                Strike();
            }
        }

        private void Strike()
        {
            Vector2 point = _pendingPoint;
            float radius = PawRadius;

            _isStrikePending = false;
            _paw.Play(point, _pendingSide, radius);
            _splashes.PlayPawSplash(point, radius);
            _cat.PlaySwipe();
            _echo.OnPawSplash(point, radius);
            CatchFishInRadius(point, radius);
        }

        private void CatchFishInRadius(Vector2 point, float radius)
        {
            _spawner.FindCatchablesInRadius(point, radius, _hits);
            if (_hits.Count == 0) return;

            if (_catchService.CatchAll(_hits, _cat.transform, point, CatchKind.Paw) > 0)
            {
                _cat.PlayCatch();
            }
        }

        private void FinishPendingStrikeOnRapidClick()
        {
            if (_isStrikePending)
            {
                Strike();
            }
        }

        private void BeginDash(Vector2 point)
        {
            Vector3 from = _catFloat.Origin;
            float side = point.x >= from.x ? 1f : -1f;
            Vector3 target = ClampToCatBounds(PawStrikeView.OwnerPositionFor(point, side, PawReach), from.z);
            float dashTime = DashCatTo(from, target);

            _isStrikePending = true;
            _pendingPoint = point;
            _pendingSide = side;
            _pendingTimer = dashTime;
            if (dashTime <= 0f)
            {
                Strike();
            }
        }

        private Vector3 ClampToCatBounds(Vector3 desired, float z)
        {
            float x = Mathf.Clamp(desired.x, _catBounds.xMin, _catBounds.xMax);
            float y = Mathf.Clamp(desired.y, _catBounds.yMin, _catBounds.yMax);

            return new Vector3(x, y, z);
        }

        private float DashCatTo(Vector3 from, Vector3 target)
        {
            float distance = Vector2.Distance(from, target);

            if (distance <= StandStillDistance) return 0f;

            float dashTime = Mathf.Clamp(distance / DashSpeed, MinDashTime, MaxDashTime);

            _catFloat.MoveTo(target, dashTime);
            if (distance > WakeDistance)
            {
                _splashes.PlayWake(_cat.transform.position);
            }

            return dashTime;
        }
    }
}
