namespace MiMFa.Net.Browsers.Objects
{
    /// <summary>A live JavaScript Window object for a page or one of its child frames.</summary>
    public sealed class BrowserWindow : BrowserObject
    {
        /// <summary>The child-frame index, or -1 for the page's top-level window.</summary>
        public int Index { get; }

        private string Expression => Index < 0
            ? "window"
            : "window.frames[" + Index.ToString(System.Globalization.CultureInfo.InvariantCulture) + "]";

        public object Name => Page.Execute(Expression + ".name");
        public object Url => Page.Execute("(function(w){try{return w.location.href}catch(e){return null}})(" + Expression + ")");
        public object Title => Page.Execute("(function(w){try{return w.document.title}catch(e){return null}})(" + Expression + ")");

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