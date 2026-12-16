// The reverse of pack-web.mjs: takes the Unity web build back out of the committed userland.html
// into build/web/Build/ (web.loader.js, web.framework.js, web.wasm, web.data).
// CI has no Unity licence, so it can't rebuild the player; it unpacks the committed one instead and
// runs pack-web.mjs on it, then checks the result holds the same page and the same parts as the committed file.
// Fails if userland.html doesn't follow web/shell.html outside the four packed parts.
// Usage: node tools/unpack-web.mjs [page.html] [out dir]   (defaults: userland.html, build/web/Build)
import { readFileSync, writeFileSync, mkdirSync } from 'node:fs';
import { gunzipSync } from 'node:zlib';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';
const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const html = readFileSync(process.argv[2] || join(root, 'userland.html'), 'utf8');
const version = JSON.parse(readFileSync(join(root, 'package.json'), 'utf8')).version;
const shell = readFileSync(join(root, 'web', 'shell.html'), 'utf8').replaceAll('/*@VERSION@*/', version);
// The shell is fixed text around four holes, in this order.
const holes = ['/*@LOADER@*/', '"@FRAMEWORK@"', '"@WASM@"', '"@DATA@"'];
const pieces = []; let rest = shell;
for (const h of holes) {
  const i = rest.indexOf(h); if (i < 0 || rest.indexOf(h, i + 1) >= 0) throw new Error(`web/shell.html must hold ${h} exactly once`);
  pieces.push(rest.slice(0, i)); rest = rest.slice(i + h.length);
}
pieces.push(rest);
const fail = (what) => { console.error(`userland.html doesn't match web/shell.html (${what}). Rebuild with npm run build, or npm run pack after editing web/shell.html.`); process.exit(1); };
if (!html.startsWith(pieces[0])) fail('the start of the page');
let at = pieces[0].length; const found = [];
for (let k = 1; k < pieces.length; k++) {
  const end = k < pieces.length - 1 ? html.indexOf(pieces[k], at) : html.length - pieces[k].length;
  if (end < at || html.slice(end, end + pieces[k].length) !== pieces[k]) fail(`the text after ${holes[k - 1]}`);
  found.push(html.slice(at, end)); at = end + pieces[k].length;
}
const [loader, ...packed] = found;
const out = process.argv[3] || join(root, 'build', 'web', 'Build'); mkdirSync(out, { recursive: true });
writeFileSync(join(out, 'web.loader.js'), loader.replace(/<\\\/script/gi, (m) => '</' + m.slice(3)));
for (const [name, json] of [['web.framework.js', packed[0]], ['web.wasm', packed[1]], ['web.data', packed[2]]]) {
  const bytes = gunzipSync(Buffer.from(JSON.parse(json), 'base64'));
  writeFileSync(join(out, name), bytes);
  console.log(`${name}: ${(bytes.length / 1048576).toFixed(1)} MB`);
}
console.log(`unpacked the Unity web build into ${out}`);
