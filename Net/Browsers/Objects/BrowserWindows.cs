using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MiMFa.Net.Browsers.Objects
{
    public sealed class BrowserWindows
    {
        private readonly BrowserPage _page;

        public int Length => _page.Execute<int>("window.frames.length");
        public IList<BrowserFrame> All => GetAllAsync().GetAwaiter().GetResult();
        internal BrowserWindows(BrowserPage page) { _page = page; }

        public string GetCount() => _page.Evaluate("window.frames.length");
        public Task<string> GetCountAsync() => _page.EvaluateAsync("window.frames.length");
        public string GetNames() => _page.Evaluate("JSON.stringify(Array.from(window.frames).map((w,i)=>({index:i,name:w.name,url:(()=>{try{return w.location.href}catch(e){return null}})()})))");
        public Task<string> GetNamesAsync() => _page.EvaluateAsync("JSON.stringify(Array.from(window.frames).map((w,i)=>({index:i,name:w.name,url:(()=>{try{return w.location.href}catch(e){return null}})()})))");
        public string GetFrameUrl(int index) => _page.Evaluate("(function(w){try{return w.location.href}catch(e){return null}})(window.frames[" + index + "])");
        public Task<string> GetFrameUrlAsync(int index) => _page.EvaluateAsync("(function(w){try{return w.location.href}catch(e){return null}})(window.frames[" + index + "])");
        public BrowserFrame Get(int index) => GetAsync(index).GetAwaiter().GetResult();
        public async Task<BrowserFrame> GetAsync(int index)
        {
            int count = int.Parse(await GetCountAsync().ConfigureAwait(false), System.Globalization.CultureInfo.InvariantCulture);
            if (index < 0 || index >= count) throw new ArgumentOutOfRangeException(nameof(index));
            return new BrowserFrame(_page, index);
        }
        public IList<BrowserFrame> GetAll() => GetAllAsync().GetAwaiter().GetResult();
        public async Task<IList<BrowserFrame>> GetAllAsync()
        {
            int count = int.Parse(await GetCountAsync().ConfigureAwait(false), System.Globalization.CultureInfo.InvariantCulture);
            var frames = new List<BrowserFrame>(count);
            for (int i = 0; i < count; i++) frames.Add(new BrowserFrame(_page, i));
            return frames;
        }
    }
}
