// Every screen and every state of the pop-up box, in the dark and the light theme, on a laptop and a phone: each piece
// of text must be legible against what's really behind it (the game's own checker, LegibilityReport: WCAG 4.5:1, or 3:1
// for large text; text over the 3D world must pass over both a dark and a light scene). The ui group runs it; it also
// runs on its own by name: node tests/run-all.cjs legibility. SHOTS=1 prints a screenshot of each screen (IMG name base64).
const L = require('./lib.cjs');
const { ok, cmd, until } = L;
const pause = (ms) => new Promise((r) => setTimeout(r, ms));

async function sweep(page, tag) {
  const fails = []; let checked = 0, screens = 0;
  const check = async (name) => {
    await pause(450); const s = await cmd(page, { cmd: 'legible' }); const [head, ...bad] = s.testResult.split('\n');
    checked += parseInt(head, 10) || 0; screens++; if (process.env.DEBUG) console.log('DBG', tag, name, s.screen, head);
    for (const b of bad) fails.push(`${tag} · ${name}: ${b}`);
    if (process.env.SHOTS) { const buf = await page.screenshot({ type: 'png' }); console.log(`IMG ${tag}-${name} ${Buffer.from(buf).toString('base64')}`); }
    return s;
  };
  const scr = async (value, name = value) => { await cmd(page, { cmd: 'screen', value }); return check(name); };
  const open = async (id) => { await cmd(page, { cmd: 'closeall' }); await cmd(page, { cmd: 'qgo', text: id }); await pause(150); await cmd(page, { cmd: 'qopen', text: id }); await until(page, (q) => q.screen === 'talk', `${id} opens`, 4000); };
  const say = (text) => cmd(page, { cmd: 'qtype', text });

  await cmd(page, { cmd: 'screen', value: 'title' }); await check('title');
  await scr('help'); await scr('settings'); await scr('book', 'book-title');
  await cmd(page, { cmd: 'screen', value: 'title' }); await pause(300);
  if ((await L.buttons(page)).some((x) => x.t === 'Start over')) { let c = await L.click(page, 'Start over', { to: 'confirm' }); if (c.screen === 'confirm') await check('confirm'); }
  await cmd(page, { cmd: 'new', n: 1 }); await cmd(page, { cmd: 'closeall' }); await cmd(page, { cmd: 'welcome' }); await until(page, (q) => q.screen === 'dialog', 'the welcome', 8000);
  await check('welcome-dialog');
  await cmd(page, { cmd: 'closeall' }); await pause(300); await check('play-area1');
  await scr('hint'); await scr('pause', 'menu'); await scr('book', 'book-empty');
  // the box: a shrine, before and after; an obstacle before its shrine, a wrong answer, the box's Command Book
  await open('shrine-pwd'); await check('shrine'); await say('ls'); await check('shrine-wrong'); await say('pwd'); await check('shrine-learned');
  await open('ghost'); await say('whoami'); await check('obstacle-wrong'); await cmd(page, { cmd: 'qbook' }); await check('obstacle-book');
  await open('gate'); await check('gate-locked');
  await open('crate'); await check('obstacle-before-shrine');
  // a later area: a file stone, the pager, the gate, the boss, and every area card
  await cmd(page, { cmd: 'qarea', n: 3 }); await cmd(page, { cmd: 'closeall' }); await check('play-area3');
  await open('file:/home/you/.trash/note.txt'); await say('cat note.txt'); await check('file-stone');
  await say('less journal.txt'); await check('pager'); await cmd(page, { cmd: 'qquit' }); await check('after-pager');
  await cmd(page, { cmd: 'qarea', n: 8 }); await cmd(page, { cmd: 'closeall' }); await check('play-area8');
  await open('a8-gate'); await check('gate-sealed-8');
  await open('a8-boss'); await say('whoami'); await check('boss-wrong');
  for (let n = 1; n <= 10; n++) {
    await cmd(page, { cmd: 'closeall' }); await cmd(page, { cmd: 'qdone', n }); await pause(300); let s = await check(`card-${n}`);
    if (s.checkId) { await cmd(page, { cmd: 'answer', n: n % 2 ? 1 : 0 }); await check(`card-${n}-answered`); }
  }
  await cmd(page, { cmd: 'closeall' }); await check('play-clear'); await scr('book', 'book-full');
  await cmd(page, { cmd: 'qarea', n: 6 }); await cmd(page, { cmd: 'closeall' }); await check('play-marsh');
  await cmd(page, { cmd: 'qarea', n: 4 }); await check('area-intro-dialog'); await cmd(page, { cmd: 'closeall' }); await check('play-library');
  await cmd(page, { cmd: 'qarea', n: 5 }); await cmd(page, { cmd: 'closeall' }); await check('play-workshop');
  await cmd(page, { cmd: 'qarea', n: 9 }); await cmd(page, { cmd: 'closeall' }); await check('play-proc');
  await cmd(page, { cmd: 'qarea', n: 10 }); await cmd(page, { cmd: 'closeall' }); await check('play-vault');
  await cmd(page, { cmd: 'pad', value: 'on' }); await check('play-pad'); await cmd(page, { cmd: 'pad', value: 'off' });
  await scr('recap'); await scr('booth-attract'); await scr('booth-end'); await scr('staff');
  return { fails, checked, screens };
}

async function run(page) {
  const all = [];
  for (const theme of ['dark', 'light']) {
    for (const [w, h] of [[1280, 800], [390, 844]]) {
      await page.setViewport({ width: w, height: h }); await pause(400);
      await cmd(page, { cmd: 'theme', value: theme });
      all.push([`${theme} ${w}x${h}`, await sweep(page, `${theme} ${w}x${h}`)]);
    }
  }
  // every thing in every area, on a phone (the tightest view): no two labels in the world cover each other
  await page.setViewport({ width: 390, height: 844 }); await pause(400); await cmd(page, { cmd: 'theme', value: 'dark' });
  { const fails = []; let screens = 0;
    for (let n = 1; n <= 10; n++) {
      await cmd(page, { cmd: 'new', n: 1 }); await cmd(page, { cmd: 'closeall' }); if (n > 1) await cmd(page, { cmd: 'qarea', n }); await cmd(page, { cmd: 'closeall' });
      const ids = (await cmd(page, { cmd: 'qspots', n })).testResult.split(',');
      for (const id of ids) { await cmd(page, { cmd: 'qgo', text: id }); await pause(350); const s = await cmd(page, { cmd: 'legible' }); screens++; for (const b of s.testResult.split('\n').slice(1)) fails.push(`area ${n} at ${id}: ${b}`); }
    }
    all.push(['world labels, every thing, 390x844', { fails: [...new Set(fails)], checked: 0, screens }]); }
  for (const [tag, r] of all) console.log(`${tag}: ${r.checked} texts on ${r.screens} screens, ${r.fails.length} illegible${r.fails.length ? '\n  ' + r.fails.join('\n  ') : ''}`);
  for (const [tag, r] of all) ok(r.fails.length === 0, `${tag}: ${r.checked} texts on ${r.screens} screens are legible`);
  return all;
}
module.exports = { run };

if (require.main === module) (async () => {
  const b = await L.launch(); const page = await L.open(b, { w: 1280, h: 800 });
  process.exitCode = 0; let failed = false;
  try { await run(page); } catch (e) { failed = true; console.error(e.message); }
  L.clean(page, 'legibility'); await b.close(); L.done(); if (failed) process.exit(1);
})().catch((e) => { console.error(e.message); process.exit(1); });
