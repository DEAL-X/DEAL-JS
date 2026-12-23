using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Dynamic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace MiMFa.Net.Browsers.Objects
{
    /// <summary>A live, protocol-independent proxy for an arbitrary JavaScript object in a browser page.</summary>
    public class BrowserObject : DynamicObject, IDisposable
    {
        private readonly BrowserPage _page;
        private readonly bool _isWindow;
        private readonly string _windowExpression;
        private string _objectId;
        private int _contextVersion;
        private bool _disposed;
        private readonly BrowserObject _receiver;

        internal BrowserPage Page => _page;

        internal BrowserObject(BrowserPage page, bool isWindow = false)
            : this(page, isWindow ? "window" : null, isWindow) { }

        internal BrowserObject(BrowserPage page, string windowExpression, bool isWindow)
        {
            _page = page ?? throw new ArgumentNullException(nameof(page));
            _windowExpression = windowExpression;
            _isWindow = isWindow;
        }

        internal BrowserObject(BrowserPage page, string objectId, int contextVersion, BrowserObject receiver = null)
        {
            _page = page ?? throw new ArgumentNullException(nameof(page));
            _objectId = objectId ?? throw new ArgumentNullException(nameof(objectId));
            _contextVersion = contextVersion;
            _receiver = receiver;
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (_disposed) return;
            _disposed = true;
            if (string.IsNullOrEmpty(_objectId)) return;
            string objectId = _objectId;
            _objectId = null;
            try
            {
                if (disposing) Page.ReleaseObject(objectId);
                else Page.ReleaseObjectAsync(objectId).ContinueWith(task => { var ignored = task.Exception; },
                    TaskContinuationOptions.OnlyOnFaulted);
            }
            catch { }
        }

        ~BrowserObject() => Dispose(false);

        private string GetObjectId()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(BrowserObject));
            BrowserPage page = Page;
            int version = page.ContextVersion;
            if (_isWindow && (_objectId == null || _contextVersion != version))
            {
                if (_objectId != null)
                {
                    try { page.ReleaseObject(_objectId); }
                    catch { }
                }
                _objectId = page.EvaluateObject(_windowExpression ?? "window");
                _contextVersion = version;
            }
            else if (_contextVersion != version)
                throw new InvalidOperationException("This JavaScript object belongs to a document that is no longer active.");
            return _objectId;
        }

        private async Task<string> GetObjectIdAsync()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(BrowserObject));
            BrowserPage page = Page;
            int version = page.ContextVersion;
            if (_isWindow && (_objectId == null || _contextVersion != version))
            {
                if (_objectId != null)
                {
                    try { await page.ReleaseObjectAsync(_objectId).ConfigureAwait(false); }
                    catch { }
                }
                _objectId = await page.EvaluateObjectAsync(_windowExpression ?? "window").ConfigureAwait(false);
                _contextVersion = version;
            }
            else if (_contextVersion != version)
                throw new InvalidOperationException("This JavaScript object belongs to a document that is no longer active.");
            return _objectId;
        }

        private object Convert(BrowserValue value, BrowserObject receiver = null)
        {
            if (!value.IsObject) return value.ToClrValue();
            return new BrowserObject(_page, value.ObjectId, _contextVersion,
                string.Equals(value.Type, "function", StringComparison.Ordinal) ? receiver : null);
        }

        private static JArray ToArguments(IEnumerable<object> values, BrowserPage page)
        {
            var result = new JArray();
            foreach (object value in values ?? Enumerable.Empty<object>())
            {
                if (value is BrowserObject remote)
                {
                    if (!ReferenceEquals(remote.Page, page))
                        throw new InvalidOperationException("A JavaScript object cannot be passed to a different browser page.");
                    result.Add(new JObject { ["objectId"] = remote.GetObjectId() });
                }
                else
                {
                    JToken token = value == null ? JValue.CreateNull()
                        : value is JToken json ? json.DeepClone()
                        : JToken.FromObject(value);
                    result.Add(new JObject { ["value"] = token });
                }
            }
            return result;
        }

        public object GetProperty(string name) => GetPropertyAsync(name).GetAwaiter().GetResult();
        public async Task<object> GetPropertyAsync(string name)
        {
            BrowserValue value = await Page.CallFunctionAsync(await GetObjectIdAsync().ConfigureAwait(false),
                "function(name){return this[name]}", new JArray { new JObject { ["value"] = name } }).ConfigureAwait(false);
            return Convert(value, this);
        }

        public bool SetProperty(string name, object value) => SetPropertyAsync(name, value).GetAwaiter().GetResult();
        public async Task<bool> SetPropertyAsync(string name, object value)
        {
            JArray args = ToArguments(new[] { (object)name, value }, Page);
            BrowserValue result = await Page.CallFunctionAsync(await GetObjectIdAsync().ConfigureAwait(false),
                "function(name,value){return Reflect.set(this,name,value,this)}", args).ConfigureAwait(false);
            return result.ToClrValue() is bool success && success;
        }

        public bool DeleteProperty(string name) => DeletePropertyAsync(name).GetAwaiter().GetResult();
        public async Task<bool> DeletePropertyAsync(string name)
        {
            BrowserValue result = await Page.CallFunctionAsync(await GetObjectIdAsync().ConfigureAwait(false),
                "function(name){return delete this[name]}", new JArray { new JObject { ["value"] = name } }).ConfigureAwait(false);
            return result.ToClrValue() is bool success && success;
        }

        public object GetIndex(object index) => GetIndexAsync(index).GetAwaiter().GetResult();
        public async Task<object> GetIndexAsync(object index)
        {
            BrowserValue value = await Page.CallFunctionAsync(await GetObjectIdAsync().ConfigureAwait(false),
                "function(index){return this[index]}", ToArguments(new[] { index }, Page)).ConfigureAwait(false);
            return Convert(value, this);
        }

        public bool SetIndex(object index, object value) => SetIndexAsync(index, value).GetAwaiter().GetResult();
        public async Task<bool> SetIndexAsync(object index, object value)
        {
            BrowserValue result = await Page.CallFunctionAsync(await GetObjectIdAsync().ConfigureAwait(false),
                "function(index,value){return Reflect.set(this,index,value,this)}", ToArguments(new[] { index, value }, Page)).ConfigureAwait(false);
            return result.ToClrValue() is bool success && success;
        }

        public object InvokeMember(string name, params object[] arguments) =>
            InvokeMemberAsync(name, arguments).GetAwaiter().GetResult();
        public async Task<object> InvokeMemberAsync(string name, params object[] arguments)
        {
            var values = new object[1 + (arguments?.Length ?? 0)];
            values[0] = name;
            if (arguments != null) Array.Copy(arguments, 0, values, 1, arguments.Length);
            BrowserValue result = await Page.CallFunctionAsync(await GetObjectIdAsync().ConfigureAwait(false),
                "function(name,...args){return this[name].apply(this,args)}", ToArguments(values, Page)).ConfigureAwait(false);
            return Convert(result);
        }

        public object Invoke(params object[] arguments) => InvokeAsync(arguments).GetAwaiter().GetResult();
        public async Task<object> InvokeAsync(params object[] arguments)
        {
            string objectId = await GetObjectIdAsync().ConfigureAwait(false);
            JArray values;
            string declaration;
            if (_receiver != null)
            {
                values = ToArguments(new[] { (object)_receiver }.Concat(arguments ?? Array.Empty<object>()), Page);
                declaration = "function(receiver,...args){return this.apply(receiver,args)}";
            }
            else
            {
                values = ToArguments(arguments, Page);
                declaration = "function(...args){return this.apply(undefined,args)}";
            }
            BrowserValue result = await Page.CallFunctionAsync(objectId, declaration, values).ConfigureAwait(false);
            return Convert(result);
        }

        public override bool TryGetMember(GetMemberBinder binder, out object result)
        {
            result = GetProperty(binder.Name);
            return true;
        }

        public override bool TrySetMember(SetMemberBinder binder, object value) =>
            SetProperty(binder.Name, value);

        public override bool TryDeleteMember(DeleteMemberBinder binder) =>
            DeleteProperty(binder.Name);

        public override bool TryInvokeMember(InvokeMemberBinder binder, object[] args, out object result)
        {
            result = InvokeMember(binder.Name, args);
            return true;
        }

        public override bool TryGetIndex(GetIndexBinder binder, object[] indexes, out object result)
        {
            if (indexes == null || indexes.Length == 0) { result = null; return false; }
            result = GetIndex(indexes[0]);
            return true;
        }

        public override bool TrySetIndex(SetIndexBinder binder, object[] indexes, object value)
        {
            if (indexes == null || indexes.Length == 0) return false;
            return SetIndex(indexes[0], value);
        }

        public override bool TryDeleteIndex(DeleteIndexBinder binder, object[] indexes)
        {
            if (indexes == null || indexes.Length == 0) return false;
            return DeleteProperty(System.Convert.ToString(indexes[0], CultureInfo.InvariantCulture));
        }

        public override bool TryInvoke(InvokeBinder binder, object[] args, out object result)
        {
            result = Invoke(args);
            return true;
        }

        public override IEnumerable<string> GetDynamicMemberNames()
        {
            try
            {
                string names = Page.CallFunctionValue(GetObjectId(), "function(){return JSON.stringify(Object.keys(this))}");
                return string.IsNullOrEmpty(names) ? Enumerable.Empty<string>() : JArray.Parse(names).Values<string>().ToArray();
            }
            catch { return Enumerable.Empty<string>(); }
        }
    }
}