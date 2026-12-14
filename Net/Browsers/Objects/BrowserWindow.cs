namespace MiMFa.Net.Browsers.Objects
{
    /// <summary>The live JavaScript Window object for one browser tab.</summary>
    public sealed class BrowserWindow : BrowserObject
    {
        internal BrowserWindow(BrowserTab tab) : base(tab, true) { }
    }
}