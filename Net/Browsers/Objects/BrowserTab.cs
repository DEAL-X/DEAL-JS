using MiMFa.Net.Browsers;
using MiMFa.Net.Browsers.Objects.Files;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MiMFa.Net.Browsers.Objects
{
    /// <summary>A lightweight tab handle. Its page and related objects are resolved on demand.</summary>
    public sealed class BrowserTab : IDisposable
    {
        private readonly Browser _browser;

        internal BrowserPage Page => _browser.GetPage(Id);
        public string Id { get; }
        public string Type { get; set; }
        public string Url => Page.Evaluate("location.href");
        public string Title => Page.Evaluate("document.title");
        public string WebSocketDebuggerUrl { get; set; }
        public bool IsCurrent { get; set; }
        public bool IsActive => Page.Execute<bool>("document.hasFocus() && document.visibilityState === 'visible'");
        public bool IsLoaded => Page.Execute<bool>("document.readyState === 'complete'");
        public bool IsCompleted => Page?.IsCompleted ?? false;
        public Task<bool> IsCompletedAsync => Task.FromResult(IsCompleted);
        public Task<bool> IsActiveAsync => Page.ExecuteAsync<bool>("document.hasFocus() && document.visibilityState === 'visible'");
        public Task<bool> IsLoadedAsync => Page.ExecuteAsync<bool>("document.readyState === 'complete'");
        public BrowserWindow Window { get; }
        public BrowserWindows Windows { get; }

        public BrowserWindow window => Window;
        public object document => Window?.GetProperty("document");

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

        internal BrowserTab(Browser browser, BrowserPage page) : this(browser, page?.TargetId)
        {
            if (page == null) throw new ArgumentNullException(nameof(page));
        }

        public void Dispose()
        {
            try { Close(); }
            catch { /* The browser session owns and disposes its page sessions. */ }
        }

        public object Load(string address, int timeoutMilliseconds = 0) =>
            Page.ReplaceNavigate(ResolveAddress(string.IsNullOrWhiteSpace(address) ? "about:blank" : address), ResolveTimeout(timeoutMilliseconds));
        public Task<object> LoadAsync(string address, int timeoutMilliseconds = 0) =>
            Page.ReplaceNavigateAsync(ResolveAddress(string.IsNullOrWhiteSpace(address) ? "about:blank" : address), ResolveTimeout(timeoutMilliseconds));
        public object Navigate(string address, int timeoutMilliseconds = 0) =>
            Page.Navigate(ResolveAddress(address), ResolveTimeout(timeoutMilliseconds));
        public Task<object> NavigateAsync(string address, int timeoutMilliseconds = 0) =>
            Page.NavigateAsync(ResolveAddress(address), ResolveTimeout(timeoutMilliseconds));
        public object Reload() => Page.Reload();
        public Task<object> ReloadAsync() => Page.ReloadAsync();
        public object GoBack() => Page.GoBack();
        public Task<object> GoBackAsync() => Page.GoBackAsync();
        public object GoNext() => Page.GoNext();
        public Task<object> GoNextAsync() => Page.GoNextAsync();
        public object Go(string address, int timeoutMilliseconds = 0) =>
            string.IsNullOrWhiteSpace(address) ? GoBack() : Navigate(address, timeoutMilliseconds);
        public Task<object> GoAsync(string address, int timeoutMilliseconds = 0) =>
            string.IsNullOrWhiteSpace(address) ? GoBackAsync() : NavigateAsync(address, timeoutMilliseconds);
        public object Go(int delta) => Page.Go(delta);
        public Task<object> GoAsync(int delta) => Page.GoAsync(delta);
        public string SetLocation(string address, bool addHistoryEntry = false) => SetLocationAsync(address, addHistoryEntry).GetAwaiter().GetResult();
        public Task<string> SetLocationAsync(string address, bool addHistoryEntry = false)
        {
            string operation = addHistoryEntry ? "pushState" : "replaceState";
            return Page.EvaluateAsync("history." + operation + "(null, null, " + Json(address == null ? null : ResolveAddress(address)) + "); location.href");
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
            string objectId = await Page.EvaluateObjectAsync(
                "window.showOpenFilePicker(" + NormalizePickerOptions(optionsJson) + ")").ConfigureAwait(false);
            try
            {
                string lengthText = await Page.CallFunctionValueAsync(objectId, "function(){return this.length}").ConfigureAwait(false);
                int length = int.Parse(lengthText, System.Globalization.CultureInfo.InvariantCulture);
                var handles = new List<BrowserFileSystemFileHandle>(length);
                for (int i = 0; i < length; i++)
                {
                    string handleId = await Page.CallFunctionObjectAsync(objectId,
                        "function(index){return this[index]}",
                        new JArray { new JObject { ["value"] = i } }).ConfigureAwait(false);
                    handles.Add(new BrowserFileSystemFileHandle(Page, handleId));
                }
                return handles;
            }
            finally { await Page.ReleaseObjectAsync(objectId).ConfigureAwait(false); }
        }

        public BrowserFileSystemFileHandle Save(string optionsJson = null) => SaveAsync(optionsJson).GetAwaiter().GetResult();
        public async Task<BrowserFileSystemFileHandle> SaveAsync(string optionsJson = null)
        {
            string objectId = await Page.EvaluateObjectAsync(
                "window.showSaveFilePicker(" + NormalizePickerOptions(optionsJson) + ")").ConfigureAwait(false);
            return new BrowserFileSystemFileHandle(Page, objectId);
        }

        internal string ResolveAddress(string address) => _browser.ResolveAddress(address, Page.Url);
        private int ResolveTimeout(int timeoutMilliseconds) => timeoutMilliseconds > 0 ? timeoutMilliseconds : _browser.Timeout;

        private static string NormalizePickerOptions(string optionsJson)
        {
            if (string.IsNullOrWhiteSpace(optionsJson)) return "{}";
            var options = JObject.Parse(optionsJson);
            return options.ToString(Newtonsoft.Json.Formatting.None);
        }

        private static string Json(string value) => Newtonsoft.Json.JsonConvert.ToString(value);
    }
}
