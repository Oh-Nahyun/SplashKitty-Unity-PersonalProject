using System;
using System.Collections.Generic;
using SplashKitty.Data;

namespace SplashKitty.OutGame
{
    public class CollectionSystem
    {
        /// <summary>
        /// 지역 완성 보너스 기본값 (%)
        /// </summary>
        private const double DefaultRegionCompleteBonus = 20;

        /// <summary>
        /// 게임 테이블
        /// </summary>
        private readonly GameTables _tables;

        /// <summary>
        /// 유저 저장 데이터
        /// </summary>
        private readonly UserData _data;

        /// <summary>
        /// 물고기 ID별 도감 항목
        /// </summary>
        private readonly Dictionary<string, CollectionEntry> _byFish = new();

        /// <summary>
        /// 도감 변경 이벤트
        /// </summary>
        public event Action Changed;

        /// <summary>
        /// 지역 완성 보너스 (%)
        /// </summary>
        public double RegionCompleteBonusPercent { get; }

        /// <summary>
        /// 지금까지 잡은 물고기 총 수
        /// </summary>
        public long TotalCaught { get; private set; }

        /// <summary>
        /// 발견한 종 수
        /// </summary>
        public int DiscoveredCount
        {
            get
            {
                int count = 0;

                foreach (CollectionEntry entry in _byFish.Values)
                {
                    if (entry.count > 0) count++;
                }

                return count;
            }
        }

        public CollectionSystem(GameTables tables, UserData data)
        {
            _tables = tables;
            _data = data;
            RegionCompleteBonusPercent = tables.GetConst(GameConstKeys.RegionCompleteBonus, DefaultRegionCompleteBonus);

            foreach (CollectionEntry entry in data.collection)
            {
                _byFish[entry.fishId] = entry;
                TotalCaught += entry.count;
            }
        }

        public CollectionEntry GetEntry(string fishId) =>
            _byFish.TryGetValue(fishId, out CollectionEntry entry) ? entry : null;

        public bool IsDiscovered(string fishId) => GetEntry(fishId)?.count > 0;

        public bool Register(string fishId, int sizeIndex)
        {
            bool isNewSpecies = !_byFish.TryGetValue(fishId, out CollectionEntry entry);

            if (isNewSpecies)
            {
                entry = AddEntry(fishId);
            }

            entry.count++;
            TotalCaught++;
            entry.maxSizeIndex = Math.Max(entry.maxSizeIndex, sizeIndex);
            Changed?.Invoke();
            return isNewSpecies;
        }

        public double GetSpeciesBonusPercent(string fishId)
        {
            int count = GetEntry(fishId)?.count ?? 0;
            double bonus = 0;

            foreach (CollectionMilestoneRow milestone in _tables.CollectionMilestones)
            {
                if (count < milestone.count) break;
                bonus = milestone.bonusPercent;
            }

            return bonus;
        }

        public double GetTotalBonusPercent(FishRow fish)
        {
            double bonus = GetSpeciesBonusPercent(fish.id);

            if (IsRegionComplete(fish.regionId))
            {
                bonus += RegionCompleteBonusPercent;
            }

            return bonus;
        }

        public bool IsRegionComplete(string regionId)
        {
            IReadOnlyList<FishRow> fishList = _tables.GetFishInRegion(regionId);

            if (fishList.Count == 0) return false;

            foreach (FishRow fish in fishList)
            {
                if (!IsDiscovered(fish.id)) return false;
            }

            return true;
        }

        private CollectionEntry AddEntry(string fishId)
        {
            CollectionEntry entry = new() { fishId = fishId };

            _byFish[fishId] = entry;
            _data.collection.Add(entry);
            return entry;
        }
    }
}
