using System.Threading;
using System.Threading.Tasks;
using SplashKitty.Data;

namespace SplashKitty.Network
{
    /// <summary>
    /// 서버에 저장된 유저 데이터
    /// </summary>
    public class ServerSave
    {
        /// <summary>
        /// 서버 저장 번호 (저장할 때마다 1씩 늘어남)
        /// </summary>
        public int Revision { get; }

        /// <summary>
        /// 마지막 저장 요청의 고유 번호
        /// </summary>
        public string SaveId { get; }

        /// <summary>
        /// 유저 데이터 (아직 저장한 적 없으면 null)
        /// </summary>
        public UserData Data { get; }

        public ServerSave(int revision, string saveId, UserData data)
        {
            Revision = revision;
            SaveId = saveId;
            Data = data;
        }
    }

    public interface IUserDataService
    {
        Task<ServerSave> FetchAsync(CancellationToken token);

        /// <summary>
        /// 저장 후 새 저장 번호를 돌려줌. 다른 기기가 먼저 저장했으면 Conflict 예외
        /// </summary>
        Task<int> SaveAsync(int baseRevision, string saveId, string dataJson, CancellationToken token);
    }
}
