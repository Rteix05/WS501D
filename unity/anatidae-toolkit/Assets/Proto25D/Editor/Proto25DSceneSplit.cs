/*
 Scènes additives du proto 2,5D (10/12/2026) : on peut travailler à plusieurs sans toucher au même fichier.
   Proto25D_Couloir.unity          JEU       Cosmo, caméra Cinemachine, systèmes (+ chargeur de secours)
   Proto25D_Couloir_Niveau.unity   NIVEAU    décor des pièces, collisions, boosts, mécanismes, points de grappin
   Proto25D_Couloir_Lumieres.unity LUMIÈRES  éclairage des pièces
 - Ouvrir Proto25D_Couloir ouvre automatiquement les deux autres (Play marche comme avant).
 - Le build WebGL fusionne les trois dans une scène temporaire (_Build/), donc le jeu livré est identique.
 - « 2. Construire la scène » reconstruit tout dans une seule scène puis redécoupe (Split) à la fin.
 Règle d'équipe : une personne par scène à la fois (prévenir le groupe avant de toucher une scène).
 Batch : -executeMethod Proto25DSceneSplit.Split | Analyze
*/
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class Proto25DSceneSplit
{
    public const string MainScene = "Assets/Proto25D/Proto25D_Couloir.unity";
    public const string LevelScene = "Assets/Proto25D/Proto25D_Couloir_Niveau.unity";
    public const string LightScene = "Assets/Proto25D/Proto25D_Couloir_Lumieres.unity";
    public const string Chapitre2Scene = "Assets/Proto25D/Proto25D_Chapitre2.unity";
    public const string MergedScene = "Assets/Proto25D/_Build/Proto25D_Couloir_Fusion.unity";
    static readonly string[] LevelPrefixes = { "Map_", "Col_", "MECA_", "Boost_", "Gameplay_", "Passage_", "Points_Grappin" };
    static readonly string[] LightPrefixes = { "Lumieres" };
    static bool busy;

    public static bool IsSplit => File.Exists(LevelScene) && File.Exists(LightScene);

    static Proto25DSceneSplit()
    {
        EditorSceneManager.sceneOpened += (scene, mode) =>
        {
            if (busy || mode != OpenSceneMode.Single || scene.path != MainScene || !IsSplit) return;
            OpenCompanions();
        };
    }

    static void OpenCompanions()
    {
        foreach (var p in new[] { LevelScene, LightScene })
            if (!SceneManager.GetSceneByPath(p).isLoaded) EditorSceneManager.OpenScene(p, OpenSceneMode.Additive);
        SceneManager.SetActiveScene(SceneManager.GetSceneByPath(MainScene));
    }

    [MenuItem("Anatidae/Proto 2,5D/Ouvrir les 3 scènes (jeu + niveau + lumières)")]
    public static void OpenAll()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(MainScene, OpenSceneMode.Single);
        if (IsSplit) OpenCompanions();
    }

    // ------------------------------------------------------------------ découpage
    [MenuItem("Anatidae/Proto 2,5D/9. Découper en scènes additives")]
    public static void Split()
    {
        busy = true;
        try
        {
            var main = SceneManager.GetSceneByPath(MainScene);
            if (!main.isLoaded) main = EditorSceneManager.OpenScene(MainScene, OpenSceneMode.Single);
            if (SceneManager.GetSceneByPath(LevelScene).isLoaded || SceneManager.GetSceneByPath(LightScene).isLoaded)
            { Debug.LogError("[SceneSplit] Les scènes sont déjà découpées (niveau ou lumières ouvertes)."); return; }
            if (!main.GetRootGameObjects().Any(g => g.name.StartsWith("Map_")))
            { Debug.LogError("[SceneSplit] Pas de décor « Map_* » dans la scène de jeu : rien à découper."); return; }
            SceneManager.SetActiveScene(main);

            // 1. points de grappin : rangés avec le décor (références enregistrables dans la même scène)
            var players = main.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Proto25DPlayer>(true)).ToList();
            var pts = players.Where(p => p.grapplePoints != null).SelectMany(p => p.grapplePoints).Where(t => t).Distinct().ToArray();
            var listGo = new GameObject("Points_Grappin");
            listGo.AddComponent<ToyGrappleList>().points = pts;
            foreach (var p in players) { p.grapplePoints = new Transform[0]; EditorUtility.SetDirty(p); }

            // 2. chargeur de secours dans la scène de jeu
            foreach (var old in main.GetRootGameObjects().Where(g => g.GetComponent<Proto25DSceneLoader>())) Object.DestroyImmediate(old);
            var loader = new GameObject("Chargeur_Scenes_Additives").AddComponent<Proto25DSceneLoader>();
            loader.scenePaths = new[] { LevelScene, LightScene };
            loader.transform.SetSiblingIndex(0);

            // 3. déplacement des objets racine
            // (Unity refuse une 2e scène neuve tant que la 1re n'est pas enregistrée)
            var level = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            EditorSceneManager.SaveScene(level, LevelScene);
            var light = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            EditorSceneManager.SaveScene(light, LightScene);
            int nl = 0, nk = 0;
            foreach (var g in main.GetRootGameObjects())
            {
                if (LevelPrefixes.Any(g.name.StartsWith)) { SceneManager.MoveGameObjectToScene(g, level); nl++; }
                else if (LightPrefixes.Any(g.name.StartsWith)) { SceneManager.MoveGameObjectToScene(g, light); nk++; }
            }
            EditorSceneManager.SaveScene(level, LevelScene);
            EditorSceneManager.SaveScene(light, LightScene);
            EditorSceneManager.MarkSceneDirty(main);
            EditorSceneManager.SaveScene(main);
            SceneManager.SetActiveScene(main);
            AssetDatabase.SaveAssets();
            Debug.Log($"[SceneSplit] Découpage OK : {nl} objets -> niveau, {nk} -> lumières, {main.rootCount} restent dans le jeu, {pts.Length} points de grappin.");
        }
        finally { busy = false; }
    }

    // ------------------------------------------------------------------ fusion pour le build
    /// Fusionne les 3 scènes dans _Build/Proto25D_Couloir_Fusion.unity (sans chargeur) et renvoie son chemin.
    public static string MergeForBuild()
    {
        if (!IsSplit) return MainScene;
        busy = true;
        try
        {
            var main = EditorSceneManager.OpenScene(MainScene, OpenSceneMode.Single);
            foreach (var p in new[] { LevelScene, LightScene, Chapitre2Scene }.Where(File.Exists))   // chapitre 2 (29/12/2026) s'il est construit
                EditorSceneManager.MergeScenes(EditorSceneManager.OpenScene(p, OpenSceneMode.Additive), main);
            foreach (var g in main.GetRootGameObjects().Where(g => g.GetComponent<Proto25DSceneLoader>())) Object.DestroyImmediate(g);
            Directory.CreateDirectory(Path.GetDirectoryName(MergedScene));
            EditorSceneManager.SaveScene(main, MergedScene, true);
            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene(MainScene, OpenSceneMode.Single);   // sans enregistrer : la fusion reste une copie
            OpenCompanions();
            return MergedScene;
        }
        finally { busy = false; }
    }

    // ------------------------------------------------------------------ analyse (références entre objets racine)
    public static void Analyze()
    {
        EditorSceneManager.OpenScene(MainScene, OpenSceneMode.Single);
        var roots = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).SelectMany(s => s.GetRootGameObjects()).ToArray();
        var rootOf = new Dictionary<Object, GameObject>();
        var sb = new StringBuilder();
        foreach (var r in roots)
        {
            int n = 0; var comps = new HashSet<string>();
            foreach (var t in r.GetComponentsInChildren<Transform>(true))
            {
                n++; rootOf[t.gameObject] = r;
                foreach (var c in t.GetComponents<Component>()) { if (c == null) continue; rootOf[c] = r; if (!(c is Transform) && !(c is MeshFilter) && !(c is MeshRenderer) && !(c is Collider)) comps.Add(c.GetType().Name); }
            }
            sb.AppendLine($"[{r.scene.name}] {r.name}  ({n} objets)  comps: {string.Join(",", comps.Take(25))}");
        }
        sb.AppendLine("\n--- références entre scènes (perdues à l'enregistrement !) ---");
        var seen = new HashSet<string>();
        foreach (var r in roots)
            foreach (var c in r.GetComponentsInChildren<Component>(true))
            {
                if (c == null || c is Transform) continue;
                var p = new SerializedObject(c).GetIterator();
                while (p.Next(true))
                {
                    if (p.propertyType != SerializedPropertyType.ObjectReference || p.objectReferenceValue == null) continue;
                    if (!rootOf.TryGetValue(p.objectReferenceValue, out var target) || target.scene == r.scene) continue;
                    if (seen.Add($"{r.name}|{c.GetType().Name}|{p.propertyPath.Split('.')[0]}|{target.name}"))
                        sb.AppendLine($"{r.name} / {c.GetType().Name}.{p.propertyPath}  ->  [{target.scene.name}] {target.name}");
                }
            }
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/scene_split_analyse.txt", sb.ToString());
        Debug.Log("[SceneSplit] analyse écrite dans Logs/scene_split_analyse.txt");
    }
}
