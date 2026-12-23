using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;

namespace MiMFa.Net.Browsers.Objects
{
    /// <summary>Window handles belonging to one browser page.</summary>
    public sealed class BrowserWindows : List<BrowserWindow>
    {
        private readonly BrowserPage _page;

        internal BrowserWindows(BrowserPage page) 
        {
            _page = page ?? throw new ArgumentNullException(nameof(page));
        }

        public BrowserWindow Get(int index) => GetAsync(index).GetAwaiter().GetResult();

        public async Task<BrowserWindow> GetAsync(int index)
        {
            int count = int.Parse(await _page.EvaluateAsync("window.frames.length").ConfigureAwait(false), CultureInfo.InvariantCulture);
            if (index < 0) index += count;
            if (index < 0 || index >= count) return null;

            if (Count != count)
            {
                Clear();
                for (int i = 0; i < count; i++)
                    Add(new BrowserWindow(_page, i));
            }

            return this[index];
        }
    }
}
