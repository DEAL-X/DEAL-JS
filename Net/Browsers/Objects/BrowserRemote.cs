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
        public readonly BrowserTab Tab;
        public BrowserRemote(BrowserTab tab) { Tab = tab ?? throw new ArgumentNullException(nameof(tab)); }
        public object Execute(string expression) => Tab.Page.Execute(expression);
        public T Execute<T>(string expression) => Tab.Page.Execute<T>(expression);
        public Task<object> ExecuteAsync(string expression) => Tab.Page.ExecuteAsync(expression);
        public Task<T> ExecuteAsync<T>(string expression) => Tab.Page.ExecuteAsync<T>(expression);
        public string Evaluate(string expression) => Tab.Page.Evaluate(expression);
        public Task<string> EvaluateAsync(string expression) => Tab.Page.EvaluateAsync(expression);
        public static string Json(string value) => Newtonsoft.Json.JsonConvert.SerializeObject(value);
    }
}
