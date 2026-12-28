using System.Collections.Generic;
using SplashKitty.Data;
using SplashKitty.OutGame;
using UnityEngine;

namespace SplashKitty.InGame
{
    public readonly struct CatSkin
    {
        /// <summary>
        /// 기본 얼굴 스프라이트
        /// </summary>
        public readonly Sprite Idle;

        /// <summary>
        /// 포획 시 웃는 얼굴 스프라이트
        /// </summary>
        public readonly Sprite Happy;

        /// <summary>
        /// 앞발 털 색
        /// </summary>
        public readonly Color Paw;

        public CatSkin(Sprite idle, Sprite happy, Color paw)
        {
            Idle = idle;
            Happy = happy;
            Paw = paw;
        }
    }

    // 모든 고양이 이동이 끝난 뒤 튜브 겹침을 풀도록 늦게 실행
    [DefaultExecutionOrder(100)]
    public class HelperCats : MonoBehaviour
    {
        /// <summary>
        /// 메인 고양이 대비 동료 고양이 크기 배율
        /// </summary>
        internal const float HelperScale = .65f;
        private const float HelperTravel = 30f;

        private const float ArcStartDeg = -60f;

        /// <summary>
        /// 동료 고양이 처음 배치 호 각도 범위 (deg)
        /// </summary>
        private const float ArcSpanDeg = 300f;

        /// <summary>
        /// 처음 배치 위치의 연못 둘레 안쪽 거리 (유닛)
        /// </summary>
        private const float RimOffset = -1.2f;

        /// <summary>
        /// 동시에 배치될 수 있는 동료 수, 처음 배치 각도 계산용
        /// </summary>
        private const int ArcSlots = 6;

        /// <summary>
        /// 겹친 튜브를 밀어내는 속도 (초당 겹침 해소 비율)
        /// </summary>
        private const float SeparationRate = 14f;

        /// <summary>
        /// 다른 고양이 튜브 근처 물고기를 노리지 않는 범위 (두 튜브 반지름 합 대비 비율)
        /// </summary>
        private const float TubeAvoidShare = .85f;

        /// <summary>
        /// 이만큼 파고들어야 새로 부딪힌 것으로 보는 겹침 깊이 (두 튜브 반지름 합 대비)
        /// </summary>
        private const float BumpEnterDepth = .96f;

        /// <summary>
        /// 이만큼 떨어져야 다음 부딪힘을 다시 받는 간격 (두 튜브 반지름 합 대비)
        /// </summary>
        private const float BumpExitDepth = 1.04f;

        /// <summary>
        /// 둘 중 하나가 대시 중일 때 부딪힘 세기
        /// </summary>
        private const float DashBumpPower = 1f;

        /// <summary>
        /// 둘 다 멈춰 있을 때 부딪힘 세기
        /// </summary>
        private const float IdleBumpPower = .55f;

        /// <summary>
        /// 다른 고양이가 노리는 지점 근처 물고기를 피하는 거리 (유닛)
        /// </summary>
        private const float ClaimRadius = 1.4f;

        /// <summary>
        /// 동료 찰박 기본 주기 기본값 (초)
        /// </summary>
        private const double DefaultBaseInterval = 3;

        /// <summary>
        /// 동료 앞발 반경 기본값 (유닛)
        /// </summary>
        private const double DefaultPawRadius = 0.6;

        /// <summary>
        /// 배치된 동료 고양이 목록
        /// </summary>
        private readonly List<MainCatMotion> _riders = new();

        /// <summary>
        /// 동료별 다음 찰박까지 지난 시간 (초)
        /// </summary>
        private readonly List<float> _timers = new();

        /// <summary>
        /// 찰박 범위 안 물고기 목록
        /// </summary>
        private readonly List<FishActor> _hits = new(8);

        /// <summary>
        /// 튜브 겹침 계산에 쓰는 고양이 목록 (메인 고양이 포함)
        /// </summary>
        private readonly List<MainCatMotion> _bodies = new(8);

        /// <summary>
        /// 플레이어 고양이 (밀리지 않음)
        /// </summary>
        private MainCatMotion _mainCat;

