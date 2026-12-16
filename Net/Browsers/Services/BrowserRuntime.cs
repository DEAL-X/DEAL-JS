using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MiMFa.Net.Browsers.Services
{
    public sealed class BrowserRuntime : BrowserService
    {
        internal BrowserRuntime(Browser browser) : base(browser) { }
        public JObject GetVersion() => GetVersionAsync().GetAwaiter().GetResult();
        public Task<JObject> GetVersionAsync() => SendAsync("Browser.getVersion");
        public JObject Version() => GetVersion();
        public JObject GetCommandLine() => GetCommandLineAsync().GetAwaiter().GetResult();
        public Task<JObject> GetCommandLineAsync() => SendAsync("Browser.getBrowserCommandLine");
        public JObject CommandLine() => GetCommandLine();
        public JObject Close() => CloseAsync().GetAwaiter().GetResult();
        public Task<JObject> CloseAsync() => SendAsync("Browser.close");
    }
}
