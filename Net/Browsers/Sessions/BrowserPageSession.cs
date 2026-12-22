using MiMFa.Net.Browsers.Objects;
using Newtonsoft.Json.Linq;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace MiMFa.Net.Browsers.Sessions
{
    /// <summary>Protocol-neutral operations exposed by one browser page session.</summary>
    public abstract class BrowserPageSession : IDisposable
    {
        private int _contextVersion;
        public abstract string TargetId { get; }
        public abstract string Url { get; protected set; }
        public abstract string Title { get; protected set; }
        internal int ContextVersion => Volatile.Read(ref _contextVersion);
        protected void InvalidateContext() => Interlocked.Increment(ref _contextVersion);

        public abstract void Dispose();

        internal virtual void Initialize() => InitializeAsync().GetAwaiter().GetResult();
        internal abstract Task InitializeAsync();

        public virtual object Execute(string expression) => ExecuteAsync(expression).GetAwaiter().GetResult();
        public abstract Task<object> ExecuteAsync(string expression);
        public virtual T Execute<T>(string expression) => (T)Execute(expression);
        public virtual async Task<T> ExecuteAsync<T>(string expression) => (T)await ExecuteAsync(expression);
        public virtual string Evaluate(string expression) => EvaluateAsync(expression).GetAwaiter().GetResult();
        public abstract Task<string> EvaluateAsync(string expression);
        public virtual string EvaluateObject(string expression) => EvaluateObjectAsync(expression).GetAwaiter().GetResult();
        public abstract Task<string> EvaluateObjectAsync(string expression);

        internal virtual string CallFunctionObject(string objectId, string functionDeclaration, JArray arguments = null) => CallFunctionObjectAsync(objectId, functionDeclaration, arguments).GetAwaiter().GetResult();
        internal abstract Task<string> CallFunctionObjectAsync(string objectId, string functionDeclaration, JArray arguments = null);
        internal virtual string CallFunctionValue(string objectId, string functionDeclaration, JArray arguments = null) => CallFunctionValueAsync(objectId, functionDeclaration, arguments).GetAwaiter().GetResult();
        internal abstract Task<string> CallFunctionValueAsync(string objectId, string functionDeclaration, JArray arguments = null);
        internal abstract Task<BrowserValue> CallFunctionAsync(string objectId, string functionDeclaration, JArray arguments = null);

        internal virtual void ReleaseObject(string objectId) => ReleaseObjectAsync(objectId).GetAwaiter().GetResult();
        internal abstract Task ReleaseObjectAsync(string objectId);

        public virtual object Navigate(string url, int timeoutMilliseconds = 60000) => NavigateAsync(url, timeoutMilliseconds).GetAwaiter().GetResult();
        public abstract Task<object> NavigateAsync(string url, int timeoutMilliseconds = 60000);
        public virtual object ReplaceNavigate(string url, int timeoutMilliseconds = 60000) => ReplaceNavigateAsync(url, timeoutMilliseconds).GetAwaiter().GetResult();
        public abstract Task<object> ReplaceNavigateAsync(string url, int timeoutMilliseconds = 60000);
        public virtual void Refresh() => RefreshAsync().GetAwaiter().GetResult();
        public abstract Task RefreshAsync();
        public virtual object GoBack() => GoBackAsync().GetAwaiter().GetResult();
        public abstract Task<object> GoBackAsync();
        public virtual object GoNext() => GoNextAsync().GetAwaiter().GetResult();
        public abstract Task<object> GoNextAsync();
        public virtual object Go(int delta) => GoAsync(delta).GetAwaiter().GetResult();
        public abstract Task<object> GoAsync(int delta);
        public virtual object Reload() => ReloadAsync().GetAwaiter().GetResult();
        public abstract Task<object> ReloadAsync(); 
        public virtual void Close() => CloseAsync().GetAwaiter().GetResult();
        public abstract Task CloseAsync();
    }
}