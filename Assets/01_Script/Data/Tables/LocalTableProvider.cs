using System;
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

            return Task.FromResult(TableParser.Parse(ReadText));
        }

        private static string ReadText(string fileName)
        {
            TextAsset asset = Resources.Load<TextAsset>(Folder + fileName);

            if (asset == null)
            {
                throw new InvalidOperationException($"기획 데이터 파일 없음: Resources/{Folder}{fileName}.json");
            }

            return asset.text;
        }
    }
}
