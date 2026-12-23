using MiMFa.Net.Browsers;
using MiMFa.Net.Browsers.Drivers;
using MiMFa.Net.Browsers.Objects;
using MiMFa.Net.Browsers.Protocols.WebDriverBiDi;
using MiMFa.Net.Browsers.Sessions;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace MiMFa.Net.Browsers.Sessions
{
    /// <summary>Firefox browser session implemented with WebDriver BiDi browsing contexts.</summary>
    internal sealed class FirefoxBrowserSession : BrowserSession
    {
        private readonly Browser _browser;
        private readonly FirefoxDriver _driver;
        private readonly ConcurrentDictionary<string, BrowserTab> _tabs = new ConcurrentDictionary<string, BrowserTab>(StringComparer.Ordinal);
        private string _currentContextId;
        private readonly SemaphoreSlim _navigationEventLock = new SemaphoreSlim(1, 1);
        private bool _navigationEventsSubscribed;

        public override int? WindowId => null;
        private BrowserTab _currentTabSession;
        public override BrowserTab Tab
        {
            get
            {
                var tabs = GetTabs();
                var current = tabs.FirstOrDefault(item => item.IsCurrent);
                if (current == null)
                {
                    // No current tab found - browser may have just started without a visible tab.
                    // Create a new tab (about:blank) so Tab is always available.
                    var newTab = OpenTabAsync("about:blank").GetAwaiter().GetResult();
                    return newTab;
                }
                _currentTabSession = GetTabSession(current.Id);
                _currentContextId = current.Id;
                return GetTab(_currentTabSession);
            }
        }

        internal FirefoxBrowserSession(Browser browser, FirefoxDriver driver)
        {
            _browser = browser ?? throw new ArgumentNullException(nameof(browser));
            _driver = driver ?? throw new ArgumentNullException(nameof(driver));
        }

        public override void Dispose()
        {
            foreach (var tab in _tabs.Values) tab.DisposeSession();
            _tabs.Clear();
            _currentTabSession = null;
            _currentContextId = null;
        }

        public override void Initial()
        {
            _driver.Initial();
            _driver.EnsureSession();
            GetTabs();
        }

        public override bool IsAvailable() => _driver.IsAvailable();
        public override Task<bool> IsAvailableAsync() => _driver.IsAvailableAsync();

        public override void CloseBrowser()
        {
            Dispose();
            _driver.Close();
            _navigationEventsSubscribed = false;
        }



        public override BrowserTabs GetTabs() => GetTabsAsync().GetAwaiter().GetResult();

        public override async Task<BrowserTabs> GetTabsAsync()
        {
            await _driver.EnsureSessionAsync().ConfigureAwait(false);
            JObject tree = await _driver.SendAsync("browsingContext.getTree", new JObject { ["maxDepth"] = 0 }).ConfigureAwait(false);
            var contexts = tree["contexts"] as JArray ?? new JArray();
            var result = new List<BrowserTab>();

            foreach (JObject context in contexts.OfType<JObject>())
            {
                string id = (string)context["context"];
                if (string.IsNullOrWhiteSpace(id)) continue;
                var tab = new BrowserTab(_browser, id);
                if (_tabs.TryGetValue(id, out var existingTab))
                {
                    existingTab.Type = tab.Type;
                    existingTab.IsCurrent = tab.IsCurrent;
                    tab = existingTab;
                }
                else
                    tab = _tabs.GetOrAdd(id, tab);
                result.Add(tab);
            }

            string visibleId = await GetVisibleTabIdAsync(result).ConfigureAwait(false);
            if (!string.IsNullOrEmpty(visibleId)) _currentContextId = visibleId;
            else if (!result.Any(item => item.Id == _currentContextId)) _currentContextId = null;

            foreach (var item in result) item.IsCurrent = item.Id == _currentContextId;
            var currentTab = result.FirstOrDefault(item => item.Id == _currentContextId);
            _currentTabSession = currentTab == null ? null : await GetTabSessionAsync(currentTab).ConfigureAwait(false);
            var activeIds = new HashSet<string>(result.Select(item => item.Id), StringComparer.Ordinal);
            foreach (string staleId in _tabs.Keys.Where(id => !activeIds.Contains(id)).Distinct().ToList())
            {
                if (_tabs.TryRemove(staleId, out var staleTab)) staleTab.DisposeSession();
                if (_currentTabSession?.TargetId == staleId) _currentTabSession = null;
                if (_currentContextId == staleId) _currentContextId = null;
            }
            return new BrowserTabs(_browser, result);
        }

        private async Task<string> GetVisibleTabIdAsync(IList<BrowserTab> tabs)
        {
            var previous = tabs.FirstOrDefault(item => item.Id == _currentContextId);
            if (previous != null)
            {
                try
                {
                    object state = await (await GetTabSessionAsync(previous).ConfigureAwait(false)).ExecuteAsync("document.visibilityState").ConfigureAwait(false);
                    if (string.Equals(Convert.ToString(state), "visible", StringComparison.OrdinalIgnoreCase))
                        return previous.Id;
                }
                catch { }
            }

            foreach (var tab in tabs)
            {
                if (tab.Id == _currentContextId) continue;
                try
                {
                    object state = await (await GetTabSessionAsync(tab).ConfigureAwait(false)).ExecuteAsync("document.visibilityState").ConfigureAwait(false);
                    if (string.Equals(Convert.ToString(state), "visible", StringComparison.OrdinalIgnoreCase))
                        return tab.Id;
                }
                catch { }
            }
            return null;
        }

        private BrowserTab GetTabSession(string targetId) => GetTabSessionAsync(targetId).GetAwaiter().GetResult();

        private async Task EnsureNavigationEventsAsync()
        {
            if (_navigationEventsSubscribed) return;
            await _navigationEventLock.WaitAsync().ConfigureAwait(false);
            try
            {
                if (_navigationEventsSubscribed) return;
                await _driver.SendAsync("session.subscribe", new JObject
                {
                    ["events"] = new JArray("browsingContext.navigationStarted")
                }).ConfigureAwait(false);
                _navigationEventsSubscribed = true;
            }
            finally { _navigationEventLock.Release(); }
        }

        private async Task<BrowserTab> GetTabSessionAsync(BrowserTab tab)
        {
            if (tab == null) throw new ArgumentNullException(nameof(tab));
            await _driver.EnsureSessionAsync().ConfigureAwait(false);
            await EnsureNavigationEventsAsync().ConfigureAwait(false);
            if (tab.HasSession) return tab;
            var session = new FirefoxPageSession(tab.Id, _driver.Connection);
            await session.InitializeAsync().ConfigureAwait(false);
            tab.AttachSession(session);
            return tab;
        }

        private async Task<BrowserTab> GetTabSessionAsync(string targetId)
        {
            if (string.IsNullOrWhiteSpace(targetId))
                throw new ArgumentException("A browsing context identifier is required.", nameof(targetId));
            if (!_tabs.TryGetValue(targetId, out var tab))
            {
                var tabs = await GetTabsAsync().ConfigureAwait(false);
                tab = tabs.FirstOrDefault(item => item.Id == targetId);
            }
            if (tab == null) throw new KeyNotFoundException("The browser.tab was not found: " + targetId);
            return await GetTabSessionAsync(tab).ConfigureAwait(false);
        }

        public override BrowserTab GetTab(string targetId) => GetTabAsync(targetId).GetAwaiter().GetResult();

        public override async Task<BrowserTab> GetTabAsync(string targetId)
        {
            var tab = await GetTabSessionAsync(targetId).ConfigureAwait(false);
            return GetTab(tab);
        }

        private BrowserTab GetTab(BrowserTab tab)
        {
            tab = _tabs.GetOrAdd(tab.Id, tab);
            tab.IsCurrent = tab.Id == _currentContextId;
            return tab;
        }

        public override BrowserTab OpenTab(string url, int timeoutMilliseconds = 0) =>
            OpenTabAsync(url, timeoutMilliseconds).GetAwaiter().GetResult();

        public override async Task<BrowserTab> OpenTabAsync(string url, int timeoutMilliseconds = 0)
        {
            var tab = await OpenAsync(url, timeoutMilliseconds).ConfigureAwait(false);
            return GetTab(tab);
        }

        public override async Task<BrowserTab> OpenAsync(string url, int timeoutMilliseconds = 0)
        {
            await _driver.EnsureSessionAsync().ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(url)) url = "about:blank";
            else url = _browser.ResolveAddress(url);

            JObject created = await _driver.SendAsync("browsingContext.create", new JObject
            {
                ["type"] = "tab",
                ["background"] = false
            }).ConfigureAwait(false);
            string id = (string)created["context"];
            if (string.IsNullOrWhiteSpace(id))
                throw new InvalidOperationException("Firefox did not return the identifier of the new tab.");

            var tab = new BrowserTab(_browser, id, isCurrent: true);
            _tabs[id] = tab;
            var page = await GetTabSessionAsync(id).ConfigureAwait(false);
            try
            {
                if (!string.Equals(url, "about:blank", StringComparison.OrdinalIgnoreCase))
                    await page.NavigateAsync(url, timeoutMilliseconds > 0 ? timeoutMilliseconds : _driver.Timeout).ConfigureAwait(false);
                _currentTabSession = page;
                _currentContextId = id;
                return page;
            }
            catch
            {
                try { await _driver.SendAsync("browsingContext.close", new JObject { ["context"] = id }).ConfigureAwait(false); }
                catch { }
                throw;
            }
        }

        public override object Go(string address, int timeoutMilliseconds = 0) =>
            GoAsync(address, timeoutMilliseconds).GetAwaiter().GetResult();

        public override async Task<object> GoAsync(string address, int timeoutMilliseconds = 0)
        {
            if (string.IsNullOrWhiteSpace(address)) return await GoBackAsync().ConfigureAwait(false);
            string url = _browser.ResolveAddress(address, _currentTabSession?.Url);
            if (_currentTabSession == null)
                return (await OpenAsync(url, timeoutMilliseconds).ConfigureAwait(false)).Url;
            return await _currentTabSession.NavigateAsync(url, timeoutMilliseconds > 0 ? timeoutMilliseconds : _driver.Timeout).ConfigureAwait(false);
        }

        public override object Reload() => ReloadAsync().GetAwaiter().GetResult();

        public override async Task<object> ReloadAsync()
        {
            if (_currentTabSession == null) return null;
            return await _currentTabSession.ReloadAsync().ConfigureAwait(false);
        }

        public override string SetLocation(string address, bool addHistoryEntry) =>
            SetLocationAsync(address, addHistoryEntry).GetAwaiter().GetResult();

        public override async Task<string> SetLocationAsync(string address, bool addHistoryEntry)
        {
            if (_currentTabSession == null) throw new InvalidOperationException("There is no current browser.tab.");
            string url = _browser.ResolveAddress(address, _currentTabSession.Url);
            string operation = addHistoryEntry ? "pushState" : "replaceState";
            return await _currentTabSession.EvaluateAsync("history." + operation + "(null, null, " +
                Newtonsoft.Json.JsonConvert.ToString(url) + "); location.href").ConfigureAwait(false);
        }

        public override object GoBack() => GoBackAsync().GetAwaiter().GetResult();
        public override Task<object> GoBackAsync() => _currentTabSession == null ? Task.FromResult<object>(null) : _currentTabSession.GoBackAsync();
        public override object GoNext() => GoNextAsync().GetAwaiter().GetResult();
        public override Task<object> GoNextAsync() => _currentTabSession == null ? Task.FromResult<object>(null) : _currentTabSession.GoNextAsync();

        public override BrowserTab Load(string url, int timeoutMilliseconds = 0) => LoadAsync(url, timeoutMilliseconds).GetAwaiter().GetResult();
        public override Task<BrowserTab> LoadAsync(string url, int timeoutMilliseconds = 0) =>
            OpenAsync(url, timeoutMilliseconds > 0 ? timeoutMilliseconds : _driver.Timeout);

        public override bool Activate(string targetId) => ActivateAsync(targetId).GetAwaiter().GetResult();

        public override async Task<bool> ActivateAsync(string targetId)
        {
            if (string.IsNullOrWhiteSpace(targetId)) return false;
            var tabs = await GetTabsAsync().ConfigureAwait(false);
            if (!tabs.Any(item => item.Id == targetId)) return false;
            await _driver.SendAsync("browsingContext.activate", new JObject { ["context"] = targetId }).ConfigureAwait(false);
            _currentTabSession = await GetTabSessionAsync(targetId).ConfigureAwait(false);
            _currentContextId = targetId;
            foreach (var tab in _tabs.Values) tab.IsCurrent = tab.Id == targetId;
            return true;
        }

        public override bool Close(string targetId) => CloseAsync(targetId).GetAwaiter().GetResult();

        public override async Task<bool> CloseAsync(string targetId)
        {
            if (string.IsNullOrWhiteSpace(targetId)) return false;
            var tabs = await GetTabsAsync().ConfigureAwait(false);
            int closingIndex = tabs.Select((tab, index) => new { tab, index })
                .Where(item => item.tab.Id == targetId).Select(item => item.index).DefaultIfEmpty(-1).First();
            if (closingIndex < 0) return false;
            bool wasCurrent = _currentContextId == targetId || _currentTabSession?.TargetId == targetId;

            string replacementId = null;
            if (wasCurrent && tabs.Count == 1)
                replacementId = (await OpenTabAsync("about:blank").ConfigureAwait(false)).Id;

            await _driver.SendAsync("browsingContext.close", new JObject { ["context"] = targetId }).ConfigureAwait(false);
            if (_tabs.TryRemove(targetId, out var tab)) tab.DisposeSession();
            if (_currentTabSession?.TargetId == targetId) _currentTabSession = null;

            if (wasCurrent)
            {
                var remaining = await GetTabsAsync().ConfigureAwait(false);
                if (string.IsNullOrEmpty(replacementId))
                    replacementId = remaining.FirstOrDefault(item => item.IsCurrent)?.Id;
                if (string.IsNullOrEmpty(replacementId))
                {
                    replacementId = remaining.ElementAtOrDefault(Math.Min(closingIndex, remaining.Count - 1))?.Id
                        ?? remaining.LastOrDefault()?.Id;
                    if (!string.IsNullOrEmpty(replacementId))
                        await _driver.SendAsync("browsingContext.activate", new JObject { ["context"] = replacementId }).ConfigureAwait(false);
                }
                if (!string.IsNullOrEmpty(replacementId))
                {
                    _currentTabSession = await GetTabSessionAsync(replacementId).ConfigureAwait(false);
                    _currentContextId = replacementId;
                    var refreshed = await GetTabsAsync().ConfigureAwait(false);
                    var visible = refreshed.FirstOrDefault(item => item.IsCurrent);
                    if (visible != null && visible.Id != replacementId)
                    {
                        _currentTabSession = await GetTabSessionAsync(visible.Id).ConfigureAwait(false);
                        _currentContextId = visible.Id;
                    }
                }
                else
                {
                    _currentTabSession = null;
                    _currentContextId = null;
                }
            }
            return true;
        }
    }
}
