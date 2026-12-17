// The guide, and why following it alone is not enough. A new player who does only what the Goal box shows gets the
// whole command (and "Type it for me") the first time each command form is needed; after that the box shows only
// the form (kill PID), and the incident at the end of each region shows nothing at all. So:
//   1. doing only what the Goal box says stalls at the first goal whose form was used before, and never wins;
//   2. a player who fills in the forms they've learned (here the test supplies the value, as a player who remembers
//      the form would) walks every goal, solves both incidents with no steps, and finishes both regions;
//   3. a mistake gets a why card, and the same idea comes back as a question after the next goal (the comeback);
//   4. the end card teaches on a loss and on quitting: what you can now do, what you missed and the right way,
//      a cheat sheet and the next step. Also: the welcome, lessons, Easy and Expert.
const L = require('./lib.cjs');
const { ok, cmd, click, until, closeDialogs } = L;
const pause = (ms) => new Promise((r) => setTimeout(r, ms));
const has = (s, f) => s.flags.includes(f);
const PLACEHOLDER = /\b(FILE|PID|PGID|UNIT|DIR|WORD|NAME|PACKAGE|ID|SCRIPT)\b|_{2,}/;
(async () => {
  const b = await L.launch(); const page = await L.open(b, { w: 1280, h: 800 });
  let s = await click(page, 'New game', { to: 'dialog' });
  ok(s.dialogTitle === 'Welcome to Userland', 'a new game opens with a welcome');
  const pages = [s.dialogText]; for (let i = 0; i < 8 && s.screen === 'dialog'; i++) { s = await click(page, /^(Next|OK)$/); if (s.screen === 'dialog') pages.push(s.dialogText); }
  const welcome = pages.join(' ');
  ok(pages.length === 5 && /goal/i.test(welcome) && /learn to/.test(welcome) && /only its form/.test(welcome) && s.screen === 'play', `the welcome has 5 pages: the goal, what you'll learn at home, and that the help fades (${pages.length} pages)`);
  ok(s.easy && s.goal === 'get-cat' && /Pick up/.test(s.goalTitle) && s.goalHow.length > 10, 'Easy is the default; the Goal box shows the first goal and how to do it');
  ok(s.marker, 'a marker points at the goal');

  await cmd(page, { cmd: 'timescale', f: 2.5 }); // the world runs faster; the steps are the same
  const near = async (x, y) => { // walk onto the tile, or next to it when it's solid
    for (const [dx, dy] of [[0, 0], [0, 1], [-1, 0], [1, 0], [0, -1], [1, 1], [-1, 1]]) {
      const r = await cmd(page, { cmd: 'walkto', x: x + dx, y: y + dy });
      if (r.testResult === 'ok') { try { await until(page, (q) => !q.walking, 'walk to the marker', 20000); } catch { await cmd(page, { cmd: 'noop' }); } await pause(150); return dx === 0 && dy === 0 ? null : [dx, dy]; }
    }
    return 'nopath';
  };
  const typeIt = async (want) => { // press "Type it for me", wait for the prompt to fill, press Enter
    await click(page, 'Type it for me');
    // Unity fills the prompt on its next frame, which on a software-rendered runner can come after the click's
    // fixed wait, so wait (up to 5 s) for the prompt to change before checking what it says.
    let t = await cmd(page, { cmd: 'noop' }); for (let i = 0; i < 25 && !t.promptText; i++) { await pause(200); t = await cmd(page, { cmd: 'noop' }); }
    const fine = t.promptText === want || (/^kill \d+$/.test(want) && /^kill \d+$/.test(t.promptText)); // moving targets: the nearest PID can change
    if (fine) { await page.keyboard.press('Enter'); await pause(500); }
    return fine ? true : t.promptText;
  };
  // the incidents: what a player who learned the region does, with nothing in the Goal box
  const incident1 = async () => {
    await L.type(page, 'systemctl status exit'); await L.type(page, 'journalctl -u exit');
    const q = await L.type(page, 'sudo ss -ltnp'); const spid = q.flags.find((f) => f.startsWith('inc1:pid=')).split('=')[1];
    const st = L.mobs(q, 'stray')[0]; if (st) await L.walk(page, st.x, st.y + 1, 'near the stray');
    await L.type(page, 'kill ' + spid); return L.type(page, 'sudo systemctl restart exit');
  };
  const incident2 = async () => {
    await L.type(page, 'systemctl status lantern'); await L.type(page, 'dnf provides /usr/share/lantern/wicks.conf');
    await L.type(page, 'sudo dnf install lantern-wicks'); return L.type(page, 'sudo systemctl restart lantern');
  };

  const seen = [], typedIt = [], faded = [], incidents = []; let stuck = 0, last = '', guard = 0, mode = 'box', stall = null;
  while (guard++ < 260) {
    s = await cmd(page, { cmd: 'noop' });
    if (s.screen === 'dialog' || s.screen === 'check') { await closeDialogs(page); continue; }
    if (s.screen === 'done') { if (s.checkId) await cmd(page, { cmd: 'answer', n: 0 }); await click(page, 'Keep exploring'); continue; }
    if (s.goal === 'all-done') break;
    if (process.env.GUIDE_LOG) console.log('step', guard, mode, s.goal, s.goalCmd, s.x + ',' + s.y, s.map, '->', s.goalX + ',' + s.goalY);
    if (s.goal + s.goalCmd === last) { if (++stuck > 6) break; } else { stuck = 0; last = s.goal + s.goalCmd; if (!seen.includes(s.goal)) seen.push(s.goal); }
    const btn = (await L.buttons(page)).some((x) => x.t === 'Type it for me');
    if (s.goal.startsWith('incident')) {
      ok(s.goalTag === 'INCIDENT' && !s.goalCmd && !btn && !s.marker && !PLACEHOLDER.test(s.goalHow), `${s.goal}: the Goal box says what failed, and gives no command, form, marker or Type it`);
      incidents.push(s.goal); await (s.goal === 'incident1' ? incident1() : incident2()); continue;
    }
    if (s.goalCmd && !s.goalHow.includes('Type  ' + s.goalCmd) && !s.goalHow.includes('before:')) { await pause(300); continue; } // the box redraws next frame
    if (s.goalCmd && !s.goalHow.includes('Type  ' + s.goalCmd)) { // used before: only the form
      const form = (s.goalHow.split('before:')[1] || '').trim();
      ok(!btn && /You've done this before/.test(s.goalHow) && PLACEHOLDER.test(form) && !s.goalHow.includes(s.goalCmd), `${s.goal}: used before, so the box shows only the form, with no Type it ("${form}")`);
      if (!faded.includes(s.goalUse)) faded.push(s.goalUse);
      if (mode === 'box') { // the box alone: type exactly what it shows; the goal must not move on
        await L.type(page, form); await closeDialogs(page);
        stall = { goal: s.goal, form, moved: (await cmd(page, { cmd: 'noop' })).goal !== s.goal };
        mode = 'learner'; continue;
      }
    }
    const far = s.goalX >= 0 && s.goalMap === s.map && Math.abs(s.goalX - s.x) + Math.abs(s.goalY - s.y) > (!s.goalCmd ? 0 : /^kill /.test(s.goalCmd) ? 11 : 6);
    let side = null;
    if (far || (!s.goalCmd && s.goalX >= 0 && s.goalMap === s.map)) side = await near(s.goalX, s.goalY);
    s = await cmd(page, { cmd: 'noop' }); if (s.screen !== 'play') { await closeDialogs(page); continue; }
    if (s.goal + s.goalCmd !== last) continue;
    if (s.goalCmd && s.goalHow.includes('Type  ' + s.goalCmd)) {
      if (!(await L.buttons(page)).some((x) => x.t === 'Type it for me')) { await L.type(page, s.goalCmd); continue; } // its command isn't found yet
      const r = await typeIt(s.goalCmd); if (r !== true) { ok(false, `Type it for me fills "${s.goalCmd}" (got "${r}")`); break; }
      if (s.goalUse && !typedIt.includes(s.goalUse + '#' + s.goal)) typedIt.push(s.goalUse + '#' + s.goal);
    } else if (s.goalCmd) {
      await L.type(page, s.goalCmd); // the learner fills in the form
    } else if (s.goal === 'impostor' && has(s, 'term-caught')) {
      await L.type(page, 'kill -9 31337'); // the why card said TERM can be caught; KILL can't
    } else if (side !== 'nopath') {
      if (side) await cmd(page, { cmd: 'face', n: side[1] === 1 ? 0 : side[1] === -1 ? 1 : side[0] === -1 ? 3 : 2 });
      await page.keyboard.press('KeyE'); await pause(400); // the game faces what you walked up to; E uses it
    }
    await pause(200);
  }
  s = await cmd(page, { cmd: 'noop' });
  ok(stall && !stall.moved && stall.goal !== 'all-done', `doing only what the Goal box says stalls at "${stall && stall.goal}": the box shows "${stall && stall.form}", and typing that does nothing`);
  ok(s.goal === 'all-done', `filling in the forms you've learned finishes both regions (stopped at "${s.goal}" after ${seen.length} goals: ${seen.join(', ')})`);
  ok(incidents.includes('incident1') && incidents.includes('incident2') && has(s, 'inc1-fixed') && has(s, 'inc2-fixed'), 'both incidents were solved with nothing in the Goal box');
  const forms = typedIt.map((x) => x.split('#')[0]);
  ok(new Set(forms).size === forms.length && forms.length >= 12, `"Type it for me" appeared only the first time each form was needed (${forms.length} forms: ${forms.join(', ')})`);
  ok(faded.length >= 8, `after that, the box showed only the form (${faded.length} forms: ${faded.join(', ')})`);
  ok(seen.length >= 40, `the guide walks through every step (${seen.length} goals)`);
  await cmd(page, { cmd: 'timescale', f: 1 });
  ok(has(s, 'boss') && has(s, 'hydra-gone') && s.learned.length === 11, `all eleven commands found, hungd running and the Bazaar clean (${s.learned.length})`);
  L.clean(page, 'guide'); await page.close();

  // lessons, tap-to-kill, the comeback, quitting, Expert, a loss
  const p2 = await L.open(b, { w: 1280, h: 800 });
  await cmd(p2, { cmd: 'new', n: 1 }); await cmd(p2, { cmd: 'walkto', x: 38, y: 39 }); s = await until(p2, (q) => q.screen === 'dialog', 'lesson', 15000);
  ok(s.dialogTitle === 'New command: cat' && /inside a file/.test(s.dialogText), 'finding cat opens a lesson: what it does');
  s = await click(p2, /^(Next|OK)$/); ok(/Try it/.test(s.dialogText), 'the lesson\'s second page says how to try it here');
  await closeDialogs(p2);
  await cmd(p2, { cmd: 'learn', value: 'kill' }); await cmd(p2, { cmd: 'flag', value: 'read:README' }); await cmd(p2, { cmd: 'teleport', x: 39, y: 28 }); await pause(800);
  s = await cmd(p2, { cmd: 'noop' }); const pid = L.mobs(s, 'runaway')[0].pid;
  let filled = false;
  for (let i = 0; i < 8 && !filled; i++) { // runaways move, so retry a few times
    const st = await cmd(p2, { cmd: 'noop' }); const m = L.mobs(st, 'runaway').find((q) => q.pid === pid); if (!m) break;
    const pos = await cmd(p2, { cmd: 'screenpos', x: m.x, y: m.y });
    const [sx, sy] = pos.testResult.split(',').map(Number); await p2.mouse.click(sx, sy); await pause(250);
    const t = await cmd(p2, { cmd: 'noop' }); filled = t.promptText === 'kill ' + pid; if (!filled) await p2.keyboard.press('Escape');
  }
  ok(filled, 'clicking a runaway puts "kill PID" in the prompt');
  for (let i = 0; i < 4; i++) { // back to plain play: close the prompt, or the menu if an Esc opened it
    const q = await cmd(p2, { cmd: 'noop' });
    if (q.screen !== 'play' || q.promptOpen) await p2.keyboard.press('Escape'); else break;
    await pause(200);
  }
  // the comeback: a miss now, the same idea as a question after the next goal, and once more after a wrong answer
  s = await L.type(p2, 'kill'); ok(s.screen === 'dialog' && s.dialogTitle === "Why that didn't work" && /PID/.test(s.dialogText), 'a mistake (kill with no PID) opens a why card');
  await pause(5000); s = await cmd(p2, { cmd: 'noop' }); ok(s.screen === 'dialog', 'the why card is still there after 5 s: it waits until the player moves on'); await closeDialogs(p2);
  s = await cmd(p2, { cmd: 'noop' }); ok(s.screen === 'play' && !s.checkId, 'no question yet: it comes back after the next goal');
  await cmd(p2, { cmd: 'flag', value: 'garden-clear' }); s = await until(p2, (q) => q.screen === 'check', 'the comeback question', 5000);
  ok(s.checkId === 'nopid' && s.checkOptions.length >= 3, 'after the next goal, the missed idea comes back as a question');
  s = await cmd(p2, { cmd: 'answer', n: 1 }); ok(s.cardText.some((t) => /^Not quite/.test(t) && /Right:/.test(t)), 'a wrong answer says why it is wrong and gives the right one');
  s = await cmd(p2, { cmd: 'noop' }); if (s.screen !== 'play') await closeDialogs(p2);
  await cmd(p2, { cmd: 'learn', value: 'ls' }); s = await until(p2, (q) => q.screen === 'check', 'the second try', 5000);
  ok(s.checkId === 'nopid', 'after a wrong answer, the question comes back once more after the next goal');
  s = await cmd(p2, { cmd: 'answer', n: 0 }); ok(has(s, 'fixed:kill-nopid'), 'answering it right marks the idea as fixed');
  // quitting: the end card teaches
  await cmd(p2, { cmd: 'screen', value: 'pause' }); s = await click(p2, 'Save and go to the title screen', { to: 'recap' });
  ok(/You can now/.test(s.screenText) && /Right: /.test(s.screenText) && /Cheat sheet/.test(s.screenText) && /Next in the arcade/.test(s.screenText),
    'quitting shows what you can now do, what you missed with the right answer and why, a cheat sheet and the next step');
  s = await click(p2, 'Go to the title screen', { to: 'title' }); await cmd(p2, { cmd: 'continue', n: 1 }); await closeDialogs(p2);
  await cmd(p2, { cmd: 'teleport', x: 41, y: 37 }); await pause(300);
  const tgt = await cmd(p2, { cmd: 'screenpos', x: 44, y: 38 }); const [cx, cy] = tgt.testResult.split(',').map(Number);
  await p2.mouse.click(cx, cy); s = await until(p2, (q) => !q.walking && q.x === 44, 'click to walk', 8000); ok(s.x === 44 && s.y === 38, 'clicking the ground walks there');
  ok(s.mem === s.maxMem, 'Easy: runaways never cost memory');
  await cmd(p2, { cmd: 'screen', value: 'pause' }); await click(p2, 'Settings'); await click(p2, 'Easy'); s = await click(p2, 'Back', { to: 'menu' }); await click(p2, 'Resume');
  s = await cmd(p2, { cmd: 'noop' }); ok(!s.easy && /Press H/.test(s.goalHow) && !s.marker && !(await L.buttons(p2)).some((x) => x.t === 'Type it for me'), 'Expert: the Goal box shows only the goal, no marker, no Type it');
  // a loss on Expert: the end card still teaches. Runaways are back in the garden on a fresh slot.
  await cmd(p2, { cmd: 'new', n: 2 }); await closeDialogs(p2); await cmd(p2, { cmd: 'learn', value: 'cat,kill' }); await cmd(p2, { cmd: 'flag', value: 'read:README' });
  await L.type(p2, 'kill'); await closeDialogs(p2); await cmd(p2, { cmd: 'timescale', f: 2.5 });
  let lost = null;
  for (let i = 0; i < 150 && !lost; i++) {
    const q = await cmd(p2, { cmd: 'noop' }); if (q.screen === 'recap') { lost = q; break; }
    if (q.screen === 'dialog' || q.screen === 'check') { await closeDialogs(p2); continue; }
    const r = L.mobs(q, 'runaway')[0]; await cmd(p2, { cmd: 'teleport', x: r ? r.x : 39, y: r ? r.y : 28 });
    await pause(400);
  }
  ok(lost && /Out of memory/.test(lost.screenText) && /You can now/.test(lost.screenText) && /Right: /.test(lost.screenText) && /Next in the arcade/.test(lost.screenText),
    'running out of memory shows the teaching end card: what you can do, what you missed and the right way, the next step');
  await cmd(p2, { cmd: 'timescale', f: 1 });
  s = await click(p2, 'Try again', { to: 'play' }); ok(s.screen === 'play' && s.mem === s.maxMem, 'Try again goes back to the game with full memory');
  L.clean(p2, 'guide extras'); await b.close(); L.done();
})().catch((e) => { console.error(e.message); process.exit(1); });
