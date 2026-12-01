// Browser helpers for the web tester build (see Assets/Scripts/Beta/WebBridge.cs).
mergeInto(LibraryManager.library, {
  // Saves live in Application.persistentDataPath, which the browser keeps in IndexedDB.
  // Writes go to memory first; this pushes them to IndexedDB so a closed tab does not lose progress.
  BmmFlushStorage: function () {
    if (typeof FS === 'undefined' || !FS.syncfs) return;
    FS.syncfs(false, function (err) {
      if (err) console.warn('BMM: saving to browser storage failed', err);
    });
  },

  // Returns 1 when a copy was attempted. The async Clipboard API is tried first, then the older execCommand route.
  BmmCopyText: function (textPtr) {
    var text = UTF8ToString(textPtr);
    function legacyCopy() {
      try {
        var area = document.createElement('textarea');
        area.value = text;
        area.setAttribute('readonly', '');
        area.style.position = 'fixed';
        area.style.left = '-9999px';
        document.body.appendChild(area);
        area.select();
        var ok = document.execCommand('copy');
        document.body.removeChild(area);
        return ok;
      } catch (e) {
        return false;
      }
    }
    if (navigator.clipboard && navigator.clipboard.writeText) {
      navigator.clipboard.writeText(text).catch(function () { legacyCopy(); });
      return 1;
    }
    return legacyCopy() ? 1 : 0;
  },

  // Saves text as a file through the browser's normal download prompt.
  BmmDownloadText: function (namePtr, textPtr) {
    var name = UTF8ToString(namePtr);
    var blob = new Blob([UTF8ToString(textPtr)], { type: 'text/plain;charset=utf-8' });
    var url = URL.createObjectURL(blob);
    var link = document.createElement('a');
    link.href = url;
    link.download = name;
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
    setTimeout(function () { URL.revokeObjectURL(url); }, 1000);
  }
});
