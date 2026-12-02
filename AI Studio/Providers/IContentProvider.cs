using System;
using MiMFa.Engine.AI.Studio;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MiMFa.Engine.AI.Studio.Workflow;
namespace MiMFa.Engine.AI.Studio.Providers
{
    public sealed class TopicIdea
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string Reason { get; set; }
        public string Audience { get; set; }
    }
    public interface IContentProvider
    {
        Task<IList<TopicIdea>> ResearchTopicsAsync(AIStudioOptions options, CancellationToken cancellationToken = default(CancellationToken));
        Task<string> GenerateNarrationAsync(AIStudioOptions options, string topic, CancellationToken cancellationToken = default(CancellationToken));
    }
    public sealed class DemoContentProvider : IContentProvider
    {
        public Task<IList<TopicIdea>> ResearchTopicsAsync(AIStudioOptions options, CancellationToken cancellationToken = default(CancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();
            IList<TopicIdea> topics = new List<TopicIdea>
            {
                new TopicIdea { Id = "topic-1", Title = "How AI Agents Are Changing Everyday Work", Reason = "Broad audience interest and practical examples", Audience = "Technology-curious viewers" },
                new TopicIdea { Id = "topic-2", Title = "The Hidden Engineering Behind Modern AI Video", Reason = "Strong visual potential and timely technology angle", Audience = "Creators and technology viewers" },
                new TopicIdea { Id = "topic-3", Title = "Can Small Teams Build Software With AI?", Reason = "Relatable question with useful demonstrations", Audience = "Developers and entrepreneurs" }
            };
            return Task.FromResult(topics);
        }
        public Task<string> GenerateNarrationAsync(AIStudioOptions options, string topic, CancellationToken cancellationToken = default(CancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var language = string.IsNullOrWhiteSpace(options.Language) || options.Language == "auto" ? "the project's selected language" : options.Language;
            var text = "Working title: " + topic + Environment.NewLine + Environment.NewLine +
                "This is a starter narration draft for " + language + ". It establishes the central question, introduces the context, " +
                "develops three supporting ideas with examples, and closes with a concise takeaway. Replace DemoContentProvider " +
                "with a Gemini-backed provider to generate a researched, production-ready script.";
            return Task.FromResult(text);
        }
    }
}