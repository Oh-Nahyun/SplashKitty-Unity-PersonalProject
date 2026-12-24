using System;
using System.Collections.Generic;
using SplashKitty.Data;

namespace SplashKitty.OutGame
{
    public static class UpgradeEffectType
    {
        /// <summary>
        /// 직접 찰박(공명 포함)으로 잡은 물고기 가치 증가 (%). 자동 찰박과 동료에게는 적용하지 않음
        /// </summary>
        public const string CatchValue = "CatchValue";

        /// <summary>
        /// 앞발 범위 증가 (%)
        /// </summary>
        public const string PawRadius = "PawRadius";

        /// <summary>
        /// 큰 크기 등장 확률 증가
        /// </summary>
        public const string BigSizeChance = "BigSizeChance";

        /// <summary>
        /// 도우미 고양이 수
        /// </summary>
        public const string HelperCount = "HelperCount";

        /// <summary>
        /// 도우미 고양이 속도 증가 (%)
        /// </summary>
        public const string HelperSpeed = "HelperSpeed";

        /// <summary>
        /// 최대 물고기 수 증가
        /// </summary>
        public const string MaxFish = "MaxFish";

        /// <summary>
        /// 물고기 등장 간격 감소 (%)
        /// </summary>
        public const string SpawnInterval = "SpawnInterval";

        /// <summary>
        /// 희귀 등급 가중치 증가 (%)
        /// </summary>
        public const string RareWeight = "RareWeight";

        /// <summary>
        /// 판매가 증가 (%)
        /// </summary>
        public const string SellPrice = "SellPrice";

        /// <summary>
        /// 신화 등급 확률 증가 (%)
        /// </summary>
        public const string MythicChance = "MythicChance";

        /// <summary>
        /// 자동 찰박이 공명을 일으킬 확률, 0이면 공명 미해금 (%)
        /// </summary>
        public const string EchoChance = "EchoChance";

        /// <summary>
        /// 자동 찰박 속도 증가, 0이면 자동 찰박 미해금 (%)
        /// </summary>
        public const string AutoSplash = "AutoSplash";

        /// <summary>
        /// 한 번에 함께 등장하는 물고기 추가 수
        /// </summary>
        public const string SchoolSize = "SchoolSize";
    }

    public enum UpgradeStatus
    {
        /// <summary>
        /// 레벨업 가능
        /// </summary>
        CanLevelUp,

        /// <summary>
        /// 단계 최대 레벨 도달로 돌파 필요
        /// </summary>
        NeedBreakthrough,

        /// <summary>
        /// 최대 레벨 도달
        /// </summary>
        Maxed,
    }

    [Flags]
    public enum BreakthroughBlocker
    {
        /// <summary>
        /// 돌파 가능
        /// </summary>
        None = 0,

        /// <summary>
        /// 코인 부족
        /// </summary>
        Coins = 1 << 0,

        /// <summary>
        /// 재료 물고기 부족
        /// </summary>
        Material = 1 << 1,

        /// <summary>
        /// 필요 지역 미해금
        /// </summary>
        Region = 1 << 2,

        /// <summary>
        /// 환생 횟수 부족
        /// </summary>
        Prestige = 1 << 3,

        /// <summary>
        /// 다음 단계 없음
        /// </summary>
        NoNextTier = 1 << 4,
    }

    public class UpgradeSystem
    {
        /// <summary>
        /// 돌파 코인 배율 기본값
        /// </summary>
        private const double DefaultBreakthroughCoinMultiplier = 5;

        /// <summary>
        /// 단계당 효과 증폭 기본값
        /// </summary>
        private const double DefaultTierEffectMultiplier = 1.5;

        /// <summary>
        /// 마일스톤 레벨 간격 기본값
        /// </summary>
        private const double DefaultMilestoneEvery = 10;

        /// <summary>
        /// 마일스톤당 효과 보너스 기본값
        /// </summary>
        private const double DefaultMilestoneBonus = 0.1;

        /// <summary>
        /// 처음 단계
        /// </summary>
        private const int FirstTier = 1;

