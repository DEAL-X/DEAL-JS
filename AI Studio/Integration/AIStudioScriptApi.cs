using System;
using MiMFa.Engine.AI.Studio;
using System.Threading;
using System.Threading.Tasks;
using MiMFa.Engine.AI.Studio.Workflow;
using Newtonsoft.Json;
namespace MiMFa.Engine.AI.Studio.Integration
{
    public sealed class AIStudioScriptApi
    {
        public IAIStudioService Service { get; }
        public AIStudioScriptApi(IAIStudioService service) { Service = service ?? throw new ArgumentNullException(nameof(service)); }
        public Task<ProductionSession> StartProjectAsync(string optionsJson, CancellationToken cancellationToken = default(CancellationToken))
        {
            var options = string.IsNullOrWhiteSpace(optionsJson) ? new AIStudioOptions() : JsonConvert.DeserializeObject<AIStudioOptions>(optionsJson);
            return Service.StartProjectAsync(options, cancellationToken);
        }
        public Task<ProductionSession> GetProjectAsync(string id, CancellationToken cancellationToken = default(CancellationToken)) => Service.GetProjectAsync(id, cancellationToken);
        public Task<ProductionSession> ContinueProjectAsync(string id, CancellationToken cancellationToken = default(CancellationToken)) => Service.ContinueProjectAsync(id, cancellationToken);
        public Task<ProductionSession> RespondAsync(string id, string requestId, string value, bool? approved, CancellationToken cancellationToken = default(CancellationToken))
        {
            return Service.RespondAsync(id, new InteractionResponse { RequestId = requestId, Value = value, Approved = approved }, cancellationToken);
        }
    }
    public static class AIStudioModule
    {
        public const string GlobalName = "AIStudio";
        public static void Register(Action<string, object> registerHostObject, IAIStudioService service)
        {
            if (registerHostObject == null) throw new ArgumentNullException(nameof(registerHostObject));
            registerHostObject(GlobalName, new AIStudioScriptApi(service));
        }
    }
}