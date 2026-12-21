using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MiMFa.Net.Browsers;

namespace MiMFa.Net.Browsers.Objects
{
    /// <summary>Tab handles belonging to one browser session.</summary>
    public sealed class BrowserTabs : List<BrowserTab>
    {
        private readonly Browser _browser;

        public BrowserTab Current => _browser.tab;

        internal BrowserTabs(Browser browser, IEnumerable<BrowserTab> tabs = null) : base(tabs ?? new List<BrowserTab>())
        {
            _browser = browser ?? throw new ArgumentNullException(nameof(browser));
        }

        public BrowserTab Get(string id) => _browser.GetTab(id);
        public Task<BrowserTab> GetAsync(string id) => _browser.GetTabAsync(id);
        public bool Close(BrowserTab tab) => tab == null ? false : _browser.Close(tab.Id);
        public Task<bool> CloseAsync(BrowserTab tab) => tab == null ? Task.FromResult(false) : _browser.CloseAsync(tab.Id);
        public bool Activate(BrowserTab tab) => tab == null ? false : _browser.Activate(tab.Id);
        public Task<bool> ActivateAsync(BrowserTab tab) => tab == null ? Task.FromResult(false) : _browser.ActivateAsync(tab.Id);
    }
}
