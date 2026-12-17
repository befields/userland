// The gamepad, and the keys in the beginner levels (the keyboard types in the terminal). Headless Chrome has no
// gamepad, so the page gets a standard-mapping pad through navigator.getGamepads, the API Unity reads.
const L = require('./lib.cjs');
const { ok, cmd, until } = L;
const pause = (ms) => new Promise((r) => setTimeout(r, ms));
(async () => {
  const b = await L.launch(); const page = await b.newPage(); await page.setViewport({ width: 1280, height: 800 });
  page.errors = []; page.net = []; page.on('pageerror', (e) => page.errors.push(e.message)); page.on('request', (r) => { if (!/^(data|file|blob|about):/.test(r.url())) page.net.push(r.url()); });
  await page.evaluateOnNewDocument(() => {
    localStorage.clear(); localStorage.setItem('userland-settings', JSON.stringify({ motion: false, music: false, sfx: false, motionSet: true }));
    const pad = { id: 'Test pad (STANDARD GAMEPAD)', index: 0, connected: true, mapping: 'standard', timestamp: 0, axes: [0, 0, 0, 0], buttons: Array.from({ length: 17 }, () => ({ pressed: false, touched: false, value: 0 })), vibrationActuator: null };
    window.__pad = pad; navigator.getGamepads = () => [pad, null, null, null];
    window.__press = (i, on) => { pad.buttons[i] = { pressed: on, touched: on, value: on ? 1 : 0 }; pad.timestamp = performance.now(); };
    window.__axes = (x, y) => { pad.axes = [x, y, 0, 0]; pad.timestamp = performance.now(); };
  });
  await page.goto('file://' + L.FILE + '?test'); await page.waitForFunction(() => window.userland && window.userland.ready, { timeout: 120000 });
  await page.evaluate(() => { const e = new Event('gamepadconnected'); e.gamepad = window.__pad; window.dispatchEvent(e); }); await pause(300);
  const tap = async (i) => { await page.evaluate((i) => window.__press(i, true), i); await pause(400); await page.evaluate((i) => window.__press(i, false), i); await pause(300); return cmd(page, { cmd: 'noop' }); };
  // standard mapping: 0 A, 1 B, 2 X, 3 Y, 9 Start, 12-15 d-pad up/down/left/right
  await cmd(page, { cmd: 'new', n: 1 }); await L.closeDialogs(page); await cmd(page, { cmd: 'teleport', x: 41, y: 37 }); await pause(300);
  let s = await L.state(page);
  await page.evaluate(() => window.__axes(-1, 0)); await pause(500); await page.evaluate(() => window.__axes(0, 0)); await pause(300);
  let t = await cmd(page, { cmd: 'noop' }); ok(t.x < s.x, 'gamepad: the left stick walks');
  await page.evaluate(() => window.__press(13, true)); await pause(400); await page.evaluate(() => window.__press(13, false)); await pause(300);
  s = await cmd(page, { cmd: 'noop' }); ok(s.y > t.y, 'gamepad: the d-pad walks');
  await L.closeDialogs(page); await pause(200); s = await tap(9); ok(s.screen === 'menu', `gamepad: Start opens the menu (screen ${s.screen})`);
  s = await tap(1); ok(s.screen === 'play', 'gamepad: B goes back');
  s = await tap(1); ok(s.screen === 'play', 'gamepad: B in the world does nothing (no surprise menu)');
  await cmd(page, { cmd: 'qgo', text: 'shrine-whoami' }); await pause(300);
  s = await tap(0); s = await L.until(page, (q) => q.screen === 'talk', 'A opens the shrine', 3000); ok(/whoami/.test(s.talk), 'gamepad: A next to a shrine opens its terminal');
  s = await tap(1); s = await L.until(page, (q) => q.screen === 'play', 'B closes it', 3000); ok(true, 'gamepad: B leaves the terminal');
  // keys in the pop-up terminal: letters type, Enter runs, Esc goes back to walking
  s = await cmd(page, { cmd: 'noop' }); ok(!s.promptOpen, 'in play there is no terminal: the keys walk');
  await page.keyboard.press('KeyE'); s = await L.until(page, (q) => q.screen === 'talk', 'E opens the shrine', 3000); await pause(250);
  await page.keyboard.type('whoami'); await page.keyboard.press('Enter'); await pause(400); s = await cmd(page, { cmd: 'noop' }); ok(/you/.test(s.talk) && s.learnedN === 1, 'typing whoami and Enter runs it and learns it');
  await L.click(page, 'Got it', { to: 'play' }); await pause(300);
  await page.keyboard.press('Escape'); await pause(400); s = await cmd(page, { cmd: 'noop' }); ok(s.screen === 'menu', 'Esc while walking opens the menu');
  L.clean(page, 'gamepad'); await b.close(); L.done();
})().catch((e) => { console.error(e.message); process.exit(1); });
