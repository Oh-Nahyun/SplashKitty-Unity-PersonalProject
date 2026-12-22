using System;
using System.Collections.Generic;
using UnityEngine;

namespace SplashKitty.Data
{
    /// <summary>
    /// 테이블 이름으로 읽은 JSON을 게임 테이블로 바꿈 (내장, 서버, 캐시 데이터 공용)
    /// </summary>
    public static class TableParser
    {
        public static GameTables Parse(Func<string, string> readText) => new(
            Load<RegionRow>("regions", readText),
            Load<RarityRow>("rarities", readText),
            Load<SizeGradeRow>("size_grades", readText),
            Load<FishRow>("fish", readText),
            Load<UpgradeRow>("upgrades", readText),
            Load<UpgradeTierRow>("upgrade_tiers", readText),
            Load<CollectionMilestoneRow>("collection_milestones", readText),
            Load<GameConstRow>("game_const", readText));

        private static List<T> Load<T>(string tableName, Func<string, string> readText)
        {
            TableFile<T> file = JsonUtility.FromJson<TableFile<T>>(readText(tableName));

            if (file?.rows == null)
            {
                throw new InvalidOperationException($"기획 데이터 파싱 실패: {tableName}.json");
            }

            return file.rows;
        }
    }
}
