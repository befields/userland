// Every button on every screen, clicked with the mouse as a player would, plus Esc on every screen and the sound a
// player hears. Each check says what the button must do. Music and sound effects are measured at the speakers.
const L = require('./lib.cjs');
const { ok, cmd, click, until, level, closeDialogs } = L;
const pause = (ms) => new Promise((r) => setTimeout(r, ms));
const heard = async (page, ms = 3000) => { const t0 = Date.now(); let p = 0; while (Date.now() - t0 < ms) { p = Math.max(p, await level(page, 500)); if (p > 0.02) return p; } return p; };
const esc = async (page) => { await page.keyboard.press('Escape'); await pause(350); return cmd(page, { cmd: 'noop' }); };
(async () => {
  const b = await L.launch();
  const page = await L.open(b, { w: 1280, h: 800, settings: { motion: false, music: true, sfx: true, motionSet: true } });
  let s = await L.state(page);
  ok(s.screen === 'title' && (await heard(page)) > 0.02, 'the title screen plays music');

  // ---- title ----
  s = await click(page, 'How to play'); ok(s.screen === 'help', 'title: How to play opens the guide');
  s = await click(page, 'Back'); ok(s.screen === 'title', 'how to play: Back returns to the title');
  s = await click(page, 'Command Book'); ok(s.screen === 'book', 'title: Command Book opens the book');
  s = await esc(page); ok(s.screen === 'title', 'book: Esc returns to the title');
  s = await click(page, 'Settings'); ok(s.screen === 'settings', 'title: Settings opens settings');
  // settings rows, in order: theme, motion, music, sound effects, pad (the quest has no difficulty: nothing in it can hurt you)
  const row = async (i) => { const bs = (await L.buttons(page)).filter((x) => x.t !== 'Back'); await page.mouse.click(bs[i].x, bs[i].y); await pause(400); return cmd(page, { cmd: 'noop' }); };
  ok(!/Difficulty/.test(s.screenText) && (await L.buttons(page)).filter((x) => x.t !== 'Back').length === 5, 'settings: five rows, no Difficulty (it changed nothing in the quest)');
  s = await row(0); ok(s.theme === 'light' && s.screen === 'settings', 'settings: the Theme button switches to light and stays in settings');
  s = await row(0); ok(s.theme === 'dark', 'settings: the Theme button switches back to dark');
  const m0 = s.motion; s = await row(1); ok(s.motion !== m0, 'settings: the Motion button toggles motion');
  s = await row(1); ok(s.motion === m0, 'settings: the Motion button toggles it back');
  s = await row(2); ok(!s.music && (await level(page)) < 0.005, 'settings: Music off silences the music at once');
  s = await row(2); { const lv = await heard(page); ok(s.music && lv > 0.02, `settings: Music on is heard at once, still in settings (music ${s.music}, level ${lv.toFixed(3)}, screen ${s.screen})`); }
  s = await row(3); ok(!s.sfx, 'settings: the Sound effects button turns effects off');
  s = await row(3); ok(s.sfx, 'settings: the Sound effects button turns them on');
  const padLabels = []; for (let i = 0; i < 3; i++) { await row(4); padLabels.push((await L.buttons(page)).filter((x) => x.t !== 'Back')[4].t); }
  ok(new Set(padLabels).size === 3, `settings: the pad button cycles three choices (${padLabels.join(', ')})`);
  s = await click(page, 'Back'); ok(s.screen === 'title', 'settings (after changing things): Back returns to the title');
  await click(page, 'Settings'); s = await esc(page); ok(s.screen === 'title', 'settings: Esc returns to the title');
  await page.reload(); await page.waitForFunction(() => window.userland && window.userland.ready, { timeout: 120000 });
  s = await L.state(page); ok(s.music && s.sfx && s.theme === 'dark', 'settings survive a reload');

  // ---- a new game ----
  s = await click(page, 'New game', { to: ['play', 'dialog'] }); ok(s.screen === 'play' || s.screen === 'dialog', 'title: New game starts slot 1');
  await closeDialogs(page); ok((await heard(page)) > 0.02, 'play: music plays in the world');
  s = await click(page, '?'); ok(s.screen === 'hint', 'top bar: ? opens a hint');
  s = await click(page, 'Back'); ok(s.screen === 'play', `hint from play: Back returns to the game (${s.screen})`);
  s = await click(page, 'Book'); ok(s.screen === 'book', 'top bar: Book opens the ability book');
  s = await esc(page); ok(s.screen === 'play', 'book from play: Esc returns to the game');
  s = await click(page, 'Menu'); ok(s.screen === 'menu', 'top bar: Menu opens the pause menu');
  ok((await heard(page)) > 0.02, 'pause menu: music keeps playing');
  s = await click(page, 'Resume'); ok(s.screen === 'play', 'menu: Resume returns to the game');
  // every menu item and its way back to the menu
  for (const [btn, scr] of [['Hint: where next?', 'hint'], ['Command Book', 'book'], ['Settings', 'settings'], ['How to play', 'help']]) {
    await click(page, 'Menu'); s = await click(page, btn); ok(s.screen === scr, `menu: ${btn} opens ${scr}`);
    if (scr === 'hint') { const t0 = (await L.buttons(page)).map((x) => x.t).join(); s = await click(page, 'Give me a nudge'); ok(s.screen === 'hint' && (await L.buttons(page)).map((x) => x.t).join() !== t0, 'hint: Give me a nudge shows the next step'); s = await click(page, 'Show the answer'); ok(s.screen === 'hint', 'hint: Show the answer shows the answer'); }
    if (scr === 'settings') { await row(2); await row(2); }
    s = await click(page, 'Back'); ok(s.screen === 'menu', `${scr} from the menu${scr === 'settings' ? ' (after changing a setting)' : ''}: Back returns to the menu`);
    s = await click(page, btn); s = await esc(page); ok(s.screen === 'menu', `${scr} from the menu: Esc returns to the menu`);
    s = await esc(page); ok(s.screen === 'play', 'menu: Esc returns to the game');
  }

  // ---- the on-screen pad ----
  await cmd(page, { cmd: 'pad', value: 'on' }); await pause(300);
  const pad = async (name, ms = 600) => { const bt = (await L.buttons(page)).find((x) => x.t === name); await page.mouse.move(bt.x, bt.y); await page.mouse.down(); await pause(ms); await page.mouse.up(); await pause(300); return cmd(page, { cmd: 'noop' }); };
  let x0 = (await L.state(page)).x; s = await pad('#pad-left'); ok(s.x < x0, 'pad: holding left walks left');
  x0 = s.x; s = await pad('#pad-right', 600); ok(s.x > x0, 'pad: holding right walks right');
  await cmd(page, { cmd: 'teleport', x: 41, y: 37 }); await pause(200); let y0 = (await L.state(page)).y; s = await pad('#pad-up', 600); ok(s.y < y0, 'pad: holding up walks up');
  y0 = s.y; s = await pad('#pad-down', 600); ok(s.y > y0, 'pad: holding down walks down');
  await cmd(page, { cmd: 'qgo', text: 'shrine-whoami' }); await pause(250);
  s = await click(page, 'Use', { to: 'talk' }); ok(s.screen === 'talk' && /whoami/.test(s.talk), 'pad: Use next to a shrine opens its terminal');
  ok(!(await L.buttons(page)).some((x) => x.t === 'Cmds'), 'pad: no command list');
  s = await click(page, 'Leave (Esc)', { to: 'play' }); ok(s.screen === 'play', 'terminal: Leave goes back to walking');
  await cmd(page, { cmd: 'pad', value: 'off' });
  // the pop-up terminal's buttons
  await cmd(page, { cmd: 'qopen', text: 'ghost' }); await pause(300);
  s = await click(page, 'Command Book'); ok(/Empty so far/.test(s.screenText), 'terminal: Command Book shows what you have learned (nothing yet)');
  await cmd(page, { cmd: 'qtype', text: 'help' }); s = await L.state(page); ok(/Commands in your Command Book: none yet/.test(s.talk), 'help lists the commands you can use (none yet)');
  await cmd(page, { cmd: 'qtype', text: 'whoami' }); await cmd(page, { cmd: 'qtype', text: 'clear' }); s = await click(page, 'Leave (Esc)', { to: 'play' });
  await cmd(page, { cmd: 'qopen', text: 'shrine-whoami' }); await pause(300); await cmd(page, { cmd: 'qtype', text: 'whoami' }); s = await click(page, 'Got it', { to: 'play' }); ok(s.screen === 'play' && s.learnedN === 1, 'shrine: Got it after learning');

  // ---- sound effects ----
  await click(page, 'Menu'); await click(page, 'Settings'); await row(2); await click(page, 'Back'); await click(page, 'Resume');
  ok((await level(page, 400)) < 0.005, 'with music off the world is quiet');
  await cmd(page, { cmd: 'face', n: 2 }); await cmd(page, { cmd: 'teleport', x: 35, y: 38 }); await cmd(page, { cmd: 'face', n: 2 });
  await cmd(page, { cmd: 'qopen', text: 'shrine-pwd' }); await pause(400); await page.keyboard.type('pwd'); const fx = level(page, 700); await page.keyboard.press('Enter'); ok((await fx) > 0.02, 'a sound effect plays when a command runs');
  await click(page, 'Got it', { to: 'play' }); await closeDialogs(page);
  await click(page, 'Menu'); await click(page, 'Settings'); await row(2); await click(page, 'Back'); await click(page, 'Resume');

  // ---- region done card ----
  await cmd(page, { cmd: 'screen', value: 'done' }); s = await L.state(page); ok(s.checkId === 'lv-pwd-what' && s.checkOptions.length >= 3 && /Area 1 clear/.test(s.screenText), 'area card: a question about what the area taught');
  s = await click(page, s.checkOptions[0]); ok(s.screen === 'done' && s.cardText.length > 0, 'done card: clicking an answer says right or not, and why');
  await page.mouse.move(640, 400); for (let i = 0; i < 6; i++) { await page.mouse.wheel({ deltaY: 600 }); await pause(250); }
  s = await click(page, 'Keep exploring', { to: 'play' }); ok(s.screen === 'play', 'area card: Keep exploring goes back to the game');
  await cmd(page, { cmd: 'screen', value: 'check:lv-dotdot' }); s = await L.state(page); ok(s.screen === 'check' && s.checkId === 'lv-dotdot', 'a check card opens');
  s = await click(page, s.checkOptions[0]); s = await click(page, 'Back to the game'); ok(s.screen === 'play', 'check card: answer, then Back to the game');

  // ---- save, title, continue, start over ----
  await click(page, 'Menu'); s = await click(page, 'Save and go to the title screen'); ok(s.screen === 'recap', 'menu: Save and go to the title screen shows what you take with you first');
  s = await click(page, 'Go to the title screen'); ok(s.screen === 'title', 'recap: Go to the title screen');
  ok((await L.buttons(page)).some((x) => x.t === 'Continue'), 'title: the saved slot offers Continue');
  s = await click(page, 'Continue'); ok(s.screen === 'play' && s.x === 35, 'title: Continue returns to where you saved');
  await click(page, 'Menu'); await click(page, 'Save and go to the title screen'); s = await esc(page); ok(s.screen === 'title', 'recap: Esc goes to the title');
  s = await click(page, 'Start over'); ok(s.screen === 'confirm', 'title: Start over asks first');
  s = await click(page, 'Keep it'); ok(s.screen === 'title' && (await L.buttons(page)).some((x) => x.t === 'Continue'), 'confirm: Keep it keeps the save');
  await click(page, 'Start over'); s = await esc(page); ok(s.screen === 'title', 'confirm: Esc keeps the save');
  await click(page, 'Start over'); s = await click(page, 'Yes, start over'); ok((s.screen === 'play' || s.screen === 'dialog') && s.x !== 35, 'confirm: Yes, start over starts again');
  L.clean(page, 'controls'); await b.close();

  // ---- booth ----
  const bb = await L.launch(); const bp = await L.open(bb, { w: 1280, h: 800, query: '?booth&test', settings: { motion: false, music: true, sfx: true, motionSet: true } });
  s = await L.state(bp); ok(s.screen === 'booth-attract', 'booth: opens on the attract screen');
  s = await click(bp, 'Play', { to: ['dialog', 'play'] }); ok(s.screen === 'dialog' || s.screen === 'play', 'booth: Play starts the route');
  await cmd(bp, { cmd: 'screen', value: 'booth-end' });
  for (const ch of 'ZEX') await click(bp, ch);
  await click(bp, 'Delete'); await click(bp, 'D');
  s = await click(bp, 'Save my time'); ok(s.screen === 'booth-thanks', 'booth end: letter buttons, Delete and Save my time');
  const board = JSON.parse(await bp.evaluate(() => localStorage.getItem('userland-booth'))); ok(board.rows.some((r) => r.i === 'ZED'), 'booth end: the typed initials (ZED) are on the board');
  await cmd(bp, { cmd: 'screen', value: 'booth-end' }); s = await click(bp, 'Skip'); ok(s.screen === 'booth-attract', 'booth end: Skip returns to the attract screen');
  await cmd(bp, { cmd: 'screen', value: 'booth-end' }); s = await esc(bp); ok(s.screen === 'booth-attract', 'booth end: Esc returns to the attract screen');
  await cmd(bp, { cmd: 'screen', value: 'staff' }); s = await L.state(bp); ok(s.screen === 'staff', 'booth: the staff menu opens');
  s = await click(bp, 'Set a staff PIN'); ok(s.screen === 'pin', 'staff: Set a staff PIN opens the PIN pad');
  for (const d of '2468') await click(bp, d, { wait: 150 }); s = await click(bp, 'OK');
  for (const d of '2468') await click(bp, d, { wait: 150 }); s = await click(bp, 'OK'); ok(s.screen === 'staff', 'pin pad: typing the PIN twice sets it');
  s = await click(bp, 'Back to the booth'); ok(s.screen === 'booth-attract', 'staff: Back to the booth');
  await bp.keyboard.down('Control'); await bp.keyboard.down('Alt'); await pause(150); await bp.keyboard.down('KeyS'); await pause(150); await bp.keyboard.up('KeyS'); await bp.keyboard.up('Alt'); await bp.keyboard.up('Control');
  s = await until(bp, (q) => q.screen === 'pin', 'PIN pad after Ctrl+Alt+S', 4000); ok(s.screen === 'pin', 'Ctrl+Alt+S asks for the PIN once one is set'); await pause(500); // the pad finishes opening before a person taps it
  // tap at a person's pace: each digit shows on the pad (one more dot) before the next tap
  const tapPin = async (digits) => { for (let i = 0; i < digits.length; i++) { await click(bp, digits[i], { wait: 150 }); await until(bp, (q) => ((q.screenText || '').match(/•/g) || []).length === i + 1, `PIN digit ${i + 1} shows`, 3000); } };
  await tapPin('1111'); s = await click(bp, 'OK'); ok(s.screen === 'pin' && /Wrong PIN/.test(s.screenText), 'pin pad: a wrong PIN stays on the pad and says so');
  await click(bp, 'Del'); await tapPin('2468'); s = await click(bp, 'OK'); ok(s.screen === 'staff', `pin pad: the right PIN opens the staff menu (${s.screen}: ${(s.screenText || '').slice(0, 80)})`);
  s = await click(bp, "Clear today's top 10"); const b2 = JSON.parse(await bp.evaluate(() => localStorage.getItem('userland-booth'))); ok(b2.rows.length === 0, "staff: Clear today's top 10 empties the board");
  s = await click(bp, /^Sound: /); ok(!s.music && !s.sfx, 'staff: the Sound button turns sound off');
  s = await click(bp, /^Sound: /); ok(s.music && s.sfx, 'staff: the Sound button turns it back on');
  s = await click(bp, 'Leave booth mode'); ok(s.screen === 'title' && !s.booth, 'staff: Leave booth mode goes to the title');
  L.clean(bp, 'booth controls'); await bb.close(); L.done();
})().catch((e) => { console.error(e.message); process.exit(1); });
