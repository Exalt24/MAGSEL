using System.Collections;
using UnityEngine;

namespace Magsel.Scenario2D
{
    // One MonoBehaviour that runs the whole game: load content, welcome the learner, show the map,
    // walk to a place, play a branching scenario, award XP and save. The screens are drawn with
    // OnGUI at a fixed 1280 x 720 layout that is scaled and letterboxed to any browser window, and
    // mouse and touch input both arrive as mouse events, so desktop, tablet and phone use the same path.
    public class GameController : MonoBehaviour
    {
        const float W = 1280f, H = 720f;

        enum Mode { Loading, Welcome, Map, Walking, PlaceInfo, Scenario }

        Mode mode = Mode.Loading;
        Content content;
        string contentSource = "loading content";
        SaveData save;
        MapView map;
        Camera cam;
        Camera backCam;

        // current scenario run
        Scenario scenario;
        StoryNode node;
        int runXp;
        string pendingFeedback;
        string pendingNext;
        MapView.PlaceView walkTarget;
        MapView.PlaceView infoPlace;
        string nameInput = "";
        string toast = "";
        float toastUntil;
        string gainText = "";
        float gainUntil;
        bool confirmReset;
        bool recorded;

        // styles (created on the first OnGUI call, GUI.skin is not available before)
        bool stylesReady;
        GUIStyle panel, panelDark, button, title, body, small, hud, center, field, buttonQuiet;
        Texture2D white;

        void Awake()
        {
            cam = Camera.main;
            if (cam == null) cam = FindFirstObjectByType<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = MapView.WorldH / 2f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.1f, 0.12f, 0.16f);
            var bg = new GameObject("Backdrop");
            backCam = bg.AddComponent<Camera>();
            backCam.clearFlags = CameraClearFlags.SolidColor;
            backCam.backgroundColor = new Color(0.07f, 0.08f, 0.11f);
            backCam.cullingMask = 0;
            backCam.depth = -10;
            Application.runInBackground = true;
        }

        IEnumerator Start()
        {
            save = ProgressStore.Load();
            yield return ContentLoader.Load((c, src) => { content = c; contentSource = src; });
            if (content == null)
            {
                contentSource = "content could not be loaded: " + ContentLoader.LastProblem;
                yield break;
            }
            var go = new GameObject("Map");
            map = go.AddComponent<MapView>();
            map.Build(content);
            RefreshMarkers();
            if (string.IsNullOrEmpty(save.learner))
            {
                mode = Mode.Welcome;
            }
            else
            {
                mode = Mode.Map;
                save.sessions++;
                ProgressStore.Save(save);
                Toast("Welcome back, " + save.learner + ". " + save.TotalXp() + " XP saved from your last visit.", 5f);
            }
        }

        void Update()
        {
            FitCameraToLetterbox();
            if (mode == Mode.Walking && walkTarget != null)
            {
                Vector2 goal = map.StandingSpot(walkTarget);
                Vector2 pos = map.AvatarPos;
                pos = Vector2.MoveTowards(pos, goal, 7f * Time.deltaTime);
                map.MoveAvatarTo(pos);
                if ((pos - goal).sqrMagnitude < 0.0001f) ArriveAt(walkTarget);
            }
        }

        void FitCameraToLetterbox()
        {
            float s = Mathf.Min(Screen.width / W, Screen.height / H);
            float vw = W * s / Screen.width, vh = H * s / Screen.height;
            cam.rect = new Rect((1f - vw) / 2f, (1f - vh) / 2f, vw, vh);
        }

        // ---- game flow ------------------------------------------------------------------

        void RefreshMarkers()
        {
            foreach (var pv in map.places)
            {
                bool hasScenario = content.FindScenario(pv.place.scenarioId) != null;
                var r = hasScenario ? save.Get(pv.place.scenarioId) : null;
                map.SetMarker(pv, r != null ? new Color(0.2f, 0.75f, 0.35f) : new Color(1f, 0.8f, 0.15f), hasScenario);
            }
        }

        void Toast(string text, float seconds)
        {
            toast = text;
            toastUntil = Time.time + seconds;
        }

        void ArriveAt(MapView.PlaceView pv)
        {
            walkTarget = null;
            var s = content.FindScenario(pv.place.scenarioId);
            if (s == null)
            {
                infoPlace = pv;
                mode = Mode.PlaceInfo;
                return;
            }
            StartScenario(s);
        }

        void StartScenario(Scenario s)
        {
            scenario = s;
            runXp = 0;
            recorded = false;
            pendingFeedback = null;
            pendingNext = null;
            node = s.Find(s.start);
            mode = Mode.Scenario;
        }

