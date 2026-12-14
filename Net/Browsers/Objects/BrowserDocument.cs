using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MiMFa.Net.Browsers.Objects
{
    public sealed class BrowserDocument : BrowserRemote
    {
        public string Title => Execute<string>("document.title");
        public string Url => Execute<string>("document.URL");
        public object Cookie => Execute("document.cookie");
        public string ReadyState => Execute<string>("document.readyState");
        public string VisibilityState => Execute<string>("document.visibilityState");
        public string Html => Execute<string>("document.documentElement ? document.documentElement.outerHTML : null");
        public string Text => Execute<string>("document.documentElement ? document.documentElement.innerText : null");
        public bool IsLoaded => IsLoadedAsync.GetAwaiter().GetResult();
        public Task<bool> IsLoadedAsync => GetReadyStateAsync().ContinueWith((t)=>string.Equals(t.ConfigureAwait(false).GetAwaiter().GetResult(), "complete", StringComparison.OrdinalIgnoreCase));

        internal BrowserDocument(BrowserTab tab) : base(tab) { }

        public string GetTitle() => GetTitleAsync().GetAwaiter().GetResult();
        public Task<string> GetTitleAsync() => EvaluateAsync("document.title");
        public string GetUrl() => GetUrlAsync().GetAwaiter().GetResult();
        public Task<string> GetUrlAsync() => EvaluateAsync("document.URL");
        public string GetReadyState() => GetReadyStateAsync().GetAwaiter().GetResult();
        public Task<string> GetReadyStateAsync() => EvaluateAsync("document.readyState");
        public string GetHtml() => GetHtmlAsync().GetAwaiter().GetResult();
        public Task<string> GetHtmlAsync() => EvaluateAsync("document.documentElement ? document.documentElement.outerHTML : null");
        public string GetText() => GetTextAsync().GetAwaiter().GetResult();
        public Task<string> GetTextAsync() => EvaluateAsync("document.documentElement ? document.documentElement.innerText : null");
        public string GetCookie() => GetCookieAsync().GetAwaiter().GetResult();
        public Task<string> GetCookieAsync() => EvaluateAsync("document.cookie");
        public string QuerySelector(string selector) => QuerySelectorAsync(selector).GetAwaiter().GetResult();
        public Task<string> QuerySelectorAsync(string selector) =>
            EvaluateAsync("(function(e){return e?e.outerHTML:null})(document.querySelector(" + Json(selector) + "))");
        public string QuerySelectorAll(string selector) => QuerySelectorAllAsync(selector).GetAwaiter().GetResult();
        public Task<string> QuerySelectorAllAsync(string selector) =>
            EvaluateAsync("JSON.stringify(Array.from(document.querySelectorAll(" + Json(selector) + ")).map(e=>e.outerHTML))");
    }
}
