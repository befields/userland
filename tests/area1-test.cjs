// Inside Linux, Area 1: who can use a file. Played the way a player would: walk up, press E or click, pick a
// lock or an answer on the lock plate. Wrong locks say why on the plate and come back later as a question;
// the incident gives no steps; the gate needs the right row; the end card teaches. Nothing is typed.
const L = require('./lib.cjs');
const { ok, cmd, click, until, closeDialogs } = L;
const pause = (ms) => new Promise((r) => setTimeout(r, ms));
const has = (s, f) => s.flags.includes(f);
(async () => {
  const b = await L.launch(); const page = await L.open(b, { w: 1280, h: 800 });
  let s = await click(page, 'New game', { to: 'dialog' });
  const pages = [s.dialogText]; for (let i = 0; i < 6 && s.screen === 'dialog'; i++) { s = await click(page, /^(Next|OK)$/); if (s.screen === 'dialog') pages.push(s.dialogText); }
  ok(pages.length === 3 && /lock plate/.test(pages.join(' ')) && !/command/i.test(pages.join(' ')), `the welcome is 3 short pages about lock plates, with no commands (${pages.length} pages)`);
  ok(s.goal === 'a1-readme' && s.marker, 'the first goal is the README stone, with a marker');
  ok(!(await L.buttons(page)).some((x) => /^(Cmds|Type)$/.test(x.t)), 'no command or typing buttons anywhere');
  await page.keyboard.press('Enter'); await pause(300); s = await cmd(page, { cmd: 'noop' }); ok(!s.promptOpen && s.screen === 'play', 'Enter opens no prompt');
  await page.keyboard.press('KeyQ'); await pause(300); s = await cmd(page, { cmd: 'noop' }); ok(s.screen === 'play', 'Q opens no command list');

  // 1. README, by keyboard only: E opens the plate, Enter presses its focused button
  await L.walk(page, 35, 38, 'next to README');
  await page.keyboard.press('KeyE'); s = await until(page, (q) => q.screen === 'ring', 'the README plate', 4000);
  ok(s.ringTitle === 'README' && /-rw-r--r--/.test(s.ringLine) && s.ring.includes('Read it') && /Owner: you/.test(s.ringSub), `E shows README's lock plate: owner you, -rw-r--r-- (${s.ringLine})`);
  await pause(200); await page.keyboard.press('Enter'); s = await until(page, (q) => q.screen === 'dialog', 'README text', 4000);
  ok(s.dialogTitle === 'README' && /owner/.test(s.dialogText), 'Enter on the focused button reads it: the README explains owners and plates');
  await closeDialogs(page); s = await until(page, (q) => q.goal === 'a1-keys', 'next goal', 4000); ok(has(s, 'read:README'), 'reading it moves the goal on');

  // 2. root's chest: read-only plate, Permission denied
  await L.walk(page, 44, 37, 'next to the chest');
  await page.keyboard.press('KeyE'); s = await until(page, (q) => q.screen === 'ring', 'the chest plate', 4000);
  ok(s.ringTitle === 'keys.txt' && /Owner: root/.test(s.ringSub) && /-rw-------/.test(s.ringLine) && !s.ring.some((x) => x.startsWith('lock')), 'the chest belongs to root, -rw-------, and you can\'t change its locks');
  ok(has(s, 'seen:keys'), 'reading its plate is the goal');
  await page.keyboard.press('Escape'); await until(page, (q) => q.screen === 'play', 'plate closes', 3000);

  // 3. door.sh: wrong locks first (write, then the group's run), then everyone's would be too much, then yours
  await L.walk(page, 46, 38, 'next to door.sh');
  await page.keyboard.press('KeyE'); s = await until(page, (q) => q.screen === 'ring', 'door.sh plate', 4000);
  ok(s.ringTitle === 'door.sh' && ['lock 02', 'lock 11', 'lock 12', 'lock 21', 'lock 22'].every((x) => s.ring.includes(x)), `door.sh's shut locks can be opened (${s.ring.join(' ')})`);
  s = await click(page, '+', { nth: 1 }); ok(has(s, 'miss:write-not-run') && !has(s, 'door-open') && s.screen === 'ring', 'a write lock: the plate says why, the door stays shut, and the card waits');
  s = await click(page, '+', { nth: 2 }); ok(has(s, 'miss:owner-row') && !has(s, 'door-open'), 'the group\'s run lock on your own file: only your row counts, still shut');
  s = await click(page, '+', { nth: 0 }); ok(has(s, 'door-open') && /-rwxr--r--/.test(s.ringLine) && /chmod u\+x door\.sh/.test(s.ringLine), `your run lock opens the door, and the footnote says chmod u+x (${s.ringLine})`);
  ok(!has(s, 'miss:too-much'), 'no "too much" mistake for the right lock');
  await page.keyboard.press('Escape');

  // the incident: no steps, no marker
  s = await until(page, (q) => q.screen === 'dialog' && q.dialogTitle === 'Incident', 'the incident', 6000);
  await closeDialogs(page); s = await cmd(page, { cmd: 'noop' });
  if (s.screen === 'check') { ok(true, `a missed idea came back as a question (${s.checkId})`); await cmd(page, { cmd: 'answer', n: 0 }); await closeDialogs(page); s = await cmd(page, { cmd: 'noop' }); }
  ok(s.goal === 'a1-incident' && s.goalTag === 'INCIDENT' && !s.marker && !/chmod|g\+x|group row/.test(s.goalHow), `the incident's Goal box gives no steps and no marker ("${s.goalHow}")`);
  await L.walk(page, 31, 38, 'next to the message'); await page.keyboard.press('KeyE'); s = await until(page, (q) => q.screen === 'dialog', 'message', 4000);
  ok(/Permission denied/.test(s.dialogText) && /web/.test(s.dialogText), 'clue: the teammate\'s message'); await closeDialogs(page);
  await L.walk(page, 33, 39, 'next to the team board'); await page.keyboard.press('KeyE'); s = await until(page, (q) => q.screen === 'dialog', 'board', 4000);
  ok(/Group web: you, your teammate/.test(s.dialogText), 'clue: the team board'); await closeDialogs(page);
  await L.walk(page, 32, 40, 'next to deploy.sh'); await page.keyboard.press('KeyE'); s = await until(page, (q) => q.screen === 'ring', 'deploy.sh plate', 4000);
  ok(/Why\?/.test(s.ringSub) && s.ring.includes('The group row has no run lock') && !s.ring.some((x) => x.startsWith('lock')), 'deploy.sh asks why first; the locks wait');
  s = await click(page, 'deploy.sh belongs to root'); ok(has(s, 'miss:cause') && s.ring.includes('The group row has no run lock'), 'a wrong cause: the plate says why (the owner is you)');
  s = await click(page, 'The group row has no run lock'); ok(s.ring.includes('lock 12') && s.ring.includes('lock 22'), 'the right cause: now the locks open');
  s = await click(page, '+', { nth: 1 }); ok(has(s, 'inc-a1-fixed') && /chmod g\+x deploy\.sh/.test(s.ringLine) && !has(s, 'miss:too-much'), `the group's run lock fixes it (${s.ringLine})`);
  await page.keyboard.press('Escape'); await pause(400);
  for (let i = 0; i < 3; i++) { s = await cmd(page, { cmd: 'noop' }); if (s.screen === 'check') { await cmd(page, { cmd: 'answer', n: 0 }); await closeDialogs(page); } else if (s.screen !== 'play') await closeDialogs(page); await pause(300); }

  // the gate: solid until the plate is read; which row?
  s = await cmd(page, { cmd: 'walkto', x: 37, y: 31 }); ok(s.testResult !== 'ok', 'the gardeners\' gate is shut: no path into the garden');
  await cmd(page, { cmd: 'noop' });
  await page.keyboard.press('KeyH'); s = await until(page, (q) => q.screen === 'hint', 'hint', 3000); ok(/root/.test(s.screenText), 'H asks a question about the gate'); await page.keyboard.press('Escape'); await until(page, (q) => q.screen === 'play', 'hint closes', 3000);
  await L.walk(page, 39, 35, 'next to the gate plate'); await page.keyboard.press('KeyE'); s = await until(page, (q) => q.screen === 'ring', 'gate plate', 4000);
  ok(s.ringTitle === 'garden-gate' && /-rwxr-x---/.test(s.ringLine) && s.ring.includes('Group (gardeners)') && !/← you/.test(s.ringSub), 'the gate asks which row is yours, without marking it');
  s = await click(page, 'Everyone'); ok(has(s, 'miss:wrong-row') && !has(s, 'gate-ok'), 'Everyone is the wrong row: the plate says why');
  s = await click(page, 'Group (gardeners)'); ok(has(s, 'gate-ok') && s.ring.includes('Go through'), 'the group row is right');
  s = await click(page, 'Go through', { to: 'done' });
  ok(s.screen === 'done' && /Home is yours/.test(s.screenText) && /You can now/.test(s.screenText) && /Right: /.test(s.screenText) && s.checkId === 'plate', 'the end card: what you can now do, what you missed with the right way, and one last question');
  s = await cmd(page, { cmd: 'answer', n: 1 }); ok(s.cardText.some((t) => /^Not quite/.test(t) && /Right:/.test(t)), 'a wrong last answer says why and gives the right one');
  s = await click(page, 'Keep exploring', { to: 'play' }); ok(s.goal === 'all-done', 'Area 1 done');
  await pause(500); s = await cmd(page, { cmd: 'noop' });
  if (s.screen === 'check') { ok(['least', 'group-row'].includes(s.checkId), `a mistake from this area comes back as a question (${s.checkId})`); await cmd(page, { cmd: 'answer', n: 0 }); await closeDialogs(page); }
  await page.keyboard.press('KeyB'); s = await until(page, (q) => q.screen === 'book', 'book', 3000);
  ok(/chmod u\+x door\.sh/.test(s.screenText) && /chmod g\+x deploy\.sh/.test(s.screenText) && !/\?\?\?/.test(s.screenText), 'B lists everything learned, with the real commands');
  await page.keyboard.press('Escape');
  L.clean(page, 'area1'); await page.close();

  // tap to use: clicking a thing walks up to it and opens its plate; too much on deploy.sh is a mistake that comes back
  const p2 = await L.open(b, { w: 1280, h: 800 });
  await cmd(p2, { cmd: 'new', n: 2 }); await closeDialogs(p2);
  await pause(800); let tapped = null;
  for (let i = 0; i < 3 && !tapped; i++) { // a slow first frame can drop a click
    const pos = await cmd(p2, { cmd: 'screenpos', x: 34, y: 38 }); const [sx, sy] = pos.testResult.split(',').map(Number);
    await p2.mouse.click(sx, sy); try { tapped = await until(p2, (q) => q.screen === 'ring', 'tap opens the plate', 8000); } catch { s = await L.state(p2); console.log('tap', i, sx, sy, s.screen, s.x, s.y, s.walking); }
  }
  ok(tapped && tapped.ringTitle === 'README', 'clicking the stone walks up to it and opens its plate');
  await p2.keyboard.press('Escape');
  await cmd(p2, { cmd: 'flag', value: 'read:README,seen:keys,door-open,inc-a1' }); await cmd(p2, { cmd: 'teleport', x: 32, y: 40 }); await cmd(p2, { cmd: 'face', n: 2 }); await pause(300);
  await p2.keyboard.press('KeyE'); s = await until(p2, (q) => q.screen === 'ring', 'deploy plate', 4000);
  s = await click(p2, 'The group row has no run lock'); s = await click(p2, '+', { nth: 3 });
  ok(has(s, 'inc-a1-fixed') && has(s, 'miss:too-much') && /chmod o\+x/.test(s.ringLine), 'everyone\'s run lock works, but it\'s too much: a mistake');
  await p2.keyboard.press('Escape'); s = await until(p2, (q) => q.screen === 'check', 'the comeback', 6000);
  ok(s.checkId === 'least', 'after the next goal, "the smallest lock" comes back as a question');
  s = await cmd(p2, { cmd: 'answer', n: 0 }); ok(has(s, 'fixed:too-much'), 'answering it right marks it fixed');
  L.clean(p2, 'area1 tap'); await b.close(); L.done();
})().catch((e) => { console.error(e.message); process.exit(1); });
