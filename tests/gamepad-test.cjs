// The gamepad and the remaining keys (Space builds a kill, Tab opens the command builder). Headless Chrome has no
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
  await cmd(page, { cmd: 'learn', value: 'cat,kill' }); await cmd(page, { cmd: 'teleport', x: 35, y: 38 }); await cmd(page, { cmd: 'face', n: 2 });
  s = await tap(0); s = await until(page, (q) => q.screen === 'ring', 'A opens the builder', 3000); ok(s.ringTitle.includes('README') && s.ring.includes('cat'), 'gamepad: A next to a stone opens the builder aimed at it');
  await L.click(page, 'cat'); s = await L.click(page, 'README', { to: 'dialog' }); ok(s.dialogTitle === 'README', 'gamepad: cat, then README, reads it');
  const before = s.dialogText; s = await tap(0); ok(s.screen === 'play' || s.dialogText !== before, 'gamepad: A advances the dialog'); await L.closeDialogs(page);
  await cmd(page, { cmd: 'teleport', x: 39, y: 28 }); await pause(500);
  s = await tap(2); ok(s.screen === 'ring' && s.ring.includes('kill PID') && s.ring.includes('kill -9 PID'), `gamepad: X builds a kill: which form? (${s.ring.join(' ')})`);
  s = await L.click(page, 'kill PID'); ok(s.screen === 'ring' && s.ring.filter((x) => /^\d+$/.test(x)).length >= 1, `then which PID, from the processes nearby (${s.ring.join(' ')})`);
  s = await tap(1); ok(s.screen === 'play', 'gamepad: B closes it');
  s = await tap(3); ok(s.screen === 'ring', 'gamepad: Y opens the command list');
  s = await tap(1); ok(s.screen === 'play', 'gamepad: B closes the command list');
  // keys not covered elsewhere
  await page.keyboard.press('Space'); await pause(400); s = await cmd(page, { cmd: 'noop' }); ok(s.screen === 'ring' && s.ring.includes('kill PID') && !s.promptOpen, `keyboard: Space builds a kill in the builder, no typing (${s.screen} ${s.ring.join(' ')})`);
  await page.keyboard.press('Escape'); await pause(300);
  await page.keyboard.press('Tab'); await pause(300); s = await cmd(page, { cmd: 'noop' }); ok(s.screen === 'ring', 'keyboard: Tab opens the command builder');
  await page.keyboard.press('Escape'); await pause(300);
  await page.keyboard.press('Slash'); await pause(300); s = await cmd(page, { cmd: 'noop' }); ok(s.promptOpen, 'keyboard: / opens the prompt');
  L.clean(page, 'gamepad'); await b.close(); L.done();
})().catch((e) => { console.error(e.message); process.exit(1); });
