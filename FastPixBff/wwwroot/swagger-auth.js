(function () {
  const tokenKey = "swagger_auth_token";

  function ensureInterceptor() {
    if (!window.ui || !window.ui.getConfigs) return;
    const cfg = window.ui.getConfigs();
    const original = cfg.requestInterceptor;

    cfg.requestInterceptor = function (req) {
      const token = localStorage.getItem(tokenKey);
      if (token) {
        req.headers = req.headers || {};
        req.headers.Authorization = token.startsWith("Bearer ")
          ? token
          : `Bearer ${token}`;
      }
      return original ? original(req) : req;
    };
  }

  function buildTokenInput() {
    const wrapper = document.createElement("div");
    wrapper.className = "swagger-auth-input";
    wrapper.style.display = "flex";
    wrapper.style.alignItems = "center";
    wrapper.style.gap = "8px";
    wrapper.style.marginLeft = "12px";

    const input = document.createElement("input");
    input.type = "text";
    input.placeholder = "Bearer token";
    input.value = localStorage.getItem(tokenKey) || "";
    input.style.padding = "6px 8px";
    input.style.minWidth = "260px";

    const button = document.createElement("button");
    button.type = "button";
    button.textContent = "Set Token";
    button.style.padding = "6px 10px";

    button.addEventListener("click", function () {
      const value = input.value.trim();
      if (value) {
        localStorage.setItem(tokenKey, value);
      } else {
        localStorage.removeItem(tokenKey);
      }
      ensureInterceptor();
    });

    wrapper.appendChild(input);
    wrapper.appendChild(button);
    return wrapper;
  }

  function addTokenInput() {
    if (document.querySelector(".swagger-auth-input")) return;

    const topbar = document.querySelector(".topbar-wrapper") || document.querySelector(".topbar");
    const wrapper = buildTokenInput();

    if (topbar) {
      topbar.appendChild(wrapper);
      return;
    }

    // Fallback: fixa no topo se o layout nao tiver topbar
    wrapper.style.position = "fixed";
    wrapper.style.top = "12px";
    wrapper.style.right = "12px";
    wrapper.style.zIndex = "9999";
    wrapper.style.background = "#fff";
    wrapper.style.border = "1px solid #ddd";
    wrapper.style.padding = "6px";
    document.body.appendChild(wrapper);
  }

  function init() {
    ensureInterceptor();
    addTokenInput();
  }

  function waitForUi() {
    const max = 20;
    let count = 0;
    const timer = setInterval(function () {
      count += 1;
      init();
      if (document.querySelector(".swagger-auth-input") || count >= max) {
        clearInterval(timer);
      }
    }, 500);
  }

  if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", waitForUi);
  } else {
    waitForUi();
  }
})();
