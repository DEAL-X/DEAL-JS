using System;
using System.Threading.Tasks;

namespace MiMFa.Net.Browsers.Objects
{
    /// <summary>The live JavaScript Window object with tab-scoped navigation helpers.</summary>
    public sealed class BrowserWindow : BrowserObject
    {
        internal BrowserWindow(BrowserTab tab) : base(tab, true) { }

        public bool IsActive => IsActiveAsync.GetAwaiter().GetResult();
        public Task<bool> IsActiveAsync => EvaluateBooleanAsync("document.hasFocus() && document.visibilityState === 'visible'");
        public bool IsLoaded => IsLoadedAsync.GetAwaiter().GetResult();
        public Task<bool> IsLoadedAsync => EvaluateBooleanAsync("document.readyState === 'complete'");

        private async Task<bool> EvaluateBooleanAsync(string expression)
        {
            string value = await Page.EvaluateAsync(expression).ConfigureAwait(false);
            return bool.TryParse(value, out bool result) && result;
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
        public bool CloseTab() => Tab.Close();
        public Task<bool> CloseTabAsync() => Tab.CloseAsync();
    }
}