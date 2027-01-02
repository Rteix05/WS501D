// Dialogues des cinématiques (02/01/2027) : docs/cinematiques/textes.json fait foi. Il est recopié dans Resources/ à l'ouverture
// du projet, avant chaque Play et avant chaque build : on corrige un texte ou un temps dans docs/, rien d'autre à faire.
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

[InitializeOnLoad]
public class Proto25DTextesCine : IPreprocessBuildWithReport
{
    const string Copie = "Assets/Proto25D/Resources/Cinematiques/textes.json";
    static string Source => Path.GetFullPath(Path.Combine(Application.dataPath, "../../../docs/cinematiques/textes.json"));

    static Proto25DTextesCine()
    {
        EditorApplication.delayCall += Copier;
        EditorApplication.playModeStateChanged += e => { if (e == PlayModeStateChange.ExitingEditMode) Copier(); };
    }
    public int callbackOrder => 0;
    public void OnPreprocessBuild(BuildReport r) => Copier();

    static void Copier()
    {
        if (EditorApplication.isPlaying || !File.Exists(Source)) return;
        string s = File.ReadAllText(Source);
        if (File.Exists(Copie) && File.ReadAllText(Copie) == s) return;
        Directory.CreateDirectory(Path.GetDirectoryName(Copie)); File.WriteAllText(Copie, s);
        AssetDatabase.ImportAsset(Copie, ImportAssetOptions.ForceSynchronousImport);
        Debug.Log("[Cinématique] dialogues recopiés depuis docs/cinematiques/textes.json");
    }
}
