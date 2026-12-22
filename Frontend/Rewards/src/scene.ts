// The PixiJS world: a lit castle in four layers, a mystery chest, the weekly boss and a particle burst.
import { Application, Container, Graphics } from "pixi.js";

export const W = 640;
export const H = 400;

export interface Scene {
  setCastle(level: number): void;
  openChest(stars: number): void;
  hitBoss(): void;
  confetti(x?: number, y?: number): void;
  destroy(): void;
}

interface Particle { g: Graphics; vx: number; vy: number; spin: number; life: number }

const COLORS = [0xffd166, 0xef476f, 0x06d6a0, 0x118ab2, 0xf78c6b, 0xc77dff];

function tower(x: number, w: number, h: number, roof: number): Container {
  const c = new Container();
  const body = new Graphics().roundRect(x, 300 - h, w, h, 6).fill(0xcfd8ff).rect(x, 300 - h, w * 0.35, h).fill({ color: 0xffffff, alpha: 0.45 });
  const top = new Graphics().poly([x - 8, 300 - h, x + w / 2, 300 - h - 46, x + w + 8, 300 - h]).fill(roof);
  const window = new Graphics().roundRect(x + w / 2 - 7, 300 - h + 24, 14, 24, 7).fill(0xffd166);
  c.addChild(body, top, window);
  return c;
}

export async function createScene(host: HTMLElement): Promise<Scene> {
  const app = new Application();
  await app.init({ width: W, height: H, backgroundAlpha: 0, antialias: true, preference: "webgl" });
  app.canvas.style.width = "100%";
  app.canvas.style.height = "auto";
  host.appendChild(app.canvas);

  const glow = new Graphics().circle(320, 200, 190).fill({ color: 0x8f7bff, alpha: 0.18 }).circle(320, 200, 120).fill({ color: 0xffd6a5, alpha: 0.2 });
  const ground = new Graphics().ellipse(320, 330, 330, 60).fill(0x3aa66a).ellipse(320, 322, 300, 46).fill(0x52c47f);
  const layers = [
    tower(270, 100, 110, 0xef476f),
    Object.assign(new Container(), {}),
    Object.assign(new Container(), {}),
    Object.assign(new Container(), {}),
  ];
  layers[1].addChild(tower(200, 56, 130, 0x118ab2), tower(384, 56, 130, 0x118ab2));
  layers[2].addChild(new Graphics().roundRect(180, 262, 280, 40, 4).fill(0xaab6ee), tower(146, 44, 90, 0x06d6a0), tower(450, 44, 90, 0x06d6a0));
  layers[3].addChild(tower(298, 44, 190, 0xffb703), new Graphics().rect(318, 30, 3, 34).fill(0xffffff).poly([321, 30, 352, 39, 321, 48]).fill(0xef476f));
  // back to front: the tall spire sits behind the keep
  const castle = new Container();
  castle.addChild(layers[3], layers[1], layers[0], layers[2]);

  const chest = new Container();
  const lid = new Graphics().roundRect(0, -26, 90, 30, 14).fill(0xb5651d).rect(38, -26, 14, 30).fill(0xffd166);
  const box = new Graphics().roundRect(0, 0, 90, 46, 8).fill(0x8d4a13).rect(38, 0, 14, 46).fill(0xffd166).circle(45, 14, 7).fill(0xfff3b0);
  const shine = new Graphics().poly([10, 0, -20, -90, 110, -90, 80, 0]).fill({ color: 0xfff3b0, alpha: 0.55 });
  shine.visible = false;
  lid.pivot.set(0, 4);
  lid.position.set(0, 4);
  chest.addChild(shine, box, lid);
  chest.position.set(40, 300);

  const boss = new Container();
  boss.addChild(
    new Graphics().ellipse(0, 0, 46, 52).fill(0x6a4c93).poly([-34, -34, -44, -70, -14, -46]).fill(0x4b3470).poly([34, -34, 44, -70, 14, -46]).fill(0x4b3470),
    new Graphics().circle(-16, -10, 9).fill(0xffffff).circle(16, -10, 9).fill(0xffffff).circle(-14, -9, 4).fill(0x22223b).circle(14, -9, 4).fill(0x22223b),
    new Graphics().roundRect(-18, 14, 36, 10, 5).fill(0x22223b),
  );
  boss.position.set(560, 250);

  const bursts = new Container();
  app.stage.addChild(glow, ground, castle, chest, boss, bursts);

  const particles: Particle[] = [];
  let shake = 0;
  let opening = 0;
  let age = 0;
  const grow = [1, 0, 0, 0];
  let level = 1;

  const confetti = (x = 320, y = 160) => {
    for (let i = 0; i < 70; i++) {
      const g = new Graphics().rect(-4, -2, 8, 5).fill(COLORS[i % COLORS.length]);
      g.position.set(x, y);
      bursts.addChild(g);
      const angle = Math.random() * Math.PI * 2;
      const speed = 2 + Math.random() * 6;
      particles.push({ g, vx: Math.cos(angle) * speed, vy: Math.sin(angle) * speed - 3, spin: Math.random() * 0.4 - 0.2, life: 80 });
    }
  };

  app.ticker.add((t) => {
    const dt = t.deltaTime;
    age += dt;
    layers.forEach((layer, i) => {
      const target = i < level ? 1 : 0;
      grow[i] += (target - grow[i]) * Math.min(1, 0.12 * dt);
      layer.alpha = grow[i];
      layer.y = (1 - grow[i]) * 60;
    });
    if (shake > 0) shake = Math.max(0, shake - dt);
    boss.x = 560 + Math.sin(shake * 1.3) * shake * 0.8;
    boss.tint = shake > 8 ? 0xff8080 : 0xffffff;
    boss.scale.set(1 + Math.sin(age * 0.05) * 0.03, 1 - Math.sin(age * 0.05) * 0.03 - shake * 0.006);
    if (opening > 0) {
      opening = Math.max(0, opening - dt);
      const lifting = opening < 70; // the first moments are the build up: the chest only rattles
      chest.rotation = lifting ? 0 : Math.sin(opening) * 0.08;
      lid.rotation = lifting && opening > 0 ? -0.28 : 0;
      lid.y = lifting && opening > 0 ? -18 : 4;
      shine.visible = lifting && opening > 0;
      if (opening + dt >= 70 && opening < 70) confetti(85, 270);
    }
    for (let i = particles.length - 1; i >= 0; i--) {
      const p = particles[i];
      p.vy += 0.18 * dt;
      p.g.x += p.vx * dt;
      p.g.y += p.vy * dt;
      p.g.rotation += p.spin * dt;
      p.life -= dt;
      p.g.alpha = Math.min(1, p.life / 25);
      if (p.life <= 0) {
        p.g.destroy();
        particles.splice(i, 1);
      }
    }
  });

  return {
    setCastle: (next) => { if (next > level) confetti(320, 140); level = next; },
    // rarity shows as colour before the lid lifts fully: gold for five stars, violet for four, pale for three
    openChest: (stars) => { opening = 110; shine.tint = stars === 5 ? 0xffc233 : stars === 4 ? 0xc77dff : 0xffffff; if (stars === 5) confetti(320, 90); },
    hitBoss: () => { shake = 24; },
    confetti,
    destroy: () => app.destroy(true, { children: true }),
  };
}
