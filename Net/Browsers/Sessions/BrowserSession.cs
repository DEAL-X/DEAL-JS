using MiMFa.Net.Browsers.Objects;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MiMFa.Net.Browsers.Sessions
{
    /// <summary>Protocol-neutral operations for one browser.window/session.</summary>
    public abstract class BrowserSession : IDisposable
    {
        public abstract int? WindowId { get; }
        public abstract BrowserPage Page { get; }

        public abstract void Dispose();
        public abstract void Initial();
        public abstract bool IsAvailable();
        public abstract Task<bool> IsAvailableAsync();
        public abstract void CloseBrowser();

        public abstract BrowserPages GetPages();
        public abstract Task<BrowserPages> GetPagesAsync();
        public abstract BrowserPage Get(string targetId);
        public abstract Task<BrowserPage> GetAsync(string targetId);
        public abstract BrowserPage OpenPage(string url = null, int timeoutMilliseconds = 0);
        public abstract Task<BrowserPage> OpenPageAsync(string url = null, int timeoutMilliseconds = 0);

        public abstract bool Activate(string targetId);
        public abstract Task<bool> ActivateAsync(string targetId);
        public abstract bool Close(string targetId);
        public abstract Task<bool> CloseAsync(string targetId);
    }
}
