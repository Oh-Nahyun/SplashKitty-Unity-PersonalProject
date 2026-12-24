using System;
using System.Collections.Generic;
using System.Linq;

namespace SplashKitty.Data
{
    public static class GameConstKeys
    {
        /// <summary>
        /// 기본 물고기 생성 간격 키
        /// </summary>
        public const string BaseSpawnInterval = "base_spawn_interval";

        /// <summary>
        /// 최소 물고기 생성 간격 키
        /// </summary>
        public const string MinSpawnInterval = "min_spawn_interval";

        /// <summary>
        /// 기본 최대 물고기 수 키
        /// </summary>
        public const string BaseMaxFish = "base_max_fish";

        /// <summary>
        /// 물고기 유지 시간 키
        /// </summary>
        public const string FishLifetime = "fish_lifetime";

        /// <summary>
        /// 기본 앞발 판정 반지름 키
        /// </summary>
        public const string BasePawRadius = "base_paw_radius";

        /// <summary>
        /// 도우미 고양이 기본 포획 간격 키
        /// </summary>
        public const string HelperBaseInterval = "helper_base_interval";

        /// <summary>
        /// 돌파 코인 비용 배율 키
        /// </summary>
        public const string BreakthroughCoinMultiplier = "breakthrough_coin_multiplier";

        /// <summary>
        /// 단계별 효과 배율 키
        /// </summary>
        public const string TierEffectMultiplier = "tier_effect_multiplier";

        /// <summary>
        /// 마일스톤 레벨 간격 키
        /// </summary>
        public const string MilestoneEvery = "milestone_every";

        /// <summary>
        /// 마일스톤 보너스 키
        /// </summary>
        public const string MilestoneBonus = "milestone_bonus";

        /// <summary>
        /// 지역 도감 완성 보너스 키
        /// </summary>
        public const string RegionCompleteBonus = "region_complete_bonus";

        /// <summary>
        /// 자동 저장 간격 키
        /// </summary>
        public const string AutosaveInterval = "autosave_interval";

        /// <summary>
        /// 콤보 유지 시간 키
        /// </summary>
        public const string ComboWindow = "combo_window";

        /// <summary>
        /// 콤보 보너스 시작 콤보 수 키
        /// </summary>
        public const string ComboBonusMin = "combo_bonus_min";

        /// <summary>
        /// 콤보 한 번당 보너스 키
        /// </summary>
        public const string ComboBonusPerStep = "combo_bonus_per_step";

        /// <summary>
        /// 콤보 보너스 상한 키
        /// </summary>
        public const string ComboBonusMax = "combo_bonus_max";

        /// <summary>
        /// 메아리 발동에 필요한 충전 수 키
        /// </summary>
        public const string EchoChargeRequired = "echo_charge_required";

        /// <summary>
        /// 메아리 발동 지연 시간 키
        /// </summary>
        public const string EchoDelay = "echo_delay";

        /// <summary>
        /// 앞발 반경 대비 메아리 반지름 배수 키
        /// </summary>
        public const string EchoRadius = "echo_radius";

        /// <summary>
        /// 자동 찰박 기본 주기 키
        /// </summary>
        public const string AutoSplashInterval = "auto_splash_interval";

        /// <summary>
        /// 자동 찰박 최소 주기 키
        /// </summary>
        public const string AutoSplashMinInterval = "auto_splash_min_interval";

        /// <summary>
        /// 직접 찰박 후 자동 찰박이 쉬는 시간 키
        /// </summary>
        public const string AutoSplashIdleDelay = "auto_splash_idle_delay";

        /// <summary>
        /// 동료 고양이 앞발 반경 키
        /// </summary>
        public const string HelperPawRadius = "helper_paw_radius";

        /// <summary>
        /// 물고기 떼가 퍼지는 반경 키
        /// </summary>
        public const string SchoolSpread = "school_spread";

        /// <summary>
        /// 첫 지역에서 피버 게이지를 채우는 데 필요한 포획 수 키
        /// </summary>
        public const string FeverGaugeCatches = "fever_gauge_catches";

        /// <summary>
        /// 다음 지역으로 갈 때마다 피버 게이지에 더 필요한 포획 수 키
        /// </summary>
        public const string FeverGaugeRegionStep = "fever_gauge_region_step";

        /// <summary>
        /// 피버 타임 지속 시간 키
        /// </summary>
        public const string FeverDuration = "fever_duration";

        /// <summary>
        /// 피버 타임 포획 가치 배율 키
        /// </summary>
        public const string FeverValueMultiplier = "fever_value_multiplier";

        /// <summary>
        /// 피버 타임 앞발 타격 시간 배율 키
        /// </summary>
        public const string FeverStrikeTimeScale = "fever_strike_time_scale";

        /// <summary>
        /// 피버 타임 다음 타격까지 대기 시간 키
        /// </summary>
        public const string FeverStrikeCooldown = "fever_strike_cooldown";
    }

    public class GameTables
    {
        /// <summary>
        /// tier 순으로 정렬한 강화 단계 목록
        /// </summary>
        private readonly List<UpgradeTierRow> _upgradeTiers;

        /// <summary>
        /// ID별 지역
        /// </summary>
        private readonly Dictionary<string, RegionRow> _regionById;

