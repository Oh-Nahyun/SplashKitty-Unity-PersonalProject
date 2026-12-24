using System;
using SplashKitty.Data;

namespace SplashKitty.OutGame
{
    public readonly struct CatchResult
    {
        /// <summary>
        /// 잡은 물고기
        /// </summary>
        public readonly FishRow Fish;

        /// <summary>
        /// 잡은 물고기 등급
        /// </summary>
        public readonly RarityRow Rarity;

        /// <summary>
        /// 판매 코인
        /// </summary>
        public readonly double Value;

        /// <summary>
        /// 처음 발견한 종 여부
        /// </summary>
        public readonly bool IsNewSpecies;

        public CatchResult(FishRow fish, RarityRow rarity, double value, bool isNewSpecies)
        {
            Fish = fish;
            Rarity = rarity;
            Value = value;
            IsNewSpecies = isNewSpecies;
        }
    }

    public class GameContext
    {
        /// <summary>
        /// 저장이 필요한 변경 이벤트
        /// </summary>
        public event Action Changed;

        /// <summary>
        /// 물고기 포획 이벤트
        /// </summary>
        public event Action<CatchResult> FishCaught;

        /// <summary>
        /// 게임 테이블
        /// </summary>
        public GameTables Tables { get; }

        /// <summary>
        /// 유저 저장 데이터
        /// </summary>
        public UserData Data { get; }

        /// <summary>
        /// 재화 시스템
        /// </summary>
        public CurrencySystem Currency { get; }

        /// <summary>
        /// 돌파 재료 보관함
        /// </summary>
        public InventorySystem Inventory { get; }

        /// <summary>
        /// 도감 시스템
        /// </summary>
        public CollectionSystem Collection { get; }

        /// <summary>
        /// 지역 시스템
        /// </summary>
        public RegionSystem Regions { get; }

        /// <summary>
        /// 업그레이드 시스템
        /// </summary>
        public UpgradeSystem Upgrades { get; }

        public GameContext(GameTables tables, UserData data)
        {
            Tables = tables;
            Data = data;
            Currency = new CurrencySystem(data);
            Inventory = new InventorySystem(data);
            Collection = new CollectionSystem(tables, data);
            Regions = new RegionSystem(tables, data, Currency);
            Upgrades = new UpgradeSystem(tables, data, Currency, Inventory, Regions);
            SubscribeSystemChanges();
        }

        /// <summary>
        /// 잡은 물고기의 코인을 지급하고 도감, 재료에 기록 (isDirect는 직접 찰박이나 그 공명으로 잡았는지 여부)
        /// </summary>
        public CatchResult ResolveCatch(FishRow fish, int sizeIndex, bool isDirect)
        {
            double value = CalculateValue(fish, sizeIndex, isDirect);
            bool isNewSpecies = Collection.Register(fish.id, sizeIndex);

            Inventory.AddOne(fish.id);
            Currency.Add(value);

            CatchResult result = new(fish, Tables.GetRarity(fish.rarityId), value, isNewSpecies);

            FishCaught?.Invoke(result);
            return result;
        }

        private void SubscribeSystemChanges()
        {
            Currency.Changed += RaiseChanged;
            Inventory.Changed += RaiseChanged;
            Collection.Changed += RaiseChanged;
            Regions.Changed += RaiseChanged;
            Upgrades.Changed += RaiseChanged;
        }

        private void RaiseChanged() => Changed?.Invoke();

        private double CalculateValue(FishRow fish, int sizeIndex, bool isDirect)
        {
            double value = CalculateBaseValue(fish, sizeIndex);

            if (isDirect) value *= ToMultiplier(Upgrades.GetEffect(UpgradeEffectType.CatchValue));
            value *= ToMultiplier(Upgrades.GetEffect(UpgradeEffectType.SellPrice));
            value *= ToMultiplier(Collection.GetTotalBonusPercent(fish));
            return value;
        }

        private double CalculateBaseValue(FishRow fish, int sizeIndex)
        {
            RegionRow region = Tables.GetRegion(fish.regionId);
            RarityRow rarity = Tables.GetRarity(fish.rarityId);
            SizeGradeRow size = Tables.SizeGrades[sizeIndex];

            return region.valueMultiplier * rarity.valueMultiplier * size.valueMultiplier;
        }

        private static double ToMultiplier(double percent) => 1d + percent / 100d;
    }
}
