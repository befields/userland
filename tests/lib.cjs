// Shared test helpers: headless Chrome (software WebGL), open userland.html with a clean store,
// drive the game through its test hook, fail on page errors or any network request.
const path = require('path');
const puppeteer = require('puppeteer-core');
const FILE = process.env.USERLAND_FILE || path.join(__dirname, '..', 'userland.html');
let passed = 0;
function ok(cond, msg) { if (!cond) { console.error(`FAIL: ${msg}`); process.exitCode = 1; throw new Error(msg); } passed++; console.log(`ok  ${msg}`); }
// autoplay: 'gesture' is Chrome's normal rule (sound starts only after a click or key), as players have it.
// USERLAND_PRESS_MS=n holds every key press and mouse click for n ms, as a person's finger does. Unity reads
// input once a frame, so on a slow machine (software WebGL on a small CI runner) an instant press can fall
// between two frames and never be seen. Off (0) by default.
const PRESS_MS = Math.max(0, +process.env.USERLAND_PRESS_MS || 0);
function holdInput(page) {
  if (!PRESS_MS) return page;
  const press = page.keyboard.press.bind(page.keyboard), type = page.keyboard.type.bind(page.keyboard), click = page.mouse.click.bind(page.mouse);
  page.keyboard.press = (key, o = {}) => press(key, { delay: PRESS_MS, ...o });
  page.keyboard.type = (text, o = {}) => type(text, { delay: PRESS_MS, ...o });
  page.mouse.click = (x, y, o = {}) => click(x, y, { delay: PRESS_MS, ...o });
  return page;
}
// WebGL backend. The default is Chrome's own SwiftShader; USERLAND_GL_ARGS replaces those flags, for example
// "--use-angle=vulkan --enable-features=Vulkan --ignore-gpu-blocklist" with Mesa's lavapipe, which is several
// times faster than SwiftShader on a machine with few cores (CI uses it).
const GL_ARGS = process.env.USERLAND_GL_ARGS ? process.env.USERLAND_GL_ARGS.split(/\s+/).filter(Boolean) : ['--enable-unsafe-swiftshader', '--use-angle=swiftshader'];
async function launch({ autoplay = 'free' } = {}) {
  const browser = await puppeteer.launch({ executablePath: process.env.CHROME_PATH || '/usr/bin/google-chrome', headless: 'new', protocolTimeout: 240000,
    args: ['--no-sandbox', ...GL_ARGS, autoplay === 'gesture' ? '--autoplay-policy=user-gesture-required' : '--autoplay-policy=no-user-gesture-required', '--disable-background-timer-throttling', '--disable-renderer-backgrounding'] });
  const newPage = browser.newPage.bind(browser); browser.newPage = async (...a) => holdInput(await newPage(...a));
  return browser;
}
async function open(browser, { w = 1440, h = 900, query = '?test', settings = { motion: false, music: false, sfx: false, motionSet: true }, store = {}, dpr = 1 } = {}) {
  const page = await browser.newPage();
  page.errors = []; page.net = [];
  page.on('pageerror', (e) => page.errors.push(e.message));
  page.on('console', (m) => { const t = m.text(); if (m.type() === 'error' && !/WebGL|GPU stall|swiftshader|gl_|GroupMarkerNotSet/i.test(t)) page.errors.push(t); });
  page.on('request', (r) => { if (!/^(data|file|blob|about):/.test(r.url())) page.net.push(r.url()); });
  await page.setViewport({ width: w, height: h, deviceScaleFactor: dpr });
  // Route every sound to the speakers through an analyser, so a test can measure what a player would hear.
  await page.evaluateOnNewDocument(() => {
    const conn = AudioNode.prototype.connect;
    AudioNode.prototype.connect = function (dest, ...a) {
      if (dest instanceof AudioDestinationNode) { const c = dest.context; if (!c.__an) { c.__an = c.createAnalyser(); c.__an.fftSize = 2048; conn.call(c.__an, dest); window.__an = c.__an; } return conn.call(this, c.__an, ...a); }
      return conn.call(this, dest, ...a);
    };
  });
  const seed = await page.evaluateOnNewDocument((s, st) => { if (!sessionStorage.getItem('seeded')) { localStorage.clear(); localStorage.setItem('userland-settings', JSON.stringify(s)); for (const [k, v] of Object.entries(st)) localStorage.setItem(k, v); sessionStorage.setItem('seeded', '1'); } }, settings, store);
  await page.goto('file://' + FILE + query);
  await page.removeScriptToEvaluateOnNewDocument(seed.identifier); // seed once: a reload keeps what the game saved
  const renderer = () => page.evaluate(() => { const g = document.createElement('canvas').getContext('webgl2'); const d = g && g.getExtension('WEBGL_debug_renderer_info'); return g ? (d ? g.getParameter(d.UNMASKED_RENDERER_WEBGL) : 'WebGL 2') : 'no WebGL 2'; }).catch((e) => e.message);
  try { await page.waitForFunction(() => window.userland && window.userland.ready, { timeout: 120000, polling: 200 }); }
  catch (e) { throw new Error(`the game didn't start (${e.message}); WebGL: ${await renderer()}; page errors: ${page.errors.slice(0, 5).join(' | ') || 'none'}; screen: ${await page.evaluate(() => document.body.innerText.slice(0, 200)).catch(() => '?')}`); }
  if (process.env.USERLAND_VERBOSE) console.log(`(WebGL: ${await renderer()}; frame rate here: ${await page.evaluate(() => new Promise((r) => { let n = 0; const t0 = performance.now(); const f = () => (++n, performance.now() - t0 < 1000 ? requestAnimationFrame(f) : r(n)); requestAnimationFrame(f); }))} fps)`);
  return page;
}
// The loudest sample a player would hear over the next ms milliseconds (0 = silence).
const level = (page, ms = 800) => page.evaluate(async (ms) => { if (!window.__an) return 0; let peak = 0; const d = new Float32Array(2048); for (let t = 0; t < ms; t += 50) { window.__an.getFloatTimeDomainData(d); for (const v of d) peak = Math.max(peak, Math.abs(v)); await new Promise((r) => setTimeout(r, 50)); } return peak; }, ms);
// Every visible button with its center in CSS pixels; click(page, text) clicks one with the mouse, as a player would.
async function buttons(page) {
  for (let tries = 0; ; tries++) { // a card made this frame may not be laid out yet: its positions read as NaN
    const s = await cmd(page, { cmd: 'buttons' });
    const all = s.testResult.split('|').filter(Boolean).map((r) => { const [t, x, y] = r.split('\t'); return { t, x: +x, y: +y }; });
    if (all.every((b) => Number.isFinite(b.x) && Number.isFinite(b.y)) || tries >= 10) return all.filter((b) => Number.isFinite(b.x) && Number.isFinite(b.y));
    await new Promise((r) => setTimeout(r, 150));
  }
}
// to: wait (up to 4 s) until the screen is this one, for clicks that change screens on a slow, busy machine.
async function click(page, text, { nth = 0, wait = 350, to = null } = {}) {
  const find = async () => (await buttons(page)).filter((b) => (text instanceof RegExp ? text.test(b.t) : b.t === text));
  let all = await find(); for (let t = 0; !all[nth] && t < 15; t++) { await new Promise((r) => setTimeout(r, 200)); all = await find(); } // a slow frame may not have laid it out yet
  if (!all[nth]) throw new Error(`no button "${text}" on ${(await state(page)).screen}; buttons: ${(await buttons(page)).map((b) => b.t).join(' / ')}`);
  await page.mouse.click(all[nth].x, all[nth].y); await new Promise((r) => setTimeout(r, wait));
  let s = await cmd(page, { cmd: 'noop' }); // a test command publishes fresh state
  for (let t = 0; to && !(Array.isArray(to) ? to.includes(s.screen) : s.screen === to) && t < 20; t++) { await new Promise((r) => setTimeout(r, 200)); s = await cmd(page, { cmd: 'noop' }); }
  return s;
}
const state = (page) => page.evaluate(() => window.userland);
async function cmd(page, obj) {
  await page.evaluate((o) => window.userlandInstance.SendMessage('Game', 'TestCmd', JSON.stringify(o)), obj);
  await new Promise((r) => setTimeout(r, 60));
  return state(page);
}
async function until(page, fn, what, ms = 30000) {
  const t0 = Date.now();
  for (;;) { const s = await state(page); if (fn(s)) return s; if (Date.now() - t0 > ms) throw new Error(`timed out waiting for ${what}; state: ${JSON.stringify({ screen: s.screen, x: s.x, y: s.y, zone: s.zone, dialog: s.dialogTitle, console: (s.console || []).slice(-3) })}`); await new Promise((r) => setTimeout(r, 120)); }
}
// Walks to a tile. A walk can end early, as in play: a dialog opens, or a runaway knocks the hero out and they
// start again at the area's entrance, or a question about an earlier mistake comes back. Then close it and walk
// again (up to three tries).
async function walk(page, x, y, what) {
  let st;
  for (let tries = 0; tries < 3; tries++) {
    const s = await cmd(page, { cmd: 'walkto', x, y });
    if (s.testResult !== 'ok') throw new Error(`no path to ${x},${y} (${what}); at ${s.x},${s.y}`);
    st = await until(page, (q) => !q.walking || q.screen === 'dialog' || q.screen === 'check', `walk to ${what}`, 45000); // a card stops the walk
    await new Promise((r) => setTimeout(r, 250)); st = await state(page); // a knock-out dialog can open just after the walk stops
    if (Math.abs(st.x - x) + Math.abs(st.y - y) <= 1) return st;
    if (st.screen === 'dialog' || st.screen === 'check') await closeDialogs(page); // a why card, or a question coming back
  }
  return st;
}
// A question about an earlier mistake can open after any goal; the comeback itself is tested in the guide group,
// so elsewhere answer it (rightly) before typing, as a player would.
async function type(page, text) {
  for (let tries = 0; ; tries++) {
    if ((await state(page)).screen === 'check') await closeDialogs(page);
    const s = await cmd(page, { cmd: 'type', text });
    if (s.screen !== 'check' || s.console.includes('$ ' + text) || tries >= 2) return s; // the question opened just before the command
  }
}
async function closeDialogs(page) { return cmd(page, { cmd: 'closeall' }); }
function clean(page, what) { ok(page.errors.length === 0, `${what}: no page errors ${page.errors.slice(0, 3).join(' | ')}`); ok(page.net.length === 0, `${what}: no network requests ${page.net.join(' ')}`); }
// Screenshots are scaled with ImageMagick 7's magick; MAGICK=convert uses ImageMagick 6 (Ubuntu's) instead.
async function shot(page, file) {
  const { execFileSync } = require('child_process');
  const raw = file.replace(/\.jpg$/, '.png'); await page.screenshot({ path: raw });
  execFileSync(process.env.MAGICK || 'magick', [raw, '-resize', '1000x1000>', '-quality', '82', file]); require('fs').unlinkSync(raw);
}
// A mob as the game publishes it: kind:pid:x,y:seen|hidden:ppid:parent
function mob(str) { const [kind, pid, xy, vis, ppid, parent] = str.split(':'); const [x, y] = xy.split(',').map(Number); return { kind, pid, x, y, seen: vis === 'seen', ppid, parent: parent === 'parent' }; }
const mobs = (s, kind) => s.mobs.map(mob).filter((m) => !kind || m.kind === kind);
function done() { console.log(`${passed} passed`); }
module.exports = { mob, mobs, ok, launch, open, state, cmd, until, walk, type, closeDialogs, clean, shot, done, level, buttons, click, FILE };
