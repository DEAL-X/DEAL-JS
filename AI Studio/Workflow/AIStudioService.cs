using System;
using MiMFa.Engine.AI.Studio;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MiMFa.Engine.AI.Studio.Providers;
using MiMFa.Engine.AI.Studio.Storage;
using Newtonsoft.Json.Linq;
namespace MiMFa.Engine.AI.Studio.Workflow
{
    public class AIStudioService : IAIStudioService
    {
        public IProductionStore Store { get; }
        public IContentProvider ContentProvider { get; }
        public AIStudioService(IProductionStore store, IContentProvider contentProvider)
        {
            Store = store ?? throw new ArgumentNullException(nameof(store));
            ContentProvider = contentProvider ?? throw new ArgumentNullException(nameof(contentProvider));
        }
        public async Task<ProductionSession> StartProjectAsync(AIStudioOptions options, CancellationToken cancellationToken = default(CancellationToken))
        {
            var session = new ProductionSession { Options = options ?? new AIStudioOptions() };
            await Store.SaveAsync(session, cancellationToken).ConfigureAwait(false);
            return await ContinueProjectAsync(session.Id, cancellationToken).ConfigureAwait(false);
        }
        public Task<ProductionSession> GetProjectAsync(string id, CancellationToken cancellationToken = default(CancellationToken))
        {
            return Store.GetAsync(id, cancellationToken);
        }
        public async Task<ProductionSession> ContinueProjectAsync(string id, CancellationToken cancellationToken = default(CancellationToken))
        {
            var session = await RequireSessionAsync(id, cancellationToken).ConfigureAwait(false);
            if (session.PendingInteraction != null || session.Status == ProductionStatus.Completed || session.Status == ProductionStatus.Failed)
                return session;
            session.Status = ProductionStatus.Running;
            session.Error = null;
            try
            {
                while (true)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (session.CurrentStep == "research-topics")
                    {
                        var topics = await ContentProvider.ResearchTopicsAsync(session.Options, cancellationToken).ConfigureAwait(false);
                        var topicData = JArray.FromObject(topics);
                        session.Data["Topics"] = topicData;
                        session.PendingInteraction = new InteractionRequest
                        {
                            SessionId = session.Id,
                            Type = InteractionType.SingleChoice,
                            Title = "Choose a video topic",
                            Message = "Select the topic that should move into script development.",
                            Options = topicData
                        };
                        session.CurrentStep = "select-topic";
                        session.Status = ProductionStatus.WaitingForInput;
                        break;
                    }
                    if (session.CurrentStep == "write-narration")
                    {
                        var topic = (string)session.Data["SelectedTopic"] ?? "";
                        var narration = await ContentProvider.GenerateNarrationAsync(session.Options, topic, cancellationToken).ConfigureAwait(false);
                        session.Data["Narration"] = narration;
                        session.PendingInteraction = new InteractionRequest
                        {
                            SessionId = session.Id,
                            Type = InteractionType.Approval,
                            Title = "Approve the narration",
                            Message = "Review the draft. Approve it to finish this starter workflow, or reject it to pause the project.",
                            Content = narration
                        };
                        session.CurrentStep = "approve-narration";
                        session.Status = ProductionStatus.WaitingForApproval;
                        break;
                    }
                    if (session.CurrentStep == "complete")
                    {
                        session.Status = ProductionStatus.Completed;
                        break;
                    }
                    throw new InvalidOperationException("Unknown AI Studio workflow step: " + session.CurrentStep);
                }
            }
            catch (OperationCanceledException) { session.Status = ProductionStatus.Paused; await Store.SaveAsync(session, CancellationToken.None).ConfigureAwait(false); throw; }
            catch (Exception error) { session.Status = ProductionStatus.Failed; session.Error = error.ToString(); }
            await Store.SaveAsync(session, cancellationToken).ConfigureAwait(false);
            return session;
        }
        public async Task<ProductionSession> RespondAsync(string id, InteractionResponse response, CancellationToken cancellationToken = default(CancellationToken))
        {
            if (response == null) throw new ArgumentNullException(nameof(response));
            var session = await RequireSessionAsync(id, cancellationToken).ConfigureAwait(false);
            var pending = session.PendingInteraction;
            if (pending == null || !string.Equals(pending.Id, response.RequestId, StringComparison.Ordinal))
                throw new InvalidOperationException("The interaction is no longer pending or its request id is invalid.");
            if (pending.Type == InteractionType.SingleChoice)
            {
                var selected = session.Data["Topics"].Children<JObject>()
                    .FirstOrDefault(t => string.Equals((string)t["Id"], response.Value, StringComparison.Ordinal));
                if (selected == null) throw new ArgumentException("Select one of the supplied topic ids.", nameof(response));
                session.Data["SelectedTopic"] = (string)selected["Title"];
                session.CurrentStep = "write-narration";
            }
            else if (pending.Type == InteractionType.Approval)
            {
                if (response.Approved != true)
                {
                    session.Status = ProductionStatus.Paused;
                    session.Error = "Narration was not approved. Continue the project to generate a new draft.";
                    session.CurrentStep = "write-narration";
                    session.PendingInteraction = null;
                    await Store.SaveAsync(session, cancellationToken).ConfigureAwait(false);
                    return session;
                }
                session.Data["NarrationApproved"] = true;
                session.CurrentStep = "complete";
            }
            session.PendingInteraction = null;
            session.Status = ProductionStatus.Running;
            await Store.SaveAsync(session, cancellationToken).ConfigureAwait(false);
            return await ContinueProjectAsync(id, cancellationToken).ConfigureAwait(false);
        }
        private async Task<ProductionSession> RequireSessionAsync(string id, CancellationToken cancellationToken)
        {
            var session = await Store.GetAsync(id, cancellationToken).ConfigureAwait(false);
            if (session == null) throw new InvalidOperationException("AI Studio project was not found: " + id);
            return session;
        }
    }
}