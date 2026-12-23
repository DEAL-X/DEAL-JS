using Newtonsoft.Json.Linq;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using MiMFa.Net.Browsers.Services;
using MiMFa.Net.Browsers.Objects;
using MiMFa.Net.Browsers.Protocols.DevTools;
using MiMFa.Net.Browsers.Drivers;
using MiMFa.Net.Browsers.Sessions;
using MiMFa.Net.Browsers.Protocols.Common;
using MiMFa.Net;

namespace MiMFa.Net.Browsers.Sessions
{
    /// <summary>
    /// Controls Chromium page targets (browser.pages) through the DevTools Protocol.
    /// </summary>
    internal sealed class ChromiumBrowserSession : BrowserSession, IBrowserCommandSession
    {
        private readonly Browser _browser;
        private readonly ChromiumDriver _driver;
        private readonly HttpClient _http = new HttpClient();
        private readonly SemaphoreSlim _browserConnectionLock = new SemaphoreSlim(1, 1);
        private DevToolsConnection _browserConnection;
        private int? _windowId;
        private string _currentTargetId;
        public override int? WindowId => _windowId;
        private readonly ConcurrentDictionary<string, BrowserPage> _pages =
            new ConcurrentDictionary<string, BrowserPage>();
        public override BrowserPage Page
        {
            get
            {
                var pages = GetPagesAsync().GetAwaiter().GetResult();
                var current = pages.FirstOrDefault(item => item.IsCurrent);
                if (current == null)
                {
                    // No current page found - browser may have just started without a visible page.
                    // Create a new page (about:blank) so Page is always available.
                    var newPage = OpenPageAsync("about:blank").GetAwaiter().GetResult();
                    return newPage;
                }
                var page = ResolvePageSessionAsync(current.Id).GetAwaiter().GetResult();
                _currentPage = page;
                _currentTargetId = current.Id;
                return Get(page);
            }
        }
        private BrowserPage _currentPage;

        internal ChromiumBrowserSession(Browser browser, ChromiumDriver driver, int? windowId = null)
        {
            _browser = browser ?? throw new ArgumentNullException(nameof(browser));
            _driver = driver ?? throw new ArgumentNullException(nameof(driver));
            _windowId = windowId;
        }



        public override void Dispose()
        {
            foreach (var item in _pages.Values) item.DisposeSession();
            _pages.Clear();
            _currentPage = null;
            _currentTargetId = null;
            _windowId = null;
            _browserConnection?.Dispose();
            _browserConnection = null;

            _http.Dispose();
            _browserConnectionLock.Dispose();
        }

        public override void Initial() => _driver.Initial();

        /// <summary>Closes the Chromium browser process while keeping this provider reusable.</summary>
        public override void CloseBrowser()
        {
            foreach (var page in _pages.Values) page.DisposeSession();
            _pages.Clear();
            _currentPage = null;
            _currentTargetId = null;
            _windowId = null;
            if (_browserConnection != null)
            {
                try { _browserConnection.SendAsync("Browser.close").GetAwaiter().GetResult(); }
                catch { /* The browser may already be shutting down. */ }
                _browserConnection.Dispose();
                _browserConnection = null;
            }
            _driver.Close();
        }

        public void Final() => Dispose();

        public override bool IsAvailable() => IsAvailableAsync().GetAwaiter().GetResult();

        public override Task<bool> IsAvailableAsync() => _driver.IsAvailableAsync();

        private async Task EnsureAvailableAsync(int timeoutMilliseconds)
        {
            if (!_driver.IsAlive) Initial();
            var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMilliseconds > 0 ? timeoutMilliseconds : _driver.Timeout);
            while (!await IsAvailableAsync().ConfigureAwait(false))
            {
                if (DateTime.UtcNow >= deadline)
                    throw new TimeoutException("The Chromium DevTools endpoint did not become available.");
                await Task.Delay(100).ConfigureAwait(false);
            }
        }

