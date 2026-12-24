using System;
using System.Collections.Generic;
using SplashKitty.Data;
using SplashKitty.OutGame;

namespace SplashKitty.InGame
{
    public class FishRoller
    {
        /// <summary>
        /// 희귀 가중치 보너스를 받는 최소 등급
        /// </summary>
        private const int RareRank = 3;

        /// <summary>
        /// 신화 확률 보너스를 받는 최소 등급
        /// </summary>
        private const int MythicRank = 6;

        /// <summary>
        /// 크기 보너스 중 큰 등급으로 옮기는 비율
        /// </summary>
        private const float LargeShare = 1f - LargestShare;

        /// <summary>
        /// 크기 보너스 중 가장 큰 등급으로 옮기는 비율 (높이면 도감의 최대 크기가 금방 모두 왕이 됨)
        /// </summary>
        private const float LargestShare = 0.005f;

        /// <summary>
        /// 크기 보너스를 적용하는 최소 크기 등급 수
        /// </summary>
        private const int MinGradesForBonus = 3;

        /// <summary>
        /// 게임 테이블
        /// </summary>
        private readonly GameTables _tables;

        /// <summary>
        /// 업그레이드 효과 조회기
        /// </summary>
        private readonly UpgradeSystem _upgrades;

        /// <summary>
        /// 난수 생성기
        /// </summary>
        private readonly Random _random;

        /// <summary>
        /// 종별 가중치 버퍼
        /// </summary>
        private readonly List<float> _weightBuffer = new();

        /// <summary>
        /// 크기 등급별 확률 버퍼
        /// </summary>
        private readonly float[] _sizeBuffer;

        public FishRoller(GameTables tables, UpgradeSystem upgrades, int seed)
        {
            _tables = tables;
            _upgrades = upgrades;
            _random = new Random(seed);
            _sizeBuffer = new float[tables.SizeGrades.Count];
        }

        public FishRow RollFish(string regionId)
        {
            IReadOnlyList<FishRow> candidates = _tables.GetFishInRegion(regionId);
            if (candidates.Count == 0) return null;

            float total = FillFishWeights(candidates);
            float roll = NextFloat() * total;

            for (int i = 0; i < candidates.Count; i++)
            {
                roll -= _weightBuffer[i];
                if (roll <= 0f) return candidates[i];
            }
            return candidates[candidates.Count - 1];
        }

        private float FillFishWeights(IReadOnlyList<FishRow> candidates)
        {
            double rareBonus = 1d + _upgrades.GetEffect(UpgradeEffectType.RareWeight) / 100d;
            double mythicBonus = 1d + _upgrades.GetEffect(UpgradeEffectType.MythicChance) / 100d;
            float total = 0f;

            _weightBuffer.Clear();
            foreach (FishRow fish in candidates)
            {
                RarityRow rarity = _tables.GetRarity(fish.rarityId);
                double weight = rarity.weight;
                if (rarity.rank >= RareRank)
                {
                    weight *= rareBonus;
                }
                if (rarity.rank >= MythicRank)
                {
                    weight *= mythicBonus;
                }

                _weightBuffer.Add((float)weight);
                total += (float)weight;
            }
            return total;
        }

        public int RollSizeIndex()
        {
            int count = _tables.SizeGrades.Count;

            FillSizeProbabilities(count);
            float total = 0f;
            for (int i = 0; i < count; i++)
            {
                total += _sizeBuffer[i];
            }

            float roll = NextFloat() * total;
            for (int i = 0; i < count; i++)
            {
                roll -= _sizeBuffer[i];
                if (roll <= 0f) return i;
            }
            return count - 1;
        }

        private void FillSizeProbabilities(int count)
        {
            float bonus = (float)_upgrades.GetEffect(UpgradeEffectType.BigSizeChance);

            for (int i = 0; i < count; i++)
            {
                _sizeBuffer[i] = _tables.SizeGrades[i].probability;
            }
            if (bonus <= 0f || count < MinGradesForBonus) return;

            bonus = Math.Min(bonus, _sizeBuffer[0]);
            _sizeBuffer[0] -= bonus;
            _sizeBuffer[count - 2] += bonus * LargeShare;
            _sizeBuffer[count - 1] += bonus * LargestShare;
        }

        public float NextFloat() => (float)_random.NextDouble();
    }
}
