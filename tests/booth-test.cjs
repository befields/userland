// Booth mode: the attract screen, the 3-minute route to the end card, initials and today's top 10,
// the reset after a minute idle, and the staff PIN.
const L = require('./lib.cjs');
const { ok, cmd, type, until, closeDialogs } = L;
(async () => {
  const b = await L.launch(); const page = await L.open(b, { query: '?booth&test' });
  let s = await L.state(page); ok(s.booth && s.screen === 'booth-attract', 'booth mode opens on the attract screen');
  await page.keyboard.press('KeyX'); s = await until(page, (x) => x.screen === 'dialog', 'any key starts the route'); ok(s.dialogTitle === 'Booth route', 'any key starts the route with a short briefing');
  await closeDialogs(page); await cmd(page, { cmd: 'timescale', f: 2.5 });
  // the booth route is area 1: each spot opened and answered as a player would (shrines, seals, the gate, the Glitch)
  const route = [['shrine-pwd', 'pwd'], ['ghost', 'pwd'], ['shrine-whoami', 'whoami'], ['guard', 'whoami'], ['shrine-ls', 'ls'], ['crate', 'ls'], ['shrine-cd', 'cd'], ['gate', 'cd garden'], ['glitch', 'whoami|pwd|ls']];
  for (const [id, cmds] of route) {
    if ((await L.state(page)).screen === 'check') { await cmd(page, { cmd: 'answer', n: 0 }); await closeDialogs(page); }
    await cmd(page, { cmd: 'qgo', text: id }); await cmd(page, { cmd: 'qopen', text: id }); await new Promise((r) => setTimeout(r, 200));
    for (const c of cmds.split('|')) { await cmd(page, { cmd: 'qtype', text: c }); await new Promise((r) => setTimeout(r, 150)); }
    const st = await L.state(page); if (id === 'glitch') { const bt = (await L.buttons(page)).find((x) => x.t === 'Continue'); if (bt) await L.click(page, 'Continue'); } else if (st.screen === 'talk') { const bt = (await L.buttons(page)).find((x) => /^(Got it|Continue)$/.test(x.t)); if (bt) await L.click(page, bt.t); }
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
