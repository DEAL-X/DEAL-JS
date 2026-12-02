using System;
using MiMFa.Engine.AI.Studio;
using System.Threading;
using System.Threading.Tasks;
using MiMFa.Engine.AI.Studio.Workflow;
namespace MiMFa.Engine.AI.Studio.Interaction
{
    public class ConsoleInteractionProvider : IUserInteractionProvider
    {
        public Task<InteractionResponse> AskAsync(InteractionRequest request, CancellationToken cancellationToken = default(CancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();
            Console.WriteLine();
            Console.WriteLine(request.Title);
            Console.WriteLine(request.Message);
            if (request.Type == InteractionType.SingleChoice)
            {
                for (var i = 0; i < request.Options.Count; i++)
                    Console.WriteLine("{0}. {1} — {2}", i + 1, (string)request.Options[i]["Title"], (string)request.Options[i]["Reason"]);
                Console.Write("Choose a number: ");
                if (!int.TryParse(Console.ReadLine(), out var choice) || choice < 1 || choice > request.Options.Count)
                    throw new InvalidOperationException("The selected topic number is invalid.");
                return Task.FromResult(new InteractionResponse { RequestId = request.Id, Value = (string)request.Options[choice - 1]["Id"] });
            }
            if (!string.IsNullOrEmpty(request.Content))
            {
                Console.WriteLine();
                Console.WriteLine(request.Content);
            }
            Console.Write("Approve? (y/n): ");
            var answer = Console.ReadLine();
            return Task.FromResult(new InteractionResponse { RequestId = request.Id, Approved = string.Equals(answer, "y", StringComparison.OrdinalIgnoreCase) });
        }
    }
    public sealed class ConsoleWizard
    {
        public IUserInteractionProvider InteractionProvider { get; }
        public IAIStudioService Service { get; }
        public ConsoleWizard(IAIStudioService service, IUserInteractionProvider interactionProvider = null)
        {
            Service = service;
            InteractionProvider = interactionProvider ?? new ConsoleInteractionProvider();
        }
        public async Task<ProductionSession> RunAsync(string id, CancellationToken cancellationToken = default(CancellationToken))
        {
            var session = await Service.GetProjectAsync(id, cancellationToken).ConfigureAwait(false);
            while (session != null && session.Status != ProductionStatus.Completed && session.Status != ProductionStatus.Failed)
            {
                if (session.PendingInteraction == null)
                {
                    if (session.Status != ProductionStatus.Paused) break;
                    session = await Service.ContinueProjectAsync(id, cancellationToken).ConfigureAwait(false);
                    continue;
                }
                var response = await InteractionProvider.AskAsync(session.PendingInteraction, cancellationToken).ConfigureAwait(false);
                session = await Service.RespondAsync(id, response, cancellationToken).ConfigureAwait(false);
            }
            return session;
        }
    }
}