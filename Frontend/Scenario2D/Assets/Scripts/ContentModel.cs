using System;
using System.Collections.Generic;

namespace Magsel.Scenario2D
{
    // Plain serializable classes so JsonUtility can read both the Sanity query result and the
    // bundled content.json. The field names match the GROQ projection in ContentLoader.
    [Serializable]
    public class Choice
    {
        public string label;
        public int xp;
        public string next;
        public string feedback;
    }

    [Serializable]
    public class StoryNode
    {
        public string id;
        public string text;
        public bool ending;
        public string outcome;
        public Choice[] choices;
    }

    [Serializable]
    public class Scenario
    {
        public string _id;
        public string title;
        public string intro;
        public string start;
        public StoryNode[] nodes;

        public StoryNode Find(string id)
        {
            if (nodes == null) return null;
            foreach (var n in nodes) if (n.id == id) return n;
            return null;
        }

        // The most XP a learner can collect on any route, so the UI can show "best possible".
        public int MaxXp()
        {
            return MaxFrom(start, new HashSet<string>());
        }

        int MaxFrom(string id, HashSet<string> path)
        {
            var node = Find(id);
            if (node == null || node.choices == null || path.Contains(id)) return 0;
            path.Add(id);
            int best = 0;
            foreach (var c in node.choices) best = Math.Max(best, c.xp + MaxFrom(c.next, path));
            path.Remove(id);
            return best;
        }
    }

    [Serializable]
    public class Place
    {
        public string _id;
        public string name;
        public string blurb;
        public float x;          // percent of the map width, 0 to 100
        public float y;          // percent of the map height, 0 to 100
        public string color;     // hex, for the building
        public string scenarioId; // empty when no scenario is attached yet
    }

    [Serializable]
    public class Content
    {
        public string contentRev;
        public Place[] places;
        public Scenario[] scenarios;

        public Scenario FindScenario(string id)
        {
            if (scenarios == null || string.IsNullOrEmpty(id)) return null;
            foreach (var s in scenarios) if (s._id == id) return s;
            return null;
        }
    }

    [Serializable]
    public class SanityResponse
    {
        public Content result;
    }

    // Content is validated before the game uses it: a CMS edit that breaks a link between two
    // story nodes is refused and the bundled copy is used instead, so the game never dead-ends.
    public static class ContentValidator
    {
        public static string Check(Content c)
        {
            if (c == null) return "empty content";
            if (c.places == null || c.places.Length == 0) return "no places";
            if (c.scenarios == null) return "no scenarios";
            foreach (var p in c.places)
            {
                if (string.IsNullOrEmpty(p._id) || string.IsNullOrEmpty(p.name)) return "a place has no id or name";
                if (p.x < 0 || p.x > 100 || p.y < 0 || p.y > 100) return "place " + p.name + " is off the map";
                if (!string.IsNullOrEmpty(p.scenarioId) && c.FindScenario(p.scenarioId) == null)
                    return "place " + p.name + " points at a missing scenario";
            }
            foreach (var s in c.scenarios)
            {
                if (string.IsNullOrEmpty(s._id) || s.nodes == null || s.nodes.Length == 0) return "a scenario has no id or nodes";
                if (s.Find(s.start) == null) return s.title + ": start node is missing";
                foreach (var n in s.nodes)
                {
                    if (n.ending) continue;
                    if (n.choices == null || n.choices.Length == 0) return s.title + ": node " + n.id + " has no choices and is not an ending";
                    foreach (var ch in n.choices)
                        if (s.Find(ch.next) == null) return s.title + ": node " + n.id + " links to missing node " + ch.next;
                }
            }
            return null;
        }
    }
}
