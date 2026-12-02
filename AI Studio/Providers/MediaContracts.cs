using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using MiMFa.Engine.AI.Studio;
namespace MiMFa.Engine.AI.Studio.Providers
{
    public interface IAgent<TInput, TOutput>
    {
        string Name { get; }
        Task<TOutput> ExecuteAsync(TInput input, CancellationToken cancellationToken = default(CancellationToken));
    }
    public interface ITrendResearchProvider
    {
        Task<IList<TopicIdea>> ResearchTopicsAsync(AIStudioOptions options, CancellationToken cancellationToken = default(CancellationToken));
    }
    public interface INarrationProvider
    {
        Task<string> GenerateNarrationAsync(AIStudioOptions options, string topic, CancellationToken cancellationToken = default(CancellationToken));
    }
    public interface IVideoProvider
    {
        Task<MediaAsset> GenerateClipAsync(VideoGenerationRequest request, CancellationToken cancellationToken = default(CancellationToken));
    }
    public interface IAudioProvider
    {
        Task<MediaAsset> GenerateAudioAsync(AudioGenerationRequest request, CancellationToken cancellationToken = default(CancellationToken));
    }
    public interface IMediaProcessor
    {
        Task<MediaAsset> AssembleAsync(TimelineDocument timeline, CancellationToken cancellationToken = default(CancellationToken));
        Task<QualityReport> InspectAsync(string mediaPath, CancellationToken cancellationToken = default(CancellationToken));
    }
    public interface IAssetStore
    {
        Task<MediaAsset> SaveAsync(Stream content, string fileName, string contentType, CancellationToken cancellationToken = default(CancellationToken));
    }
    public interface IYouTubePublisher
    {
        Task<PublicationResult> PublishAsync(PublicationRequest request, PublicationApproval approval, CancellationToken cancellationToken = default(CancellationToken));
    }
    public sealed class VideoGenerationRequest
    {
        public string Prompt { get; set; }
        public string Model { get; set; }
        public string AspectRatio { get; set; } = "16:9";
        public int DurationSeconds { get; set; } = 8;
    }
    public sealed class AudioGenerationRequest
    {
        public string Prompt { get; set; }
        public string Voice { get; set; }
        public string Language { get; set; }
        public string Type { get; set; } = "Narration";
    }
    public sealed class TimelineDocument
    {
        public string Id { get; set; }
        public IList<MediaAsset> Assets { get; set; } = new List<MediaAsset>();
        public string Format { get; set; } = "mp4";
        public string AspectRatio { get; set; } = "16:9";
    }
    public sealed class MediaAsset
    {
        public string Id { get; set; }
        public string Path { get; set; }
        public string ContentType { get; set; }
        public double DurationSeconds { get; set; }
    }
    public sealed class QualityReport
    {
        public bool Passed { get; set; }
        public IList<string> Issues { get; set; } = new List<string>();
    }
    public sealed class PublicationRequest
    {
        public string VideoPath { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public IList<string> Tags { get; set; } = new List<string>();
        public bool PrivateByDefault { get; set; } = true;
    }
    public sealed class PublicationApproval
    {
        public string SessionId { get; }
        public DateTime ApprovedAt { get; }
        internal PublicationApproval(string sessionId)
        {
            SessionId = sessionId;
            ApprovedAt = DateTime.UtcNow;
        }
    }
    public sealed class PublicationResult
    {
        public string VideoId { get; set; }
        public string Url { get; set; }
        public string Visibility { get; set; }
    }
}
