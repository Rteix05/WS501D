/*
 Anatidae > Proto 2,5D > 7. Animator de Cosmo (Blend Trees)
 Passe les animations intégrées de Cosmo (Cosmo@*.fbx : Idle, NormalRun, MaxSpeedSprint, Jump, DoubleJump, Falling,
 Landing, Slide, Grapple, Climb, SuddenBoost, Gangnam, Cry, LosingBalance…) du système Legacy à un Animator (Mecanim, Generic) :
   • Sol    : Blend Tree 1D sur Speed (m/s) — Idle 0 / NormalRun 0,6 / MaxSpeedSprint 1,0 — vitesse de lecture × RunRate ;
   • Air    : Jump (décollage) -> Falling en fondu long quand on redescend ; DoubleJump par-dessus ;
   • Landing seulement après une vraie chute (Impact), sinon fondu direct vers le Sol ;
   • Slide, Grapple (vitesse × SwingRate), SuddenBoost, emote (Gangnam), Hurt (LosingBalance), KO (Cry).
 Toutes les transitions sont en fondu (0,12 à 0,35 s) : aucun état ne coupe sec. Les clips sont joués plus lentement
 (rythme posé v6). Puis remplace le composant Animation des Cosmo de la scène par un Animator.
*/
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Proto25DAnimatorBuilder
{
    const string CharDir = "Assets/Proto25D/Personnage";
    const string ControllerPath = CharDir + "/Cosmo.controller";
    static readonly string[] Looping = { "Idle", "NormalRun", "MaxSpeedSprint", "Falling", "Slide", "Grapple", "Gangnam", "Cry", "Climb" };

    [MenuItem("Anatidae/Proto 2,5D/7. Animator de Cosmo (Blend Trees)")]
    public static void Build()
    {
        ConfigureGeneric();
        var ctrl = BuildController();
        int n = ApplyToScene(ctrl);
        Debug.Log($"[Proto25D] Animator Cosmo : {ControllerPath}, {n} perso(s) équipé(s).");
    }

    // ------------------------------------------------------------------ import Generic
    public static void ConfigureGeneric()
    {
        string idlePath = CharDir + "/Cosmo@Idle.fbx";
        var files = Directory.GetFiles(CharDir, "Cosmo@*.fbx").Select(p => p.Replace('\\', '/')).OrderBy(p => p == idlePath ? 0 : 1).ToArray();
        Avatar src = null;
        foreach (var path in files)
        {
            var mi = (ModelImporter)AssetImporter.GetAtPath(path);
            string clip = Path.GetFileNameWithoutExtension(path).Split('@')[1];
            mi.animationType = ModelImporterAnimationType.Generic;
            if (path == idlePath) mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            else { mi.avatarSetup = ModelImporterAvatarSetup.CopyFromOther; mi.sourceAvatar = src; }
            mi.importAnimation = true; mi.importLights = false; mi.importCameras = false;
            var def = mi.defaultClipAnimations;
            if (def.Length > 0)
            {
                var c = def[0]; c.name = clip; c.loopTime = Looping.Contains(clip); c.lockRootHeightY = false;
                mi.clipAnimations = new[] { c };
            }
            mi.SaveAndReimport();
            if (path == idlePath) src = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
        }
    }

    static AnimationClip Clip(string name) =>
        AssetDatabase.LoadAllAssetsAtPath($"{CharDir}/Cosmo@{name}.fbx").OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));

    // ------------------------------------------------------------------ contrôleur
    static AnimatorController BuildController()
    {
        AssetDatabase.DeleteAsset(ControllerPath);
        var ac = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        foreach (var (n, t) in new[] { ("Speed", AnimatorControllerParameterType.Float), ("VelY", AnimatorControllerParameterType.Float),
                                       ("RunRate", AnimatorControllerParameterType.Float), ("SwingRate", AnimatorControllerParameterType.Float),
                                       ("Impact", AnimatorControllerParameterType.Float),
                                       ("Grounded", AnimatorControllerParameterType.Bool), ("Sliding", AnimatorControllerParameterType.Bool),
                                       ("Grappling", AnimatorControllerParameterType.Bool), ("Emote", AnimatorControllerParameterType.Bool),
                                       ("KO", AnimatorControllerParameterType.Bool), ("Climbing", AnimatorControllerParameterType.Bool),
                                       ("Jump", AnimatorControllerParameterType.Trigger), ("DoubleJump", AnimatorControllerParameterType.Trigger),
                                       ("Land", AnimatorControllerParameterType.Trigger), ("Boost", AnimatorControllerParameterType.Trigger),
                                       ("Hurt", AnimatorControllerParameterType.Trigger) })
            ac.AddParameter(n, t);
        var ps = ac.parameters; foreach (var p in ps) { if (p.name == "RunRate" || p.name == "SwingRate") p.defaultFloat = 1f; if (p.name == "Grounded") p.defaultBool = true; } ac.parameters = ps;

        var sm = ac.layers[0].stateMachine;
        sm.entryPosition = new Vector3(0, 0); sm.anyStatePosition = new Vector3(0, 300);

        // Sol : Blend Tree 1D sur la vitesse réelle
        var sol = ac.CreateBlendTreeInController("Sol", out var tree, 0);
        tree.blendType = BlendTreeType.Simple1D; tree.blendParameter = "Speed"; tree.useAutomaticThresholds = false;
        tree.AddChild(Clip("Idle"), 0f); tree.AddChild(Clip("NormalRun"), 0.60f); tree.AddChild(Clip("MaxSpeedSprint"), 1.00f);
        var ch = tree.children;
        ch[0].timeScale = 1.45f;     // compense le ralenti global (respiration au repos)
        ch[1].timeScale = 1.0f; ch[2].timeScale = 0.95f;
        tree.children = ch;
        sol.speed = 0.72f; sol.speedParameter = "RunRate"; sol.speedParameterActive = true;   // course ralentie, calée sur la vitesse
        sol.writeDefaultValues = true;
        Place(sm, sol, 300, 0);

        AnimatorState S(string name, string clip, float speed, float x, float y, string speedParam = null)
        {
            var st = sm.AddState(name, new Vector3(x, y)); st.motion = Clip(clip); st.speed = speed;
            if (speedParam != null) { st.speedParameter = speedParam; st.speedParameterActive = true; }
            return st;
        }
        var jump = S("Saut", "Jump", 0.85f, 600, -120);
        var fall = S("Chute", "Falling", 0.8f, 600, 0);
        var dbl = S("DoubleSaut", "DoubleJump", 0.85f, 850, -120);
        var land = S("Reception", "Landing", 0.9f, 450, 140);
        var slide = S("Glissade", "Slide", 0.8f, 300, 220);
        var grap = S("Grappin", "Grapple", 1f, 850, 120, "SwingRate");
        var boost = S("Elan", "SuddenBoost", 0.85f, 100, -160);
        var emote = S("Emote", "Gangnam", 0.9f, 50, 140);
        var hurt = S("Desequilibre", "LosingBalance", 0.9f, 100, 320);
        var ko = S("KO", "Cry", 0.8f, 350, 380);
        var climb = Clip("Climb") ? S("Grimper", "Climb", 0.9f, 850, 260) : null;   // course murale et rebords (11/12/2026)
        sm.defaultState = sol;

        AnimatorStateTransition T(AnimatorState a, AnimatorState b, float dur, float exit = -1f)
        {
            var t = a.AddTransition(b); t.duration = dur; t.hasFixedDuration = true;
            t.hasExitTime = exit >= 0f; if (exit >= 0f) t.exitTime = exit;
            t.interruptionSource = TransitionInterruptionSource.Destination;
            return t;
        }
        AnimatorStateTransition A(AnimatorState b, float dur)
        {
            var t = sm.AddAnyStateTransition(b); t.duration = dur; t.hasFixedDuration = true; t.canTransitionToSelf = false; return t;
        }
        const AnimatorConditionMode If = AnimatorConditionMode.If, Not = AnimatorConditionMode.IfNot, Gt = AnimatorConditionMode.Greater, Lt = AnimatorConditionMode.Less;

        // saut : décollage depuis le sol / la glissade, puis montée -> chute en fondu long (transition progressive)
        T(sol, jump, 0.08f).AddCondition(If, 0, "Jump");
        T(slide, jump, 0.10f).AddCondition(If, 0, "Jump");
        T(jump, fall, 0.35f).AddCondition(Lt, 0.05f, "VelY");
        T(jump, fall, 0.30f, 0.9f);
        // on quitte une plateforme sans sauter
        var off = T(sol, fall, 0.25f); off.AddCondition(Not, 0, "Grounded"); off.AddCondition(Lt, -0.35f, "VelY");
        // double saut par-dessus le saut / la chute, puis retour à la chute en douceur
        A(dbl, 0.10f).AddCondition(If, 0, "DoubleJump");
        T(dbl, fall, 0.30f, 0.85f);
        // réception : clip « Landing » seulement après une vraie chute, sinon fondu direct (amorti souple)
        T(fall, land, 0.10f).AddCondition(If, 0, "Land");
        var softLand = T(fall, sol, 0.18f); softLand.AddCondition(If, 0, "Grounded");
        var softLandJ = T(jump, sol, 0.18f); softLandJ.AddCondition(If, 0, "Grounded"); softLandJ.AddCondition(Lt, -0.05f, "VelY");
        var softLandD = T(dbl, sol, 0.20f); softLandD.AddCondition(If, 0, "Grounded"); softLandD.AddCondition(Lt, -0.05f, "VelY");
        T(land, sol, 0.25f, 0.55f);
        T(land, sol, 0.15f).AddCondition(Gt, 0.35f, "Speed");      // on repart en courant : on n'attend pas la fin
        // glissade : entrée et sortie lissées
        T(sol, slide, 0.14f).AddCondition(If, 0, "Sliding");
        T(slide, sol, 0.28f).AddCondition(Not, 0, "Sliding");
        // grappin : accroche, balancement, décrochage aérien vers la chute
        A(grap, 0.15f).AddCondition(If, 0, "Grappling");
        T(grap, fall, 0.28f).AddCondition(Not, 0, "Grappling");
        // grimper : course murale vers le haut et hissage sur un rebord, puis chute ou retour au sol
        if (climb)
        {
            A(climb, 0.10f).AddCondition(If, 0, "Climbing");
            var cf = T(climb, fall, 0.22f); cf.AddCondition(Not, 0, "Climbing"); cf.AddCondition(Not, 0, "Grounded");
            var cs = T(climb, sol, 0.18f); cs.AddCondition(Not, 0, "Climbing"); cs.AddCondition(If, 0, "Grounded");
        }
        // élan (boost)
        T(sol, boost, 0.12f).AddCondition(If, 0, "Boost");
        T(boost, sol, 0.30f, 0.75f);
        // emote : entrée lente, sortie immédiate au moindre mouvement
        T(sol, emote, 0.35f).AddCondition(If, 0, "Emote");
        T(emote, sol, 0.12f).AddCondition(Not, 0, "Emote");
        // réactions (rappel par le fil, K.O.)
        A(hurt, 0.10f).AddCondition(If, 0, "Hurt");
        T(hurt, fall, 0.25f, 0.85f);
        A(ko, 0.25f).AddCondition(If, 0, "KO");
        T(ko, sol, 0.30f).AddCondition(Not, 0, "KO");

        EditorUtility.SetDirty(ac);
        AssetDatabase.SaveAssets();
        return ac;
    }
    static void Place(AnimatorStateMachine sm, AnimatorState st, float x, float y)
    {
        var states = sm.states;
        for (int i = 0; i < states.Length; i++) if (states[i].state == st) states[i].position = new Vector3(x, y);
        sm.states = states;
    }

    // ------------------------------------------------------------------ équipe les Cosmo de la scène
    public static int ApplyToScene(AnimatorController ctrl)
    {
        var avatar = AssetDatabase.LoadAllAssetsAtPath(CharDir + "/Cosmo@Idle.fbx").OfType<Avatar>().FirstOrDefault();
        int n = 0;
        foreach (var p in Object.FindObjectsByType<Proto25DPlayer>(FindObjectsSortMode.None))
        {
            var model = p.anim ? p.anim.gameObject : p.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Cosmo_Modele")?.gameObject;
            if (!model) continue;
            Equip(p, model, ctrl, avatar);
            n++;
        }
        if (n > 0) { EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); EditorSceneManager.SaveOpenScenes(); } // scènes additives : enregistre aussi niveau/lumières
        return n;
    }

    /// Remplace l'Animation (Legacy) du modèle par un Animator branché sur le contrôleur. Appelé aussi par Proto25DBuilder.
    public static void Equip(Proto25DPlayer p, GameObject model, RuntimeAnimatorController ctrl = null, Avatar avatar = null)
    {
        ctrl = ctrl ? ctrl : AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
        avatar = avatar ? avatar : AssetDatabase.LoadAllAssetsAtPath(CharDir + "/Cosmo@Idle.fbx").OfType<Avatar>().FirstOrDefault();
        var legacy = model.GetComponent<Animation>(); if (legacy) Object.DestroyImmediate(legacy);
        var an = model.GetComponent<Animator>(); if (!an) an = model.AddComponent<Animator>();   // (pas de ?? : faux null Unity)
        an.runtimeAnimatorController = ctrl; an.avatar = avatar;
        an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        p.anim = null; p.animator = an;
        var proc = p.GetComponent<ToyProcedural>(); if (!proc) proc = p.gameObject.AddComponent<ToyProcedural>();
        proc.Setup(p, model.transform);
        EditorUtility.SetDirty(p);
    }
}
