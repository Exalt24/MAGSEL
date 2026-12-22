// Drives the built page in headless Chromium and saves screenshots.
//   node tools/drive.cjs <url> <out folder> [path to the playwright package]
const assert = require("node:assert/strict");
const { chromium } = require(process.argv[4] || "playwright");

(async () => {
  const [url, out] = process.argv.slice(2);
  const browser = await chromium.launch({ args: ["--mute-audio", "--use-gl=swiftshader", "--enable-unsafe-swiftshader"] });
  const errors = [];
  for (const [name, width, height] of [["desktop", 1280, 900], ["phone", 390, 844]]) {
    const page = await browser.newPage({ viewport: { width, height } });
    page.on("pageerror", (e) => errors.push(e.message));
    page.on("console", (m) => m.type() === "error" && errors.push(m.text()));
    const text = (id) => page.getByTestId(id).innerText();
    const press = (label) => page.getByRole("button", { name: label }).click();
    await page.goto(url);
    await page.locator("[data-testid=pixi] canvas").waitFor();
    await page.waitForFunction(() => document.querySelector("[data-testid=rive]").dataset.machine);
    await page.waitForTimeout(800);
    await page.screenshot({ path: `${out}/${name}-start.png`, fullPage: true });

    await press("Open mystery chest");
    await page.waitForTimeout(900);
    await page.screenshot({ path: `${out}/${name}-chest.png`, fullPage: true });
    assert.equal(await text("chests"), "0");
    assert.ok(await page.getByRole("button", { name: "Open mystery chest" }).isDisabled());
    assert.match(await page.getByTestId("rive").getAttribute("data-stars"), /^[345]$/);

    for (let i = 0; i < 3; i++) await press("Scenario finished");
    await page.getByTestId("lottie").locator("svg").waitFor();
    await page.waitForTimeout(700);
    await page.screenshot({ path: `${out}/${name}-badge.png`, fullPage: true });
    for (let i = 0; i < 5; i++) await press("Hit the weekly boss");
    assert.equal(await text("downs"), "1");
    for (let i = 0; i < 6; i++) await press("Quest finished");
    assert.equal(await text("castle"), "4");
    await page.waitForTimeout(2500);
    await page.screenshot({ path: `${out}/${name}-castle.png`, fullPage: true });
    assert.match(await text("badges"), /Builder.*Boss breaker.*Castle complete|Boss breaker.*Castle complete/);

    const before = await text("xp");
    await page.evaluate(() => window.postMessage({ type: "magsel-event", event: "streak" }, window.location.origin));
    await page.waitForFunction((x) => document.querySelector("[data-testid=xp]").textContent !== x, before);
    const wide = await page.evaluate(() => document.documentElement.scrollWidth);
    assert.ok(wide <= width, `page is ${wide}px wide in a ${width}px window`);
    console.log(name, "ok, xp", await text("xp"), "badges", await text("badges"));
    await page.close();
  }
  await browser.close();
  assert.deepEqual(errors, []);
})().catch((e) => { console.error(e); process.exit(1); });
