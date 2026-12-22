// Pure game rules: the screen only draws what this returns. Tested in tools/rules.test.ts.

export type GameEvent = "scenario_done" | "quest_done" | "streak" | "boss_hit" | "open_chest";

export interface GameState {
  xp: number;
  castle: number; // 1 to 4
  chests: number;
  badges: string[];
  bossHp: number; // shared weekly boss, 0 to BOSS_MAX
  bossesDown: number;
  stars: number; // rarity of the last chest, 0 before the first one
}

export const BOSS_MAX = 100;
export const XP_PER_LEVEL = 60;
export const EVENT_XP: Record<GameEvent, number> = { scenario_done: 25, quest_done: 15, streak: 10, boss_hit: 5, open_chest: 0 };

export const initialState: GameState = { xp: 0, castle: 1, chests: 1, badges: [], bossHp: BOSS_MAX, bossesDown: 0, stars: 0 };

export const castleFor = (xp: number): number => Math.min(4, 1 + Math.floor(xp / XP_PER_LEVEL));

function badgesFor(s: GameState): string[] {
  const earned = [...s.badges];
  const add = (name: string) => { if (!earned.includes(name)) earned.push(name); };
  if (s.xp >= XP_PER_LEVEL) add("Builder");
  if (s.bossesDown >= 1) add("Boss breaker");
  if (s.castle === 4) add("Castle complete");
  return earned;
}

/** `roll` is a number in [0, 1) and decides the chest rarity, so a test can pick it. */
export function apply(state: GameState, event: GameEvent, roll = 0): GameState {
  if (event === "open_chest" && state.chests === 0) return state;
  const s: GameState = { ...state, xp: state.xp + EVENT_XP[event] };
  if (event === "scenario_done") s.chests += 1;
  if (event === "open_chest") {
    s.chests -= 1;
    s.stars = roll < 0.6 ? 3 : roll < 0.9 ? 4 : 5;
    s.xp += s.stars * 4;
  }
  if (event === "boss_hit") {
    s.bossHp = state.bossHp - 20;
    if (s.bossHp <= 0) {
      s.bossesDown += 1;
      s.bossHp = BOSS_MAX;
      s.chests += 2;
    }
  }
  s.castle = castleFor(s.xp);
  s.badges = badgesFor(s);
  return s;
}

const NAMES: GameEvent[] = ["scenario_done", "quest_done", "streak", "boss_hit", "open_chest"];

/** A message from the page that holds this one in an iframe: { type: "magsel-event", event: "quest_done" }. */
export function parseMessage(data: unknown): GameEvent | null {
  if (typeof data !== "object" || data === null) return null;
  const { type, event } = data as { type?: unknown; event?: unknown };
  return type === "magsel-event" && NAMES.includes(event as GameEvent) ? (event as GameEvent) : null;
}