        void Choose(Choice c)
        {
            runXp += c.xp;
            if (c.xp > 0)
            {
                gainText = "+" + c.xp + " XP";
                gainUntil = Time.time + 2.2f;
            }
            if (!string.IsNullOrEmpty(c.feedback))
            {
                pendingFeedback = c.feedback;
                pendingNext = c.next;
            }
            else
            {
                GoTo(c.next);
            }
        }

        void GoTo(string nodeId)
        {
            pendingFeedback = null;
            pendingNext = null;
            node = scenario.Find(nodeId);
            if (node != null && node.ending && !recorded)
            {
                recorded = true;
                ProgressStore.Record(save, scenario._id, runXp, node.outcome);
                RefreshMarkers();
            }
        }

        void ResetAll()
        {
            ProgressStore.Clear();
            save = new SaveData();
            confirmReset = false;
            nameInput = "";
            RefreshMarkers();
            mode = Mode.Welcome;
        }

        // ---- drawing --------------------------------------------------------------------

        void OnGUI()
        {
            if (!stylesReady) MakeStyles();
            float s = Mathf.Min(Screen.width / W, Screen.height / H);
            var off = new Vector2((Screen.width - W * s) / 2f, (Screen.height - H * s) / 2f);
            GUI.matrix = Matrix4x4.TRS(off, Quaternion.identity, new Vector3(s, s, 1));
            GUI.depth = 0;
            var e = Event.current;

            if (mode == Mode.Loading)
            {
                Fill(new Rect(0, 0, W, H), new Color(0.1f, 0.12f, 0.16f));
                GUI.Label(new Rect(0, 300, W, 60), contentSource.StartsWith("content could not") ? contentSource : "Loading city content", center);
                return;
            }

            DrawHud();

            if (mode == Mode.Welcome) DrawWelcome();
            else if (mode == Mode.PlaceInfo) DrawPlaceInfo();
            else if (mode == Mode.Scenario) DrawScenario();
            else DrawMapHints(e);

            if (Time.time < toastUntil)
            {
                var r = new Rect(190, 628, 900, 48);
                GUI.Box(r, GUIContent.none, panelDark);
                GUI.Label(r, toast, center);
            }
            if (Time.time < gainUntil)
            {
                float t = (gainUntil - Time.time) / 2.2f;
                var oc = GUI.color;
                GUI.color = new Color(1, 1, 1, Mathf.Clamp01(t * 2f));
                var gs = new GUIStyle(title) { alignment = TextAnchor.MiddleRight };
                gs.normal.textColor = new Color(1f, 0.85f, 0.2f);
                GUI.Label(new Rect(1040, 74 - (1f - t) * 16f, 220, 44), gainText, gs);
                GUI.color = oc;
            }

            // a click on the map is handled last, so a button on top of it has already used the event
            if (mode == Mode.Map && e.type == EventType.MouseDown && e.button == 0 && e.mousePosition.y > 70 && e.mousePosition.y < 690)
            {
                var hit = HitPlace(e.mousePosition);
                if (hit != null)
                {
                    walkTarget = hit;
                    mode = Mode.Walking;
                    e.Use();
                }
            }
        }

        MapView.PlaceView HitPlace(Vector2 p)
        {
            foreach (var pv in map.places) if (pv.guiRect.Contains(p)) return pv;
            return null;
        }

        static GUIStyle Tint(GUIStyle basis, Color c, TextAnchor align, int size = 0)
        {
            var st = new GUIStyle(basis);
            st.normal.textColor = c;
            st.alignment = align;
            if (size > 0) st.fontSize = size;
            return st;
        }

        void DrawHud()
        {
            Fill(new Rect(0, 0, W, 64), new Color(0.08f, 0.1f, 0.14f, 0.92f));
            GUI.Label(new Rect(24, 8, 560, 48), "MAGSEL City Scenarios", title);
            if (!string.IsNullOrEmpty(save.learner))
            {
                int xp = save.TotalXp();
                int level = ProgressStore.Level(xp);
                int into = xp % ProgressStore.XpPerLevel;
                GUI.Label(new Rect(560, 6, 440, 28), save.learner, Tint(hud, Color.white, TextAnchor.MiddleRight));
                GUI.Label(new Rect(560, 32, 440, 28), "Level " + level + "   " + xp + " XP", Tint(hud, new Color(1f, 0.85f, 0.2f), TextAnchor.MiddleRight));
                Fill(new Rect(1020, 22, 220, 20), new Color(1, 1, 1, 0.15f));
                Fill(new Rect(1020, 22, 220f * into / ProgressStore.XpPerLevel, 20), new Color(1f, 0.8f, 0.15f));
            }
            Fill(new Rect(0, 696, W, 24), new Color(0.08f, 0.1f, 0.14f, 0.92f));
            GUI.Label(new Rect(16, 696, 960, 24), "Content: " + contentSource, small);
            if (!string.IsNullOrEmpty(save.learner) && mode == Mode.Map)
            {
                string label = confirmReset ? "Click again to erase progress" : "Reset progress";
                if (GUI.Button(new Rect(1000, 697, 270, 22), label, buttonQuiet))
                {
                    if (confirmReset) ResetAll(); else confirmReset = true;
                }
            }
            else
            {
                confirmReset = false;
            }
        }

