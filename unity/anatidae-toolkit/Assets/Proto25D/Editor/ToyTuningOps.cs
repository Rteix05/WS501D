/*
 Gestion des configurations d'équilibrage (menu Anatidae > Tuning).
   BASELINE  : Assets/Proto25D/Tuning/Tuning_BASELINE.asset  — verrouillé (inspecteur grisé + fichier en lecture seule)
   CURRENT   : Assets/Proto25D/Tuning/Tuning_CURRENT.asset   — utilisé par la scène, seul fichier modifié pendant les essais
   VALIDATED : Assets/Proto25D/Tuning/Tuning_VALIDATED.asset — remplacé UNIQUEMENT après accord explicite
   Historique/NNN_<essai>.asset : instantané de CURRENT après chaque essai (retour possible à n'importe quel état)
   HISTORIQUE.csv : n°, paramètre, avant, après, mesure, résultat, décision
 Mesures : <projet>/Proto25D_Tuning/Mesures/<étiquette>.json (ToyTuningBench).
*/
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ToyTuningOps
{
    public const string Dir = "Assets/Proto25D/Tuning";
    public const string BaselinePath = Dir + "/Tuning_BASELINE.asset", CurrentPath = Dir + "/Tuning_CURRENT.asset", ValidatedPath = Dir + "/Tuning_VALIDATED.asset";
    public const string HistDir = Dir + "/Historique";
    public static string CsvPath => Dir + "/HISTORIQUE.csv";
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static ToyTuning Load(string path) => AssetDatabase.LoadAssetAtPath<ToyTuning>(path);
    public static ToyTuning Current => Load(CurrentPath);

    // ------------------------------------------------------------------ mise en place
    [MenuItem("Anatidae/Tuning/0. Créer BASELINE + CURRENT + VALIDATED")]
    public static string Init()
    {
        Directory.CreateDirectory(HistDir);
        if (Load(BaselinePath)) return "déjà initialisé (BASELINE existe : jamais recréé)";
        var b = ScriptableObject.CreateInstance<ToyTuning>();     // valeurs par défaut = comportement d'origine
        b.locked = true; b.note = "BASELINE — comportement du jeu au début de la passe d'équilibrage (26/11/2026). Ne jamais modifier.";
        AssetDatabase.CreateAsset(b, BaselinePath);
        Clone(b, CurrentPath, "CURRENT — configuration de travail.");
        Clone(b, ValidatedPath, "VALIDATED — dernière configuration approuvée explicitement (au départ : copie de BASELINE, rien n'est encore approuvé).");
        AssetDatabase.SaveAssets();
        File.SetAttributes(BaselinePath, File.GetAttributes(BaselinePath) | FileAttributes.ReadOnly);
        File.WriteAllText(CsvPath, "n;date;parametre;avant;apres;mesure_cle_avant;mesure_cle_apres;resultat;decision\n");
        AssetDatabase.ImportAsset(CsvPath);
        AssignCurrentToScene();
        return "BASELINE (verrouillé, lecture seule), CURRENT, VALIDATED créés";
    }

    static ToyTuning Clone(ToyTuning src, string path, string note)
    {
        var c = Object.Instantiate(src); c.locked = false; c.note = note;
        AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(c, path);
        return c;
    }

    /// Branche CURRENT sur tous les jouets et sur le gestionnaire de caméra de la scène ouverte.
    public static int AssignCurrentToScene()
    {
        var cur = Current; if (!cur) return 0;
        int n = 0;
        foreach (var p in Object.FindObjectsByType<Proto25DPlayer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { p.tuning = cur; EditorUtility.SetDirty(p); n++; }
        foreach (var m in Object.FindObjectsByType<ToyCameraManager>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { m.tuning = cur; EditorUtility.SetDirty(m); n++; }
        var sc = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveOpenScenes();
        return n;
    }

    // ------------------------------------------------------------------ un paramètre à la fois
    /// Modifie UN champ de CURRENT. Valeur : "0.5", "true", "x;y" (Vector2), "x;y;z" (Vector3). Renvoie l'ancienne valeur.
    public static string Set(string field, string value)
    {
        var cur = Current; if (!cur) return "CURRENT absent";
        if (cur.locked) return "refusé : configuration verrouillée";
        var so = new SerializedObject(cur); var sp = so.FindProperty(field);
        if (sp == null) return "paramètre inconnu : " + field;
        string old = Read(sp);
        float F(string s) => float.Parse(s, Inv);
        var parts = value.Split(';');
        switch (sp.propertyType)
        {
            case SerializedPropertyType.Float: sp.floatValue = F(value); break;
            case SerializedPropertyType.Integer: sp.intValue = int.Parse(value, Inv); break;
            case SerializedPropertyType.Boolean: sp.boolValue = value == "true" || value == "1"; break;
            case SerializedPropertyType.Vector2: sp.vector2Value = new Vector2(F(parts[0]), F(parts[1])); break;
            case SerializedPropertyType.Vector3: sp.vector3Value = new Vector3(F(parts[0]), F(parts[1]), F(parts[2])); break;
            default: return "type non géré : " + sp.propertyType;
        }
        so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(cur); AssetDatabase.SaveAssets();
        return old;
    }
    public static string Get(string path, string field)
    {
        var t = Load(path); if (!t) return "?";
        var sp = new SerializedObject(t).FindProperty(field); return sp == null ? "?" : Read(sp);
    }
    static string Read(SerializedProperty sp)
    {
        switch (sp.propertyType)
        {
            case SerializedPropertyType.Float: return sp.floatValue.ToString("0.###", Inv);
            case SerializedPropertyType.Integer: return sp.intValue.ToString(Inv);
            case SerializedPropertyType.Boolean: return sp.boolValue ? "true" : "false";
            case SerializedPropertyType.Vector2: return sp.vector2Value.x.ToString("0.###", Inv) + ";" + sp.vector2Value.y.ToString("0.###", Inv);
            case SerializedPropertyType.Vector3: return string.Join(";", new[] { sp.vector3Value.x, sp.vector3Value.y, sp.vector3Value.z }.Select(v => v.ToString("0.###", Inv)));
            default: return sp.propertyType.ToString();
        }
    }

    // ------------------------------------------------------------------ historique
    public static int NextIndex() => File.Exists(CsvPath) ? File.ReadAllLines(CsvPath).Count(l => l.Length > 0) : 1;
    public static void Log(string field, string before, string after, string mBefore, string mAfter, string result, string decision)
    {
        int n = NextIndex();
        string Q(string s) => (s ?? "").Replace(";", ",").Replace("\n", " ");
        File.AppendAllText(CsvPath, $"{n};{System.DateTime.Now:yyyy-MM-dd HH:mm};{Q(field)};{Q(before)};{Q(after)};{Q(mBefore)};{Q(mAfter)};{Q(result)};{Q(decision)}\n");
        AssetDatabase.ImportAsset(CsvPath);
    }
    /// Copie CURRENT dans Historique/NNN_<étiquette>.asset.
    public static string Snapshot(string label)
    {
        Directory.CreateDirectory(HistDir);
        int n = Directory.GetFiles(HistDir, "*.asset").Length + 1;
        string path = $"{HistDir}/{n:000}_{label}.asset";
        var c = Object.Instantiate(Current); c.locked = true; c.note = "Instantané de CURRENT : " + label;
        AssetDatabase.CreateAsset(c, path); AssetDatabase.SaveAssets();
        return path;
    }

    // ------------------------------------------------------------------ restauration / validation
    /// Recopie une configuration (BASELINE, VALIDATED ou un instantané) dans CURRENT. La source n'est jamais modifiée.
    public static string RestoreInto(string sourcePath)
    {
        var src = Load(sourcePath); var cur = Current; if (!src || !cur) return "introuvable";
        string note = cur.note, nm = cur.name;
        EditorUtility.CopySerialized(src, cur); cur.locked = false; cur.note = note; cur.name = nm;
        EditorUtility.SetDirty(cur); AssetDatabase.SaveAssets();
        return "CURRENT <- " + Path.GetFileName(sourcePath);
    }
    [MenuItem("Anatidae/Tuning/Restaurer BASELINE dans CURRENT")]
    static void MenuRestoreBaseline() { if (EditorUtility.DisplayDialog("Tuning", "Remplacer CURRENT par BASELINE ?", "Oui", "Non")) Debug.Log(RestoreInto(BaselinePath)); }
    [MenuItem("Anatidae/Tuning/Restaurer VALIDATED dans CURRENT")]
    static void MenuRestoreValidated() { if (EditorUtility.DisplayDialog("Tuning", "Remplacer CURRENT par VALIDATED ?", "Oui", "Non")) Debug.Log(RestoreInto(ValidatedPath)); }
    [MenuItem("Anatidae/Tuning/Valider CURRENT (-> VALIDATED)")]
    static void MenuValidate() { if (EditorUtility.DisplayDialog("Tuning", "Les réglages actuels ont été testés et approuvés ?\nCURRENT va remplacer VALIDATED.", "Oui, valider", "Annuler")) Debug.Log(ValidateApproved("validation depuis le menu")); }
    /// À n'appeler qu'après accord explicite de l'équipe.
    public static string ValidateApproved(string reason)
    {
        var cur = Current; var val = Load(ValidatedPath); if (!cur || !val) return "introuvable";
        Snapshot("VALIDATED_precedent");
        string vn = val.name; EditorUtility.CopySerialized(cur, val); val.name = vn; val.locked = false; val.note = "VALIDATED — " + reason + " (" + System.DateTime.Now.ToString("g") + ")";
        EditorUtility.SetDirty(val); AssetDatabase.SaveAssets();
        Log("(validation)", "", "", "", "", reason, "CURRENT -> VALIDATED");
        return "VALIDATED mis à jour";
    }

    // ------------------------------------------------------------------ mesures
    [MenuItem("Anatidae/Tuning/Mesurer (banc de test)")]
    static void MenuBench() => RunBench("manuel_" + System.DateTime.Now.ToString("HHmmss"));
    public static void RunBench(string label)
    {
        if (EditorApplication.isPlaying && EditorApplication.isPlayingOrWillChangePlaymode)
        {   // déjà en Play (ex. après le pilote automatique) : le banc démarre tout de suite dans la partie en cours
            PlayerPrefs.DeleteKey(ToyTuningBench.PrefKey);
            new GameObject("ToyTuningBench").AddComponent<ToyTuningBench>().label = label;
            return;
        }
        PlayerPrefs.SetString(ToyTuningBench.PrefKey, label); PlayerPrefs.Save();
        if (EditorApplication.isPlaying)
        {   // le Play est en train de s'arrêter : on relance une fois revenu en mode édition
            void Once(PlayModeStateChange st) { if (st != PlayModeStateChange.EnteredEditMode) return; EditorApplication.playModeStateChanged -= Once; EditorApplication.EnterPlaymode(); }
            EditorApplication.playModeStateChanged += Once;
            return;
        }
        EditorApplication.EnterPlaymode();
    }
    public static string ReadMeasure(string label)
    {
        string f = Path.Combine(ToyTuningBench.OutDir, label + ".json");
        return File.Exists(f) ? File.ReadAllText(f) : "pas encore de mesure : " + label;
    }
}

/// BASELINE (ou tout instantané) : inspecteur grisé.
[CustomEditor(typeof(ToyTuning))]
public class ToyTuningEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var t = (ToyTuning)target;
        if (t.locked) EditorGUILayout.HelpBox("Configuration verrouillée (BASELINE ou instantané) : lecture seule. Modifier Tuning_CURRENT.", MessageType.Info);
        using (new EditorGUI.DisabledScope(t.locked)) DrawDefaultInspector();
    }
}
