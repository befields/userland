// One offline file: it opens from file:// with no network at all, keeps a strict CSP, and its QR codes
// match the reference encoder from Gatekeeper.
const fs = require('fs');
const L = require('./lib.cjs');
const { QR } = require('./qr-ref.js');
const { ok, cmd } = L;
(async () => {
  const html = fs.readFileSync(L.FILE, 'utf8');
  ok(/Content-Security-Policy" content="default-src 'none'/.test(html), 'the file carries a default-src none CSP');
  ok(!/https?:\/\/(?!(?:docs\.redhat\.com|man7\.org)[/"'\s])[a-z]/i.test(html.split(/<script\b[^>]*>[\s\S]*?<\/script\b[^>]*>/i).join(' ')), 'the page shell links nowhere');
  ok(fs.statSync(L.FILE).size < 25 * 1024 * 1024, `the file stays under 25 MB (${(fs.statSync(L.FILE).size / 1048576).toFixed(1)} MB)`);
  const b = await L.launch(); const page = await L.open(b);
  await cmd(page, { cmd: 'new', n: 1 }); await new Promise((r) => setTimeout(r, 1500));
  for (const t of ['https://docs.redhat.com/en/documentation/red_hat_enterprise_linux/10/administer-managing_system_services_with_systemctl', 'https://man7.org/linux/man-pages/man1/ls.1.html', 'Userland']) {
    const s = await cmd(page, { cmd: 'qr', text: t }); const ref = QR.encode(t).mod.map((r) => r.map((x) => (x ? '1' : '0')).join('')).join('/') + '/';
    ok(s.testResult === ref, `QR for "${t.slice(0, 40)}" matches the reference encoder`);
  }
  L.clean(page, 'offline'); await b.close(); L.done();
})().catch((e) => { console.error(e.message); process.exit(1); });
