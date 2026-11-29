const routes = {
  home: "homeTemplate",
  "docs/ecr-publishing": "ecrTemplate",
  "docs/load-balanced-service": "serviceTemplate",
  "docs/managed-deployments": "managedDeploymentsTemplate",
  "docs/aws-authentication": "authTemplate",
  "docs/networking": "networkTemplate",
  "docs/costs-and-lifecycle": "costTemplate",
  "docs/feature-status": "featuresTemplate",
  "wiki/overview": "wikiOverviewTemplate",
  "wiki/image-publishing": "wikiImageTemplate",
  "wiki/service-deployment": "wikiDeployTemplate",
  "wiki/security-and-recovery": "wikiSecurityTemplate"
};

const titles = {
  home: "Task guides",
  "docs/ecr-publishing": "Publish an image",
  "docs/load-balanced-service": "Create a service",
  "docs/managed-deployments": "Review deployments",
  "docs/aws-authentication": "AWS profiles",
  "docs/networking": "Networking",
  "docs/costs-and-lifecycle": "Costs and lifecycle",
  "docs/feature-status": "Feature coverage",
  "wiki/overview": "Wiki: overview",
  "wiki/image-publishing": "Wiki: image publishing",
  "wiki/service-deployment": "Wiki: deployment",
  "wiki/security-and-recovery": "Wiki: security"
};

const root = document.querySelector("#articleRoot");
const search = document.querySelector("#searchInput");
const regexDialog = document.querySelector("#regexDialog");
const storageKey = "aws-app-deployer-docs-progress-v1";
const allowedFlags = new Set(["d", "g", "i", "m", "s", "u", "v", "y"]);
let searchRegex = null;
let activeWorker = null;
let activeTimer = null;
let requestId = 0;

function readProgress() {
  try { return new Set(JSON.parse(localStorage.getItem(storageKey) || "[]")); }
  catch { return new Set(); }
}

function writeProgress(ids) {
  try { localStorage.setItem(storageKey, JSON.stringify([...ids])); }
  catch { document.querySelector("#progressText").textContent = "Reading progress cannot be saved in this browser."; }
}

function stopRegexWorker() {
  requestId += 1;
  if (activeTimer) window.clearTimeout(activeTimer);
  activeTimer = null;
  if (activeWorker) activeWorker.terminate();
  activeWorker = null;
}

function runBoundedRegex(pattern, flags, texts, callback) {
  stopRegexWorker();
  const currentId = requestId;
  if (pattern.length > 256) { callback({ ok: false, error: "Pattern is limited to 256 characters." }); return; }
  if (texts.some(text => text.length > 5000)) { callback({ ok: false, error: "Text is limited to 5,000 characters per item." }); return; }
  if ([...flags].some((flag, index) => !allowedFlags.has(flag) || flags.indexOf(flag) !== index)) {
    callback({ ok: false, error: "Use unique JavaScript regular-expression flags only." });
    return;
  }
  let worker;
  try { worker = new Worker(new URL("regex-worker.js", document.baseURI)); }
  catch { callback({ ok: false, error: "A worker is unavailable in this browser context." }); return; }
  activeWorker = worker;
  worker.onmessage = event => {
    if (currentId !== requestId) return;
    if (activeTimer) window.clearTimeout(activeTimer);
    activeTimer = null;
    worker.terminate();
    activeWorker = null;
    callback(event.data);
  };
  worker.onerror = () => {
    if (currentId !== requestId) return;
    stopRegexWorker();
    callback({ ok: false, error: "The regular-expression worker stopped unexpectedly." });
  };
  activeTimer = window.setTimeout(() => {
    if (currentId !== requestId) return;
    stopRegexWorker();
    callback({ ok: false, error: "Pattern evaluation exceeded the 150 ms time limit." });
  }, 150);
  worker.postMessage({ id: currentId, pattern, flags, texts });
}

function updateProgress() {
  const saved = readProgress();
  for (const toggle of document.querySelectorAll(".read-toggle"))
    toggle.checked = saved.has(toggle.dataset.id);
  const total = 7;
  const done = ["home", "ecr", "service", "managed", "auth", "network", "cost"].filter(id => saved.has(id)).length;
  document.querySelector("#progressText").textContent = `${done} of ${total} guide groups marked read`;
  document.querySelector("#progressBar").style.width = `${Math.min(100, done / total * 100)}%`;
}

function bindReadToggles() {
  for (const toggle of document.querySelectorAll(".read-toggle")) {
    toggle.checked = readProgress().has(toggle.dataset.id);
    toggle.addEventListener("change", () => {
      const ids = readProgress();
      toggle.checked ? ids.add(toggle.dataset.id) : ids.delete(toggle.dataset.id);
      writeProgress(ids);
      updateProgress();
    });
  }
  updateProgress();
}

