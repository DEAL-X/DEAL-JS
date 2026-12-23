using MiMFa.Net.Browsers.Objects;
using MiMFa.Net.Browsers.Protocols.WebDriverBiDi;
using MiMFa.Net.Browsers.Sessions;
using Newtonsoft.Json.Linq;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace MiMFa.Net.Browsers.Protocols.WebDriverBiDi
{
    /// <summary>Firefox page session implemented with WebDriver BiDi browsing contexts and script commands.</summary>
    internal sealed class FirefoxPageSession : BrowserPageSession
    {
        private readonly BiDiConnection _connection;
        private const string WindowProxyWrapper = "function(value){if(value==null||(typeof value!=='object'&&typeof value!=='function'))return value;try{if(value.window!==value)return value;}catch{return value;}const target=value;return new Proxy(Object.create(null),{get:(_,key)=>{const member=Reflect.get(target,key,target);return typeof member==='function'?member.bind(target):member;},set:(_,key,next)=>Reflect.set(target,key,next,target),deleteProperty:(_,key)=>Reflect.deleteProperty(target,key),has:(_,key)=>Reflect.has(target,key),ownKeys:()=>Reflect.ownKeys(target),getOwnPropertyDescriptor:(_,key)=>{const descriptor=Reflect.getOwnPropertyDescriptor(target,key);return descriptor?Object.assign({},descriptor,{configurable:true}):undefined;},defineProperty:(_,key,descriptor)=>Reflect.defineProperty(target,key,descriptor),getPrototypeOf:()=>Reflect.getPrototypeOf(target)});}";
        private static string WrapWindowExpression(string expression)
        {
            return "(function(){const wrap=" + WindowProxyWrapper + ";const value=(" + (expression ?? "undefined") + ");return value&&typeof value.then==='function'?value.then(wrap):wrap(value);})()";
        }

        private static string WrapWindowFunction(string declaration)
        {
            return "function(...args){const wrap=" + WindowProxyWrapper + ";const value=(" + declaration + ").apply(this,args);return value&&typeof value.then==='function'?value.then(wrap):wrap(value);}";
        }

        private bool _disposed;

        public override string TargetId { get; }
        public override string Url { get; protected set; }
        public override string Title { get; protected set; }

        internal FirefoxPageSession(string contextId, BiDiConnection connection)
        {
            TargetId = contextId ?? throw new ArgumentNullException(nameof(contextId));
            _connection = connection ?? throw new ArgumentNullException(nameof(connection));
            _connection.EventReceived += OnEvent;
        }

        private void OnEvent(string name, JObject data)
        {
            if (name == "browsingContext.navigationStarted"
                && string.Equals((string)data?["context"], TargetId, StringComparison.Ordinal))
            {
                ResetCompletion();
                InvalidateContext();
            }
        }

        public override void Dispose()
        {
            _disposed = true;
            _connection.EventReceived -= OnEvent;
            DisposeCompletionMonitor();
            InvalidateContext();
        }

        internal override async Task InitializeAsync()
        {
            try
            {
                await _connection.SendAsync("script.addPreloadScript", new JObject
                {
                    ["functionDeclaration"] = "() => { " + CompletionInstallScript + " }",
                    ["contexts"] = new JArray(TargetId)
                }).ConfigureAwait(false);
            }
            catch { }
            await RefreshAsync().ConfigureAwait(false);
            await InitializeCompletionAsync().ConfigureAwait(false);
        }

        public override async Task<object> NavigateAsync(string url, int timeoutMilliseconds = 60000)
        {
            if (string.IsNullOrWhiteSpace(url)) throw new ArgumentException("A navigation URL is required.", nameof(url));
            ResetCompletion();
            InvalidateContext();
            await _connection.SendAsync("browsingContext.navigate", new JObject
            {
                ["context"] = TargetId,
                ["url"] = url,
                ["wait"] = "complete"
            }, timeoutMilliseconds > 0 ? timeoutMilliseconds : 60000).ConfigureAwait(false);
            await RefreshAsync().ConfigureAwait(false);
            return Url;
        }

        public override async Task<object> ReplaceNavigateAsync(string url, int timeoutMilliseconds = 60000)
        {
            if (string.IsNullOrWhiteSpace(url)) throw new ArgumentException("A navigation URL is required.", nameof(url));
            ResetCompletion();
            InvalidateContext();
            await EvaluateAsync("location.replace(" + Newtonsoft.Json.JsonConvert.ToString(url) + ")").ConfigureAwait(false);
            await Task.Delay(100).ConfigureAwait(false);
            await RefreshAsync().ConfigureAwait(false);
            return Url;
        }

        public override async Task<object> ExecuteAsync(string expression)
        {
            JObject response = await _connection.SendAsync("script.evaluate", new JObject
            {
                ["expression"] = expression ?? "undefined",
                ["target"] = new JObject { ["context"] = TargetId },
                ["awaitPromise"] = true,
                ["resultOwnership"] = "none",
                ["userActivation"] = true
            }).ConfigureAwait(false);
            JObject remote = GetRemoteValue(response);
            if (remote == null) return null;
            return BrowserPage.ToClrValue(remote["value"]);
        }

        public override async Task<string> EvaluateAsync(string expression)
        {
            JObject response = await _connection.SendAsync("script.evaluate", new JObject
            {
                ["expression"] = expression ?? "undefined",
                ["target"] = new JObject { ["context"] = TargetId },
                ["awaitPromise"] = true,
                ["resultOwnership"] = "none",
                ["userActivation"] = true
            }).ConfigureAwait(false);
            JObject remote = GetRemoteValue(response);
            if (remote == null) return null;
            JToken value = remote["value"];
            if (value == null || value.Type == JTokenType.Null) return null;
            return value.Type == JTokenType.String ? value.Value<string>() : value.ToString(Newtonsoft.Json.Formatting.None);
        }

        public override async Task<string> EvaluateObjectAsync(string expression)
        {
            JObject response = await _connection.SendAsync("script.evaluate", new JObject
            {
                ["expression"] = WrapWindowExpression(expression),
                ["target"] = new JObject { ["context"] = TargetId },
                ["awaitPromise"] = true,
                ["resultOwnership"] = "root",
                ["userActivation"] = true
            }).ConfigureAwait(false);
            JObject remote = GetRemoteValue(response);
            if (remote == null || remote["handle"] == null)
                throw new InvalidOperationException("The expression did not return a remote object.");
            return remote["handle"].Value<string>();
        }

        internal override async Task<string> CallFunctionObjectAsync(string objectId, string functionDeclaration, JArray arguments = null)
        {
            JObject response = await _connection.SendAsync("script.callFunction", new JObject
            {
                ["functionDeclaration"] = WrapWindowFunction(functionDeclaration),
                ["target"] = new JObject { ["handle"] = objectId },
                ["arguments"] = ToBiDiArguments(arguments),
                ["awaitPromise"] = true,
                ["resultOwnership"] = "root",
                ["userActivation"] = true
            }).ConfigureAwait(false);
            JObject remote = GetRemoteValue(response);
            if (remote == null || remote["handle"] == null)
                throw new InvalidOperationException("The browser operation did not return an object.");
            return remote["handle"].Value<string>();
        }

        internal override async Task<string> CallFunctionValueAsync(string objectId, string functionDeclaration, JArray arguments = null)
        {
            JObject response = await _connection.SendAsync("script.callFunction", new JObject
            {
                ["functionDeclaration"] = functionDeclaration,
                ["target"] = new JObject { ["handle"] = objectId },
                ["arguments"] = ToBiDiArguments(arguments),
                ["awaitPromise"] = true,
                ["resultOwnership"] = "none",
                ["userActivation"] = true
            }).ConfigureAwait(false);
            JObject remote = GetRemoteValue(response);
            if (remote == null) return null;
            JToken value = remote["value"];
            return value == null ? null : value.Type == JTokenType.String ? value.Value<string>() : value.ToString(Newtonsoft.Json.Formatting.None);
        }

        internal override async Task<BrowserValue> CallFunctionAsync(string objectId, string functionDeclaration, JArray arguments = null)
        {
            JObject response = await _connection.SendAsync("script.callFunction", new JObject
            {
                ["functionDeclaration"] = WrapWindowFunction(functionDeclaration),
                ["target"] = new JObject { ["handle"] = objectId },
                ["arguments"] = ToBiDiArguments(arguments),
                ["awaitPromise"] = true,
                ["resultOwnership"] = "root",
                ["userActivation"] = true
            }).ConfigureAwait(false);
            JObject remote = GetRemoteValue(response);
            if (remote == null) throw new InvalidOperationException("The browser operation returned no result.");
            return new BrowserValue(remote["type"]?.Value<string>(), remote["subtype"]?.Value<string>(),
                remote["handle"]?.Value<string>(), remote["value"]?.DeepClone());
        }

        internal override async Task ReleaseObjectAsync(string objectId)
        {
            if (string.IsNullOrWhiteSpace(objectId) || _disposed) return;
            await _connection.SendAsync("script.disown", new JObject
            {
                ["target"] = new JObject { ["context"] = TargetId },
                ["handles"] = new JArray(objectId)
            }).ConfigureAwait(false);
        }

        public override async Task RefreshAsync()
        {
            string state = await EvaluateAsync("JSON.stringify({url:location.href,title:document.title})").ConfigureAwait(false);
            if (string.IsNullOrEmpty(state)) return;
            JObject value = JObject.Parse(state);
            string url = (string)value["url"];
            if (!string.IsNullOrEmpty(Url) && !string.Equals(Url, url, StringComparison.Ordinal)) InvalidateContext();
            Url = url;
            Title = (string)value["title"];
        }

        public override async Task<object> GoBackAsync()
        {
            ResetCompletion();
            string before = Url;
            await EvaluateAsync("history.back()").ConfigureAwait(false);
            await WaitForUrlChangeAsync(before).ConfigureAwait(false);
            return Url;
        }

        public override async Task<object> GoNextAsync()
        {
            ResetCompletion();
            string before = Url;
            await EvaluateAsync("history.forward()").ConfigureAwait(false);
            await WaitForUrlChangeAsync(before).ConfigureAwait(false);
            return Url;
        }

        public override async Task<object> GoAsync(int delta)
        {
            ResetCompletion();
            string before = Url;
            await EvaluateAsync("history.go(" + delta.ToString(System.Globalization.CultureInfo.InvariantCulture) + ")").ConfigureAwait(false);
            await WaitForUrlChangeAsync(before).ConfigureAwait(false);
            return Url;
        }

        public override async Task<object> ReloadAsync()
        {
            ResetCompletion();
            InvalidateContext();
            await _connection.SendAsync("browsingContext.reload", new JObject
            {
                ["context"] = TargetId,
                ["ignoreCache"] = false,
                ["wait"] = "complete"
            }).ConfigureAwait(false);
            await RefreshAsync().ConfigureAwait(false);
            return Url;
        }

        public override async Task CloseAsync()
        {
            if (_disposed) return;
            await _connection.SendAsync("browsingContext.close", new JObject { ["context"] = TargetId }).ConfigureAwait(false);
            Dispose();
        }



        private async Task WaitForUrlChangeAsync(string previousUrl)
        {
            var deadline = DateTime.UtcNow.AddSeconds(30);
            do
            {
                await Task.Delay(50).ConfigureAwait(false);
                await RefreshAsync().ConfigureAwait(false);
                if (!string.Equals(previousUrl, Url, StringComparison.Ordinal)) return;
            } while (DateTime.UtcNow < deadline);
        }

        private static JObject GetRemoteValue(JObject commandResult)
        {
            JObject execution = commandResult?["result"] as JObject;
            if (execution == null) return null;
            if (execution["type"]?.Value<string>() == "exception")
                throw new InvalidOperationException(execution["exceptionDetails"]?.ToString() ?? "JavaScript execution failed.");
            return execution["result"] as JObject;
        }

        private static JObject ToBiDiValue(JToken value)
        {
            if (value == null || value.Type == JTokenType.Null) return new JObject { ["type"] = "null" };
            if (value is JArray array) return new JObject { ["type"] = "array", ["value"] = new JArray(array.Select(ToBiDiValue)) };
            if (value is JObject obj)
                return new JObject { ["type"] = "object", ["value"] = new JArray(obj.Properties().Select(property => new JArray(property.Name, ToBiDiValue(property.Value)))) };
            string type = value.Type == JTokenType.Integer || value.Type == JTokenType.Float ? "number"
                : value.Type == JTokenType.Boolean ? "boolean" : "string";
            return new JObject { ["type"] = type, ["value"] = value.DeepClone() };
        }

        private static JArray ToBiDiArguments(JArray arguments)
        {
            var result = new JArray();
            if (arguments == null) return result;
            foreach (JToken argument in arguments)
            {
                JObject item = argument as JObject;
                if (item == null)
                {
                    result.Add(argument.DeepClone());
                    continue;
                }
                if (item["objectId"] != null)
                {
                    result.Add(new JObject { ["handle"] = item["objectId"].DeepClone() });
                    continue;
                }
                if (item["value"] == null)
                {
                    result.Add(argument.DeepClone());
                    continue;
                }
                result.Add(ToBiDiValue(item["value"]));
            }
            return result;
        }
    }
}
