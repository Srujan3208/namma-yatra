mergeInto(LibraryManager.library, {
  CG_Initialize: function () {
    if (typeof window === "undefined") return;
    if (window.__nammaCrazySdkPromise) return;
    window.__nammaCrazySdkState = 0;
    window.__nammaCrazyAdState = 0;
    window.__nammaCrazyMuted = false;
    window.__nammaCrazySdkPromise = new Promise(function (resolve, reject) {
      if (window.CrazyGames && window.CrazyGames.SDK) { resolve(); return; }
      var script = document.createElement("script");
      script.src = "https://sdk.crazygames.com/crazygames-sdk-v3.js";
      script.async = true;
      script.onload = resolve;
      script.onerror = function () { reject(new Error("CrazyGames SDK script failed to load")); };
      document.head.appendChild(script);
    }).then(function () {
      return window.CrazyGames.SDK.init();
    }).then(function () {
      window.__nammaCrazySdkState = 1;
      var game = window.CrazyGames.SDK.game;
      var applySettings = function (settings) {
        window.__nammaCrazyMuted = !!(settings && settings.muteAudio);
      };
      applySettings(game.settings);
      if (game.addSettingsChangeListener) game.addSettingsChangeListener(applySettings);
    }).catch(function (error) {
      console.warn("[Namma Yatra] CrazyGames SDK unavailable:", error);
      window.__nammaCrazySdkState = -1;
    });
  },

  CG_GetSdkState: function () {
    return window.__nammaCrazySdkState || 0;
  },

  CG_GetMuted: function () {
    return window.__nammaCrazyMuted ? 1 : 0;
  },

  CG_GetAdState: function () {
    var state = window.__nammaCrazyAdState || 0;
    if (state === 2 || state === 3) window.__nammaCrazyAdState = 0;
    return state;
  },

  CG_GameplayStart: function () {
    if (window.CrazyGames && window.CrazyGames.SDK && window.__nammaCrazySdkState === 1) {
      window.CrazyGames.SDK.game.gameplayStart();
    }
  },

  CG_GameplayStop: function () {
    if (window.CrazyGames && window.CrazyGames.SDK && window.__nammaCrazySdkState === 1) {
      window.CrazyGames.SDK.game.gameplayStop();
    }
  },

  CG_RequestAd: function (typePtr) {
    var type = UTF8ToString(typePtr);
    if (!window.__nammaCrazySdkPromise) {
      window.__nammaCrazyAdState = 3;
      return;
    }
    window.__nammaCrazySdkPromise.then(function () {
      if (!window.CrazyGames || !window.CrazyGames.SDK || window.__nammaCrazySdkState !== 1) {
        window.__nammaCrazyAdState = 3;
        return;
      }
      window.CrazyGames.SDK.ad.requestAd(type, {
        adStarted: function () { window.__nammaCrazyAdState = 1; },
        adError: function (error) {
          console.warn("[Namma Yatra] CrazyGames ad error:", error);
          window.__nammaCrazyAdState = 3;
        },
        adFinished: function () { window.__nammaCrazyAdState = 2; }
      });
    }).catch(function (error) {
      console.warn("[Namma Yatra] CrazyGames ad request failed:", error);
      window.__nammaCrazyAdState = 3;
    });
  },
  CG_RequestLandscape: function () {
    if (typeof window === "undefined" || typeof document === "undefined") return;
    var canvas = document.querySelector("#unity-canvas") || document.querySelector("canvas");
    var requestFullscreen = function () {
      if (document.fullscreenElement || !canvas || !canvas.requestFullscreen) return Promise.resolve();
      return canvas.requestFullscreen().catch(function (error) {
        console.warn("[Namma Yatra] Fullscreen request was denied:", error);
      });
    };
    requestFullscreen().then(function () {
      if (screen.orientation && screen.orientation.lock) {
        return screen.orientation.lock("landscape").catch(function (error) {
          console.warn("[Namma Yatra] Browser did not allow landscape lock; manual rotation remains available:", error);
        });
      }
      console.info("[Namma Yatra] Browser does not expose the Screen Orientation API.");
    });
  },

});
