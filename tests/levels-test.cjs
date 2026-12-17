// Area 1 as a free-roaming quest, played with real keys: walk with the arrows, walk into a shrine to learn a command,
// walk into something in your way and answer its question in the pop-up terminal, break the three seals, open the
// garden gate with cd, beat the Glitch. Nothing on screen asks you to type outside the pop-up terminal. Then areas 2 to 10
// (areas-test.cjs).
const L = require('./lib.cjs');
const { ok, cmd, click, until } = L;
const pause = (ms) => new Promise((r) => setTimeout(r, ms));
const talk = (s) => { const [title, ask, note, out] = (s.talk || '').split('|'); return { title, ask: ask || '', note: note || '', out: out || '' }; };
(async () => {
  const b = await L.launch(); const page = await L.open(b, { w: 1280, h: 800 });
  // walk into the thing above (the test puts you right below it): the pop-up terminal opens
  const bump = async (id, what) => { await cmd(page, { cmd: 'qgo', text: id }); await pause(250); await page.keyboard.down('ArrowUp'); await pause(220); await page.keyboard.up('ArrowUp'); return until(page, (q) => q.screen === 'talk', `walking into ${what} opens the terminal`, 4000); };
  const answer = async (text) => { await pause(200); await page.keyboard.type(text); await page.keyboard.press('Enter'); await pause(350); return cmd(page, { cmd: 'noop' }); };
  const leave = async (label = 'Continue') => { await click(page, label); return until(page, (q) => q.screen === 'play', 'back to walking', 3000); };

  let s = await click(page, 'New game', { to: 'dialog' });
  const pages = [s.dialogText]; for (let i = 0; i < 8 && s.screen === 'dialog'; i++) { s = await click(page, /^(Next|OK)$/); if (s.screen === 'dialog') pages.push(s.dialogText); }
  const w = pages.join(' ');
  ok(/vault/.test(w) && /arrow keys/.test(w) && /shrines teach/i.test(w) && /Command Book/.test(w) && /questions, not commands/.test(w) && /no experience/i.test(w), `the welcome: the mission, walking, shrines, the Command Book, questions (${pages.length} pages)`);
  await pause(400); s = await cmd(page, { cmd: 'noop' });
  ok(s.screen === 'play' && !s.promptOpen && /seals 0\/3/.test(s.qhud) && /commands 0\/4/.test(s.qhud), `in play: no terminal, and the objective line (${s.qhud})`);
  const x0 = s.x; await page.keyboard.down('ArrowLeft'); await pause(500); await page.keyboard.up('ArrowLeft'); await pause(300); s = await cmd(page, { cmd: 'noop' }); ok(s.x < x0, `the arrows walk (x ${x0} -> ${s.x})`);

  // the ghost before learning pwd
  s = await bump('ghost', 'the ghost'); let t = talk(s);
  ok(/lost/i.test(t.ask) && /haven't learned/.test(t.note), `the ghost asks a question, not a command, and says to find a shrine first (${t.note})`);
  s = await answer('ls'); t = talk(s);
  ok(/ls lists what's in a folder/.test(t.note) && /path of the folder/.test(t.note) && s.seals === 0, `a wrong command: the note says what it does and what the ghost needs (${t.note})`);
  s = await answer('pwdd'); t = talk(s); ok(/doesn't know "pwdd"/.test(t.note) && /Command Book/.test(t.note), `a typo: Linux doesn't know it; the second miss points to the Command Book (${t.note})`);
  await page.keyboard.press('Escape'); await pause(500); s = await cmd(page, { cmd: 'noop' }); ok(s.screen === 'play', `Esc leaves the terminal, back to walking, no menu (${s.screen})`);
  await page.keyboard.press('KeyL'); await pause(300); s = await cmd(page, { cmd: 'noop' }); ok(s.theme === 'light', 'L switches the theme while walking'); await page.keyboard.press('KeyL'); await pause(300);

  // the pwd shrine
  s = await bump('shrine-pwd', 'the pwd shrine'); t = talk(s); ok(/pwd/.test(t.ask) && /Type it and press Enter:\s+pwd/.test(t.ask), 'the shrine teaches pwd and shows it, the only place a command is shown');
  s = await answer('ls'); ok(/Type exactly: pwd/.test(talk(s).note), 'a different command at a shrine: type exactly what it shows');
  await page.keyboard.type('lmbh'); await pause(250); s = await cmd(page, { cmd: 'noop' }); ok(s.theme === 'dark' && s.screen === 'talk', 'L, M, B and H type letters in the terminal, not game keys');
  for (let i = 0; i < 4; i++) await page.keyboard.press('Backspace');
  s = await answer('pwd'); t = talk(s); ok(/\/home\/you/.test(t.out) && /Learned!/.test(t.note) && s.learnedN === 1, `pwd runs, prints /home/you, and is learned (${t.out.replace(/\n/g, ' ')})`);
  s = await leave('Got it'); ok(/commands 1\/4/.test(s.qhud), 'the objective line counts it');

  // now the ghost
  s = await bump('ghost', 'the ghost'); s = await answer('pwd'); t = talk(s); ok(s.seals === 1 && /fades/.test(t.note), 'the ghost: pwd answers it, and the first seal breaks');
  s = await leave(); ok(/seals 1\/3/.test(s.qhud), 'one seal');

  // the other shrines, with E instead of bumping
  for (const [id, c] of [['shrine-whoami', 'whoami'], ['shrine-ls', 'ls'], ['shrine-cd', 'cd']]) {
    await cmd(page, { cmd: 'qgo', text: id }); await pause(250); await page.keyboard.press('KeyE'); await until(page, (q) => q.screen === 'talk', `E opens the ${c} shrine`, 3000);
    s = await answer(c); ok(/Learned!/.test(talk(s).note), `the ${c} shrine: learned`); await leave('Got it');
  }
  s = await cmd(page, { cmd: 'noop' }); ok(s.learnedN === 4, 'all four commands learned');
  s = await bump('guard', 'the gatekeeper'); s = await answer('whoami'); ok(s.seals === 2 && /you/.test(talk(s).out), 'the gatekeeper: whoami, second seal'); await leave();
  s = await bump('crate', 'the crate'); s = await answer('ls'); ok(s.seals === 3 && /garden\//.test(talk(s).out), 'the crate: ls lists the folder, third seal'); await leave();

  // the gate
  s = await bump('gate', 'the gate'); s = await answer('cd gardn'); ok(!s.gateOpen && /No such file/.test(talk(s).out) && /cd moves you/.test(talk(s).note), `the gate: a misspelt folder is refused, as bash does (${talk(s).note})`);
  s = await answer('cd garden'); ok(s.gateOpen && s.zone === '/home/you/garden', 'cd garden opens the gate and takes you into the garden');
  s = await leave(); ok(/Beat the Glitch/.test(s.qhud), `next: the Glitch (${s.qhud})`);

  // the Glitch
  s = await bump('glitch', 'the Glitch'); ok(/WHO/.test(talk(s).ask), 'the Glitch asks who you are');
  s = await answer('pwd'); ok(s.bossRound === 0 && /cackles/.test(talk(s).note), 'a wrong answer: the Glitch cackles, no hit');
  s = await answer('whoami'); ok(s.bossRound === 1 && /WHERE/.test(talk(s).ask), 'hit 1, then: where are we?');
  s = await answer('pwd'); ok(s.bossRound === 2 && /\/home\/you\/garden/.test(talk(s).out), 'hit 2 (pwd says /home/you/garden)');
  s = await answer('ls'); ok(s.bossBeaten, 'hit 3: the Glitch breaks');
  await click(page, 'Continue'); s = await until(page, (q) => q.screen === 'done', 'area card', 4000);
  ok(/Area 1 clear/.test(s.screenText) && (s.checkId !== '' || s.flags.includes('asked:lv-pwd-what')), 'the area card: what you can do and a question');
  ok(s.screenText.includes('https://man7.org/linux/man-pages/man1/pwd.1.html'), 'the card links the real man pages');
  if (s.checkId) await cmd(page, { cmd: 'answer', n: 0 });
  await page.mouse.move(640, 400); for (let i = 0; i < 6; i++) { await page.mouse.wheel({ deltaY: 600 }); await pause(250); }
  s = await click(page, 'Keep exploring', { to: 'play' }); ok(s.screen === 'play' && /^AREA 2/.test(s.qhud) && s.flags.includes('area-done:1'), `keep exploring: area 1 is done and the goal line moves on to area 2 (${s.qhud})`);

  // the book, Esc
  await page.keyboard.press('KeyB'); s = await until(page, (q) => q.screen === 'book', 'book', 3000); ok(/Command Book/.test(s.screenText) && ['whoami', 'pwd', 'ls', 'cd'].every((c) => s.screenText.includes(c)), 'B opens the Command Book with the four commands');
  await page.keyboard.press('Escape'); await until(page, (q) => q.screen === 'play', 'book closes'); await pause(300);
  await page.keyboard.press('Escape'); await pause(400); s = await cmd(page, { cmd: 'noop' }); ok(s.screen === 'menu', 'Esc while walking opens the menu');
  await page.keyboard.press('Escape'); await until(page, (q) => q.screen === 'play', 'back to the game', 3000);

  // areas 2 to 10, in order, on the same game
  await require('./areas-test.cjs').play(page);
  L.clean(page, 'levels'); await b.close(); L.done();
})().catch((e) => { console.error(e.message); process.exit(1); });
