using System;
using System.Collections.Generic;
using SplashKitty.Data;
using SplashKitty.OutGame;
using UnityEngine;

namespace SplashKitty.InGame
{
    public class MainCatPaw : MonoBehaviour
    {
        /// <summary>
        /// 앞발 기본 반경 기본값 (유닛)
        /// </summary>
        private const double DefaultBasePawRadius = 0.9;

        /// <summary>
        /// 자동 찰박 기본 주기 기본값 (초)
        /// </summary>
        private const double DefaultAutoSplashInterval = 2.5;

        /// <summary>
        /// 자동 찰박 최소 주기 기본값 (초)
        /// </summary>
        private const double DefaultAutoSplashMinInterval = 0.35;

        /// <summary>
        /// 직접 찰박 후 자동 찰박이 쉬는 시간 기본값 (초)
        /// </summary>
        private const double DefaultAutoSplashIdleDelay = 1.2;

        /// <summary>
        /// 피버가 끝나 물에 빠질 때 물보라 크기 배율
        /// </summary>
        private const float PlungeSplashScale = 1.8f;

        /// <summary>
        /// 다시 떠오를 때 물보라 크기 배율
        /// </summary>
        private const float SurfaceSplashScale = 0.9f;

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
        /// 공명 충전기
        /// </summary>
        private EchoResonance _echo;

        /// <summary>
        /// 튜브를 탄 메인 고양이
        /// </summary>
        private MainCatMotion _rider;

        /// <summary>
        /// 화면 좌표가 UI 위인지 판단하는 함수
        /// </summary>
        private Func<Vector2, bool> _isPointerOverUi;

        /// <summary>
        /// 업그레이드 전 앞발 반경 (유닛)
        /// </summary>
        private float _baseRadius;

        /// <summary>
        /// 업그레이드 전 자동 찰박 주기 (초)
        /// </summary>
        private float _autoBaseInterval;

        /// <summary>
        /// 자동 찰박 최소 주기 (초)
        /// </summary>
        private float _autoMinInterval;

        /// <summary>
        /// 직접 찰박 후 자동 찰박이 쉬는 시간 (초)
        /// </summary>
        private float _autoIdleDelay;

        /// <summary>
        /// 마지막 찰박 후 지난 시간 (초)
        /// </summary>
        private float _sinceLastStrike;

        /// <summary>
        /// 마지막 직접 찰박 후 지난 시간 (초)
        /// </summary>
        private float _sinceManualStrike = float.PositiveInfinity;

        /// <summary>
        /// 업그레이드를 반영한 앞발 반경 (유닛)
        /// </summary>
        private float PawRadius =>
            42f * _rider.Unit * (_baseRadius / .9f) * (1f + (float)(_context.Upgrades.GetEffect(UpgradeEffectType.PawRadius) / 100d));

        /// <summary>
        /// 자동 찰박 속도 증가 (%)
        /// </summary>
        private float AutoSplashBonus => (float)_context.Upgrades.GetEffect(UpgradeEffectType.AutoSplash);

        /// <summary>
        /// 업그레이드를 반영한 자동 찰박 주기 (초)
        /// </summary>
        private float AutoSplashInterval => Mathf.Max(_autoMinInterval, _autoBaseInterval / (1f + AutoSplashBonus / 100f));

        private void Update()
        {
            if (_context == null || Time.timeScale <= 0f) return;

            float dt = Time.deltaTime;

            _sinceLastStrike += dt;
            _sinceManualStrike += dt;
            if (TryReadClickPoint(out Vector2 point))
            {
                StrikeManually(point);
                return;
            }

            TryAutoSplash();
        }

        private void OnDestroy()
        {
            if (_rider != null)
            {
                _rider.Struck -= HandleStruck;
                _rider.Plunged -= HandlePlunged;
                _rider.Surfaced -= HandleSurfaced;
            }
        }

        public void Initialize(Camera targetCamera, GameContext context, FishSpawner spawner, CatchService catchService,
            EchoResonance echo, MainCatMotion rider, Func<Vector2, bool> isPointerOverUi)
        {
            GameTables tables = context.Tables;

            _camera = targetCamera;
            _context = context;
            _spawner = spawner;
            _catchService = catchService;
            _echo = echo;
            _rider = rider;
            _isPointerOverUi = isPointerOverUi;
            _baseRadius = (float)tables.GetConst(GameConstKeys.BasePawRadius, DefaultBasePawRadius);
            _autoBaseInterval = (float)tables.GetConst(GameConstKeys.AutoSplashInterval, DefaultAutoSplashInterval);
            _autoMinInterval = (float)tables.GetConst(GameConstKeys.AutoSplashMinInterval, DefaultAutoSplashMinInterval);
            _autoIdleDelay = (float)tables.GetConst(GameConstKeys.AutoSplashIdleDelay, DefaultAutoSplashIdleDelay);
            _rider.Struck += HandleStruck;
            _rider.Plunged += HandlePlunged;
            _rider.Surfaced += HandleSurfaced;
        }

        private void HandlePlunged(Vector2 point) => PlaySplash(point, PawRadius * PlungeSplashScale);

        private void HandleSurfaced(Vector2 point) => PlaySplash(point, PawRadius * SurfaceSplashScale);

        private void PlaySplash(Vector2 point, float radius) => _rider.PlaySplash(point, radius, PawSplashStyle.Foamy);

        private bool TryReadClickPoint(out Vector2 point)
        {
            point = Vector2.zero;
            if (Input.GetKeyDown(KeyCode.Space))
            {
                var fish = _spawner.FindNearestCatchable(_rider.Position);
                if (!fish) return false;
                point = fish.transform.position;
                return true;
            }
            if (!Input.GetMouseButtonDown(0)) return false;

            Vector2 screen = Input.mousePosition;

            if (_isPointerOverUi != null && _isPointerOverUi(screen)) return false;

            point = _camera.ScreenToWorldPoint(screen);
            return true;
        }

        private void StrikeManually(Vector2 point)
        {
            _sinceManualStrike = 0f;
            _sinceLastStrike = 0f;
            _rider.RequestStrike(point, CatchKind.Paw, PawRadius);
        }

        private void TryAutoSplash()
        {
            if (AutoSplashBonus <= 0f || _rider.IsDashing || _rider.IsPlunging) return;
            if (_sinceManualStrike < _autoIdleDelay || _sinceLastStrike < AutoSplashInterval) return;

            FishActor fish = _spawner.FindNearestCatchable(_rider.Position);

            if (fish == null) return;

            _sinceLastStrike = 0f;
            _rider.RequestStrike(fish.transform.position, CatchKind.Auto, PawRadius);
        }

        private void HandleStruck(Vector2 point, CatchKind kind, float radius)
        {
            PlaySplash(point, radius);
            if (kind == CatchKind.Paw)
            {
                _echo.OnPawSplash(point, radius);
            }
            else if (kind == CatchKind.Auto)
            {
                _echo.OnAutoSplash(point, radius);
            }

            CatchFishInRadius(point, radius, kind);
        }

        private void CatchFishInRadius(Vector2 point, float radius, CatchKind kind)
        {
            _spawner.FindCatchablesInRadius(point, radius, _hits);
            if (_hits.Count == 0) return;

            if (_catchService.CatchAll(_hits, _rider.transform, point, kind) > 0)
            {
                _rider.PlayCatch();
            }
        }
    }
}
