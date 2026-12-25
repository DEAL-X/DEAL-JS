using MiMFa.Net.Browsers.Objects;
using Newtonsoft.Json.Linq;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace MiMFa.Net.Browsers.Sessions
{
    /// <summary>Protocol-neutral operations exposed by one browser page session.</summary>
    internal abstract class BrowserPageSession : IDisposable
    {
        private int _contextVersion;
        private int _isCompleted;
        private CancellationTokenSource _completionShutdown;
        public bool IsCompleted => Volatile.Read(ref _isCompleted) == 1;
        public abstract string TargetId { get; }
        public abstract string Url { get; protected set; }
        public abstract string Title { get; protected set; }
        internal int ContextVersion => Volatile.Read(ref _contextVersion);
        protected void InvalidateContext() => Interlocked.Increment(ref _contextVersion);
        protected void ResetCompletion() => Interlocked.Exchange(ref _isCompleted, 0);

        protected const string CompletionInstallScript = @"(function(){if(window.__dealCompletion)return;const state=window.__dealCompletion={pending:0,last:performance.now()};const touch=()=>state.last=performance.now();const begin=()=>{state.pending++;touch();let ended=false;return()=>{if(!ended){ended=true;state.pending=Math.max(0,state.pending-1);touch();}};};const originalFetch=window.fetch;if(originalFetch)window.fetch=function(){const end=begin();try{return originalFetch.apply(this,arguments).then(value=>{end();return value;},error=>{end();throw error;});}catch(error){end();throw error;}};const xhr=window.XMLHttpRequest;if(xhr){const originalOpen=xhr.prototype.open;const originalSend=xhr.prototype.send;xhr.prototype.open=function(){this.__dealTracked=false;return originalOpen.apply(this,arguments);};xhr.prototype.send=function(){if(!this.__dealTracked){this.__dealTracked=true;const end=begin();this.addEventListener('loadend',end,{once:true});}return originalSend.apply(this,arguments);};}const track=e=>{if(!e||e.nodeType!==1||e.__dealTracked)return;const tag=e.tagName;const pending=tag==='IMG'&&!e.complete||tag==='SCRIPT'&&!!e.src||tag==='LINK'&&e.rel==='stylesheet'&&!e.sheet;if(!pending)return;e.__dealTracked=true;const end=begin();e.addEventListener('load',end,{once:true});e.addEventListener('error',end,{once:true});};const scan=n=>{track(n);if(n.querySelectorAll)n.querySelectorAll('img,script[src],link[rel=stylesheet]').forEach(track);};document.querySelectorAll('img,script[src],link[rel=stylesheet]').forEach(track);new MutationObserver(records=>{touch();for(const record of records){if(record.type==='attributes')track(record.target);for(const node of record.addedNodes)scan(node);}}).observe(document,{subtree:true,childList:true,characterData:true,attributes:true,attributeFilter:['src','href','rel']});})();";
        private const string CompletionCheckScript = "(function(){if(!window.__dealCompletion){" + CompletionInstallScript + "}return document.readyState==='complete'&&window.__dealCompletion.pending===0&&performance.now()-window.__dealCompletion.last>=1000?'true':'false';})()";

        protected async Task InitializeCompletionAsync()
        {
            try { await EvaluateAsync(CompletionInstallScript).ConfigureAwait(false); }
            catch { }
            if (_completionShutdown != null) return;
            _completionShutdown = new CancellationTokenSource();
            _ = MonitorCompletionAsync(_completionShutdown.Token);
        }

        private async Task MonitorCompletionAsync(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    string completed = await EvaluateAsync(CompletionCheckScript).ConfigureAwait(false);
                    if (string.Equals(completed, "true", StringComparison.OrdinalIgnoreCase))
                        Interlocked.Exchange(ref _isCompleted, 1);
                }
                catch { }
                try { await Task.Delay(200, cancellationToken).ConfigureAwait(false); }
                catch (OperationCanceledException) { break; }
            }
        }

        protected void DisposeCompletionMonitor()
        {
            var shutdown = _completionShutdown;
            _completionShutdown = null;
            if (shutdown == null) return;
            shutdown.Cancel();
            shutdown.Dispose();
        }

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