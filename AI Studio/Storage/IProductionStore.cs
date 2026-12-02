using System.Threading;
using System.Threading.Tasks;
using MiMFa.Engine.AI.Studio.Workflow;
namespace MiMFa.Engine.AI.Studio.Storage
{
    public interface IProductionStore
    {
        Task SaveAsync(ProductionSession session, CancellationToken cancellationToken = default(CancellationToken));
        Task<ProductionSession> GetAsync(string id, CancellationToken cancellationToken = default(CancellationToken));
    }
}