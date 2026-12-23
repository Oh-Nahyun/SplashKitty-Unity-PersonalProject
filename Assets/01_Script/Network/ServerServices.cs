using SplashKitty.Data;
using UnityEngine;

namespace SplashKitty.Network
{
    /// <summary>
    /// 서버 기능 묶음. 백엔드를 바꿀 때는 여기서 만드는 구현체만 교체
    /// </summary>
    public class ServerServices
    {
        /// <summary>
        /// 만들어 둔 서버 기능 묶음 (씬이 바뀌어도 로그인 유지)
        /// </summary>
        private static ServerServices _instance;

        /// <summary>
        /// 인증
        /// </summary>
        public IAuthService Auth { get; }

        /// <summary>
        /// 유저 데이터
        /// </summary>
        public IUserDataService UserData { get; }

        /// <summary>
        /// 기획 데이터
        /// </summary>
        public SupabaseTableProvider Tables { get; }

        private ServerServices(string baseUrl, string apiKey)
        {
            ApiClient api = new(baseUrl, apiKey);

            Auth = new SupabaseAuthService(api);
            UserData = new SupabaseUserDataService(api);
            Tables = new SupabaseTableProvider(api, new LocalTableProvider());
        }

        /// <summary>
        /// 서버 주소나 공개 키가 설정돼 있지 않으면 null
        /// </summary>
        public static ServerServices GetOrNull()
        {
            if (_instance != null) return _instance;

            ServerConfig config = Resources.Load<ServerConfig>(ServerConfig.ResourcePath);
            if (config == null || config.BaseUrl.Length == 0 || config.PublishableKey.Length == 0) return null;

            _instance = new ServerServices(config.BaseUrl, config.PublishableKey);
            return _instance;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _instance = null;
    }
}
