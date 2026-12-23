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
        public bool Close(BrowserPage page) => page?.Close() ?? false;
        public Task<bool> CloseAsync(BrowserPage page) => page == null ? Task.FromResult(false) : page.CloseAsync();
        public bool Activate(BrowserPage page) => page?.Activate() ?? false;
        public Task<bool> ActivateAsync(BrowserPage page) => page == null ? Task.FromResult(false) : page.ActivateAsync();
    }
}
