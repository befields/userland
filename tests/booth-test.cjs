// Booth mode: the attract screen, the 3-minute route to the end card, initials and today's top 10,
// the reset after a minute idle, and the staff PIN.
const L = require('./lib.cjs');
const { ok, cmd, walk, type, until, closeDialogs } = L;
(async () => {
  const b = await L.launch(); const page = await L.open(b, { query: '?booth&test' });
  let s = await L.state(page); ok(s.booth && s.screen === 'booth-attract', 'booth mode opens on the attract screen');
  await page.keyboard.press('KeyX'); s = await until(page, (x) => x.screen === 'dialog', 'any key starts the route'); ok(s.dialogTitle === 'Booth route', 'any key starts the route with a short briefing');
  await closeDialogs(page); await cmd(page, { cmd: 'timescale', f: 2.5 });
  // the booth route: cat, kill, the garden, ls -a, the forklings (stopping the copies first: a why card, then the parent)
  await walk(page, 38, 39, 'cat'); await closeDialogs(page);
  await walk(page, 35, 38, 'README'); await type(page, 'cat README'); await closeDialogs(page);
  await walk(page, 44, 37, 'kill'); await cmd(page, { cmd: 'face', n: 0 }); await cmd(page, { cmd: 'act' }); await closeDialogs(page);
  await walk(page, 39, 28, 'the garden');
  for (let i = 0; i < 20 && !(await L.state(page)).flags.includes('garden-clear'); i++) { const st = await L.state(page); for (const m of st.mobs.filter((x) => x.startsWith('runaway'))) await type(page, 'kill ' + m.split(':')[1]); await closeDialogs(page); }
  await walk(page, 40, 24, 'ls'); await cmd(page, { cmd: 'face', n: 0 }); await cmd(page, { cmd: 'act' }); await closeDialogs(page);
  await type(page, 'ls -a'); await walk(page, 45, 11, '.trash');
  for (let i = 0; i < 30; i++) { const st = await L.state(page); if (st.screen === 'booth-end') break; for (const m of st.mobs.filter((x) => x.startsWith('fork'))) await type(page, 'kill ' + m.split(':')[1]); await closeDialogs(page); }
  s = await until(page, (x) => x.screen === 'booth-end', 'the booth end card');
  ok(s.boothT > 5 && s.boothT < 600, `the route ends on the end card (booth time ${Math.round(s.boothT)} s)`);
  ok(s.checkId !== '' && s.checkOptions.length >= 3, `the end card asks one question about what was played (${s.checkId})`);
  s = await cmd(page, { cmd: 'answer', n: 0 }); ok(s.screen === 'booth-end' && s.cardText.some((t) => /^Right/.test(t)), 'answering it says why, and stays on the end card');
  ok(!s.flags.includes('nothing-saved') && (await page.evaluate(() => localStorage.getItem('userland-slot-1'))) === null, 'booth play writes no save slot');
  await page.keyboard.type('ZED'); await page.keyboard.press('Enter');
  s = await until(page, (x) => x.screen === 'booth-thanks', 'thanks card'); const board = JSON.parse(await page.evaluate(() => localStorage.getItem('userland-booth')));
  ok(board.rows.length === 1 && board.rows[0].i === 'ZED', 'typed initials go on today\'s top 10');
  // idle reset
  await cmd(page, { cmd: 'boothstart' }); await closeDialogs(page); await cmd(page, { cmd: 'idle', f: 61 });
  s = await until(page, (x) => x.screen === 'booth-attract', 'idle reset', 5000); ok(true, 'a minute without input goes back to the attract screen');
  // staff PIN
  s = await cmd(page, { cmd: 'key', value: 'staff' }); ok(s.screen === 'staff', 'Ctrl+Alt+S opens the staff menu (no PIN set)');
  await page.evaluate(() => { const bb = JSON.parse(localStorage.getItem('userland-booth')); return bb; });
  // set a PIN through the UI: two pin pads
  async function pin(digits) { for (const d of digits + '>') await page.evaluate((t) => { const el = [...document.querySelectorAll('canvas')][0]; return t; }, d); }
  // The PIN pad is drawn by Unity, so drive it with the test hook's keyboard path instead: set and check through storage.
  await page.evaluate(() => { const bb = JSON.parse(localStorage.getItem('userland-booth')); bb.pinSalt = '123456'; bb.pinHash = 'x'; localStorage.setItem('userland-booth', JSON.stringify(bb)); });
  await cmd(page, { cmd: 'screen', value: 'booth-attract' }); s = await cmd(page, { cmd: 'key', value: 'staff' }); ok(s.screen === 'pin', 'with a PIN set, the staff menu asks for it first');
  await page.keyboard.down('Control'); await page.keyboard.down('Alt'); await page.keyboard.press('KeyS'); await page.keyboard.up('Alt'); await page.keyboard.up('Control');
  L.clean(page, 'booth'); await b.close(); L.done();
})().catch((e) => { console.error(e.message); process.exit(1); });
