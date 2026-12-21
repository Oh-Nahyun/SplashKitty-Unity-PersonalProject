using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace SplashKitty.Data
{
    public class LocalTableProvider : ITableProvider
    {
        /// <summary>
        /// Resources 안 테이블 JSON 폴더 경로
        /// </summary>
        private const string Folder = "Tables/";

        public Task<GameTables> LoadAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            GameTables tables = new(
                Load<RegionRow>("regions"),
                Load<RarityRow>("rarities"),
                Load<SizeGradeRow>("size_grades"),
                Load<FishRow>("fish"),
                Load<UpgradeRow>("upgrades"),
                Load<UpgradeTierRow>("upgrade_tiers"),
                Load<CollectionMilestoneRow>("collection_milestones"),
                Load<GameConstRow>("game_const"));

            return Task.FromResult(tables);
        }

        private static List<T> Load<T>(string fileName)
        {
            TextAsset asset = Resources.Load<TextAsset>(Folder + fileName);

            if (asset == null)
            {
                throw new InvalidOperationException($"기획 데이터 파일 없음: Resources/{Folder}{fileName}.json");
            }

            TableFile<T> file = JsonUtility.FromJson<TableFile<T>>(asset.text);

            if (file?.rows == null)
            {
                throw new InvalidOperationException($"기획 데이터 파싱 실패: {fileName}.json");
            }

            return file.rows;
        }
    }
}
