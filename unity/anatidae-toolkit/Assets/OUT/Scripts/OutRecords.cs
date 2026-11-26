using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Anatidae;
using UnityEngine;
using UnityEngine.Networking;

/*
 Records du contre-la-montre, en secondes avec les centièmes (le plus petit temps est le meilleur).
 Même API que la borne Anatidae, mais le HighscoreManager du Toolkit stocke des entiers :
 on lit et on envoie nous-mêmes pour garder les centièmes. info.json : scoreType "time", scoreSort "asc".
*/
public static class OutRecords
{
    [Serializable] public class Entry { public string name; public float score; }
    [Serializable] class Data { public List<Entry> highscores; }
    [Serializable] class Post { public string name; public float score; }

    public static readonly List<Entry> Times = new();   // triés du plus rapide au plus lent
    public static bool Fetched { get; private set; }

    static string Url => "http://localhost:3000/api/?game=" + HighscoreManager.GameName;

    public static IEnumerator Fetch()
    {
        using var req = UnityWebRequest.Get(Url);
        yield return req.SendWebRequest();
        if (req.result != UnityWebRequest.Result.Success) yield break;
        try {
            var data = JsonUtility.FromJson<Data>(req.downloadHandler.text);
            Times.Clear();
            if (data?.highscores != null) Times.AddRange(data.highscores.FindAll(e => e.score > 0));
            Times.Sort((a, b) => a.score.CompareTo(b.score));
            Fetched = true;
        } catch (Exception e) { Debug.LogWarning("OutRecords : " + e.Message); }
    }

    public static IEnumerator Send(string name, float seconds)
    {
        var body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(new Post { name = name, score = (float)Math.Round(seconds, 2) }));
        using var req = new UnityWebRequest(Url, UnityWebRequest.kHttpVerbPOST) {
            uploadHandler = new UploadHandlerRaw(body) { contentType = "application/json" },
            downloadHandler = new DownloadHandlerBuffer()
        };
        yield return req.SendWebRequest();
        yield return Fetch();
    }

    public static bool IsTop10(float seconds) => seconds > 0 && (Times.Count < 10 || seconds < Times[9].score);

    public static string Best => Times.Count > 0 ? $"{Times[0].name} — {Format(Times[0].score)}" : null;

    // 83.456 → « 1:23.46 »
    public static string Format(float s)
    {
        int m = Mathf.FloorToInt(s / 60f);
        float rest = s - m * 60f;
        return $"{m}:{rest:00.00}".Replace(',', '.');
    }
}
