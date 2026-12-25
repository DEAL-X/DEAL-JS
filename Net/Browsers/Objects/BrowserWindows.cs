using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;

namespace MiMFa.Net.Browsers.Objects
{
    /// <summary>A refreshable collection of a page's child-frame windows.</summary>
    public sealed class BrowserWindows : Collection<BrowserWindow>
    {
        private readonly BrowserPage _page;

        internal BrowserWindows(BrowserPage page)
        {
            _page = page ?? throw new ArgumentNullException(nameof(page));
        }

        /// <summary>Refreshes this collection from the page's current child frames.</summary>
        public BrowserWindows Refresh()
        {
            int count = _page.Execute<int>("window.frames.length");
            Clear();
            for (int i = 0; i < count; i++)
                Add(new BrowserWindow(_page, i));
            return this;
        }

        /// <summary>Asynchronously refreshes this collection from the page's current child frames.</summary>
        public async Task<BrowserWindows> RefreshAsync()
        {
            int count = await _page.ExecuteAsync<int>("window.frames.length").ConfigureAwait(false);
            Clear();
            for (int i = 0; i < count; i++)
                Add(new BrowserWindow(_page, i));
            return this;
        }
    }
}
