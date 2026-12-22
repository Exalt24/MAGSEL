import { useCallback, useEffect, useState } from "react";
import { createRoot } from "react-dom/client";
import { BadgePop, RarityStars } from "./anim";
import { useGame, useScene, useSfx } from "./hooks";
import { BOSS_MAX, XP_PER_LEVEL, type GameEvent } from "./rules";
import "./style.css";

const MOCK: [GameEvent, string][] = [["scenario_done", "Scenario finished"], ["quest_done", "Quest finished"], ["streak", "Daily streak"], ["boss_hit", "Hit the weekly boss"]];

function App() {
  const { host, scene, ready } = useScene();
  const sfx = useSfx();
  const onEvent = useCallback((event: GameEvent, stars: number) => {
    sfx.play(event);
    if (event === "open_chest") scene.current?.openChest(stars);
    if (event === "boss_hit") scene.current?.hitBoss();
  }, [sfx.play, scene]);
  const { state, send } = useGame(onEvent);
  const [pop, setPop] = useState("");

  useEffect(() => { if (ready) scene.current?.setCastle(state.castle); }, [ready, state.castle, scene]);
  const latest = state.badges.at(-1) ?? "";
  useEffect(() => {
    if (!latest) return;
    setPop(latest);
    const timer = setTimeout(() => setPop(""), 2600);
    return () => clearTimeout(timer);
  }, [latest]);

  return (
    <main>
      <header>
        <h1>MAGSEL rewards</h1>
        <label><input type="checkbox" checked={sfx.on} onChange={(e) => sfx.setOn(e.target.checked)} /> Sound</label>
      </header>
      <section className="hud" data-testid="hud">
        <span>XP <b data-testid="xp">{state.xp}</b></span>
        <span>Castle <b data-testid="castle">{state.castle}</b> of 4</span>
        <span>Chests <b data-testid="chests">{state.chests}</b></span>
        <progress aria-label="XP to the next castle layer" max={XP_PER_LEVEL} value={state.castle === 4 ? XP_PER_LEVEL : state.xp % XP_PER_LEVEL} />
      </section>
      <div className="stage">
        <div ref={host} data-testid="pixi" />
        {pop && <BadgePop name={pop} />}
      </div>
      <section className="boss">
        <span>Weekly boss</span>
        <progress className="hp" aria-label="Boss health" max={BOSS_MAX} value={state.bossHp} />
        <span>Beaten <b data-testid="downs">{state.bossesDown}</b></span>
      </section>
      <button className="chest" disabled={state.chests === 0} onClick={() => send("open_chest")}>Open mystery chest</button>
      <RarityStars stars={state.stars} />
      <fieldset>
        <legend>Mock events</legend>
        {MOCK.map(([event, label]) => <button key={event} onClick={() => send(event)}>{label}</button>)}
      </fieldset>
      <p className="badges" data-testid="badges">Badges: {state.badges.join(", ") || "none yet"}</p>
    </main>
  );
}

createRoot(document.getElementById("root")!).render(<App />);
