// Drives the built game in a real Chromium and saves a screenshot after every action.
// The game draws on one canvas, so a run is a list of clicks and typed text at fixed positions in the
// 1280 x 720 layout (the viewport is exactly that size, so one page pixel is one layout pixel).
//
//   node tools/drive_game.cjs <url> <out-folder> <steps.json> [--keep-storage]
//
// steps.json: [{"a":"click","x":640,"y":400},{"a":"name","t":"Sam"},{"a":"shot","n":"map"},{"a":"reload"},
//              {"a":"wait","ms":800},{"a":"key","k":"Enter"},{"a":"text"}]
// Each click or key press is followed by at least 2.5 seconds of settling, polled in 250 ms steps, before the
// screenshot is taken. Needs Playwright (npm i playwright), or PLAYWRIGHT_PATH pointing at an install.
const fs = require('fs');
const path = require('path');

// Playwright is found by the normal module lookup, or from the folder named in PLAYWRIGHT_PATH.
function loadPlaywright() {
  return require(process.env.PLAYWRIGHT_PATH || 'playwright');
}

const [url, out, stepsFile] = process.argv.slice(2);
if (!url || !out || !stepsFile) { console.error('usage: node drive_game.cjs <url> <out-folder> <steps.json>'); process.exit(2); }
const steps = JSON.parse(fs.readFileSync(stepsFile, 'utf8'));
fs.mkdirSync(out, { recursive: true });

async function settle(page, ms) {
  for (let t = 0; t < ms; t += 250) await page.waitForTimeout(250);
}

(async () => {
  const { chromium } = loadPlaywright();
  const browser = await chromium.launch({ headless: true, args: ['--mute-audio', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
  // VIDEO_DIR=<folder> also records the whole run as a .webm (written when the browser closes)
  const rec = process.env.VIDEO_DIR ? { recordVideo: { dir: process.env.VIDEO_DIR, size: { width: 1280, height: 720 } } } : {};
  const ctx = await browser.newContext({ viewport: { width: 1280, height: 720 }, deviceScaleFactor: 1, ...rec });
  const page = await ctx.newPage();
  page.on('console', (m) => { if (/error|exception/i.test(m.text())) console.log('console error:', m.text().slice(0, 200)); });
  page.on('pageerror', (e) => console.log('page error:', String(e).slice(0, 200)));
  page.on('requestfailed', (r) => console.log('request failed:', r.url().slice(0, 120), r.failure() && r.failure().errorText));
  await page.goto(url, { waitUntil: 'domcontentloaded' });
  // the loading overlay disappears once the player has started
  for (let i = 0; i < 240; i++) {
    const hidden = await page.evaluate(() => { const l = document.getElementById('loading'); return !l || getComputedStyle(l).display === 'none'; }).catch(() => false);
    if (hidden) break;
    await page.waitForTimeout(250);
  }
  await settle(page, 3000);
  let n = 0;
  for (const s of steps) {
    n++;
    if (s.a === 'click') { await page.mouse.move(s.x, s.y); await page.mouse.down(); await page.waitForTimeout(80); await page.mouse.up(); await settle(page, s.settle || 2750); }
    else if (s.a === 'name') { for (const ch of s.t) { await page.keyboard.press(ch); await page.waitForTimeout(60); } await settle(page, 1000); }
    else if (s.a === 'key') { await page.keyboard.press(s.k); await settle(page, s.settle || 2750); }
    else if (s.a === 'wait') { await settle(page, s.ms); }
    else if (s.a === 'reload') { await page.reload({ waitUntil: 'domcontentloaded' }); for (let i = 0; i < 240; i++) { const hidden = await page.evaluate(() => { const l = document.getElementById('loading'); return !l || getComputedStyle(l).display === 'none'; }).catch(() => false); if (hidden) break; await page.waitForTimeout(250); } await settle(page, 3000); }
    else if (s.a === 'shot') { const f = path.join(out, String(n).padStart(2, '0') + '_' + s.n + '.png'); await page.screenshot({ path: f }); console.log('shot', f); }
  }
  await ctx.close();
  await browser.close();
})();
