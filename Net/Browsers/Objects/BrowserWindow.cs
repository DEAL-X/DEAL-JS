using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MiMFa.Net.Browsers.Objects
{
    public sealed class BrowserWindow : BrowserRemote
    {
        public BrowserDocument Document { get; }
        public BrowserLocation Location { get; }
        public BrowserHistory History { get; }
        public BrowserNavigator Navigator { get; }
        public BrowserScreen Screen { get; }
        public BrowserConsole Console { get; }
        public BrowserCookies Cookies { get; }
        public BrowserStorage Storage { get; }

        public string Name => GetName();
        public long InnerWidth => GetInnerWidth();
        public long InnerHeight => GetInnerHeight();
        public bool IsActive => IsActiveAsync.GetAwaiter().GetResult();
        public Task<bool> IsActiveAsync => EvaluateAsync("document.hasFocus() && document.visibilityState === 'visible'").ContinueWith(t=> bool.TryParse(t.ConfigureAwait(false).GetAwaiter().GetResult(), out var active) && active);
        public bool IsLoaded => Document.IsLoaded;
        public Task<bool> IsLoadedAsync => Document.IsLoadedAsync;

        internal BrowserWindow(BrowserTab tab) : base(tab)
        {
            Document = new BrowserDocument(tab);
            Location = new BrowserLocation(tab);
            History = new BrowserHistory(tab);
            Navigator = new BrowserNavigator(tab);
            Screen = new BrowserScreen(tab);
            Console = new BrowserConsole(tab);
            Cookies = new BrowserCookies(tab);
            Storage = new BrowserStorage(tab);
        }

        public object Load(string address, int timeoutMilliseconds = 0) => Tab.Load(address, timeoutMilliseconds);
        public Task<object> LoadAsync(string address, int timeoutMilliseconds = 0) => Tab.LoadAsync(address, timeoutMilliseconds);
        public object Navigate(string address, int timeoutMilliseconds = 0) => Tab.Navigate(address, timeoutMilliseconds);
        public Task<object> NavigateAsync(string address, int timeoutMilliseconds = 0) => Tab.NavigateAsync(address, timeoutMilliseconds);
        public object Go(string address, int timeoutMilliseconds = 0) => Tab.Go(address, timeoutMilliseconds);
        public Task<object> GoAsync(string address, int timeoutMilliseconds = 0) => Tab.GoAsync(address, timeoutMilliseconds);
        public object Go(int delta) => Tab.Go(delta);
        public Task<object> GoAsync(int delta) => Tab.GoAsync(delta);
        public object Reload() => Tab.Reload();
        public Task<object> ReloadAsync() => Tab.ReloadAsync();
        public object GoBack() => Tab.GoBack();
        public Task<object> GoBackAsync() => Tab.GoBackAsync();
        public object GoNext() => Tab.GoNext();
        public Task<object> GoNextAsync() => Tab.GoNextAsync();

        public string SetLocation(string address, bool addHistoryEntry = false) => Tab.SetLocation(address, addHistoryEntry);
        public Task<string> SetLocationAsync(string address, bool addHistoryEntry = false) => Tab.SetLocationAsync(address, addHistoryEntry);
        public string Locate(string address) => Tab.Locate(address);
        public Task<string> LocateAsync(string address) => Tab.LocateAsync(address);
        public string Relocate(string address) => Tab.Relocate(address);
        public Task<string> RelocateAsync(string address) => Tab.RelocateAsync(address);
        public bool Close() => Tab.Close();
        public Task<bool> CloseAsync() => Tab.CloseAsync();
        public string GetName() => GetNameAsync().GetAwaiter().GetResult();
        public Task<string> GetNameAsync() => EvaluateAsync("window.name");
        public long GetInnerWidth() => GetInnerWidthAsync().GetAwaiter().GetResult();
        public Task<long> GetInnerWidthAsync() => ExecuteAsync<long>("window.innerWidth");
        public long GetInnerHeight() => GetInnerHeightAsync().GetAwaiter().GetResult();
        public Task<long> GetInnerHeightAsync() => ExecuteAsync<long>("window.innerHeight");
        public string Focus() => FocusAsync().GetAwaiter().GetResult();
        public Task<string> FocusAsync() => EvaluateAsync("(window.focus(), true)");
        public string ScrollTo(double x, double y) => ScrollToAsync(x, y).GetAwaiter().GetResult();
        public Task<string> ScrollToAsync(double x, double y) => EvaluateAsync("window.scrollTo(" + x.ToString(System.Globalization.CultureInfo.InvariantCulture) + "," + y.ToString(System.Globalization.CultureInfo.InvariantCulture) + ")");
        public string Open(string url = null, string target = "_blank") => OpenAsync(url, target).GetAwaiter().GetResult();
        public Task<string> OpenAsync(string url = null, string target = "_blank") =>
            EvaluateAsync("window.open(" + Json(url == null ? "about:blank" : Tab.ResolveAddress(url)) + "," + Json(target) + ") !== null");
    }
}
