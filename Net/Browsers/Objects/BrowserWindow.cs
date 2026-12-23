namespace MiMFa.Net.Browsers.Objects
{
    /// <summary>The live JavaScript Window object for one browser.page.</summary>
    public sealed class BrowserWindow : BrowserObject
    {
        internal BrowserWindow(BrowserPage page) : base(page, true) { }
    }
}