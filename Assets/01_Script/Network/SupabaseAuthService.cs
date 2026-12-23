using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace SplashKitty.Network
{
    /// <summary>
    /// Supabase Auth의 이메일 로그인
    /// </summary>
    public class SupabaseAuthService : IAuthService
    {
        /// <summary>
        /// 저장된 로그인 정보 키 (비밀번호와 액세스 토큰은 저장하지 않음)
        /// </summary>
        private const string SessionKey = "SplashKitty.Session";

        /// <summary>
        /// 회원가입 경로
        /// </summary>
        private const string SignUpPath = "/auth/v1/signup";

        /// <summary>
        /// 이메일 로그인 경로
        /// </summary>
        private const string LoginPath = "/auth/v1/token?grant_type=password";

        /// <summary>
        /// 토큰 갱신 경로
        /// </summary>
        private const string RefreshPath = "/auth/v1/token?grant_type=refresh_token";

        /// <summary>
        /// 이 기기의 로그인만 끝내는 로그아웃 경로
        /// </summary>
        private const string LogoutPath = "/auth/v1/logout?scope=local";

        [Serializable]
        private class Credentials
        {
            public string email;
            public string password;
        }

        [Serializable]
        private class RefreshBody
        {
            public string refresh_token;
        }

        [Serializable]
        private class UserBody
        {
            public string id;
            public string email;
        }

        [Serializable]
        private class TokenBody
        {
            public string access_token;
            public string refresh_token;
            public UserBody user;
        }

        [Serializable]
        private class EmptyBody
        {
        }

        [Serializable]
        private class SavedSession
        {
            public string userId;
            public string email;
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

        public SupabaseAuthService(ApiClient api)
        {
            _api = api;
            _api.RefreshToken = RefreshOnceAsync;
        }

        public Task SignUpAsync(string email, string password, CancellationToken token) =>
            SubmitAsync(SignUpPath, email, password, token);

        public Task LoginAsync(string email, string password, CancellationToken token) =>
            SubmitAsync(LoginPath, email, password, token);

        public async Task RestoreAsync(bool isServerReachable, CancellationToken token)
        {
            SavedSession saved = ReadSession();
            if (saved == null) return;

            Current = new Account(saved.userId, saved.email);
            _refreshToken = saved.refreshToken;
            if (!isServerReachable) return;

            try
            {
                await RefreshOnceAsync(token);
            }
            catch (ApiException e) when (e.Error == ApiError.Unauthorized)
            {
                Logout();
                throw;
            }
        }

        public void Logout()
        {
            if (!string.IsNullOrEmpty(_api.AccessToken)) RevokeSession();

            Current = null;
            _refreshToken = null;
            _api.AccessToken = null;
            PlayerPrefs.DeleteKey(SessionKey);
            PlayerPrefs.Save();
        }

        // 서버에 남은 로그인도 끝냄. 기기에서는 이미 지웠으므로 실패해도 로그아웃은 그대로 진행
        private async void RevokeSession()
        {
            try
            {
                await _api.PostAsync(LogoutPath, new EmptyBody(), Application.exitCancellationToken, true);
            }
            catch (Exception e) when (e is ApiException or OperationCanceledException)
            {
            }
        }

        private async Task SubmitAsync(string path, string email, string password, CancellationToken token)
        {
            TokenBody body;

            try
            {
                body = await _api.PostAsync<TokenBody>(path, new Credentials { email = email, password = password }, token);
            }
            catch (ApiException e)
            {
                throw Translate(e);
            }

            // 이메일 확인을 켜 둔 서버는 가입해도 토큰 대신 확인 메일을 보냄
            if (string.IsNullOrEmpty(body.access_token))
            {
                throw new ApiException(ApiError.EmailUnconfirmed, "이메일 확인이 필요함");
            }

            Accept(body);
        }

        private static ApiException Translate(ApiException e) => e.Code switch
        {
            "user_already_exists" or "email_exists" => new ApiException(ApiError.Conflict, e.Message, e.Code),
            "invalid_credentials" => new ApiException(ApiError.Unauthorized, e.Message, e.Code),
            "email_not_confirmed" => new ApiException(ApiError.EmailUnconfirmed, e.Message, e.Code),
            _ => e,
        };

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

            TokenBody body;

            try
            {
                body = await _api.PostAsync<TokenBody>(RefreshPath, new RefreshBody { refresh_token = used }, token);
            }
            catch (ApiException e) when (e.Error == ApiError.Rejected)
            {
                // Supabase는 만료되거나 폐기된 갱신 토큰에 400을 돌려줌
                throw new ApiException(ApiError.Unauthorized, e.Message, e.Code);
            }

            // 기다리는 사이 로그아웃했거나 다른 계정으로 바꿨으면 버림
            if (_refreshToken == used) Accept(body);
        }

        private void Accept(TokenBody body)
        {
            if (string.IsNullOrEmpty(body.user?.id) || string.IsNullOrEmpty(body.access_token)
                || string.IsNullOrEmpty(body.refresh_token))
            {
                throw new ApiException(ApiError.Server, "로그인 응답에 필요한 값이 없음");
            }

            Current = new Account(body.user.id, body.user.email);
            _api.AccessToken = body.access_token;
            _refreshToken = body.refresh_token;
            PlayerPrefs.SetString(SessionKey, JsonUtility.ToJson(new SavedSession
            {
                userId = body.user.id, email = body.user.email, refreshToken = _refreshToken,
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
                bool isValid = !string.IsNullOrEmpty(saved?.userId) && !string.IsNullOrEmpty(saved.email)
                    && !string.IsNullOrEmpty(saved.refreshToken);

                return isValid ? saved : null;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }
    }
}
