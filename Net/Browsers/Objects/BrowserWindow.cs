namespace MiMFa.Net.Browsers.Objects
{
    /// <summary>A live JavaScript Window object for a page or one of its child frames.</summary>
    public sealed class BrowserWindow : BrowserObject
    {
        /// <summary>The child-frame index, or -1 for the page's top-level window.</summary>
        public int Index { get; }

        internal BrowserWindow(BrowserPage page) : base(page, true)
        {
            Index = -1;
        }

        internal BrowserWindow(BrowserPage page, int index)
            : base(page, "window.frames[" + index.ToString(System.Globalization.CultureInfo.InvariantCulture) + "]", true)
        {
            Index = index;
        }
    }
}