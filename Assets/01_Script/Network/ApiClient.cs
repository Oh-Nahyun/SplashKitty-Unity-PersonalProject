using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace SplashKitty.Network
{
    /// <summary>
    /// 시간 제한, 재시도, 토큰 갱신을 처리하는 REST 클라이언트
    /// </summary>
    public class ApiClient
    {
        /// <summary>
        /// 요청 시간 제한 (초)
        /// </summary>
        private const int DefaultTimeout = 10;

        /// <summary>
        /// 여러 번 보내도 결과가 같은 요청의 최대 재시도 횟수
        /// </summary>
        private const int MaxRetries = 3;

        /// <summary>
        /// 첫 재시도까지 기다리는 시간 (초, 재시도마다 두 배)
        /// </summary>
        private const float FirstRetryDelay = 1f;

        [Serializable]
        private class ErrorBody
        {
            public string message;
        }

        /// <summary>
        /// 서버 주소
        /// </summary>
        private readonly string _baseUrl;

        /// <summary>
        /// 액세스 토큰 (메모리에만 보관)
        /// </summary>
        public string AccessToken { get; set; }

        /// <summary>
        /// 토큰이 만료됐을 때 새로 받아 오는 함수 (실패하면 예외)
        /// </summary>
        public Func<CancellationToken, Task> RefreshToken { get; set; }

        public ApiClient(string baseUrl)
        {
            _baseUrl = baseUrl;
        }

        public Task<T> GetAsync<T>(string path, CancellationToken token, bool authorized = false,
            int retries = MaxRetries, int timeout = DefaultTimeout) =>
            SendAsync<T>(UnityWebRequest.kHttpVerbGET, path, null, authorized, retries, timeout, token);

        public Task<T> PutAsync<T>(string path, object body, CancellationToken token) =>
            SendAsync<T>(UnityWebRequest.kHttpVerbPUT, path, body, true, MaxRetries, DefaultTimeout, token);

        // 가입 요청이 두 번 처리되지 않도록 POST는 자동으로 다시 보내지 않음
        public Task<T> PostAsync<T>(string path, object body, CancellationToken token) =>
            SendAsync<T>(UnityWebRequest.kHttpVerbPOST, path, body, false, 0, DefaultTimeout, token);

        private async Task<T> SendAsync<T>(string method, string path, object body, bool authorized, int retries,
            int timeout, CancellationToken token)
        {
            string json = body != null ? JsonUtility.ToJson(body) : null;
            bool refreshed = false;

            for (int attempt = 0;; attempt++)
            {
                try
                {
                    return Parse<T>(await SendOnceAsync(method, path, json, authorized, timeout, token));
                }
                catch (ApiException e) when (e.Error == ApiError.Unauthorized && authorized && !refreshed && RefreshToken != null)
                {
                    refreshed = true;
                    await RefreshToken(token);
                }
                catch (ApiException e) when (e.Error is ApiError.Offline or ApiError.Server && attempt < retries)
                {
                    await WaitAsync(FirstRetryDelay * (1 << attempt), token);
                }
            }
        }

        private async Task<string> SendOnceAsync(string method, string path, string json, bool authorized, int timeout,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            using UnityWebRequest request = new(_baseUrl + path, method);

            request.downloadHandler = new DownloadHandlerBuffer();
            request.timeout = timeout;
            // 다른 주소로 넘기는 응답을 따라가다 토큰이 새지 않도록 막음
            request.redirectLimit = 0;
            if (json != null)
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                request.SetRequestHeader("Content-Type", "application/json");
            }

            if (authorized && !string.IsNullOrEmpty(AccessToken))
            {
                request.SetRequestHeader("Authorization", "Bearer " + AccessToken);
            }

            await SendAndWaitAsync(request, token);

            if (request.result == UnityWebRequest.Result.Success) return request.downloadHandler.text;

            throw ToException(request);
        }

        private static async Task SendAndWaitAsync(UnityWebRequest request, CancellationToken token)
        {
            UnityWebRequestAsyncOperation operation = request.SendWebRequest();

            while (!operation.isDone)
            {
                if (token.IsCancellationRequested)
                {
                    request.Abort();
                    token.ThrowIfCancellationRequested();
                }

                await Awaitable.NextFrameAsync();
            }
        }

        private static ApiException ToException(UnityWebRequest request)
        {
            long status = request.responseCode;
            string message = ReadMessage(request.downloadHandler?.text) ?? request.error;

            if (request.result == UnityWebRequest.Result.ConnectionError || status == 0)
            {
                return new ApiException(ApiError.Offline, message);
            }

            ApiError error = status switch
            {
                401 => ApiError.Unauthorized,
                409 => ApiError.Conflict,
                503 => ApiError.Maintenance,
                429 => ApiError.Server,
                >= 400 and < 500 => ApiError.Rejected,
                _ => ApiError.Server,
            };

            return new ApiException(error, message);
        }

        private static string ReadMessage(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;

            try
            {
                string message = JsonUtility.FromJson<ErrorBody>(text)?.message;
                return string.IsNullOrEmpty(message) ? null : message;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        private static T Parse<T>(string text)
        {
            T value;

            try
            {
                value = JsonUtility.FromJson<T>(text);
            }
            catch (ArgumentException)
            {
                value = default;
            }

            if (value == null) throw new ApiException(ApiError.Server, "서버 응답을 읽을 수 없음");

            return value;
        }

        // 일시정지 중에도 흐르고 WebGL에서도 동작하는 대기
        public static async Task WaitAsync(float seconds, CancellationToken token)
        {
            float end = Time.realtimeSinceStartup + seconds;

            while (Time.realtimeSinceStartup < end)
            {
                token.ThrowIfCancellationRequested();
                await Awaitable.NextFrameAsync();
            }
        }
    }
}
