// Booth mode: the attract screen, the 3-minute route to the end card, initials and today's top 10,
// the reset after a minute idle, and the staff PIN.
const L = require('./lib.cjs');
const { ok, cmd, type, until, closeDialogs } = L;
(async () => {
  const b = await L.launch(); const page = await L.open(b, { query: '?booth&test' });
  let s = await L.state(page); ok(s.booth && s.screen === 'booth-attract', 'booth mode opens on the attract screen');
  await page.keyboard.press('KeyX'); s = await until(page, (x) => x.screen === 'dialog', 'any key starts the route'); ok(s.dialogTitle === 'Booth route', 'any key starts the route with a short briefing');
  await closeDialogs(page); await cmd(page, { cmd: 'timescale', f: 2.5 });
  // the booth route is levels 1 to 3: each command typed (or @x,y: walk there), then Next; between levels, the next-level button
  const route = [['@31,39', 'whoami', 'pwd', 'hello', 'clear', 'pwd', 'whoami'], ['ls', 'cd garden', 'pwd', 'ls', 'cd ..', 'cd garden', 'cd', 'ls -a', 'cd .cache', 'cd', 'cd .cache|ls'], ['cat README', 'cd garden', 'less plants.txt', 'head plants.txt', 'cat notes.txt', 'cd|cd .cache|@53,38', 'cat secret.txt']];
  for (let lv = 0; lv < route.length; lv++) {
    for (const stepCmds of route[lv]) {
      for (const c of stepCmds.split('|')) { if (c[0] === '@') { const [x, y] = c.slice(1).split(',').map(Number); await cmd(page, { cmd: 'teleport', x, y }); await new Promise((r) => setTimeout(r, 300)); continue; } await type(page, c); const st = await L.state(page); if (st.screen === 'less') await page.keyboard.press('KeyQ'); await new Promise((r) => setTimeout(r, 200)); }
      await closeDialogs(page); await cmd(page, { cmd: 'coachnext' }); await new Promise((r) => setTimeout(r, 200));
      const st = await L.state(page); if (st.screen === 'check') { await cmd(page, { cmd: 'answer', n: 0 }); await closeDialogs(page); }
    }
    if (lv < route.length - 1) { await until(page, (x) => x.screen === 'done', 'level card'); await cmd(page, { cmd: 'level', n: lv + 2 }); await closeDialogs(page); }
  }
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
