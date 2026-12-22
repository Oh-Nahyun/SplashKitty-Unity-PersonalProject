using System;
using System.Threading;
using System.Threading.Tasks;
using SplashKitty.Data;
using UnityEngine;

namespace SplashKitty.Network
{
    public class RestUserDataService : IUserDataService
    {
        /// <summary>
        /// 유저 데이터 API 경로
        /// </summary>
        private const string Path = "/user/data";

        // 유저 데이터는 문자열로 감싸 보내 서버가 클라이언트 필드 구성을 몰라도 되게 함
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

        public RestUserDataService(ApiClient api)
        {
            _api = api;
        }

        public async Task<ServerSave> FetchAsync(CancellationToken token)
        {
            SaveBody body = await _api.GetAsync<SaveBody>(Path, token, true);

            return new ServerSave(body.revision, body.saveId, ParseData(body));
        }

        public async Task<int> SaveAsync(int baseRevision, string saveId, string dataJson, CancellationToken token)
        {
            SaveBody request = new() { revision = baseRevision, saveId = saveId, data = dataJson };
            SaveBody response = await _api.PutAsync<SaveBody>(Path, request, token);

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