        private async Task EnsureBrowserConnectionAsync()
        {
            if (_browserConnection != null) return;
            await _browserConnectionLock.WaitAsync().ConfigureAwait(false);
            try
            {
                if (_browserConnection != null) return;
                using (var response = await _http.GetAsync(_driver.Endpoint.TrimEnd('/') + "/json/version").ConfigureAwait(false))
                {
                    response.EnsureSuccessStatusCode();
                    JObject version = JObject.Parse(await response.Content.ReadAsStringAsync().ConfigureAwait(false));
                    string websocket = (string)version["webSocketDebuggerUrl"];
                    if (!Uri.TryCreate(websocket, UriKind.Absolute, out Uri uri))
                        throw new InvalidOperationException("Chromium did not provide a browser-level DevTools WebSocket URL.");
                    var connection = new DevToolsConnection();
                    try
                    {
                        await connection.ConnectAsync(uri, CancellationToken.None).ConfigureAwait(false);
                        _browserConnection = connection;
                    }
                    catch { connection.Dispose(); throw; }
                }
            }
            finally { _browserConnectionLock.Release(); }
        }

        public JObject SendBrowserCommand(string method, JObject parameters = null) => SendBrowserCommandAsync(method, parameters).GetAwaiter().GetResult();

        public async Task<JObject> SendBrowserCommandAsync(string method, JObject parameters = null)
        {
            await EnsureAvailableAsync(_driver.Timeout).ConfigureAwait(false);
            await EnsureBrowserConnectionAsync().ConfigureAwait(false);
            return await _browserConnection.SendAsync(method, parameters).ConfigureAwait(false);
        }

        private async Task<int> GetWindowIdAsync(string targetId)
        {
            await EnsureBrowserConnectionAsync().ConfigureAwait(false);
            JObject result = await _browserConnection.SendAsync("Browser.getWindowForTarget",
                new JObject { ["targetId"] = targetId }).ConfigureAwait(false);
            return result["windowId"].Value<int>();
        }

        private async Task<string> GetVisibleTabIdAsync(IList<BrowserPage> pages)
        {
            // Check the previously current page first. This is the common path and
            // avoids probing every other page on each browser.page property access.
            var previous = pages.FirstOrDefault(item => item.Id == _currentTargetId);
            if (previous != null)
            {
                try
                {
                    var page = await ResolvePageSessionAsync(previous).ConfigureAwait(false);
                    var visibility = await page.ExecuteAsync("document.visibilityState").ConfigureAwait(false);
                    if (string.Equals(Convert.ToString(visibility), "visible", StringComparison.OrdinalIgnoreCase))
                        return previous.Id;
                }
                catch
                {
                    // A target can disappear while the page list is being inspected.
                }
            }

            foreach (var candidatePage in pages)
            {
                if (candidatePage.Id == _currentTargetId) continue;
                try
                {
                    var resolvedPage = await ResolvePageSessionAsync(candidatePage).ConfigureAwait(false);
                    var visibility = await resolvedPage.ExecuteAsync("document.visibilityState").ConfigureAwait(false);
                    if (string.Equals(Convert.ToString(visibility), "visible", StringComparison.OrdinalIgnoreCase))
                        return candidatePage.Id;
                }
                catch
                {
                    // A target can disappear while the page list is being inspected.
                }
            }
            return null;
        }

        public override BrowserPages GetPages() => GetPagesAsync().GetAwaiter().GetResult();

