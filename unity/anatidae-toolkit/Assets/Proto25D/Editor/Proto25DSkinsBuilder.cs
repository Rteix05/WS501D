/*
 Anatidae > Proto 2,5D > 9. Persos jouables et passages entre pièces (11/12/2026)
 1. Importe Clic et DuckBot (Personnage/<Nom>/<Nom>@<Clip>.fbx, faits par Proto25D_Outils/export_glb_clips.py) en Generic.
 2. Crée pour chacun (et pour Banane Agent d'Adam) un AnimatorOverrideController du contrôleur de Cosmo : mêmes états
    et paramètres, avec ses propres animations (repli si une animation manque : DoubleJump -> Jump, Climb -> WallClimb…).
 3. Fait un prefab par perso (Personnage/Persos/<Nom>_Perso.prefab) et la liste Resources/ToySkins.asset
    (Cosmo, Clic, Banane Agent, DuckBot) lue par ToySkin en jeu.
 4. Place l'objet OUT_TRANSITIONS (ToyRoomTransition) dans la scène Jeu et n'enregistre QUE la scène Jeu.
 5. (29/12/2026) Range dans la liste les emotes livrées avec chaque perso (aussi seul : menu « 9b. Emotes des persos »).
 Ne touche ni aux assets d'Adam (BananaAgent.prefab, son override) ni aux scènes Niveau et Lumières.
*/
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Proto25DSkinsBuilder
{
    const string CharDir = "Assets/Proto25D/Personnage";
    const string OutDir = CharDir + "/Persos";
    const string ListPath = "Assets/Proto25D/Resources/ToySkins.asset";
    static readonly string[] Looping = { "Idle", "NormalRun", "MaxSpeedSprint", "Falling", "Slide", "Grapple", "Gangnam", "Cry", "Climb", "WallClimb", "SixSeven", "Radouan" };
    static readonly Dictionary<string, string[]> Fallback = new Dictionary<string, string[]>
    {
        { "DoubleJump", new[] { "DoubleJump", "Jump" } },
        { "Grapple", new[] { "Grapple", "Falling", "Jump" } },
        { "Climb", new[] { "Climb", "WallClimb", "ClimbMantle", "Jump" } },
        { "Cry", new[] { "Cry", "LosingBalance", "PanickedLookBack" } },
        { "Death", new[] { "Death", "LosingBalance" } },
        { "Gangnam", new[] { "Gangnam", "SixSeven", "Radouan", "Idle" } },
        { "PanickedLookBack", new[] { "PanickedLookBack", "LosingBalance", "Idle" } },
        { "SuddenBoost", new[] { "SuddenBoost", "MaxSpeedSprint" } },
        { "Landing", new[] { "Landing", "Idle" } },
        { "Slide", new[] { "Slide", "Falling" } },
    };

    [MenuItem("Anatidae/Proto 2,5D/9. Persos jouables et passages entre pièces")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("[Proto25D] Arrêter le Play avant le menu 9."); return; }
        Directory.CreateDirectory(OutDir);
        var cosmoCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(CharDir + "/Cosmo.controller");
        var mSuit = AssetDatabase.LoadAssetAtPath<Material>(CharDir + "/Cosmo_Combinaison.mat");
        var mLine = AssetDatabase.LoadAssetAtPath<Material>(CharDir + "/Cosmo_Contour.mat");
        var mGlow = AssetDatabase.LoadAssetAtPath<Material>(CharDir + "/Cosmo_Lumineux.mat");
        var persos = new List<ToySkinList.Perso>();

        // ---- Cosmo : copie du modèle déjà réglé dans la scène Jeu (matériaux, Animator)
        var scene = EditorSceneManager.GetSceneByPath("Assets/Proto25D/Proto25D_Couloir.unity");
        var player = Object.FindObjectsByType<Proto25DPlayer>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(p => p.gameObject.scene == scene && p.animator);
        GameObject cosmoPrefab = null;
        if (player)
        {
            var copy = Object.Instantiate(player.animator.gameObject); copy.name = "Cosmo";
            copy.transform.localScale = Vector3.one; copy.transform.localPosition = Vector3.zero;
            cosmoPrefab = PrefabUtility.SaveAsPrefabAsset(copy, OutDir + "/Cosmo_Perso.prefab");
            Object.DestroyImmediate(copy);
        }
        persos.Add(new ToySkinList.Perso { nom = "Cosmo", modele = cosmoPrefab, controleur = cosmoCtrl, avatar = player ? player.animator.avatar : null });

        // ---- Clic et DuckBot : FBX par animation
        foreach (var name in new[] { "Clic", "DuckBot" })
        {
            string folder = $"{CharDir}/{name}";
            if (!Directory.Exists(folder)) { Debug.LogWarning($"[Proto25D] {folder} absent (export_glb_clips.py)"); continue; }
            var (avatar, clips) = Import(folder, name);
            var ovr = Override(cosmoCtrl, clips, $"{OutDir}/{name}.overrideController");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}/{name}@Idle.fbx"));
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = name;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++)
                {
                    string mn = ms[i] ? ms[i].name : "";
                    ms[i] = mn.Contains("Outline") || r.name.Contains("Outline") ? mLine : (mn.StartsWith("Glow") && mGlow) ? mGlow : mSuit;
                }
                r.sharedMaterials = ms;
            }
            var legacy = go.GetComponent<Animation>(); if (legacy) Object.DestroyImmediate(legacy);
            var an = go.GetComponent<Animator>(); if (!an) an = go.AddComponent<Animator>();
            an.runtimeAnimatorController = ovr; an.avatar = avatar; an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{OutDir}/{name}_Perso.prefab");
            Object.DestroyImmediate(go);
            persos.Add(new ToySkinList.Perso { nom = name, modele = prefab, controleur = ovr, avatar = avatar, rotationY = 180f });   // exportés face à l'arrière
        }

        // ---- Banane Agent (Adam) : son prefab tel quel, avec ses animations Banane_*.anim
        var banana = AssetDatabase.LoadAssetAtPath<GameObject>(CharDir + "/BananaAgent/BananaAgent.prefab");
        if (banana)
        {
            var clips = new Dictionary<string, AnimationClip>();
            foreach (var f in Directory.GetFiles(CharDir + "/BananaAgent/Animations", "Banane_*.anim"))
            {
                var c = AssetDatabase.LoadAssetAtPath<AnimationClip>(f.Replace('\\', '/'));
                if (c) clips[Path.GetFileNameWithoutExtension(f).Substring("Banane_".Length)] = c;
            }
            var ovr = Override(cosmoCtrl, clips, $"{OutDir}/BananaAgent.overrideController");
            var av = banana.GetComponentInChildren<Animator>() ? banana.GetComponentInChildren<Animator>().avatar : null;
            persos.Insert(Mathf.Min(2, persos.Count), new ToySkinList.Perso { nom = "Banane Agent", modele = banana, controleur = ovr, avatar = av, rotationY = 180f });
        }

        // ---- liste lue en jeu
        var list = AssetDatabase.LoadAssetAtPath<ToySkinList>(ListPath);
        if (!list) { list = ScriptableObject.CreateInstance<ToySkinList>(); AssetDatabase.CreateAsset(list, ListPath); }
        list.persos = persos.ToArray();
        FillEmotes(list);
        EditorUtility.SetDirty(list);
        AssetDatabase.SaveAssets();

        // ---- passages entre pièces, dans la scène Jeu seulement
        if (scene.IsValid() && scene.isLoaded)
        {
            var old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "OUT_TRANSITIONS");
            if (!old)
            {
                old = new GameObject("OUT_TRANSITIONS");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(old, scene);
            }
            var tr = old.GetComponent<ToyRoomTransition>(); if (!tr) tr = old.AddComponent<ToyRoomTransition>();
            tr.passages = ToyRoomTransition.Defaults();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        Debug.Log($"[Proto25D] Persos jouables : {string.Join(", ", persos.Select(p => p.nom))}. Passages entre pièces dans la scène Jeu.");
    }

    // ------------------------------------------------------------------ emotes livrées avec les persos (29/12/2026)
    // Une emote = un clip du squelette du perso : <Nom>@<Emote>.fbx (Cosmo, Clic, DuckBot) ou Banane_<Emote>.anim (Banane Agent).
    // Les squelettes sont différents (Generic), on ne prête donc pas une emote d'un perso à un autre.
    static readonly string[] Emotes = { "Gangnam", "SixSeven", "Radouan", "Remontage", "Ressort_Vide" };
    static readonly Dictionary<string, string> EmoteNoms = new Dictionary<string, string>
    {
        { "Gangnam", "GANGNAM" }, { "SixSeven", "SIX SEVEN" }, { "Radouan", "RADOUAN" }, { "Remontage", "REMONTAGE" }, { "Ressort_Vide", "RESSORT VIDE" },
    };

    [MenuItem("Anatidae/Proto 2,5D/9b. Emotes des persos")]
    public static void BuildEmotes()
    {
        var list = AssetDatabase.LoadAssetAtPath<ToySkinList>(ListPath);
        if (!list) { Debug.LogWarning("[Proto25D] Pas de liste des persos : lancer d'abord le menu 9."); return; }
        FillEmotes(list);
        EditorUtility.SetDirty(list);
        AssetDatabase.SaveAssets();
    }

    static void FillEmotes(ToySkinList list)
    {
        list.emoteSlot = FbxClip(CharDir + "/Cosmo@Gangnam.fbx");
        var log = new List<string>();
        foreach (var p in list.persos)
        {
            var clips = new List<AnimationClip>(); var noms = new List<string>();
            foreach (var e in Emotes)
            {
                AnimationClip c = null;
                if (p.nom == "Cosmo") c = FbxClip($"{CharDir}/Cosmo@{e}.fbx");
                else if (p.nom == "Banane Agent") c = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{CharDir}/BananaAgent/Animations/Banane_{e}.anim");
                else c = FbxClip($"{CharDir}/{p.nom}/{p.nom}@{e}.fbx");
                if (c) { clips.Add(c); noms.Add(EmoteNoms[e]); }
            }
            p.emotes = clips.ToArray(); p.emoteNoms = noms.ToArray();
            log.Add($"{p.nom} : {(noms.Count > 0 ? string.Join(", ", noms) : "aucune")}");
        }
        Debug.Log("[Proto25D] Emotes des persos — " + string.Join(" ; ", log) + (list.emoteSlot ? "" : " (clip Gangnam de Cosmo introuvable !)"));
    }

    static AnimationClip FbxClip(string path)
    {
        if (!File.Exists(path)) return null;
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
    }

    // ------------------------------------------------------------------ import Generic (avatar pris sur Idle)
    static (Avatar, Dictionary<string, AnimationClip>) Import(string folder, string name)
    {
        string src = $"{folder}/{name}@Idle.fbx";
        var files = Directory.GetFiles(folder, name + "@*.fbx").Select(f => f.Replace('\\', '/')).OrderBy(f => f == src ? 0 : 1).ToArray();
        Avatar av = null; var clips = new Dictionary<string, AnimationClip>();
        foreach (var path in files)
        {
            var mi = (ModelImporter)AssetImporter.GetAtPath(path);
            string clip = Path.GetFileNameWithoutExtension(path).Split('@')[1];
            mi.animationType = ModelImporterAnimationType.Generic;
            if (path == src) mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            else { mi.avatarSetup = ModelImporterAvatarSetup.CopyFromOther; mi.sourceAvatar = av; }
            mi.importAnimation = true; mi.importLights = false; mi.importCameras = false;
            var def = mi.defaultClipAnimations;
            if (def.Length > 0) { var c = def[0]; c.name = clip; c.loopTime = Looping.Contains(clip); c.lockRootHeightY = false; mi.clipAnimations = new[] { c }; }
            mi.SaveAndReimport();
            if (path == src) av = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
            var ac = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
            if (ac) clips[clip] = ac;
        }
        return (av, clips);
    }

    // ------------------------------------------------------------------ contrôleur de Cosmo, animations du perso
    static AnimatorOverrideController Override(RuntimeAnimatorController baseCtrl, Dictionary<string, AnimationClip> clips, string path)
    {
        var ovr = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(path);
        if (!ovr) { ovr = new AnimatorOverrideController(baseCtrl); AssetDatabase.CreateAsset(ovr, path); }
        ovr.runtimeAnimatorController = baseCtrl;
        var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>();
        foreach (var orig in baseCtrl.animationClips.Distinct())
        {
            string key = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(orig)).Split('@').Last();
            if (key.Length == 0) key = orig.name;
            AnimationClip pick = null;
            var tries = Fallback.TryGetValue(key, out var f) ? f : new[] { key };
            foreach (var t in tries.Concat(new[] { "Idle" })) if (clips.TryGetValue(t, out pick) && pick) break;
            pairs.Add(new KeyValuePair<AnimationClip, AnimationClip>(orig, pick));
        }
        ovr.ApplyOverrides(pairs);
        EditorUtility.SetDirty(ovr);
        return ovr;
    }
}
