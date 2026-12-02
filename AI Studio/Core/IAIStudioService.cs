using System.Threading;
using System.Threading.Tasks;
using MiMFa.Engine.AI.Studio.Workflow;
namespace MiMFa.Engine.AI.Studio
{
    public interface IAIStudioService
    {
        Task<ProductionSession> StartProjectAsync(AIStudioOptions options, CancellationToken cancellationToken = default(CancellationToken));
        Task<ProductionSession> GetProjectAsync(string id, CancellationToken cancellationToken = default(CancellationToken));
        Task<ProductionSession> ContinueProjectAsync(string id, CancellationToken cancellationToken = default(CancellationToken));
        Task<ProductionSession> RespondAsync(string id, InteractionResponse response, CancellationToken cancellationToken = default(CancellationToken));
    }
}