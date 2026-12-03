(() => {
  "use strict";
  const $ = (id) => document.getElementById(id);
  const STORAGE_KEY = "privateClientCompanionSettingsV1";
  const DEFAULTS = { aura: false, crosshair: false, fov: 70, themeIndex: 0 };
  const THEMES = ["기본", "선명", "따뜻함", "차가움"];
  let settings = { ...DEFAULTS };
  let deferredInstallPrompt = null;
  let toastTimer = null;

  function load() {
    try {
      const saved = JSON.parse(localStorage.getItem(STORAGE_KEY) || "null");
      if (saved && typeof saved === "object") {
        settings = {
          aura: saved.aura === true,
          crosshair: saved.crosshair === true,
          fov: Math.max(60, Math.min(100, Number(saved.fov) || DEFAULTS.fov)),
          themeIndex: Math.max(0, Math.min(3, Math.floor(Number(saved.themeIndex) || 0)))
        };
      }
    } catch (_) {
      settings = { ...DEFAULTS };
    }
  }
  function save() {
    try {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(settings));
    } catch (_) {
      toast("브라우저 저장 공간에 접근할 수 없어요.");
    }
    render();
  }
  function toast(message) {
    const el = $("toast");
    el.textContent = message;
    el.classList.add("show");
    clearTimeout(toastTimer);
    toastTimer = setTimeout(() => el.classList.remove("show"), 1700);
  }
  function configLua() {
    return [
      "local DEFAULT_CONFIG = {",
      "    aura = " + (settings.aura ? "true" : "false") + ",",
      "    crosshair = " + (settings.crosshair ? "true" : "false") + ",",
      "    fov = " + settings.fov + ",",
      "    themeIndex = " + (settings.themeIndex + 1) + ",",
      "}",
      "",
      "-- Private Client Panel의 state 초기값에 적용하세요."
    ].join("\n");
  }
  function render() {
    $("auraToggle").checked = settings.aura;
    $("crosshairToggle").checked = settings.crosshair;
    $("fovRange").value = String(settings.fov);
    $("fovValue").textContent = settings.fov + "°";
    $("summaryAura").textContent = settings.aura ? "켜짐" : "꺼짐";
    $("summaryCrosshair").textContent = settings.crosshair ? "켜짐" : "꺼짐";
    $("summaryFov").textContent = settings.fov + "°";
    $("summaryTheme").textContent = THEMES[settings.themeIndex];
    document.querySelectorAll(".theme-option").forEach((button) => {
      button.classList.toggle("selected", Number(button.dataset.theme) === settings.themeIndex);
    });
    $("previewAvatar").classList.toggle("aura", settings.aura);
    $("previewCrosshair").style.display = settings.crosshair ? "block" : "none";
    const filters = [
      "none",
      "saturate(1.3) contrast(1.08)",
      "sepia(.24) saturate(1.08)",
      "saturate(.82) hue-rotate(8deg) contrast(1.05)"
    ];
    $("previewWorld").style.filter = filters[settings.themeIndex];
    $("luaOutput").textContent = configLua();
  }
  function setView(name) {
    document.querySelectorAll(".view").forEach((view) => {
      view.classList.toggle("active", view.id === "view-" + name);
    });
    document.querySelectorAll(".nav-item").forEach((button) => {
      button.classList.toggle("active", button.dataset.view === name);
    });
    const titles = { dashboard: "대시보드", settings: "개인 설정", install: "게임에 적용하기" };
    $("pageTitle").textContent = titles[name] || "대시보드";
    if (name === "install") render();
  }
  document.querySelectorAll("[data-view]").forEach((button) => {
    button.addEventListener("click", () => setView(button.dataset.view));
  });
  document.querySelectorAll("[data-go]").forEach((button) => {
    button.addEventListener("click", () => setView(button.dataset.go));
  });
  $("auraToggle").addEventListener("change", (event) => {
    settings.aura = event.target.checked;
    save();
  });
  $("crosshairToggle").addEventListener("change", (event) => {
    settings.crosshair = event.target.checked;
    save();
  });
  $("fovRange").addEventListener("input", (event) => {
    settings.fov = Number(event.target.value);
    render();
    try { localStorage.setItem(STORAGE_KEY, JSON.stringify(settings)); } catch (_) {}
  });
  document.querySelectorAll(".theme-option").forEach((button) => {
    button.addEventListener("click", () => {
      settings.themeIndex = Number(button.dataset.theme);
      save();
    });
  });
  $("resetButton").addEventListener("click", () => {
    settings = { ...DEFAULTS };
    save();
    toast("기본 설정으로 초기화했어요.");
  });
  $("copyButton").addEventListener("click", async () => {
    const text = configLua();
    try {
      await navigator.clipboard.writeText(text);
      toast("Luau 설정 코드를 복사했어요.");
      $("copyHint").textContent = "복사 완료! Roblox LocalScript의 DEFAULT_CONFIG 부분에 붙여넣으세요.";
    } catch (_) {
      const range = document.createRange();
      range.selectNodeContents($("luaOutput"));
      const selection = window.getSelection();
      selection.removeAllRanges();
      selection.addRange(range);
      $("copyHint").textContent = "자동 복사에 실패했어요. 위 코드를 선택했으니 Ctrl+C를 눌러 복사하세요.";
    }
  });
  $("downloadButton").addEventListener("click", () => {
    const blob = new Blob([configLua() + "\n"], { type: "text/plain;charset=utf-8" });
    const url = URL.createObjectURL(blob);
    const anchor = document.createElement("a");
    anchor.href = url;
    anchor.download = "private-client-config.lua";
    anchor.click();
    URL.revokeObjectURL(url);
    toast("설정 파일을 다운로드했어요.");
  });
  window.addEventListener("beforeinstallprompt", (event) => {
    event.preventDefault();
    deferredInstallPrompt = event;
    $("installButton").hidden = false;
  });
  $("installButton").addEventListener("click", async () => {
    if (!deferredInstallPrompt) {
      toast("Edge 메뉴에서 앱 → 이 사이트를 앱으로 설치를 선택하세요.");
      return;
    }
    deferredInstallPrompt.prompt();
    await deferredInstallPrompt.userChoice;
    deferredInstallPrompt = null;
    $("installButton").hidden = true;
  });
  window.addEventListener("appinstalled", () => {
    $("installButton").hidden = true;
    toast("앱 설치가 완료됐어요!");
  });
  if ("serviceWorker" in navigator && location.protocol.startsWith("http")) {
    window.addEventListener("load", () => {
      navigator.serviceWorker.register("./sw.js").catch(() => {});
    });
  }
  load();
  render();
})();