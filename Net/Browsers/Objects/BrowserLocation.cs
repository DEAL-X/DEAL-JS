using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MiMFa.Net.Browsers.Objects
{
    public sealed class BrowserLocation : BrowserRemote
    {
        public string Href => GetHref();
        public string Origin => GetOrigin();
        public string Pathname => GetPathname();
        public string Search => GetSearch();
        public string Hash => GetHash();
        internal BrowserLocation(BrowserTab tab) : base(tab) { }

        public string GetHref() => GetHrefAsync().GetAwaiter().GetResult();
        public Task<string> GetHrefAsync() => EvaluateAsync("location.href");
        public string GetOrigin() => GetOriginAsync().GetAwaiter().GetResult();
        public Task<string> GetOriginAsync() => EvaluateAsync("location.origin");
        public string GetPathname() => GetPathnameAsync().GetAwaiter().GetResult();
        public Task<string> GetPathnameAsync() => EvaluateAsync("location.pathname");
        public string GetSearch() => GetSearchAsync().GetAwaiter().GetResult();
        public Task<string> GetSearchAsync() => EvaluateAsync("location.search");
        public string GetHash() => GetHashAsync().GetAwaiter().GetResult();
        public Task<string> GetHashAsync() => EvaluateAsync("location.hash");
        public object Assign(string url) => AssignAsync(url).GetAwaiter().GetResult();
        public Task<object> AssignAsync(string url) => ExecuteAsync("(location.assign(" + Json(Tab.ResolveAddress(url)) + "), true)");
        public object Replace(string url) => ReplaceAsync(url).GetAwaiter().GetResult();
        public Task<object> ReplaceAsync(string url) => ExecuteAsync("(location.replace(" + Json(Tab.ResolveAddress(url)) + "), true)");
    }
}