        /// <summary>
        /// 게임 테이블
        /// </summary>
        private readonly GameTables _tables;

        /// <summary>
        /// 유저 저장 데이터
        /// </summary>
        private readonly UserData _data;

        /// <summary>
        /// 비용을 내는 재화 시스템
        /// </summary>
        private readonly CurrencySystem _currency;

        /// <summary>
        /// 돌파 재료 보관함
        /// </summary>
        private readonly InventorySystem _inventory;

        /// <summary>
        /// 돌파 지역 조건을 확인하는 지역 시스템
        /// </summary>
        private readonly RegionSystem _regions;

        /// <summary>
        /// 업그레이드 ID별 저장 상태
        /// </summary>
        private readonly Dictionary<string, UpgradeState> _states = new();

        /// <summary>
        /// 효과 타입별 효과 합
        /// </summary>
        private readonly Dictionary<string, double> _effectCache = new();

        /// <summary>
        /// 돌파 코인 배율
        /// </summary>
        private readonly double _breakthroughCoinMultiplier;

        /// <summary>
        /// 단계당 효과 증폭
        /// </summary>
        private readonly double _tierEffectMultiplier;

        /// <summary>
        /// 마일스톤 레벨 간격
        /// </summary>
        private readonly int _milestoneEvery;

        /// <summary>
        /// 마일스톤당 효과 보너스
        /// </summary>
        private readonly double _milestoneBonus;

        /// <summary>
        /// 업그레이드 레벨 또는 단계 변경 이벤트
        /// </summary>
        public event Action Changed;

        public UpgradeSystem(GameTables tables, UserData data, CurrencySystem currency,
            InventorySystem inventory, RegionSystem regions)
        {
            _tables = tables;
            _data = data;
            _currency = currency;
            _inventory = inventory;
            _regions = regions;
            _breakthroughCoinMultiplier = tables.GetConst(GameConstKeys.BreakthroughCoinMultiplier, DefaultBreakthroughCoinMultiplier);
            _tierEffectMultiplier = tables.GetConst(GameConstKeys.TierEffectMultiplier, DefaultTierEffectMultiplier);
            _milestoneEvery = Math.Max(1, (int)tables.GetConst(GameConstKeys.MilestoneEvery, DefaultMilestoneEvery));
            _milestoneBonus = tables.GetConst(GameConstKeys.MilestoneBonus, DefaultMilestoneBonus);
            LoadStates();
            RebuildEffectCache();
        }

        public int GetLevel(string id) => GetOrCreateState(id).level;

        public int GetTier(string id) => GetOrCreateState(id).tier;

        public int GetLevelCap(UpgradeRow row)
        {
            UpgradeTierRow tierRow = _tables.GetTier(GetTier(row.id));
            int tierMax = tierRow?.levelMax ?? row.maxLevel;

            return Math.Min(tierMax, row.maxLevel);
        }

        public UpgradeStatus GetStatus(UpgradeRow row)
        {
            int level = GetLevel(row.id);

            if (level >= row.maxLevel) return UpgradeStatus.Maxed;
            if (level >= GetLevelCap(row)) return UpgradeStatus.NeedBreakthrough;
            return UpgradeStatus.CanLevelUp;
        }

        public double GetLevelUpCost(UpgradeRow row) => CalculateCost(row, GetLevel(row.id) + 1, GetTier(row.id));

        public bool TryLevelUp(UpgradeRow row)
        {
            if (GetStatus(row) != UpgradeStatus.CanLevelUp) return false;
            if (!_currency.TrySpend(GetLevelUpCost(row))) return false;

            GetOrCreateState(row.id).level++;
            NotifyChanged();
            return true;
        }

        public UpgradeTierRow GetNextTier(UpgradeRow row) => _tables.GetTier(GetTier(row.id) + 1);

        public double GetBreakthroughCost(UpgradeRow row)
        {
            int nextTier = GetTier(row.id) + 1;
            double nextTierFirstCost = CalculateCost(row, GetLevel(row.id) + 1, nextTier);

            return nextTierFirstCost * _breakthroughCoinMultiplier;
        }

