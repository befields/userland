// Settings, saves, keys and controls: theme and motion persist, reduced motion is respected,
// the keyboard and the terminal in the beginner levels, the pad, and save slots across reloads.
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
  // keys in play: the arrows walk; walking into a shrine opens the pop-up terminal, where letters type and never trigger the game's own keys
  await b.close(); b = await L.launch(); page = await L.open(b); await cmd(page, { cmd: 'new', n: 2 }); await closeDialogs(page);
  s = await until(page, (x) => x.screen === 'play', 'play', 4000); await new Promise((r) => setTimeout(r, 400)); s = await L.state(page); ok(!s.promptOpen, 'in play there is no terminal, so the keys walk');
  { const x0 = s.x; await page.keyboard.down('ArrowLeft'); await new Promise((r) => setTimeout(r, 500)); await page.keyboard.up('ArrowLeft'); await new Promise((r) => setTimeout(r, 300)); s = await L.state(page); ok(s.x < x0, `the left arrow walks (x ${x0} -> ${s.x})`); }
  await page.keyboard.press('Enter'); await new Promise((r) => setTimeout(r, 300)); s = await L.state(page); ok(s.screen === 'play' && !s.promptOpen, 'Enter with nothing in front of you opens nothing');
  await cmd(page, { cmd: 'qgo', text: 'shrine-whoami' }); await new Promise((r) => setTimeout(r, 250));
  await page.keyboard.down('ArrowUp'); await new Promise((r) => setTimeout(r, 220)); await page.keyboard.up('ArrowUp'); s = await until(page, (x) => x.screen === 'talk', 'walking into a shrine opens its terminal', 3000); ok(true, 'walking into a shrine opens its terminal');
  await new Promise((r) => setTimeout(r, 200));
  const th0 = s.theme; await page.keyboard.type('lmbh'); await new Promise((r) => setTimeout(r, 300)); s = await L.state(page);
  ok(s.theme === th0 && s.screen === 'talk', 'L, M, B and H type letters in the terminal instead of switching theme or opening screens');
  for (let i = 0; i < 4; i++) await page.keyboard.press('Backspace');
  await page.keyboard.type('whoami'); await page.keyboard.press('Enter'); s = await until(page, (x) => /\|you$|\nyou/.test(x.talk), 'whoami runs', 3000); ok(true, 'typing a command and Enter runs it, in the terminal');
  await L.click(page, 'Got it', { to: 'play' }); await cmd(page, { cmd: 'qopen', text: 'ghost' }); await new Promise((r) => setTimeout(r, 300));
  await page.keyboard.type('cat REA'); await page.keyboard.press('Tab'); await new Promise((r) => setTimeout(r, 300)); await page.keyboard.press('Enter');
  s = await until(page, (x) => /Welcome to \/home\/you/.test(x.talk), 'Tab completes', 3000); ok(true, 'Tab completes a file name (cat REA, Tab: cat README)');
  await page.keyboard.press('ArrowUp'); await new Promise((r) => setTimeout(r, 300)); s = await L.state(page); ok(s.screen === 'talk', 'Up in the terminal does not walk');
  await page.keyboard.press('Escape'); s = await until(page, (x) => x.screen === 'play', 'Esc closes the terminal', 3000); await new Promise((r) => setTimeout(r, 300)); s = await L.state(page); ok(s.screen === 'play', 'Esc in the terminal goes back to walking (no menu)');
  await page.keyboard.press('Escape'); s = await until(page, (x) => x.screen === 'menu', 'Esc menu', 3000); ok(true, 'Esc while walking opens the menu');
  await page.keyboard.press('Escape'); s = await until(page, (x) => x.screen === 'play', 'resume', 3000); ok(true, 'Esc again goes back to the game');
  s = await L.click(page, '?'); ok(s.screen === 'hint' && /shrine|ghost|gatekeeper|crate/.test(s.screenText), 'the ? button says where to go next'); await page.keyboard.press('Escape'); await until(page, (x) => x.screen === 'play', 'hint closes');
  s = await L.click(page, 'Book'); ok(s.screen === 'book' && /whoami/.test(s.screenText), 'the Book button opens the Command Book'); await page.keyboard.press('Escape'); await until(page, (x) => x.screen === 'play', 'book closes');
  await new Promise((r) => setTimeout(r, 400)); s = await L.state(page); ok(s.screen === 'play', 'the Esc that closed the book does not open the menu');
  // a click on a file walks up to it and says what it is
  { const pos = await cmd(page, { cmd: 'screenpos', x: 34, y: 38 }); const [sx, sy] = pos.testResult.split(',').map(Number); await page.mouse.click(sx, sy);
    s = await until(page, (x) => x.console.some((l) => /README is a file\. You'll learn to read files in area 3/.test(l)), 'tap a file', 8000); ok(true, 'clicking a file walks to it and says what it is'); }
  // touch pad
  s = await cmd(page, { cmd: 'pad', value: 'on' }); ok(s.pad, 'the on-screen pad can be turned on');
  // saves across reloads
  await cmd(page, { cmd: 'screen', value: 'pause' });
  await page.reload(); await page.waitForFunction(() => window.userland && window.userland.ready, { timeout: 120000 });
  s = await cmd(page, { cmd: 'continue', n: 2 }); ok(s.learnedN === 1 && s.flags.includes('q:learn:whoami'), `slot 2 continues with what you learned after a reload (${s.learnedN} learned)`);
  // the full 3D look (shadows, glow, MSAA), as on a real GPU: the map is a real mesh, and both themes rebuild it without errors
  s = await cmd(page, { cmd: 'gfx', n: 2 }); const verts = +s.testResult.split(' ')[1]; ok(verts > 5000, `the map is built as a 3D mesh at full quality (${verts} vertices)`);
  for (const th of ['light', 'dark']) { s = await cmd(page, { cmd: 'theme', value: th }); await new Promise((r) => setTimeout(r, 400)); }
  s = await cmd(page, { cmd: 'gfx', n: 0 }); ok(s.theme === 'dark', 'the 3D world switches theme at full quality');
  // every screen of every area, in both themes, on a desktop and a phone: all text is legible (legibility-test.cjs)
  await require('./legibility-test.cjs').run(page);
  L.clean(page, 'ui'); await b.close(); L.done();
})().catch((e) => { console.error(e.message); process.exit(1); });
