// Plays the whole first region and the Unit Vault through the game's own commands and movement:
// every ability must be found where the story puts it, and every gate must open only with its command, typed the
// way it works on a real machine (sudo, ./script, a file for grep). Mistakes stop the game with a "why" card.
const L = require('./lib.cjs');
const { ok, cmd, walk, type, until, closeDialogs } = L;
const has = (s, f) => s.flags.includes(f);
const WHY = "Why that didn't work";
// Stops every visible mob of a kind near where the hero stands. If a mob knocks the hero out (an "Out of memory"
// respawn at the area's entrance), close the dialog, walk back to the spot and carry on.
async function killAll(page, kind, what) {
  const spot = await L.state(page);
  for (let round = 0; round < 30; round++) {
    let s = await L.state(page);
    if (s.screen === 'dialog' || s.screen === 'check') { await closeDialogs(page); s = await L.state(page); }
    if (Math.abs(s.x - spot.x) + Math.abs(s.y - spot.y) > 2) { await walk(page, spot.x, spot.y, 'back to the fight'); s = await L.state(page); }
    const left = L.mobs(s, kind).filter((m) => m.seen && Math.hypot(m.x - s.x, m.y - s.y) < 13);
    if (!left.length) { await new Promise((r) => setTimeout(r, 400)); const again = await L.state(page); if (again.screen === 'play' && Math.abs(again.x - spot.x) + Math.abs(again.y - spot.y) <= 2) return; continue; }
    for (const m of left) await type(page, `kill ${m.pid}`);
    await closeDialogs(page);
  }
  throw new Error('could not stop every ' + what);
}
(async () => {
  const b = await L.launch(); const page = await L.open(b);
  let s = await cmd(page, { cmd: 'new', n: 1 }); await cmd(page, { cmd: 'timescale', f: 2.5 });
  ok(s.screen === 'play' && s.zone === '/home/you', 'a new game starts in /home/you');
  s = await type(page, 'cat README'); ok(s.console.some((l) => l.includes("haven't found cat")), 'cat is locked before you find it');
  // cat
  await walk(page, 38, 39, 'the cat item'); s = await until(page, (x) => x.learned.includes('cat'), 'cat'); ok(s.dialogTitle.includes('cat'), 'walking onto the glowing item gives cat'); await closeDialogs(page);
  await walk(page, 35, 38, 'next to README'); s = await type(page, 'cat README'); ok(s.dialogTitle === 'README' && s.dialogText.includes('cat'), 'cat README prints the README'); await closeDialogs(page);
  s = await type(page, 'cat nothing'); ok(s.console.some((l) => l.includes('No such file or directory')), 'cat of a missing file errors like cat');
  // kill
  await walk(page, 44, 37, 'below the kill package'); await cmd(page, { cmd: 'face', n: 0 }); s = await cmd(page, { cmd: 'act' });
  ok(s.learned.includes('kill') && s.dialogTitle.includes('kill'), 'the package in the clearing installs kill'); await closeDialogs(page);
  s = await type(page, 'chmod +x x'); ok(s.console.some((l) => l.includes("haven't found chmod")), 'chmod is locked until found');
  s = await type(page, 'kill'); ok(s.console.some((l) => l.includes('kill: usage')) && s.dialogTitle === WHY, 'kill with no PID prints its usage, and a card says why');
  ok(s.screen === 'dialog', 'the why card waits for the player'); await closeDialogs(page);
  // the garden
  await walk(page, 39, 28, 'the middle of the garden');
  for (let round = 0; round < 6 && !has(await L.state(page), 'garden-clear'); round++) {
    await killAll(page, 'runaway', 'runaway in the garden');
    const st = await L.state(page); if (st.screen !== 'play') await closeDialogs(page);
    const r = st.mobs.find((m) => m.startsWith('runaway:')); if (r) { const [x, y] = r.split(':')[2].split(',').map(Number); await cmd(page, { cmd: 'walkto', x, y }); await new Promise((res) => setTimeout(res, 600)); }
  }
  s = await until(page, (x) => has(x, 'garden-clear'), 'garden clear'); ok(true, 'kill PID stops every runaway; the garden is clear');
  await walk(page, 40, 24, 'below the ls package'); await cmd(page, { cmd: 'face', n: 0 }); s = await cmd(page, { cmd: 'act' });
  ok(s.learned.includes('ls'), 'the garden package installs ls'); await closeDialogs(page);
  s = await cmd(page, { cmd: 'walkto', x: 48, y: 18 }); ok(s.testResult === 'nopath', 'the hidden path is closed before ls -a');
  s = await type(page, 'ls'); ok(s.console.some((l) => l.includes('notes.txt')) && !s.console.slice(-2).some((l) => l.includes('.trash')), 'ls lists the garden without hidden names');
  s = await type(page, 'ls -a'); ok(s.flags.some((f) => f.startsWith('reveal:48,')), 'ls -a reveals the dotted path');
  // .trash and the forklings: a parent forks copies; stop the parent, or the whole process group
  await walk(page, 45, 11, '.trash'); s = await L.state(page); ok(s.zone === '/home/you/.trash', 'the hidden path leads to /home/you/.trash');
  s = await until(page, (x) => L.mobs(x, 'fork').some((m) => !m.parent), 'the parent forks a copy', 20000);
  const parent = L.mobs(s, 'fork').find((m) => m.parent), child = L.mobs(s, 'fork').find((m) => !m.parent);
  ok(parent && child.ppid === parent.pid, `a copy's PPID is its parent's PID (${child.ppid} = ${parent.pid})`);
  await walk(page, child.x, child.y + 2, 'near a copy'); s = await type(page, 'kill ' + child.pid);
  ok(s.dialogTitle === WHY && /parent/.test(s.dialogText), 'stopping a copy while the parent runs: a card says the parent forks another'); await closeDialogs(page);
  s = await type(page, 'kill -' + parent.pid); ok(s.console.some((l) => l.includes('invalid signal specification')), 'kill -PGID without -- reads the number as a signal, as bash does'); await closeDialogs(page);
  s = await L.state(page); const p2 = L.mobs(s, 'fork').find((m) => m.parent); await walk(page, p2.x, p2.y + 2, 'near the parent');
  s = await type(page, 'kill ' + p2.pid); ok(!L.mobs(s, 'fork').some((m) => m.parent) && L.mobs(s, 'fork').every((m) => m.ppid === '1'), 'killing the parent stops the forking; PID 1 adopts the copies');
  if (L.mobs(s, 'fork').length) { s = await type(page, 'kill -- -' + p2.pid); }
  s = await until(page, (x) => has(x, 'forkDone'), 'forklings gone', 8000); ok(true, 'kill -- -PGID stops the whole group'); await closeDialogs(page);
  await walk(page, 45, 5, 'below the chmod package'); await cmd(page, { cmd: 'face', n: 0 }); s = await cmd(page, { cmd: 'act' }); ok(s.learned.includes('chmod'), '.trash holds chmod'); await closeDialogs(page);
  // the bridge
  await walk(page, 26, 7, 'by bridge.sh'); s = await cmd(page, { cmd: 'walkto', x: 12, y: 8 }); ok(s.testResult === 'nopath', 'the river blocks the way west');
  s = await type(page, './bridge.sh'); ok(s.console.some((l) => l.includes('Permission denied')) && !has(s, 'bridge'), './bridge.sh before chmod: Permission denied'); await closeDialogs(page);
  s = await type(page, 'chmod 644 bridge.sh'); ok(!has(s, 'bridge-x'), 'a mode without +x does not make it executable');
  s = await type(page, 'chmod +x bridge.sh'); ok(has(s, 'bridge-x') && !has(s, 'bridge'), 'chmod +x makes it executable, and does not run it');
  s = await type(page, 'bridge.sh'); ok(s.console.some((l) => l.includes('command not found')) && s.dialogTitle === WHY && !has(s, 'bridge'), 'a bare name is looked up in PATH: command not found'); await closeDialogs(page);
  s = await type(page, './bridge.sh'); ok(has(s, 'bridge'), './bridge.sh runs the script and builds the bridge');
  // /etc: cron, cd, grep
  await walk(page, 12, 7, 'below cron'); await cmd(page, { cmd: 'face', n: 0 }); await cmd(page, { cmd: 'act' }); await closeDialogs(page);
  s = await L.state(page); ok(s.learned.includes('cd'), 'cron the owl teaches cd');
  s = await type(page, 'cd ~'); ok(s.zone === '/home/you', 'cd ~ goes home'); s = await type(page, 'cd /etc'); ok(s.zone === '/etc', 'cd /etc comes back');
  s = await type(page, 'cd /etc/systemd/system'); ok(s.map === 'overworld', 'cd to the vault fails before you know the way');
  await walk(page, 17, 16, 'below the grep package'); await cmd(page, { cmd: 'face', n: 0 }); s = await cmd(page, { cmd: 'act' }); ok(s.learned.includes('grep'), 'the town package installs grep'); await closeDialogs(page);
  await walk(page, 11, 23, 'the marsh'); s = await type(page, 'grep vault'); ok(!has(s, 'vaultKnown') && s.dialogTitle === WHY, 'grep with no file reads standard input: a card says to name the files'); await closeDialogs(page);
  s = await type(page, 'grep vault *'); ok(has(s, 'vaultKnown') && s.console.some((l) => l.includes('/etc/systemd/system')), 'grep vault * finds the log line with the way to the vault');
  // the Unit Vault
  s = await type(page, 'cd /etc/systemd/system'); ok(s.map === 'vault' && s.zone === '/etc/systemd/system', 'cd /etc/systemd/system enters the Unit Vault');
  await closeDialogs(page); s = await type(page, 'ls | grep lamp'); { const out = s.console.slice(s.console.lastIndexOf('$ ls | grep lamp') + 1).filter((l) => !/^Done!/.test(l)); ok(out.length === 1 && out[0] === 'lamp.service', `a pipe into grep: ls | grep lamp prints only lamp.service (${out.join(' / ')})`); }
  s = await type(page, 'systemctl start hall'); ok(s.console.some((l) => l.includes("haven't found systemctl")), 'systemctl is locked until found');
  await walk(page, 23, 35, 'below the systemctl package'); await cmd(page, { cmd: 'face', n: 0 }); s = await cmd(page, { cmd: 'act' }); ok(s.learned.includes('systemctl'), 'the hall package installs systemctl'); await closeDialogs(page);
  s = await cmd(page, { cmd: 'walkto', x: 19, y: 30 }); ok(s.testResult === 'nopath', 'the hall gate is shut while hall.service is inactive');
  s = await type(page, 'systemctl status hall'); ok(s.console.some((l) => l.includes('Active: inactive (dead)')) && s.console.some((l) => l.includes('Loaded: loaded (/etc/systemd/system/hall.service')), 'systemctl status shows a real status block: Loaded, Active: inactive (dead)');
  s = await type(page, 'systemctl start hall'); ok(!has(s, 'unit:hall') && s.console.some((l) => l.includes('Access denied')) && s.dialogTitle === WHY, 'starting a unit without sudo: Access denied, and a card says why'); await closeDialogs(page);
  s = await type(page, 'sudo systemctl start hall'); ok(has(s, 'unit:hall'), 'sudo systemctl start hall opens the gate');
  await walk(page, 20, 30, 'the socket room');
  await killAll(page, 'runaway', 'runaway in the socket room');
  s = await cmd(page, { cmd: 'walkto', x: 19, y: 24 }); ok(s.testResult === 'nopath', 'the pit blocks the way north');
  s = await type(page, 'sudo systemctl start lift.socket'); ok(has(s, 'unit:lift.socket') && !has(s, 'unit:lift'), 'starting lift.socket only listens; the lift is not up yet');
  await walk(page, 23, 29, 'the port plate'); s = await until(page, (x) => has(x, 'unit:lift'), 'socket activation'); ok(has(s, 'lift-by-socket'), 'stepping on the port starts lift.service (socket activation)'); await closeDialogs(page);
  await walk(page, 19, 20, 'the requires room');
  s = await type(page, 'cat bridge.service'); ok(s.dialogText.includes('Requires=power.service'), 'bridge.service shows Requires=power.service'); await closeDialogs(page);
  s = await type(page, 'cat /etc/systemd/system/bridge.service'); ok(s.dialogText.includes('Requires=power.service'), 'cat takes a full path too'); await closeDialogs(page);
  s = await type(page, 'sudo systemctl start bridge'); ok(has(s, 'unit:bridge') && has(s, 'unit:power'), 'starting bridge also starts power (Requires=)');
  await closeDialogs(page);
  await walk(page, 28, 18, 'the east gate'); await killAll(page, 'runaway', 'runaway in the east room');
  await walk(page, 34, 15, 'below the journalctl package'); await closeDialogs(page); await cmd(page, { cmd: 'face', n: 0 }); await cmd(page, { cmd: 'act' }); s = await until(page, (x) => x.learned.includes('journalctl'), 'journalctl package', 5000); ok(true, 'the east room holds journalctl'); await closeDialogs(page);
  await killAll(page, 'runaway', 'runaway in the east room');
  s = await type(page, 'sudo systemctl restart lamp'); ok(!has(s, 'unit:lamp') && s.console.some((l) => l.includes('Job for lamp.service failed')), 'lamp.service fails while its config is missing');
  s = await type(page, 'journalctl -u lamp'); ok(s.console.some((l) => l.includes('cannot read /etc/lamp.conf')), 'journalctl -u lamp shows why it failed');
  await walk(page, 35, 21, 'lamp.conf'); s = await until(page, (x) => has(x, 'got:lamp.conf'), 'lamp.conf'); await closeDialogs(page);
  s = await type(page, 'sudo systemctl restart lamp'); ok(has(s, 'unit:lamp'), 'after lamp.conf is back, restart lamp works and the north gate opens');
  await walk(page, 19, 10, 'the antechamber'); s = await type(page, 'cat wall.txt'); ok(s.dialogText.includes('ss -ltnp'), 'the wall teaches ss -ltnp'); await closeDialogs(page);
  s = await L.state(page); ok(s.learned.includes('ss'), 'reading the wall gives ss');
  // the boss
  await walk(page, 19, 7, 'the boss room door');
  s = await type(page, 'systemctl restart hungd'); ok(!has(s, 'boss'), 'restarting hungd fails while its port is taken');
  s = await type(page, 'journalctl -u hungd'); ok(s.console.some((l) => l.includes('Address already in use')) && !s.console.some((l) => l.includes('31337')) && L.mobs(s, 'impostor').every((m) => !m.seen), 'journalctl -u hungd says Address already in use, but not who holds the port');
  s = await type(page, 'ss -ltnp'); ok(!s.console.slice(-3).some((l) => l.includes('users:')) && s.dialogTitle === WHY, 'ss -ltnp without root shows no process for other users\' sockets'); await closeDialogs(page);
  s = await type(page, 'sudo ss -ltnp'); ok(s.console.some((l) => l.includes('users:(("impostor",pid=31337,fd=3))')) && L.mobs(s, 'impostor').some((m) => m.seen), 'sudo ss -ltnp names PID 31337 on port 8080 and reveals it');
  s = await type(page, 'kill 31337'); ok(L.mobs(s, 'impostor').length === 1 && s.dialogTitle === WHY, 'PID 31337 catches TERM, and a card says why'); await closeDialogs(page);
  s = await type(page, 'kill -9 31337'); ok(has(s, 'impostor-dead'), 'kill -9 31337 frees the port');
  s = await type(page, 'sudo systemctl restart hungd'); ok(has(s, 'boss'), 'restart hungd: active (running)');
  ok(s.maxMem >= 5, 'hungd gives a memory page');
  // the incident: exit.service fails, and the Goal box gives no steps
  await closeDialogs(page); s = await until(page, (q) => q.goal === 'incident1' && q.screen === 'play', 'the incident', 5000).catch(() => L.state(page));
  ok(s.goal === 'incident1' && s.goalTag === 'INCIDENT' && !s.goalCmd && !s.marker && !(await L.buttons(page)).some((x) => x.t === 'Type it for me'), `an incident follows: no command, no marker, no Type it (${s.screen} ${s.goal} ${s.goalTag} cmd "${s.goalCmd}" marker ${s.marker})`);
  s = await type(page, 'systemctl status exit'); ok(s.console.some((l) => l.includes('Active: failed')) && s.console.some((l) => l.includes('Address already in use')), 'systemctl status exit: failed, and its last log lines say the port is taken');
  const port = s.flags.find((f) => f.startsWith('inc1:port=')).split('=')[1], spid = s.flags.find((f) => f.startsWith('inc1:pid=')).split('=')[1];
  s = await type(page, 'sudo ss -ltnp'); ok(s.console.some((l) => l.includes(':' + port) && l.includes('pid=' + spid)), `sudo ss -ltnp shows who holds port ${port}`);
  const st = L.mobs(s, 'stray')[0]; ok(st && st.seen, 'the process holding it shows up'); await walk(page, st.x, st.y + 1, 'near the stray');
  s = await type(page, 'kill ' + spid); ok(has(s, 'inc1-stray-dead'), 'kill PID frees the port');
  s = await type(page, 'sudo systemctl restart exit'); ok(has(s, 'inc1-fixed'), 'sudo systemctl restart exit: the incident is closed');
  await closeDialogs(page); s = await until(page, (x) => x.screen === 'done', 'the region-done card');
  ok(s.checkId === 'status' && s.checkOptions.length >= 3, 'the region-done card asks a question about a real systemctl status block');
  s = await cmd(page, { cmd: 'answer', n: 0 }); ok(s.cardText.some((t) => /^Right/.test(t)), 'answering it says why');
  await cmd(page, { cmd: 'screen', value: 'pause' }); await cmd(page, { cmd: 'closeall' });
  // the secret in /home/you
  await page.evaluate(() => window.userlandInstance.SendMessage('Game', 'TestCmd', JSON.stringify({ cmd: 'new', n: 2 })));
  await cmd(page, { cmd: 'continue', n: 1 }); s = await L.state(page); ok(s.flags.includes('boss') && s.map === 'vault', 'slot 1 continues where it was saved');
  s = await type(page, 'cd ~'); ok(s.zone === '/home/you', 'cd ~ from the vault goes home'); s = await type(page, 'ls -a');
  await walk(page, 52, 38, 'the .cache memory page'); s = await until(page, (x) => x.flags.includes('got:mem-cache'), 'memory page'); ok(s.maxMem >= 6, 'ls -a at home reveals .cache and its memory page');
  L.clean(page, 'world walk'); await b.close(); L.done();
})().catch((e) => { console.error(e.message); process.exit(1); });
