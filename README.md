# MAGSEL

A Unity metaverse for social-emotional learning that reads a student's text, classifies the emotion, and adapts to it.

![Terminal replay of the local MAGSEL AI service answering four typed sentences with the emotions sadness, joy, anger and fear and a latency of about 15 ms each](docs/demo.gif)

*The AI service the Unity client calls, running locally on CPU. Four sentences I wrote, each answered with an emotion label and the service's own latency. Replayed in a terminal from a recorded session of the real service on 2026-10-17, using a re-run of this repo's fine-tune recipe.*

**Proof:** 93.5% accuracy and 0.934 weighted F1 on the validation split, and 91.9% and 0.918 on the test split. The model is a DistilBERT emotion classifier fine-tuned on the Hugging Face `dair-ai/emotion` dataset (2 epochs, 19 minutes on CPU).

*Source: `Metaverse Files/fine_tune_emotion.py`, measured 2026-10-17. Caveat: the figures come from an edited copy of that script. The committed file has only run as a 2,000-row, 1-epoch smoke test (52% test accuracy). CI does not re-run it.*

Solo research project, presented at the WILLS 2025 Conference, Kyoto University of Foreign Studies, Japan.

## What it is and why

A learning environment normally reacts to what a student clicks. MAGSEL reacts to how the student says they feel. A Unity client sends free text to a local Flask service, gets back one of six emotion labels, and adapts. The same service generates quiz questions from a topic with a local Qwen2.5-0.5B model. That keeps the student's text and the quiz generation on the AI service you run yourself. Accounts are separate: the Express backend stores them in MongoDB Atlas.

## Play a scenario in the browser

![Screen recording of the WebGL build: a player named Sam opens the library on a city map, picks three choices in the quiet reader scenario, ends with 21 of 25 XP and level 2, then resets the progress](docs/scenario2d-demo.gif)

