using System.Threading;
using System.Threading.Tasks;

namespace SplashKitty.Data
{
    public interface ITableProvider
    {
        Task<GameTables> LoadAsync(CancellationToken cancellationToken);
    }
}
