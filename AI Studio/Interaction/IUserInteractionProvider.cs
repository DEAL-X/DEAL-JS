using System.Threading;
using System.Threading.Tasks;
using MiMFa.Engine.AI.Studio.Workflow;
namespace MiMFa.Engine.AI.Studio.Interaction
{
    public interface IUserInteractionProvider
    {
        Task<InteractionResponse> AskAsync(InteractionRequest request, CancellationToken cancellationToken = default(CancellationToken));
    }
}