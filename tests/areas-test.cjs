// Areas 2 to 10 of the quest, played in order after area 1 (levels-test.cjs runs this on the same page; it also runs on its
// own by name: node tests/run-all.cjs areas). For each area: the On-to button takes you there, every shrine teaches its
// command, a wrong answer breaks nothing, every obstacle takes the answer that's right in the quest's own shell, the gate
// opens, the boss takes three hits, and the area card asks its question and shows the real man pages.
const L = require('./lib.cjs');
const { ok, cmd, click, until } = L;
const pause = (ms) => new Promise((r) => setTimeout(r, ms));
const talk = (s) => { const [title, ask, note, out] = (s.talk || '').split('|'); return { title, ask: ask || '', note: note || '', out: out || '' }; };
const sid = (n, key) => `a${n}-shrine-` + key.replace(/ /g, '').replace(/>/g, 'gt').replace(/\|/g, 'pipe').replace(/\*/g, 'star').replace(/~/g, 'home').replace(/\./g, 'dot').replace(/\//g, 'slash').replace(/-/g, '');

// [area, place, shrines [key, practice], obstacles [id, ...lines], gate lines, boss lines, what the card says]
const AREAS = [
  [2, '/home/you/garden', [['ls -a', 'ls -a'], ['cd ..', 'cd ..'], ['cd ~', 'cd ~'], ['clear', 'clear']],
    [['mole', 'ls -a'], ['climber', 'cd ..'], ['pigeon', 'cd ~']], ['cd .cache'], ['ls -a', 'cd ..', 'clear'], /hidden things/],
  [3, '/home/you/.trash', [['cat', 'cat orders.txt'], ['less', 'less orders.txt'], ['head', 'head journal.txt']],
    [['bird', 'cat note.txt'], ['archivist', 'less journal.txt'], ['courier', 'head -n 3 orders.txt']], ['head -n 1 key.txt'], ['cat ~/.trash/note.txt', 'less ~/.trash/journal.txt', 'head -n 5 ~/.trash/orders.txt'], /owner's notes/],
  [4, '/usr/share/man', [['man', 'man whoami'], ['--help', 'pwd --help']],
    [['riddler', 'man ls'], ['clerk', 'head --help'], ['wizard', 'man mkdir']], ['man man'], ['man cat', 'ls --help', 'man grep'], /library of manuals/],
  [5, '/tmp', [['mkdir', 'mkdir test'], ['touch', 'touch empty.txt'], ['echo >', 'echo hi > hi.txt'], ['cp', 'cp scrap.txt scrap2.txt'], ['mv', 'mv scrap2.txt kept.txt'], ['rm', 'rm scrap.txt']],
    [['camper', 'mkdir camp'], ['scribe', 'echo hello > greeting.txt'], ['twin', 'cp recipe.txt backup.txt'], ['sorter', 'mv draft.txt final.txt']], ['touch camp/ready'], ['rm junk.log', 'mv old-notes.txt camp', 'rm -r camp'], /workshop/],
  [6, '/var/log', [['grep', 'grep error messages'], ['wc -l', 'wc -l cron'], ['sort', 'sort visitors.log'], ['|', 'cat cron | wc -l'], ['*', 'ls *.log']],
    [['frog', 'grep error messages'], ['counter', 'wc -l cron'], ['librarian', 'sort visitors.log'], ['sieve', 'grep -i fail *.log']], ['grep error messages | wc -l'], ['grep -i failed /var/log/boot.log', 'wc -l /var/log/visitors.log', 'sort -r /var/log/visitors.log'], /marsh of logs/],
  [7, '/home/you/bin', [['ls -l', 'ls -l'], ['chmod', 'chmod u+x notes.txt'], ['./', './lamp.sh']],
    [['inspector', 'ls -l'], ['lampkeeper', './lamp.sh'], ['locksmith', 'chmod u+x plank.sh']], ['./bridge.sh', 'chmod u+x bridge.sh', './bridge.sh'], ['ls -l ~/bin', 'chmod a+x ~/bin/plank.sh', '~/bin/lamp.sh'], /who can use a file/],
  [8, '/usr', [['sudo', 'sudo whoami'], ['dnf search', 'dnf search tree'], ['dnf install', 'sudo dnf install nano'], ['dnf remove', 'sudo dnf remove nano']],
    [['merchant', 'dnf search saying'], ['warden', 'dnf install tree', 'sudo dnf install tree'], ['hoarder', 'sudo dnf remove telnet']], ['sudo dnf install cowsay', 'cowsay moo'], ['dnf search figlet', 'sudo dnf install figlet', 'sudo dnf remove figlet'], /software/],
  [9, '/proc', [['ps', 'ps aux'], ['top', 'top'], ['kill', 'kill 2001'], ['kill -9', 'kill -9 5151']],
    [['census', 'ps aux'], ['watchman', 'top'], ['hog', 'kill 4242'], ['stubborn', 'kill 666', 'kill -9 666']], ['ps aux', 'kill 3141'], ['ps aux', 'kill 7001', 'kill 7002', 'kill -9 7002'], /running programs/],
  [10, '/etc/systemd/system', [['systemctl status', 'systemctl status alarm.service'], ['systemctl start', 'sudo systemctl start vault.service'], ['systemctl stop', 'sudo systemctl stop vault.service'], ['systemctl enable', 'sudo systemctl enable lamp.service'], ['journalctl -u', 'journalctl -u alarm.service']],
    [['lamplighter', 'systemctl status lamp.service'], ['nightwatch', 'systemctl start lamp.service', 'sudo systemctl start lamp.service'], ['bellringer', 'sudo systemctl stop alarm.service'], ['doctor', 'journalctl -u door.service']], ['sudo systemctl enable vault.service'], ['systemctl status hungd.service', 'journalctl -u hungd.service', 'sudo systemctl stop hungd.service'], /Userland clear/],
];

async function play(page) {
  const say = async (text) => { let s = await cmd(page, { cmd: 'qtype', text }); await pause(120); s = await cmd(page, { cmd: 'noop' }); const t = talk(s); if (s.apaging) { await cmd(page, { cmd: 'qquit' }); await pause(120); s = await cmd(page, { cmd: 'noop' }); } s.said = t; return s; };
  const open = async (id) => { await cmd(page, { cmd: 'qgo', text: id }); await pause(200); await cmd(page, { cmd: 'qopen', text: id }); return until(page, (q) => q.screen === 'talk', `${id} opens its terminal`, 4000); };
  const close = async () => { await cmd(page, { cmd: 'qclose' }); return until(page, (q) => q.screen === 'play', 'back to walking', 3000); };
  let s;
  for (const [n, place, shrines, obs, gate, boss, card] of AREAS) {
    s = await cmd(page, { cmd: 'closeall' }); await pause(300); s = await cmd(page, { cmd: 'noop' });
    ok(s.area === n && s.aseals === 0 && s.alearned === 0, `area ${n}: it's the current area, nothing done yet (${s.qhud})`);
    if (n > 2) ok(s.zone === place, `area ${n}: the On-to button took you to ${place} (${s.zone})`);
    // a thing in the way before its shrine: it says to find the shrine, and a wrong answer breaks nothing
    s = await open(obs[0][0]); ok(/haven't learned/.test(talk(s).note), `area ${n}: the ${obs[0][0]} says to find a shrine first`);
    s = await say('whoami'); ok(s.aseals === 0 && talk(s).note.length > 0, `area ${n}: a wrong answer breaks no seal and says why (${talk(s).note.slice(0, 90)})`);
    await close();
    for (const [key, practice] of shrines) {
      s = await open(sid(n, key)); ok((s.talk || '').includes(practice), `area ${n}: the ${key} shrine shows ${practice}`);
      s = await say(practice); ok(/Learned!/.test(s.talk), `area ${n}: ${practice} teaches ${key} (${talk(s).out.replace(/\n/g, ' ').slice(0, 80)})`);
      await close();
    }
    s = await cmd(page, { cmd: 'noop' }); ok(s.alearned === shrines.length, `area ${n}: all ${shrines.length} commands learned`);
    if (n === 5) {
      // deleting a file a task still needs doesn't strand the task: the file comes back when you try it again
      s = await open('sorter'); s = await say('rm draft.txt'); await close();
      s = await open('sorter'); s = await say('ls'); ok(/draft\.txt/.test(talk(s).out), `area ${n}: draft.txt is back after rm draft.txt (${talk(s).out.replace(/\n/g, ' ').slice(0, 90)})`);
      await close();
    }
    for (const [id, ...lines] of obs) {
      s = await open(id); for (const l of lines) s = await say(l);
      ok(/seal/.test(talk(s).note) && s.screen === 'talk', `area ${n}: the ${id} takes ${lines[lines.length - 1]} (${talk(s).note.slice(0, 70)})`);
      await close();
    }
    s = await cmd(page, { cmd: 'noop' }); ok(s.aseals === obs.length && /Open the/.test(s.qhud), `area ${n}: every seal broken, the objective points to the gate (${s.qhud})`);
    s = await open(`a${n}-gate`); for (const l of gate) s = await say(l); ok(s.agate, `area ${n}: ${gate[gate.length - 1]} opens the gate (${talk(s).note.slice(0, 70)})`);
    await close(); s = await cmd(page, { cmd: 'noop' }); ok(/Beat/.test(s.qhud), `area ${n}: next, the boss (${s.qhud})`);
    s = await open(`a${n}-boss`); ok(/questions/.test(talk(s).ask), `area ${n}: the boss asks three questions`);
    s = await say('whoami'); ok(s.around === 0 && /laughs/.test(talk(s).note), `area ${n}: a wrong answer, no hit`);
    for (const l of boss) s = await say(l);
    ok(s.aboss, `area ${n}: three hits break the boss`);
    if (n === 3) { // leaving with Esc instead of Continue still shows the card and opens the next area
      await cmd(page, { cmd: 'qclose' }); s = await until(page, (q) => q.screen === 'done', `area ${n} card after Esc`, 4000);
      ok(s.flags.includes('area-done:3'), `area ${n}: Esc after the boss still marks the area done`);
    } else { await click(page, 'Continue'); s = await until(page, (q) => q.screen === 'done', `area ${n} card`, 4000); }
    ok(card.test(s.screenText) && /(^|\s)https:\/\/man7\.org\/linux\/man-pages\/man\d\/[\w.-]+\.html/.test(s.screenText), `area ${n}: the card says what you can do now and links the real pages`);
    if (s.checkId) { await cmd(page, { cmd: 'answer', n: 0 }); await pause(300); }
    await page.mouse.move(640, 400); for (let i = 0; i < 6; i++) { await page.mouse.wheel({ deltaY: 600 }); await pause(200); } // the buttons are at the bottom of a long card
    if (n < 10) await click(page, `On to area ${n + 1}`, { to: ['dialog', 'play'] }); else s = await click(page, 'Keep exploring', { to: 'play' });
  }
  s = await cmd(page, { cmd: 'noop' }); ok(/USERLAND CLEAR/.test(s.qhud) && s.flags.includes('area-done:10'), `all ten areas done (${s.qhud})`);
  await page.keyboard.press('KeyB'); s = await until(page, (q) => q.screen === 'book', 'book', 3000);
  ok(['systemctl enable', 'kill -9', 'dnf install', 'chmod', 'grep', 'mkdir', 'man', 'less', 'ls -a', 'whoami'].every((c) => s.screenText.includes(c)), 'the Command Book lists the commands of every area');
  await page.keyboard.press('Escape'); await until(page, (q) => q.screen === 'play', 'book closes');
}
module.exports = { play };

if (require.main === module) (async () => {
  const b = await L.launch(); const page = await L.open(b, { w: 1280, h: 800 });
  await cmd(page, { cmd: 'new', n: 1 }); await L.closeDialogs(page);
  await cmd(page, { cmd: 'qarea', n: 2 }); await pause(500);
  await play(page);
  L.clean(page, 'areas'); await b.close(); L.done();
})().catch((e) => { console.error(e.message); process.exit(1); });
