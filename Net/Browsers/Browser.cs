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
    public sealed class Browser : BrowserPage, IDisposable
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
        /// <summary>Disables Chromium QUIC/HTTP3 when launching the browser.</summary>
        public bool DisableQuic
        {
            get => (Driver as ChromiumDriver)?.DisableQuic ?? false;
            set
            {
                if (Driver is ChromiumDriver chromiumDriver) chromiumDriver.DisableQuic = value;
                else throw new NotSupportedException("QUIC configuration is available only for Chromium-based browsers.");
            }
        }
        public string Endpoint => Driver.Endpoint;
        public int Timeout { get => Driver.Timeout; set => Driver.Timeout = value; }
        public bool IsAlive => Driver.IsAlive;
        public bool IsAvailable => Session.IsAvailable();
        public Task<bool> IsAvailableAsync => Session.IsAvailableAsync();

        public override bool WaitToComplete
        {
            get => Page?.WaitToComplete ?? base.WaitToComplete;
            set
            {
                base.WaitToComplete = value;
                if (Page != null) Page.WaitToComplete = value;
            }
        }
        public override bool IsLoaded => Page?.IsLoaded ?? false;
        public override Task<bool> IsLoadedAsync => Page?.IsLoadedAsync ?? Task.FromResult(false);
        public override bool IsCompleted => Page?.IsCompleted ?? false;
        public override Task<bool> IsCompletedAsync => Page?.IsCompletedAsync ?? Task.FromResult(false);
        internal override BrowserPageSession PageSession => Page?.PageSession ?? throw new InvalidOperationException("The browser has no active page.");
        public BrowserPages Pages => GetPages();

        public int? WindowId => Session.WindowId;
        public BrowserPage Page => Session.Page;
        public BrowserPage page => Page;

        public string Current => _navigationIndex >= 0 && _navigationIndex < _navigationEntries.Count
            ? _navigationEntries[_navigationIndex]
            : null;
        public string Back => _navigationIndex > 0
            ? _navigationEntries[_navigationIndex - 1]
            : null;
        public string Next => _navigationIndex >= 0 && _navigationIndex < _navigationEntries.Count - 1
            ? _navigationEntries[_navigationIndex + 1]
            : null;

        // Navigation state (previously global DEAL variables)
        private readonly List<string> _navigationEntries = new List<string>();
        private int _navigationIndex = -1;

        public void UpdateNavigation(string url, bool goingBack)
        {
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
        public void ResetNavigation()
        {
            _navigationEntries.Clear();
            _navigationIndex = -1;
        }

        public Browser(string host = null, int? port = null, string driverPath = null, int? windowId = null, BrowserDriver driver = null)
        {
            Driver = driver ?? new ChromeDriver(host, port, driverPath);
            Session = Driver.CreateSession(this, windowId);
            Downloads = new BrowserDownloads(this);
            Permissions = new BrowserPermissions(this);
            Runtime = new BrowserRuntime(this);
        }

        public override void Dispose()
        {
            Session.Dispose();
            Driver.Dispose();
        }

        public void Initial() => Session.Initial();
        public void CloseBrowser() => Session.CloseBrowser();
        public override bool Close() { CloseBrowser(); return true; }
        public override Task<bool> CloseAsync() { CloseBrowser(); return Task.FromResult(true); }
        public override bool Activate() => Page != null && Session.Activate(Page.Id);
        public override Task<bool> ActivateAsync() => Page == null ? Task.FromResult(false) : Session.ActivateAsync(Page.Id);
        public void Final() => Dispose();

        public BrowserPages GetPages() => Session.GetPages();
        public Task<BrowserPages> GetPagesAsync() => Session.GetPagesAsync();
        public override BrowserPage Open(string url = null, int timeoutMilliseconds = 0)
        {
            bool waitToComplete = WaitToComplete;
            BrowserPage page = Session.Open(url ?? "about:blank", timeoutMilliseconds);
            page.WaitToComplete = waitToComplete;
            return WaitForCompletion(page, timeoutMilliseconds);
        }
        public override async Task<BrowserPage> OpenAsync(string url = null, int timeoutMilliseconds = 0)
        {
            bool waitToComplete = WaitToComplete;
            BrowserPage page = await Session.OpenAsync(url ?? "about:blank", timeoutMilliseconds).ConfigureAwait(false);
            page.WaitToComplete = waitToComplete;
            return await WaitForCompletionAsync(page, timeoutMilliseconds).ConfigureAwait(false);
        }

        public string ResolveAddress(string address, string baseAddress = null)
        {
            if (string.IsNullOrWhiteSpace(address)) return address;
            string resolved = Resource == null ? address : Resource.Normalize(address, baseAddress);
            if (Uri.TryCreate(resolved, UriKind.Absolute, out var uri))
                return uri.IsFile ? new Uri(Path.GetFullPath(uri.LocalPath)).AbsoluteUri : resolved;
            return Path.IsPathRooted(resolved) || File.Exists(resolved)
                ? new Uri(Path.GetFullPath(resolved)).AbsoluteUri
                : resolved;
        }
        protected override string ResolveAddress(string address) => ResolveAddress(address, Page?.Url);
        protected override int ResolveTimeout(int timeoutMilliseconds) => timeoutMilliseconds > 0 ? timeoutMilliseconds : Timeout;

        internal BrowserPage ResolvePage(string id) => Session.Get(id);
        internal Task<BrowserPage> ResolvePageAsync(string id) => Session.GetAsync(id);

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
