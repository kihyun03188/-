(() => {
  "use strict";
  let worker = null;
  let workerUrl = null;
  let timeoutId = null;
  let currentRunId = null;

  function send(message) {
    parent.postMessage(message, "*");
  }
  function stopWorker(notify = true) {
    if (timeoutId !== null) {
      clearTimeout(timeoutId);
      timeoutId = null;
    }
    if (worker) {
      worker.terminate();
      worker = null;
    }
    if (workerUrl) {
      URL.revokeObjectURL(workerUrl);
      workerUrl = null;
    }
    const stoppedId = currentRunId;
    currentRunId = null;
    if (notify && stoppedId) send({ type: "stopped", runId: stoppedId });
  }

  function runCode(code, runId) {
    stopWorker(false);
    currentRunId = runId;

    // User code runs in a dedicated Worker, not in the extension popup or any website.
    // The sandbox page CSP blocks network connections; the worker has no DOM or extension APIs.
    const workerSource = [
      '"use strict";',
      'const __runId = ' + JSON.stringify(runId) + ';',
      'const __send = self.postMessage.bind(self);',
      'const __format = (value) => {',
      '  if (typeof value === "string") return value;',
      '  if (typeof value === "undefined") return "undefined";',
      '  try { const result = JSON.stringify(value, (_, v) => typeof v === "bigint" ? v.toString() + "n" : v, 2); return result === undefined ? String(value) : result; }',
      '  catch (_) { return String(value); }',
      '};',
      'const __emit = (level, args) => __send({ type: "log", runId: __runId, level, text: Array.from(args).map(__format).join(" ") });',
      'globalThis.console = {',
      '  log: (...args) => __emit("log", args),',
      '  info: (...args) => __emit("info", args),',
      '  warn: (...args) => __emit("warn", args),',
      '  error: (...args) => __emit("error", args),',
      '  debug: (...args) => __emit("info", args)',
      '};',
      '(async () => {',
      '  try {',
      code,
      '    __send({ type: "done", runId: __runId });',
      '  } catch (error) {',
      '    __send({ type: "error", runId: __runId, message: String(error && (error.stack || error.message) || error) });',
      '  }',
      '})();'
    ].join("\n");

    try {
      const blob = new Blob([workerSource], { type: "text/javascript" });
      workerUrl = URL.createObjectURL(blob);
      worker = new Worker(workerUrl);
    } catch (error) {
      currentRunId = null;
      send({ type: "error", runId, message: "Worker를 시작할 수 없습니다: " + String(error) });
      return;
    }

    worker.onmessage = (event) => {
      const data = event.data || {};
      if (data.runId !== currentRunId) return;
      send(data);
      if (data.type === "done" || data.type === "error") stopWorker(false);
    };
    worker.onerror = (event) => {
      if (runId !== currentRunId) return;
      send({ type: "error", runId, message: event.message || "JavaScript 구문 오류가 발생했습니다." });
      stopWorker(false);
    };
    timeoutId = setTimeout(() => {
      if (runId !== currentRunId) return;
      stopWorker(false);
      send({ type: "timeout", runId });
    }, 2500);
  }

  window.addEventListener("message", (event) => {
    if (event.source !== parent || !event.data || typeof event.data !== "object") return;
    const data = event.data;
    if (data.type === "ping") {
      send({ type: "ready" });
    } else if (data.type === "run" && typeof data.code === "string" && typeof data.runId === "string") {
      runCode(data.code, data.runId);
    } else if (data.type === "stop" && data.runId === currentRunId) {
      stopWorker(true);
    }
  });
  send({ type: "ready" });
})();
