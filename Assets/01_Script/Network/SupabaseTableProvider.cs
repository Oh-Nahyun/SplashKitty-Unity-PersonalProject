using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using SplashKitty.Data;
using UnityEngine;

namespace SplashKitty.Network
{
    /// <summary>
    /// Supabase 기획 데이터. 버전이 바뀔 때만 내려받고, 실패하면 캐시 → 내장 테이블 순으로 사용
    /// </summary>
    public class SupabaseTableProvider : ITableProvider
    {
        /// <summary>
        /// 캐시 파일 이름
        /// </summary>
        private const string CacheFileName = "tables.json";

        /// <summary>
        /// 버전 확인 함수 경로
        /// </summary>
        private const string VersionPath = "/rest/v1/rpc/game_tables_version";

        /// <summary>
        /// 전체 기획 데이터 함수 경로
        /// </summary>
        private const string TablesPath = "/rest/v1/rpc/game_tables";

        /// <summary>
        /// 서버가 살아 있는지 겸해서 보는 버전 확인 시간 제한 (초)
        /// </summary>
        private const int VersionTimeout = 5;

        [Serializable]
        private class VersionBody
        {
            public string version;
        }

        [Serializable]
        private class TableBody
        {
            public string name;
            public string json;
        }

        [Serializable]
        private class TablesBody
        {
            public string version;
            public List<TableBody> tables = new();
        }

        /// <summary>
        /// REST 클라이언트
        /// </summary>
        private readonly ApiClient _api;

        /// <summary>
        /// 내장 기본 테이블
        /// </summary>
        private readonly ITableProvider _embedded;

        /// <summary>
        /// 캐시 파일 경로
        /// </summary>
        private static string CachePath => Path.Combine(Application.persistentDataPath, CacheFileName);

        /// <summary>
        /// 마지막 불러오기에서 서버에 닿지 못한 이유 (닿았으면 null)
        /// </summary>
        public ApiException LastError { get; private set; }

        public SupabaseTableProvider(ApiClient api, ITableProvider embedded)
        {
            _api = api;
            _embedded = embedded;
        }

        public async Task<GameTables> LoadAsync(CancellationToken token)
        {
            TablesBody cache = ReadCacheOrNull();
            GameTables tables = ParseOrNull(cache);

            LastError = null;
            try
            {
                VersionBody latest = await _api.GetAsync<VersionBody>(VersionPath, token, false, 0, VersionTimeout);

                if (string.IsNullOrEmpty(latest.version)) throw new ApiException(ApiError.Server, "기획 데이터 버전이 없음");

                if (tables == null || latest.version != cache.version)
                {
                    TablesBody downloaded = await _api.GetAsync<TablesBody>(TablesPath, token);
                    GameTables fresh = ParseOrNull(downloaded);

                    if (fresh != null)
                    {
                        tables = fresh;
                        WriteCache(downloaded);
                    }
                }
            }
            catch (ApiException e)
            {
                LastError = e;
            }

            return tables ?? await _embedded.LoadAsync(token);
        }

        private static GameTables ParseOrNull(TablesBody body)
        {
            if (body == null) return null;

            try
            {
                return TableParser.Parse(name => body.tables.Find(t => t.name == name)?.json
                    ?? throw new InvalidOperationException($"기획 데이터에 {name} 테이블이 없음"));
            }
            catch (Exception e)
            {
                Debug.LogError($"[Network] 기획 데이터를 읽을 수 없어 이전 데이터 사용\n{e.Message}");
                return null;
            }
        }

        private static TablesBody ReadCacheOrNull()
        {
            try
            {
                return File.Exists(CachePath) ? JsonUtility.FromJson<TablesBody>(File.ReadAllText(CachePath)) : null;
            }
            catch (Exception e) when (e is IOException or ArgumentException)
            {
                Debug.LogWarning($"[Network] 기획 데이터 캐시를 읽지 못함\n{e.Message}");
                return null;
            }
        }

        private static void WriteCache(TablesBody body)
        {
            try
            {
                File.WriteAllText(CachePath, JsonUtility.ToJson(body));
            }
            catch (IOException e)
            {
                Debug.LogWarning($"[Network] 기획 데이터 캐시를 쓰지 못함\n{e.Message}");
            }
        }
    }
}
