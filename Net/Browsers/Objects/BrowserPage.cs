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
    public class BrowserPage : IDisposable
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

        internal virtual BrowserPageSession PageSession
        {
            get
            {
                if (_session == null)
                    _session = _browser.Pages.Get(Id).PageSession;
                return _session;
            }
        }
        public string WebSocketDebuggerUrl { get; set; }

        public string Id { get; }
        public string id => Id;
        public string Type { get; set; }
        public string type { get => Type; set => Type = value; } 
        public string Url => Evaluate("location.href");
        public string url => Url;
        public string Title => Evaluate("document.title");
        public string title => Title;
        public bool IsCurrent { get; set; }
        public bool isCurrent { get => IsCurrent; set => IsCurrent = value; } 
        public bool IsActive => Execute<bool>("document.hasFocus() && document.visibilityState === 'visible'");
        public bool isActive => IsActive;
        public Task<bool> IsActiveAsync => ExecuteAsync<bool>("document.hasFocus() && document.visibilityState === 'visible'");
        public Task<bool> isActiveAsync => IsActiveAsync;
        public virtual bool IsLoaded => Execute<bool>("document.readyState === 'complete'");
        public bool isLoaded => IsLoaded;
        public virtual Task<bool> IsLoadedAsync => ExecuteAsync<bool>("document.readyState === 'complete'");
        public Task<bool> isLoadedAsync => IsLoadedAsync;
        public virtual bool IsCompleted => PageSession.IsCompleted;
        public bool isCompleted => IsCompleted;
        public bool IsComplete => IsCompleted;
        public bool isComplete => IsComplete;
        public virtual Task<bool> IsCompletedAsync => Task.FromResult(IsCompleted);
        public Task<bool> IsCompleteAsync => IsCompletedAsync;
        public Task<bool> isCompleteAsync => IsCompleteAsync;
        public Task<bool> isCompletedAsync => IsCompletedAsync;

        public BrowserWindow Window { get; }
        public BrowserWindow window => Window;
        private readonly BrowserWindows _windows;
        public BrowserWindows Windows => _windows.Refresh();
        public BrowserWindows windows => Windows;
        public object document => Window?.GetProperty("document");
        internal int ContextVersion => PageSession.ContextVersion;


        /// <summary>
        /// Gets or sets whether navigation methods wait for the document to reach the completed state.
        /// Navigation itself still waits for the normal document-loaded event.
        /// </summary>
        public virtual bool WaitToComplete { get; set; } = false;
        public bool waitToComplete { get => WaitToComplete; set => WaitToComplete = value; }

        public BrowserPage WaitForCompletion(int timeoutMilliseconds = 60000)
        {
            WaitForCompletionAsync(timeoutMilliseconds).GetAwaiter().GetResult();
            return this;
        }
        public async Task<BrowserPage> WaitForCompletionAsync(int timeoutMilliseconds = 60000)
        {
            var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMilliseconds > 0 ? timeoutMilliseconds : 60000);
            while (!IsCompleted)
            {
                if (DateTime.UtcNow >= deadline)
                    throw new TimeoutException("The page did not reach the completed state before the timeout.");
                await Task.Delay(100).ConfigureAwait(false);
            }
            return this;
        }
        protected BrowserPage WaitForCompletion(BrowserPage page, int timeoutMilliseconds = 60000)
        {
            return WaitToComplete && page != null ? page.WaitForCompletion(timeoutMilliseconds) : page;
        }
        protected Task<BrowserPage> WaitForCompletionAsync(BrowserPage page, int timeoutMilliseconds = 60000)
        {
            return WaitToComplete && page != null
                ? page.WaitForCompletionAsync(timeoutMilliseconds)
                : Task.FromResult(page);
        }
   
        protected BrowserPage()
        {
            Id = "browser";
            Type = "browser";
            Window = new BrowserWindow(this);
            _windows = new BrowserWindows(this);
        }
        internal BrowserPage(Browser browser, string id, string type = "page", string webSocketDebuggerUrl = null, bool isCurrent = false)
        {
            _browser = browser ?? throw new ArgumentNullException(nameof(browser));
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Type = type;
            WebSocketDebuggerUrl = webSocketDebuggerUrl;
            IsCurrent = isCurrent;
            Window = new BrowserWindow(this);
            _windows = new BrowserWindows(this);
        }
        internal BrowserPage(Browser browser, BrowserPageSession session, string id, string type = "page", string webSocketDebuggerUrl = null, bool isCurrent = false)
            : this(browser, id, type, webSocketDebuggerUrl, isCurrent)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
        }

        internal void Initialize() => PageSession.Initialize();
        internal Task InitializeAsync() => PageSession.InitializeAsync();

        public virtual void Dispose()
        {
            try { Close(); }
            catch { /* The browser session owns and disposes its page sessions. */ }
        }
        internal void DisposeSession()
        {
            lock (_sessionLock)
            {
                _session?.Dispose();
                _session = null;
            }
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


        public virtual BrowserPage Open(string url = null, int timeoutMilliseconds = 0)
        {
            if (!(PageSession is IDevToolsPageCommandSession))
                throw new NotSupportedException("The selected browser protocol cannot clear the complete page navigation history.");
            SendCommand("Page.resetNavigationHistory");
            return Navigate(string.IsNullOrWhiteSpace(url) ? "about:blank" : url, timeoutMilliseconds);
        }
        public virtual async Task<BrowserPage> OpenAsync(string url = null, int timeoutMilliseconds = 0)
        {
            if (!(PageSession is IDevToolsPageCommandSession))
                throw new NotSupportedException("The selected browser protocol cannot clear the complete page navigation history.");
            await SendCommandAsync("Page.resetNavigationHistory").ConfigureAwait(false);
            return await NavigateAsync(string.IsNullOrWhiteSpace(url) ? "about:blank" : url, timeoutMilliseconds).ConfigureAwait(false);
        }
        public virtual bool Close() => _browser.Session.Close(Id);
        public virtual Task<bool> CloseAsync() => _browser.Session.CloseAsync(Id);
        public virtual bool Activate() => _browser.Session.Activate(Id);
        public virtual Task<bool> ActivateAsync() => _browser.Session.ActivateAsync(Id);

        public virtual BrowserPage Navigate(string url, int timeoutMilliseconds = 60000) { PageSession.Navigate(ResolveAddress(url), ResolveTimeout(timeoutMilliseconds)); return WaitForCompletion(this, timeoutMilliseconds); }
        public virtual async Task<BrowserPage> NavigateAsync(string url, int timeoutMilliseconds = 60000) { await PageSession.NavigateAsync(ResolveAddress(url), ResolveTimeout(timeoutMilliseconds)).ConfigureAwait(false); return await WaitForCompletionAsync(this, timeoutMilliseconds).ConfigureAwait(false); }
        public virtual BrowserPage ReplaceNavigate(string url, int timeoutMilliseconds = 60000) { PageSession.ReplaceNavigate(ResolveAddress(url), ResolveTimeout(timeoutMilliseconds)); return WaitForCompletion(this, timeoutMilliseconds); }
        public virtual async Task<BrowserPage> ReplaceNavigateAsync(string url, int timeoutMilliseconds = 60000) { await PageSession.ReplaceNavigateAsync(ResolveAddress(url), ResolveTimeout(timeoutMilliseconds)).ConfigureAwait(false); return await WaitForCompletionAsync(this, timeoutMilliseconds).ConfigureAwait(false); }
        public virtual BrowserPage Refresh() { PageSession.Refresh(); return WaitForCompletion(this); }
        public virtual async Task<BrowserPage> RefreshAsync() { await PageSession.RefreshAsync().ConfigureAwait(false); return await WaitForCompletionAsync(this).ConfigureAwait(false); }
        public string GetDocumentHtml() => Evaluate("document.documentElement ? document.documentElement.outerHTML : null");
        public Task<string> GetDocumentHtmlAsync() => EvaluateAsync("document.documentElement ? document.documentElement.outerHTML : null");
        public string GetDocumentText() => Evaluate("document.documentElement ? document.documentElement.innerText : null");
        public Task<string> GetDocumentTextAsync() => EvaluateAsync("document.documentElement ? document.documentElement.innerText : null");
        public string GetUrl() => Evaluate("location.href");
        public Task<string> GetUrlAsync() => EvaluateAsync("location.href");
        public string GetTitle() => Evaluate("document.title");
        public Task<string> GetTitleAsync() => EvaluateAsync("document.title");

        public virtual BrowserPage Reload() { PageSession.Reload(); return WaitForCompletion(this); }
        public virtual async Task<BrowserPage> ReloadAsync() { await PageSession.ReloadAsync().ConfigureAwait(false); return await WaitForCompletionAsync(this).ConfigureAwait(false); }
        public virtual BrowserPage GoBack() { PageSession.GoBack(); return WaitForCompletion(this); }
        public virtual async Task<BrowserPage> GoBackAsync() { await PageSession.GoBackAsync().ConfigureAwait(false); return await WaitForCompletionAsync(this).ConfigureAwait(false); }
        public virtual BrowserPage GoNext() { PageSession.GoNext(); return WaitForCompletion(this); }
        public virtual async Task<BrowserPage> GoNextAsync() { await PageSession.GoNextAsync().ConfigureAwait(false); return await WaitForCompletionAsync(this).ConfigureAwait(false); }
        public virtual BrowserPage Go(string address, int timeoutMilliseconds = 0) => string.IsNullOrWhiteSpace(address) ? GoBack() : Navigate(address, timeoutMilliseconds);
        public virtual Task<BrowserPage> GoAsync(string address, int timeoutMilliseconds = 0) => string.IsNullOrWhiteSpace(address) ? GoBackAsync() : NavigateAsync(address, timeoutMilliseconds);
        public virtual BrowserPage Go(int delta) { PageSession.Go(delta); return WaitForCompletion(this); }
        public virtual async Task<BrowserPage> GoAsync(int delta) { await PageSession.GoAsync(delta).ConfigureAwait(false); return await WaitForCompletionAsync(this).ConfigureAwait(false); }
        public virtual BrowserPage SetLocation(string address, bool addHistoryEntry = false) { SetLocationAsync(address, addHistoryEntry).GetAwaiter().GetResult(); return this; }
        public virtual async Task<BrowserPage> SetLocationAsync(string address, bool addHistoryEntry = false)
        {
            string operation = addHistoryEntry ? "pushState" : "replaceState";
            await EvaluateAsync("history." + operation + "(null, null, " + Json(address == null ? null : ResolveAddress(address)) + "); location.href").ConfigureAwait(false);
            return await WaitForCompletionAsync(this).ConfigureAwait(false);
        }
        public virtual BrowserPage Locate(string address) => SetLocation(address, false);
        public virtual Task<BrowserPage> LocateAsync(string address) => SetLocationAsync(address, false);
        public virtual BrowserPage Relocate(string address) => SetLocation(address, true);
        public virtual Task<BrowserPage> RelocateAsync(string address) => SetLocationAsync(address, true);

        public IList<BrowserFileSystemFileHandle> OpenFiles(string optionsJson = null) => OpenFilesAsync(optionsJson).GetAwaiter().GetResult();
        public async Task<IList<BrowserFileSystemFileHandle>> OpenFilesAsync(string optionsJson = null)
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
        public BrowserFileSystemFileHandle OpenFile(string optionsJson = null) => OpenFileAsync(optionsJson).GetAwaiter().GetResult();
        public async Task<BrowserFileSystemFileHandle> OpenFileAsync(string optionsJson = null) => (await OpenFilesAsync(optionsJson ?? "{multiple: false}")).FirstOrDefault();
        public BrowserFileSystemFileHandle SaveFile(string optionsJson = null) => SaveFileAsync(optionsJson).GetAwaiter().GetResult();
        public async Task<BrowserFileSystemFileHandle> SaveFileAsync(string optionsJson = null)
        {
            string objectId = await EvaluateObjectAsync("window.showSaveFilePicker(" + NormalizePickerOptions(optionsJson) + ")").ConfigureAwait(false);
            return new BrowserFileSystemFileHandle(this, objectId);
        }


        public virtual BrowserPage open(string url = null, int timeoutMilliseconds = 0) => Open(url, timeoutMilliseconds);
        public virtual Task<BrowserPage> openAsync(string url = null, int timeoutMilliseconds = 0) => OpenAsync(url, timeoutMilliseconds);
        public virtual bool close() => Close();
        public virtual Task<bool> closeAsync() => CloseAsync();
        public virtual bool activate() => Activate();
        public virtual Task<bool> activateAsync() => ActivateAsync();

        public virtual BrowserPage refresh() => Refresh();
        public virtual Task<BrowserPage> refreshAsync() => RefreshAsync();
        public virtual BrowserPage navigate(string url, int timeoutMilliseconds = 60000) => Navigate(url, timeoutMilliseconds);
        public virtual Task<BrowserPage> navigateAsync(string url, int timeoutMilliseconds = 60000) => NavigateAsync(url, timeoutMilliseconds);
        public virtual BrowserPage replaceNavigate(string url, int timeoutMilliseconds = 60000) => ReplaceNavigate(url, timeoutMilliseconds);
        public virtual Task<BrowserPage> replaceNavigateAsync(string url, int timeoutMilliseconds = 60000) => ReplaceNavigateAsync(url, timeoutMilliseconds);
      
        public virtual BrowserPage Load(string address, int timeoutMilliseconds = 0) => Navigate(string.IsNullOrWhiteSpace(address) ? "about:blank" : address, timeoutMilliseconds);
        public virtual Task<BrowserPage> LoadAsync(string address, int timeoutMilliseconds = 0) => NavigateAsync(string.IsNullOrWhiteSpace(address) ? "about:blank" : address, timeoutMilliseconds);
        public virtual BrowserPage load(string address, int timeoutMilliseconds = 0) => Load(address, timeoutMilliseconds);
        public virtual Task<BrowserPage> loadAsync(string address, int timeoutMilliseconds = 0) => LoadAsync(address, timeoutMilliseconds);
        public virtual BrowserPage reload() => Reload();
        public virtual Task<BrowserPage> reloadAsync() => ReloadAsync();
    
        public virtual BrowserPage goBack() => GoBack();
        public virtual Task<BrowserPage> goBackAsync() => GoBackAsync();
        public virtual BrowserPage goNext() => GoNext();
        public virtual Task<BrowserPage> goNextAsync() => GoNextAsync();
        public virtual BrowserPage go(string address, int timeoutMilliseconds = 0) => Go(address, timeoutMilliseconds);
        public virtual Task<BrowserPage> goAsync(string address, int timeoutMilliseconds = 0) => GoAsync(address, timeoutMilliseconds);
        public virtual BrowserPage go(int delta) => Go(delta);
        public virtual Task<BrowserPage> goAsync(int delta) => GoAsync(delta);
      
        public virtual BrowserPage setLocation(string address, bool addHistoryEntry = false) => SetLocation(address, addHistoryEntry);
        public virtual Task<BrowserPage> setLocationAsync(string address, bool addHistoryEntry = false) => SetLocationAsync(address, addHistoryEntry);
        public virtual BrowserPage locate(string address) => Locate(address);
        public virtual Task<BrowserPage> locateAsync(string address) => LocateAsync(address);
        public virtual BrowserPage relocate(string address) => Relocate(address);
        public virtual Task<BrowserPage> relocateAsync(string address) => RelocateAsync(address);

        public IList<BrowserFileSystemFileHandle> openFiles(string optionsJson = null) => OpenFiles(optionsJson);
        public async Task<IList<BrowserFileSystemFileHandle>> openFilesAsync(string optionsJson = null) => await OpenFilesAsync(optionsJson);
        public BrowserFileSystemFileHandle openFile(string optionsJson = null) => OpenFile(optionsJson);
        public async Task<BrowserFileSystemFileHandle> openFileAsync(string optionsJson = null) => await OpenFileAsync(optionsJson);
        public BrowserFileSystemFileHandle saveFile(string optionsJson = null) => SaveFile(optionsJson);
        public async Task<BrowserFileSystemFileHandle> saveFileAsync(string optionsJson = null) => await SaveFileAsync(optionsJson);

        protected virtual string ResolveAddress(string address) => _browser.ResolveAddress(address, Url);
        protected virtual int ResolveTimeout(int timeoutMilliseconds) => timeoutMilliseconds > 0 ? timeoutMilliseconds : _browser.Timeout;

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