        public override async Task<BrowserPages> GetPagesAsync()
        {
            await EnsureAvailableAsync(_driver.Timeout).ConfigureAwait(false);
            using (var response = await _http.GetAsync(_driver.Endpoint.TrimEnd('/') + "/json/list").ConfigureAwait(false))
            {
                response.EnsureSuccessStatusCode();
                var items = JArray.Parse(await response.Content.ReadAsStringAsync().ConfigureAwait(false));
                var pages = items.OfType<JObject>()
                    .Where(x => string.Equals((string)x["type"], "page", StringComparison.OrdinalIgnoreCase))
                    .ToList();
                var result = new List<BrowserPage>();
                foreach (var item in pages)
                {
                    string id = (string)item["id"];
                    int windowId = await GetWindowIdAsync(id).ConfigureAwait(false);
                    if (!_windowId.HasValue) _windowId = windowId;
                    if (_windowId.Value != windowId) continue;
                    var page = new BrowserPage(_browser, id, (string)item["type"], (string)item["webSocketDebuggerUrl"],
                        !string.IsNullOrEmpty(_currentTargetId) && _currentTargetId == id);
                    if (_pages.TryGetValue(id, out var existingTab))
                    {
                        existingTab.Type = page.Type;
                        existingTab.WebSocketDebuggerUrl = page.WebSocketDebuggerUrl;
                        existingTab.IsCurrent = page.IsCurrent;
                        page = existingTab;
                    }
                    else
                        page = _pages.GetOrAdd(id, page);
                    result.Add(page);
                }
                string visibleTargetId = await GetVisibleTabIdAsync(result).ConfigureAwait(false);
                if (!string.IsNullOrEmpty(visibleTargetId))
                    _currentTargetId = visibleTargetId;
                else if (!result.Any(item => item.Id == _currentTargetId))
                    _currentTargetId = null;
                foreach (var item in result) item.IsCurrent = item.Id == _currentTargetId;
                var currentPage = result.FirstOrDefault(item => item.Id == _currentTargetId);
                _currentPage = currentPage == null ? null : await ResolvePageSessionAsync(currentPage).ConfigureAwait(false);
                var activeIds = new HashSet<string>(result.Select(x => x.Id));
                foreach (var id in _pages.Keys.Where(x => !activeIds.Contains(x)).Distinct().ToList())
                {
                    if (_pages.TryRemove(id, out var stale)) stale.DisposeSession();
                    if (_currentPage != null && _currentPage.TargetId == id) _currentPage = null;
                    if (_currentTargetId == id) _currentTargetId = null;
                }
                return new BrowserPages(_browser, result);
            }
        }

        private async Task<BrowserPage> ResolvePageSessionAsync(BrowserPage page)
        {
            if (page == null) throw new ArgumentNullException(nameof(page));
            if (page.HasSession) return page;
            if (!Uri.TryCreate(page.WebSocketDebuggerUrl, UriKind.Absolute, out Uri wsUri))
                throw new InvalidOperationException("The browser returned an invalid DevTools WebSocket URL.");

            var connection = new DevToolsConnection();
            try
            {
                await connection.ConnectAsync(wsUri, CancellationToken.None).ConfigureAwait(false);
                var session = new DevToolsPageSession(page.Id, connection);
                await session.InitializeAsync().ConfigureAwait(false);
                page.AttachSession(session);
                return page;
            }
            catch
            {
                connection.Dispose();
                throw;
            }
        }

        private BrowserPage ResolvePageSession(string targetId) => ResolvePageSessionAsync(targetId).GetAwaiter().GetResult();

        private async Task<BrowserPage> ResolvePageSessionAsync(string targetId)
        {
            if (string.IsNullOrWhiteSpace(targetId))
                throw new ArgumentException("A browser.page identifier is required.", nameof(targetId));
            var pages = await GetPagesAsync().ConfigureAwait(false);
            var page = pages.FirstOrDefault(item => item.Id == targetId);
            if (page == null) throw new KeyNotFoundException("The browser.page was not found: " + targetId);
            return await ResolvePageSessionAsync(page).ConfigureAwait(false);
        }

        private BrowserPage Get(BrowserPage page)
        {
            page = _pages.GetOrAdd(page.Id, page);
            page.IsCurrent = page.Id == _currentTargetId;
            return page;
        }

        public override BrowserPage Get(string targetId) => GetAsync(targetId).GetAwaiter().GetResult();

        public override async Task<BrowserPage> GetAsync(string targetId)
        {
            var page = await ResolvePageSessionAsync(targetId).ConfigureAwait(false);
            return Get(page);
        }

        public override BrowserPage OpenPage(string url, int timeoutMilliseconds = 0) => OpenPageAsync(url, timeoutMilliseconds).GetAwaiter().GetResult();

