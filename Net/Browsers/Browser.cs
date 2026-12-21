using MiMFa.Net;
using MiMFa.Net.Browsers.Drivers;
using MiMFa.Net.Browsers.Objects;
using MiMFa.Net.Browsers.Services;
using MiMFa.Net.Browsers.Sessions;
using MiMFa.Net.Browsers.Protocols.Common;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using MiMFa.Core.Resources;

namespace MiMFa.Net.Browsers
{
    /// <summary>Browser-independent provider facade over a selected browser driver and session.</summary>
    public sealed class Browser : IDisposable
    {
        public BrowserDriver Driver { get; }
        public BrowserSession Session { get; }
        public BrowserDownloads Downloads { get; }
        public BrowserPermissions Permissions { get; }
        public BrowserRuntime Runtime { get; }
        public ResourceProvider Resource { get; set; }
        public Process Process { get => Driver.Process; set => Driver.Process = value; }
        public string DriverPath { get => Driver.DriverPath; set => Driver.DriverPath = value; }
        public string Host { get => Driver.Host; set => Driver.Host = value; }
        public int Port { get => Driver.Port; set => Driver.Port = value; }
        public bool RandomizedPort { get => Driver.RandomizedPort; set => Driver.RandomizedPort = value; }
        public string Endpoint => Driver.Endpoint;
        public int Timeout { get => Driver.Timeout; set => Driver.Timeout = value; }
        public bool IsAlive => Driver.IsAlive;
        public bool IsLoaded => Session.Tab?.IsLoaded ?? false;
        public bool IsAvailable => Session.IsAvailable();
        public Task<bool> IsAvailableAsync => Session.IsAvailableAsync();
        public Task<bool> IsLoadedAsync => Session.Tab == null ? Task.FromResult(false) : Session.Tab.IsLoadedAsync;

        public int? WindowId => Session.WindowId;
        public BrowserPage CurrentPage => Session.CurrentPage;
        public BrowserTab Tab => Session.Tab;
        public BrowserTabs Tabs => GetTabs();

        public BrowserTab tab => Tab;
        public BrowserPage page => Tab?.Page;
        public BrowserWindow window => Tab?.Window;

        internal string ResolveAddress(string address, string baseAddress = null)
        {
            if (string.IsNullOrWhiteSpace(address)) return address;
            string resolved = Resource == null ? address : Resource.Normalize(address, baseAddress);
            if (Uri.TryCreate(resolved, UriKind.Absolute, out var uri))
                return uri.IsFile ? new Uri(Path.GetFullPath(uri.LocalPath)).AbsoluteUri : resolved;
            return Path.IsPathRooted(resolved) || File.Exists(resolved)
                ? new Uri(Path.GetFullPath(resolved)).AbsoluteUri
                : resolved;
        }

        // Navigation state (previously global DEAL variables)
        private readonly List<string> _navigationEntries = new List<string>();
        private int _navigationIndex = -1;
        private bool _loaded = false;

        public string Current => _navigationIndex >= 0 && _navigationIndex < _navigationEntries.Count
            ? _navigationEntries[_navigationIndex]
            : null;

        public string Back => _navigationIndex > 0
            ? _navigationEntries[_navigationIndex - 1]
            : null;

        public string Next => _navigationIndex >= 0 && _navigationIndex < _navigationEntries.Count - 1
            ? _navigationEntries[_navigationIndex + 1]
            : null;

        public bool Loaded => _loaded;

        internal void UpdateNavigation(string url, bool goingBack)
        {
            _loaded = url != null;
            if (url == null)
            {
                _navigationEntries.Clear();
                _navigationIndex = -1;
            }
            else if (goingBack)
            {
                if (_navigationIndex > 0 && _navigationEntries[_navigationIndex - 1] == url)
                {
                    _navigationIndex--;
                }
                else
                {
                    _navigationEntries.Clear();
                    if (_navigationEntries.Count == 0)
                    {
                        _navigationEntries.Add(url);
                    }
                    else
                    {
                        _navigationEntries.Add(url);
                        _navigationEntries.Add(_navigationEntries[_navigationIndex]);
                    }
                    _navigationIndex = 0;
                }
            }
            else
            {
                if (_navigationIndex < 0 || _navigationIndex >= _navigationEntries.Count || _navigationEntries[_navigationIndex] != url)
                {
                    var newEntries = _navigationEntries.Count == 0 ? new List<string>() : _navigationEntries.GetRange(0, _navigationIndex + 1);
                    _navigationEntries.Clear();
                    _navigationEntries.AddRange(newEntries);
                    _navigationIndex = _navigationEntries.Count - 1;
                }
                _navigationEntries.Add(url);
                _navigationIndex = _navigationEntries.Count - 1;
            }
        }

        internal void ResetNavigation()
        {
            _navigationEntries.Clear();
            _navigationIndex = -1;
            _loaded = false;
        }

        internal void SetLoaded(bool loaded) => _loaded = loaded;


        public Browser(string host = null, int? port = null, string driverPath = null, int? windowId = null, BrowserDriver driver = null)
        {
            Driver = driver ?? new ChromeDriver(host, port, driverPath);
            Session = Driver.CreateSession(this, windowId);
            Downloads = new BrowserDownloads(this);
            Permissions = new BrowserPermissions(this);
            Runtime = new BrowserRuntime(this);
        }

