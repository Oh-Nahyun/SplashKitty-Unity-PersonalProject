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

    public class HelperCats : MonoBehaviour
    {
        /// <summary>
        /// 메인 고양이 대비 동료 고양이 크기 배율
        /// </summary>
        private const float HelperScale = 0.6f;

        /// <summary>
        /// 메인 고양이 크기, 동료 크기 계산 기준 (유닛)
        /// </summary>
        private const float MainCatSize = 2.1f;

        /// <summary>
        /// 메인 고양이 기준 튜브 폭 (유닛)
        /// </summary>
        private const float RingWidth = 3.8f;

        /// <summary>
        /// 메인 고양이 기준 고양이 아래 튜브 높이 (유닛)
        /// </summary>
        private const float RingOffsetY = -0.6f;

        /// <summary>
        /// 동료 고양이 정렬 순서, 튜브는 하나 아래
        /// </summary>
        private const int HelperSortingOrder = 3;

        /// <summary>
        /// 동료 고양이 대시 속도 (유닛/초)
        /// </summary>
        private const float HelperDashSpeed = 9f;

        /// <summary>
        /// 동료 고양이 처음 배치 호 시작 각도 (deg)
        /// </summary>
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
        private readonly List<CatRider> _riders = new();

        /// <summary>
        /// 동료별 다음 찰박까지 지난 시간 (초)
        /// </summary>
        private readonly List<float> _timers = new();

        /// <summary>
        /// 찰박 범위 안 물고기 목록
        /// </summary>
        private readonly List<FishActor> _hits = new(8);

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

                FishActor fish = _spawner.FindNearestCatchable(_riders[i].Position);

                if (fish == null) continue;

                _timers[i] = 0f;
                _riders[i].RequestStrike(fish.transform.position, CatchKind.Helper, _pawRadius);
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
            SplashEffects splashes, PondArea pond, Rect bounds, CatSkin[] skins,
            Sprite ringSprite)
        {
            GameTables tables = context.Tables;

            _context = context;
            _spawner = spawner;
            _catchService = catchService;
            _splashes = splashes;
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
            FloatBobbing floatRoot = new GameObject($"HelperCat_{index + 1}").AddComponent<FloatBobbing>();
            Transform root = floatRoot.transform;
            PawStrikeView paw = new GameObject($"HelperPaw_{index + 1}").AddComponent<PawStrikeView>();
            CatRider rider = floatRoot.gameObject.AddComponent<CatRider>();

            root.SetParent(transform, false);
            paw.transform.SetParent(transform, false);
            floatRoot.SetOrigin(StartPosition(index));
            CreateRing(root);

            CatView cat = CreateCat(root, skin);

            paw.Initialize(root, null, null, HelperScale, HelperSortingOrder);
            paw.SetFurColor(skin.Paw);
            rider.Initialize(floatRoot, cat, paw, _splashes, _bounds, HelperDashSpeed);
            rider.Struck += (point, kind, radius) => HandleStruck(rider, point, radius);
            _riders.Add(rider);
            _timers.Add(0f);
        }

        private Vector3 StartPosition(int index)
        {
            float angle = ArcStartDeg + ArcSpanDeg * ((index % ArcSlots) + 0.5f) / ArcSlots;
            Vector2 rim = _pond.PointOnRim(angle, RimOffset);
            float x = Mathf.Clamp(rim.x, _bounds.xMin, _bounds.xMax);
            float y = Mathf.Clamp(rim.y, _bounds.yMin, _bounds.yMax);

            return new Vector3(x, y, 0f);
        }

        private void CreateRing(Transform parent)
        {
            if (_ringSprite == null) return;

            SpriteRenderer ring = new GameObject("SwimRing").AddComponent<SpriteRenderer>();
            Transform ringTransform = ring.transform;

            ringTransform.SetParent(parent, false);
            ringTransform.localPosition = new Vector3(0f, RingOffsetY * HelperScale, 0f);
            ringTransform.localScale = Vector3.one * (RingWidth * HelperScale / _ringSprite.bounds.size.x);
            ring.sprite = _ringSprite;
            ring.sortingOrder = HelperSortingOrder - 1;
        }

        private static CatView CreateCat(Transform parent, CatSkin skin)
        {
            CatView cat = new GameObject("Cat").AddComponent<CatView>();

            cat.transform.SetParent(parent, false);
            cat.Build(skin.Idle, skin.Happy, Color.white, MainCatSize * HelperScale, HelperSortingOrder);
            return cat;
        }

        private void HandleStruck(CatRider rider, Vector2 point, float radius)
        {
            _splashes.PlayPawSplash(point, radius);
            _spawner.FindCatchablesInRadius(point, radius, _hits);
            if (_hits.Count == 0) return;

            if (_catchService.CatchAll(_hits, rider.Cat.transform, point, CatchKind.Helper) > 0)
            {
                rider.Cat.PlayCatch();
            }
        }

        private void RemoveLastRider()
        {
            int last = _riders.Count - 1;

            Destroy(_riders[last].gameObject);
            Destroy(_riders[last].Paw.gameObject);
            _riders.RemoveAt(last);
            _timers.RemoveAt(last);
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
