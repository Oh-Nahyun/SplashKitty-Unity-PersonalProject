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

        public CatSkin(Sprite idle, Sprite happy)
        {
            Idle = idle;
            Happy = happy;
        }
    }

    public class HelperCats : MonoBehaviour
    {
        /// <summary>
        /// 동료 고양이 배치 호 시작 각도 (deg)
        /// </summary>
        private const float ArcStartDeg = -60f;

        /// <summary>
        /// 동료 고양이 배치 호 각도 범위 (deg)
        /// </summary>
        private const float ArcSpanDeg = 300f;

        /// <summary>
        /// 연못 둘레에서 안쪽으로 들어간 거리 (유닛)
        /// </summary>
        private const float RimOffset = -0.6f;

        /// <summary>
        /// 동료 고양이 크기 (유닛)
        /// </summary>
        private const float HelperSize = 0.75f;

        /// <summary>
        /// 동료 고양이 정렬 순서
        /// </summary>
        private const int HelperSortingOrder = 5;

        /// <summary>
        /// 외형이 없을 때 임시 도형에 번갈아 칠할 색
        /// </summary>
        private static readonly Color[] Palette =
        {
            new(0.95f, 0.95f, 0.95f), new(0.35f, 0.35f, 0.38f), new(0.98f, 0.82f, 0.55f),
            new(0.75f, 0.7f, 0.65f), new(0.98f, 0.66f, 0.4f),
        };

        /// <summary>
        /// 배치된 동료 고양이 목록
        /// </summary>
        private readonly List<CatView> _cats = new();

        /// <summary>
        /// 고양이별 포획 대기 시간 (초)
        /// </summary>
        private readonly List<float> _timers = new();

        /// <summary>
        /// 한 마리 포획에 쓰는 물고기 목록
        /// </summary>
        private readonly List<FishActor> _single = new(1);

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
        /// 업그레이드 전 포획 주기 (초)
        /// </summary>
        private float _baseInterval;

        /// <summary>
        /// 동료 고양이에게 번갈아 입힐 외형 목록
        /// </summary>
        private CatSkin[] _skins;

        /// <summary>
        /// 업그레이드를 반영한 포획 주기 (초)
        /// </summary>
        private float CatchInterval =>
            _baseInterval / (1f + (float)(_context.Upgrades.GetEffect(UpgradeEffectType.HelperSpeed) / 100d));

        private void Update()
        {
            if (_context == null || _cats.Count == 0) return;

            float dt = Time.deltaTime;
            float interval = CatchInterval;

            for (int i = 0; i < _cats.Count; i++)
            {
                _timers[i] += dt;
                if (_timers[i] < interval) continue;

                FishActor fish = _spawner.GetRandomCatchable();

                if (fish == null) continue;

                _timers[i] = 0f;
                CatchSingle(_cats[i], fish);
            }
        }

        private void OnDestroy()
        {
            if (_context != null)
            {
                _context.Upgrades.Changed -= SyncCount;
            }
        }

        public void Initialize(GameContext context, FishSpawner spawner, CatchService catchService, PondArea pond,
            CatSkin[] skins)
        {
            _skins = skins;
            _context = context;
            _spawner = spawner;
            _catchService = catchService;
            _pond = pond;
            _baseInterval = (float)context.Tables.GetConst(GameConstKeys.HelperBaseInterval, 3);

            context.Upgrades.Changed += SyncCount;
            SyncCount();
        }

        private void CatchSingle(CatView cat, FishActor fish)
        {
            _single.Clear();
            _single.Add(fish);
            if (_catchService.CatchAll(_single, cat.transform, fish.transform.position, CatchKind.Helper) > 0)
            {
                cat.PlayCatch();
            }
        }

        private void SyncCount()
        {
            int desired = (int)_context.Upgrades.GetEffect(UpgradeEffectType.HelperCount);

            if (desired == _cats.Count) return;

            while (_cats.Count < desired)
            {
                AddCat();
            }

            while (_cats.Count > desired)
            {
                RemoveLastCat();
            }

            ArrangeAndStaggerTimers();
        }

        private void AddCat()
        {
            GameObject go = new($"HelperCat_{_cats.Count + 1}");

            go.transform.SetParent(transform, false);

            CatView cat = go.AddComponent<CatView>();

            if (_skins != null && _skins.Length > 0)
            {
                CatSkin skin = _skins[_cats.Count % _skins.Length];

                cat.Build(skin.Idle, skin.Happy, Color.white, HelperSize, HelperSortingOrder);
            }
            else
            {
                cat.Build(null, null, Palette[_cats.Count % Palette.Length], HelperSize, HelperSortingOrder);
            }

            _cats.Add(cat);
            _timers.Add(0f);
        }

        private void RemoveLastCat()
        {
            int last = _cats.Count - 1;

            Destroy(_cats[last].gameObject);
            _cats.RemoveAt(last);
            _timers.RemoveAt(last);
        }

        private void ArrangeAndStaggerTimers()
        {
            float interval = CatchInterval;

            for (int i = 0; i < _cats.Count; i++)
            {
                float angle = ArcStartDeg + ArcSpanDeg * (i + 0.5f) / _cats.Count;

                _cats[i].transform.position = _pond.PointOnRim(angle, RimOffset);
                _timers[i] = interval * i / _cats.Count;
            }
        }
    }
}
