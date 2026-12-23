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
        /// 희귀 등급 광채 알파
        /// </summary>
        private const float GlowAlpha = 0.55f;

        /// <summary>
        /// 광채를 켜는 최소 희귀 등급
        /// </summary>
        private const int GlowMinRank = 3;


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
        /// 물고기 떼가 퍼지는 반경 기본값 (유닛)
        /// </summary>
        private const double DefaultSchoolSpread = 0.7;

        /// <summary>
        /// 물고기 떼 안에서 방향이 흩어지는 정도, 한 바퀴 대비 비율
        /// </summary>
        private const float SchoolHeadingJitter = 0.12f;

        /// <summary>
        /// 물고기 떼 안에서 속도가 흩어지는 정도
        /// </summary>
        private const float SchoolSpeedJitter = 0.3f;

        /// <summary>
        /// 같은 크기 등급 안에서 개체마다 크기가 달라지는 정도 (± 비율)
        /// </summary>
        private const float SizeJitter = 0.05f;

        /// <summary>
        /// 한 자리에서 함께 등장하는 최대 물고기 수 (무리 / 느슨 / 혼자), 넘치면 다른 자리에 나눔
        /// </summary>
        private const int SchoolGroup = 5;
        private const int LooseGroup = 3;
        private const int SolitaryGroup = 1;

        /// <summary>
        /// 물고기끼리 거리를 두기 시작하는 거리 (MainCatMotion.Unit 배수)
        /// </summary>
        private const float SeparationRadius = 42f;

        /// <summary>
        /// 같은 종끼리 거리를 두기 시작하는 거리 (무리 / 느슨), 무리 짓는 종은 더 가깝게 붙음
        /// </summary>
        private const float SchoolSeparationRadius = 30f;
        private const float LooseSeparationRadius = 36f;

        /// <summary>
        /// 같은 종을 무리 동료로 인식하는 거리 (MainCatMotion.Unit 배수)
        /// </summary>
        private const float FlockRadius = 120f;

        /// <summary>
        /// 무리 중심으로 모이는 힘 (무리 / 느슨)
        /// </summary>
        private const float SchoolCohesion = .6f;
        private const float LooseCohesion = .25f;

        /// <summary>
        /// 무리와 방향을 맞추는 힘 (무리 / 느슨)
        /// </summary>
        private const float SchoolAlignment = .8f;
        private const float LooseAlignment = .3f;

        /// <summary>
        /// 화면에 있는 물고기 목록
        /// </summary>
        private readonly List<FishActor> _active = new();

        /// <summary>
        /// 이웃 계산에 쓰는 물고기 한 마리의 이번 프레임 값
        /// </summary>
        private struct Neighbor
        {
            public FishActor Fish;
            public Vector2 Position;
            public Vector2 Direction;
            public float Scale;

            /// <summary>
            /// 무리 번호 (혼자 다니는 물고기는 NoGroup)
            /// </summary>
            public int Group;

            /// <summary>
            /// 같은 칸에 먼저 들어온 물고기, 같은 무리에 먼저 들어온 물고기 (없으면 None)
            /// </summary>
            public int NextInCell, NextInGroup;

            /// <summary>
            /// 겹친 물고기에게서 밀려나는 방향의 합
            /// </summary>
            public Vector2 Separation;

            /// <summary>
            /// 가까운 무리의 위치 합, 방향 합, 수
            /// </summary>
            public Vector2 MatePositions, MateDirections;
            public int MateCount;
        }

        /// <summary>
        /// 이어지는 물고기가 없음을 나타내는 번호
        /// </summary>
        private const int None = -1;

        /// <summary>
        /// 무리 없이 혼자 다니는 물고기의 무리 번호
        /// </summary>
        private const int NoGroup = 0;

        /// <summary>
        /// 이웃 계산 대상 물고기 (매 프레임 다시 채움)
        /// </summary>
        private Neighbor[] _neighbors = new Neighbor[PoolDefaultCapacity];

        /// <summary>
        /// 연못을 나눈 칸마다 마지막으로 들어온 물고기 번호
        /// </summary>
        private int[] _cells = new int[0];

        /// <summary>
        /// 무리 번호마다 마지막으로 들어온 물고기 번호
        /// </summary>
        private readonly Dictionary<int, int> _groups = new();

        /// <summary>
        /// 마지막으로 부여한 무리 번호
        /// </summary>
        private int _groupCounter;

        /// <summary>
        /// 지역 분위기에 맞춰 물고기에 입히는 색
        /// </summary>
        private Color _tint = Color.white;

        /// <summary>
        /// 게임 상태 묶음
        /// </summary>
        private GameContext _context;

        /// <summary>
        /// 물고기 종, 크기 결정기
        /// </summary>
        private FishRoller _roller;


        /// <summary>
        /// 물고기 오브젝트 풀
        /// </summary>
        private ObjectPool<FishActor> _pool;


        /// <summary>
        /// 다음 생성까지 지난 시간 (초)
        /// </summary>
        private float _spawnTimer;

        /// <summary>
        /// 물고기 떼가 퍼지는 반경 (유닛)
        /// </summary>
        private float _schoolSpread;

        /// <summary>
        /// 초기화 완료 여부
        /// </summary>
        private bool _isInitialized;
        private MainCatMotion _cat;
        public void BindCat(MainCatMotion cat)
        {
            _cat = cat;
            Vector2[] starts = { new(.08f,.18f), new(.26f,.05f), new(.71f,.07f), new(.95f,.27f),
                new(.22f,.49f), new(.8f,.47f), new(.43f,.78f), new(.12f,.85f), new(.89f,.85f), new(.63f,.94f) };
            int count = MaxFish;
            for (int i = 0; i < count; i++)
            {
                if (i >= starts.Length) { SpawnSchool(1); continue; }
                var row = _roller.RollFish(_context.Regions.Current.id);
                if (row == null) continue;
                Vector2 p = starts[i];
                p.y = 1 - p.y;
                SpawnFish(row, Rect.NormalizedToPoint(cat.Water,p), _roller.NextFloat(), _roller.NextFloat(), ++_groupCounter);
            }
        }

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
        private int MaxFish => _baseMaxFish + (int)_context.Upgrades.GetEffect(UpgradeEffectType.MaxFish) + SchoolExtra;

        /// <summary>
        /// 한 번에 함께 등장하는 물고기 추가 수
        /// </summary>
        private int SchoolExtra => (int)_context.Upgrades.GetEffect(UpgradeEffectType.SchoolSize);

        private void Update()
        {
            if (!_isInitialized) return;

            float dt = Time.deltaTime;

            TickActiveFish(dt);
            _spawnTimer += dt;
            if (_spawnTimer < SpawnInterval) return;

            _spawnTimer = 0f;

            int room = MaxFish - CountCatchable();

            if (room > 0)
            {
                SpawnSchool(Mathf.Min(1 + SchoolExtra, room));
            }
        }

        public void Initialize(GameContext context, FishRoller roller)
        {
            _context = context;
            _roller = roller;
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
            _schoolSpread = (float)tables.GetConst(GameConstKeys.SchoolSpread, DefaultSchoolSpread);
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
            results.Clear();
            foreach (FishActor fish in _active)
            {
                Vector2 delta = (Vector2)fish.transform.position - point;
                delta.y *= 1.12f;
                float reach = radius + fish.CatchReach;
                if (fish.IsCatchable && delta.sqrMagnitude <= reach * reach)
                {
                    results.Add(fish);
                }
            }
        }

        public FishActor FindNearestCatchable(Vector2 point)
        {
            FishActor nearest = null;
            float nearestSqr = float.MaxValue;

            foreach (FishActor fish in _active)
            {
                float distanceSqr = ((Vector2)fish.transform.position - point).sqrMagnitude;

                if (!fish.IsCatchable || distanceSqr >= nearestSqr) continue;

                nearest = fish;
                nearestSqr = distanceSqr;
            }
            return nearest;
        }

        public FishActor FindNearestCatchable(Vector2 point, System.Func<FishActor, bool> excluded)
        {
            FishActor nearest = null;
            float nearestSqr = float.MaxValue;

            foreach (FishActor fish in _active)
            {
                float distanceSqr = ((Vector2)fish.transform.position - point).sqrMagnitude;

                if (!fish.IsCatchable || distanceSqr >= nearestSqr || excluded(fish)) continue;

                nearest = fish;
                nearestSqr = distanceSqr;
            }
            return nearest;
        }

        public void SetTint(Color tint)
        {
            _tint = tint;
            foreach (FishActor fish in _active)
            {
                fish.Tint = tint;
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
            UpdateNeighbors();
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                FishActor fish = _active[i];
                if (fish.Tick(dt)) continue;

                RemoveActiveAt(i);
                _pool.Release(fish);
            }
        }

        /// <summary>
        /// 가까운 물고기끼리 밀어내는 방향과, 같은 종 무리로 모이는 방향을 계산
        /// </summary>
        private void UpdateNeighbors()
        {
            foreach (FishActor fish in _active)
            {
                fish.Separation = fish.Flock = fish.FlockPull = Vector2.zero;
            }
            if (_active.Count < 2 || _cat == null) return;

            int count = CollectNeighbors(out float maxScale);
            float unit = _cat.Unit;

            SeparateNearby(count, unit, SeparationRadius * unit * maxScale);
            GatherGroups(count, FlockRadius * unit);
            ApplyNeighbors(count, FlockRadius * unit);
        }

        // transform을 읽는 비용이 크므로 물고기마다 한 번만 읽어 둠
        private int CollectNeighbors(out float maxScale)
        {
            if (_neighbors.Length < _active.Count) _neighbors = new Neighbor[_active.Count * 2];

            int count = 0;
            maxScale = 0f;
            foreach (FishActor fish in _active)
            {
                if (!fish.IsCatchable) continue;

                _neighbors[count++] = new Neighbor
                {
                    Fish = fish,
                    Position = fish.transform.position,
                    Direction = fish.Direction,
                    Scale = fish.Scale,
                    Group = fish.Social == FishSocial.Solitary ? NoGroup : fish.GroupId,
                };
                maxScale = Mathf.Max(maxScale, fish.Scale);
            }
            return count;
        }

        // 칸 크기가 가장 먼 밀어내기 거리와 같으므로, 자기 칸과 둘레 8칸만 보면 됨
        private void SeparateNearby(int count, float unit, float cellSize)
        {
            if (cellSize <= 0f) return;

            Rect water = _cat.Water;
            int columns = Mathf.FloorToInt(water.width / cellSize) + 1;
            int rows = Mathf.FloorToInt(water.height / cellSize) + 1;

            if (_cells.Length < columns * rows) _cells = new int[columns * rows];
            System.Array.Fill(_cells, None, 0, columns * rows);

            for (int i = 0; i < count; i++)
            {
                ref Neighbor fish = ref _neighbors[i];
                int column = Mathf.Clamp((int)((fish.Position.x - water.xMin) / cellSize), 0, columns - 1);
                int row = Mathf.Clamp((int)((fish.Position.y - water.yMin) / cellSize), 0, rows - 1);
                int lastColumn = Mathf.Min(column + 1, columns - 1);
                int lastRow = Mathf.Min(row + 1, rows - 1);

                // 먼저 들어온 물고기하고만 비교해 한 쌍을 한 번씩만 계산
                for (int y = Mathf.Max(row - 1, 0); y <= lastRow; y++)
                {
                    for (int x = Mathf.Max(column - 1, 0); x <= lastColumn; x++)
                    {
                        for (int j = _cells[y * columns + x]; j != None; j = _neighbors[j].NextInCell)
                        {
                            Separate(ref _neighbors[j], ref fish, unit, i + j);
                        }
                    }
                }

                ref int cell = ref _cells[row * columns + column];
                fish.NextInCell = cell;
                cell = i;
            }
        }

        private static void Separate(ref Neighbor a, ref Neighbor b, float unit, int pair)
        {
            // Bigger fish keep more room, smaller ones swim closer together.
            float radius = unit * (a.Scale + b.Scale) * .5f * PairRadius(a, b);
            Vector2 gap = a.Position - b.Position;
            float sqrDistance = gap.sqrMagnitude;
            if (sqrDistance >= radius * radius) return;

            float distance = Mathf.Sqrt(sqrDistance);
            // Exactly stacked fish get a stable sideways split instead of a zero vector.
            Vector2 direction = distance > 1e-4f ? gap / distance : new Vector2(Mathf.Cos(pair), Mathf.Sin(pair));
            Vector2 push = direction * (1f - distance / radius);
            a.Separation += push;
            b.Separation -= push;
        }

        private static float PairRadius(in Neighbor a, in Neighbor b)
        {
            if (a.Group == NoGroup || a.Group != b.Group) return SeparationRadius;

            return a.Fish.Social == FishSocial.School ? SchoolSeparationRadius : LooseSeparationRadius;
        }

        // Only fish that spawned together flock, so separate schools of one species stay apart.
        private void GatherGroups(int count, float flockRadius)
        {
            float sqrRadius = flockRadius * flockRadius;

            _groups.Clear();
            for (int i = 0; i < count; i++)
            {
                ref Neighbor fish = ref _neighbors[i];
                if (fish.Group == NoGroup) continue;

                int last = _groups.TryGetValue(fish.Group, out int found) ? found : None;
                for (int j = last; j != None; j = _neighbors[j].NextInGroup)
                {
                    ref Neighbor mate = ref _neighbors[j];
                    if ((mate.Position - fish.Position).sqrMagnitude >= sqrRadius) continue;

                    fish.MatePositions += mate.Position;
                    fish.MateDirections += mate.Direction;
                    fish.MateCount++;
                    mate.MatePositions += fish.Position;
                    mate.MateDirections += fish.Direction;
                    mate.MateCount++;
                }
                fish.NextInGroup = last;
                _groups[fish.Group] = i;
            }
        }

        private void ApplyNeighbors(int count, float flockRadius)
        {
            for (int i = 0; i < count; i++)
            {
                ref Neighbor neighbor = ref _neighbors[i];
                FishActor fish = neighbor.Fish;

                fish.Separation = neighbor.Separation;
                if (neighbor.MateCount == 0) continue;

                bool school = fish.Social == FishSocial.School;
                Vector2 pull = (neighbor.MatePositions / neighbor.MateCount - neighbor.Position) / flockRadius;
                Vector2 align = neighbor.MateDirections / neighbor.MateCount;

                fish.FlockPull = Vector2.ClampMagnitude(pull, 1f);
                fish.Flock = fish.FlockPull * (school ? SchoolCohesion : LooseCohesion)
                    + align * (school ? SchoolAlignment : LooseAlignment);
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

        private void SpawnSchool(int count)
        {
            FishRow row = _roller.RollFish(_context.Regions.Current.id);
            if (row == null) return;

            // Split into species-sized groups (schooling fish together, solitary fish alone), each at its own open spot.
            while (count > 0)
            {
                int group = Mathf.Min(count, GroupSize(row));
                SpawnGroup(row, group);
                count -= group;
            }
        }

        private static int GroupSize(FishRow row) => FishActor.GetSocial(row.spriteKey) switch
        {
            FishSocial.School => SchoolGroup,
            FishSocial.Solitary => SolitaryGroup,
            _ => LooseGroup,
        };

        private void SpawnGroup(FishRow row, int count)
        {
            Rect water = _cat.Water;
            Vector2 center = water.center;
            float best = -float.MaxValue;
            for (int n = 0; n < 14; n++)
            {
                Vector2 candidate = Rect.NormalizedToPoint(water, new Vector2(_roller.NextFloat(), _roller.NextFloat()));
                float gap = Vector2.Distance(candidate, _cat.Position + Vector2.up * (62*_cat.Unit)) - 74*_cat.Unit;
                var nearest = FindNearestCatchable(candidate);
                if (nearest) gap = Mathf.Min(gap, Vector2.Distance(nearest.transform.position, candidate));
                if (gap > best) { best = gap; center = candidate; }
                if (best > 46*_cat.Unit) break;
            }
            float heading = _roller.NextFloat();
            float speed = _roller.NextFloat();

            int groupId = ++_groupCounter;
            SpawnFish(row, center, heading, speed, groupId);
            for (int i = 1; i < count; i++)
            {
                SpawnFish(row, center + RandomSchoolOffset(), Mathf.Repeat(heading + Jitter(SchoolHeadingJitter), 1f),
                    Mathf.Clamp01(speed + Jitter(SchoolSpeedJitter)), groupId);
            }
        }

        private Vector2 RandomSchoolOffset()
        {
            float angle = _roller.NextFloat() * Mathf.PI * 2f;
            float distance = Mathf.Sqrt(_roller.NextFloat()) * _schoolSpread;

            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
        }

        private float Jitter(float amount) => (_roller.NextFloat() * 2f - 1f) * amount;

        private void SpawnFish(FishRow row, Vector2 position, float headingRandom, float speedRandom, int groupId)
        {
            int sizeIndex = _roller.RollSizeIndex();
            float sizeScale = _context.Tables.SizeGrades[sizeIndex].visualScale * (1f + Jitter(SizeJitter));
            RarityRow rarity = _context.Tables.GetRarity(row.rarityId);
            FishActor fish = _pool.Get();

            fish.Tint = _tint;
            fish.GroupId = groupId;
            fish.Spawn(row, sizeIndex, sizeScale, rarity.rank, GetGlowColor(rarity),
                position, _lifetime, _cat, headingRandom, speedRandom);
            _active.Add(fish);
        }

        private static Color? GetGlowColor(RarityRow rarity)
        {
            if (rarity.rank < GlowMinRank) return null;

            return ColorUtil.Parse(rarity.color).WithAlpha(GlowAlpha);
        }

    }
}
