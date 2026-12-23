using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MiMFa.Net.Browsers.Objects
{
    /// <summary>Window handles belonging to one browser page.</summary>
    public sealed class BrowserWindows : List<BrowserWindow>
    {
        internal BrowserWindows(BrowserPage page, IEnumerable<BrowserWindow> windows = null)
            : base(windows ?? new List<BrowserWindow>())
        {
            if (page == null) throw new ArgumentNullException(nameof(page));
        }

        public BrowserWindow Get(int index) => index < 0
            ? (index >= -Count ? this[Count + index] : null)
            : (index < Count ? this[index] : null);

        public Task<BrowserWindow> GetAsync(int index) => Task.FromResult(Get(index));
    }
}