        public void Dispose()
        {
            Session.Dispose();
            Driver.Dispose();
        }

        public void Initial() => Session.Initial();
        public void CloseBrowser() => Session.CloseBrowser();
        public void Close() => CloseBrowser();
        public void Final() => Dispose();

        public bool Activate(BrowserTab tab) => tab != null && Session.Activate(tab.Id);
        public bool Activate(string targetId) => Session.Activate(targetId);
        public Task<bool> ActivateAsync(string targetId) => Session.ActivateAsync(targetId);
        public bool Close(string targetId) => Session.Close(targetId);
        public Task<bool> CloseAsync(string targetId) => Session.CloseAsync(targetId);

        public BrowserTabs GetTabs() => Session.GetTabs();
        public Task<BrowserTabs> GetTabsAsync() => Session.GetTabsAsync();
        public BrowserPage GetPage(string targetId) => Session.GetPage(targetId);
        public Task<BrowserPage> GetPageAsync(string targetId) => Session.GetPageAsync(targetId);
        public BrowserTab GetTab(string targetId) => Session.GetTab(targetId);
        public Task<BrowserTab> GetTabAsync(string targetId) => Session.GetTabAsync(targetId);
        public BrowserTab OpenTab(string url = null, int timeoutMilliseconds = 0) => Session.OpenTab(url, timeoutMilliseconds);
        public Task<BrowserTab> OpenTabAsync(string url = null, int timeoutMilliseconds = 0) => Session.OpenTabAsync(url, timeoutMilliseconds);
        public BrowserPage OpenPage(string url = null, int timeoutMilliseconds = 0) => Session.OpenPage(url, timeoutMilliseconds);
        public Task<BrowserPage> OpenPageAsync(string url = null, int timeoutMilliseconds = 0) => Session.OpenAsync(url, timeoutMilliseconds);
        public BrowserTab Open(string url = null, int timeoutMilliseconds = 0) => Session.OpenTab(url ?? "about:blank", timeoutMilliseconds);
        public Task<BrowserPage> OpenAsync(string url = null, int timeoutMilliseconds = 0) => OpenPageAsync(url, timeoutMilliseconds);
        public BrowserPage Load(string url, int timeoutMilliseconds = 0)
        {
            SetLoaded(false);
            var page = Session.Load(url, timeoutMilliseconds);
            if (page != null)
            {
                UpdateNavigation(page.Url, false);
                SetLoaded(true);
            }
            return page;
        }
        public async Task<BrowserPage> LoadAsync(string url, int timeoutMilliseconds = 0)
        {
            SetLoaded(false);
            var page = await Session.LoadAsync(url, timeoutMilliseconds).ConfigureAwait(false);
            if (page != null)
            {
                UpdateNavigation(page.Url, false);
                SetLoaded(true);
            }
            return page;
        }

        public object Reload() => Session.Reload();
        public Task<object> ReloadAsync() => Session.ReloadAsync();
        public object Navigate(string address, int timeoutMilliseconds = 0) => Go(address, timeoutMilliseconds);
        public Task<object> NavigateAsync(string address, int timeoutMilliseconds = 0) => GoAsync(address, timeoutMilliseconds);
        public object Go(string address, int timeoutMilliseconds = 0)
        {
            SetLoaded(false);
            var result = Session.Go(address, timeoutMilliseconds);
            var url = result?.ToString();
            UpdateNavigation(url, string.IsNullOrWhiteSpace(address));
            SetLoaded(url != null);
            return result;
        }
        public async Task<object> GoAsync(string address, int timeoutMilliseconds = 0)
        {
            SetLoaded(false);
            var result = await Session.GoAsync(address, timeoutMilliseconds).ConfigureAwait(false);
            var url = result?.ToString();
            UpdateNavigation(url, string.IsNullOrWhiteSpace(address));
            SetLoaded(url != null);
            return result;
        }
        public object Go(int delta) => Tab?.Go(delta);
        public Task<object> GoAsync(int delta) => Tab == null ? Task.FromResult<object>(null) : Tab.GoAsync(delta);
        public object GoBack() => Session.GoBack();
        public Task<object> GoBackAsync() => Session.GoBackAsync();
        public object GoNext() => Session.GoNext();
        public Task<object> GoNextAsync() => Session.GoNextAsync();public object Locate(string address) => SetLocation(address, false);
       
        public Task<string> LocateAsync(string address) => SetLocationAsync(address, false);
        public string Relocate(string address) => SetLocation(address, true);
        public Task<string> RelocateAsync(string address) => SetLocationAsync(address, true);
    
        public string SetLocation(string address, bool addHistoryEntry = false) => Session.SetLocation(address, addHistoryEntry);
        public Task<string> SetLocationAsync(string address, bool addHistoryEntry = false) => Session.SetLocationAsync(address, addHistoryEntry);


        internal JObject SendBrowserCommand(string method, JObject parameters = null)
        {
            if (Session is IBrowserCommandSession commandSession)
                return commandSession.SendBrowserCommand(method, parameters);
            throw new NotSupportedException("The selected browser driver does not support browser-level protocol commands.");
        }

        internal Task<JObject> SendBrowserCommandAsync(string method, JObject parameters = null)
        {
            if (Session is IBrowserCommandSession commandSession)
                return commandSession.SendBrowserCommandAsync(method, parameters);
            throw new NotSupportedException("The selected browser driver does not support browser-level protocol commands.");
        }
    }
}
