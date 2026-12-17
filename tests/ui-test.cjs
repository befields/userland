// Settings, saves, keys and controls: theme and motion persist, reduced motion is respected,
// the keyboard, the lock-plate card, the gamepad-free pad, and save slots across reloads. Nothing is typed in Inside Linux.
const L = require('./lib.cjs');
const { ok, cmd, type, until, closeDialogs } = L;
(async () => {
  let b = await L.launch();
  let page = await L.open(b, { settings: {} });
  let s = await L.state(page); ok(s.screen === 'title' && s.theme === 'dark' && s.motion, 'first start: title screen, dark theme, motion on');
  await page.keyboard.press('KeyL'); s = await until(page, (x) => x.theme === 'light', 'L to light', 3000); ok(s.theme === 'light', 'L switches to light');
  ok(await page.evaluate(() => document.body.classList.contains('light')), 'the page behind the game follows the theme');
  await page.keyboard.press('KeyM'); s = await until(page, (x) => !x.motion, 'M pauses', 3000); ok(!s.motion, 'M pauses motion');
  await page.reload(); await page.waitForFunction(() => window.userland && window.userland.ready, { timeout: 120000 });
  s = await L.state(page); ok(s.theme === 'light' && !s.motion, `theme and motion survive a reload (${s.theme}, motion ${s.motion}, stored ${await page.evaluate(() => localStorage.getItem('userland-settings'))})`);
  await page.close();
  // reduced motion
  const p2 = await b.newPage(); await p2.emulateMediaFeatures([{ name: 'prefers-reduced-motion', value: 'reduce' }]); await p2.setViewport({ width: 1200, height: 800 });
  await p2.evaluateOnNewDocument(() => localStorage.clear()); await p2.goto('file://' + L.FILE + '?test'); await p2.waitForFunction(() => window.userland && window.userland.ready, { timeout: 120000 });
  s = await L.state(p2); ok(!s.motion, 'prefers-reduced-motion starts with motion paused'); await p2.close();
  // keys in play
  await b.close(); b = await L.launch(); page = await L.open(b); await cmd(page, { cmd: 'new', n: 2 }); await new Promise((r) => setTimeout(r, 400));
  const x0 = (await L.state(page)).x; await page.keyboard.down('ArrowLeft'); await new Promise((r) => setTimeout(r, 600)); await page.keyboard.up('ArrowLeft');
  s = await until(page, (x) => x.x < x0, 'arrow moves', 3000); ok(s.x < x0, 'arrow keys move the hero');
  await new Promise((r) => setTimeout(r, 500)); s = await L.state(page);
  await page.keyboard.down('KeyD'); await new Promise((r) => setTimeout(r, 300)); await page.keyboard.up('KeyD'); ok((await until(page, (x) => x.x > s.x, 'D moves', 3000)).x > s.x, 'WASD moves the hero');
  await cmd(page, { cmd: 'teleport', x: 35, y: 38 }); await cmd(page, { cmd: 'face', n: 2 });
  await page.keyboard.press('KeyE'); s = await until(page, (x) => x.screen === 'ring', 'E opens the plate'); ok(s.ringTitle === 'README' && s.ring.includes('Read it'), 'E next to the stone opens its lock plate');
  await page.keyboard.press('Escape'); await until(page, (x) => x.screen === 'play', 'plate closes'); ok(true, 'Esc closes the plate');
  await page.keyboard.press('Space'); s = await until(page, (x) => x.screen === 'ring', 'Space uses too'); ok(s.ringTitle === 'README', 'Space uses the thing next to you too');
  s = await L.click(page, 'Read it', { to: 'dialog' }); ok(s.dialogTitle === 'README', 'clicking Read it reads it');
  await page.keyboard.press('Enter'); s = await until(page, (x) => x.screen === 'dialog' && x.dialogText !== s.dialogText || x.screen === 'play', 'Enter advances'); ok(true, 'Enter advances the dialog'); await closeDialogs(page);
  await page.keyboard.press('Enter'); await new Promise((r) => setTimeout(r, 300)); s = await L.state(page); ok(!s.promptOpen && s.screen === 'play', 'Enter in play opens no prompt: nothing to type');
  await page.keyboard.press('KeyQ'); await new Promise((r) => setTimeout(r, 300)); s = await L.state(page); ok(s.screen === 'play', 'Q opens no command list');
  // the plate by keyboard: Tab moves between locks, Enter opens the focused one
  await cmd(page, { cmd: 'flag', value: 'read:README,seen:keys' }); await cmd(page, { cmd: 'teleport', x: 46, y: 38 }); await cmd(page, { cmd: 'face', n: 0 }); await new Promise((r) => setTimeout(r, 300));
  await page.keyboard.press('KeyE'); s = await until(page, (x) => x.screen === 'ring', 'door plate'); await new Promise((r) => setTimeout(r, 300));
  await page.keyboard.press('Enter'); await new Promise((r) => setTimeout(r, 400)); s = await L.state(page); ok(s.flags.includes('door-open'), 'Enter opens the focused lock: the first shut one is your run lock');
  await page.keyboard.press('Escape'); await new Promise((r) => setTimeout(r, 400)); await closeDialogs(page);
  await page.keyboard.press('KeyH'); s = await until(page, (x) => x.screen === 'hint', 'hint'); ok(true, 'H opens a hint'); await page.keyboard.press('Escape'); await until(page, (x) => x.screen === 'play', 'hint closes');
  await page.keyboard.press('KeyB'); s = await until(page, (x) => x.screen === 'book', 'book'); ok(true, 'B opens the ability book'); await page.keyboard.press('Escape'); await until(page, (x) => x.screen === 'play', 'book closes');
  await page.keyboard.press('Escape'); s = await until(page, (x) => x.screen === 'menu', 'pause'); ok(true, 'Esc opens the pause menu'); await page.keyboard.press('Escape'); await until(page, (x) => x.screen === 'play', 'resume');
  // touch pad
  s = await cmd(page, { cmd: 'pad', value: 'on' }); ok(s.pad, 'the on-screen pad can be turned on');
  // saves across reloads
  await cmd(page, { cmd: 'flag', value: 'read:README' }); await cmd(page, { cmd: 'screen', value: 'pause' });
  await page.reload(); await page.waitForFunction(() => window.userland && window.userland.ready, { timeout: 120000 });
  s = await cmd(page, { cmd: 'continue', n: 2 }); ok(s.flags.includes('read:README') && s.flags.includes('door-open'), 'slot 2 continues with its progress after a reload');
  // the full 3D look (shadows, glow, MSAA), as on a real GPU: the map is a real mesh, and both themes rebuild it without errors
  s = await cmd(page, { cmd: 'gfx', n: 2 }); const verts = +s.testResult.split(' ')[1]; ok(verts > 5000, `the map is built as a 3D mesh at full quality (${verts} vertices)`);
  for (const th of ['light', 'dark']) { s = await cmd(page, { cmd: 'theme', value: th }); await new Promise((r) => setTimeout(r, 400)); }
  s = await cmd(page, { cmd: 'gfx', n: 0 }); ok(s.theme === 'dark', 'the 3D world switches theme at full quality');
  // arrows keep walking after mouse use: a click on a button (or a command run from the builder) must not leave
  // keyboard focus in the UI, where the arrows would move focus and land in the prompt (Up = command history)
  {
    await closeDialogs(page); await cmd(page, { cmd: 'teleport', x: 41, y: 37 }); await new Promise((r) => setTimeout(r, 300));
    await cmd(page, { cmd: 'teleport', x: 35, y: 38 }); await cmd(page, { cmd: 'face', n: 2 }); await page.keyboard.press('KeyE'); await until(page, (x) => x.screen === 'ring', 'plate'); await L.click(page, 'Read it', { to: 'dialog' }); await closeDialogs(page); await cmd(page, { cmd: 'teleport', x: 41, y: 37 }); await new Promise((r) => setTimeout(r, 300));
    await L.click(page, '?'); await page.keyboard.press('Escape'); await until(page, (x) => x.screen === 'play', 'hint closes');
    const y0 = (await L.state(page)).y;
    for (let i = 0; i < 4; i++) { await page.keyboard.press('ArrowUp'); await new Promise((r) => setTimeout(r, 250)); }
    s = await L.state(page); ok(!s.promptOpen && s.y < y0 && s.promptText === '', `after clicking buttons, Up still walks up and never opens the prompt or recalls a command (y ${y0} -> ${s.y}, prompt "${s.promptText}" open ${s.promptOpen})`);
    for (let i = 0; i < 3; i++) { await page.keyboard.press('ArrowDown'); await new Promise((r) => setTimeout(r, 250)); }
    s = await L.state(page); ok(!s.promptOpen && s.y >= y0 - 1, `and Down walks back down (y ${s.y}, screen ${s.screen}, prompt ${s.promptOpen})`);
  }
  L.clean(page, 'ui'); await b.close(); L.done();
})().catch((e) => { console.error(e.message); process.exit(1); });
