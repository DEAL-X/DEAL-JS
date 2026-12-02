using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using MiMFa.Engine.AI.Studio.Workflow;
using Newtonsoft.Json;
namespace MiMFa.Engine.AI.Studio.Storage
{
    public class JsonProductionStore : IProductionStore
    {
        public string DirectoryPath { get; }
        public JsonProductionStore(string directoryPath)
        {
            if (string.IsNullOrWhiteSpace(directoryPath)) throw new ArgumentException("A storage directory is required.", nameof(directoryPath));
            DirectoryPath = Path.GetFullPath(directoryPath);
            Directory.CreateDirectory(DirectoryPath);
        }
        public async Task SaveAsync(ProductionSession session, CancellationToken cancellationToken = default(CancellationToken))
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            cancellationToken.ThrowIfCancellationRequested();
            session.UpdatedAt = DateTime.UtcNow;\n            session.Version++;
            var path = GetPath(session.Id);
            var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            var json = JsonConvert.SerializeObject(session, Formatting.Indented);
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, true))
            using (var writer = new StreamWriter(stream))
            {
                await writer.WriteAsync(json).ConfigureAwait(false);
                await writer.FlushAsync().ConfigureAwait(false);
            }
            cancellationToken.ThrowIfCancellationRequested();
            if (File.Exists(path)) File.Replace(temporary, path, null);
            else File.Move(temporary, path);
        }
        public async Task<ProductionSession> GetAsync(string id, CancellationToken cancellationToken = default(CancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var path = GetPath(id);
            if (!File.Exists(path)) return null;
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, true))
            using (var reader = new StreamReader(stream))
            {
                var json = await reader.ReadToEndAsync().ConfigureAwait(false);
                cancellationToken.ThrowIfCancellationRequested();
                return JsonConvert.DeserializeObject<ProductionSession>(json);
            }
        }
        private string GetPath(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || id.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) throw new ArgumentException("Invalid session id.", nameof(id));
            return Path.Combine(DirectoryPath, id + ".json");
        }
    }
}