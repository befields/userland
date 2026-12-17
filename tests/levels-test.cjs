// The beginner levels 1 to 3, played the way a newcomer plays them: read the coach card, type in the terminal (it
// already has the cursor), press Enter, read what happened, press Enter for the next step. Wrong commands get a
// friendly note; challenges show no command; a needed answer comes back as a question; each level ends on a
// teaching card. Real keys only, except where noted.
const L = require('./lib.cjs');
const { ok, cmd, click, until, closeDialogs } = L;
const pause = (ms) => new Promise((r) => setTimeout(r, ms));
const coach = (s) => { const [tag, title, learn, note, hint] = (s.coach || '').split('|'); return { tag, title, learn, note, hint }; };
(async () => {
  const b = await L.launch(); const page = await L.open(b, { w: 1280, h: 800 });
  const term = async (text) => { await until(page, (q) => q.screen === 'play' && q.promptOpen, 'the terminal has the cursor', 3000); await page.keyboard.type(text); await page.keyboard.press('Enter'); await pause(350); return cmd(page, { cmd: 'noop' }); };
  const next = async () => { await page.keyboard.press('Enter'); await pause(300); let s = await cmd(page, { cmd: 'noop' }); if (s.screen === 'check') { await cmd(page, { cmd: 'answer', n: 0 }); await closeDialogs(page); s = await cmd(page, { cmd: 'noop' }); } return s; };
  const step = async (text, what) => { let s = await term(text); ok(s.coachSaid !== '', `${what}: "${text}" is accepted and the card explains it (${s.coachSaid.slice(0, 70)}${s.coachSaid ? '' : ' | ' + s.screen + ' ' + JSON.stringify(s.console.slice(-2)) + ' note=' + coach(s).note + ' prompt=' + s.promptText})`); return next(); };

  let s = await click(page, 'New game', { to: 'dialog' });
  const pages = [s.dialogText]; for (let i = 0; i < 8 && s.screen === 'dialog'; i++) { s = await click(page, /^(Next|OK)$/); if (s.screen === 'dialog') pages.push(s.dialogText); }
  ok(/terminal/.test(pages.join(' ')) && /no experience/i.test(pages.join(' ')), `the welcome says what a terminal is, for someone with no experience (${pages.length} pages)`);
  await pause(400); s = await cmd(page, { cmd: 'noop' });
  ok(s.screen === 'play' && s.promptOpen, 'after the welcome, the terminal already has the cursor');
  let c = coach(s); ok(s.lvl === 1 && c.tag === 'LEVEL 1' && /who you are/.test(c.learn), `the coach card: level 1, step 1 (${c.title})`);
  ok((await L.buttons(page)).some((x) => x.t === 'Type it for me'), 'the card has a Type it for me button');

  // level 1
  s = await term('whoamii'); c = coach(s); ok(s.coachSaid === '' && /doesn't know "whoamii"/.test(c.note) && /whoami/.test(c.note), `a typo: the card says Linux doesn't know the word and shows the command again ("${c.note}")`);
  ok(s.console.some((l) => /whoamii: command not found/.test(l)), 'the terminal says command not found, as bash does');
  s = await term('whoami'); ok(s.console.includes('you') && /user name/.test(s.coachSaid), 'whoami prints you, and the card explains it');
  s = await next(); ok(s.lstep === 1, 'Enter on an empty line goes to the next step');
  await click(page, 'Type it for me'); await pause(300); s = await cmd(page, { cmd: 'noop' }); ok(s.promptOpen && s.coachSaid === '', 'Type it for me fills the terminal and waits for Enter');
  await page.keyboard.press('Enter'); await pause(350); s = await cmd(page, { cmd: 'noop' }); ok(s.console.includes('/home/you') && /home folder/.test(s.coachSaid), `then Enter runs pwd: /home/you (${JSON.stringify(s.console.slice(-3))} prompt=${s.promptText} open=${s.promptOpen} note=${coach(s).note})`);
  s = await next();
  s = await step('hello', 'a word Linux doesn\'t know');
  s = await step('clear', 'clear'); ok(s.console.length === 0 || !s.console.includes('$ hello'), 'clear empties the terminal');
  c = coach(s); ok(c.tag === 'CHALLENGE' && !(await L.buttons(page)).some((x) => x.t === 'Type it for me'), 'a challenge shows no command and no Type it for me');
  await click(page, 'Hint'); s = await cmd(page, { cmd: 'noop' }); ok(/print working directory/.test(coach(s).hint), 'Hint once: a clue');
  await click(page, 'Hint'); s = await cmd(page, { cmd: 'noop' }); ok(/Type: pwd/.test(coach(s).hint) && s.flags.includes('miss:lv-pwd'), 'Hint twice: the answer, and it counts as needed');
  s = await step('pwd', 'challenge: where');
  if (s.screen === 'check') ok(true, 'the needed answer came back as a question');
  s = await term('whoami'); ok(s.coachSaid !== '', `challenge: who (${s.screen} lstep=${s.lstep} ${JSON.stringify(s.console.slice(-3))} open=${s.promptOpen} coach=${s.coach})`);
  await page.keyboard.press('Enter'); s = await until(page, (q) => q.screen === 'done', 'level 1 card', 4000);
  ok(/Level 1 complete/.test(s.screenText) && /You can now/.test(s.screenText) && (s.checkId !== '' || s.flags.includes('asked:lv-pwd-what')), `level 1 ends on a teaching card, with its question unless it already came back (${s.checkId})`);
  ok(/man7\.org\/linux\/man-pages\/man1\/whoami/.test(s.screenText), 'the card lists the real commands with their man pages');
  if (s.checkId) s = await cmd(page, { cmd: 'answer', n: 0 });
  s = await click(page, /^Level 2/, { to: 'dialog' }); ok(s.dialogTitle === 'Level 2: Look around', 'Level 2 starts with what it is about'); await closeDialogs(page); await pause(300);

  // level 2
  s = await step('ls', 'ls'); ok(s.console.some((l) => /README/.test(l) && /todo\.txt/.test(l) && /garden\//.test(l) && !/\.cache/.test(l)), 'ls lists README, todo.txt and garden/, not the hidden folder');
  s = await term('cd garden'); ok(s.zone === '/home/you/garden' && s.coachSaid !== '', 'cd garden moves you into the garden (the world follows)'); s = await next();
  s = await step('ls', 'ls in the garden');
  s = await step('cd ..', 'cd ..'); ok(s.zone === '/home/you', 'cd .. goes back home');
  s = await step('ls -a', 'ls -a'); ok(s.flags.includes('reveal:47,38'), 'ls -a reveals the path to .cache');
  s = await step('cd .cache', 'cd .cache'); ok(s.zone === '/home/you/.cache', 'into the hidden folder');
  s = await term('cd garden'); ok(/This step wants exactly/.test(coach(s).note) || /No such file/.test(s.console.join(' ')), 'a different command than the card shows: the card says what it wants');
  s = await step('cd', 'cd alone'); ok(s.zone === '/home/you', 'cd alone goes home');
  s = await term('cd .cache'); s = await term('ls'); ok(s.coachSaid !== '' && s.console.some((l) => /secret\.txt/.test(l)), 'challenge: the hidden file, found without a command shown'); s = await next();
  s = await term('cd ~'); ok(s.coachSaid !== '', 'challenge: home (cd ~ counts too)');
  await page.keyboard.press('Enter'); s = await until(page, (q) => q.screen === 'done', 'level 2 card', 4000); ok(/Level 2 complete/.test(s.screenText), 'level 2 card');
  if (s.checkId) await cmd(page, { cmd: 'answer', n: 1 });
  await click(page, /^Level 3/, { to: 'dialog' }); await closeDialogs(page); await pause(300);

  // level 3
  s = await step('cat README', 'cat README'); ok(s.console.some((l) => /This is a file called README/.test(l)), 'cat prints the file in the terminal');
  s = await step('cd garden', 'to the garden');
  s = await term('less plants.txt'); ok(s.screen === 'less' && /plants\.txt/.test(s.screenText) && /basil/.test(s.screenText) && !/the last line/.test(s.screenText), 'less opens the long file one screen at a time');
  await page.keyboard.press('Space'); await pause(300); s = await cmd(page, { cmd: 'noop' }); ok(!/basil/.test(s.screenText), 'Space goes down a screen');
  await page.keyboard.press('KeyB'); await pause(300); s = await cmd(page, { cmd: 'noop' }); ok(/basil/.test(s.screenText), 'b goes back');
  await page.keyboard.press('KeyQ'); await pause(400); s = await cmd(page, { cmd: 'noop' }); ok(s.screen === 'play' && s.coachSaid !== '' && /less/.test(s.coachSaid), 'q quits less, and the card explains it');
  await pause(300); s = await cmd(page, { cmd: 'noop' }); ok(s.promptOpen && !/q/.test(s.promptText || ''), 'the terminal has the cursor back, with no stray q');
  s = await next();
  s = await step('head plants.txt', 'head'); ok(s.console.includes(' 1  basil') && s.console.includes('10  potato') && !s.console.includes('11  bean'), 'head prints the first 10 lines');
  c = coach(s); ok(c.tag === 'CHALLENGE' && /No steps/.test(c.learn), 'the last challenge gives no steps');
  s = await term('cat notes.txt'); ok(s.console.some((l) => /hidden folder at home/.test(l)), 'the note points to a hidden folder');
  await term('cd'); await term('cd .cache'); s = await term('cat secret.txt'); ok(s.coachSaid !== '' && s.flags.includes('read:secret.txt'), 'followed the note to the hidden file, with no steps');
  await page.keyboard.press('Enter'); s = await until(page, (q) => q.screen === 'done', 'level 3 card', 4000); ok(/Level 3 complete/.test(s.screenText) && /levels 4 to 10/.test(s.screenText), 'level 3 card says more levels are coming');
  if (s.checkId) await cmd(page, { cmd: 'answer', n: 0 });
  await page.mouse.move(640, 400); await page.mouse.wheel({ deltaY: 3000 }); await pause(300); // the card is long: scroll to its button, as a player would
  s = await click(page, 'Keep exploring', { to: 'play' }); await pause(300); s = await cmd(page, { cmd: 'noop' }); ok(coach(s).tag === 'DONE', `all three levels done (${s.screen} lvl=${s.lvl} ${s.coach})`);
  await click(page, 'Book'); s = await until(page, (q) => q.screen === 'book', 'book', 3000); ok(/Level 3: Read/.test(s.screenText) && /less FILE/.test(s.screenText), 'the book lists what each level taught');
  await page.keyboard.press('Escape'); await pause(300);
  s = await term('kill 1'); ok(s.console.some((l) => /real Linux command/.test(l)), `a later command says it comes in a later level (${s.screen} ${JSON.stringify(s.console.slice(-3))})`);
  s = await term('cd /etc'); ok(s.console.some((l) => /No such file or directory/.test(l)), 'cd outside home is refused, as a missing folder');
  // Esc in the terminal opens the menu
  await page.keyboard.press('Escape'); await pause(400); s = await cmd(page, { cmd: 'noop' }); ok(s.screen === 'menu', 'Esc in the terminal opens the menu');
  L.clean(page, 'levels'); await b.close(); L.done();
})().catch((e) => { console.error(e.message); process.exit(1); });
