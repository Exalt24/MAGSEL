using System;
using System.Collections.Generic;
using UnityEngine;

namespace Magsel.Scenario2D
{
    [Serializable]
    public class ScenarioResult
    {
        public string scenarioId;
        public int bestXp;
        public string bestOutcome;
        public int plays;
    }

    [Serializable]
    public class SaveData
    {
        public int schema = 1;
        public string learner = "";
        public int sessions;
        public List<ScenarioResult> results = new List<ScenarioResult>();

        public ScenarioResult Get(string scenarioId)
        {
            foreach (var r in results) if (r.scenarioId == scenarioId) return r;
            return null;
        }

        public int TotalXp()
        {
            int sum = 0;
            foreach (var r in results) sum += r.bestXp;
            return sum;
        }
    }

    // Progress lives in PlayerPrefs, which is the browser's IndexedDB on WebGL, so it survives a
    // reload and a new visit. Results are keyed by scenario id and never by content revision, so
    // publishing new content in the CMS does not touch what a learner has already earned.
    public static class ProgressStore
    {
        const string Key = "magsel2d.save.v1";

        public static SaveData Load()
        {
            if (!PlayerPrefs.HasKey(Key)) return new SaveData();
            try
            {
                var s = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(Key));
                if (s != null && s.results != null) return s;
            }
            catch (Exception) { }
            return new SaveData();
        }

        public static void Save(SaveData s)
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(s));
            PlayerPrefs.Save();
        }

        public static void Clear()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }

        // Records one finished run. Best XP is kept per scenario, so replaying can only improve it.
        public static void Record(SaveData s, string scenarioId, int runXp, string outcome)
        {
            var r = s.Get(scenarioId);
            if (r == null)
            {
                r = new ScenarioResult { scenarioId = scenarioId, bestXp = runXp, bestOutcome = outcome, plays = 1 };
                s.results.Add(r);
            }
            else
            {
                r.plays++;
                if (runXp > r.bestXp) { r.bestXp = runXp; r.bestOutcome = outcome; }
            }
            Save(s);
        }

        public const int XpPerLevel = 20;
        public static int Level(int xp) { return 1 + xp / XpPerLevel; }
    }
}
