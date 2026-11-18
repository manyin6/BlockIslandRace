// 用法：先 dotnet run -c Release，再把 three.module.js 放到 out/，然后 CHROME=<chrome 路径> node shot.mjs
import { chromium } from 'playwright';
import http from 'http'; import fs from 'fs'; import path from 'path';
const root = path.resolve('out');
fs.copyFileSync('index.html', path.join(root, 'index.html'));
const srv = http.createServer((q, s) => { const f = path.join(root, decodeURIComponent(q.url.split('?')[0])); if (!fs.existsSync(f)) { s.writeHead(404); return s.end(); }
  const t = f.endsWith('.js') ? 'text/javascript' : f.endsWith('.png') ? 'image/png' : f.endsWith('.json') ? 'application/json' : 'text/html'; s.writeHead(200, { 'Content-Type': t }); fs.createReadStream(f).pipe(s); }).listen(8765);
const b = await chromium.launch({ executablePath: process.env.CHROME, args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
const p = await b.newPage({ viewport: { width: 1280, height: 720 } });
p.on('console', m => console.log('console:', m.text())); p.on('pageerror', e => console.log('err:', e.message));
for (const v of ['side', 'island', 'track']) {
  await p.goto(`http://localhost:8765/index.html?v=${v}`); await p.waitForFunction(() => document.title === 'done', null, { timeout: 90000 });
  await p.screenshot({ path: `out/preview_${v}.png` }); console.log('shot', v);
}
await b.close(); srv.close(); process.exit(0);
