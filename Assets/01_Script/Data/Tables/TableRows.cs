using System;
using System.Collections.Generic;

namespace SplashKitty.Data
{
    [Serializable]
    public class TableFile<T>
    {
        /// <summary>
        /// 테이블 행 목록
        /// </summary>
        public List<T> rows = new();
    }

    [Serializable]
    public class RegionRow
    {
        /// <summary>
        /// 지역 ID
        /// </summary>
        public string id;

        /// <summary>
        /// 표시 이름
        /// </summary>
        public string name;

        /// <summary>
        /// 지역 순서
        /// </summary>
        public int order;

        /// <summary>
        /// 해금 비용 (코인)
        /// </summary>
        public double unlockCost;

        /// <summary>
        /// 포획 가치 배율
        /// </summary>
        public double valueMultiplier;

        /// <summary>
        /// 해금에 필요한 환생 횟수
        /// </summary>
        public int requiredPrestige;

        /// <summary>
        /// 물 색상 헥스 문자열
        /// </summary>
        public string waterColor;

        /// <summary>
        /// 땅 색상 헥스 문자열
        /// </summary>
        public string groundColor;

        /// <summary>
        /// 배경 틴트 색상 헥스 문자열
        /// </summary>
        public string backgroundTint;

        /// <summary>
        /// 연못 꾸밈 이름 (비어 있으면 기본 연잎 연못)
        /// </summary>
        public string pondStyle;

        /// <summary>
        /// 배경 음악 이름 (비어 있으면 음악 없음)
        /// </summary>
        public string bgm;

        /// <summary>
        /// 아직 준비 중이라 해금할 수 없는 지역인지
        /// </summary>
        public bool locked;
    }

    [Serializable]
    public class RarityRow
    {
        /// <summary>
        /// 희귀도 ID
        /// </summary>
        public string id;

        /// <summary>
        /// 표시 이름
        /// </summary>
        public string name;

        /// <summary>
        /// 희귀도 순위
        /// </summary>
        public int rank;

        /// <summary>
        /// 등장 가중치
        /// </summary>
        public float weight;

        /// <summary>
        /// 포획 가치 배율
        /// </summary>
        public double valueMultiplier;

        /// <summary>
        /// 표시 색상 헥스 문자열
        /// </summary>
        public string color;
    }

    [Serializable]
    public class SizeGradeRow
    {
        /// <summary>
        /// 크기 등급 ID
        /// </summary>
        public string id;

        /// <summary>
        /// 표시 이름
        /// </summary>
        public string name;

        /// <summary>
        /// 등장 확률 (%)
        /// </summary>
        public float probability;

        /// <summary>
        /// 포획 가치 배율
        /// </summary>
        public double valueMultiplier;

        /// <summary>
        /// 표시 크기 배율
        /// </summary>
        public float visualScale;
    }

    [Serializable]
    public class FishRow
    {
        /// <summary>
        /// 물고기 ID
        /// </summary>
        public string id;

        /// <summary>
        /// 사는 지역 ID
        /// </summary>
        public string regionId;

        /// <summary>
        /// 희귀도 ID
        /// </summary>
        public string rarityId;

        /// <summary>
        /// 표시 이름
        /// </summary>
        public string name;

        /// <summary>
        /// 몸 색상 헥스 문자열
        /// </summary>
        public string color;

        /// <summary>
        /// ArtCatalog 스프라이트 키
        /// </summary>
        public string spriteKey;
    }

    [Serializable]
    public class UpgradeRow
    {
        /// <summary>
        /// 강화 ID
        /// </summary>
        public string id;

        /// <summary>
        /// 표시 이름
        /// </summary>
        public string name;

        /// <summary>
        /// 효과 종류 키
        /// </summary>
        public string effectType;

        /// <summary>
        /// 레벨당 효과량
        /// </summary>
        public float effectPerLevel;

        /// <summary>
        /// 단계 배율 적용 여부
        /// </summary>
        public bool scalesWithTier;

        /// <summary>
        /// 1레벨 비용 (코인)
        /// </summary>
        public double baseCost;

        /// <summary>
        /// 레벨당 비용 증가율
        /// </summary>
        public double growthRate;

        /// <summary>
        /// 최대 레벨
        /// </summary>
        public int maxLevel;

        /// <summary>
        /// 효과 설명 형식 문자열
        /// </summary>
        public string descriptionFormat;

        /// <summary>
        /// ArtCatalog 아이콘 키
        /// </summary>
        public string iconKey;
    }

    [Serializable]
    public class UpgradeTierRow
    {
        /// <summary>
        /// 단계 번호
        /// </summary>
        public int tier;

        /// <summary>
        /// 이 단계의 레벨 상한
        /// </summary>
        public int levelMax;

        /// <summary>
        /// 이 단계의 비용 배율
        /// </summary>
        public double costMultiplier;

        /// <summary>
        /// 돌파 재료 물고기 ID
        /// </summary>
        public string materialFishId;

        /// <summary>
        /// 돌파 재료 물고기 수
        /// </summary>
        public int materialCount;

        /// <summary>
        /// 돌파에 필요한 해금 지역 ID
        /// </summary>
        public string requiredRegionId;

        /// <summary>
        /// 돌파에 필요한 환생 횟수
        /// </summary>
        public int requiredPrestige;
    }

    [Serializable]
    public class CollectionMilestoneRow
    {
        /// <summary>
        /// 필요한 종별 포획 수
        /// </summary>
        public int count;

        /// <summary>
        /// 도감 보너스 (%)
        /// </summary>
        public float bonusPercent;
    }

    [Serializable]
    public class GameConstRow
    {
        /// <summary>
        /// 상수 키
        /// </summary>
        public string key;

        /// <summary>
        /// 상수 값
        /// </summary>
        public double value;
    }
}
