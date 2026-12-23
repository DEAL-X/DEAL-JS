using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MiMFa.Net.Browsers;

namespace MiMFa.Net.Browsers.Objects
{
    /// <summary>Page handles belonging to one browser session.</summary>
    public sealed class BrowserPages : List<BrowserPage>
    {
        private readonly Browser _browser;

        public BrowserPage Current => _browser.page;

        internal BrowserPages(Browser browser, IEnumerable<BrowserPage> pages = null) : base(pages ?? new List<BrowserPage>())
        {
            _browser = browser ?? throw new ArgumentNullException(nameof(browser));
        }

        public BrowserPage Get(string id) => _browser.ResolvePage(id);
        public Task<BrowserPage> GetAsync(string id) => _browser.ResolvePageAsync(id);
        public BrowserPage Get(int index) => index >= Count? (index < 0 && index > (-1 * Count)? Get(Count + index) : null) : this[index];
        public Task<BrowserPage> GetAsync(int index) => Task.FromResult(Get(index));

        public bool Close(BrowserPage page) => page?.Close() ?? false;
        public Task<bool> CloseAsync(BrowserPage page) => page == null ? Task.FromResult(false) : page.CloseAsync();
        public bool Close(int index) => Get(index)?.Close() ?? false;
        public Task<bool> CloseAsync(int index) => Get(index)?.CloseAsync();
        public bool Activate(BrowserPage page) => page?.Activate() ?? false;
        public Task<bool> ActivateAsync(BrowserPage page) => page == null ? Task.FromResult(false) : page.ActivateAsync();
        public bool Activate(int index) => Get(index)?.Activate() ?? false;
        public Task<bool> ActivateAsync(int index) => Get(index)?.ActivateAsync();
    }
}