function updateOnThisPage() {
  const nav = document.querySelector("#onThisPage");
  nav.replaceChildren();
  root.querySelectorAll("article h2").forEach((heading, index) => {
    if (!heading.id) heading.id = `article-section-${index + 1}`;
    const link = document.createElement("a");
    link.href = `#${heading.id}`;
    link.textContent = heading.textContent;
    nav.append(link);
  });
}

function applyPlainSearch(query) {
  const normalized = query.toLocaleLowerCase();
  root.querySelectorAll("section,li,h1,h2,p").forEach(element => {
    element.classList.toggle("hidden-by-search", !element.textContent.toLocaleLowerCase().includes(normalized));
  });
}

function applySearch() {
  const query = search.value.trim();
  if (!query) {
    stopRegexWorker();
    root.querySelectorAll("section,li,h1,h2,p").forEach(element => element.classList.remove("hidden-by-search"));
    return;
  }
  if (!searchRegex) { applyPlainSearch(query); return; }
  const elements = [...root.querySelectorAll("section,li,h1,h2,p")];
  runBoundedRegex(searchRegex.pattern, searchRegex.flags, elements.map(element => element.textContent || ""), result => {
    if (!result.ok) {
      search.dataset.state = "unsupported";
      return;
    }
    search.dataset.state = "valid";
    elements.forEach((element, index) => element.classList.toggle("hidden-by-search", !result.matches[index]));
  });
}

function applyLanguage() {
  const mode = document.querySelector("#languageSelect").value;
  document.body.dataset.language = mode;
  document.querySelectorAll("[data-en][data-yue]").forEach(element => {
    element.textContent = mode === "yue" ? element.dataset.yue : element.dataset.en;
  });
  document.documentElement.lang = mode === "yue" ? "zh-Hant" : "en";
}

function render() {
  stopRegexWorker();
  const key = (location.hash || "#home").slice(1);
  const id = routes[key] ? key : "home";
  root.replaceChildren(document.getElementById(routes[id]).content.cloneNode(true));
  document.querySelector("#breadcrumbCurrent").textContent = titles[id];
  document.querySelectorAll(".nav-link").forEach(link => link.classList.toggle("active", link.hash === `#${id}`));
  applyLanguage();
  bindReadToggles();
  updateOnThisPage();
  applySearch();
}

function validateRegexPreview() {
  const pattern = document.querySelector("#regexPattern").value;
  const flags = document.querySelector("#regexFlags").value;
  const sample = document.querySelector("#regexSample").value;
  const result = document.querySelector("#regexResult");
  runBoundedRegex(pattern, flags, [sample], response => {
    result.textContent = response.ok
      ? (response.matches[0] ? "The pattern matches the sample text." : "No match in the sample text.")
      : response.error;
    result.dataset.state = response.ok ? "valid" : "invalid";
  });
}

search.addEventListener("input", () => { searchRegex = null; search.dataset.state = "plain"; applySearch(); });
document.querySelector("#languageSelect").addEventListener("change", applyLanguage);
document.querySelector("#themeToggle").addEventListener("click", () => {
  document.body.dataset.theme = document.body.dataset.theme === "dark" ? "light" : "dark";
  try { localStorage.setItem("aws-app-deployer-theme", document.body.dataset.theme); } catch { /* Theme still changes for this page view. */ }
});
document.querySelector("#resetProgress").addEventListener("click", () => {
  try { localStorage.removeItem(storageKey); } catch { /* The current view remains usable. */ }
  render();
});
document.querySelector("#regexOpen").addEventListener("click", () => regexDialog.showModal());
document.querySelector("#closeRegex").addEventListener("click", () => regexDialog.close());
for (const selector of ["#regexPattern", "#regexFlags", "#regexSample"])
  document.querySelector(selector).addEventListener("input", validateRegexPreview);
document.querySelector("#applyRegex").addEventListener("click", () => {
  const pattern = document.querySelector("#regexPattern").value;
  const flags = document.querySelector("#regexFlags").value;
  runBoundedRegex(pattern, flags, [""], result => {
    if (!result.ok) { document.querySelector("#regexResult").textContent = result.error; return; }
    search.value = pattern;
    searchRegex = { pattern, flags: flags.replace(/[gy]/g, "") };
    regexDialog.close();
    applySearch();
  });
});
document.addEventListener("keydown", event => {
  if (event.key === "/" && !event.ctrlKey && !event.metaKey && !/INPUT|TEXTAREA|SELECT/.test(document.activeElement.tagName)) {
    event.preventDefault();
    search.focus();
  }
  if (event.key === "Escape" && regexDialog.open) regexDialog.close();
});
window.addEventListener("hashchange", render);
try { const theme = localStorage.getItem("aws-app-deployer-theme"); if (theme) document.body.dataset.theme = theme; } catch { /* Default theme remains available. */ }
render();
