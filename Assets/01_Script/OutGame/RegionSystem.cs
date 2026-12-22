using System;
using SplashKitty.Data;

namespace SplashKitty.OutGame
{
    public enum RegionLockReason
    {
        /// <summary>
        /// 해금 가능
        /// </summary>
        None,

        /// <summary>
        /// 코인 부족
        /// </summary>
        NotEnoughCoins,

        /// <summary>
        /// 환생 횟수 부족
        /// </summary>
        NeedPrestige,

        /// <summary>
        /// 이전 지역 미해금
        /// </summary>
        NeedPreviousRegion,

        /// <summary>
        /// 아직 준비 중인 지역
        /// </summary>
        ComingSoon,
    }

    public class RegionSystem
    {
        /// <summary>
        /// 게임 테이블
        /// </summary>
        private readonly GameTables _tables;

        /// <summary>
        /// 유저 저장 데이터
        /// </summary>
        private readonly UserData _data;

        /// <summary>
        /// 해금 비용을 내는 재화 시스템
        /// </summary>
        private readonly CurrencySystem _currency;

        /// <summary>
        /// 지역 해금 또는 현재 지역 변경 이벤트
        /// </summary>
        public event Action Changed;

        /// <summary>
        /// 현재 지역
        /// </summary>
        public RegionRow Current => _tables.GetRegion(_data.currentRegionId);

        public RegionSystem(GameTables tables, UserData data, CurrencySystem currency)
        {
            _tables = tables;
            _data = data;
            _currency = currency;
            SanitizeSavedRegions();
        }

        public bool IsUnlocked(string regionId) =>
            !string.IsNullOrEmpty(regionId) && _data.unlockedRegionIds.Contains(regionId) && !IsComingSoon(regionId);

        private bool IsComingSoon(string regionId)
        {
            RegionRow region = _tables.GetRegion(regionId);

            return region != null && region.locked;
        }

        public RegionLockReason GetUnlockBlocker(RegionRow region)
        {
            if (region.locked) return RegionLockReason.ComingSoon;
            if (!IsPreviousRegionUnlocked(region)) return RegionLockReason.NeedPreviousRegion;
            if (_data.prestigeCount < region.requiredPrestige) return RegionLockReason.NeedPrestige;
            if (!_currency.CanAfford(region.unlockCost)) return RegionLockReason.NotEnoughCoins;
            return RegionLockReason.None;
        }

        public bool TryUnlock(RegionRow region)
        {
            if (IsUnlocked(region.id)) return true;
            if (GetUnlockBlocker(region) != RegionLockReason.None) return false;
            if (!_currency.TrySpend(region.unlockCost)) return false;

            _data.unlockedRegionIds.Add(region.id);
            Changed?.Invoke();
            return true;
        }

        public bool TrySelect(RegionRow region)
        {
            if (!IsUnlocked(region.id)) return false;
            if (_data.currentRegionId == region.id) return true;

            _data.currentRegionId = region.id;
            Changed?.Invoke();
            return true;
        }

        private void SanitizeSavedRegions()
        {
            string firstId = _tables.Regions[0].id;

            _data.unlockedRegionIds.RemoveAll(id => _tables.GetRegion(id) == null);

            if (!_data.unlockedRegionIds.Contains(firstId))
            {
                _data.unlockedRegionIds.Add(firstId);
            }

            if (!IsUnlocked(_data.currentRegionId))
            {
                _data.currentRegionId = firstId;
            }
        }

        private bool IsPreviousRegionUnlocked(RegionRow region)
        {
            int index = IndexOf(region);

            if (index <= 0) return true;
            return IsUnlocked(_tables.Regions[index - 1].id);
        }

        private int IndexOf(RegionRow region)
        {
            for (int i = 0; i < _tables.Regions.Count; i++)
            {
                if (_tables.Regions[i].id == region.id) return i;
            }

            return -1;
        }
    }
}
