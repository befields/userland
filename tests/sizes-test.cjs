// The size matrix: every screen at every size from a 390 x 844 phone to 2560 x 1440, in one theme
// (node tests/sizes-test.cjs dark|light). Nothing may be cut off, run off the edge, or drop below 12 px.
const L = require('./lib.cjs');
const { ok, cmd } = L;
const theme = process.argv[2] || 'dark';
const SIZES = [[390, 844], [844, 390], [768, 1024], [1024, 768], [1366, 768], [1440, 900], [1920, 1080], [2560, 1440]];
const SCREENS = ['play', 'see', 'challenge', 'dialog', 'less', 'title', 'pause', 'book', 'hint', 'settings', 'help', 'done', 'booth-end', 'check:lv-dotdot', 'recap', 'loss'];
const SHOOT = new Set(['play', 'see', 'challenge', 'dialog', 'less', 'title', 'book', 'done', 'booth-end', 'check:lv-dotdot', 'recap']);
const out = process.env.USERLAND_SHOTS || require('path').join(require('os').homedir(), '.cache/userland-build/shots');
const wait = (ms) => new Promise((r) => setTimeout(r, ms));
(async () => {
  require('fs').mkdirSync(out, { recursive: true });
  const b = await L.launch(); const page = await L.open(b, { w: 1440, h: 900 });
  await cmd(page, { cmd: 'theme', value: theme });
  for (const [w, h] of SIZES) {
    for (const pad of w < 1100 ? ['off', 'on'] : ['off']) {
      await page.setViewport({ width: w, height: h }); await wait(500);
      for (const sc of SCREENS) {
        await cmd(page, { cmd: 'new', n: 1 }); await cmd(page, { cmd: 'pad', value: pad });
        if (sc === 'play') await L.type(page, 'whoamii');
        else if (sc === 'see') { await cmd(page, { cmd: 'level', n: 2 }); await L.closeDialogs(page); await L.type(page, 'ls'); }
        else if (sc === 'challenge') { await cmd(page, { cmd: 'level', n: 3 }); await L.closeDialogs(page); await cmd(page, { cmd: 'lstep', n: 4 }); await cmd(page, { cmd: 'coachhint' }); }
        else if (sc === 'dialog') await cmd(page, { cmd: 'level', n: 2 });
        else if (sc === 'less') { await cmd(page, { cmd: 'level', n: 3 }); await L.closeDialogs(page); await L.type(page, 'cd garden'); await L.type(page, 'less plants.txt'); }
        else if (sc === 'recap' || sc === 'loss') { await cmd(page, { cmd: 'flag', value: 'lvl-done:1,miss:lv-pwd' }); await cmd(page, { cmd: 'screen', value: sc }); }
        else if (!['play', 'see', 'challenge', 'dialog', 'less'].includes(sc)) await cmd(page, { cmd: 'screen', value: sc });
        await wait(350);
        const s = await cmd(page, { cmd: 'dumpui' });
        const label = `${sc} ${w}x${h} ${theme}${pad === 'on' ? ' with pad' : ''}`;
        ok(s.screen === (sc === 'pause' ? 'menu' : sc === 'see' || sc === 'challenge' ? 'play' : sc === 'loss' ? 'recap' : sc.startsWith('check') ? 'check' : sc), `${label}: shows`);
        ok(s.testResult === '', `${label}: nothing cut off, off the edge or too small ${s.testResult}`);
        if (SHOOT.has(sc) && (pad === 'off' || sc === 'play')) await L.shot(page, `${out}/${sc.replace(':', '-')}-${w}x${h}-${theme}${pad === 'on' ? '-pad' : ''}.jpg`);
      }
    }
  }
  L.clean(page, `sizes ${theme}`); await b.close(); L.done();
})().catch((e) => { console.error(e.message); process.exit(1); });
