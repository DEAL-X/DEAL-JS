using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MiMFa.Net.Browsers.Objects
{
    public sealed class BrowserNavigator : BrowserRemote
    {
        public string UserAgent => GetUserAgent();
        public string Language => GetLanguage();
        public object Languages => GetLanguages();
        public string Platform => GetPlatform();
        public bool Online => GetOnline();
        public bool IsOnline => GetOnline();
        public bool CookieEnabled => GetCookieEnabled();

        internal BrowserNavigator(BrowserTab tab) : base(tab) { }

        public string GetUserAgent() => GetUserAgentAsync().GetAwaiter().GetResult();
        public Task<string> GetUserAgentAsync() => EvaluateAsync("navigator.userAgent");
        public string GetLanguage() => GetLanguageAsync().GetAwaiter().GetResult();
        public Task<string> GetLanguageAsync() => EvaluateAsync("navigator.language");
        public object GetLanguages() => GetLanguagesAsync().GetAwaiter().GetResult();
        public Task<object> GetLanguagesAsync() => ExecuteAsync("JSON.stringify(navigator.languages)");
        public string GetPlatform() => GetPlatformAsync().GetAwaiter().GetResult();
        public Task<string> GetPlatformAsync() => EvaluateAsync("navigator.platform");
        public bool GetOnline() => GetOnlineAsync().GetAwaiter().GetResult();
        public Task<bool> GetOnlineAsync() => ExecuteAsync<bool>("navigator.onLine");
        public bool GetCookieEnabled() => GetCookieEnabledAsync().GetAwaiter().GetResult();
        public Task<bool> GetCookieEnabledAsync() => ExecuteAsync<bool>("navigator.cookieEnabled");
    }
}