        /// <summary>
        /// ID별 희귀도
        /// </summary>
        private readonly Dictionary<string, RarityRow> _rarityById;

        /// <summary>
        /// ID별 물고기
        /// </summary>
        private readonly Dictionary<string, FishRow> _fishById;

        /// <summary>
        /// 단계 번호별 강화 단계
        /// </summary>
        private readonly Dictionary<int, UpgradeTierRow> _tierByIndex;

        /// <summary>
        /// 지역 ID별 희귀도 순 물고기 목록
        /// </summary>
        private readonly Dictionary<string, List<FishRow>> _fishByRegion;

        /// <summary>
        /// 키별 게임 상수 값
        /// </summary>
        private readonly Dictionary<string, double> _consts;

        /// <summary>
        /// order 순으로 정렬한 지역 목록
        /// </summary>
        public IReadOnlyList<RegionRow> Regions { get; }

        /// <summary>
        /// 크기 등급 목록
        /// </summary>
        public IReadOnlyList<SizeGradeRow> SizeGrades { get; }

        /// <summary>
        /// 전체 물고기 목록
        /// </summary>
        public IReadOnlyList<FishRow> Fish { get; }

        /// <summary>
        /// 강화 항목 목록
        /// </summary>
        public IReadOnlyList<UpgradeRow> Upgrades { get; }

        /// <summary>
        /// count 순으로 정렬한 도감 마일스톤 목록
        /// </summary>
        public IReadOnlyList<CollectionMilestoneRow> CollectionMilestones { get; }

        public GameTables(
            List<RegionRow> regions,
            List<RarityRow> rarities,
            List<SizeGradeRow> sizeGrades,
            List<FishRow> fish,
            List<UpgradeRow> upgrades,
            List<UpgradeTierRow> upgradeTiers,
            List<CollectionMilestoneRow> collectionMilestones,
            List<GameConstRow> consts)
        {
            Regions = regions.OrderBy(r => r.order).ToList();
            SizeGrades = sizeGrades;
            Fish = fish;
            Upgrades = upgrades;
            CollectionMilestones = collectionMilestones.OrderBy(m => m.count).ToList();
            _upgradeTiers = upgradeTiers.OrderBy(t => t.tier).ToList();

            _regionById = regions.ToDictionary(r => r.id);
            _rarityById = rarities.ToDictionary(r => r.id);
            _fishById = fish.ToDictionary(f => f.id);
            _tierByIndex = upgradeTiers.ToDictionary(t => t.tier);
            _fishByRegion = fish.GroupBy(f => f.regionId)
                .ToDictionary(g => g.Key, g => g.OrderBy(f => GetRarity(f.rarityId).rank).ToList());
            _consts = consts.ToDictionary(c => c.key, c => c.value);

            ValidateRequiredRows();
            ValidateFishReferences();
            ValidateTierReferences();
        }

        public RegionRow GetRegion(string id) => _regionById.TryGetValue(id, out RegionRow row) ? row : null;

        public RarityRow GetRarity(string id) => _rarityById.TryGetValue(id, out RarityRow row) ? row : null;

        public FishRow GetFish(string id) => _fishById.TryGetValue(id, out FishRow row) ? row : null;

        public UpgradeTierRow GetTier(int tier) => _tierByIndex.TryGetValue(tier, out UpgradeTierRow row) ? row : null;

        public IReadOnlyList<FishRow> GetFishInRegion(string regionId)
        {
            if (_fishByRegion.TryGetValue(regionId, out List<FishRow> list)) return list;
            return Array.Empty<FishRow>();
        }

        public double GetConst(string key, double fallback) => _consts.TryGetValue(key, out double value) ? value : fallback;

        private void ValidateRequiredRows()
        {
            if (Regions.Count == 0)
            {
                throw new InvalidOperationException("RegionTable이 비어 있음");
            }

            if (_upgradeTiers.Count == 0 || _upgradeTiers[0].tier != 1)
            {
                throw new InvalidOperationException("UpgradeTierTable에 1단계(tier 1) 행이 필요함");
            }
        }

        private void ValidateFishReferences()
        {
            foreach (FishRow f in Fish)
            {
                if (!_regionById.ContainsKey(f.regionId))
                {
                    throw new InvalidOperationException($"Fish '{f.id}'의 regionId '{f.regionId}'가 RegionTable에 없음");
                }

                if (!_rarityById.ContainsKey(f.rarityId))
                {
                    throw new InvalidOperationException($"Fish '{f.id}'의 rarityId '{f.rarityId}'가 RarityTable에 없음");
                }
            }
        }

        private void ValidateTierReferences()
        {
            foreach (UpgradeTierRow t in _upgradeTiers)
            {
                if (!string.IsNullOrEmpty(t.materialFishId) && !_fishById.ContainsKey(t.materialFishId))
                {
                    throw new InvalidOperationException($"Tier {t.tier}의 materialFishId '{t.materialFishId}'가 FishTable에 없음");
                }

                if (!string.IsNullOrEmpty(t.requiredRegionId) && !_regionById.ContainsKey(t.requiredRegionId))
                {
                    throw new InvalidOperationException($"Tier {t.tier}의 requiredRegionId '{t.requiredRegionId}'가 RegionTable에 없음");
                }
            }
        }
    }
}
