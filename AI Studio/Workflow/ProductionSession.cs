using System;
using MiMFa.Engine.AI.Studio;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Converters;
namespace MiMFa.Engine.AI.Studio.Workflow
{
    public enum ProductionStatus { Running, WaitingForInput, WaitingForApproval, Paused, Completed, Failed }
    public enum InteractionType { Text, SingleChoice, MultipleChoice, Approval, EditContent, FileSelection, Preview, CostConfirmation }
    public sealed class ProductionSession
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public AIStudioOptions Options { get; set; } = new AIStudioOptions();
        [JsonConverter(typeof(StringEnumConverter))]\n        [JsonConverter(typeof(StringEnumConverter))]
        public ProductionStatus Status { get; set; } = ProductionStatus.Running;
        public string CurrentStep { get; set; } = "research-topics";
        public InteractionRequest PendingInteraction { get; set; }
        public JObject Data { get; set; } = new JObject();
        public string Error { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
        public int Version { get; set; } = 1;
    }
    public sealed class InteractionRequest
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string SessionId { get; set; }
        [JsonConverter(typeof(StringEnumConverter))]\n        [JsonConverter(typeof(StringEnumConverter))]
        public InteractionType Type { get; set; }
        public string Title { get; set; }
        public string Message { get; set; }
        public string Content { get; set; }
        public JArray Options { get; set; } = new JArray();
        public bool Required { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
    public sealed class InteractionResponse
    {
        public string RequestId { get; set; }
        public string Value { get; set; }
        public bool? Approved { get; set; }
    }
}