using System;
using System.Collections.Generic;
using UnityEngine;

namespace Magsel.Scenario2D
{
    // The 2D city map. Everything is drawn from sprites generated in code (no imported art), and the
    // places come from the content, so a new place in the CMS appears on the map without a rebuild.
    // World units: the map is 12.8 by 7.2 units, centred on the origin, 100 GUI pixels per unit.
    public class MapView : MonoBehaviour
    {
        public const float WorldW = 12.8f, WorldH = 7.2f;

        public class PlaceView
        {
            public Place place;
            public Transform root;
            public SpriteRenderer body;
            public SpriteRenderer marker;
            public Vector2 center;      // world
            public Rect guiRect;        // virtual 1280 x 720 pixels, for hit tests
        }

        public readonly List<PlaceView> places = new List<PlaceView>();
        Transform avatar;
        Sprite markerSprite;
        public PlaceView hovered;
        public Vector2 AvatarPos { get { return avatar.position; } }

        public static Vector2 PercentToWorld(float xPct, float yPct)
        {
            return new Vector2(xPct / 100f * WorldW - WorldW / 2f, WorldH / 2f - yPct / 100f * WorldH);
        }

        public static Vector2 WorldToGui(Vector2 w)
        {
            return new Vector2((w.x + WorldW / 2f) * 100f, (WorldH / 2f - w.y) * 100f);
        }

        public void Build(Content content)
        {
            var white = MakeSprite(4, 4, (x, y) => Color.white, 4);
            Add("Ground", white, new Vector2(0, 0), new Vector2(WorldW, WorldH), Hex("#9ccf8a"), 0);
            // two roads crossing in the middle of the map
            Add("RoadH", white, new Vector2(0, -0.1f), new Vector2(WorldW, 0.9f), Hex("#cfd3d8"), 1);
            Add("RoadV", white, new Vector2(-0.4f, 0), new Vector2(0.9f, WorldH), Hex("#cfd3d8"), 1);
            Add("RoadHLine", white, new Vector2(0, -0.1f), new Vector2(WorldW, 0.05f), Hex("#f4f1e6"), 2);
            var pond = MakeSprite(128, 128, (x, y) => Disc(x, y, 128, 0.46f, Hex("#7fbbe0")), 64);
            Add("Pond", pond, PercentToWorld(60, 82), new Vector2(3f, 1.4f), Color.white, 1);
            var tree = MakeSprite(96, 96, (x, y) => TreePixel(x, y), 64);
            float[,] trees = { { 8, 20 }, { 12, 62 }, { 38, 14 }, { 86, 18 }, { 90, 60 }, { 30, 84 }, { 76, 52 }, { 6, 86 } };
            for (int i = 0; i < trees.GetLength(0); i++)
                Add("Tree" + i, tree, PercentToWorld(trees[i, 0], trees[i, 1]), new Vector2(1f, 1f), Color.white, 3);

            markerSprite = MakeSprite(48, 48, (x, y) => Disc(x, y, 48, 0.46f, Color.white), 64);

            foreach (var p in content.places)
            {
                var pv = new PlaceView { place = p };
                var go = new GameObject("Place " + p.name);
                go.transform.SetParent(transform, false);
                pv.root = go.transform;
                pv.center = PercentToWorld(p.x, p.y);
                go.transform.position = pv.center;
                var body = MakeSprite(160, 120, (x, y) => BuildingPixel(x, y, 160, 120, Hex(p.color)), 64);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = body;
                sr.sortingOrder = 5;
                pv.body = sr;
                var mgo = new GameObject("Marker");
                mgo.transform.SetParent(go.transform, false);
                mgo.transform.localPosition = new Vector3(0, 1.45f, 0);
                mgo.transform.localScale = new Vector3(0.8f, 0.8f, 1);
                pv.marker = mgo.AddComponent<SpriteRenderer>();
                pv.marker.sprite = markerSprite;
                pv.marker.sortingOrder = 8;
                var g = WorldToGui(pv.center);
                pv.guiRect = new Rect(g.x - 125, g.y - 94, 250, 188);
                places.Add(pv);
            }

            var person = MakeSprite(48, 64, (x, y) => PersonPixel(x, y), 64);
            var ago = new GameObject("Avatar");
            ago.transform.SetParent(transform, false);
            var asr = ago.AddComponent<SpriteRenderer>();
            asr.sprite = person;
            asr.sortingOrder = 10;
            avatar = ago.transform;
            avatar.position = PercentToWorld(47, 53);
        }

