using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace Magsel.Scenario2D
{
    // Loads the game content at start. First choice is the Sanity dataset over its public HTTP
    // query API (read only, no key in the build). If that is unreachable, refused by CORS, or fails
    // validation, the versioned copy in StreamingAssets/content.json is used instead.
    public static class ContentLoader
    {
        public const string ProjectId = "8h27465q";
        public const string Dataset = "scenarios";
        const string ApiVersion = "v2021-06-07";

        // One GROQ query returns everything the game needs, shaped like the Content class.
        public const string Query =
            "{\"contentRev\": *[_type==\"scenario\"]|order(_updatedAt desc)[0]._rev," +
            "\"places\": *[_type==\"place\"]|order(order asc){_id,name,blurb,x,y,color,\"scenarioId\":coalesce(scenario._ref,\"\")}," +
            "\"scenarios\": *[_type==\"scenario\"]{_id,title,intro,start," +
            "\"nodes\":nodes[]{id,text,\"ending\":coalesce(ending,false),\"outcome\":coalesce(outcome,\"\")," +
            "\"choices\":coalesce(choices[]{label,xp,next,\"feedback\":coalesce(feedback,\"\")},[])}}}";

        public static string LastProblem = "";

        public static IEnumerator Load(Action<Content, string> done)
        {
            bool skipCms = Application.absoluteURL != null && Application.absoluteURL.Contains("cms=off");
            if (skipCms)
            {
                LastProblem = "CMS switched off with ?cms=off";
            }
            else
            {
                string url = "https://" + ProjectId + ".api.sanity.io/" + ApiVersion + "/data/query/" + Dataset +
                             "?query=" + Uri.EscapeDataString(Query);
                using (var req = UnityWebRequest.Get(url))
                {
                    req.timeout = 8;
                    yield return req.SendWebRequest();
                    if (req.result == UnityWebRequest.Result.Success)
                    {
                        Content c;
                        string err;
                        if (TryParse(req.downloadHandler.text, true, out c, out err))
                        {
                            done(c, "Sanity CMS, revision " + Short(c.contentRev));
                            yield break;
                        }
                        LastProblem = "CMS content refused: " + err;
                    }
                    else
                    {
                        LastProblem = "CMS not reachable: " + req.error;
                    }
                }
            }

            string path = Application.streamingAssetsPath + "/content.json";
            using (var req = UnityWebRequest.Get(path))
            {
                yield return req.SendWebRequest();
                Content c;
                string err;
                if (req.result == UnityWebRequest.Result.Success && TryParse(req.downloadHandler.text, false, out c, out err))
                {
                    done(c, "bundled content file " + c.contentRev);
                    yield break;
                }
                LastProblem += " | bundled file failed: " + req.error;
            }
            done(null, "no content");
        }

        public static bool TryParse(string json, bool wrapped, out Content content, out string error)
        {
            content = null;
            error = null;
            try
            {
                content = wrapped ? JsonUtility.FromJson<SanityResponse>(json).result : JsonUtility.FromJson<Content>(json);
            }
            catch (Exception e)
            {
                error = e.Message;
                return false;
            }
            error = ContentValidator.Check(content);
            if (error != null) { content = null; return false; }
            foreach (var s in content.scenarios)
                foreach (var n in s.nodes)
                    if (n.choices == null) n.choices = new Choice[0];
            return true;
        }

        static string Short(string rev)
        {
            if (string.IsNullOrEmpty(rev)) return "unknown";
            return rev.Length > 8 ? rev.Substring(0, 8) : rev;
        }
    }
}
