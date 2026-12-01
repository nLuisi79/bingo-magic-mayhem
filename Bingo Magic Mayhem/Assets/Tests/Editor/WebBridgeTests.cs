using NUnit.Framework;
using UnityEngine;

// Web tester build helpers fall back to normal Unity behaviour outside a browser (Assets/Scripts/Beta/WebBridge.cs).
public sealed class WebBridgeTests
{
    [Test]
    public void OutsideABrowserCopyUsesUnitysClipboard()
    {
        string previous = GUIUtility.systemCopyBuffer;
        try
        {
            Assert.IsFalse(WebBridge.IsWeb);
            Assert.IsTrue(WebBridge.CopyToClipboard("bmm report"));
            Assert.AreEqual("bmm report", GUIUtility.systemCopyBuffer);
        }
        finally
        {
            GUIUtility.systemCopyBuffer = previous;
        }
    }

    [Test]
    public void OutsideABrowserDownloadIsNotOffered()
    {
        Assert.IsFalse(WebBridge.DownloadText("report.txt", "text"));
    }

    [Test]
    public void StorageFlushIsSafeOutsideABrowser()
    {
        WebBridge.MarkStorageDirty();
        Assert.DoesNotThrow(() => WebBridge.FlushIfDirty(force: true));
        Assert.DoesNotThrow(() => WebBridge.FlushIfDirty());
    }
}
