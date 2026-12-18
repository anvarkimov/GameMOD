"use strict";

// ---------- Алоқа (C# ↔ JS) ----------
const host = window.chrome && window.chrome.webview;
const send = (msg) => host && host.postMessage(msg);

const $ = (id) => document.getElementById(id);
const fmt = (v, d = 0) => (v == null ? "—" : Number(v).toFixed(d));

// ---------- Тиллар ----------
const I18N = {
  uz: {
    settings: "Созламалар", language: "Тил", theme: "Тема",
    gpuPicture: "Видеокарта расми", fanCountLabel: "Чизмадаги кулерлар сони", photoClear: "Расмни олиб ташлаш",
    updates: "Янгиланишлар", autoUpdate: "Янги версияни ўзи текширсин", checkNow: "Ҳозир текшириш",
    version: (v) => `Ўрнатилган версия: ${v}`,
    upChecking: "Текширилмоқда…", upToDate: (tm) => `Сизда энг янги версия${tm ? ` (текширилди ${tm})` : ""}`,
    upAvailable: (v) => `Янги версия мавжуд: ${v}`, upDownloading: (p) => `Юкланмоқда… ${p}%`,
    upReady: "Ўрнатилмоқда, дастур қайта очилади…", upError: (e) => `Текшириб бўлмади: ${e}`,
    install: (v) => `${v} ни ўрнатиш`, pill: (v) => `Янгиланиш ${v}`,
    subtitle: "кулерлар ва андервольт бошқаруви",
    themeRed: "Қизил", themeCyan: "Неон кўк", themeGreen: "Яшил", themePurple: "Бинафша", themeOrange: "Тўқ сариқ",
    autostart: "Windows билан ишга тушсин", autostartHint: "Windows'га киргандан кейин трейда ўзи ишга тушади",
    on: "ЁҚИҚ", off: "ЎЧИҚ",
    gmOn: (n) => `Барча ${n} та кулер 100% да айланяпти`, gmOff: "Ўчиқ — кулерлар сиз танлаган режимда",
    gpu: "Видеокарта", photo: "📷 Расм", photoSet: "Видеокартангиз расмини қўйиш", photoChange: "Бошқа расм қўйиш",
    clock: "Частота", load: "Юклама", temp: "Ҳарорат", memory: "Хотира", power: "Қувват",
    fan: "Кулер", zeroRpm: "кам юкламада тўхтаб туради (0 RPM режим)",
    caseFans: "Корпус кулерлари", caseSub: "она плата кулерлари, процессор кулери ҳам", noFans: "Кулер датчиклари топилмади",
    auto: "Авто", automatic: "Автоматик", fixed: "доимий",
    undervolt: "Андервольт", uvSub: "Рақамни ўзгартирсангиз, 1 сониядан кейин ўзи қўлланади",
    offset: "Частота силжиши", maxClock: "Максимал частота",
    uvPending: "Ўзгарди — 1 сониядан кейин қўлланади…",
    uvApplied: (o, m) => `Қўлланди: драйверда ${o} MHz, макс ${m} MHz`,
    uvOff: "Ўчиқ — видеокарта стандарт режимда",
    uvNewGpu: "Янги видеокарта топилди — андервольт ўчирилди. Аввалги карта созламаси унга қўлланмайди: бу карта учун қийматларни қайтадан танланг.",
    uvError: (e) => `Қўйиб бўлмади: ${e}`, uvNoDriver: (e) => `NVIDIA драйвери топилмади: ${e}`,
    footer: "✕ ойнани трейга яширади. Трейдан «Чиқиш» қилинганда кулерлар автоматик режимга қайтади, андервольт эса қолади.",
  },
  ru: {
    settings: "Настройки", language: "Язык", theme: "Тема",
    gpuPicture: "Изображение видеокарты", fanCountLabel: "Количество вентиляторов на рисунке", photoClear: "Убрать фото",
    updates: "Обновления", autoUpdate: "Проверять новые версии автоматически", checkNow: "Проверить сейчас",
    version: (v) => `Установленная версия: ${v}`,
    upChecking: "Проверка…", upToDate: (tm) => `У вас последняя версия${tm ? ` (проверено в ${tm})` : ""}`,
    upAvailable: (v) => `Доступна новая версия: ${v}`, upDownloading: (p) => `Загрузка… ${p}%`,
    upReady: "Установка, программа перезапустится…", upError: (e) => `Не удалось проверить: ${e}`,
    install: (v) => `Установить ${v}`, pill: (v) => `Обновление ${v}`,
    subtitle: "управление вентиляторами и андервольтом",
    themeRed: "Красная", themeCyan: "Неон-голубая", themeGreen: "Зелёная", themePurple: "Фиолетовая", themeOrange: "Оранжевая",
    autostart: "Запускать вместе с Windows", autostartHint: "После входа в Windows программа запустится в трее",
    on: "ВКЛ", off: "ВЫКЛ",
    gmOn: (n) => `Все ${n} вентиляторов крутятся на 100%`, gmOff: "Выключен — вентиляторы в выбранном вами режиме",
    gpu: "Видеокарта", photo: "📷 Фото", photoSet: "Поставить фото вашей видеокарты", photoChange: "Поставить другое фото",
    clock: "Частота", load: "Нагрузка", temp: "Темп.", memory: "Память", power: "Мощность",
    fan: "Вентилятор", zeroRpm: "при низкой нагрузке останавливается (режим 0 RPM)",
    caseFans: "Вентиляторы корпуса", caseSub: "вентиляторы материнской платы, включая кулер процессора", noFans: "Датчики вентиляторов не найдены",
    auto: "Авто", automatic: "Автоматически", fixed: "постоянно",
    undervolt: "Андервольт", uvSub: "Измените число — применится само через 1 секунду",
    offset: "Сдвиг частоты", maxClock: "Максимальная частота",
    uvPending: "Изменено — применится через 1 секунду…",
    uvApplied: (o, m) => `Применено: в драйвере ${o} MHz, макс ${m} MHz`,
    uvOff: "Выключен — видеокарта в стандартном режиме",
    uvNewGpu: "Обнаружена новая видеокарта — андервольт выключен. Настройки прежней карты к ней не применяются: подберите значения для этой карты заново.",
    uvError: (e) => `Не удалось применить: ${e}`, uvNoDriver: (e) => `Драйвер NVIDIA не найден: ${e}`,
    footer: "✕ сворачивает окно в трей. При «Выходе» из трея вентиляторы возвращаются в автоматический режим, андервольт остаётся.",
  },
  en: {
    settings: "Settings", language: "Language", theme: "Theme",
    gpuPicture: "Graphics card picture", fanCountLabel: "Fans in the drawing", photoClear: "Remove photo",
    updates: "Updates", autoUpdate: "Check for new versions automatically", checkNow: "Check now",
    version: (v) => `Installed version: ${v}`,
    upChecking: "Checking…", upToDate: (tm) => `You have the latest version${tm ? ` (checked at ${tm})` : ""}`,
    upAvailable: (v) => `New version available: ${v}`, upDownloading: (p) => `Downloading… ${p}%`,
    upReady: "Installing, the app will restart…", upError: (e) => `Could not check: ${e}`,
    install: (v) => `Install ${v}`, pill: (v) => `Update ${v}`,
    subtitle: "fan and undervolt control",
    themeRed: "Red", themeCyan: "Neon cyan", themeGreen: "Green", themePurple: "Purple", themeOrange: "Orange",
    autostart: "Start with Windows", autostartHint: "Starts in the tray after you sign in to Windows",
    on: "ON", off: "OFF",
    gmOn: (n) => `All ${n} fans spinning at 100%`, gmOff: "Off — fans run in the mode you chose",
    gpu: "Graphics card", photo: "📷 Photo", photoSet: "Set a photo of your graphics card", photoChange: "Set another photo",
    clock: "Clock", load: "Load", temp: "Temperature", memory: "Memory", power: "Power",
    fan: "Fan", zeroRpm: "stops at low load (0 RPM mode)",
    caseFans: "Case fans", caseSub: "motherboard fans, CPU fan included", noFans: "No fan sensors found",
    auto: "Auto", automatic: "Automatic", fixed: "fixed",
    undervolt: "Undervolt", uvSub: "Change a number and it applies by itself after 1 second",
    offset: "Clock offset", maxClock: "Max clock",
    uvPending: "Changed — applying in 1 second…",
    uvApplied: (o, m) => `Applied: driver reports ${o} MHz, max ${m} MHz`,
    uvOff: "Off — the card runs at stock settings",
    uvNewGpu: "New graphics card detected — undervolt is off. The previous card's settings are not applied to it: pick values for this card again.",
    uvError: (e) => `Could not apply: ${e}`, uvNoDriver: (e) => `NVIDIA driver not found: ${e}`,
    footer: "✕ hides the window to the tray. After Exit from the tray, fans go back to automatic mode; the undervolt stays.",
  },
};
let lang = "uz";
const t = (key) => (I18N[lang] && I18N[lang][key]) ?? I18N.uz[key] ?? key;
const fanName = (name) => name.replace(/^Fan #/, t("fan") + " ");
function applyLang(code) {
  if (!I18N[code]) code = "uz";
  const changed = code !== lang;
  lang = code;
  document.documentElement.lang = code;
  document.querySelectorAll("[data-i18n]").forEach((el) => (el.textContent = t(el.dataset.i18n)));
  document.querySelectorAll("[data-i18n-title]").forEach((el) => (el.title = t(el.dataset.i18nTitle)));
  document.querySelectorAll("#langs button").forEach((b) => b.classList.toggle("active", b.dataset.lang === code));
  document.querySelectorAll(".seg button[data-p=auto]").forEach((b) => (b.textContent = t("auto")));
  if (changed) caseKeys = ""; // корпус карточкалари янги тилда қайта чизилади
}
document.querySelectorAll("#langs button").forEach((b) =>
  b.addEventListener("click", () => {
    applyLang(b.dataset.lang);
    if (state) { state.language = lang; render(state); }
    send({ cmd: "language", name: b.dataset.lang });
  }));

// ---------- Кулер SVG ----------
// Эгилган парраклар: битта парракни чизиб, айлантириб такрорлаймиз.
function bladePath(r) {
  const k = r / 40;
  return `M ${2*k} ${-9*k} C ${14*k} ${-14*k} ${30*k} ${-24*k} ${37*k} ${-11*k}
          C ${31*k} ${-6*k} ${20*k} ${-1*k} ${9*k} ${1*k} Z`;
}
function fanSvg(r, blades = 9) {
  const ns = "http://www.w3.org/2000/svg";
  const g = document.createElementNS(ns, "g");
  const ring = document.createElementNS(ns, "circle");
  ring.setAttribute("r", r + 4); ring.setAttribute("class", "fan-ring");
  g.appendChild(ring);
  const rot = document.createElementNS(ns, "g");
  rot.setAttribute("class", "fan-blades");
  for (let i = 0; i < blades; i++) {
    const p = document.createElementNS(ns, "path");
    p.setAttribute("d", bladePath(r));
    p.setAttribute("transform", `rotate(${(360 / blades) * i})`);
    rot.appendChild(p);
  }
  g.appendChild(rot);
  const hub = document.createElementNS(ns, "circle");
  hub.setAttribute("r", r * 0.26); hub.setAttribute("class", "fan-hub");
  g.appendChild(hub);
  const dot = document.createElementNS(ns, "circle");
  dot.setAttribute("r", r * 0.09); dot.setAttribute("class", "fan-hub-dot");
  g.appendChild(dot);
  return { g, ring, rot };
}

// Айланиш: ҳақиқий RPM экранда "строб" бўлиб кетмаслиги учун секинлаштирилган,
// лекин тезроқ кулер — тезроқ айланади, 0 RPM — тўхтайди.
const spinners = [];
function addSpinner(parts) {
  const s = { ...parts, angle: Math.random() * 360, speed: 0, target: 0 };
  spinners.push(s);
  return s;
}
function setRpm(s, rpm) {
  s.target = rpm > 0 ? Math.min(90 + rpm * 0.42, 1300) : 0; // градус/сония
  s.ring.classList.toggle("lit", rpm > 0);
  s.rot.classList.toggle("fast", rpm > 1800);
}
let last = performance.now();
function frame(t) {
  const dt = Math.min((t - last) / 1000, 0.1);
  last = t;
  for (const s of spinners) {
    s.speed += (s.target - s.speed) * Math.min(dt * 1.6, 1); // аста тезлашади/секинлашади
    s.angle = (s.angle + s.speed * dt) % 360;
    s.rot.setAttribute("transform", `rotate(${s.angle.toFixed(2)})`);
  }
  requestAnimationFrame(frame);
}
requestAnimationFrame(frame);

// Логодаги кулер ҳам айланади
const logo = fanSvg(26, 5);
logo.ring.remove();
$("logoFan").appendChild(logo.g);
const logoSpin = addSpinner(logo);
logoSpin.target = 40;

// ---------- Видеокарта чизмаси ----------
let gpuFanCount = 0;
let gpuSpinners = [];
function buildGpu(fanCount) {
  gpuFanCount = fanCount;
  const svg = $("gpuSvg");
  svg.innerHTML = `
    <defs>
      <linearGradient id="shroud" x1="0" y1="0" x2="0" y2="1">
        <stop offset="0" stop-color="#2b2b3d"/><stop offset="1" stop-color="#17171f"/>
      </linearGradient>
      <linearGradient id="edge" x1="0" y1="0" x2="1" y2="0">
        <stop offset="0" stop-color="var(--accent)"/><stop offset="1" stop-color="var(--accent2)"/>
      </linearGradient>
    </defs>
    <rect x="70" y="196" width="190" height="14" rx="3" fill="#b8902e"/>
    ${Array.from({ length: 22 }, (_, i) => `<rect x="${76 + i * 8}" y="199" width="4" height="11" fill="#e2c160"/>`).join("")}
    <rect x="596" y="20" width="26" height="178" rx="4" fill="#3a3a48"/>
    ${Array.from({ length: 6 }, (_, i) => `<rect x="603" y="${36 + i * 26}" width="12" height="16" rx="2" fill="#20202a"/>`).join("")}
    <rect x="14" y="14" width="586" height="186" rx="22" fill="url(#shroud)" stroke="#34344a" stroke-width="2"/>
    <rect x="14" y="14" width="586" height="5" rx="2.5" fill="url(#edge)"/>
    <path d="M30 186 H584" stroke="url(#edge)" stroke-width="3" stroke-linecap="round" opacity=".85"/>
    <g id="fanSlots"></g>`;
  const slots = svg.querySelector("#fanSlots");
  spinners.splice(0, spinners.length, logoSpin);
  gpuSpinners = [];
  const r = fanCount >= 3 ? 74 : 78;
  const xs = fanCount >= 3 ? [118, 307, 496] : [180, 434];
  xs.slice(0, fanCount).forEach((x) => {
    const f = fanSvg(r, 11);
    f.g.setAttribute("transform", `translate(${x} 104)`);
    slots.appendChild(f.g);
    gpuSpinners.push(addSpinner(f));
  });
  caseKeys = ""; // корпус кулерлари ҳам қайта чизилади
}

// ---------- Корпус кулерлари ----------
let caseKeys = "";
let caseTiles = [];
function buildCase(fans) {
  const box = $("caseTiles");
  box.innerHTML = "";
  caseTiles = fans.map((f) => {
    const tile = document.createElement("div");
    tile.className = "tile";
    tile.innerHTML = `<svg viewBox="-50 -50 100 100"></svg>
      <div class="name"></div><div class="rpm"></div><div class="pct"></div>`;
    const fan = fanSvg(38, 7);
    tile.querySelector("svg").appendChild(fan.g);
    box.appendChild(tile);
    return { tile, spin: addSpinner(fan) };
  });
  if (!fans.length) box.innerHTML = `<div class="card-sub">${t("noFans")}</div>`;
}

// ---------- Бошқарув блоки ----------
function buildControl(el, group) {
  el.innerHTML = `
    <div class="seg">
      <button data-p="auto">${t("auto")}</button><button data-p="30">30%</button><button data-p="50">50%</button>
      <button data-p="70">70%</button><button data-p="100">100%</button>
    </div>
    <div class="slider-row">
      <input type="range" min="30" max="100" step="1">
      <span class="val"></span>
    </div>`;
  const range = el.querySelector("input");
  el.querySelectorAll(".seg button").forEach((b) =>
    b.addEventListener("click", () => {
      const p = b.dataset.p === "auto" ? null : Number(b.dataset.p);
      send({ cmd: "fanGroup", group, percent: p });
    }));
  range.addEventListener("input", () => {
    el.dataset.dragging = "1";
    paintControl(el, Number(range.value), false);
  });
  range.addEventListener("change", () => {
    delete el.dataset.dragging;
    send({ cmd: "fanGroup", group, percent: Number(range.value) });
  });
}
function paintControl(el, value, locked) {
  const range = el.querySelector("input");
  const auto = value == null && !locked;
  const shown = locked ? 100 : value ?? 30;
  if (!el.dataset.dragging) range.value = shown;
  range.style.setProperty("--p", ((range.value - 30) / 70) * 100 + "%");
  el.classList.toggle("locked", locked);
  el.classList.toggle("auto", auto);
  el.querySelectorAll(".seg button").forEach((b) => {
    const p = b.dataset.p === "auto" ? null : Number(b.dataset.p);
    b.classList.toggle("active", locked ? p === 100 : p === value);
  });
  el.querySelector(".val").innerHTML = locked
    ? "<b>100%</b> · Game Mode"
    : auto ? `<b>${t("automatic")}</b>` : `<b>${range.value}%</b> ${t("fixed")}`;
}
buildControl($("gpuControl"), "gpu");
buildControl($("caseControl"), "case");

// ---------- Андервольт (тугмасиз, ўзи қўлланади) ----------
let uvTimer = null;
let uvDirty = false;
function uvChanged() {
  uvDirty = true;
  $("uvStatus").className = "uv-status pending";
  $("uvStatus").textContent = t("uvPending");
  clearTimeout(uvTimer);
  uvTimer = setTimeout(() => {
    const offset = Math.round(Number($("uvOffset").value) || 0);
    const max = Math.round(Number($("uvMax").value) || 0);
    send({ cmd: "undervolt", enabled: $("uvEnabled").checked, offset, max });
    uvDirty = false;
  }, 1000);
}
["uvOffset", "uvMax"].forEach((id) => {
  $(id).addEventListener("input", uvChanged);
  $(id).addEventListener("keydown", (e) => e.key === "Enter" && e.target.blur());
});
$("uvEnabled").addEventListener("change", () => {
  clearTimeout(uvTimer);
  uvDirty = false;
  send({ cmd: "undervolt", enabled: $("uvEnabled").checked,
         offset: Number($("uvOffset").value), max: Number($("uvMax").value) });
});
document.querySelectorAll(".num-box button").forEach((b) =>
  b.addEventListener("click", () => {
    const input = $(b.dataset.for);
    const v = Number(input.value) + Number(b.dataset.step);
    input.value = Math.min(Number(input.max), Math.max(Number(input.min), v));
    uvChanged();
  }));

// ---------- Бошқа тугмалар ----------
let state = null;
$("gm").addEventListener("click", () => send({ cmd: "gameMode", on: !(state && state.gameMode) }));
$("autostart").addEventListener("change", (e) => send({ cmd: "autostart", on: e.target.checked }));
$("photoBtn").addEventListener("click", () => send({ cmd: "pickImage" }));
document.querySelectorAll("#themes button").forEach((b) =>
  b.addEventListener("click", () => {
    applyTheme(b.dataset.theme);
    send({ cmd: "theme", name: b.dataset.theme });
  }));
function applyTheme(name) {
  document.body.dataset.theme = name;
  document.querySelectorAll("#themes button").forEach((b) => b.classList.toggle("active", b.dataset.theme === name));
}

// ---------- Созламалар панели ----------
const openSettings = () => { document.body.classList.add("settings-open"); $("drawer").setAttribute("aria-hidden", "false"); };
const closeSettings = () => { document.body.classList.remove("settings-open"); $("drawer").setAttribute("aria-hidden", "true"); };
$("openSettings").addEventListener("click", openSettings);
$("updatePill").addEventListener("click", openSettings);
$("closeSettings").addEventListener("click", closeSettings);
$("scrim").addEventListener("click", closeSettings);
document.addEventListener("keydown", (e) => e.key === "Escape" && closeSettings());
$("pickImage").addEventListener("click", () => send({ cmd: "pickImage" }));
$("clearImage").addEventListener("click", () => send({ cmd: "clearImage" }));
document.querySelectorAll("#fanCount button").forEach((b) =>
  b.addEventListener("click", () => send({ cmd: "fanCount", count: b.dataset.count === "auto" ? null : Number(b.dataset.count) })));
$("autoUpdate").addEventListener("change", (e) => send({ cmd: "autoUpdate", on: e.target.checked }));
$("checkUpdate").addEventListener("click", () => send({ cmd: "checkUpdate" }));
$("installUpdate").addEventListener("click", () => send({ cmd: "installUpdate" }));
$("openRepo").addEventListener("click", () => send({ cmd: "openRepo" }));

function renderSettings(s) {
  document.querySelectorAll("#fanCount button").forEach((b) =>
    b.classList.toggle("active", b.dataset.count === String(s.gpuFanCountSetting ?? "auto")));
  $("clearImage").hidden = !s.gpu.image;
  $("versionLine").textContent = t("version")(s.version);
  const u = s.update;
  $("autoUpdate").checked = u.auto;
  const box = $("updateBox");
  box.className = "update-box";
  let text = "";
  switch (u.state) {
    case "checking": text = t("upChecking"); break;
    case "uptodate": text = t("upToDate")(u.lastCheck); box.classList.add("ok"); break;
    case "available": text = t("upAvailable")(u.latest) + (u.notes ? "\n\n" + u.notes : ""); break;
    case "downloading": text = t("upDownloading")(u.progress); break;
    case "ready": text = t("upReady"); break;
    case "error": text = t("upError")(u.error); box.classList.add("err"); break;
  }
  box.textContent = text;
  const busy = ["checking", "downloading", "ready"].includes(u.state);
  $("checkUpdate").disabled = busy;
  const canInstall = u.state === "available";
  $("installUpdate").hidden = !canInstall;
  $("installUpdate").textContent = t("install")(u.latest);
  $("updateProgress").hidden = u.state !== "downloading";
  $("updateProgress").firstElementChild.style.width = u.progress + "%";
  $("updatePill").hidden = !canInstall;
  $("updatePill").textContent = t("pill")(u.latest);
}

// ---------- Ҳолатни чизиш ----------
function render(s) {
  state = s;
  applyTheme(s.theme || "red");
  if (s.language && s.language !== lang) applyLang(s.language);

  // Game Mode
  $("gm").classList.toggle("on", s.gameMode);
  $("gmState").textContent = t(s.gameMode ? "on" : "off");
  $("gmSub").textContent = s.gameMode ? t("gmOn")(s.controlCount) : t("gmOff");
  logoSpin.target = s.gameMode ? 520 : 40;

  // Видеокарта
  const g = s.gpu;
  $("gpuName").textContent = [g.brand, g.model].filter(Boolean).join(" ");
  if (g.fanCount !== gpuFanCount) buildGpu(g.fanCount);
  const photo = $("photoBtn");
  photo.classList.toggle("has", !!g.image);
  if (g.image && $("gpuPhoto").getAttribute("src") !== g.image) $("gpuPhoto").src = g.image;
  photo.title = t(g.image ? "photoChange" : "photoSet");

  // Драйвер кулерларни 2 та датчик қилиб беради — чизмадаги кулерларга тақсимлаймиз
  gpuSpinners.forEach((sp, i) => {
    const f = g.fans.length ? g.fans[Math.min(i, g.fans.length - 1)] : null;
    setRpm(sp, f ? f.rpm : 0);
  });
  $("sClock").textContent = g.clock == null ? "—" : `${fmt(g.clock)} MHz`;
  $("sLoad").textContent = g.load == null ? "—" : `${fmt(g.load)} %`;
  $("sTemp").textContent = g.temp == null ? "—" : `${fmt(g.temp)} °C`;
  $("sHot").textContent = g.hotspot == null ? "—" : `${fmt(g.hotspot)} °C`;
  $("sMem").textContent = g.memTemp == null ? "—" : `${fmt(g.memTemp)} °C`;
  $("sPow").textContent = g.power == null ? "—" : `${fmt(g.power)} W`;
  $("gpuFanChips").innerHTML = g.fans.map((f, i) =>
    `<span class="chip">${t("fan")} ${i + 1}: <b>${fmt(f.rpm)}</b> RPM${f.percent != null ? ` · ${fmt(f.percent)}%` : ""}</span>`
  ).join("") + (g.fans.length && g.fans.every((f) => f.rpm === 0)
    ? `<span class="chip">${t("zeroRpm")}</span>` : "");

  // Корпус
  const keys = s.caseFans.map((f) => f.name).join("|");
  if (keys !== caseKeys) { caseKeys = keys; buildCase(s.caseFans); }
  s.caseFans.forEach((f, i) => {
    const t = caseTiles[i];
    if (!t) return;
    setRpm(t.spin, f.rpm);
    t.tile.classList.toggle("stopped", f.rpm === 0);
    t.tile.querySelector(".name").textContent = fanName(f.name);
    t.tile.querySelector(".rpm").innerHTML = `${fmt(f.rpm)} <small>RPM</small>`;
    t.tile.querySelector(".pct").textContent = f.percent != null ? `${fmt(f.percent)}%` : "";
  });

  paintControl($("gpuControl"), s.groups.gpu, s.gameMode);
  paintControl($("caseControl"), s.groups.case, s.gameMode);

  // Андервольт — фойдаланувчи ёзаётган пайтда рақамларни устидан ёзмаймиз
  const uv = s.undervolt;
  $("uvEnabled").checked = uv.enabled;
  document.querySelector(".uv-card").classList.toggle("off", !uv.enabled);
  const editing = uvDirty || ["uvOffset", "uvMax"].includes(document.activeElement && document.activeElement.id);
  if (!editing) {
    $("uvOffset").value = uv.offset;
    $("uvMax").value = uv.max;
    const ok = (uv.status === "applied" || uv.status === "off") && !uv.newGpu;
    const sign = (v) => (v > 0 ? "+" : "") + v;
    $("uvStatus").className = "uv-status " + (ok ? "ok" : "err");
    $("uvStatus").textContent =
      uv.status === "applied" ? t("uvApplied")(sign(uv.readOffset ?? uv.offset), uv.max)
      : uv.status === "off" ? t(uv.newGpu ? "uvNewGpu" : "uvOff")
      : uv.status === "nodriver" ? t("uvNoDriver")(uv.error)
      : t("uvError")(uv.error);
  }

  $("autostart").checked = s.autostart;
  renderSettings(s);
}

applyLang(lang);
if (host) {
  host.addEventListener("message", (e) => render(e.data));
} else {
  // Браузерда очилганда (дизайнни кўриш учун) — намуна маълумот
  render({
    gameMode: false, theme: "red", language: "uz", autostart: true, controlCount: 8,
    version: "1.1.0", gpuFanCountSetting: null,
    update: { auto: true, state: "available", latest: "1.2.0", notes: "• Намуна: янги имкониятлар", progress: 0, error: null, lastCheck: "04:40" },
    gpu: { brand: "Palit", model: "GeForce RTX 3080", fanCount: 3, image: null,
           fans: [{ rpm: 1650, percent: 55 }, { rpm: 1640, percent: 55 }],
           clock: 1875, load: 97, temp: 66, hotspot: 78, memTemp: 82, power: 268 },
    caseFans: [
      { name: "Fan #1", rpm: 1180, percent: null }, { name: "Fan #2", rpm: 820, percent: null },
      { name: "Fan #3", rpm: 760, percent: null }, { name: "Fan #4", rpm: 0, percent: null },
      { name: "Fan #5", rpm: 905, percent: null }, { name: "Fan #6", rpm: 0, percent: null },
    ],
    groups: { gpu: null, case: 70 },
    undervolt: { enabled: true, offset: 90, max: 1875, status: "applied", readOffset: 90, error: "" },
  });
}