*The browser build in `Frontend/Scenario2D/`, recorded in headless Chromium on 2026-12-13. Play it at [exalt24.github.io/MAGSEL](https://exalt24.github.io/MAGSEL/). It is a static page on GitHub Pages, so there is no server to wake up. The full clip is [docs/scenario2d-demo.mp4](docs/scenario2d-demo.mp4).*

A second Unity project that ships as a WebGL page. A city map has three places. The library holds one branching scenario, "The quiet reader", with three opening choices and three endings, worth up to 25 XP in total. Each choice scores XP, the level is `1 + XP / 20`, and the best score per scenario is saved in the browser, so a reload says "Welcome back" with the XP kept.

- **Content comes from a headless CMS.** At start the game queries a public Sanity dataset (project `8h27465q`, dataset `scenarios`) over the HTTP query API (`ContentLoader.cs`), checks the result (`ContentValidator.Check` in `ContentModel.cs`: broken links between story nodes, a place pointing at a missing scenario, a place off the map) and uses it. Editing a document in Sanity changes the live page with no rebuild.
- **A versioned file is the fallback.** If the request fails, times out after 8 seconds or fails the check, the game loads `Assets/StreamingAssets/content.json` and says so in the footer. Open the page with `?cms=off` to see that path.
- **Progress is one JSON record** under the key `magsel2d.save.v1` in PlayerPrefs, which is IndexedDB in the browser (`ProgressStore.cs`). There are no accounts: the save belongs to that browser profile.
- **Art is generated in code.** The map, buildings, trees and avatar are sprites built at start (`MapView.cs`), so the project holds no bought or copied art.

What it was tested against: the build was driven in headless Chromium with Playwright (`Frontend/Scenario2D/tools/drive_game.cjs`) on localhost and again on the Pages URL. The run enters a name, clicks the library, picks "Keep studying", continues, catches up, listens, and reaches the ending "Heard" with 21 XP and level 2. After a reload the footer shows the Sanity revision and the toast reads "21 XP saved". I also edited a place description in Sanity and saw it appear on the live page without a rebuild.

**Build it yourself.** Unity 6000.6.5f1 with the WebGL module. From `Frontend/Scenario2D/`, run the editor method `Magsel.Scenario2D.Editor.BuildTools.BuildWebGL` in batch mode. It writes an uncompressed build to `Builds/WebGL/`, which any static host can serve. `cms/seed.mjs` loads `content.json` into your own Sanity dataset (`SANITY_TOKEN`, `SANITY_PROJECT_ID`, `SANITY_DATASET`), and `cms/schema.js` holds the Studio types.

Limits of this build: it has one scenario, written for this build, and three places, two of which have no scenario yet. The save is local to one browser and the Reset progress button erases it. The text is drawn with Unity's built in GUI at a fixed 1280 by 720 layout, scaled to the window, so it is made for a desktop screen and has no touch layout. The 17 MB build downloads in full on the first visit. There is no automated test for it beyond the driven run above.

## What was hard

- **Terrain that stays the same on every client.** The world is built with a Wave Function Collapse solver I wrote from scratch in C# (`Frontend/Metaverse/Assets/Scripts/Terrain/WaveFunctionCollapse.cs`). A networked manager keeps the generated terrain consistent across clients. `TerrainBenchmark.cs` measures generation time.
- **JSON from a 0.5B model.** `/generate_quiz` and `/generate_topic_chunk` need parseable JSON for the Unity side. A small model does not reliably produce it. The service strips markdown code fences (`remove_markdown_fences` in `appp.py`) and tries `json.loads`. On a parse failure it returns the raw generated text under `generated_quiz` or `generated_topic_chunk` instead. It does not guarantee strict JSON.
- **Surprise is mapped to joy.** `EmotionAnalyzer.cs` rewrites a `surprise` prediction to `joy` before it drives the terrain. The client effectively uses five emotions.

## Rewards screen in React

![The rewards screen with all four castle layers built, the badge animation over them, the weekly boss and the mock event buttons](docs/rewards.png)

A mobile casual rewards screen for the scenarios, built with React, TypeScript, PixiJS, Lottie and Rive. Play it at [exalt24.github.io/MAGSEL/rewards](https://exalt24.github.io/MAGSEL/rewards/). Source: [Frontend/Rewards](Frontend/Rewards).

- **PixiJS** draws the castle in four layers that rise as XP grows, a mystery chest that rattles before it opens and glows by rarity, a weekly boss that shakes when hit, and the confetti.
- **Lottie** plays the badge pop from a JSON file written by hand (`src/badge.json`).
- **Rive** shows the chest rarity: the stars are a state machine whose number input is set from the game state. The `.riv` file is `rating_animation.riv` from Rive's own [rive-wasm](https://github.com/rive-app/rive-wasm) examples (MIT, licence beside the file).
- **Sound** is synthesised with the Web Audio API and has an off switch.
- **A mock event panel** fires each event, so the reactions can be judged before any backend exists. The page also takes the same events by `postMessage` from a same origin page that holds it in an iframe.

The rules are pure functions with tests (`npm test`), and `tools/drive.cjs` drives the built page in headless Chromium at desktop and phone width. It was checked that way, with mock events only.

## Architecture

```mermaid
flowchart TD
    U["Unity client<br/>3D world + WFC terrain"]
    A["AI service, Flask :5002<br/>DistilBERT + Qwen2.5"]
    B["Backend, Express<br/>MongoDB Atlas"]
    U -- "text to /predict,<br/>topic to /generate_quiz" --> A
    A -- "emotion label + latency" --> U
    U -- "register, login" --> B
```

## Run it

You need Python (tested on 3.13) and a connection to Hugging Face for the dataset and the two base models. No GPU is needed: the fine-tune uses CUDA when it finds it and falls back to CPU otherwise.

```bash
cd "Metaverse Files"
python -m venv venv && source venv/bin/activate     # Windows: venv\Scripts\activate
pip install -r requirements.txt
python fine_tune_emotion.py       # about 19 minutes on CPU; writes distilbert-finetuned-emotion/ (the figures above come from an edited copy of this script: see the note under Proof)
```

It prints the validation and test metrics and a per-class report. To check that the pipeline runs end to end, add `--max-train-samples 2000 --epochs 1` (3.8 minutes on CPU here, including the downloads). That trains too little to reach the figures above. Then download `Qwen/Qwen2.5-0.5B-Instruct` into `Metaverse Files/Qwen2.5-0.5B-Instruct/` and start the service:

```bash
python appp.py                    # http://localhost:5002
```

Then open `Frontend/Metaverse/` in Unity. Every server address the client uses is in one file, `Frontend/Metaverse/Assets/Scripts/ApiConfig.cs`. `AiServiceBaseUrl` defaults to `http://localhost:5002` and `AccountsBaseUrl` to `http://localhost:3000`, where `Backend/` listens once you have created its `.env`. I did not open the Unity project after moving the addresses into that file. It has not been compiled since. The endpoint list is in [docs/api.md](docs/api.md).

## Tests

`python accuracy_test.py` (in `Metaverse Files/`, with the service running) scores the live API on 48 hand-written sentences, eight per emotion. It prints per-class precision and recall, a confusion matrix and latency. It is a smoke check of the running service, not the held-out evaluation behind the figures above. Run `python benchmark.py` to time the endpoints. There is no automated test suite or CI workflow for the Unity or Node parts.

## Notes and next steps

- Model weights are not committed. The emotion model must be fine-tuned locally and Qwen downloaded from Hugging Face.
- An earlier version of the fine-tune also trained on a custom spreadsheet of extra sentences (`additional_data.xlsx`), which is not in the repo. The committed recipe and the figures above use the Hugging Face data only.
- It runs locally as a research prototype.
- Account routes (`POST /user/register`, `POST /user/login`) are in place. A security review is the next step before they hold real student data.

## Stack

Unity (WebGL build, Sanity CMS), C#, React, TypeScript, PixiJS, Lottie, Rive, Python, PyTorch, Hugging Face Transformers, DistilBERT, Qwen2.5-0.5B-Instruct, Flask, Node.js, Express, MongoDB.

## License

MIT, see [LICENSE](LICENSE). Bundled third-party Unity assets (FishNet, Kenney kits, TextMesh Pro, VRM/UniGLTF, StarterAssets) keep their own licenses under `Frontend/Metaverse/Assets/`.

By Daniel Alexis Cruz, [dacruz.vercel.app](https://dacruz.vercel.app).
