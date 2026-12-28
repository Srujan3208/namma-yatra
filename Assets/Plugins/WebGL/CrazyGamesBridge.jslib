mergeInto(LibraryManager.library, {
  CG_Initialize: function (gameObjectPtr) {
    var gameObject = UTF8ToString(gameObjectPtr);
    if (typeof window === "undefined") return;
    window.__nammaCrazyGameObject = gameObject;
    if (window.__nammaCrazySdkPromise) return;

    window.__nammaCrazySdkPromise = new Promise(function (resolve, reject) {
      if (window.CrazyGames && window.CrazyGames.SDK) {
        resolve();
        return;
      }
      var script = document.createElement("script");
      script.src = "https://sdk.crazygames.com/crazygames-sdk-v3.js";
      script.async = true;
      script.onload = resolve;
      script.onerror = function () { reject(new Error("CrazyGames SDK script failed to load")); };
      document.head.appendChild(script);
    }).then(function () {
      return window.CrazyGames.SDK.init();
    }).then(function () {
      window.__nammaCrazySdkReady = true;
      if (window.unityInstance) {
        window.unityInstance.SendMessage(window.__nammaCrazyGameObject, "OnCrazyGamesReady", "ready");
      }
    }).catch(function (error) {
      console.warn("[Namma Yatra] CrazyGames SDK unavailable:", error);
      if (window.unityInstance) {
        window.unityInstance.SendMessage(window.__nammaCrazyGameObject, "OnCrazyGamesReady", "unavailable");
      }
    });
  },

  CG_GameplayStart: function () {
    if (window.CrazyGames && window.CrazyGames.SDK && window.__nammaCrazySdkReady) {
      window.CrazyGames.SDK.game.gameplayStart();
    }
  },

  CG_GameplayStop: function () {
    if (window.CrazyGames && window.CrazyGames.SDK && window.__nammaCrazySdkReady) {
      window.CrazyGames.SDK.game.gameplayStop();
    }
  },

  CG_RequestAd: function (typePtr) {
    var type = UTF8ToString(typePtr);
    var gameObject = window.__nammaCrazyGameObject;
    var send = function (method, value) {
      if (window.unityInstance && gameObject) {
        window.unityInstance.SendMessage(gameObject, method, value || "");
      }
    };
    if (!window.__nammaCrazySdkPromise) {
      send("OnCrazyAdError", "SDK_NOT_INITIALIZED");
      return;
    }
    window.__nammaCrazySdkPromise.then(function () {
      if (!window.CrazyGames || !window.CrazyGames.SDK || !window.__nammaCrazySdkReady) {
        send("OnCrazyAdError", "SDK_UNAVAILABLE");
        return;
      }
      window.CrazyGames.SDK.ad.requestAd(type, {
        adStarted: function () { send("OnCrazyAdStarted", type); },
        adError: function (error) {
          var message = error && (error.code || error.message) ? (error.code || error.message) : "AD_ERROR";
          send("OnCrazyAdError", String(message));
        },
        adFinished: function () { send("OnCrazyAdFinished", type); }
      });
    }).catch(function (error) {
      send("OnCrazyAdError", String(error && error.message ? error.message : error));
    });
  }
});
