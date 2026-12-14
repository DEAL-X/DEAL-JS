using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MiMFa.Net.Browsers.Objects
{
    public sealed class BrowserScreen : BrowserRemote
    {

        public long Width => GetWidth();
        public long Height => GetHeight();
        public long AvailWidth => GetAvailableWidth();
        public long AvailHeight => GetAvailableHeight();
        public int ColorDepth => GetColorDepth();
        public int PixelDepth => GetPixelDepth();

        internal BrowserScreen(BrowserTab tab) : base(tab) { }

        public long GetWidth() => GetWidthAsync().GetAwaiter().GetResult();
        public Task<long> GetWidthAsync() => ExecuteAsync<long>("screen.width");
        public long GetHeight() => GetHeightAsync().GetAwaiter().GetResult();
        public Task<long> GetHeightAsync() => ExecuteAsync<long>("screen.height");
        public long GetAvailableWidth() => GetAvailableWidthAsync().GetAwaiter().GetResult();
        public Task<long> GetAvailableWidthAsync() => ExecuteAsync<long>("screen.availWidth");
        public long GetAvailableHeight() => GetAvailableHeightAsync().GetAwaiter().GetResult();
        public Task<long> GetAvailableHeightAsync() => ExecuteAsync<long>("screen.availHeight");
        public int GetColorDepth() => GetColorDepthAsync().GetAwaiter().GetResult();
        public Task<int> GetColorDepthAsync() => ExecuteAsync<int>("screen.colorDepth");
        public int GetPixelDepth() => GetPixelDepthAsync().GetAwaiter().GetResult();
        public Task<int> GetPixelDepthAsync() => ExecuteAsync<int>("screen.pixelDepth");
    }
}
