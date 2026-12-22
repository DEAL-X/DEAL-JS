using MiMFa.Net.Browsers.Sessions;
using MiMFa.Net.Browsers.Protocols.DevTools;
using Newtonsoft.Json.Linq;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace MiMFa.Net.Browsers.Objects
{
    /// <summary>Protocol-independent host facade for a remote browser page.</summary>
    public sealed class BrowserPage : IDisposable
    {
        private readonly BrowserPageSession _session;

        public string TargetId => _session.TargetId;
        public string Url => _session.Url;
        public string Title => _session.Title;
        public bool IsCompleted => _session.IsCompleted;
        internal int ContextVersion => _session.ContextVersion;

        internal BrowserPage(BrowserPageSession session)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
        }

        public void Dispose() => _session.Dispose();

        internal void Initialize() => _session.Initialize();
        internal Task InitializeAsync() => _session.InitializeAsync();

        public object Execute(string expression) => _session.Execute(expression);
        public T Execute<T>(string expression) => _session.Execute<T>(expression);
        public Task<object> ExecuteAsync(string expression) => _session.ExecuteAsync(expression);
        public Task<T> ExecuteAsync<T>(string expression) => _session.ExecuteAsync<T>(expression);
        public string Evaluate(string expression) => _session.Evaluate(expression);
        public Task<string> EvaluateAsync(string expression) => _session.EvaluateAsync(expression);
        public string EvaluateObject(string expression) => _session.EvaluateObject(expression);
        public Task<string> EvaluateObjectAsync(string expression) => _session.EvaluateObjectAsync(expression);

        public JObject SendCommand(string method, JObject parameters = null)
        {
            if (_session is IDevToolsPageCommandSession commandSession)
                return commandSession.SendCommand(method, parameters);
            throw new NotSupportedException("The selected browser page session does not support DevTools commands.");
        }
        public Task<JObject> SendCommandAsync(string method, JObject parameters = null)
        {
            if (_session is IDevToolsPageCommandSession commandSession)
                return commandSession.SendCommandAsync(method, parameters);
            throw new NotSupportedException("The selected browser page session does not support DevTools commands.");
        }
        internal string CallFunctionObject(string objectId, string functionDeclaration, JArray arguments = null) => _session.CallFunctionObject(objectId, functionDeclaration, arguments);
        internal Task<string> CallFunctionObjectAsync(string objectId, string functionDeclaration, JArray arguments = null) => _session.CallFunctionObjectAsync(objectId, functionDeclaration, arguments);
        internal string CallFunctionValue(string objectId, string functionDeclaration, JArray arguments = null) => _session.CallFunctionValue(objectId, functionDeclaration, arguments);
        internal Task<string> CallFunctionValueAsync(string objectId, string functionDeclaration, JArray arguments = null) => _session.CallFunctionValueAsync(objectId, functionDeclaration, arguments);
        internal BrowserValue CallFunction(string objectId, string functionDeclaration, JArray arguments = null) => CallFunctionAsync(objectId, functionDeclaration, arguments).GetAwaiter().GetResult();
        internal Task<BrowserValue> CallFunctionAsync(string objectId, string functionDeclaration, JArray arguments = null) => _session.CallFunctionAsync(objectId, functionDeclaration, arguments);
        internal void ReleaseObject(string objectId) => _session.ReleaseObject(objectId);
        internal Task ReleaseObjectAsync(string objectId) => _session.ReleaseObjectAsync(objectId);

        public object Navigate(string url, int timeoutMilliseconds = 60000) => _session.Navigate(url, timeoutMilliseconds);
        public Task<object> NavigateAsync(string url, int timeoutMilliseconds = 60000) => _session.NavigateAsync(url, timeoutMilliseconds);
        public object ReplaceNavigate(string url, int timeoutMilliseconds = 60000) => _session.ReplaceNavigate(url, timeoutMilliseconds);
        public Task<object> ReplaceNavigateAsync(string url, int timeoutMilliseconds = 60000) => _session.ReplaceNavigateAsync(url, timeoutMilliseconds);
        public void Refresh() => _session.Refresh();
        public Task RefreshAsync() => _session.RefreshAsync();
        public string GetDocumentHtml() => Evaluate("document.documentElement ? document.documentElement.outerHTML : null");
        public Task<string> GetDocumentHtmlAsync() => EvaluateAsync("document.documentElement ? document.documentElement.outerHTML : null");
        public string GetDocumentText() => Evaluate("document.documentElement ? document.documentElement.innerText : null");
        public Task<string> GetDocumentTextAsync() => EvaluateAsync("document.documentElement ? document.documentElement.innerText : null");
        public string GetUrl() => Evaluate("location.href");
        public Task<string> GetUrlAsync() => EvaluateAsync("location.href");
        public string GetTitle() => Evaluate("document.title");
        public Task<string> GetTitleAsync() => EvaluateAsync("document.title");

        public object GoBack() => _session.GoBack();
        public Task<object> GoBackAsync() => _session.GoBackAsync();
        public object GoNext() => _session.GoNext();
        public Task<object> GoNextAsync() => _session.GoNextAsync();
        public object Go(int delta) => _session.Go(delta);
        public Task<object> GoAsync(int delta) => _session.GoAsync(delta);
        public object Reload() => _session.Reload();
        public Task<object> ReloadAsync() => _session.ReloadAsync();
        public void Close() => _session.Close();
        public Task CloseAsync() => _session.CloseAsync();

        public static object ToClrValue(JToken token)
        {
            if (token == null || token.Type == JTokenType.Null || token.Type == JTokenType.Undefined)
                return null;
            if (token is JObject obj)
                return obj.Properties().ToDictionary(property => property.Name, property => ToClrValue(property.Value));
            if (token is JArray array)
                return array.Select(ToClrValue).ToArray();
            if (token is JValue value)
                return value.Value;
            return token.ToString();
        }
    }
}