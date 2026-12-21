// One SHA-256 over the Unity sources the web build is made from (game/Assets, game/Packages, game/ProjectSettings).
// npm run build writes it to game-source.sha256 after a successful web build. CI can't run Unity, so it runs
// this with --check: if game/ changed but the build (and this stamp) wasn't redone, the check fails.
import { createHash } from 'node:crypto';
import { readdirSync, readFileSync, writeFileSync, existsSync } from 'node:fs';
import { join, dirname, relative, sep } from 'node:path';
import { fileURLToPath } from 'node:url';
const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const stampFile = join(root, 'game-source.sha256');
function files(dir) {
  return readdirSync(dir, { withFileTypes: true }).flatMap((e) => (e.isDirectory() ? files(join(dir, e.name)) : e.isFile() ? [join(dir, e.name)] : []));
}
export function gameHash() {
  const h = createHash('sha256');
  const list = ['Assets', 'Packages', 'ProjectSettings'].flatMap((d) => files(join(root, 'game', d)))
    .map((f) => relative(root, f).split(sep).join('/')).sort();
  for (const f of list) {
    let bytes = readFileSync(join(root, f));
    // BuildTools.Setup() writes the local Unity path into this one setting on every build; it isn't a source change
    if (f === 'game/ProjectSettings/ProjectSettings.asset') bytes = Buffer.from(bytes.toString('utf8').replace(/^(\s*additionalIl2CppArgs:).*$/m, '$1'));
    h.update(f + '\0').update(createHash('sha256').update(bytes).digest('hex') + '\n');
  }
  return h.digest('hex');
}
if (process.argv[1] === fileURLToPath(import.meta.url)) {
  const now = gameHash();
  if (process.argv.includes('--write')) { writeFileSync(stampFile, now + '\n'); console.log('wrote game-source.sha256: ' + now); }
  else if (process.argv.includes('--check')) {
    const was = existsSync(stampFile) ? readFileSync(stampFile, 'utf8').trim() : '(missing)';
    if (was !== now) { console.error(`game/ changed since the committed build (stamp ${was}, sources ${now}). Run npm run build and commit userland.html and game-source.sha256.`); process.exit(1); }
    console.log('game-source.sha256 matches game/: the committed build was made from these sources');
  } else console.log(now);
}
