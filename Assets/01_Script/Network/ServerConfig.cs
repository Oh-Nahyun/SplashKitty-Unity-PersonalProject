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

        [Header("Supabase 프로젝트 주소 (비우면 서버 없이 게스트로만 플레이)")]
        [SerializeField] private string baseUrl = string.Empty;

        [Header("Supabase 공개 키 (sb_publishable_... 만 사용. secret 키는 절대 넣지 않음)")]
        [SerializeField] private string publishableKey = string.Empty;

        /// <summary>
        /// 끝 슬래시를 뗀 서버 주소 (쓸 수 없는 주소면 빈 문자열)
        /// </summary>
        public string BaseUrl => IsAllowed(baseUrl) ? baseUrl.Trim().TrimEnd('/') : string.Empty;

        /// <summary>
        /// 게임에 넣어도 되는 공개 키 (데이터는 서버의 행 단위 보안 규칙으로 보호)
        /// </summary>
        public string PublishableKey => publishableKey.Trim();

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