        public BreakthroughBlocker GetBreakthroughBlockers(UpgradeRow row)
        {
            UpgradeTierRow next = GetNextTier(row);

            if (next == null) return BreakthroughBlocker.NoNextTier;

            BreakthroughBlocker blockers = BreakthroughBlocker.None;

            if (!_currency.CanAfford(GetBreakthroughCost(row)))
            {
                blockers |= BreakthroughBlocker.Coins;
            }

            if (!HasMaterial(next))
            {
                blockers |= BreakthroughBlocker.Material;
            }

            if (!IsRequiredRegionUnlocked(next))
            {
                blockers |= BreakthroughBlocker.Region;
            }

            if (_data.prestigeCount < next.requiredPrestige)
            {
                blockers |= BreakthroughBlocker.Prestige;
            }

            return blockers;
        }

        private bool HasMaterial(UpgradeTierRow tier) =>
            string.IsNullOrEmpty(tier.materialFishId) || _inventory.GetCount(tier.materialFishId) >= tier.materialCount;

        private bool IsRequiredRegionUnlocked(UpgradeTierRow tier) =>
            string.IsNullOrEmpty(tier.requiredRegionId) || _regions.IsUnlocked(tier.requiredRegionId);

        public bool TryBreakthrough(UpgradeRow row)
        {
            if (GetStatus(row) != UpgradeStatus.NeedBreakthrough) return false;
            if (GetBreakthroughBlockers(row) != BreakthroughBlocker.None) return false;

            UpgradeTierRow next = GetNextTier(row);

            if (!_currency.TrySpend(GetBreakthroughCost(row))) return false;

            if (!string.IsNullOrEmpty(next.materialFishId))
            {
                _inventory.TryConsume(next.materialFishId, next.materialCount);
            }

            GetOrCreateState(row.id).tier = next.tier;
            NotifyChanged();
            return true;
        }

        public double GetEffect(string effectType) =>
            _effectCache.TryGetValue(effectType, out double value) ? value : 0d;

        public double GetUpgradeEffect(UpgradeRow row)
        {
            UpgradeState state = GetOrCreateState(row.id);
            double effect = state.level * (double)row.effectPerLevel;

            if (row.scalesWithTier)
            {
                effect *= Math.Pow(_tierEffectMultiplier, state.tier - 1);
                effect *= 1d + _milestoneBonus * (state.level / _milestoneEvery);
            }

            return effect;
        }

        private void LoadStates()
        {
            foreach (UpgradeState state in _data.upgrades)
            {
                _states[state.id] = state;
            }

            foreach (UpgradeRow row in _tables.Upgrades)
            {
                UpgradeState state = GetOrCreateState(row.id);

                state.tier = Math.Max(FirstTier, state.tier);
                state.level = Math.Min(Math.Max(0, state.level), row.maxLevel);
            }
        }

        private void RebuildEffectCache()
        {
            _effectCache.Clear();

            foreach (UpgradeRow row in _tables.Upgrades)
            {
                _effectCache.TryGetValue(row.effectType, out double sum);
                _effectCache[row.effectType] = sum + GetUpgradeEffect(row);
            }
        }

        private UpgradeState GetOrCreateState(string id)
        {
            if (!_states.TryGetValue(id, out UpgradeState state))
            {
                state = new UpgradeState { id = id, level = 0, tier = FirstTier };
                _states[id] = state;
                _data.upgrades.Add(state);
            }

            return state;
        }

        private double CalculateCost(UpgradeRow row, int targetLevel, int tier)
        {
            double tierMultiplier = _tables.GetTier(tier)?.costMultiplier ?? 1d;

            return Math.Ceiling(row.baseCost * Math.Pow(row.growthRate, targetLevel - 1) * tierMultiplier);
        }

        private void NotifyChanged()
        {
            RebuildEffectCache();
            Changed?.Invoke();
        }
    }
}
