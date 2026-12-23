using System;
using System.Threading;
using System.Threading.Tasks;
using SplashKitty.Data;
using UnityEngine;

namespace SplashKitty.Network
{
    /// <summary>
    /// Supabase user_saves 표에 저장하는 유저 데이터 (본인 행만 읽고 쓸 수 있음)
    /// </summary>
    public class SupabaseUserDataService : IUserDataService
    {
        /// <summary>
        /// 유저 데이터 불러오기 함수 경로
        /// </summary>
        private const string LoadPath = "/rest/v1/rpc/load_user_save";

        /// <summary>
        /// 유저 데이터 저장 함수 경로
        /// </summary>
        private const string StorePath = "/rest/v1/rpc/store_user_save";

        // 유저 데이터는 문자열로 감싸 주고받아 서버가 클라이언트 필드 구성을 몰라도 되게 함
        [Serializable]
        private class StoreBody
        {
            public int p_base_revision;
            public string p_save_id;
            public string p_data;
        }

        [Serializable]
        private class SaveBody
        {
            public int revision;
            public string saveId;
            public string data;
        }

        /// <summary>
        /// REST 클라이언트
        /// </summary>
        private readonly ApiClient _api;

        public SupabaseUserDataService(ApiClient api)
        {
            _api = api;
        }

        public async Task<ServerSave> FetchAsync(CancellationToken token)
        {
            SaveBody body = await _api.GetAsync<SaveBody>(LoadPath, token, true);

            return new ServerSave(body.revision, body.saveId, ParseData(body));
        }

        public async Task<int> SaveAsync(int baseRevision, string saveId, string dataJson, CancellationToken token)
        {
            StoreBody request = new() { p_base_revision = baseRevision, p_save_id = saveId, p_data = dataJson };
            // 같은 saveId는 서버가 한 번만 처리하므로 다시 보내도 됨
            SaveBody response = await _api.PostAsync<SaveBody>(StorePath, request, token, true, true);

            return response.revision;
        }

        private static UserData ParseData(SaveBody body)
        {
            if (body.revision <= 0) return null;

            UserData data = null;

            try
            {
                data = JsonUtility.FromJson<UserData>(body.data);
            }
            catch (ArgumentException)
            {
            }

            // 빈 데이터로 시작하면 진행이 덮어써지므로 깨진 데이터는 실패로 처리
            if (string.IsNullOrEmpty(data?.currentRegionId))
            {
                throw new ApiException(ApiError.Server, "서버 유저 데이터를 읽을 수 없음");
            }

            return data;
        }
    }
}
