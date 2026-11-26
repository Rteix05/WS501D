// Pont WebSocket pour les manettes téléphone de OUT! (build WebGL).
// Le C# envoie avec OutPhonesSend et lit les messages reçus en appelant OutPhonesPoll à chaque frame.
mergeInto(LibraryManager.library, {
  OutPhonesConnect: function (urlPtr) {
    var url = UTF8ToString(urlPtr);
    try { if (window.outPhonesWs) window.outPhonesWs.close(); } catch (e) {}
    window.outPhonesQueue = [];
    window.outPhonesOpen = 0;
    try {
      var ws = new WebSocket(url);
      ws.onopen = function () { window.outPhonesOpen = 1; };
      ws.onclose = function () { window.outPhonesOpen = 0; };
      ws.onerror = function () { window.outPhonesOpen = 0; };
      ws.onmessage = function (e) { window.outPhonesQueue.push(e.data); };
      window.outPhonesWs = ws;
    } catch (e) { window.outPhonesOpen = 0; }
  },

  OutPhonesIsOpen: function () {
    return window.outPhonesOpen ? 1 : 0;
  },

  OutPhonesSend: function (msgPtr) {
    var ws = window.outPhonesWs;
    if (ws && ws.readyState === 1) ws.send(UTF8ToString(msgPtr));
  },

  // Renvoie tous les messages reçus depuis le dernier appel, séparés par des retours à la ligne
  OutPhonesPoll: function () {
    var q = window.outPhonesQueue || [];
    var str = q.length ? q.join('\n') : '';
    window.outPhonesQueue = [];
    var size = lengthBytesUTF8(str) + 1;
    var buffer = _malloc(size);
    stringToUTF8(str, buffer, size);
    return buffer;
  }
});
