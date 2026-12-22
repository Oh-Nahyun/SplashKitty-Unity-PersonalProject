using System.Threading;
using System.Threading.Tasks;

namespace SplashKitty.Network
{
    /// <summary>
    /// 로그인한 계정 정보
    /// </summary>
    public class Account
    {
        /// <summary>
        /// 서버가 매긴 유저 ID
        /// </summary>
        public string UserId { get; }

        /// <summary>
        /// 화면에 보이는 로그인 아이디
        /// </summary>
        public string LoginId { get; }

        public Account(string userId, string loginId)
        {
            UserId = userId;
            LoginId = loginId;
        }
    }

    public interface IAuthService
    {
        /// <summary>
        /// 지금 로그인된 계정 (없으면 null)
        /// </summary>
        Account Current { get; }

        Task SignUpAsync(string loginId, string password, CancellationToken token);

        Task LoginAsync(string loginId, string password, CancellationToken token);

        /// <summary>
        /// 저장된 로그인을 이어 감. 서버에 닿지 않을 때는 기기에 남은 계정만 불러와 오프라인 플레이에 사용
        /// </summary>
        Task RestoreAsync(bool isServerReachable, CancellationToken token);

        void Logout();
    }
}
