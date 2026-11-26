/*
 Menu "Anatidae > Build WebGL vers la borne locale".
 Construit les scènes cochées dans Build Profiles en WebGL, directement dans
 <anatidae-arcade>/public/<GameName>/, et ajoute info.json + thumbnail.png s'ils manquent.
 Le dossier anatidae-arcade est cherché à côté du projet, sinon il est demandé une fois.
*/

using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class AnatidaeBuild
{
    const string ArcadePathKey = "Anatidae_ArcadePath";

    [MenuItem("Anatidae/Build WebGL vers la borne locale")]
    public static void BuildToLocalArcade()
    {
        string arcade = GetArcadePath();
        if (arcade == null) return;

        string gameName = Anatidae.HighscoreManager.GameName;
        string target = Path.Combine(arcade, "public", gameName);

        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0) {
            EditorUtility.DisplayDialog("Anatidae", "Aucune scène cochée dans Build Profiles.", "OK");
            return;
        }

        var report = BuildPipeline.BuildPlayer(scenes, target, BuildTarget.WebGL, BuildOptions.None);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) {
            Debug.LogError("Build WebGL échoué : " + report.summary.result);
            return;
        }

        FitToWindow(target);
        WriteInfoJson(target, gameName);
        WriteThumbnail(target);
        Debug.Log($"Build OK → {target}\nOuvre http://localhost:3000 (serveur lancé avec node server.js).");
        EditorUtility.RevealInFinder(Path.Combine(target, "index.html"));
    }

    [MenuItem("Anatidae/Changer le dossier anatidae-arcade")]
    public static void ResetArcadePath()
    {
        EditorPrefs.DeleteKey(ArcadePathKey);
        GetArcadePath();
    }

    static string GetArcadePath()
    {
        string saved = EditorPrefs.GetString(ArcadePathKey, "");
        if (IsArcade(saved)) return saved;

        string sibling = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "anatidae-arcade"));
        if (IsArcade(sibling)) { EditorPrefs.SetString(ArcadePathKey, sibling); return sibling; }

        string picked = EditorUtility.OpenFolderPanel("Dossier anatidae-arcade (contient server.js)", "", "");
        if (!IsArcade(picked)) {
            EditorUtility.DisplayDialog("Anatidae", "Ce dossier ne contient pas server.js.", "OK");
            return null;
        }
        EditorPrefs.SetString(ArcadePathKey, picked);
        return picked;
    }

    static bool IsArcade(string path) =>
        !string.IsNullOrEmpty(path) && File.Exists(Path.Combine(path, "server.js"));

    // Rendu toujours en 1920x1080, mis à l'échelle de la fenêtre en gardant le 16:9
    // (identique sur la borne en 1920x1080, et pas de défilement sur un PC à l'écran zoomé)
    static void FitToWindow(string target)
    {
        string file = Path.Combine(target, "index.html");
        if (!File.Exists(file)) return;
        string html = File.ReadAllText(file);
        html = html.Replace("style=\"width: 1920px; height: 1080px; background: #231F20\"",
                            "style=\"display: block; width: 100vw; height: 100vh; object-fit: contain; background: #111111\"");
        html = html.Replace("// matchWebGLToCanvasSize: false,", "matchWebGLToCanvasSize: false, //");
        html = html.Replace("<body style=\"text-align: center; padding: 0; border: 0; margin: 0;\">",
                            "<body style=\"text-align: center; padding: 0; border: 0; margin: 0; overflow: hidden; background: #111111;\">");
        File.WriteAllText(file, html);
    }

    static void WriteInfoJson(string target, string gameName)
    {
        string file = Path.Combine(target, "info.json");
        if (File.Exists(file)) return;
        File.WriteAllText(file,
$@"{{
  ""name"": ""{PlayerSettings.productName}"",
  ""description"": ""À compléter."",
  ""creator"": ""Groupe WS501D"",
  ""year"": {System.DateTime.Now.Year},
  ""type"": ""Arcade"",
  ""players"": ""1-2"",
  ""config"": {{ ""scoreType"": ""score"", ""scoreSort"": ""desc"" }}
}}
");
    }

    static void WriteThumbnail(string target)
    {
        string file = Path.Combine(target, "thumbnail.png");
        if (File.Exists(file)) return;
        // Vignette provisoire : carré uni, à remplacer par une vraie image (carrée, 1920 max)
        var tex = new Texture2D(512, 512);
        var pixels = Enumerable.Repeat(new Color32(35, 31, 32, 255), 512 * 512).ToArray();
        tex.SetPixels32(pixels);
        tex.Apply();
        File.WriteAllBytes(file, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }
}
