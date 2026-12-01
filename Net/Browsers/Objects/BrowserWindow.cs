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

        public object Name => EvaluateValue("window.name");
        public object InnerWidth => EvaluateValue("window.innerWidth");
        public object InnerHeight => EvaluateValue("window.innerHeight");
        public bool IsActive => IsActiveAsync().GetAwaiter().GetResult();
        public bool IsLoaded => Document.IsLoaded;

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

        public Task<bool> IsActiveAsync() => IsActiveCoreAsync();
        private async Task<bool> IsActiveCoreAsync()
        {
            string result = await EvaluateAsync("document.hasFocus() && document.visibilityState === 'visible'").ConfigureAwait(false);
            return bool.TryParse(result, out var active) && active;
        }
        public Task<bool> IsLoadedAsync() => Document.IsLoadedAsync();

        public string Load(string address, int timeoutMilliseconds = 0) => Tab.Load(address, timeoutMilliseconds);
        public Task<string> LoadAsync(string address, int timeoutMilliseconds = 0) => Tab.LoadAsync(address, timeoutMilliseconds);
        public string Navigate(string address, int timeoutMilliseconds = 0) => Tab.Navigate(address, timeoutMilliseconds);
        public Task<string> NavigateAsync(string address, int timeoutMilliseconds = 0) => Tab.NavigateAsync(address, timeoutMilliseconds);
        public string Go(string address, int timeoutMilliseconds = 0) => Tab.Go(address, timeoutMilliseconds);
        public Task<string> GoAsync(string address, int timeoutMilliseconds = 0) => Tab.GoAsync(address, timeoutMilliseconds);
        public string Go(int delta) => Tab.Go(delta);
        public Task<string> GoAsync(int delta) => Tab.GoAsync(delta);
        public string Reload() => Tab.Reload();
        public Task<string> ReloadAsync() => Tab.ReloadAsync();
        public string Back() => Tab.Back();
        public Task<string> BackAsync() => Tab.BackAsync();
        public string GoBack() => Back();
        public Task<string> GoBackAsync() => BackAsync();
        public string Forward() => Tab.Forward();
        public Task<string> ForwardAsync() => Tab.ForwardAsync();
        public string GoForward() => Forward();
        public Task<string> GoForwardAsync() => ForwardAsync();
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
        public string GetInnerWidth() => GetInnerWidthAsync().GetAwaiter().GetResult();
        public Task<string> GetInnerWidthAsync() => EvaluateAsync("window.innerWidth");
        public string GetInnerHeight() => GetInnerHeightAsync().GetAwaiter().GetResult();
        public Task<string> GetInnerHeightAsync() => EvaluateAsync("window.innerHeight");
        public string Focus() => FocusAsync().GetAwaiter().GetResult();
        public Task<string> FocusAsync() => EvaluateAsync("(window.focus(), true)");
        public string ScrollTo(double x, double y) => ScrollToAsync(x, y).GetAwaiter().GetResult();
        public Task<string> ScrollToAsync(double x, double y) => EvaluateAsync("window.scrollTo(" + x.ToString(System.Globalization.CultureInfo.InvariantCulture) + "," + y.ToString(System.Globalization.CultureInfo.InvariantCulture) + ")");
        public string Open(string url = null, string target = "_blank") => OpenAsync(url, target).GetAwaiter().GetResult();
        public Task<string> OpenAsync(string url = null, string target = "_blank") =>
            EvaluateAsync("window.open(" + Json(url == null ? "about:blank" : Tab.ResolveAddress(url)) + "," + Json(target) + ") !== null");
    }
}
