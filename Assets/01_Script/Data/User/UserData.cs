using System;
using System.Collections.Generic;

namespace SplashKitty.Data
{
    [Serializable]
    public class UserData
    {
        /// <summary>
        /// 저장 횟수
        /// </summary>
        public int revision;

        /// <summary>
        /// 보유 코인
        /// </summary>
        public double coins;

        /// <summary>
        /// 회차 누적 획득 코인
        /// </summary>
        public double runTotalCoins;

        /// <summary>
        /// 환생 횟수
        /// </summary>
        public int prestigeCount;

        /// <summary>
        /// 선택한 고양이 스킨 번호
        /// </summary>
        public int catSkinIndex;

        /// <summary>
        /// 현재 지역 ID
        /// </summary>
        public string currentRegionId;

        /// <summary>
        /// 해금한 지역 ID 목록
        /// </summary>
        public List<string> unlockedRegionIds = new();

        /// <summary>
        /// 강화 항목별 상태 목록
        /// </summary>
        public List<UpgradeState> upgrades = new();

        /// <summary>
        /// 보유한 돌파 재료 물고기 목록
        /// </summary>
        public List<FishCount> materials = new();

        /// <summary>
        /// 도감 기록 목록
        /// </summary>
        public List<CollectionEntry> collection = new();

        /// <summary>
        /// 마지막 저장 시각 UTC 문자열
        /// </summary>
        public string lastSavedUtc;

        public static UserData CreateNew(string startRegionId)
        {
            UserData data = new() { currentRegionId = startRegionId };

            data.unlockedRegionIds.Add(startRegionId);
            return data;
        }
    }

    [Serializable]
    public class UpgradeState
    {
        /// <summary>
        /// 강화 ID
        /// </summary>
        public string id;

        /// <summary>
        /// 현재 레벨
        /// </summary>
        public int level;

        /// <summary>
        /// 현재 단계
        /// </summary>
        public int tier = 1;
    }

    [Serializable]
    public class FishCount
    {
        /// <summary>
        /// 물고기 ID
        /// </summary>
        public string fishId;

        /// <summary>
        /// 보유 수
        /// </summary>
        public int count;
    }

    [Serializable]
    public class CollectionEntry
    {
        /// <summary>
        /// 물고기 ID
        /// </summary>
        public string fishId;

        /// <summary>
        /// 누적 포획 수
        /// </summary>
        public int count;

        /// <summary>
        /// 잡아 본 가장 큰 크기 등급 번호
        /// </summary>
        public int maxSizeIndex = -1;
    }
}
