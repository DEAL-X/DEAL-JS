using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MiMFa.Net.Browsers.Objects
{
    /// <summary>Remote browser objects evaluated in the selected browser page.</summary>
    public abstract class BrowserRemote
    {
        public readonly BrowserPage Page;
        public BrowserRemote(BrowserPage page) { Page = page ?? throw new ArgumentNullException(nameof(page)); }
        public object Execute(string expression) => Page.Execute(expression);
        public T Execute<T>(string expression) => Page.Execute<T>(expression);
        public Task<object> ExecuteAsync(string expression) => Page.ExecuteAsync(expression);
        public Task<T> ExecuteAsync<T>(string expression) => Page.ExecuteAsync<T>(expression);
        public string Evaluate(string expression) => Page.Evaluate(expression);
        public Task<string> EvaluateAsync(string expression) => Page.EvaluateAsync(expression);
        public static string Json(string value) => Newtonsoft.Json.JsonConvert.SerializeObject(value);
    }
}