        /// <summary>
        /// 지금 맞닿아 있는 고양이 쌍 (한 번 부딪힌 뒤 떨어질 때까지 다시 흔들지 않음)
        /// </summary>
        private readonly HashSet<int> _touching = new();

        /// <summary>
        /// 튜브끼리 부딪혔을 때 세기(0 ~ 1)를 알리는 이벤트
        /// </summary>
        public event System.Action<float> Bumped;

        /// <summary>
        /// 동료 고양이가 물을 쳤을 때 알리는 이벤트
        /// </summary>
        public event System.Action Splashed;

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
        /// 연못 영역
        /// </summary>
        private PondArea _pond;

        /// <summary>
        /// 동료가 대시로 갈 수 있는 월드 범위
        /// </summary>
        private Rect _bounds;

        /// <summary>
        /// 동료에게 번갈아 입힐 외형 목록
        /// </summary>
        private CatSkin[] _skins;

        /// <summary>
        /// 동료가 타는 튜브 스프라이트
        /// </summary>
        private Sprite _ringSprite;

        /// <summary>
        /// 업그레이드 전 찰박 주기 (초)
        /// </summary>
        private float _baseInterval;

        /// <summary>
        /// 동료 앞발 반경 (유닛)
        /// </summary>
        private float _pawRadius;

        /// <summary>
        /// 업그레이드를 반영한 찰박 주기 (초)
        /// </summary>
        private float CatchInterval =>
            _baseInterval / (1f + (float)(_context.Upgrades.GetEffect(UpgradeEffectType.HelperSpeed) / 100d));

        private void Update()
        {
            if (_context == null || _riders.Count == 0) return;

            float dt = Time.deltaTime;
            float interval = CatchInterval;

            for (int i = 0; i < _riders.Count; i++)
            {
                _timers[i] += dt;
                if (_timers[i] < interval || _riders[i].IsDashing) continue;

                MainCatMotion rider = _riders[i];
                FishActor fish = _spawner.FindNearestCatchable(rider.Position, f => IsClaimed(f, rider))
                    ?? _spawner.FindNearestCatchable(rider.Position);

                if (fish == null) continue;

                _timers[i] = 0f;
                rider.RequestStrike(fish.transform.position, CatchKind.Helper, _pawRadius);
            }

            Separate(dt);
        }

        private bool IsClaimed(FishActor fish, MainCatMotion self)
        {
            Vector2 position = fish.transform.position;
            float claimSqr = ClaimRadius * ClaimRadius;

            foreach (MainCatMotion other in _bodies)
            {
                if (other == self) continue;
                if (other.AimPoint is Vector2 aim && (aim - position).sqrMagnitude < claimSqr) return true;

                // 다른 고양이 튜브 바로 옆 물고기로 뛰어들면 튜브가 겹치므로 피함
                Vector2 radii = (other.TubeRadii + self.TubeRadii) * TubeAvoidShare;
                Vector2 offset = position - other.TubeCenter;
                if (new Vector2(offset.x / radii.x, offset.y / radii.y).sqrMagnitude < 1f) return true;
            }
            return false;
        }

        private void Separate(float dt)
        {
            float share = 1f - Mathf.Exp(-SeparationRate * dt);

            for (int a = 0; a < _bodies.Count; a++)
            {
                for (int b = a + 1; b < _bodies.Count; b++)
                {
                    PushApart(_bodies[a], _bodies[b], share, a * 7 + b, a * _bodies.Count + b);
                }
            }
        }

        private void PushApart(MainCatMotion first, MainCatMotion second, float share, int seed, int pair)
        {
            Vector2 radii = first.TubeRadii + second.TubeRadii;
            Vector2 offset = second.TubeCenter - first.TubeCenter;
            Vector2 scaled = new(offset.x / radii.x, offset.y / radii.y);
            float depth = scaled.magnitude;

            if (depth > BumpExitDepth) _touching.Remove(pair);
            else if (depth < BumpEnterDepth && _touching.Add(pair))
            {
                float power = first.IsDashing || second.IsDashing ? DashBumpPower : IdleBumpPower;
                first.Bump(-offset, power);
                second.Bump(offset, power);
                Bumped?.Invoke(power);
            }

            if (depth >= 1f) return;

            // 완전히 겹친 경우 고양이 쌍마다 정해진 방향으로 벌림
            Vector2 direction = depth > 1e-4f ? scaled / depth : new Vector2(Mathf.Cos(seed), Mathf.Sin(seed));
            Vector2 push = new Vector2(direction.x * radii.x, direction.y * radii.y) * ((1f - depth) * share);
            bool firstFixed = first == _mainCat;
            bool secondFixed = second == _mainCat;

            if (firstFixed && secondFixed) return;
            if (firstFixed) second.Nudge(push, _bounds);
            else if (secondFixed) first.Nudge(-push, _bounds);
            else
            {
                first.Nudge(-push * .5f, _bounds);
                second.Nudge(push * .5f, _bounds);
            }
        }

