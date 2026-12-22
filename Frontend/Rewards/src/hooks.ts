// One hook per piece of state: the game, the sound switch, the Pixi scene.
import { useCallback, useEffect, useRef, useState } from "react";
import { apply, initialState, parseMessage, type GameEvent } from "./rules";
import { createScene, type Scene } from "./scene";

export function useGame(onEvent: (event: GameEvent, stars: number) => void) {
  const [state, setState] = useState(initialState);
  const current = useRef(initialState);
  const send = useCallback((event: GameEvent) => {
    const next = apply(current.current, event, Math.random());
    if (next === current.current) return;
    current.current = next;
    setState(next);
    onEvent(event, next.stars);
  }, [onEvent]);

  useEffect(() => {
    // Only same origin hosts may drive the game. A real embed lists the host's origin here.
    const listen = (e: MessageEvent) => {
      if (e.origin !== window.location.origin) return;
      const event = parseMessage(e.data);
      if (event) send(event);
    };
    window.addEventListener("message", listen);
    return () => window.removeEventListener("message", listen);
  }, [send]);

  return { state, send };
}

/** Sound effects made with the Web Audio API, so there are no audio files to load. */
export function useSfx() {
  const [on, setOn] = useState(true);
  const context = useRef<AudioContext | null>(null);
  const play = useCallback((event: GameEvent) => {
    if (!on) return;
    const ac = (context.current ??= new AudioContext());
    void ac.resume();
    const notes: Record<GameEvent, number[]> = {
      scenario_done: [523, 659, 784], quest_done: [659, 880], streak: [784, 988], boss_hit: [110, 82], open_chest: [392, 523, 659, 784, 1046],
    };
    notes[event].forEach((hz, i) => {
      const osc = ac.createOscillator();
      const gain = ac.createGain();
      const at = ac.currentTime + i * 0.09;
      osc.type = event === "boss_hit" ? "sawtooth" : "triangle";
      osc.frequency.value = hz;
      gain.gain.setValueAtTime(0.12, at);
      gain.gain.exponentialRampToValueAtTime(0.001, at + 0.18);
      osc.connect(gain).connect(ac.destination);
      osc.start(at);
      osc.stop(at + 0.2);
    });
  }, [on]);
  return { on, setOn, play };
}

export function useScene() {
  const host = useRef<HTMLDivElement>(null);
  const scene = useRef<Scene | null>(null);
  const [ready, setReady] = useState(false);
  useEffect(() => {
    let dead = false;
    void createScene(host.current!).then((s) => {
      if (dead) return s.destroy();
      scene.current = s;
      setReady(true);
    });
    return () => {
      dead = true;
      scene.current?.destroy();
      scene.current = null;
    };
  }, []);
  return { host, scene, ready };
}
