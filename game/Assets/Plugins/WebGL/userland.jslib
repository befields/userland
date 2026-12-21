// Small browser bridge for the web build: local storage, page flags, pixel ratio, reduced motion,
// and a read-only state object (window.userland) that the headless tests read. No network.
mergeInto(LibraryManager.library, {
  UL_StoreGet: function (k) {
    var v = null; try { v = window.localStorage.getItem(UTF8ToString(k)); } catch (e) {}
    if (v === null) return 0;
    var n = lengthBytesUTF8(v) + 1, p = _malloc(n); stringToUTF8(v, p, n); return p;
  },
  UL_StoreSet: function (k, v) { try { window.localStorage.setItem(UTF8ToString(k), UTF8ToString(v)); return 1; } catch (e) { return 0; } },
  UL_StoreDel: function (k) { try { window.localStorage.removeItem(UTF8ToString(k)); } catch (e) {} },
  UL_Query: function () { var v = String(window.location.search || ''); var n = lengthBytesUTF8(v) + 1, p = _malloc(n); stringToUTF8(v, p, n); return p; },
  UL_Dpr: function () { return Math.min(window.devicePixelRatio || 1, 2); },
  UL_CssW: function () { return window.innerWidth || 0; },
  UL_CssH: function () { return window.innerHeight || 0; },
  UL_ReducedMotion: function () { try { return window.matchMedia('(prefers-reduced-motion: reduce)').matches ? 1 : 0; } catch (e) { return 0; } },
  UL_HasTouch: function () { return (('ontouchstart' in window) || (navigator.maxTouchPoints > 0)) ? 1 : 0; },
  UL_Publish: function (s) { try { window.userland = JSON.parse(UTF8ToString(s)); } catch (e) {} },
  UL_SetTheme: function (light) { document.body.classList.toggle('light', !!light); },
  UL_Webdriver: function () { return navigator.webdriver ? 1 : 0; },
  UL_Free: function (p) { _free(p); },
});
