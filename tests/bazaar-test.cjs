// Plays the Package Bazaar (/usr) through the game's own commands and movement: rpm and dnf must be found where
// the story puts them, and every gate, the ferry, the fog and the hydra must yield only to the right command, run as
// root where dnf needs it. Then the incident: lantern.service fails and nobody says how to fix it.
const L = require('./lib.cjs');
const { ok, cmd, walk, type, until, closeDialogs } = L;
const has = (s, f) => s.flags.includes(f);
const said = (s, text) => s.console.some((l) => l.includes(text));
const orphans = (s) => L.mobs(s, 'orphan').length;
const WHY = "Why that didn't work";
(async () => {
  const b = await L.launch(); const page = await L.open(b);
  let s = await cmd(page, { cmd: 'new', n: 1 }); await cmd(page, { cmd: 'timescale', f: 2.5 });
  // the end of the first region: every command found, hungd fixed
  await cmd(page, { cmd: 'learn', value: 'cat,kill,ls,chmod,cd,grep,systemctl,journalctl,ss' });
  await cmd(page, { cmd: 'flag', value: 'read:README,revealed-garden,unit:lift.socket,journal-lamp,garden-clear,forkDone,bridge,cron-met,vaultKnown,unit:hall,unit:lift,unit:bridge,got:lamp.conf,unit:lamp,journal-hungd,impostor-dead,boss,bridge-x,ss-impostor,inc1,inc1-stray-dead' });
  s = await type(page, 'cd /usr'); ok(s.map === 'overworld', 'cd /usr is closed until the vault incident is fixed');
  await cmd(page, { cmd: 'flag', value: 'inc1-fixed' });
  s = await until(page, (q) => q.goal === 'enter-bazaar', 'the Bazaar goal', 3000).catch(() => L.state(page)); ok(s.goal === 'enter-bazaar' && s.goalCmd === 'cd /usr', `after the vault incident, the Goal box sends you to the Bazaar (${s.goal}, screen ${s.screen}, ${s.dialogTitle})`);
  s = await type(page, 'cd /usr'); ok(s.map === 'bazaar' && s.zone === '/usr', 'cd /usr opens the Package Bazaar');
  ok(s.screen === 'dialog' && /what you'll learn/.test(s.dialogTitle), `the Bazaar opens with what you'll learn there (${s.dialogTitle})`); await closeDialogs(page);
  s = await type(page, 'rpm -q bash'); ok(said(s, "haven't found rpm"), 'rpm is locked before you find it');
  s = await type(page, 'dnf search ferry'); ok(said(s, "haven't found dnf"), 'dnf is locked before you find it');
  s = await cmd(page, { cmd: 'walkto', x: 16, y: 35 }); ok(s.testResult === 'nopath', 'the market gate is closed');
  // Manifest gives rpm
  await walk(page, 25, 43, 'below Manifest'); await cmd(page, { cmd: 'face', n: 0 }); s = await cmd(page, { cmd: 'act' });
  ok(s.dialogTitle === 'Manifest', 'Manifest the clerk talks'); await closeDialogs(page); s = await L.state(page);
  ok(s.learned.includes('rpm'), 'Manifest gives you rpm'); await closeDialogs(page);
  s = await type(page, 'rpm -q nosuchthing'); ok(said(s, 'package nosuchthing is not installed'), 'rpm -q of a missing package says it is not installed');
  s = await type(page, 'rpm -q bash'); ok(has(s, 'rpmq') && said(s, 'bash-5.2.26-6.el10.x86_64'), 'rpm -q bash prints its version and opens the market gate');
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
  s = await type(page, 'dnf search ferry'); ok(said(s, 'ferry.x86_64 : Carries processes across the canal') && has(s, 'searched-ferry'), 'dnf search ferry finds the ferry package');
  s = await type(page, 'dnf install ferry'); ok(!has(s, 'pkg:ferry') && said(s, 'superuser privileges') && s.dialogTitle === WHY, 'dnf install without sudo: it has to run as root'); await closeDialogs(page);
  s = await type(page, 'sudo dnf install ferry'); ok(has(s, 'pkg:ferry') && said(s, 'Installing dependencies:  oars'), `sudo dnf install ferry installs it with its dependency, oars (${s.screen} ${s.dialogTitle}: ${s.console.slice(-4).join(' / ')})`);
  s = await type(page, 'rpm -q oars'); ok(said(s, 'oars-0.4-1.el10.x86_64'), 'rpm -q oars: the dependency is installed too');
  await walk(page, 36, 31, 'across the canal'); ok((await L.state(page)).zone === '/usr/share', 'the ferry crosses to /usr/share');
  // the fog
  s = await cmd(page, { cmd: 'walkto', x: 36, y: 19 }); ok(s.testResult === 'nopath', 'the fog blocks the fountain square');
  s = await type(page, 'dnf history'); ok(said(s, 'ID | Command line') && said(s, 'install fogmaker') && said(s, 'install ferry'), 'dnf history lists the fogmaker and ferry transactions');
  s = await type(page, 'sudo dnf history undo 1'); ok(has(s, 'fog-gone') && said(s, 'removing fogmaker'), 'dnf history undo 1 removes fogmaker and the fog lifts');
  s = await type(page, 'rpm -q fogmaker'); ok(said(s, 'package fogmaker is not installed'), 'rpm -q fogmaker: it is gone');
  await walk(page, 36, 18, 'the north gate');
  // the north gate
  s = await cmd(page, { cmd: 'walkto', x: 36, y: 14 }); ok(s.testResult === 'nopath', 'the north gate is closed');
  s = await type(page, 'dnf provides /usr/bin/unlock'); ok(said(s, 'keyring-1.4') && has(s, 'provided-unlock'), 'dnf provides /usr/bin/unlock names keyring');
  s = await type(page, 'sudo dnf install keyring'); ok(has(s, 'pkg:keyring'), 'dnf install keyring opens the north gate');
  await walk(page, 36, 14, 'the lair'); s = await L.state(page); ok(s.zone === '/usr/lib64', 'the gate leads to /usr/lib64, the lair');
  // undo and redo a transaction of your own
  s = await type(page, 'sudo dnf history undo 2'); ok(!has(s, 'pkg:ferry'), 'dnf history undo 2 takes the ferry away again');
  s = await type(page, 'sudo dnf install ferry'); ok(has(s, 'pkg:ferry'), 'and dnf install ferry brings it back');
  // the hydra
  s = await L.state(page); const n0 = orphans(s); ok(n0 === 3, `three orphaned libraries guard the lair (${n0})`);
  await walk(page, 24, 13, 'the middle of the lair'); s = await L.state(page);
  const near = L.mobs(s, 'orphan').map((m) => [Math.hypot(m.x - s.x, m.y - s.y), m.pid]).sort((p, q) => p[0] - q[0]);
  const head = near[0][1];
  s = await type(page, 'kill ' + head); await new Promise((r) => setTimeout(r, 300)); s = await L.state(page);
  ok(orphans(s) === 4 && said(s, "isn't a process"), 'kill only splits an orphan: they are not processes'); await closeDialogs(page);
  s = await type(page, 'rpm -q libmoss'); ok(has(s, 'orphan-seen') && said(s, 'nothing requires it'), 'rpm -q libmoss: installed, but nothing needs it');
  s = await type(page, 'sudo dnf autoremove'); ok(has(s, 'hydra-gone') && orphans(s) === 0, `sudo dnf autoremove removes every orphan: the hydra is gone (${s.screen} ${s.dialogTitle} orphans ${orphans(s)}: ${s.console.slice(-4).join(' / ')})`);
  ok(s.maxMem >= 5, 'the hydra leaves a memory page');
  // the incident: lantern.service fails; no steps
  await closeDialogs(page); s = await L.state(page);
  ok(s.goal === 'incident2' && s.goalTag === 'INCIDENT' && !s.goalCmd && !s.marker, 'an incident follows: lantern.service has failed, and the Goal box gives no command');
  s = await type(page, 'systemctl status lantern'); ok(said(s, 'Active: failed') && said(s, 'Loaded: loaded (/usr/lib/systemd/system/lantern.service') && said(s, 'wicks.conf: No such file'), 'systemctl status lantern: failed, and the log names a missing file');
  s = await type(page, 'dnf history | grep lantern'); ok(said(s, 'remove lantern-wicks'), `dnf history | grep lantern finds the transaction that removed it (${s.console.slice(-3).join(' / ')})`);
  s = await type(page, 'dnf provides /usr/share/lantern/wicks.conf'); ok(said(s, 'lantern-wicks-2.1-1.el10.noarch'), 'dnf provides names the package that has the file');
  s = await type(page, 'sudo systemctl restart lantern'); ok(!has(s, 'inc2-fixed') && said(s, 'Job for lantern.service failed'), 'restarting before the file is back still fails');
  s = await type(page, 'sudo dnf install lantern-wicks'); ok(said(s, 'wicks.conf is back'), 'sudo dnf install lantern-wicks puts the file back');
  s = await type(page, 'sudo systemctl restart lantern'); ok(has(s, 'inc2-fixed'), 'sudo systemctl restart lantern: the incident is closed');
  await closeDialogs(page); s = await until(page, (x) => x.screen === 'done', 'the Bazaar done card'); ok(true, 'the Bazaar region-done card shows');
  ok(s.checkId === 'history', 'the done card asks a question about a real dnf history listing');
  s = await cmd(page, { cmd: 'answer', n: 1 }); ok(s.cardText.some((t) => /^Not quite/.test(t) && /Right:/.test(t)), 'a wrong answer says why, and gives the right one');
  s = await L.click(page, 'Keep exploring', { to: 'play' }); ok(s.screen === 'play', 'Keep exploring returns to the Bazaar');
  s = await cmd(page, { cmd: 'noop' }); ok(s.goal === 'secret', 'afterwards the Goal box points at the last secret');
  // saves
  await page.evaluate(() => window.userlandInstance.SendMessage('Game', 'TestCmd', JSON.stringify({ cmd: 'new', n: 2 })));
  await cmd(page, { cmd: 'continue', n: 1 }); s = await L.state(page);
  ok(s.map === 'bazaar' && has(s, 'hydra-gone') && orphans(s) === 0, 'slot 1 continues in the Bazaar with the hydra gone');
  L.clean(page, 'bazaar'); await b.close(); L.done();
})().catch((e) => { console.error(e.message); process.exit(1); });
