// Builds Userland: Unity's web build, packed into userland.html. Add --linux for the desktop build too,
// or --linux-only for just the desktop build (leaves userland.html alone).
// Needs Unity 6000.7 (set UNITY to its path if it isn't in the default Unity Hub place).
import { spawnSync } from 'node:child_process';
import { existsSync, mkdirSync, readFileSync } from 'node:fs';
import { join, dirname } from 'node:path';
import { homedir } from 'node:os';
import { fileURLToPath } from 'node:url';
const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const unity = process.env.UNITY || join(homedir(), 'Unity/Hub/Editor/6000.7.0f1/Editor/Unity');
if (!existsSync(unity)) { console.error(`Unity not found at ${unity}; set UNITY.`); process.exit(2); }
const logs = join(homedir(), '.cache', 'userland-build'); mkdirSync(logs, { recursive: true });
spawnSync('python3', ['-I', join(root, 'tools/maps/make-maps.py')], { stdio: 'inherit' });
function unityRun(method) {
  const log = join(logs, method + '.log'); console.log(`Unity: ${method} (log: ${log})`);
  const r = spawnSync(unity, ['-batchmode', '-nographics', '-projectPath', join(root, 'game'), '-executeMethod', 'BuildTools.' + method, '-quit', '-logFile', log], { stdio: 'inherit' });
  const text = readFileSync(log, 'utf8'); const errs = text.split('\n').filter((l) => /error CS|BUILD .*Failed|Scripts have compiler errors/.test(l));
  const line = text.split('\n').find((l) => l.startsWith('BUILD ')); if (line) console.log(line);
  if (r.status !== 0 || errs.length) { console.error(errs.join('\n')); process.exit(1); }
}
const linuxOnly = process.argv.includes('--linux-only');
if (!linuxOnly) {
  unityRun('Web'); spawnSync(process.execPath, [join(root, 'tools/pack-web.mjs')], { stdio: 'inherit' });
  spawnSync(process.execPath, [join(root, 'tools/game-hash.mjs'), '--write'], { stdio: 'inherit' }); // CI checks the build is from these sources
}
if (linuxOnly || process.argv.includes('--linux')) unityRun('Linux');