        void DrawMapHints(Event e)
        {
            // hover highlight, place names under each building and a mark over places with a scenario
            map.hovered = null;
            foreach (var pv in map.places)
            {
                if (mode == Mode.Map && pv.guiRect.Contains(e.mousePosition) && e.mousePosition.y > 70 && e.mousePosition.y < 690) map.hovered = pv;
                var g = MapView.WorldToGui(pv.center);
                var r = new Rect(g.x - 130, g.y + 98, 260, 30);
                GUI.Box(r, GUIContent.none, panelDark);
                GUI.Label(r, pv.place.name, Tint(small, Color.white, TextAnchor.MiddleCenter, 20));
                if (pv.marker.enabled)
                {
                    bool done = save.Get(pv.place.scenarioId) != null;
                    var mr = new Rect(g.x - 40, g.y - 164, 80, 40);
                    GUI.Label(mr, done ? "Done" : "!", Tint(title, Color.black, TextAnchor.MiddleCenter, done ? 18 : 26));
                }
            }
            if (mode == Mode.Map)
            {
                var r = new Rect(240, 74, 800, 40);
                GUI.Box(r, GUIContent.none, panelDark);
                GUI.Label(r, "Click a place on the map. A yellow mark means a scenario is waiting.", center);
            }
        }

        void DrawWelcome()
        {
            Dim();
            var r = new Rect(300, 200, 680, 300);
            GUI.Box(r, GUIContent.none, panel);
            GUI.Label(new Rect(340, 222, 600, 50), "Welcome to the city", title);
            GUI.Label(new Rect(340, 280, 600, 40), "Pick a place, handle the situation, earn XP.", body);
            GUI.Label(new Rect(340, 340, 600, 30), "Your name", small);
            GUI.SetNextControlName("name");
            nameInput = GUI.TextField(new Rect(340, 372, 600, 48), nameInput, 16, field);
            if (Event.current.type == EventType.Repaint && GUI.GetNameOfFocusedControl() == "") GUI.FocusControl("name");
            bool go = GUI.Button(new Rect(740, 432, 200, 42), "Start", button);
            if (Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter)) go = true;
            if (go)
            {
                string n = nameInput.Trim();
                save.learner = n.Length == 0 ? "Learner" : n;
                save.sessions = 1;
                ProgressStore.Save(save);
                mode = Mode.Map;
            }
        }

        void DrawPlaceInfo()
        {
            Dim();
            var r = new Rect(300, 220, 680, 280);
            GUI.Box(r, GUIContent.none, panel);
            GUI.Label(new Rect(340, 244, 600, 50), infoPlace.place.name, title);
            GUI.Label(new Rect(340, 300, 600, 130), infoPlace.place.blurb, body);
            if (GUI.Button(new Rect(680, 440, 260, 42), "Back to the map", button)) mode = Mode.Map;
        }

        void DrawScenario()
        {
            Dim();
            var r = new Rect(120, 84, 1040, 590);
            GUI.Box(r, GUIContent.none, panel);
            GUI.Label(new Rect(160, 100, 760, 50), scenario.title, title);
            int best = scenario.MaxXp();
            GUI.Label(new Rect(800, 106, 320, 40), "XP this run: " + runXp + " of " + best, Tint(small, new Color(0.8f, 0.84f, 0.9f), TextAnchor.MiddleRight, 22));
            float y = 160;

            if (pendingFeedback != null)
            {
                float h = body.CalcHeight(new GUIContent(node.text), 960);
                GUI.Label(new Rect(160, y, 960, h), node.text, body);
                y += h + 16;
                float fh = body.CalcHeight(new GUIContent(pendingFeedback), 920) + 24;
                GUI.Box(new Rect(160, y, 960, fh + 8), GUIContent.none, panelDark);
                GUI.Label(new Rect(180, y, 920, fh + 8), pendingFeedback, Tint(body, new Color(1f, 0.9f, 0.5f), TextAnchor.MiddleLeft));
                y += fh + 28;
                if (GUI.Button(new Rect(920, y, 200, 46), "Continue", button)) GoTo(pendingNext);
                return;
            }

            float bh = body.CalcHeight(new GUIContent(node.text), 960);
            GUI.Label(new Rect(160, y, 960, bh), node.text, body);
            y += bh + 20;

            if (node.ending)
            {
                var res = save.Get(scenario._id);
                GUI.Label(new Rect(160, y, 960, 44), "Ending: " + node.outcome, title);
                y += 56;
                GUI.Label(new Rect(160, y, 960, 40), "You earned " + runXp + " XP on this run. Your best is " + (res != null ? res.bestXp : runXp) + " of " + best + ".", body);
                y += 70;
                GUI.Label(new Rect(160, y, 960, 36), "Progress saved.", small);
                if (GUI.Button(new Rect(620, 590, 220, 46), "Play again", buttonQuiet)) StartScenario(scenario);
                if (GUI.Button(new Rect(860, 590, 260, 46), "Back to the map", button)) mode = Mode.Map;
                return;
            }

            foreach (var c in node.choices)
            {
                float ch = Mathf.Max(52, button.CalcHeight(new GUIContent(c.label), 960));
                if (GUI.Button(new Rect(160, y, 960, ch), c.label, button))
                {
                    Choose(c);
                    break;
                }
                y += ch + 14;
            }
        }

        // ---- styles ---------------------------------------------------------------------

        void Fill(Rect r, Color c)
        {
            var o = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, white);
            GUI.color = o;
        }

        void Dim()
        {
            Fill(new Rect(0, 64, W, 632), new Color(0, 0, 0, 0.55f));
        }

        static Texture2D Rounded(Color c, int size = 32, int radius = 12)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            t.filterMode = FilterMode.Bilinear;
            t.wrapMode = TextureWrapMode.Clamp;
            var cols = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, radius, size - radius), cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                    float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                    float a = Mathf.Clamp01(radius - d + 0.5f);
                    cols[y * size + x] = new Color(c.r, c.g, c.b, c.a * a);
                }
            t.SetPixels32(cols);
            t.Apply();
            return t;
        }

        GUIStyle Box(Color c)
        {
            var st = new GUIStyle();
            st.normal.background = Rounded(c);
            st.border = new RectOffset(12, 12, 12, 12);
            return st;
        }

        GUIStyle Btn(Color normal, Color hover, int font, TextAnchor align)
        {
            var st = new GUIStyle();
            st.normal.background = Rounded(normal);
            st.hover.background = Rounded(hover);
            st.active.background = Rounded(hover);
            st.border = new RectOffset(12, 12, 12, 12);
            st.normal.textColor = st.hover.textColor = st.active.textColor = Color.white;
            st.fontSize = font;
            st.alignment = align;
            st.wordWrap = true;
            st.padding = new RectOffset(20, 20, 12, 12);
            return st;
        }

        void MakeStyles()
        {
            white = new Texture2D(1, 1);
            white.SetPixel(0, 0, Color.white);
            white.Apply();
            panel = Box(new Color(0.13f, 0.16f, 0.22f, 0.98f));
            panelDark = Box(new Color(0.05f, 0.06f, 0.09f, 0.85f));
            button = Btn(new Color(0.22f, 0.4f, 0.75f), new Color(0.3f, 0.52f, 0.92f), 24, TextAnchor.MiddleLeft);
            buttonQuiet = Btn(new Color(1, 1, 1, 0.1f), new Color(1, 1, 1, 0.22f), 18, TextAnchor.MiddleCenter);
            buttonQuiet.padding = new RectOffset(8, 8, 2, 2);
            title = new GUIStyle { fontSize = 32, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            title.normal.textColor = Color.white;
            body = new GUIStyle { fontSize = 26, wordWrap = true, alignment = TextAnchor.UpperLeft };
            body.normal.textColor = new Color(0.92f, 0.94f, 0.98f);
            small = new GUIStyle { fontSize = 18, alignment = TextAnchor.MiddleLeft };
            small.normal.textColor = new Color(0.8f, 0.84f, 0.9f);
            hud = new GUIStyle { fontSize = 22, alignment = TextAnchor.MiddleLeft };
            hud.normal.textColor = Color.white;
            center = new GUIStyle { fontSize = 22, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            center.normal.textColor = Color.white;
            field = new GUIStyle { fontSize = 26, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(14, 14, 6, 6), clipping = TextClipping.Clip };
            field.normal.background = Rounded(new Color(0.04f, 0.05f, 0.08f));
            field.focused.background = Rounded(new Color(0.04f, 0.05f, 0.08f));
            field.border = new RectOffset(12, 12, 12, 12);
            field.normal.textColor = field.focused.textColor = Color.white;
            stylesReady = true;
        }
    }
}
