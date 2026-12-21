using System.Collections.Generic;
using SplashKitty.Core;
using SplashKitty.Data;
using SplashKitty.OutGame;
using UnityEngine;
using UnityEngine.Pool;

namespace SplashKitty.InGame
{
    public class FishSpawner : MonoBehaviour
    {
        /// <summary>
        /// 생성 위치의 연못 반지름 비율
        /// </summary>
        private const float SpawnMargin = 0.75f;

        /// <summary>
        /// 희귀 등급 광채 알파
        /// </summary>
        private const float GlowAlpha = 0.55f;

        /// <summary>
        /// 광채를 켜는 최소 희귀 등급
        /// </summary>
        private const int GlowMinRank = 3;

        /// <summary>
        /// 일러스트 스프라이트에 입히는 종 색 비율
        /// </summary>
        private const float ArtTintStrength = 0.2f;

        /// <summary>
        /// 물고기 풀 기본 크기
        /// </summary>
        private const int PoolDefaultCapacity = 16;

        /// <summary>
        /// 물고기 풀 최대 크기
        /// </summary>
        private const int PoolMaxSize = 128;

        /// <summary>
        /// 기본 생성 간격 기본값 (초)
        /// </summary>
        private const double DefaultBaseSpawnInterval = 1.2;

        /// <summary>
        /// 최소 생성 간격 기본값 (초)
        /// </summary>
        private const double DefaultMinSpawnInterval = 0.2;

        /// <summary>
        /// 기본 최대 물고기 수 기본값
        /// </summary>
        private const double DefaultBaseMaxFish = 5;

        /// <summary>
        /// 물고기 수명 기본값 (초)
        /// </summary>
        private const double DefaultFishLifetime = 10;

        /// <summary>
        /// 화면에 있는 물고기 목록
        /// </summary>
        private readonly List<FishActor> _active = new();

        /// <summary>
        /// 게임 상태 묶음
        /// </summary>
        private GameContext _context;

        /// <summary>
        /// 물고기 종, 크기 결정기
        /// </summary>
        private FishRoller _roller;

        /// <summary>
        /// 연못 영역
        /// </summary>
        private PondArea _pond;

        /// <summary>
        /// 물고기 오브젝트 풀
        /// </summary>
        private ObjectPool<FishActor> _pool;

        /// <summary>
        /// 일러스트 스프라이트 목록
        /// </summary>
        private ArtCatalog _art;

        /// <summary>
        /// 다음 생성까지 지난 시간 (초)
        /// </summary>
        private float _spawnTimer;

        /// <summary>
        /// 초기화 완료 여부
        /// </summary>
        private bool _isInitialized;

        /// <summary>
        /// 업그레이드 전 생성 간격 (초)
        /// </summary>
        private double _baseSpawnInterval;

        /// <summary>
        /// 생성 간격 하한 (초)
        /// </summary>
        private double _minSpawnInterval;

        /// <summary>
        /// 업그레이드 전 최대 물고기 수
        /// </summary>
        private int _baseMaxFish;

        /// <summary>
        /// 물고기 수명 (초)
        /// </summary>
        private float _lifetime;

        /// <summary>
        /// 업그레이드를 반영한 생성 간격 (초)
        /// </summary>
        private float SpawnInterval
        {
            get
            {
                double reduction = _context.Upgrades.GetEffect(UpgradeEffectType.SpawnInterval) / 100d;
                return (float)System.Math.Max(_minSpawnInterval, _baseSpawnInterval * (1d - reduction));
            }
        }

        /// <summary>
        /// 업그레이드를 반영한 최대 물고기 수
        /// </summary>
        private int MaxFish => _baseMaxFish + (int)_context.Upgrades.GetEffect(UpgradeEffectType.MaxFish);

        private void Update()
        {
            if (!_isInitialized) return;

            float dt = Time.deltaTime;

            TickActiveFish(dt);
            _spawnTimer += dt;
            if (_spawnTimer < SpawnInterval) return;

            _spawnTimer = 0f;
            if (CountCatchable() < MaxFish)
            {
                SpawnOne();
            }
        }

