import { test } from "node:test";
import assert from "node:assert/strict";
import { apply, BOSS_MAX, castleFor, initialState, parseMessage, type GameEvent, type GameState } from "../src/rules.ts";

test("a chest cannot be opened when there is none", () => {
  const empty = { ...initialState, chests: 0 };
  assert.equal(apply(empty, "open_chest", 0.99), empty);
});

test("five boss hits bring the boss down once, refill it and pay two chests", () => {
  let s: GameState = initialState;
  for (let i = 0; i < 5; i++) s = apply(s, "boss_hit");
  assert.deepEqual([s.bossesDown, s.bossHp, s.chests, s.badges.includes("Boss breaker")], [1, BOSS_MAX, 3, true]);
});

test("chest rarity follows the roll", () => {
  assert.deepEqual([0, 0.59, 0.6, 0.89, 0.9, 0.999].map((r) => apply(initialState, "open_chest", r).stars), [3, 3, 4, 4, 5, 5]);
});

test("random runs keep the rules: no negative chests, castle matches xp, badges never repeat or vanish", () => {
  const events: GameEvent[] = ["scenario_done", "quest_done", "streak", "boss_hit", "open_chest"];
  for (let seed = 1; seed <= 200; seed++) {
    let r = seed;
    const next = () => (r = (r * 48271) % 2147483647) / 2147483647;
    let s: GameState = initialState;
    for (let i = 0; i < 80; i++) {
      const before = s;
      s = apply(s, events[Math.floor(next() * events.length)], next());
      assert.ok(s.chests >= 0 && s.xp >= before.xp && s.castle === castleFor(s.xp) && s.bossHp > 0 && s.bossHp <= BOSS_MAX);
      assert.equal(new Set(s.badges).size, s.badges.length);
      assert.ok(before.badges.every((b) => s.badges.includes(b)));
    }
  }
});

test("only a well formed message from the host page is an event", () => {
  assert.equal(parseMessage({ type: "magsel-event", event: "quest_done" }), "quest_done");
  for (const bad of [null, "quest_done", { event: "quest_done" }, { type: "magsel-event", event: "drop_table" }]) assert.equal(parseMessage(bad), null);
});
