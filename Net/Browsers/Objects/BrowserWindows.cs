using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace MiMFa.Net.Browsers.Objects
{
    /// <summary>Child-frame windows belonging to one browser page.</summary>
    public sealed class BrowserWindows : List<BrowserWindow>
    {
        private readonly BrowserPage _page;

        public int Length => int.Parse(GetCount(), CultureInfo.InvariantCulture);
        public BrowserWindows All => GetAll();

        internal BrowserWindows(BrowserPage page, IEnumerable<BrowserWindow> windows = null)
            : base(windows ?? Enumerable.Empty<BrowserWindow>())
        {
            _page = page ?? throw new ArgumentNullException(nameof(page));
        }

        public string GetCount() => _page.Evaluate("window.frames.length");
        public Task<string> GetCountAsync() => _page.EvaluateAsync("window.frames.length");
        public string GetNames() => _page.Evaluate("JSON.stringify(Array.from(window.frames).map((w,i)=>({index:i,name:w.name,url:(()=>{try{return w.location.href}catch(e){return null}})()})))");
        public Task<string> GetNamesAsync() => _page.EvaluateAsync("JSON.stringify(Array.from(window.frames).map((w,i)=>({index:i,name:w.name,url:(()=>{try{return w.location.href}catch(e){return null}})()})))");
        public string GetFrameUrl(int index) => _page.Evaluate("(function(w){try{return w.location.href}catch(e){return null}})(window.frames[" + index + "])");
        public Task<string> GetFrameUrlAsync(int index) => _page.EvaluateAsync("(function(w){try{return w.location.href}catch(e){return null}})(window.frames[" + index + "])");

        public BrowserWindow Get(int index) => GetAsync(index).GetAwaiter().GetResult();
        public async Task<BrowserWindow> GetAsync(int index)
        {
            int count = int.Parse(await GetCountAsync().ConfigureAwait(false), CultureInfo.InvariantCulture);
            if (index < 0) index += count;
            if (index < 0 || index >= count) throw new ArgumentOutOfRangeException(nameof(index));
            return new BrowserWindow(_page, index);
        }

        public BrowserWindows GetAll() => GetAllAsync().GetAwaiter().GetResult();
        public async Task<BrowserWindows> GetAllAsync()
        {
            int count = int.Parse(await GetCountAsync().ConfigureAwait(false), CultureInfo.InvariantCulture);
            var windows = new List<BrowserWindow>(count);
            for (int i = 0; i < count; i++) windows.Add(new BrowserWindow(_page, i));
            return new BrowserWindows(_page, windows);
        }

        public BrowserWindows Refresh()
        {
            Clear();
            AddRange(GetAll());
            return this;
        }
        public async Task<BrowserWindows> RefreshAsync()
        {
            BrowserWindows windows = await GetAllAsync().ConfigureAwait(false);
            Clear();
            AddRange(windows);
            return this;
        }

        public BrowserWindow get(int index) => Get(index);
        public Task<BrowserWindow> getAsync(int index) => GetAsync(index);
        public BrowserWindows getAll() => GetAll();
        public Task<BrowserWindows> getAllAsync() => GetAllAsync();
        public BrowserWindows refresh() => Refresh();
        public Task<BrowserWindows> refreshAsync() => RefreshAsync();
    }
}