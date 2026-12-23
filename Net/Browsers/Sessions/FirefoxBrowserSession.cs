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
        private readonly ConcurrentDictionary<string, BrowserPage> _pages = new ConcurrentDictionary<string, BrowserPage>(StringComparer.Ordinal);
        private string _currentContextId;
        private readonly SemaphoreSlim _navigationEventLock = new SemaphoreSlim(1, 1);
        private bool _navigationEventsSubscribed;

        public override int? WindowId => null;
        private BrowserPage _currentPage;
        public override BrowserPage Page
        {
            get
            {
                var pages = GetPages();
                var current = pages.FirstOrDefault(item => item.IsCurrent);
                if (current == null)
                {
                    // No current page found - browser may have just started without a visible page.
                    // Create a new page (about:blank) so Page is always available.
                    var newPage = OpenPageAsync("about:blank").GetAwaiter().GetResult();
                    return newPage;
                }
                _currentPage = ResolvePageSession(current.Id);
                _currentContextId = current.Id;
                return Get(_currentPage);
            }
        }

        internal FirefoxBrowserSession(Browser browser, FirefoxDriver driver)
        {
            _browser = browser ?? throw new ArgumentNullException(nameof(browser));
            _driver = driver ?? throw new ArgumentNullException(nameof(driver));
        }

        public override void Dispose()
        {
            foreach (var page in _pages.Values) page.DisposeSession();
            _pages.Clear();
            _currentPage = null;
            _currentContextId = null;
        }

        public override void Initial()
        {
            _driver.Initial();
            _driver.EnsureSession();
            GetPages();
        }

        public override bool IsAvailable() => _driver.IsAvailable();
        public override Task<bool> IsAvailableAsync() => _driver.IsAvailableAsync();

        public override void CloseBrowser()
        {
            Dispose();
            _driver.Close();
            _navigationEventsSubscribed = false;
        }



        public override BrowserPages GetPages() => GetPagesAsync().GetAwaiter().GetResult();

        public override async Task<BrowserPages> GetPagesAsync()
        {
            await _driver.EnsureSessionAsync().ConfigureAwait(false);
            JObject tree = await _driver.SendAsync("browsingContext.getTree", new JObject { ["maxDepth"] = 0 }).ConfigureAwait(false);
            var contexts = tree["contexts"] as JArray ?? new JArray();
            var result = new List<BrowserPage>();

            foreach (JObject context in contexts.OfType<JObject>())
            {
                string id = (string)context["context"];
                if (string.IsNullOrWhiteSpace(id)) continue;
                var page = new BrowserPage(_browser, id);
                if (_pages.TryGetValue(id, out var existingTab))
                {
                    existingTab.Type = page.Type;
                    existingTab.IsCurrent = page.IsCurrent;
                    page = existingTab;
                }
                else
                    page = _pages.GetOrAdd(id, page);
                result.Add(page);
            }

            string visibleId = await GetVisibleTabIdAsync(result).ConfigureAwait(false);
            if (!string.IsNullOrEmpty(visibleId)) _currentContextId = visibleId;
            else if (!result.Any(item => item.Id == _currentContextId)) _currentContextId = null;

            foreach (var item in result) item.IsCurrent = item.Id == _currentContextId;
            var currentPage = result.FirstOrDefault(item => item.Id == _currentContextId);
            _currentPage = currentPage == null ? null : await ResolvePageSessionAsync(currentPage).ConfigureAwait(false);
            var activeIds = new HashSet<string>(result.Select(item => item.Id), StringComparer.Ordinal);
            foreach (string staleId in _pages.Keys.Where(id => !activeIds.Contains(id)).Distinct().ToList())
            {
                if (_pages.TryRemove(staleId, out var staleTab)) staleTab.DisposeSession();
                if (_currentPage?.TargetId == staleId) _currentPage = null;
                if (_currentContextId == staleId) _currentContextId = null;
            }
            return new BrowserPages(_browser, result);
        }

        private async Task<string> GetVisibleTabIdAsync(IList<BrowserPage> pages)
        {
            var previous = pages.FirstOrDefault(item => item.Id == _currentContextId);
            if (previous != null)
            {
                try
                {
                    object state = await (await ResolvePageSessionAsync(previous).ConfigureAwait(false)).ExecuteAsync("document.visibilityState").ConfigureAwait(false);
                    if (string.Equals(Convert.ToString(state), "visible", StringComparison.OrdinalIgnoreCase))
                        return previous.Id;
                }
                catch { }
            }

            foreach (var page in pages)
            {
                if (page.Id == _currentContextId) continue;
                try
                {
                    object state = await (await ResolvePageSessionAsync(page).ConfigureAwait(false)).ExecuteAsync("document.visibilityState").ConfigureAwait(false);
                    if (string.Equals(Convert.ToString(state), "visible", StringComparison.OrdinalIgnoreCase))
                        return page.Id;
                }
                catch { }
            }
            return null;
        }

        private BrowserPage ResolvePageSession(string targetId) => ResolvePageSessionAsync(targetId).GetAwaiter().GetResult();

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

        private async Task<BrowserPage> ResolvePageSessionAsync(BrowserPage page)
        {
            if (page == null) throw new ArgumentNullException(nameof(page));
            await _driver.EnsureSessionAsync().ConfigureAwait(false);
            await EnsureNavigationEventsAsync().ConfigureAwait(false);
            if (page.HasSession) return page;
            var session = new FirefoxPageSession(page.Id, _driver.Connection);
            await session.InitializeAsync().ConfigureAwait(false);
            page.AttachSession(session);
            return page;
        }

        private async Task<BrowserPage> ResolvePageSessionAsync(string targetId)
        {
            if (string.IsNullOrWhiteSpace(targetId))
                throw new ArgumentException("A browsing context identifier is required.", nameof(targetId));
            if (!_pages.TryGetValue(targetId, out var page))
            {
                var pages = await GetPagesAsync().ConfigureAwait(false);
                page = pages.FirstOrDefault(item => item.Id == targetId);
            }
            if (page == null) throw new KeyNotFoundException("The browser.page was not found: " + targetId);
            return await ResolvePageSessionAsync(page).ConfigureAwait(false);
        }

        public override BrowserPage Get(string targetId) => GetAsync(targetId).GetAwaiter().GetResult();

        public override async Task<BrowserPage> GetAsync(string targetId)
        {
            var page = await ResolvePageSessionAsync(targetId).ConfigureAwait(false);
            return Get(page);
        }

        private BrowserPage Get(BrowserPage page)
        {
            page = _pages.GetOrAdd(page.Id, page);
            page.IsCurrent = page.Id == _currentContextId;
            return page;
        }

        public override BrowserPage OpenPage(string url, int timeoutMilliseconds = 0) =>
            OpenPageAsync(url, timeoutMilliseconds).GetAwaiter().GetResult();

        public override async Task<BrowserPage> OpenPageAsync(string url, int timeoutMilliseconds = 0)
        {
            var page = await OpenAsync(url, timeoutMilliseconds).ConfigureAwait(false);
            return Get(page);
        }

        private async Task<BrowserPage> OpenAsync(string url, int timeoutMilliseconds = 0)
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
                throw new InvalidOperationException("Firefox did not return the identifier of the new page.");

            var createdPage = new BrowserPage(_browser, id, isCurrent: true);
            _pages[id] = createdPage;
            var page = await ResolvePageSessionAsync(id).ConfigureAwait(false);
            try
            {
                if (!string.Equals(url, "about:blank", StringComparison.OrdinalIgnoreCase))
                    await page.NavigateAsync(url, timeoutMilliseconds > 0 ? timeoutMilliseconds : _driver.Timeout).ConfigureAwait(false);
                _currentPage = page;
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

        public override bool Activate(string targetId) => ActivateAsync(targetId).GetAwaiter().GetResult();

        public override async Task<bool> ActivateAsync(string targetId)
        {
            if (string.IsNullOrWhiteSpace(targetId)) return false;
            var pages = await GetPagesAsync().ConfigureAwait(false);
            if (!pages.Any(item => item.Id == targetId)) return false;
            await _driver.SendAsync("browsingContext.activate", new JObject { ["context"] = targetId }).ConfigureAwait(false);
            _currentPage = await ResolvePageSessionAsync(targetId).ConfigureAwait(false);
            _currentContextId = targetId;
            foreach (var page in _pages.Values) page.IsCurrent = page.Id == targetId;
            return true;
        }

        public override bool Close(string targetId) => CloseAsync(targetId).GetAwaiter().GetResult();

        public override async Task<bool> CloseAsync(string targetId)
        {
            if (string.IsNullOrWhiteSpace(targetId)) return false;
            var pages = await GetPagesAsync().ConfigureAwait(false);
            int closingIndex = pages.Select((page, index) => new { page, index })
                .Where(item => item.page.Id == targetId).Select(item => item.index).DefaultIfEmpty(-1).First();
            if (closingIndex < 0) return false;
            bool wasCurrent = _currentContextId == targetId || _currentPage?.TargetId == targetId;

            string replacementId = null;
            if (wasCurrent && pages.Count == 1)
                replacementId = (await OpenPageAsync("about:blank").ConfigureAwait(false)).Id;

            await _driver.SendAsync("browsingContext.close", new JObject { ["context"] = targetId }).ConfigureAwait(false);
            if (_pages.TryRemove(targetId, out var removedTab)) removedTab.DisposeSession();
            if (_currentPage?.TargetId == targetId) _currentPage = null;

            if (wasCurrent)
            {
                var remaining = await GetPagesAsync().ConfigureAwait(false);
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
                    _currentPage = await ResolvePageSessionAsync(replacementId).ConfigureAwait(false);
                    _currentContextId = replacementId;
                    var refreshed = await GetPagesAsync().ConfigureAwait(false);
                    var visible = refreshed.FirstOrDefault(item => item.IsCurrent);
                    if (visible != null && visible.Id != replacementId)
                    {
                        _currentPage = await ResolvePageSessionAsync(visible.Id).ConfigureAwait(false);
                        _currentContextId = visible.Id;
                    }
                }
                else
                {
                    _currentPage = null;
                    _currentContextId = null;
                }
            }
            return true;
        }
    }
}
