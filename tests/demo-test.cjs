// Attract (demo) mode: ?demo=1 plays a real new game within a few seconds (the hero learns pwd and answers the
// ghost) with the DEMO label, label=0 hides it, any key or click goes back to the title without starting a game,
// nothing is saved, it is silent, 20 s idle on the title starts it, and Pause motion keeps it from starting by
// itself (?demo=1 still works).
const L = require('./lib.cjs');
const { ok, cmd, until, state } = L;
const pause = (ms) => new Promise((r) => setTimeout(r, ms));
const dump = (page) => page.evaluate(() => JSON.stringify(Object.keys(localStorage).sort().map((k) => [k, localStorage.getItem(k)])));
const STORE = { 'userland-example': 'kept' };

(async () => {
  const b = await L.launch();

  // ---------------------------------------------------------------- ?demo=1 (Pause motion is on: the tests' default settings)
  {
    const page = await L.open(b, { w: 1280, h: 720, query: '?test&demo=1', store: STORE });
    const before = await dump(page);
    let s = await state(page);
    // the demo starts only from the title, 2 s after it shows; on a slow runner those 2 s can pass while open()
    // measures the frame rate, so the demo may already be playing here
    ok(!s.motion && (s.screen === 'title' || (s.demo && s.demoLoop)), `demo=1 starts from the title with Pause motion on (${s.demo ? 'already playing' : s.screen})`);
    s = await until(page, (q) => q.demo, 'the demo to start', 30000);
    ok(s.demo && s.demoLoop && s.screen !== 'title', `gameplay starts within a few seconds (${s.screen}, looping)`);
    ok(s.demoLabel, 'the DEMO label shows');
    ok(s.locked, 'storage is locked while it plays');
    const at = `${s.x},${s.y}`;
    s = await until(page, (q) => `${q.x},${q.y}` !== at, 'the hero to walk', 30000);
    ok(true, `the hero walks (${at} → ${s.x},${s.y})`);
    s = await until(page, (q) => q.learnedN >= 1 || !q.demo, 'pwd learned', 120000);
    ok(s.demo && s.flags.includes('q:learn:pwd'), 'the demo learns pwd at its shrine, typed in the terminal (real progress in the real game)');
    s = await until(page, (q) => q.seals >= 1 || !q.demo, 'the first seal', 120000);
    ok(s.demo && s.seals === 1, 'then answers the lost ghost with pwd: a seal breaks');
    // Enter would press New game or a plate button: during the demo it only ends the demo
    await page.keyboard.press('Enter');
    s = await until(page, (q) => !q.demo, 'the demo to end', 5000);
    ok(s.screen === 'title', `a key press returns to the title at once (${s.screen})`);
    await pause(1200); s = await cmd(page, { cmd: 'noop' });
    ok(s.screen === 'title' && !s.demo, `that key does not also start a game (${s.screen})`);
    ok(!s.demoLabel, 'the label is gone on the title');
    await pause(3500); s = await state(page);
    ok(s.screen === 'title' && !s.demo, 'after an input the loop stops (still on the title)');
    ok(await dump(page) === before, 'localStorage is unchanged after the demo (no save slot, no settings)');
    L.clean(page, 'demo=1'); await page.close();
  }

  // ---------------------------------------------------------------- label=0
  {
    const page = await L.open(b, { w: 1280, h: 720, query: '?test&demo=1&label=0' });
    const s = await until(page, (q) => q.demo, 'the demo to start', 30000);
    ok(s.demo && !s.demoLabel, 'label=0 hides the label');
    L.clean(page, 'label=0'); await page.close();
  }

  // ---------------------------------------------------------------- idle on the title, with motion and sound on
  {
    const page = await L.open(b, { w: 1280, h: 720, settings: { motion: true, music: true, sfx: true, motionSet: true }, store: STORE });
    const before = await dump(page);
    let s = await state(page);
    ok(s.screen === 'title' && !s.demo && !s.locked, 'a normal page stays on the title and is not locked');
    ok(await L.level(page) > 0.001, 'the title plays its music (sound is on)');
    await page.mouse.move(100, 100); await page.mouse.move(130, 110); await pause(300); // moving the mouse restarts the idle clock
    await cmd(page, { cmd: 'demoidle', f: 18.5 }); await pause(400); s = await state(page);
    ok(!s.demo && s.screen === 'title', 'not yet after 19 s idle');
    await cmd(page, { cmd: 'demoidle', f: 2 });
    s = await until(page, (q) => q.demo, 'the idle demo', 10000);
    ok(s.demo && !s.demoLoop && s.locked, '20 s idle on the title starts the demo (not looping, storage locked)');
    await pause(1500);
    ok(await L.level(page, 1500) < 0.001, 'the demo is silent even with sound on');
    await page.mouse.click(640, 360);
    s = await until(page, (q) => !q.demo, 'the demo to end', 5000);
    ok(s.screen === 'title', `a click returns to the title (${s.screen})`);
    await pause(1200); s = await cmd(page, { cmd: 'noop' });
    ok(s.screen === 'title' && !s.locked, `that click presses nothing on the title, and storage is unlocked (${s.screen})`);
    ok(await dump(page) === before, 'localStorage is unchanged after an idle demo');
    L.clean(page, 'idle'); await page.close();
  }

  // ---------------------------------------------------------------- Pause motion (and reduced motion, which turns it on)
  {
    const page = await L.open(b, { w: 1280, h: 720 });
    await cmd(page, { cmd: 'demoidle', f: 60 }); await pause(1200);
    const s = await state(page);
    ok(s.screen === 'title' && !s.demo, 'with Pause motion on, the idle demo does not start by itself');
    L.clean(page, 'pause motion'); await page.close();
  }

  await b.close(); L.done();
})().catch((e) => { console.error(e.message); process.exit(1); });
