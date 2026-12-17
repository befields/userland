// The size matrix: every screen at every size from a 390 x 844 phone to 2560 x 1440, in one theme
// (node tests/sizes-test.cjs dark|light). Nothing may be cut off, run off the edge, or drop below 12 px.
const L = require('./lib.cjs');
const { ok, cmd } = L;
const theme = process.argv[2] || 'dark';
const SIZES = [[390, 844], [844, 390], [768, 1024], [1024, 768], [1366, 768], [1440, 900], [1920, 1080], [2560, 1440]];
const SCREENS = ['play', 'dialog', 'ring', 'title', 'pause', 'book', 'hint', 'settings', 'help', 'done', 'done-bazaar', 'bazaar', 'booth-end', 'check:status', 'recap', 'loss', 'incident'];
const SHOOT = new Set(['bazaar', 'play', 'dialog', 'ring', 'title', 'book', 'booth-end', 'check:status', 'recap', 'incident']);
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
        await cmd(page, { cmd: 'learn', value: 'cat,kill,ls,chmod,cd,grep' }); await cmd(page, { cmd: 'teleport', x: 35, y: 38 }); await cmd(page, { cmd: 'face', n: 2 });
        if (sc === 'dialog') await L.type(page, 'cat README');
        else if (sc === 'play') { await L.type(page, 'ls -a'); await L.type(page, 'pwd'); }
        else if (sc === 'bazaar') { await cmd(page, { cmd: 'learn', value: 'rpm,dnf' }); await cmd(page, { cmd: 'flag', value: 'boss,rpmq,pkg:ferry,fog-gone,pkg:keyring' }); await L.type(page, 'cd /usr'); await cmd(page, { cmd: 'teleport', x: 23, y: 12 }); await L.type(page, 'rpm -q libmoss'); }
        else if (sc === 'done-bazaar') { await cmd(page, { cmd: 'flag', value: 'boss,hydra-gone' }); await cmd(page, { cmd: 'screen', value: 'done' }); }
        else if (sc === 'incident') { await cmd(page, { cmd: 'learn', value: 'systemctl,journalctl,ss' }); await cmd(page, { cmd: 'flag', value: 'boss,inc1' }); await L.type(page, 'cd /etc/systemd/system'); await L.closeDialogs(page); await cmd(page, { cmd: 'teleport', x: 19, y: 6 }); await L.type(page, 'systemctl status exit'); }
        else if (sc === 'recap' || sc === 'loss') { await L.type(page, 'kill'); await L.closeDialogs(page); await L.type(page, 'grep vault'); await L.closeDialogs(page); await cmd(page, { cmd: 'screen', value: sc }); }
        else if (sc !== 'play') await cmd(page, { cmd: 'screen', value: sc });
        await wait(350);
        const s = await cmd(page, { cmd: 'dumpui' });
        const label = `${sc} ${w}x${h} ${theme}${pad === 'on' ? ' with pad' : ''}`;
        ok(s.screen === (sc === 'pause' ? 'menu' : sc === 'done-bazaar' ? 'done' : sc === 'bazaar' || sc === 'incident' ? 'play' : sc === 'loss' ? 'recap' : sc.startsWith('check') ? 'check' : sc), `${label}: shows`);
        ok(s.testResult === '', `${label}: nothing cut off, off the edge or too small ${s.testResult}`);
        if (SHOOT.has(sc) && (pad === 'off' || sc === 'play')) await L.shot(page, `${out}/${sc.replace(':', '-')}-${w}x${h}-${theme}${pad === 'on' ? '-pad' : ''}.jpg`);
      }
    }
  }
  L.clean(page, `sizes ${theme}`); await b.close(); L.done();
})().catch((e) => { console.error(e.message); process.exit(1); });
