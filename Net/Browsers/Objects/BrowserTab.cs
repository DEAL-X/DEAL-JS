using MiMFa.Net.Browsers;
using MiMFa.Net.Browsers.Objects.Files;
using MiMFa.Net.Browsers.Protocols.DevTools;
using MiMFa.Net.Browsers.Sessions;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MiMFa.Net.Browsers.Objects
{
    /// <summary>A browser tab and its protocol-independent page operations.</summary>
    public sealed class BrowserTab : IDisposable
    {
        private readonly Browser _browser;
        private BrowserPageSession _session;

        internal BrowserTab Page => this;

        internal BrowserPageSession PageSession
        {
            get
            {
                if (_session == null)
                    _session = _browser.GetPage(Id).PageSession;
                return _session;
            }
        }

        public string Id { get; }
        public string TargetId => Id;
        public string Type { get; set; }
        public string Url => Evaluate("location.href");
        public string Title => Evaluate("document.title");
        public string WebSocketDebuggerUrl { get; set; }
        public bool IsCurrent { get; set; }
        public bool IsActive => Execute<bool>("document.hasFocus() && document.visibilityState === 'visible'");
        public bool IsLoaded => Execute<bool>("document.readyState === 'complete'");
        public bool IsCompleted => PageSession.IsCompleted;
        public Task<bool> IsCompletedAsync => Task.FromResult(IsCompleted);
        public Task<bool> IsActiveAsync => ExecuteAsync<bool>("document.hasFocus() && document.visibilityState === 'visible'");
        public Task<bool> IsLoadedAsync => ExecuteAsync<bool>("document.readyState === 'complete'");
        public BrowserWindow Window { get; }
        public BrowserWindows Windows { get; }
        public BrowserWindow window => Window;
        public object document => Window?.GetProperty("document");
        internal int ContextVersion => PageSession.ContextVersion;

        internal BrowserTab(Browser browser, string id, string type = "page", string webSocketDebuggerUrl = null, bool isCurrent = false)
        {
            _browser = browser ?? throw new ArgumentNullException(nameof(browser));
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Type = type;
            WebSocketDebuggerUrl = webSocketDebuggerUrl;
            IsCurrent = isCurrent;
            Window = new BrowserWindow(this);
            Windows = new BrowserWindows(this);
        }

        internal BrowserTab(Browser browser, BrowserPageSession session, string id, string type = "page", string webSocketDebuggerUrl = null, bool isCurrent = false)
            : this(browser, id, type, webSocketDebuggerUrl, isCurrent)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
        }

        internal BrowserTab(Browser browser, BrowserTab tab) : this(browser, tab?.Id, tab?.Type, tab?.WebSocketDebuggerUrl, tab != null && tab.IsCurrent)
        {
            if (tab == null) throw new ArgumentNullException(nameof(tab));
            _session = tab._session;
        }

        internal void DisposeSession() => _session?.Dispose();
        internal void Initialize() => PageSession.Initialize();
        internal Task InitializeAsync() => PageSession.InitializeAsync();

        public void Dispose()
        {
            try { Close(); }
            catch { /* The browser session owns and disposes its page sessions. */ }
        }

        public object Execute(string expression) => PageSession.Execute(expression);
        public T Execute<T>(string expression) => PageSession.Execute<T>(expression);
        public Task<object> ExecuteAsync(string expression) => PageSession.ExecuteAsync(expression);
        public Task<T> ExecuteAsync<T>(string expression) => PageSession.ExecuteAsync<T>(expression);
        public string Evaluate(string expression) => PageSession.Evaluate(expression);
        public Task<string> EvaluateAsync(string expression) => PageSession.EvaluateAsync(expression);
        public string EvaluateObject(string expression) => PageSession.EvaluateObject(expression);
        public Task<string> EvaluateObjectAsync(string expression) => PageSession.EvaluateObjectAsync(expression);

        public JObject SendCommand(string method, JObject parameters = null)
        {
            if (PageSession is IDevToolsPageCommandSession commandSession)
                return commandSession.SendCommand(method, parameters);
            throw new NotSupportedException("The selected browser page session does not support DevTools commands.");
        }
        public Task<JObject> SendCommandAsync(string method, JObject parameters = null)
        {
            if (PageSession is IDevToolsPageCommandSession commandSession)
                return commandSession.SendCommandAsync(method, parameters);
            throw new NotSupportedException("The selected browser page session does not support DevTools commands.");
        }
        internal string CallFunctionObject(string objectId, string functionDeclaration, JArray arguments = null) => PageSession.CallFunctionObject(objectId, functionDeclaration, arguments);
        internal Task<string> CallFunctionObjectAsync(string objectId, string functionDeclaration, JArray arguments = null) => PageSession.CallFunctionObjectAsync(objectId, functionDeclaration, arguments);
        internal string CallFunctionValue(string objectId, string functionDeclaration, JArray arguments = null) => PageSession.CallFunctionValue(objectId, functionDeclaration, arguments);
        internal Task<string> CallFunctionValueAsync(string objectId, string functionDeclaration, JArray arguments = null) => PageSession.CallFunctionValueAsync(objectId, functionDeclaration, arguments);
        internal BrowserValue CallFunction(string objectId, string functionDeclaration, JArray arguments = null) => CallFunctionAsync(objectId, functionDeclaration, arguments).GetAwaiter().GetResult();
        internal Task<BrowserValue> CallFunctionAsync(string objectId, string functionDeclaration, JArray arguments = null) => PageSession.CallFunctionAsync(objectId, functionDeclaration, arguments);
        internal void ReleaseObject(string objectId) => PageSession.ReleaseObject(objectId);
        internal Task ReleaseObjectAsync(string objectId) => PageSession.ReleaseObjectAsync(objectId);

        public object Navigate(string url, int timeoutMilliseconds = 60000) => PageSession.Navigate(ResolveAddress(url), ResolveTimeout(timeoutMilliseconds));
        public Task<object> NavigateAsync(string url, int timeoutMilliseconds = 60000) => PageSession.NavigateAsync(ResolveAddress(url), ResolveTimeout(timeoutMilliseconds));
        public object ReplaceNavigate(string url, int timeoutMilliseconds = 60000) => PageSession.ReplaceNavigate(ResolveAddress(url), ResolveTimeout(timeoutMilliseconds));
        public Task<object> ReplaceNavigateAsync(string url, int timeoutMilliseconds = 60000) => PageSession.ReplaceNavigateAsync(ResolveAddress(url), ResolveTimeout(timeoutMilliseconds));
        public object Load(string address, int timeoutMilliseconds = 0) =>
            ReplaceNavigate(ResolveAddress(string.IsNullOrWhiteSpace(address) ? "about:blank" : address), ResolveTimeout(timeoutMilliseconds));
        public Task<object> LoadAsync(string address, int timeoutMilliseconds = 0) =>
            ReplaceNavigateAsync(ResolveAddress(string.IsNullOrWhiteSpace(address) ? "about:blank" : address), ResolveTimeout(timeoutMilliseconds));
        public void Refresh() => PageSession.Refresh();
        public Task RefreshAsync() => PageSession.RefreshAsync();
        public string GetDocumentHtml() => Evaluate("document.documentElement ? document.documentElement.outerHTML : null");
        public Task<string> GetDocumentHtmlAsync() => EvaluateAsync("document.documentElement ? document.documentElement.outerHTML : null");
        public string GetDocumentText() => Evaluate("document.documentElement ? document.documentElement.innerText : null");
        public Task<string> GetDocumentTextAsync() => EvaluateAsync("document.documentElement ? document.documentElement.innerText : null");
        public string GetUrl() => Evaluate("location.href");
        public Task<string> GetUrlAsync() => EvaluateAsync("location.href");
        public string GetTitle() => Evaluate("document.title");
        public Task<string> GetTitleAsync() => EvaluateAsync("document.title");

        public object Reload() => PageSession.Reload();
        public Task<object> ReloadAsync() => PageSession.ReloadAsync();
        public object GoBack() => PageSession.GoBack();
        public Task<object> GoBackAsync() => PageSession.GoBackAsync();
        public object GoNext() => PageSession.GoNext();
        public Task<object> GoNextAsync() => PageSession.GoNextAsync();
        public object Go(string address, int timeoutMilliseconds = 0) =>
            string.IsNullOrWhiteSpace(address) ? GoBack() : Navigate(address, timeoutMilliseconds);
        public Task<object> GoAsync(string address, int timeoutMilliseconds = 0) =>
            string.IsNullOrWhiteSpace(address) ? GoBackAsync() : NavigateAsync(address, timeoutMilliseconds);
        public object Go(int delta) => PageSession.Go(delta);
        public Task<object> GoAsync(int delta) => PageSession.GoAsync(delta);
        public string SetLocation(string address, bool addHistoryEntry = false) => SetLocationAsync(address, addHistoryEntry).GetAwaiter().GetResult();
        public Task<string> SetLocationAsync(string address, bool addHistoryEntry = false)
        {
            string operation = addHistoryEntry ? "pushState" : "replaceState";
            return EvaluateAsync("history." + operation + "(null, null, " + Json(address == null ? null : ResolveAddress(address)) + "); location.href");
        }
        public string Locate(string address) => SetLocation(address, false);
        public Task<string> LocateAsync(string address) => SetLocationAsync(address, false);
        public string Relocate(string address) => SetLocation(address, true);
        public Task<string> RelocateAsync(string address) => SetLocationAsync(address, true);

        public bool Close() => _browser.Close(Id);
        public Task<bool> CloseAsync() => _browser.CloseAsync(Id);

        public IList<BrowserFileSystemFileHandle> Open(string optionsJson = null) => OpenAsync(optionsJson).GetAwaiter().GetResult();
        public async Task<IList<BrowserFileSystemFileHandle>> OpenAsync(string optionsJson = null)
        {
            string objectId = await EvaluateObjectAsync("window.showOpenFilePicker(" + NormalizePickerOptions(optionsJson) + ")").ConfigureAwait(false);
            try
            {
                string lengthText = await CallFunctionValueAsync(objectId, "function(){return this.length}").ConfigureAwait(false);
                int length = int.Parse(lengthText, System.Globalization.CultureInfo.InvariantCulture);
                var handles = new List<BrowserFileSystemFileHandle>(length);
                for (int i = 0; i < length; i++)
                {
                    string handleId = await CallFunctionObjectAsync(objectId, "function(index){return this[index]}",
                        new JArray { new JObject { ["value"] = i } }).ConfigureAwait(false);
                    handles.Add(new BrowserFileSystemFileHandle(this, handleId));
                }
                return handles;
            }
            finally { await ReleaseObjectAsync(objectId).ConfigureAwait(false); }
        }

        public BrowserFileSystemFileHandle Save(string optionsJson = null) => SaveAsync(optionsJson).GetAwaiter().GetResult();
        public async Task<BrowserFileSystemFileHandle> SaveAsync(string optionsJson = null)
        {
            string objectId = await EvaluateObjectAsync("window.showSaveFilePicker(" + NormalizePickerOptions(optionsJson) + ")").ConfigureAwait(false);
            return new BrowserFileSystemFileHandle(this, objectId);
        }

        internal string ResolveAddress(string address) => _browser.ResolveAddress(address, Url);
        private int ResolveTimeout(int timeoutMilliseconds) => timeoutMilliseconds > 0 ? timeoutMilliseconds : _browser.Timeout;

        private static string NormalizePickerOptions(string optionsJson)
        {
            if (string.IsNullOrWhiteSpace(optionsJson)) return "{}";
            var options = JObject.Parse(optionsJson);
            return options.ToString(Newtonsoft.Json.Formatting.None);
        }

        private static string Json(string value) => Newtonsoft.Json.JsonConvert.ToString(value);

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