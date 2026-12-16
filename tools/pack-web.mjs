// Packs Unity's web build (build/web/Build/*) into one offline HTML file: userland.html.
// Each part is gzipped and base64-encoded; the page unzips it with DecompressionStream into blob: URLs,
// so it opens from file:// with no server and no network.
import { readFileSync, writeFileSync } from 'node:fs';
import { gzipSync } from 'node:zlib';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';
const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const b = join(root, 'build', 'web', 'Build');
const part = (f) => gzipSync(readFileSync(join(b, f)), { level: 9 }).toString('base64');
const shell = readFileSync(join(root, 'web', 'shell.html'), 'utf8');
const version = JSON.parse(readFileSync(join(root, 'package.json'), 'utf8')).version;
const parts = {
  loader: readFileSync(join(b, 'web.loader.js'), 'utf8').replace(/<\/script/gi, '<\\/script'),
  framework: part('web.framework.js'), wasm: part('web.wasm'), data: part('web.data'),
};
let html = shell
  .replaceAll('/*@VERSION@*/', version) // twice: the loading screen and Unity's productVersion
  .replace('/*@LOADER@*/', () => parts.loader)
  .replace('"@FRAMEWORK@"', () => JSON.stringify(parts.framework))
  .replace('"@WASM@"', () => JSON.stringify(parts.wasm))
  .replace('"@DATA@"', () => JSON.stringify(parts.data));
if (/\/\*@(VERSION|LOADER)@\*\/|"@(FRAMEWORK|WASM|DATA)@"/.test(html)) throw new Error('a placeholder in web/shell.html was not filled');
const out = join(root, 'userland.html');
writeFileSync(out, html);
console.log(`wrote userland.html: ${(html.length / 1048576).toFixed(1)} MB`);
