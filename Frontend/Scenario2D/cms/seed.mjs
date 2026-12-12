// Loads Assets/StreamingAssets/content.json into the Sanity dataset the game reads.
// The same file is the offline fallback the game ships with, so the CMS and the fallback start identical.
//
//   SANITY_TOKEN=<editor token> node cms/seed.mjs            (writes the documents)
//   node cms/seed.mjs --dry                                   (prints the documents, writes nothing)
//
// The token is read from the environment and is never stored in this repository.
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { dirname, join } from 'node:path';

const PROJECT = process.env.SANITY_PROJECT_ID || '8h27465q';
const DATASET = process.env.SANITY_DATASET || 'scenarios';
const here = dirname(fileURLToPath(import.meta.url));
const content = JSON.parse(readFileSync(join(here, '..', 'Assets', 'StreamingAssets', 'content.json'), 'utf8'));

let k = 0;
const key = () => 'k' + (++k).toString(36).padStart(4, '0');

const docs = [];
content.places.forEach((p, i) => {
  const doc = { _id: p._id, _type: 'place', name: p.name, blurb: p.blurb, x: p.x, y: p.y, color: p.color, order: i + 1 };
  if (p.scenarioId) doc.scenario = { _type: 'reference', _ref: p.scenarioId };
  docs.push(doc);
});
for (const s of content.scenarios) {
  docs.push({
    _id: s._id, _type: 'scenario', title: s.title, intro: s.intro, start: s.start,
    nodes: s.nodes.map((n) => ({
      _key: key(), id: n.id, text: n.text, ending: n.ending, outcome: n.outcome,
      choices: (n.choices || []).map((c) => ({ _key: key(), label: c.label, xp: c.xp, next: c.next, feedback: c.feedback })),
    })),
  });
}

if (process.argv.includes('--dry')) {
  console.log(JSON.stringify(docs, null, 2));
  process.exit(0);
}
const token = process.env.SANITY_TOKEN;
if (!token) { console.error('Set SANITY_TOKEN to an editor token for the project.'); process.exit(1); }

// Places point at scenarios with a reference, so scenarios are written first.
const mutations = [...docs.filter((d) => d._type === 'scenario'), ...docs.filter((d) => d._type === 'place')].map((d) => ({ createOrReplace: d }));
const res = await fetch(`https://${PROJECT}.api.sanity.io/v2021-06-07/data/mutate/${DATASET}?returnIds=true`, {
  method: 'POST',
  headers: { 'content-type': 'application/json', authorization: `Bearer ${token}` },
  body: JSON.stringify({ mutations }),
});
const body = await res.text();
console.log(res.status, body.slice(0, 400));
process.exitCode = res.ok ? 0 : 1;
