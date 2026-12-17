// Settings, saves, keys and controls: theme and motion persist, reduced motion is respected,
// the keyboard, the command list, Tab completion, history, the gamepad-free pad, and save slots across reloads.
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
  await cmd(page, { cmd: 'learn', value: 'cat,ls,kill' }); await cmd(page, { cmd: 'teleport', x: 35, y: 38 }); await cmd(page, { cmd: 'face', n: 2 });
  await page.keyboard.press('KeyE'); s = await until(page, (x) => x.screen === 'ring', 'E opens the builder'); ok(s.ringTitle.includes('README') && s.ring.includes('cat') && s.ring.includes('ls') && s.ring.includes('kill'), `E next to a stone opens the command builder aimed at README, listing the commands you know (${s.ring.join(' ')})`);
  s = await L.click(page, 'cat'); ok(s.screen === 'ring' && s.ring[0] === 'README' && s.ringLine.startsWith('$ cat README'), `picking cat asks which FILE, README first, and the command line builds up ("${s.ringLine}")`);
  s = await L.click(page, 'README', { to: 'dialog' }); ok(s.dialogTitle === 'README' && s.console.some((l) => l === '$ cat README'), 'picking README runs cat README and shows the command');
  await page.keyboard.press('Enter'); s = await until(page, (x) => x.screen === 'play', 'Enter closes'); ok(true, 'Enter closes the dialog');
  await page.keyboard.press('Enter'); ok((await until(page, (x) => x.promptOpen, 'prompt opens', 5000)).promptOpen, 'Enter opens the prompt'); await page.keyboard.type('pw'); await page.keyboard.press('Tab'); await new Promise((r) => setTimeout(r, 200)); await page.keyboard.press('Enter');
  s = await until(page, (x) => x.console.some((l) => l === '$ pwd'), 'typed pwd'); ok(s.console.includes('/home/you'), 'Enter opens the prompt; Tab completes pw to pwd; Enter runs it');
  await new Promise((r) => setTimeout(r, 300)); s = await L.state(page); ok(s.screen === 'play' && !s.promptOpen, 'submitting a command with Enter closes the prompt (its release does not reopen it)'); await page.keyboard.press('Enter'); await new Promise((r) => setTimeout(r, 300)); await page.keyboard.press('ArrowUp'); await page.keyboard.press('Enter');
  s = await until(page, (x) => x.console.filter((l) => l === '$ pwd').length >= 2, 'history'); ok(true, 'Up arrow recalls the last command');
  await page.keyboard.press('KeyQ'); s = await until(page, (x) => x.screen === 'ring', 'ring'); ok(s.ring.includes('cat') && s.ring.includes('ls') && s.ring.includes('kill') && s.ring.includes('pwd') && !s.ring.includes('cat README') && !s.ring.includes('chmod'), `Q lists the commands you know first, not answers (${s.ring.join(' ')})`);
  s = await L.click(page, 'kill'); ok(s.ring.includes('kill PID') && s.ring.includes('kill -9 PID') && s.ring.includes('kill -- -PGID'), 'picking kill asks which form');
  s = await L.click(page, 'Back'); ok(s.ring.includes('cat') && s.ring.includes('pwd'), 'Back goes back to the commands');
  s = await L.click(page, 'sudo: off'); ok(s.sudo && s.ringLine.startsWith('$ sudo '), `the sudo switch puts sudo in front ("${s.ringLine}")`);
  s = await L.click(page, 'pwd'); s = await until(page, (x) => x.console.includes('$ sudo pwd'), 'sudo pwd ran', 3000); ok(s.screen === 'play', 'a form with nothing to choose runs at once, as root when sudo is on');
  await page.keyboard.press('KeyQ'); s = await until(page, (x) => x.screen === 'ring', 'ring'); ok(!s.sudo, 'sudo starts off again each time');
  await page.keyboard.press('Escape'); await until(page, (x) => x.screen === 'play', 'ring closes');
  await page.keyboard.press('KeyQ'); await until(page, (x) => x.screen === 'ring', 'ring');
  s = await L.click(page, 'cat'); ok(s.screen === 'ring' && s.ring.includes('README'), 'cat FILE asks which: the files here');
  s = await L.click(page, 'README', { to: 'dialog' }); ok(s.dialogTitle === 'README', 'picking README runs cat README'); await closeDialogs(page);
  await page.keyboard.press('KeyQ'); s = await until(page, (x) => x.screen === 'ring', 'ring');
  await page.keyboard.press('Escape'); s = await until(page, (x) => x.screen === 'play', 'ring closes'); ok(true, 'Esc closes the command builder');
  await page.keyboard.press('KeyH'); s = await until(page, (x) => x.screen === 'hint', 'hint'); ok(true, 'H opens a hint'); await page.keyboard.press('Escape'); await until(page, (x) => x.screen === 'play', 'hint closes');
  await page.keyboard.press('KeyB'); s = await until(page, (x) => x.screen === 'book', 'book'); ok(true, 'B opens the ability book'); await page.keyboard.press('Escape'); await until(page, (x) => x.screen === 'play', 'book closes');
  await page.keyboard.press('Escape'); s = await until(page, (x) => x.screen === 'menu', 'pause'); ok(true, 'Esc opens the pause menu'); await page.keyboard.press('Escape'); await until(page, (x) => x.screen === 'play', 'resume');
  s = await type(page, 'rm -rf /'); ok(s.console.some((l) => l.includes('bash: rm: command not found')), 'unknown commands answer like bash');
  s = await type(page, 'sudo rm -rf /'); ok(s.console.some((l) => l.includes('sudo: rm: command not found')), 'and like sudo, after sudo');
  // the world slows to a quarter while the prompt is open
  {
    await cmd(page, { cmd: 'teleport', x: 39, y: 28 }); await new Promise((r) => setTimeout(r, 300));
    const pos = async () => Object.fromEntries(L.mobs(await L.state(page), 'runaway').map((m) => [m.pid, [m.x, m.y]]));
    const moved = (a, b) => Object.keys(a).filter((k) => b[k]).reduce((t, k) => t + Math.hypot(a[k][0] - b[k][0], a[k][1] - b[k][1]), 0);
    let a = await pos(); await new Promise((r) => setTimeout(r, 1500)); const free = moved(a, await pos());
    await page.keyboard.press('Enter'); await new Promise((r) => setTimeout(r, 200)); a = await pos(); await new Promise((r) => setTimeout(r, 1500)); const typing = moved(a, await pos());
    ok(free > 1 && typing < free * 0.6, `runaways slow down while the prompt is open (moved ${free.toFixed(1)} tiles free, ${typing.toFixed(1)} while typing)`);
    await page.keyboard.press('Escape'); await new Promise((r) => setTimeout(r, 200)); await cmd(page, { cmd: 'teleport', x: 35, y: 38 }); await closeDialogs(page);
  }
  // touch pad
  s = await cmd(page, { cmd: 'pad', value: 'on' }); ok(s.pad, 'the on-screen pad can be turned on');
  // saves across reloads
  await cmd(page, { cmd: 'flag', value: 'read:README' }); await cmd(page, { cmd: 'screen', value: 'pause' });
  await page.reload(); await page.waitForFunction(() => window.userland && window.userland.ready, { timeout: 120000 });
  s = await cmd(page, { cmd: 'continue', n: 2 }); ok(s.learned.includes('ls') && s.flags.includes('read:README'), 'slot 2 continues with its commands and progress after a reload');
  // the full 3D look (shadows, glow, MSAA), as on a real GPU: the map is a real mesh, and both themes rebuild it without errors
  s = await cmd(page, { cmd: 'gfx', n: 2 }); const verts = +s.testResult.split(' ')[1]; ok(verts > 5000, `the map is built as a 3D mesh at full quality (${verts} vertices)`);
  for (const th of ['light', 'dark']) { s = await cmd(page, { cmd: 'theme', value: th }); await new Promise((r) => setTimeout(r, 400)); }
  s = await cmd(page, { cmd: 'gfx', n: 0 }); ok(s.theme === 'dark', 'the 3D world switches theme at full quality');
  // arrows keep walking after mouse use: a click on a button (or a command run from the builder) must not leave
  // keyboard focus in the UI, where the arrows would move focus and land in the prompt (Up = command history)
  {
    await closeDialogs(page); await cmd(page, { cmd: 'teleport', x: 41, y: 37 }); await new Promise((r) => setTimeout(r, 300));
    await page.keyboard.press('KeyQ'); await until(page, (x) => x.screen === 'ring', 'ring'); await L.click(page, 'pwd'); await until(page, (x) => x.screen === 'play', 'pwd ran');
    await L.click(page, '?'); await page.keyboard.press('Escape'); await until(page, (x) => x.screen === 'play', 'hint closes');
    const y0 = (await L.state(page)).y;
    for (let i = 0; i < 4; i++) { await page.keyboard.press('ArrowUp'); await new Promise((r) => setTimeout(r, 250)); }
    s = await L.state(page); ok(!s.promptOpen && s.y < y0 && s.promptText === '', `after clicking buttons, Up still walks up and never opens the prompt or recalls a command (y ${y0} -> ${s.y}, prompt "${s.promptText}" open ${s.promptOpen})`);
    for (let i = 0; i < 3; i++) { await page.keyboard.press('ArrowDown'); await new Promise((r) => setTimeout(r, 250)); }
    s = await L.state(page); ok(!s.promptOpen && s.y >= y0 - 1, `and Down walks back down (y ${s.y}, screen ${s.screen}, prompt ${s.promptOpen})`);
  }
  L.clean(page, 'ui'); await b.close(); L.done();
})().catch((e) => { console.error(e.message); process.exit(1); });
