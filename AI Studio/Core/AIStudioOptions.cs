namespace MiMFa.Engine.AI.Studio
{
    public class AIStudioOptions
    {
        public string Name { get; set; } = "New AI Studio Project";
        public string Language { get; set; } = "auto";
        public int TargetDurationMinutes { get; set; } = 10;
        public string AspectRatio { get; set; } = "16:9";
        public string OutputDirectory { get; set; }
        public string ContentType { get; set; } = "YouTube";
    }
}