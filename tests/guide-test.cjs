// The guide: a new player who does only what the Goal box says finishes the region. At every step the test reads
// the goal, walks to the yellow marker, presses "Type it for me" and Enter when the goal has a command, or E
// otherwise, and checks that the goal moves on. Also: the welcome, lessons, Easy and Expert.
const L = require('./lib.cjs');
const { ok, cmd, click, until, closeDialogs } = L;
const pause = (ms) => new Promise((r) => setTimeout(r, ms));
(async () => {
  const b = await L.launch(); const page = await L.open(b, { w: 1280, h: 800 });
  let s = await click(page, 'New game', { to: 'dialog' });
  ok(s.dialogTitle === 'Welcome to Userland', 'a new game opens with a welcome');
  const pages = [s.dialogText]; for (let i = 0; i < 6 && s.screen === 'dialog'; i++) { s = await click(page, /^(Next|OK)$/); if (s.screen === 'dialog') pages.push(s.dialogText); }
  ok(pages.length === 4 && /goal/i.test(pages.join(' ')) && s.screen === 'play', `the welcome has 4 pages, says what the goal is, and ends in play (${pages.length} pages)`);
  ok(s.easy && s.goal === 'get-cat' && /Pick up/.test(s.goalTitle) && s.goalHow.length > 10, 'Easy is the default; the Goal box shows the first goal and how to do it');
  ok(s.marker, 'a marker points at the goal');

  await cmd(page, { cmd: 'timescale', f: 2.5 }); // the world runs faster; the steps are the same
  const seen = []; let stuck = 0, last = '', guard = 0;
  const near = async (x, y) => { // walk onto the tile, or next to it when it's solid
    for (const [dx, dy] of [[0, 0], [0, 1], [-1, 0], [1, 0], [0, -1], [1, 1], [-1, 1]]) {
      const r = await cmd(page, { cmd: 'walkto', x: x + dx, y: y + dy });
      if (r.testResult === 'ok') { try { await until(page, (q) => !q.walking, 'walk to the marker', 20000); } catch { await cmd(page, { cmd: 'noop' }); } await pause(150); return dx === 0 && dy === 0 ? null : [dx, dy]; }
    }
    return 'nopath';
  };
  while (guard++ < 200) {
    s = await cmd(page, { cmd: 'noop' });
    if (s.screen === 'dialog') { await closeDialogs(page); continue; }
    if (s.screen === 'done') { await click(page, 'Keep exploring'); continue; }
    if (s.goal === 'all-done') break;
    if (process.env.GUIDE_LOG) console.log('step', guard, s.goal, s.goalCmd, s.x + ',' + s.y, s.map, '->', s.goalX + ',' + s.goalY);
    if (s.goal + s.goalCmd === last) { if (++stuck > 6) break; } else { stuck = 0; last = s.goal + s.goalCmd; if (!seen.includes(s.goal)) seen.push(s.goal); }
    const far = s.goalX >= 0 && s.goalMap === s.map && Math.abs(s.goalX - s.x) + Math.abs(s.goalY - s.y) > (!s.goalCmd ? 0 : /^kill /.test(s.goalCmd) ? 11 : 6);
    let side = null;
    if (far || (!s.goalCmd && s.goalX >= 0 && s.goalMap === s.map)) side = await near(s.goalX, s.goalY);
    s = await cmd(page, { cmd: 'noop' }); if (s.screen === 'dialog') { await closeDialogs(page); continue; }
    if (s.goalCmd && s.goal + s.goalCmd === last) {
      const has = (await L.buttons(page)).some((x) => x.t === 'Type it for me');
      if (has) { await click(page, 'Type it for me');
        // Unity fills the prompt on its next frame, which on a software-rendered runner can come after the
        // click's fixed wait, so wait (up to 5 s) for the prompt to change before checking what it says.
        let t = await cmd(page, { cmd: 'noop' }); for (let i = 0; i < 25 && !t.promptText; i++) { await pause(200); t = await cmd(page, { cmd: 'noop' }); } if (t.promptText !== s.goalCmd && !(/^kill \d+$/.test(s.goalCmd) && /^kill \d+$/.test(t.promptText))) { // moving targets: the nearest PID can change between reading and clicking
         ok(false, `Type it for me fills "${s.goalCmd}" (got "${t.promptText}")`); break; } await page.keyboard.press('Enter'); await pause(500); }
      else await L.type(page, s.goalCmd);
    } else if (side !== 'nopath') {
      if (side) await cmd(page, { cmd: 'face', n: side[1] === 1 ? 0 : side[1] === -1 ? 1 : side[0] === -1 ? 3 : 2 });
      await page.keyboard.press('KeyE'); await pause(400); // the game faces what you walked up to; E uses it
    }
    await pause(200);
  }
  s = await cmd(page, { cmd: 'noop' });
  ok(s.goal === 'all-done', `following only the Goal box finishes both regions (stopped at "${s.goal}" after ${seen.length} goals: ${seen.join(', ')})`);
  ok(seen.length >= 38, `the guide walks through every step (${seen.length} goals)`);
  await cmd(page, { cmd: 'timescale', f: 1 });
  ok(s.flags.includes('boss') && s.flags.includes('hydra-gone') && s.learned.length === 10, `all ten commands found, hungd running and the Bazaar clean (${s.learned.length})`);
  L.clean(page, 'guide'); await page.close();

  // lessons, tap-to-kill, Expert
  const p2 = await L.open(b, { w: 1280, h: 800 });
  await cmd(p2, { cmd: 'new', n: 1 }); await cmd(p2, { cmd: 'walkto', x: 38, y: 39 }); s = await until(p2, (q) => q.screen === 'dialog', 'lesson', 15000);
  ok(s.dialogTitle === 'New command: cat' && /inside a file/.test(s.dialogText), 'finding cat opens a lesson: what it does');
  s = await click(p2, /^(Next|OK)$/); ok(/Try it/.test(s.dialogText), 'the lesson\'s second page says how to try it here');
  await closeDialogs(p2);
  await cmd(p2, { cmd: 'learn', value: 'kill' }); await cmd(p2, { cmd: 'flag', value: 'read:README' }); await cmd(p2, { cmd: 'teleport', x: 39, y: 28 }); await pause(800);
  s = await cmd(p2, { cmd: 'noop' }); const r = s.mobs.find((m) => m.startsWith('runaway:'));
  const pid = r.split(':')[1];
  const box = await p2.evaluate(() => { const c = document.querySelector('canvas'); const b = c.getBoundingClientRect(); return [b.width, b.height]; });
  // click the runaway: find its screen spot by asking the game where the hero is; runaways move, so retry a few times
  let filled = false;
  for (let i = 0; i < 8 && !filled; i++) {
    const st = await cmd(p2, { cmd: 'noop' }); const m = st.mobs.find((q) => q.split(':')[1] === pid); if (!m) break;
    const [mx, my] = m.split(':')[2].split(',').map(Number); const pos = await cmd(p2, { cmd: 'screenpos', x: mx, y: my });
    const [sx, sy] = pos.testResult.split(',').map(Number); await p2.mouse.click(sx, sy); await pause(250);
    const t = await cmd(p2, { cmd: 'noop' }); filled = t.promptText === 'kill ' + pid; if (!filled) await p2.keyboard.press('Escape');
  }
  ok(filled, 'clicking a runaway puts "kill PID" in the prompt');
  for (let i = 0; i < 4; i++) { // back to plain play: close the prompt, or the menu if an Esc opened it
    const q = await cmd(p2, { cmd: 'noop' });
    if (q.screen !== 'play' || q.promptOpen) await p2.keyboard.press('Escape'); else break;
    await pause(200);
  }
  const x0 = (await cmd(p2, { cmd: 'teleport', x: 41, y: 37 })).x; await pause(300);
  const tgt = await cmd(p2, { cmd: 'screenpos', x: 44, y: 38 }); const [cx, cy] = tgt.testResult.split(',').map(Number);
  await p2.mouse.click(cx, cy); s = await until(p2, (q) => !q.walking && q.x === 44, 'click to walk', 8000); ok(s.x === 44 && s.y === 38, 'clicking the ground walks there');
  ok(s.mem === s.maxMem, 'Easy: runaways never cost memory');
  await cmd(p2, { cmd: 'screen', value: 'pause' }); await click(p2, 'Settings'); await click(p2, 'Easy'); s = await click(p2, 'Back', { to: 'menu' }); await click(p2, 'Resume');
  s = await cmd(p2, { cmd: 'noop' }); ok(!s.easy && /Press H/.test(s.goalHow) && !s.marker, 'Expert: the Goal box shows only the goal, no marker');
  L.clean(p2, 'guide extras'); await b.close(); L.done();
})().catch((e) => { console.error(e.message); process.exit(1); });