        public void Initialize(GameContext context, FishRoller roller, PondArea pond, ArtCatalog art)
        {
            _art = art;
            _context = context;
            _roller = roller;
            _pond = pond;
            LoadConsts(context.Tables);
            _pool = new ObjectPool<FishActor>(CreateFish, ActivateFish, DeactivateFish, DestroyFish,
                collectionCheck: false, defaultCapacity: PoolDefaultCapacity, maxSize: PoolMaxSize);
            _isInitialized = true;
        }

        private void LoadConsts(GameTables tables)
        {
            _baseSpawnInterval = tables.GetConst(GameConstKeys.BaseSpawnInterval, DefaultBaseSpawnInterval);
            _minSpawnInterval = tables.GetConst(GameConstKeys.MinSpawnInterval, DefaultMinSpawnInterval);
            _baseMaxFish = (int)tables.GetConst(GameConstKeys.BaseMaxFish, DefaultBaseMaxFish);
            _lifetime = (float)tables.GetConst(GameConstKeys.FishLifetime, DefaultFishLifetime);
        }

        private FishActor CreateFish()
        {
            GameObject go = new("Fish");
            go.transform.SetParent(transform, false);
            FishActor fish = go.AddComponent<FishActor>();
            fish.Build();
            return fish;
        }

        private static void ActivateFish(FishActor fish) => fish.gameObject.SetActive(true);

        private static void DeactivateFish(FishActor fish)
        {
            fish.ResetForPool();
            fish.gameObject.SetActive(false);
        }

        private static void DestroyFish(FishActor fish) => Destroy(fish.gameObject);

        public void DismissAll()
        {
            foreach (FishActor fish in _active)
            {
                fish.BeginLeave();
            }
            _spawnTimer = 0f;
        }

        public void FindCatchablesInRadius(Vector2 point, float radius, List<FishActor> results)
        {
            float radiusSqr = radius * radius;

            results.Clear();
            foreach (FishActor fish in _active)
            {
                float distanceSqr = ((Vector2)fish.transform.position - point).sqrMagnitude;
                if (fish.IsCatchable && distanceSqr <= radiusSqr)
                {
                    results.Add(fish);
                }
            }
        }

        public FishActor GetRandomCatchable()
        {
            int catchable = CountCatchable();
            if (catchable == 0) return null;

            int pick = Mathf.Min((int)(_roller.NextFloat() * catchable), catchable - 1);
            foreach (FishActor fish in _active)
            {
                if (!fish.IsCatchable) continue;
                if (pick-- == 0) return fish;
            }
            return null;
        }

        private void TickActiveFish(float dt)
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                FishActor fish = _active[i];
                if (fish.Tick(dt, _roller.NextFloat())) continue;

                RemoveActiveAt(i);
                _pool.Release(fish);
            }
        }

        private void RemoveActiveAt(int index)
        {
            int last = _active.Count - 1;

            _active[index] = _active[last];
            _active.RemoveAt(last);
        }

        private int CountCatchable()
        {
            int count = 0;

            foreach (FishActor fish in _active)
            {
                if (fish.IsCatchable)
                {
                    count++;
                }
            }
            return count;
        }

        private void SpawnOne()
        {
            FishRow row = _roller.RollFish(_context.Regions.Current.id);
            if (row == null) return;

            int sizeIndex = _roller.RollSizeIndex();
            float sizeScale = _context.Tables.SizeGrades[sizeIndex].visualScale;
            Color? glow = GetGlowColor(row);
            Vector2 position = _pond.RandomPoint(SpawnMargin, _roller.NextFloat(), _roller.NextFloat());
            Sprite sprite = _art != null ? _art.Get(row.spriteKey) : null;
            Color tint = GetBodyTint(row, sprite);
            FishActor fish = _pool.Get();

            fish.Spawn(row, sprite, sizeIndex, sizeScale, tint, glow,
                position, _lifetime, _pond, _roller.NextFloat(), _roller.NextFloat());
            _active.Add(fish);
        }

        private Color? GetGlowColor(FishRow row)
        {
            RarityRow rarity = _context.Tables.GetRarity(row.rarityId);
            if (rarity.rank < GlowMinRank) return null;

            return ColorUtil.Parse(rarity.color).WithAlpha(GlowAlpha);
        }

        private static Color GetBodyTint(FishRow row, Sprite sprite)
        {
            Color speciesColor = ColorUtil.Parse(row.color);
            return sprite != null ? Color.Lerp(Color.white, speciesColor, ArtTintStrength) : speciesColor;
        }
    }
}