        public override async Task<BrowserPage> OpenPageAsync(string url, int timeoutMilliseconds = 0)
        {
            var page = await OpenAsync(url, timeoutMilliseconds).ConfigureAwait(false);
            return Get(page);
        }

        private async Task<BrowserPage> OpenAsync(string url, int timeoutMilliseconds = 0)
        {
            if (string.IsNullOrWhiteSpace(url)) url = "about:blank";
            else url = _browser.ResolveAddress(url);
            if (timeoutMilliseconds <= 0) timeoutMilliseconds = _driver.Timeout;
            await EnsureAvailableAsync(timeoutMilliseconds).ConfigureAwait(false);
            await EnsureBrowserConnectionAsync().ConfigureAwait(false);
            if (string.IsNullOrEmpty(_currentTargetId))
                await GetPagesAsync().ConfigureAwait(false);

            if (!string.IsNullOrEmpty(_currentTargetId))
                await _browserConnection.SendAsync("Target.activateTarget",
                    new JObject { ["targetId"] = _currentTargetId }).ConfigureAwait(false);

            JObject created = await _browserConnection.SendAsync("Target.createTarget",
                new JObject { ["url"] = "about:blank", ["newWindow"] = false, ["background"] = false })
                .ConfigureAwait(false);
            string id = (string)created["targetId"];
            if (string.IsNullOrWhiteSpace(id))
                throw new InvalidOperationException("Chromium did not return the identifier of the new page.");

            try
            {
                int createdWindowId = await GetWindowIdAsync(id).ConfigureAwait(false);
                if (!_windowId.HasValue) _windowId = createdWindowId;
                if (_windowId.Value != createdWindowId)
                    throw new InvalidOperationException("Chromium created the new page in a different application-level window.");

                BrowserPage info = null;
                var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMilliseconds);
                while (info == null && DateTime.UtcNow < deadline)
                {
                    using (var response = await _http.GetAsync(_driver.Endpoint.TrimEnd('/') + "/json/list").ConfigureAwait(false))
                    {
                        response.EnsureSuccessStatusCode();
                        var targets = JArray.Parse(await response.Content.ReadAsStringAsync().ConfigureAwait(false));
                        var item = targets.OfType<JObject>().FirstOrDefault(x => (string)x["id"] == id);
                        if (item != null)
                            info = new BrowserPage(_browser, id, (string)item["type"], (string)item["webSocketDebuggerUrl"]);
                    }
                    if (info == null) await Task.Delay(50).ConfigureAwait(false);
                }
                if (info == null || !Uri.TryCreate(info.WebSocketDebuggerUrl, UriKind.Absolute, out Uri wsUri))
                    throw new TimeoutException("The new page did not become available through the DevTools endpoint.");

                var connection = new DevToolsConnection();
                try
                {
                    await connection.ConnectAsync(wsUri, CancellationToken.None).ConfigureAwait(false);
                    var page = new BrowserPage(_browser, new DevToolsPageSession(id, connection), id, info.Type, info.WebSocketDebuggerUrl, info.IsCurrent);
                    await page.InitializeAsync().ConfigureAwait(false);
                    await page.NavigateAsync(url, timeoutMilliseconds).ConfigureAwait(false);
                    _pages[id] = page;
                    _currentPage = page;
                    _currentTargetId = id;
                    return page;
                }
                catch
                {
                    connection.Dispose();
                    throw;
                }
            }
            catch
            {
                try { await _browserConnection.SendAsync("Target.closeTarget", new JObject { ["targetId"] = id }).ConfigureAwait(false); }
                catch { }
                throw;
            }
        }

        public override bool Activate(string targetId) => ActivateAsync(targetId).GetAwaiter().GetResult();

        public override async Task<bool> ActivateAsync(string targetId)
        {
            if (string.IsNullOrWhiteSpace(targetId)) return false;
            await EnsureAvailableAsync(_driver.Timeout).ConfigureAwait(false);
            var pages = await GetPagesAsync().ConfigureAwait(false);
            if (!pages.Any(x => x.Id == targetId)) return false;
            await EnsureBrowserConnectionAsync().ConfigureAwait(false);
            JObject result = await _browserConnection.SendAsync("Target.activateTarget",
                new JObject { ["targetId"] = targetId }).ConfigureAwait(false);
            if (result["success"] != null && !result["success"].Value<bool>()) return false;
            var activatedPage = await ResolvePageSessionAsync(targetId).ConfigureAwait(false);
            _currentPage = activatedPage;
            _currentTargetId = targetId;
            foreach (var candidatePage in _pages.Values) candidatePage.IsCurrent = candidatePage.Id == targetId;
            return true;
        }

        public override bool Close(string targetId) => CloseAsync(targetId).GetAwaiter().GetResult();

        public override async Task<bool> CloseAsync(string targetId)
        {
            if (string.IsNullOrWhiteSpace(targetId)) return false;
            await EnsureAvailableAsync(_driver.Timeout).ConfigureAwait(false);
            var pages = await GetPagesAsync().ConfigureAwait(false);
            int closingIndex = pages.Select((page, index) => new { page, index }).Where(x => x.page.Id == targetId).Select(x => x.index).DefaultIfEmpty(-1).First();
            if (closingIndex < 0) return false;
            bool wasCurrent = _currentTargetId == targetId || _currentPage?.TargetId == targetId;
            await EnsureBrowserConnectionAsync().ConfigureAwait(false);

            // Keep the browser.window alive when its last page is closed.
            string replacementId = null;
            if (wasCurrent && pages.Count == 1)
            {
                var replacement = await OpenPageAsync("about:blank").ConfigureAwait(false);
                replacementId = replacement.Id;
            }

            JObject result = await _browserConnection.SendAsync("Target.closeTarget",
                new JObject { ["targetId"] = targetId }).ConfigureAwait(false);
            bool success = result["success"] == null || result["success"].Value<bool>();
            if (!success) return false;
            if (_pages.TryRemove(targetId, out var removedTab)) removedTab.DisposeSession();
            if (_currentPage != null && _currentPage.TargetId == targetId) _currentPage = null;

            if (wasCurrent)
            {
                // Wait until Chromium has removed the closed target before choosing
                // the page that will become the provider's new current (visible) page.
                var remaining = await GetPagesAsync().ConfigureAwait(false);
                var closeDeadline = DateTime.UtcNow.AddMilliseconds(_driver.Timeout > 0 ? _driver.Timeout : 60000);
                while (remaining.Any(item => item.Id == targetId) && DateTime.UtcNow < closeDeadline)
                {
                    await Task.Delay(50).ConfigureAwait(false);
                    remaining = await GetPagesAsync().ConfigureAwait(false);
                }
                remaining = new BrowserPages(_browser, remaining.Where(item => item.Id != targetId));

                if (string.IsNullOrEmpty(replacementId))
                    replacementId = remaining.FirstOrDefault(item => item.IsCurrent)?.Id;

                if (string.IsNullOrEmpty(replacementId))
                {
                    // Only fall back to page-strip order when Chromium reports no
                    // visible page (for example, while the browser.window is minimized).
                    replacementId = remaining.ElementAtOrDefault(Math.Min(closingIndex, remaining.Count - 1))?.Id
                        ?? remaining.LastOrDefault()?.Id;
                    if (!string.IsNullOrEmpty(replacementId))
                        await _browserConnection.SendAsync("Target.activateTarget",
                            new JObject { ["targetId"] = replacementId }).ConfigureAwait(false);
                }

                if (!string.IsNullOrEmpty(replacementId))
                {
                    _currentPage = await ResolvePageSessionAsync(replacementId).ConfigureAwait(false);
                    _currentTargetId = replacementId;
                    var refreshed = await GetPagesAsync().ConfigureAwait(false);
                    var visible = refreshed.FirstOrDefault(item => item.IsCurrent);
                    if (visible != null && visible.Id != replacementId)
                    {
                        _currentPage = await ResolvePageSessionAsync(visible.Id).ConfigureAwait(false);
                        _currentTargetId = visible.Id;
                    }
                }
                else
                {
                    _currentPage = null;
                    _currentTargetId = null;
                }
            }
            return true;
        }
    }
}