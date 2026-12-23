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
    /// <summary>A browser page and its protocol-independent document operations.</summary>
    public sealed class BrowserPage : IDisposable
    {
        private readonly Browser _browser;
        private BrowserPageSession _session;
        private readonly object _sessionLock = new object();

        internal bool HasSession { get { lock (_sessionLock) return _session != null; } }

        internal void AttachSession(BrowserPageSession session)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            lock (_sessionLock)
            {
                if (_session == null) _session = session;
                else session.Dispose();
            }
        }

        internal BrowserPageSession Session
        {
            get
            {
                if (_session == null)
                    _session = _browser.Pages.Get(Id).Session;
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
        public bool IsCompleted => Session.IsCompleted;
        public Task<bool> IsCompletedAsync => Task.FromResult(IsCompleted);
        public Task<bool> IsActiveAsync => ExecuteAsync<bool>("document.hasFocus() && document.visibilityState === 'visible'");
        public Task<bool> IsLoadedAsync => ExecuteAsync<bool>("document.readyState === 'complete'");
        public BrowserWindow Window { get; }
        public BrowserWindows Windows { get; }
        public BrowserWindow window => Window;
        public object document => Window?.GetProperty("document");
        internal int ContextVersion => Session.ContextVersion;

        internal BrowserPage(Browser browser, string id, string type = "page", string webSocketDebuggerUrl = null, bool isCurrent = false)
        {
            _browser = browser ?? throw new ArgumentNullException(nameof(browser));
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Type = type;
            WebSocketDebuggerUrl = webSocketDebuggerUrl;
            IsCurrent = isCurrent;
            Window = new BrowserWindow(this);
            Windows = new BrowserWindows(this);
        }

        internal BrowserPage(Browser browser, BrowserPageSession session, string id, string type = "page", string webSocketDebuggerUrl = null, bool isCurrent = false)
            : this(browser, id, type, webSocketDebuggerUrl, isCurrent)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
        }

        internal void DisposeSession()
        {
            lock (_sessionLock)
            {
                _session?.Dispose();
                _session = null;
            }
        }
        internal void Initialize() => Session.Initialize();
        internal Task InitializeAsync() => Session.InitializeAsync();

        public void Dispose()
        {
            try { Close(); }
            catch { /* The browser session owns and disposes its page sessions. */ }
        }

        public object Execute(string expression) => Session.Execute(expression);
        public T Execute<T>(string expression) => Session.Execute<T>(expression);
        public Task<object> ExecuteAsync(string expression) => Session.ExecuteAsync(expression);
        public Task<T> ExecuteAsync<T>(string expression) => Session.ExecuteAsync<T>(expression);
        public string Evaluate(string expression) => Session.Evaluate(expression);
        public Task<string> EvaluateAsync(string expression) => Session.EvaluateAsync(expression);
        public string EvaluateObject(string expression) => Session.EvaluateObject(expression);
        public Task<string> EvaluateObjectAsync(string expression) => Session.EvaluateObjectAsync(expression);

        public JObject SendCommand(string method, JObject parameters = null)
        {
            if (Session is IDevToolsPageCommandSession commandSession)
                return commandSession.SendCommand(method, parameters);
            throw new NotSupportedException("The selected browser page session does not support DevTools commands.");
        }
        public Task<JObject> SendCommandAsync(string method, JObject parameters = null)
        {
            if (Session is IDevToolsPageCommandSession commandSession)
                return commandSession.SendCommandAsync(method, parameters);
            throw new NotSupportedException("The selected browser page session does not support DevTools commands.");
        }
        internal string CallFunctionObject(string objectId, string functionDeclaration, JArray arguments = null) => Session.CallFunctionObject(objectId, functionDeclaration, arguments);
        internal Task<string> CallFunctionObjectAsync(string objectId, string functionDeclaration, JArray arguments = null) => Session.CallFunctionObjectAsync(objectId, functionDeclaration, arguments);
        internal string CallFunctionValue(string objectId, string functionDeclaration, JArray arguments = null) => Session.CallFunctionValue(objectId, functionDeclaration, arguments);
        internal Task<string> CallFunctionValueAsync(string objectId, string functionDeclaration, JArray arguments = null) => Session.CallFunctionValueAsync(objectId, functionDeclaration, arguments);
        internal BrowserValue CallFunction(string objectId, string functionDeclaration, JArray arguments = null) => CallFunctionAsync(objectId, functionDeclaration, arguments).GetAwaiter().GetResult();
        internal Task<BrowserValue> CallFunctionAsync(string objectId, string functionDeclaration, JArray arguments = null) => Session.CallFunctionAsync(objectId, functionDeclaration, arguments);
        internal void ReleaseObject(string objectId) => Session.ReleaseObject(objectId);
        internal Task ReleaseObjectAsync(string objectId) => Session.ReleaseObjectAsync(objectId);

        public object Navigate(string url, int timeoutMilliseconds = 60000) => Session.Navigate(ResolveAddress(url), ResolveTimeout(timeoutMilliseconds));
        public Task<object> NavigateAsync(string url, int timeoutMilliseconds = 60000) => Session.NavigateAsync(ResolveAddress(url), ResolveTimeout(timeoutMilliseconds));
        public object ReplaceNavigate(string url, int timeoutMilliseconds = 60000) => Session.ReplaceNavigate(ResolveAddress(url), ResolveTimeout(timeoutMilliseconds));
        public Task<object> ReplaceNavigateAsync(string url, int timeoutMilliseconds = 60000) => Session.ReplaceNavigateAsync(ResolveAddress(url), ResolveTimeout(timeoutMilliseconds));
        public object Load(string address, int timeoutMilliseconds = 0) =>
            ReplaceNavigate(ResolveAddress(string.IsNullOrWhiteSpace(address) ? "about:blank" : address), ResolveTimeout(timeoutMilliseconds));
        public Task<object> LoadAsync(string address, int timeoutMilliseconds = 0) =>
            ReplaceNavigateAsync(ResolveAddress(string.IsNullOrWhiteSpace(address) ? "about:blank" : address), ResolveTimeout(timeoutMilliseconds));
        public void Refresh() => Session.Refresh();
        public Task RefreshAsync() => Session.RefreshAsync();
        public string GetDocumentHtml() => Evaluate("document.documentElement ? document.documentElement.outerHTML : null");
        public Task<string> GetDocumentHtmlAsync() => EvaluateAsync("document.documentElement ? document.documentElement.outerHTML : null");
        public string GetDocumentText() => Evaluate("document.documentElement ? document.documentElement.innerText : null");
        public Task<string> GetDocumentTextAsync() => EvaluateAsync("document.documentElement ? document.documentElement.innerText : null");
        public string GetUrl() => Evaluate("location.href");
        public Task<string> GetUrlAsync() => EvaluateAsync("location.href");
        public string GetTitle() => Evaluate("document.title");
        public Task<string> GetTitleAsync() => EvaluateAsync("document.title");

        public object Reload() => Session.Reload();
        public Task<object> ReloadAsync() => Session.ReloadAsync();
        public object GoBack() => Session.GoBack();
        public Task<object> GoBackAsync() => Session.GoBackAsync();
        public object GoNext() => Session.GoNext();
        public Task<object> GoNextAsync() => Session.GoNextAsync();
        public object Go(string address, int timeoutMilliseconds = 0) =>
            string.IsNullOrWhiteSpace(address) ? GoBack() : Navigate(address, timeoutMilliseconds);
        public Task<object> GoAsync(string address, int timeoutMilliseconds = 0) =>
            string.IsNullOrWhiteSpace(address) ? GoBackAsync() : NavigateAsync(address, timeoutMilliseconds);
        public object Go(int delta) => Session.Go(delta);
        public Task<object> GoAsync(int delta) => Session.GoAsync(delta);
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

        public bool Activate() => _browser.Session.Activate(Id);
        public Task<bool> ActivateAsync() => _browser.Session.ActivateAsync(Id);
        public bool Close() => _browser.Session.Close(Id);
        public Task<bool> CloseAsync() => _browser.Session.CloseAsync(Id);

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