// The beginner levels 1 to 3 (the mission: take over the computer), played the way a newcomer plays them: read the
// coach card, walk with the arrow keys to the yellow marker, press Enter to open the terminal, type, press Enter, read
// what happened, press Enter for the next step, Esc to walk again. Wrong commands get a
// friendly note; challenges show no command; a needed answer comes back as a question; each level ends on a
// teaching card. Real keys only, except where noted.
const L = require('./lib.cjs');
const { ok, cmd, click, until, closeDialogs } = L;
const pause = (ms) => new Promise((r) => setTimeout(r, ms));
const coach = (s) => { const [tag, title, learn, note, hint] = (s.coach || '').split('|'); return { tag, title, learn, note, hint }; };
(async () => {
  const b = await L.launch(); const page = await L.open(b, { w: 1280, h: 800 });
  const open = async () => { let q = await cmd(page, { cmd: 'noop' }); if (q.screen === 'play' && !q.promptOpen) { await page.keyboard.press('Enter'); await pause(250); } const q2 = await until(page, (x) => x.screen === 'play' && x.promptOpen, 'Enter opens the terminal', 3000); await pause(150); return q2; }; // then start typing, at a person's pace
  const hold = async (key, done, what) => { await page.keyboard.down(key); try { return await until(page, done, what, 8000); } finally { await page.keyboard.up(key); await pause(250); } };
  const term = async (text) => { await open(); await page.keyboard.type(text); await page.keyboard.press('Enter'); await pause(350); return cmd(page, { cmd: 'noop' }); };
  const next = async () => { await page.keyboard.press('Enter'); await pause(300); let s = await cmd(page, { cmd: 'noop' }); if (s.screen === 'check') { await cmd(page, { cmd: 'answer', n: 0 }); await closeDialogs(page); s = await cmd(page, { cmd: 'noop' }); } return s; };
  const step = async (text, what) => { let s = await term(text); ok(s.coachSaid !== '', `${what}: "${text}" is accepted and the card explains it (${s.coachSaid.slice(0, 70)}${s.coachSaid ? '' : ' | ' + s.screen + ' ' + JSON.stringify(s.console.slice(-2)) + ' note=' + coach(s).note + ' prompt=' + s.promptText})`); return next(); };

  let s = await click(page, 'New game', { to: 'dialog' });
  const pages = [s.dialogText]; for (let i = 0; i < 8 && s.screen === 'dialog'; i++) { s = await click(page, /^(Next|OK)$/); if (s.screen === 'dialog') pages.push(s.dialogText); }
  const w = pages.join(' ');
  ok(/mission/i.test(w) && /vault/.test(w) && /arrow keys/.test(w) && /press Enter/.test(w) && /Esc/.test(w) && /no experience/i.test(w), `the welcome gives the mission and the controls: arrows walk, Enter types, Esc walks again (${pages.length} pages)`);
  await pause(400); s = await cmd(page, { cmd: 'noop' });
  ok(s.screen === 'play' && !s.promptOpen, 'after the welcome, the keys walk (the terminal is closed)');
  let c = coach(s); ok(s.lvl === 1 && c.tag === 'LEVEL 1' && /Walk to the glowing terminal/.test(c.learn) && s.marker && s.lights === 0 && /lights on\s+·\s+0 of 6/.test(s.objective), `level 1, step 1: the house is dark (lights 0), walk to the terminal, and the marker shows (${c.title})`);
  const x0 = s.x; s = await hold('ArrowLeft', (q) => q.coachSaid !== '', 'the left arrow walks to the marker'); ok(s.x < x0 && /terminal woke up/.test(s.coachSaid), `the arrow keys walk, and reaching the marker completes the step (x ${x0} -> ${s.x})`);
  ok(!s.marker, 'the marker goes away once you are there');
  s = await next(); c = coach(s); ok(s.lstep === 1 && /press Enter to open the terminal/.test(c.learn), 'Enter goes to the next step, which says to press Enter and type');
  ok((await L.buttons(page)).some((x) => x.t === 'Type it for me'), 'the card has a Type it for me button');
  ok(!s.promptOpen, 'the terminal stays closed until you press Enter');

  // level 1
  s = await term('whoamii'); c = coach(s); ok(s.coachSaid === '' && /doesn't know "whoamii"/.test(c.note) && /whoami/.test(c.note), `a typo: the card says Linux doesn't know the word and shows the command again ("${c.note}")`);
  ok(s.console.some((l) => /whoamii: command not found/.test(l)), 'the terminal says command not found, as bash does');
  s = await term('whoami'); ok(s.console.includes('you') && /user name/.test(s.coachSaid), 'whoami prints you, and the card explains it'); ok(s.lights === 1 && /lights on\s+·\s+1 of 6/.test(s.objective), `a command turns the first lights on (${s.objective})`);
  s = await next(); ok(s.lstep === 2, 'Enter on an empty line goes to the next step');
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
  ok(s.lights === 6, 'all the lights are on at the end of level 1');
  await page.keyboard.press('Enter'); s = await until(page, (q) => q.screen === 'done', 'level 1 card', 4000);
  ok(/Level 1 complete/.test(s.screenText) && /You can now/.test(s.screenText) && (s.checkId !== '' || s.flags.includes('asked:lv-pwd-what')), `level 1 ends on a teaching card, with its question unless it already came back (${s.checkId})`);
  ok(s.screenText.includes('https://man7.org/linux/man-pages/man1/whoami.1.html'), 'the card lists the real commands with their man pages');
  if (s.checkId) s = await cmd(page, { cmd: 'answer', n: 0 });
  s = await click(page, /^Level 2/, { to: 'dialog' }); ok(s.dialogTitle === 'Level 2: Explore' && /find the vault/.test(s.dialogText) && /Fog/.test(s.dialogText), 'Level 2 starts with its part of the mission: find the vault through the fog'); await closeDialogs(page); await pause(300);

  // level 2
  s = await step('ls', 'ls'); ok(s.console.some((l) => /README/.test(l) && /todo\.txt/.test(l) && /garden\//.test(l) && !/\.cache/.test(l)), 'ls lists README, todo.txt and garden/, not the hidden folder');
  ok(!s.promptOpen && s.marker && coach(s).title === 'Walk into a folder' && s.mapped === 1, 'a walking step closes the terminal and shows the marker; one place mapped');
  s = await L.walk(page, 38, 30, 'the garden'); s = await until(page, (q) => q.coachSaid !== '', 'walking into the garden completes the step', 4000); ok(s.zone === '/home/you/garden' && s.mapped === 2, 'walking into the garden is being in the garden folder'); s = await next();
  s = await step('pwd', 'pwd in the garden'); ok(s.console.includes('/home/you/garden'), 'pwd says /home/you/garden');
  s = await step('ls', 'ls in the garden');
  s = await term('cd'); ok(/This step wants exactly/.test(coach(s).note), `a different command than the card shows: the card says what it wants (${coach(s).note})`); s = await term('cd garden');
  s = await step('cd ..', 'cd ..'); ok(s.zone === '/home/you', 'cd .. goes back home');
  s = await step('cd garden', 'cd garden'); ok(s.zone === '/home/you/garden', 'cd garden jumps into the garden');
  s = await step('cd', 'cd alone'); ok(s.zone === '/home/you', 'cd alone goes home');
  s = await step('ls -a', 'ls -a'); ok(s.flags.includes('reveal:47,38'), 'ls -a reveals the path to .cache');
  ok(!s.promptOpen && s.marker, 'next, walk: the terminal closes and the marker shows');
  s = await L.walk(page, 51, 38, '.cache'); s = await until(page, (q) => q.coachSaid !== '', 'walking into .cache completes the step', 4000); ok(s.zone === '/home/you/.cache' && s.mapped === 3, 'walked into the hidden folder'); s = await next();
  s = await term('cd ~'); ok(s.coachSaid !== '', 'challenge: home (cd ~ counts too)'); s = await next();
  s = await term('cd .cache'); s = await term('ls'); ok(s.coachSaid !== '' && s.console.some((l) => /secret\.txt/.test(l)), 'challenge: the hidden file, found without a command shown');
  s = await term('cat secret.txt'); ok(s.console.some((l) => /secret\.txt: Permission denied/.test(l)) && !s.vaultOpen, 'secret.txt is locked in the vault for now');
  await page.keyboard.press('Enter'); s = await until(page, (q) => q.screen === 'done', 'level 2 card', 4000); ok(/Level 2 complete/.test(s.screenText), 'level 2 card');
  if (s.checkId) await cmd(page, { cmd: 'answer', n: 1 });
  await click(page, /^Level 3/, { to: 'dialog' }); await closeDialogs(page); await pause(300);

  // level 3
  s = await step('cat README', 'cat README'); ok(s.console.some((l) => /This is a file called README/.test(l)), 'cat prints the file in the terminal');
  s = await step('cd garden', 'to the garden (typing cd also counts for a walking step)');
  s = await term('less plants.txt'); ok(s.screen === 'less' && /plants\.txt/.test(s.screenText) && /basil/.test(s.screenText) && !/Clue/.test(s.screenText) && s.notes === 2, 'less opens the long file one screen at a time (the clue is further down); README and plants.txt are notes 1 and 2');
  await page.keyboard.press('Space'); await pause(300); s = await cmd(page, { cmd: 'noop' }); ok(!/basil/.test(s.screenText), 'Space goes down a screen');
  await page.keyboard.press('KeyB'); await pause(300); s = await cmd(page, { cmd: 'noop' }); ok(/basil/.test(s.screenText), 'b goes back');
  await page.keyboard.press('KeyQ'); await pause(400); s = await cmd(page, { cmd: 'noop' }); ok(s.screen === 'play' && s.coachSaid !== '' && /less/.test(s.coachSaid), 'q quits less, and the card explains it');
  await pause(300); s = await cmd(page, { cmd: 'noop' }); ok(!/q/.test(s.promptText || ''), 'no stray q in the terminal');
  s = await next();
  s = await step('head plants.txt', 'head'); ok(s.console.includes(' 1  basil') && s.console.includes('10  potato') && !s.console.includes('11  bean'), 'head prints the first 10 lines');
  c = coach(s); ok(c.tag === 'CHALLENGE' && /No command shown/.test(c.learn) && s.notes === 2, 'challenge: the last note, no command shown (2 notes read)');
  s = await term('cat notes.txt'); ok(s.console.some((l) => /hidden folder at home/.test(l)) && s.vaultOpen && s.coachSaid !== '', 'the last note: the vault opens');
  s = await next(); ok(coach(s).title === 'Into the vault' && s.marker && !s.promptOpen, 'next: walk into the vault, with the marker on its door');
  await term('cd'); await term('cd .cache'); await page.keyboard.press('Escape'); await pause(300);
  s = await L.walk(page, 53, 38, 'the vault door'); s = await until(page, (q) => q.coachSaid !== '', 'reaching the vault door', 4000); ok(true, 'walked up to the vault door'); s = await next();
  s = await term('cat secret.txt'); ok(s.coachSaid !== '' && s.flags.includes('read:secret.txt') && /Mission complete/.test(s.coachSaid), 'challenge: read the owner\'s file in the vault: mission complete');
  await page.keyboard.press('Enter'); s = await until(page, (q) => q.screen === 'done', 'level 3 card', 4000); ok(/Level 3 complete/.test(s.screenText) && /levels 4 to 10/.test(s.screenText) && /Mission complete/i.test(s.screenText), 'level 3 card: mission complete, and more levels are coming');
  if (s.checkId) await cmd(page, { cmd: 'answer', n: 0 });
  await page.mouse.move(640, 400); // the card is long: scroll to its end, where the button is, as a player would
  for (let i = 0; i < 6; i++) { await page.mouse.wheel({ deltaY: 600 }); await pause(250); }
  s = await click(page, 'Keep exploring', { to: 'play' }); await pause(300); s = await cmd(page, { cmd: 'noop' }); ok(coach(s).tag === 'DONE', `all three levels done (${s.screen} lvl=${s.lvl} ${s.coach})`);
  await click(page, 'Book'); s = await until(page, (q) => q.screen === 'book', 'book', 3000); ok(/Level 3: Read/.test(s.screenText) && /less FILE/.test(s.screenText), 'the book lists what each level taught');
  await page.keyboard.press('Escape'); await pause(300);
  s = await term('kill 1'); ok(s.console.some((l) => /real Linux command/.test(l)), `a later command says it comes in a later level (${s.screen} ${JSON.stringify(s.console.slice(-3))})`);
  s = await term('cd /etc'); ok(s.console.some((l) => /No such file or directory/.test(l)), 'cd outside home is refused, as a missing folder');
  // Esc in the terminal goes back to walking; Esc while walking opens the menu
  await page.keyboard.press('Escape'); await pause(400); s = await cmd(page, { cmd: 'noop' }); ok(s.screen === 'play' && !s.promptOpen, 'Esc in the terminal goes back to walking');
  const y0 = s.y; s = await hold('ArrowUp', (q) => q.y < y0, 'the arrows walk again after Esc'); ok(s.y < y0, 'the arrows walk again');
  await page.keyboard.press('Escape'); await pause(400); s = await cmd(page, { cmd: 'noop' }); ok(s.screen === 'menu', 'Esc while walking opens the menu');
  L.clean(page, 'levels'); await b.close(); L.done();
})().catch((e) => { console.error(e.message); process.exit(1); });
