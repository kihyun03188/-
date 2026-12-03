(() => {
  "use strict";
  const $ = (id) => document.getElementById(id);
  const editor = $("code");
  const runner = $("runner");
  const output = $("output");
  const status = $("status");
  const runButton = $("run");
  const stopButton = $("stop");
  const examples = {
    hello: 'console.log("Hello, Script Lab!");\nconsole.info("나만의 JavaScript 실험실입니다.");',
    math: 'const radius = 5;\nconst area = Math.PI * radius ** 2;\nconsole.log("원의 넓이:", area.toFixed(2));',
    loop: 'for (let i = 1; i <= 5; i++) {\n  console.log("반복", i);\n}',
    array: 'const games = ["체스", "테트리스", "스네이크"];\nconst profile = { nickname: "Player", level: 5 };\nconsole.log(games);\nconsole.log(profile);',
    async: 'console.log("시작!");\nawait new Promise(resolve => setTimeout(resolve, 500));\nconsole.log("0.5초 뒤에 실행됐어요.");'
  };
  let ready = false;
  let queued = null;
  let activeRunId = null;
  let lineCount = 0;

  function setStatus(text, kind = "idle") {
    status.textContent = text;
    status.className = "status " + kind;
  }
  function addLine(text, kind = "log") {
    const placeholder = output.querySelector(".placeholder");
    if (placeholder) placeholder.remove();
    const line = document.createElement("div");
    line.className = "log-line " + kind;
    line.textContent = text;
    output.appendChild(line);
    lineCount++;
    while (output.children.length > 200) output.removeChild(output.firstChild);
    output.scrollTop = output.scrollHeight;
  }
  function clearOutput() {
    output.textContent = "";
    const placeholder = document.createElement("div");
    placeholder.className = "placeholder";
    placeholder.textContent = "실행 결과가 여기에 표시됩니다.";
    output.appendChild(placeholder);
    lineCount = 0;
  }
  function updateCount() {
    $("charCount").textContent = editor.value.length.toLocaleString("ko-KR") + " 글자";
  }
  function setBusy(busy) {
    runButton.disabled = busy;
    stopButton.disabled = !busy;
  }
  function pingRunner() {
    if (runner.contentWindow) runner.contentWindow.postMessage({ type: "ping" }, "*");
  }
  function sendRun(run) {
    if (!ready) {
      queued = run;
      setStatus("실행기 연결 중", "running");
      pingRunner();
      return;
    }
    runner.contentWindow.postMessage({ type: "run", code: run.code, runId: run.id }, "*");
  }

  runner.addEventListener("load", () => {
    ready = false;
    pingRunner();
  });
  window.addEventListener("message", (event) => {
    if (event.source !== runner.contentWindow || !event.data || typeof event.data !== "object") return;
    const data = event.data;
    if (data.type === "ready") {
      ready = true;
      if (queued) {
        const run = queued;
        queued = null;
        sendRun(run);
      } else {
        setStatus("대기 중", "idle");
      }
      return;
    }
    if (!activeRunId || data.runId !== activeRunId) return;
    if (data.type === "log") {
      addLine(data.text || "", data.level || "log");
    } else if (data.type === "done") {
      addLine("✓ 실행 완료", "system");
      setStatus("완료", "done");
      setBusy(false);
      activeRunId = null;
    } else if (data.type === "error") {
      addLine(data.message || "실행 중 오류가 발생했습니다.", "error");
      setStatus("오류", "error");
      setBusy(false);
      activeRunId = null;
    } else if (data.type === "timeout") {
      addLine("실행 시간이 2.5초를 초과하여 중지했습니다.", "warn");
      setStatus("시간 초과", "error");
      setBusy(false);
      activeRunId = null;
    } else if (data.type === "stopped") {
      addLine("실행을 중지했습니다.", "warn");
      setStatus("중지됨", "idle");
      setBusy(false);
      activeRunId = null;
    }
  });

  function runCode() {
    const code = editor.value.trim();
    if (!code) {
      clearOutput();
      addLine("실행할 JavaScript 코드를 입력하세요.", "warn");
      return;
    }
    if (activeRunId) runner.contentWindow.postMessage({ type: "stop", runId: activeRunId }, "*");
    activeRunId = Date.now().toString(36) + "-" + Math.random().toString(36).slice(2, 8);
    clearOutput();
    addLine("▶ 코드 실행을 시작합니다.", "system");
    setStatus("실행 중", "running");
    setBusy(true);
    sendRun({ id: activeRunId, code });
  }

  runButton.addEventListener("click", runCode);
  stopButton.addEventListener("click", () => {
    if (!activeRunId) return;
    runner.contentWindow.postMessage({ type: "stop", runId: activeRunId }, "*");
  });
  $("clear").addEventListener("click", clearOutput);
  editor.addEventListener("input", updateCount);
  editor.addEventListener("keydown", (event) => {
    if ((event.ctrlKey || event.metaKey) && event.key === "Enter") {
      event.preventDefault();
      runCode();
    }
    if (event.key === "Tab") {
      event.preventDefault();
      const start = editor.selectionStart;
      const end = editor.selectionEnd;
      editor.setRangeText("  ", start, end, "end");
      updateCount();
    }
  });
  $("examples").addEventListener("change", (event) => {
    const code = examples[event.target.value];
    if (code !== undefined) {
      editor.value = code;
      updateCount();
      editor.focus();
    }
    event.target.value = "";
  });

  clearOutput();
  updateCount();
  pingRunner();
  window.setTimeout(pingRunner, 200);
})();
