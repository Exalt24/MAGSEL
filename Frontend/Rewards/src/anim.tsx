// The two animation runtimes wrapped as React components: Lottie for the badge pop, Rive for the chest rarity stars.
import { useEffect, useRef, useState } from "react";
// the light player has no expression support, so it ships no eval
import lottie from "lottie-web/build/player/lottie_light";
import { Rive, RuntimeLoader, StateMachineInputType } from "@rive-app/canvas";
import riveWasm from "@rive-app/canvas/rive.wasm?url";
import badge from "./badge.json";

// serve the Rive runtime with the page instead of fetching it from a CDN
RuntimeLoader.setWasmUrl(riveWasm);

export function BadgePop({ name }: { name: string }) {
  const host = useRef<HTMLDivElement>(null);
  useEffect(() => {
    const player = lottie.loadAnimation({ container: host.current!, renderer: "svg", loop: false, autoplay: true, animationData: structuredClone(badge) });
    return () => player.destroy();
  }, [name]);
  return (
    <div className="badge-pop" role="status">
      <div ref={host} className="badge-art" data-testid="lottie" />
      <strong>{name}</strong>
    </div>
  );
}

/** A rating animation from Rive's own examples (public/rating_animation.riv, MIT). The number input of its state machine is set from the chest rarity. */
export function RarityStars({ stars }: { stars: number }) {
  const rive = useRef<Rive>(undefined);
  const [machine, setMachine] = useState("");
  const canvas = useRef<HTMLCanvasElement>(null); // COPY-OK: code, not screen text

  useEffect(() => {
    const r = new Rive({
      src: `${import.meta.env.BASE_URL}rating_animation.riv`,
      canvas: canvas.current!,
      autoplay: false,
      onLoad: () => {
        const name = r.stateMachineNames[0];
        r.reset({ stateMachines: name, autoplay: true });
        r.resizeDrawingSurfaceToCanvas();
        setMachine(name);
      },
    });
    rive.current = r;
    return () => r.cleanup();
  }, []);

  useEffect(() => {
    if (!machine || !rive.current) return;
    const input = rive.current.stateMachineInputs(machine)?.find((i) => i.type === StateMachineInputType.Number);
    if (input) input.value = stars;
  }, [machine, stars]);

  return <canvas ref={canvas} className="rive" data-testid="rive" data-machine={machine} data-stars={stars} width={130} height={130} aria-label={`Chest rarity ${stars} stars`} />;
}
