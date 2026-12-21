using System;
using System.Collections.Generic;
using SplashKitty.Data;

namespace SplashKitty.OutGame
{
    public class InventorySystem
    {
        /// <summary>
        /// 유저 저장 데이터
        /// </summary>
        private readonly UserData _data;

        /// <summary>
        /// 물고기 ID별 보관 수량
        /// </summary>
        private readonly Dictionary<string, FishCount> _byFish = new();

        /// <summary>
        /// 보관함 변경 이벤트
        /// </summary>
        public event Action Changed;

        public InventorySystem(UserData data)
        {
            _data = data;

            foreach (FishCount entry in data.materials)
            {
                _byFish[entry.fishId] = entry;
            }
        }

        public int GetCount(string fishId) => _byFish.TryGetValue(fishId, out FishCount entry) ? entry.count : 0;

        public void AddOne(string fishId)
        {
            if (!_byFish.TryGetValue(fishId, out FishCount entry))
            {
                entry = AddEntry(fishId);
            }

            entry.count++;
            Changed?.Invoke();
        }

        public bool TryConsume(string fishId, int amount)
        {
            if (amount <= 0) return true;
            if (!_byFish.TryGetValue(fishId, out FishCount entry) || entry.count < amount) return false;

            entry.count -= amount;
            Changed?.Invoke();
            return true;
        }

        private FishCount AddEntry(string fishId)
        {
            FishCount entry = new() { fishId = fishId };

            _byFish[fishId] = entry;
            _data.materials.Add(entry);
            return entry;
        }
    }
}
