using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MiMFa.Net.Browsers.Objects
{
    public sealed class BrowserHistory : BrowserRemote
    {

        public int Length => GetLength();
        public object State => GetState();
        internal BrowserHistory(BrowserTab tab) : base(tab) { }

        public int GetLength() => GetLengthAsync().GetAwaiter().GetResult();
        public Task<int> GetLengthAsync() => ExecuteAsync<int>("history.length");
        public object GetState() => GetStateAsync().GetAwaiter().GetResult();
        public Task<object> GetStateAsync() => ExecuteAsync("JSON.stringify(history.state)");
        public object GoBack() => Tab.Page.GoBack();
        public Task<object> GoBackAsync() => Tab.Page.GoBackAsync();
        public object GoNext() => Tab.Page.GoNext();
        public Task<object> GoNextAsync() => Tab.Page.GoNextAsync();
        public object Go(int delta) => GoAsync(delta).GetAwaiter().GetResult();
        public Task<object> GoAsync(int delta) => Tab.Page.GoAsync(delta);

        public object Back() => Tab.Page.GoBack();
        public Task<object> BackAsync() => Tab.Page.GoBackAsync();
        public object Forward() => Tab.Page.GoNext();
        public Task<object> ForwardAsync() => Tab.Page.GoNextAsync();
        public object PushState(string jsonState, string title = "", string url = null) => PushStateAsync(jsonState, title, url).GetAwaiter().GetResult();
        public Task<object> PushStateAsync(string jsonState, string title = "", string url = null) =>
            ExecuteAsync("(history.pushState(" + StateJson(jsonState) + "," + Json(title) + (url == null ? "" : "," + Json(Tab.ResolveAddress(url))) + "), true)");
        public object ReplaceState(string jsonState, string title = "", string url = null) => ReplaceStateAsync(jsonState, title, url).GetAwaiter().GetResult();
        public Task<object> ReplaceStateAsync(string jsonState, string title = "", string url = null) =>
            ExecuteAsync("(history.replaceState(" + StateJson(jsonState) + "," + Json(title) + (url == null ? "" : "," + Json(Tab.ResolveAddress(url))) + "), true)");
        private static string StateJson(string jsonState) =>
            string.IsNullOrWhiteSpace(jsonState) ? "null" :
            JToken.Parse(jsonState).ToString(Newtonsoft.Json.Formatting.None);
    }
}
