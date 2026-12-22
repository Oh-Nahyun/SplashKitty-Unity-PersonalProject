using System;
using UnityEngine;

namespace SplashKitty.Network
{
    [CreateAssetMenu(fileName = "ServerConfig", menuName = "SplashKitty/Server Config")]
    public class ServerConfig : ScriptableObject
    {
        /// <summary>
        /// Resources 폴더 안 에셋 경로
        /// </summary>
        public const string ResourcePath = "ServerConfig";

        [Header("서버 주소 (비우면 서버 없이 게스트로만 플레이)")]
        [SerializeField] private string baseUrl = string.Empty;

        /// <summary>
        /// 끝 슬래시를 뗀 서버 주소 (쓸 수 없는 주소면 빈 문자열)
        /// </summary>
        public string BaseUrl => IsAllowed(baseUrl) ? baseUrl.Trim().TrimEnd('/') : string.Empty;

        // 비밀번호와 토큰이 오가므로 개발용 로컬 주소를 빼고는 https만 허용
        private static bool IsAllowed(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return false;

            if (Uri.TryCreate(url.Trim(), UriKind.Absolute, out Uri uri)
                && (uri.Scheme == Uri.UriSchemeHttps || (uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback)))
            {
                return true;
            }

            Debug.LogError("[Network] 서버 주소는 https여야 함 (로컬 개발 주소만 http 허용)");
            return false;
        }
    }
}
