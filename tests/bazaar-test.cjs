// Plays the Package Bazaar (/usr) through the game's own commands and movement: rpm and dnf must be found where
// the story puts them, and every gate, the ferry, the fog and the hydra must yield only to the right command.
const L = require('./lib.cjs');
const { ok, cmd, walk, type, until, closeDialogs } = L;
const has = (s, f) => s.flags.includes(f);
const said = (s, text) => s.console.some((l) => l.includes(text));
const orphans = (s) => s.mobs.filter((m) => m.startsWith('orphan:')).length;
(async () => {
  const b = await L.launch(); const page = await L.open(b);
  let s = await cmd(page, { cmd: 'new', n: 1 }); await cmd(page, { cmd: 'timescale', f: 2.5 });
  // the end of the first region: every command found, hungd fixed
  await cmd(page, { cmd: 'learn', value: 'cat,kill,ls,chmod,cd,grep,systemctl,journalctl' });
  s = await type(page, 'cd /usr'); ok(s.map === 'overworld', 'cd /usr is closed until hungd runs again');
  await cmd(page, { cmd: 'flag', value: 'read:README,revealed-garden,unit:lift.socket,journal-lamp,garden-clear,forkDone,bridge,cron-met,vaultKnown,unit:hall,unit:lift,unit:bridge,got:lamp.conf,unit:lamp,journal-hungd,impostor-dead,boss' });
  s = await cmd(page, { cmd: 'noop' }); ok(s.goal === 'enter-bazaar' && s.goalCmd === 'cd /usr', `after hungd, the Goal box sends you to the Bazaar (${s.goal})`);
  s = await type(page, 'cd /usr'); ok(s.map === 'bazaar' && s.zone === '/usr', 'cd /usr opens the Package Bazaar');
  s = await type(page, 'rpm -q bash'); ok(said(s, "haven't found rpm"), 'rpm is locked before you find it');
  s = await type(page, 'dnf search ferry'); ok(said(s, "haven't found dnf"), 'dnf is locked before you find it');
  s = await cmd(page, { cmd: 'walkto', x: 16, y: 35 }); ok(s.testResult === 'nopath', 'the market gate is closed');
  // Manifest gives rpm
  await walk(page, 25, 43, 'below Manifest'); await cmd(page, { cmd: 'face', n: 0 }); s = await cmd(page, { cmd: 'act' });
  ok(s.dialogTitle === 'Manifest', 'Manifest the clerk talks'); await closeDialogs(page); s = await L.state(page);
  ok(s.learned.includes('rpm'), 'Manifest gives you rpm'); await closeDialogs(page);
  s = await type(page, 'rpm -q nosuchthing'); ok(said(s, 'package nosuchthing is not installed'), 'rpm -q of a missing package says it is not installed');
  s = await type(page, 'rpm -q bash'); ok(has(s, 'rpmq') && said(s, 'bash-5.2'), 'rpm -q bash prints its version and opens the market gate');
  await walk(page, 16, 37, 'the crate');
  ok((await L.state(page)).zone === '/usr/bin', 'the gate leads to /usr/bin, the market street');
  // the lantern stall's chest waits for rpm -qf
  await walk(page, 8, 33, 'below the dnf package'); await cmd(page, { cmd: 'face', n: 0 }); s = await cmd(page, { cmd: 'act' });
  ok(!s.learned.includes('dnf'), 'the lantern stall keeps its package until you know whose crate it is');
  s = await type(page, 'rpm -qf /usr/bin/nothing'); ok(said(s, 'is not owned by any package'), 'rpm -qf of a stray path says no package owns it');
  s = await type(page, 'rpm -qf /usr/bin/lantern'); ok(has(s, 'rpmqf') && said(s, 'lantern-2.1'), 'rpm -qf /usr/bin/lantern names the lantern package');
  s = await cmd(page, { cmd: 'act' }); ok(s.learned.includes('dnf'), 'then the lantern stall gives you dnf'); await closeDialogs(page);
  // the canal and the ferry
  await walk(page, 29, 33, 'the canal');
  s = await cmd(page, { cmd: 'walkto', x: 35, y: 33 }); ok(s.testResult === 'nopath', 'the canal blocks the way east');
  s = await type(page, 'dnf search ferry'); ok(said(s, 'ferry.noarch : Carries processes across the canal') && has(s, 'searched-ferry'), 'dnf search ferry finds the ferry package');
  s = await type(page, 'dnf install ferry'); ok(has(s, 'pkg:ferry') && said(s, 'Installing dependencies:  oars'), 'dnf install ferry installs it with its dependency, oars');
  s = await type(page, 'rpm -q oars'); ok(said(s, 'oars-0.4'), 'rpm -q oars: the dependency is installed too');
  await walk(page, 36, 31, 'across the canal'); ok((await L.state(page)).zone === '/usr/share', 'the ferry crosses to /usr/share');
  // the fog
  s = await cmd(page, { cmd: 'walkto', x: 36, y: 19 }); ok(s.testResult === 'nopath', 'the fog blocks the fountain square');
  s = await type(page, 'dnf history'); ok(said(s, 'install fogmaker') && said(s, 'install ferry'), 'dnf history lists the fogmaker and ferry transactions');
  s = await type(page, 'dnf history undo 1'); ok(has(s, 'fog-gone') && said(s, 'removing fogmaker'), 'dnf history undo 1 removes fogmaker and the fog lifts');
  s = await type(page, 'rpm -q fogmaker'); ok(said(s, 'package fogmaker is not installed'), 'rpm -q fogmaker: it is gone');
  await walk(page, 36, 18, 'the north gate');
  // the north gate
  s = await cmd(page, { cmd: 'walkto', x: 36, y: 14 }); ok(s.testResult === 'nopath', 'the north gate is closed');
  s = await type(page, 'dnf provides /usr/bin/unlock'); ok(said(s, 'keyring-1.4') && has(s, 'provided-unlock'), 'dnf provides /usr/bin/unlock names keyring');
  s = await type(page, 'dnf install keyring'); ok(has(s, 'pkg:keyring'), 'dnf install keyring opens the north gate');
  await walk(page, 36, 14, 'the lair'); s = await L.state(page); ok(s.zone === '/usr/lib64', 'the gate leads to /usr/lib64, the lair');
  // undo and redo a transaction of your own
  s = await type(page, 'dnf history undo 2'); ok(!has(s, 'pkg:ferry'), 'dnf history undo 2 takes the ferry away again');
  s = await type(page, 'dnf install ferry'); ok(has(s, 'pkg:ferry'), 'and dnf install ferry brings it back');
  // the hydra
  s = await L.state(page); const n0 = orphans(s); ok(n0 === 3, `three orphaned libraries guard the lair (${n0})`);
  await walk(page, 24, 13, 'the middle of the lair'); s = await L.state(page);
  const near = s.mobs.filter((m) => m.startsWith('orphan:')).map((m) => { const [x, y] = m.split(':')[2].split(',').map(Number); return [Math.hypot(x - s.x, y - s.y), m.split(':')[1]]; }).sort((p, q) => p[0] - q[0]);
  const head = near[0][1];
  s = await type(page, 'kill ' + head); await new Promise((r) => setTimeout(r, 300)); s = await L.state(page);
  ok(orphans(s) === 4 && said(s, "isn't a process"), 'kill only splits an orphan: they are not processes');
  s = await type(page, 'rpm -q libmoss'); ok(has(s, 'orphan-seen') && said(s, 'nothing requires it'), 'rpm -q libmoss: installed, but nothing needs it');
  s = await type(page, 'dnf autoremove'); ok(has(s, 'hydra-gone') && orphans(s) === 0, 'dnf autoremove removes every orphan: the hydra is gone');
  ok(s.maxMem >= 5, 'the hydra leaves a memory page');
  await closeDialogs(page); s = await until(page, (x) => x.screen === 'done', 'the Bazaar done card'); ok(true, 'the Bazaar region-done card shows');
  s = await L.click(page, 'Keep exploring', { to: 'play' }); ok(s.screen === 'play', 'Keep exploring returns to the Bazaar');
  s = await cmd(page, { cmd: 'noop' }); ok(s.goal === 'secret', 'afterwards the Goal box points at the last secret');
  // saves
  await page.evaluate(() => window.userlandInstance.SendMessage('Game', 'TestCmd', JSON.stringify({ cmd: 'new', n: 2 })));
  await cmd(page, { cmd: 'continue', n: 1 }); s = await L.state(page);
  ok(s.map === 'bazaar' && has(s, 'hydra-gone') && orphans(s) === 0, 'slot 1 continues in the Bazaar with the hydra gone');
  L.clean(page, 'bazaar'); await b.close(); L.done();
})().catch((e) => { console.error(e.message); process.exit(1); });
