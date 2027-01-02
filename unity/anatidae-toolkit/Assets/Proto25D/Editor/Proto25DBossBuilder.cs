/*
 Anatidae > Proto 2,5D > 8. Boss (aspirateur, Ginger) — 11/12/2026
 1. Importe les FBX de Boss/<Modèle>/<Modèle>@<Clip>.fbx en Generic (exportés de blender/<Modèle>.glb par
    Proto25D_Outils/export_glb_clips.py) ;
 2. construit un Animator par modèle (un état par clip, piloté par ToyBoss en fondu) ;
 3. place les boss dans la scène JEU (Proto25D_Couloir) sous OUT_BOSS, puis n'enregistre QUE cette scène :
    • aspirateur-robot : couloir du bas (patrouille X 22,6–28,5 et poursuite), remplace la boîte provisoire ;
    • Ginger : sort du pot de whey posé sur la table de la cuisine, puis poursuit les jouets dans la cuisine.
 Coordonnées Blender (X le long du couloir, Y profondeur, Z hauteur) -> Unity (−X, Z, −Y).
*/
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Proto25DBossBuilder
{
    const string Dir = "Assets/Proto25D/Boss";
    static readonly string[] Looping = { "Idle", "Walk", "Run", "Sprint", "Trot", "Sneak", "LookAround", "Groom", "GrabHold", "NormalRun", "MaxSpeedSprint", "PanickedLookBack", "Rolling", "IDLE", "CRYING_IN_BOX", "PANIC" };   // IDLE… : le hibou à sauver (01/01/2027)   // les 3 derniers : le rat des égouts (29/12/2026)

    [MenuItem("Anatidae/Proto 2,5D/8. Boss (aspirateur, Ginger)")]
    public static void Build()
    {
        var cat = Prepare("Ginger", "Idle");
        var pot = Prepare("WheyPot", "PotSpawn");

        var scene = Enumerable.Range(0, EditorSceneManager.sceneCount).Select(EditorSceneManager.GetSceneAt).FirstOrDefault(s => s.name == "Proto25D_Couloir");
        if (!scene.IsValid() || !scene.isLoaded) { Debug.LogError("[Proto25D] Ouvre la scène Jeu (Proto25D_Couloir) avant de placer les boss."); return; }
        var old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "OUT_BOSS"); if (old) Object.DestroyImmediate(old);
        var root = new GameObject("OUT_BOSS");
        SceneManager_Move(root, scene);

        // ---- aspirateur-robot : c'est celui de Rahman (scène Niveau, ToyHazard + ToyBossAttacks, 11/12/2026), plus de boss ici

        // ---- Ginger, le chat (cuisine) : il sort du pot de whey du plan de travail près du frigo (à la place de l'ébauche N3_PotWhey)
        const float sc = 0.104f;                                            // pot de 0,36 m comme l'ébauche (même échelle pour Ginger : ils sont animés ensemble)
        Vector3 potPos = B2U(40.62f, 2.22f, -1.70f);
        var g = MakeBoss(root.transform, "Boss_Ginger", potPos, cat, sc, 0.15f * sc);
        var gb = g.AddComponent<ToyBoss>();
        gb.kind = ToyBoss.Kind.Chat; gb.nomAffiche = "GINGER"; gb.sousTitre = "le chat de la maison est réveillé !";
        gb.anim = g.GetComponentInChildren<Animator>(); gb.yawOffset = 180f;
        gb.xMin = 29.2f; gb.xMax = 42.55f; gb.declencheur = 38.8f; gb.declencheurHauteurMax = -1.0f; gb.declencheParLaDroite = true;
        gb.attrapeGameOver = true; gb.vitesseImmobile = 0.25f; gb.masquerDecor = "N3_PotWhey";
        gb.vitesseMarche = 0.25f; gb.vitessePoursuite = 0.42f; gb.vitesseSprint = 0.55f; gb.distanceSprint = 1.2f;   // le jouet court à 0,60 : on peut le semer
        gb.detection = 20f; gb.abandon = 20f; gb.porteeSaut = 0.6f; gb.rayon = 0.08f;    // pas jusqu'à l'étagère basse depuis le plan de travail (+0,65) : on lui échappe par le haut
        gb.distanceAttaque = 0.30f; gb.elanAttaque = 0.35f; gb.dureeAttaque = 0.45f;
        gb.cameraDecalage = new Vector3(-0.25f, 0.10f, 0.70f); gb.hauteurVisee = 0.12f; gb.cameraFov = 38f;
        gb.zoneDanger = Hitbox(g.transform, "Zone_Danger_Ginger", new Vector3(0.26f, 0.20f, 0.28f), "Ginger");
        var p = MakeModel(root.transform, "Pot_Whey", potPos, pot, sc, 0.047f * sc);
        gb.pot = p.transform; gb.potAnim = p.GetComponentInChildren<Animator>();
        p.transform.Find("Pivot").localRotation = Quaternion.Euler(0f, 180f, 0f);

        PlaceAspirateur(root.transform);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);                            // la scène Jeu seulement (pas Niveau ni Lumières)
        Debug.Log("[Proto25D] Boss placés dans la scène Jeu : aspirateur-robot (couloir du bas), Ginger + pot de whey (cuisine).");
    }

    /// Aspirateur-robot, boss du salon (18/12/2026) : il dort sous le canapé (ToyAspirateurBoss). Ajouté seul, sans refaire Ginger.
    [MenuItem("Anatidae/Proto 2,5D/8b. Boss aspirateur (salon)")]
    public static void BuildAspirateur()
    {
        var scene = Enumerable.Range(0, EditorSceneManager.sceneCount).Select(EditorSceneManager.GetSceneAt).FirstOrDefault(s => s.name == "Proto25D_Couloir");
        if (!scene.IsValid() || !scene.isLoaded) { Debug.LogError("[Proto25D] Ouvre la scène Jeu (Proto25D_Couloir) avant de placer le boss."); return; }
        var root = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "OUT_BOSS");
        if (!root) { root = new GameObject("OUT_BOSS"); SceneManager_Move(root, scene); }
        PlaceAspirateur(root.transform);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Proto25D] Aspirateur-robot placé sous le canapé du salon (scène Jeu).");
    }

    static void PlaceAspirateur(Transform root)
    {
        var old = root.Find("Boss_Aspirateur"); if (old) Object.DestroyImmediate(old.gameObject);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Proto25D/Personnage/Aspirateur/RobotVacuum.fbx");
        if (!prefab) { Debug.LogError("[Proto25D] RobotVacuum.fbx introuvable"); return; }
        var holder = new GameObject("Boss_Aspirateur"); holder.transform.SetParent(root, false);
        holder.transform.position = B2U(48.55f, 2.15f, -2.60f);          // sous le canapé, sur le couloir de jeu (sol du rez-de-chaussée)
        var pivot = new GameObject("Pivot").transform; pivot.SetParent(holder.transform, false);
        var vis = (GameObject)PrefabUtility.InstantiatePrefab(prefab); vis.name = "Aspirateur_Modele"; vis.transform.SetParent(pivot, false);
        vis.transform.localPosition = new Vector3(0, 0.002f, 0); vis.transform.localRotation = Quaternion.Euler(-90f, 180f, 0f);
        foreach (var r in vis.GetComponentsInChildren<Renderer>(true))
        {
            r.sharedMaterials = System.Array.ConvertAll(r.sharedMaterials, m => VacMat(m != null ? m.name : "Black"));
            if (r.name.StartsWith("Broom")) r.enabled = false;               // le balai-anse le fait ressembler à une marmite
        }
        var an = vis.GetComponent<Animation>(); if (an) Object.DestroyImmediate(an);
        foreach (var c in vis.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        foreach (var t in holder.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
        var boss = holder.AddComponent<ToyAspirateurBoss>(); boss.pivot = pivot; boss.modele = vis.transform;
    }

    static Material VacMat(string n)
    {
        n = n.Replace("Vac_", "").Replace(" (Instance)", "");
        var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/Proto25D/Personnage/Aspirateur/Vac_" + n + ".mat");
        return m ? m : AssetDatabase.LoadAssetAtPath<Material>("Assets/Proto25D/Personnage/Aspirateur/Vac_Black.mat");
    }

    static void SceneManager_Move(GameObject go, UnityEngine.SceneManagement.Scene s) => UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, s);
    static Vector3 B2U(float x, float y, float z) => new Vector3(-x, z, -y);

    // ------------------------------------------------------------------ import + contrôleur
    internal class Model { public string name; public GameObject prefab; public Avatar avatar; public AnimatorController ctrl; }

    static readonly string[] HierarchieGardee = { "RatKing", "GarbageTruck", "Razor", "Bruiser", "RatSoldat", "RatKingMoto", "CartonJouets", "MechaOwl" };
    /// Met le modèle à la hauteur voulue (m), d'après ses renderers.
    internal static void Hauteur(GameObject holder, float h)
    {
        var piv = holder.transform.Find("Pivot"); if (!piv) return;
        var rs = holder.GetComponentsInChildren<Renderer>(true); if (rs.Length == 0) return;
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        if (b.size.y > 1e-4f) piv.localScale *= h / b.size.y;
    }

    internal static Model Prepare(string name, string avatarClip)
    {
        string folder = $"{Dir}/{name}", src = $"{folder}/{name}@{avatarClip}.fbx";
        var files = Directory.GetFiles(folder, name + "@*.fbx").Select(f => f.Replace('\\', '/')).OrderBy(f => f == src ? 0 : 1).ToArray();
        Avatar av = null;
        foreach (var path in files)
        {
            var mi = (ModelImporter)AssetImporter.GetAtPath(path);
            string clip = Path.GetFileNameWithoutExtension(path).Split('@')[1];
            mi.animationType = ModelImporterAnimationType.Generic;
            if (path == src) mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            else { mi.avatarSetup = ModelImporterAvatarSetup.CopyFromOther; mi.sourceAvatar = av; }
            mi.importAnimation = true; mi.importLights = false; mi.importCameras = false;
            // le rat : ses clips n'ont que l'armature (FBX légers) ; sans ça, Unity retire le nœud racine « RatKing »
            // et les chemins des os ne correspondent plus à ceux du modèle (clip qui ne s'applique pas)
            if (HierarchieGardee.Contains(name)) mi.preserveHierarchy = true;   // idem pour le camion poubelle et les persos du chapitre 2
            var def = mi.defaultClipAnimations;
            if (def.Length > 0) { var c = def[0]; c.name = clip; c.loopTime = Looping.Contains(clip); mi.clipAnimations = new[] { c }; }
            mi.SaveAndReimport();
            if (path == src) av = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
        }
        string cp = $"{folder}/{name}.controller";
        AssetDatabase.DeleteAsset(cp);
        var ac = AnimatorController.CreateAnimatorControllerAtPath(cp);
        var sm = ac.layers[0].stateMachine; int i = 0;
        foreach (var path in files)
        {
            string clip = Path.GetFileNameWithoutExtension(path).Split('@')[1];
            var motion = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
            var st = sm.AddState(clip, new Vector3(250 + (i % 4) * 220, (i / 4) * 70)); st.motion = motion; i++;
            if (clip == avatarClip) sm.defaultState = st;
        }
        AssetDatabase.SaveAssets();
        return new Model { name = name, prefab = AssetDatabase.LoadAssetAtPath<GameObject>(src), avatar = av, ctrl = ac };
    }

    internal static GameObject MakeModel(Transform parent, string goName, Vector3 pos, Model m, float scale, float lift)
    {
        var holder = new GameObject(goName); holder.transform.SetParent(parent, false); holder.transform.position = pos;
        // nœud « Pivot » : échelle, hauteur et orientation (l'Animator impose position/échelle de la racine du modèle)
        var pivot = new GameObject("Pivot").transform; pivot.SetParent(holder.transform, false);
        pivot.localPosition = Vector3.up * lift; pivot.localScale = Vector3.one * scale;
        var model = (GameObject)PrefabUtility.InstantiatePrefab(m.prefab);
        model.name = m.name + "_Modele"; model.transform.SetParent(pivot, false);
        var legacy = model.GetComponent<Animation>(); if (legacy) Object.DestroyImmediate(legacy);
        var an = model.GetComponent<Animator>(); if (!an) an = model.AddComponent<Animator>();
        an.runtimeAnimatorController = m.ctrl; an.avatar = m.avatar; an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        foreach (var c in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        // matériaux : contour et couleurs par sommet comme Cosmo (Ginger et le pot n'ont que des couleurs de sommet)
        var mLine = AssetDatabase.LoadAssetAtPath<Material>("Assets/Proto25D/Personnage/Cosmo_Contour.mat");
        var mVertex = AssetDatabase.LoadAssetAtPath<Material>("Assets/Proto25D/Personnage/Cosmo_Combinaison.mat");
        foreach (var r in model.GetComponentsInChildren<Renderer>(true))
        {
            bool outline = r.name.Contains("Outline");
            r.shadowCastingMode = outline ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
            var ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++)
            {
                string mn = ms[i] ? ms[i].name : "";
                if ((outline || mn.Contains("Outline")) && mLine) ms[i] = mLine;
                else if ((mn.Contains("Ginger_Fur") || mn.Contains("VertexColor") || mn.EndsWith("Paint") || mn == "RatFlat") && mVertex) ms[i] = mVertex;   // chapitre 2 : RAZOR, BRUISER, rats, moto, carton, hibou   // Paint : couleurs par sommet du camion poubelle
            }
            r.sharedMaterials = ms;
        }
        foreach (var t in holder.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;   // ignoré par les tests de sol
        return holder;
    }

    static GameObject MakeBoss(Transform parent, string goName, Vector3 pos, Model m, float scale, float lift)
    {
        return MakeModel(parent, goName, pos, m, scale, lift);   // ToyBoss tourne le Pivot (parent de l'Animator)
    }

    static ToyHazard Hitbox(Transform parent, string goName, Vector3 size, string label)
    {
        var go = new GameObject(goName); go.transform.SetParent(parent, false); go.layer = 2;
        go.transform.localPosition = Vector3.up * size.y * 0.5f;
        var bc = go.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = size;
        var hz = go.AddComponent<ToyHazard>(); hz.Init(ToyHazard.Kind.Danger, label);
        return hz;
    }
}
