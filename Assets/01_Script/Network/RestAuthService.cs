using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace SplashKitty.Network
{
    public class RestAuthService : IAuthService
    {
        /// <summary>
        /// 저장된 로그인 정보 키 (비밀번호와 액세스 토큰은 저장하지 않음)
        /// </summary>
        private const string SessionKey = "SplashKitty.Session";

        [Serializable]
        private class Credentials
        {
            public string loginId;
            public string password;
        }

        [Serializable]
        private class RefreshBody
        {
            public string refreshToken;
        }

        [Serializable]
        private class TokenBody
        {
            public string userId;
            public string loginId;
            public string accessToken;
            public string refreshToken;
        }

        [Serializable]
        private class SavedSession
        {
            public string userId;
            public string loginId;
            public string refreshToken;
        }

        /// <summary>
        /// REST 클라이언트
        /// </summary>
        private readonly ApiClient _api;

        /// <summary>
        /// 토큰 갱신에 쓰는 토큰
        /// </summary>
        private string _refreshToken;

        /// <summary>
        /// 진행 중인 토큰 갱신 (여러 요청이 동시에 만료돼도 한 번만 갱신)
        /// </summary>
        private Task _refreshing;

        public Account Current { get; private set; }

        public RestAuthService(ApiClient api)
        {
            _api = api;
            _api.RefreshToken = RefreshOnceAsync;
        }

        public async Task SignUpAsync(string loginId, string password, CancellationToken token) =>
            Accept(await _api.PostAsync<TokenBody>("/auth/signup",
                new Credentials { loginId = loginId, password = password }, token));

        public async Task LoginAsync(string loginId, string password, CancellationToken token) =>
            Accept(await _api.PostAsync<TokenBody>("/auth/login",
                new Credentials { loginId = loginId, password = password }, token));

        public async Task RestoreAsync(bool isServerReachable, CancellationToken token)
        {
            SavedSession saved = ReadSession();
            if (saved == null) return;

            Current = new Account(saved.userId, saved.loginId);
            _refreshToken = saved.refreshToken;
            if (!isServerReachable) return;

            try
            {
                await RefreshOnceAsync(token);
            }
            catch (ApiException e) when (e.Error is ApiError.Unauthorized or ApiError.Rejected)
            {
                Logout();
                throw;
            }
        }

        public void Logout()
        {
            Current = null;
            _refreshToken = null;
            _api.AccessToken = null;
            PlayerPrefs.DeleteKey(SessionKey);
            PlayerPrefs.Save();
        }

        private Task RefreshOnceAsync(CancellationToken token)
        {
            if (_refreshing == null || _refreshing.IsCompleted)
            {
                _refreshing = RefreshAsync(token);
            }

            return _refreshing;
        }

        private async Task RefreshAsync(CancellationToken token)
        {
            string used = _refreshToken;

            if (string.IsNullOrEmpty(used)) throw new ApiException(ApiError.Unauthorized, "저장된 로그인이 없음");

            TokenBody body = await _api.PostAsync<TokenBody>("/auth/refresh", new RefreshBody { refreshToken = used }, token);

            // 기다리는 사이 로그아웃했거나 다른 계정으로 바꿨으면 버림
            if (_refreshToken == used) Accept(body);
        }

        private void Accept(TokenBody body)
        {
            if (string.IsNullOrEmpty(body.userId) || string.IsNullOrEmpty(body.accessToken))
            {
                throw new ApiException(ApiError.Server, "로그인 응답에 필요한 값이 없음");
            }

            Current = new Account(body.userId, body.loginId);
            _api.AccessToken = body.accessToken;
            if (!string.IsNullOrEmpty(body.refreshToken)) _refreshToken = body.refreshToken;
            PlayerPrefs.SetString(SessionKey, JsonUtility.ToJson(new SavedSession
            {
                userId = body.userId, loginId = body.loginId, refreshToken = _refreshToken,
            }));
            PlayerPrefs.Save();
        }

        private static SavedSession ReadSession()
        {
            string json = PlayerPrefs.GetString(SessionKey, string.Empty);
            if (string.IsNullOrEmpty(json)) return null;

            try
            {
                SavedSession saved = JsonUtility.FromJson<SavedSession>(json);
                return string.IsNullOrEmpty(saved?.userId) || string.IsNullOrEmpty(saved.refreshToken) ? null : saved;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }
    }
}