        public void SetMarker(PlaceView pv, Color c, bool visible)
        {
            pv.marker.enabled = visible;
            pv.marker.color = c;
        }

        public void MoveAvatarTo(Vector2 w) { avatar.position = w; }

        public Vector2 StandingSpot(PlaceView pv)
        {
            return pv.center + new Vector2(0, -1.15f);
        }

        void Update()
        {
            foreach (var pv in places)
            {
                float target = pv == hovered ? 1.06f : 1f;
                float s = Mathf.Lerp(pv.root.localScale.x, target, 12f * Time.deltaTime);
                pv.root.localScale = new Vector3(s, s, 1);
                if (pv.marker.enabled)
                {
                    var lp = pv.marker.transform.localPosition;
                    lp.y = 1.45f + Mathf.Sin(Time.time * 3f) * 0.07f;
                    pv.marker.transform.localPosition = lp;
                }
            }
        }

        // ---- sprite helpers -------------------------------------------------------------

        void Add(string name, Sprite sprite, Vector2 pos, Vector2 size, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            float w = sprite.rect.width / sprite.pixelsPerUnit, h = sprite.rect.height / sprite.pixelsPerUnit;
            go.transform.localScale = new Vector3(size.x / w, size.y / h, 1);
        }

        public static Color Hex(string hex)
        {
            Color c;
            return ColorUtility.TryParseHtmlString(hex, out c) ? c : new Color(0.5f, 0.5f, 0.5f);
        }

        static Sprite MakeSprite(int w, int h, Func<int, int, Color> pixel, float ppu)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var cols = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    cols[y * w + x] = pixel(x, y);
            tex.SetPixels32(cols);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ppu);
        }

        static Color Disc(int x, int y, int size, float radius, Color c)
        {
            float dx = (x + 0.5f) / size - 0.5f, dy = (y + 0.5f) / size - 0.5f;
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            float a = Mathf.Clamp01((radius - d) * size / 1.5f);
            return new Color(c.r, c.g, c.b, a);
        }

        static Color TreePixel(int x, int y)
        {
            // trunk, then a round crown
            if (y < 26 && x > 40 && x < 56) return Hex("#7a5230");
            float dx = x - 48f, dy = y - 56f;
            if (dx * dx + dy * dy < 34f * 34f) return Hex("#3f8f4a");
            return Color.clear;
        }

        static Color PersonPixel(int x, int y)
        {
            float hx = x - 24f, hy = y - 50f;
            if (hx * hx + hy * hy < 11f * 11f) return Hex("#f1c9a0");           // head
            if (y > 6 && y < 38 && x > 10 && x < 38)
            {
                float k = (y - 6) / 32f;
                if (Mathf.Abs(x - 24f) < 14f - 4f * k) return Hex("#e0463b");     // body
            }
            if (y <= 6 && y >= 0 && (x > 14 && x < 22 || x > 26 && x < 34)) return Hex("#35405a"); // legs
            return Color.clear;
        }

        static Color BuildingPixel(int x, int y, int w, int h, Color body)
        {
            Color dark = body * 0.7f; dark.a = 1;
            Color light = Color.Lerp(body, Color.white, 0.25f);
            // roof band with a small overhang
            if (y >= 84 && y < 106 && x >= 4 && x < w - 4) return dark;
            if (y >= 106 && y < 112 && x >= 16 && x < w - 16) return dark;
            if (y < 84 && x >= 12 && x < w - 12)
            {
                // door
                if (x >= 68 && x < 92 && y < 44) return Hex("#5b3a24");
                // windows in two columns of two
                bool wx = (x >= 26 && x < 52) || (x >= 108 && x < 134);
                bool wy = (y >= 52 && y < 76) || (y >= 12 && y < 36 && x < 60) || (y >= 12 && y < 36 && x >= 100);
                if (wx && wy) return Hex("#f6efc6");
                return (x == 12 || x == w - 13 || y == 0) ? dark : light;
            }
            return Color.clear;
        }
    }
}
