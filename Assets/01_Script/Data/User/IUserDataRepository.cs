using System.Threading;
using System.Threading.Tasks;

namespace SplashKitty.Data
{
    public interface IUserDataRepository
    {
        Task<UserData> LoadAsync(CancellationToken cancellationToken);

        Task SaveAsync(UserData data, CancellationToken cancellationToken);
    }
}
