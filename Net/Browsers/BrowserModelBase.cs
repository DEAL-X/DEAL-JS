using System;
using System.Threading.Tasks;
using MiMFa.Net.Browsers.Objects;

namespace MiMFa.Net.Browsers
{
    /// <summary>Shared, chainable browser and page navigation model.</summary>
    public abstract class BrowserModelBase
    {
        protected abstract BrowserPage TargetPage { get; }

        public abstract BrowserPage Open(string url = null, int timeoutMilliseconds = 0);
        public abstract Task<BrowserPage> OpenAsync(string url = null, int timeoutMilliseconds = 0);

        public virtual BrowserPage open(string url = null, int timeoutMilliseconds = 0) => Open(url, timeoutMilliseconds);
        public virtual Task<BrowserPage> openAsync(string url = null, int timeoutMilliseconds = 0) => OpenAsync(url, timeoutMilliseconds);

        public virtual BrowserPage navigate(string url, int timeoutMilliseconds = 60000) => Navigate(url, timeoutMilliseconds);
        public virtual Task<BrowserPage> navigateAsync(string url, int timeoutMilliseconds = 60000) => NavigateAsync(url, timeoutMilliseconds);
        public virtual BrowserPage Navigate(string url, int timeoutMilliseconds = 60000) => TargetPage.Navigate(url, timeoutMilliseconds);
        public virtual Task<BrowserPage> NavigateAsync(string url, int timeoutMilliseconds = 60000) => TargetPage.NavigateAsync(url, timeoutMilliseconds);
        public virtual BrowserPage ReplaceNavigate(string url, int timeoutMilliseconds = 60000) => TargetPage.ReplaceNavigate(url, timeoutMilliseconds);
        public virtual Task<BrowserPage> ReplaceNavigateAsync(string url, int timeoutMilliseconds = 60000) => TargetPage.ReplaceNavigateAsync(url, timeoutMilliseconds);

        public virtual BrowserPage replaceNavigate(string url, int timeoutMilliseconds = 60000) => ReplaceNavigate(url, timeoutMilliseconds);
        public virtual Task<BrowserPage> replaceNavigateAsync(string url, int timeoutMilliseconds = 60000) => ReplaceNavigateAsync(url, timeoutMilliseconds);
        public virtual BrowserPage Load(string address, int timeoutMilliseconds = 0) => Navigate(string.IsNullOrWhiteSpace(address) ? "about:blank" : address, timeoutMilliseconds);
        public virtual Task<BrowserPage> LoadAsync(string address, int timeoutMilliseconds = 0) => NavigateAsync(string.IsNullOrWhiteSpace(address) ? "about:blank" : address, timeoutMilliseconds);
        public virtual BrowserPage load(string address, int timeoutMilliseconds = 0) => Load(address, timeoutMilliseconds);
        public virtual Task<BrowserPage> loadAsync(string address, int timeoutMilliseconds = 0) => LoadAsync(address, timeoutMilliseconds);
        public virtual BrowserPage Refresh() => TargetPage.Refresh();
        public virtual Task<BrowserPage> RefreshAsync() => TargetPage.RefreshAsync();
        public virtual BrowserPage refresh() => Refresh();
        public virtual Task<BrowserPage> refreshAsync() => RefreshAsync();
        public virtual BrowserPage Reload() => TargetPage.Reload();
        public virtual Task<BrowserPage> ReloadAsync() => TargetPage.ReloadAsync();
        public virtual BrowserPage reload() => Reload();
        public virtual Task<BrowserPage> reloadAsync() => ReloadAsync();
        public virtual BrowserPage GoBack() => TargetPage.GoBack();
        public virtual Task<BrowserPage> GoBackAsync() => TargetPage.GoBackAsync();
        public virtual BrowserPage goBack() => GoBack();
        public virtual Task<BrowserPage> goBackAsync() => GoBackAsync();
        public virtual BrowserPage GoNext() => TargetPage.GoNext();
        public virtual Task<BrowserPage> GoNextAsync() => TargetPage.GoNextAsync();
        public virtual BrowserPage goNext() => GoNext();
        public virtual Task<BrowserPage> goNextAsync() => GoNextAsync();
        public virtual BrowserPage Go(string address, int timeoutMilliseconds = 0) => string.IsNullOrWhiteSpace(address) ? GoBack() : Navigate(address, timeoutMilliseconds);
        public virtual Task<BrowserPage> GoAsync(string address, int timeoutMilliseconds = 0) => string.IsNullOrWhiteSpace(address) ? GoBackAsync() : NavigateAsync(address, timeoutMilliseconds);
        public virtual BrowserPage go(string address, int timeoutMilliseconds = 0) => Go(address, timeoutMilliseconds);
        public virtual Task<BrowserPage> goAsync(string address, int timeoutMilliseconds = 0) => GoAsync(address, timeoutMilliseconds);
        public virtual BrowserPage Go(int delta) => TargetPage.Go(delta);
        public virtual Task<BrowserPage> GoAsync(int delta) => TargetPage.GoAsync(delta);
        public virtual BrowserPage go(int delta) => Go(delta);
        public virtual Task<BrowserPage> goAsync(int delta) => GoAsync(delta);
        public virtual BrowserPage SetLocation(string address, bool addHistoryEntry = false) => TargetPage.SetLocation(address, addHistoryEntry);
        public virtual Task<BrowserPage> SetLocationAsync(string address, bool addHistoryEntry = false) => TargetPage.SetLocationAsync(address, addHistoryEntry);
        public virtual BrowserPage setLocation(string address, bool addHistoryEntry = false) => SetLocation(address, addHistoryEntry);
        public virtual Task<BrowserPage> setLocationAsync(string address, bool addHistoryEntry = false) => SetLocationAsync(address, addHistoryEntry);
        public virtual BrowserPage Locate(string address) => SetLocation(address, false);
        public virtual Task<BrowserPage> LocateAsync(string address) => SetLocationAsync(address, false);
        public virtual BrowserPage locate(string address) => Locate(address);
        public virtual Task<BrowserPage> locateAsync(string address) => LocateAsync(address);
        public virtual BrowserPage Relocate(string address) => SetLocation(address, true);
        public virtual Task<BrowserPage> RelocateAsync(string address) => SetLocationAsync(address, true);
        public virtual BrowserPage relocate(string address) => Relocate(address);
        public virtual Task<BrowserPage> relocateAsync(string address) => RelocateAsync(address);
    }
}
