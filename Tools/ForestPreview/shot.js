const { chromium } = require('playwright');
const http = require('http'), fs = require('fs'), path = require('path');
const root = __dirname;
const srv = http.createServer((q, r) => { const f = path.join(root, decodeURIComponent(q.url.split('?')[0]));
  fs.readFile(f, (e, d) => { if (e) { r.writeHead(404); return r.end(); } r.writeHead(200, { 'Content-Type': f.endsWith('.html') ? 'text/html' : f.endsWith('.js') ? 'text/javascript' : f.endsWith('.json') ? 'application/json' : f.endsWith('.png') ? 'image/png' : 'text/plain' }); r.end(d); }); }).listen(8765);
(async () => {
  const b = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
  const jobs = process.argv.slice(2).map(s => { const [w, h, name, extra] = s.split(':'); return { w: +w, h: +h, name, extra: extra || '' }; });
  for (const j of jobs) {
    const p = await b.newPage({ viewport: { width: j.w, height: j.h } });
    p.on('console', m => console.log('console:', m.text())); p.on('pageerror', e => console.log('ERR', e.message));
    await p.goto(`http://localhost:8765/preview.html?w=${j.w}&h=${j.h}${j.extra}`);
    await p.waitForFunction('window.__ready', null, { timeout: 240000 });
    const data = await p.evaluate('window.__shot');
    fs.writeFileSync(path.join(root, j.name), Buffer.from(data.split(',')[1], 'base64')); console.log('saved', j.name);
  }
  await b.close(); srv.close();
})();
