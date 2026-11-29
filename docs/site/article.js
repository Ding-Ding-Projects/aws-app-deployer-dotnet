const input = document.querySelector("#articleSearch");
const dialog = document.querySelector("#articleRegex");
const workerUrl = document.body.dataset.worker;
let regexMode = null;
let worker = null;
let timer = null;
let sequence = 0;

function stopWorker() {
  sequence += 1;
  if (timer) clearTimeout(timer);
  timer = null;
  if (worker) worker.terminate();
  worker = null;
}

function runBounded(pattern, flags, texts, callback) {
  stopWorker();
  const runId = sequence;
  if (pattern.length > 256 || texts.some(text => text.length > 5000)) {
    callback({ ok: false, error: "Pattern or article text is over its size limit." });
    return;
  }
  const allowed = new Set(["d", "g", "i", "m", "s", "u", "v", "y"]);
  if ([...flags].some((flag, index) => !allowed.has(flag) || flags.indexOf(flag) !== index)) {
    callback({ ok: false, error: "Use unique JavaScript regular-expression flags." });
    return;
  }
  try { worker = new Worker(workerUrl); }
  catch { callback({ ok: false, error: "A worker is unavailable in this browser." }); return; }
  const current = worker;
  current.onmessage = event => {
    if (runId !== sequence) return;
    if (timer) clearTimeout(timer);
    timer = null;
    current.terminate();
    worker = null;
    callback(event.data);
  };
  current.onerror = () => {
    if (runId !== sequence) return;
    stopWorker();
    callback({ ok: false, error: "The regular-expression worker stopped unexpectedly." });
  };
  timer = setTimeout(() => {
    if (runId !== sequence) return;
    stopWorker();
    callback({ ok: false, error: "Pattern evaluation exceeded the 150 ms time limit." });
  }, 150);
  current.postMessage({ id: runId, pattern, flags, texts });
}

function applySearch() {
  const query = input.value.trim();
  const items = [...document.querySelectorAll("article h1,article h2,article p,article li,article tr")];
  if (!query) {
    stopWorker();
    items.forEach(item => item.classList.remove("hidden-by-search"));
    return;
  }
  if (!regexMode) {
    stopWorker();
    const q = query.toLocaleLowerCase();
    items.forEach(item => item.classList.toggle("hidden-by-search", !item.textContent.toLocaleLowerCase().includes(q)));
    return;
  }
  runBounded(regexMode.pattern, regexMode.flags, items.map(item => item.textContent || ""), result => {
    if (!result.ok) { input.dataset.state = "unsupported"; return; }
    input.dataset.state = "valid";
    items.forEach((item, index) => item.classList.toggle("hidden-by-search", !result.matches[index]));
  });
}

input.addEventListener("input", () => { regexMode = null; input.dataset.state = "plain"; applySearch(); });
document.querySelector("#openArticleRegex").addEventListener("click", () => dialog.showModal());
document.querySelector("#closeArticleRegex").addEventListener("click", () => dialog.close());
document.querySelector("#articleTheme").addEventListener("click", () => {
  document.body.dataset.theme = document.body.dataset.theme === "dark" ? "light" : "dark";
});
document.querySelector("#articleLanguage").addEventListener("change", event => {
  document.body.dataset.language = event.target.value;
  document.documentElement.lang = event.target.value === "yue" ? "zh-Hant" : "en";
});

function previewPattern() {
  const result = document.querySelector("#articleRegexResult");
  runBounded(document.querySelector("#articlePattern").value, document.querySelector("#articleFlags").value,
    [document.querySelector("#articleSample").value], response => {
      result.textContent = response.ok
        ? (response.matches[0] ? "The pattern matches the sample text." : "No match in the sample text.")
        : response.error;
      result.dataset.state = response.ok ? "valid" : "invalid";
    });
}

for (const selector of ["#articlePattern", "#articleFlags", "#articleSample"])
  document.querySelector(selector).addEventListener("input", previewPattern);
document.querySelector("#useArticleRegex").addEventListener("click", () => {
  const pattern = document.querySelector("#articlePattern").value;
  const flags = document.querySelector("#articleFlags").value.replace(/[gy]/g, "");
  runBounded(pattern, flags, [""], response => {
    if (!response.ok) { document.querySelector("#articleRegexResult").textContent = response.error; return; }
    regexMode = { pattern, flags };
    input.value = pattern;
    dialog.close();
    applySearch();
  });
});

document.addEventListener("keydown", event => {
  if (event.key === "/" && !/INPUT|TEXTAREA|SELECT/.test(document.activeElement.tagName)) {
    event.preventDefault();
    input.focus();
  }
  if (event.key === "Escape" && dialog.open) dialog.close();
});
