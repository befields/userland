// Runs every test group as its own process, one at a time (USERLAND_JOBS=n to run more at once; the 3D world is slow on software rendering, so parallel groups starve each other), so none runs long.
// Group names can be passed to run only some: node tests/run-all.cjs world booth
const { spawn } = require('child_process');
const path = require('path');
const T = (f, ...a) => [path.join(__dirname, f), ...a];
// world, guide and bazaar played the old command-line regions, and area1 the lock plates, which the beginner levels wall off; they stay in the repo
// for when an area brings that ground back, and run by name: node tests/run-all.cjs world. areas plays areas 2 to 10 on its own (levels plays them after area 1).
const OLD = { world: T('world-test.cjs'), guide: T('guide-test.cjs'), bazaar: T('bazaar-test.cjs'), area1: T('area1-test.cjs'), areas: T('areas-test.cjs'), legibility: T('legibility-test.cjs') };
const GROUPS = { levels: T('levels-test.cjs'), controls: T('controls-test.cjs'), gamepad: T('gamepad-test.cjs'), booth: T('booth-test.cjs'), demo: T('demo-test.cjs'), ui: T('ui-test.cjs'), offline: T('offline-test.cjs'), 'sizes-dark': T('sizes-test.cjs', 'dark'), 'sizes-light': T('sizes-test.cjs', 'light') };
const LIMIT = 10 * 60 * 1000;
const want = process.argv.slice(2); const names = want.length ? want : Object.keys(GROUPS);
for (const n of want) if (OLD[n] && !GROUPS[n]) GROUPS[n] = OLD[n];
for (const n of names) if (!GROUPS[n]) { console.error(`unknown group ${n}; groups: ${Object.keys(GROUPS).join(', ')}`); process.exit(2); }
const jobs = Math.max(1, +process.env.USERLAND_JOBS || 1), queue = [...names], results = []; const t0 = Date.now();
const run = () => new Promise((done) => {
  const next = () => {
    const n = queue.shift(); if (!n) return done();
    const start = Date.now(), log = []; const child = spawn(process.execPath, GROUPS[n], { stdio: ['ignore', 'pipe', 'pipe'] });
    const kill = setTimeout(() => { log.push(Buffer.from(`\nTIMEOUT after ${LIMIT / 60000} min\n`)); child.kill('SIGKILL'); }, LIMIT);
    child.stdout.on('data', (d) => log.push(d)); child.stderr.on('data', (d) => log.push(d));
    child.on('close', (code) => {
      clearTimeout(kill); const secs = Math.round((Date.now() - start) / 1000), text = Buffer.concat(log).toString(); results.push({ n, code, secs });
      console.log(`\n===== ${n}: ${code === 0 ? 'passed' : 'FAILED'} in ${secs} s =====`);
      if (code !== 0 || process.env.USERLAND_VERBOSE) console.log(text); else console.log(text.trim().split('\n').slice(-1).join('\n'));
      next();
    });
  };
  next();
});
Promise.all(Array.from({ length: Math.min(jobs, names.length) }, run)).then(() => {
  console.log(`\n${results.map((r) => `${r.code === 0 ? 'ok  ' : 'FAIL'} ${r.n} (${r.secs} s)`).join('\n')}\ntotal ${Math.round((Date.now() - t0) / 1000)} s`);
  if (results.some((r) => r.code !== 0)) process.exitCode = 1;
});