        private void OnDestroy()
        {
            if (_context != null)
            {
                _context.Upgrades.Changed -= SyncCount;
            }
        }

        public void Initialize(GameContext context, FishSpawner spawner, CatchService catchService,
            PondArea pond, Rect bounds, CatSkin[] skins,
            Sprite ringSprite, MainCatMotion mainCat)
        {
            _mainCat = mainCat;
            GameTables tables = context.Tables;

            _context = context;
            _spawner = spawner;
            _catchService = catchService;
            _pond = pond;
            _bounds = bounds;
            _skins = skins;
            _ringSprite = ringSprite;
            _baseInterval = (float)tables.GetConst(GameConstKeys.HelperBaseInterval, DefaultBaseInterval);
            _pawRadius = (float)tables.GetConst(GameConstKeys.HelperPawRadius, DefaultPawRadius);
            context.Upgrades.Changed += SyncCount;
            SyncCount();
        }

        private void SyncCount()
        {
            int desired = (int)_context.Upgrades.GetEffect(UpgradeEffectType.HelperCount);

            if (desired == _riders.Count) return;

            while (_riders.Count < desired)
            {
                AddRider();
            }

            while (_riders.Count > desired)
            {
                RemoveLastRider();
            }

            StaggerTimers();
        }

        private void AddRider()
        {
            int index = _riders.Count;
            CatSkin skin = _skins[index % _skins.Length];
            var root = new GameObject($"HelperCat_{index + 1}");
            root.transform.SetParent(transform, false);
            var rider = root.AddComponent<MainCatMotion>();
            rider.Build(Camera.main, _spawner, skin.Paw.r > .5f ? 1 : 0, Color.white,
                HelperScale, HelperTravel, _ringSprite, StartPosition(index));
            rider.Struck += (point, kind, radius) => HandleStruck(rider, point, radius);
            _riders.Add(rider);
            _timers.Add(0f);
            RebuildBodies();
        }

        private Vector3 StartPosition(int index)
        {
            float angle = ArcStartDeg + ArcSpanDeg * ((index % ArcSlots) + 0.5f) / ArcSlots;
            Vector2 rim = _pond.PointOnRim(angle, RimOffset);
            float x = Mathf.Clamp(rim.x, _bounds.xMin, _bounds.xMax);
            float y = Mathf.Clamp(rim.y, _bounds.yMin, _bounds.yMax);

            return new Vector3(x, y, 0f);
        }

        private void HandleStruck(MainCatMotion rider, Vector2 point, float radius)
        {
            rider.PlaySplash(point, radius, PawSplashStyle.PickCrown());
            Splashed?.Invoke();
            _spawner.FindCatchablesInRadius(point, radius, _hits);
            if (_hits.Count == 0) return;

            if (_catchService.CatchAll(_hits, rider.transform, point, CatchKind.Helper) > 0)
            {
                rider.PlayCatch();
            }
        }

        private void RemoveLastRider()
        {
            int last = _riders.Count - 1;

            Destroy(_riders[last].gameObject);
            _riders.RemoveAt(last);
            _timers.RemoveAt(last);
            RebuildBodies();
        }

        private void RebuildBodies()
        {
            _bodies.Clear();
            _touching.Clear();
            if (_mainCat != null) _bodies.Add(_mainCat);
            _bodies.AddRange(_riders);
        }

        private void StaggerTimers()
        {
            float interval = CatchInterval;

            for (int i = 0; i < _timers.Count; i++)
            {
                _timers[i] = interval * i / _timers.Count;
            }
        }
    }
}
