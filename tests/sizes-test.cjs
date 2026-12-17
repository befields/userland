// The size matrix: every screen at every size from a 390 x 844 phone to 2560 x 1440, in one theme
// (node tests/sizes-test.cjs dark|light). Nothing may be cut off, run off the edge, or drop below 12 px.
const L = require('./lib.cjs');
const { ok, cmd } = L;
const theme = process.argv[2] || 'dark';
const SIZES = [[390, 844], [844, 390], [768, 1024], [1024, 768], [1366, 768], [1440, 900], [1920, 1080], [2560, 1440]];
const SCREENS = ['play', 'dialog', 'ring', 'plate', 'title', 'pause', 'book', 'hint', 'settings', 'help', 'done', 'booth-end', 'check:plate', 'recap', 'loss', 'incident'];
const SHOOT = new Set(['play', 'dialog', 'ring', 'plate', 'title', 'book', 'done', 'booth-end', 'check:plate', 'recap', 'incident']);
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
        await cmd(page, { cmd: 'teleport', x: 35, y: 38 }); await cmd(page, { cmd: 'face', n: 2 });
        const plate = async (x, y, f) => { await cmd(page, { cmd: 'teleport', x, y }); await cmd(page, { cmd: 'face', n: f }); await cmd(page, { cmd: 'act' }); await wait(200); };
        if (sc === 'dialog') { await cmd(page, { cmd: 'act' }); await wait(400); await page.keyboard.press('Enter'); await wait(300); }
        else if (sc === 'ring') await cmd(page, { cmd: 'act' });
        else if (sc === 'plate') { await cmd(page, { cmd: 'flag', value: 'read:README,seen:keys' }); await plate(46, 38, 0); await L.click(page, '+', { nth: 1 }); }
        else if (sc === 'incident') { await cmd(page, { cmd: 'flag', value: 'read:README,seen:keys,door-open,inc-a1' }); await plate(32, 40, 2); await L.click(page, 'deploy.sh belongs to root'); }
        else if (sc === 'recap' || sc === 'loss') { await cmd(page, { cmd: 'flag', value: 'read:README,seen:keys,door-open,used:perm-x,used:perm-owner,miss:too-much,due:too-much=1' }); await cmd(page, { cmd: 'screen', value: sc }); }
        else if (sc === 'done') { await cmd(page, { cmd: 'flag', value: 'read:README,seen:keys,door-open,inc-a1,inc-a1-fixed,used:perm-owner,used:perm-x,used:perm-group,used:inc-a1,gate-ok,used:perm-order' }); await cmd(page, { cmd: 'screen', value: 'done' }); }
        else if (sc !== 'play') await cmd(page, { cmd: 'screen', value: sc });
        await wait(350);
        const s = await cmd(page, { cmd: 'dumpui' });
        const label = `${sc} ${w}x${h} ${theme}${pad === 'on' ? ' with pad' : ''}`;
        ok(s.screen === (sc === 'pause' ? 'menu' : sc === 'plate' || sc === 'incident' ? 'ring' : sc === 'loss' ? 'recap' : sc.startsWith('check') ? 'check' : sc), `${label}: shows`);
        ok(s.testResult === '', `${label}: nothing cut off, off the edge or too small ${s.testResult}`);
        if (SHOOT.has(sc) && (pad === 'off' || sc === 'play')) await L.shot(page, `${out}/${sc.replace(':', '-')}-${w}x${h}-${theme}${pad === 'on' ? '-pad' : ''}.jpg`);
      }
    }
  }
  L.clean(page, `sizes ${theme}`); await b.close(); L.done();
})().catch((e) => { console.error(e.message); process.exit(1); });
