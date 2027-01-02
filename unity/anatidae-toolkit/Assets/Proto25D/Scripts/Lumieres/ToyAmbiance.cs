/*
 Ambiance par pièce (Adam, scène Lumières) : v2 du 10/12/2026, jardin ajouté le 11/12/2026
 Posé sur « Lumieres_Ambiance » dans Proto25D_Couloir_Lumieres (menu Anatidae > Proto 2,5D > 10. Ambiance par pièce).

 Pour chaque pièce (repérée d'après les boîtes des décors Map_* de la scène Niveau) :
   • un « soleil » (lune dans la chambre, aube ailleurs) : une seule lumière directionnelle AVEC ombres douces,
     qui entre par les fenêtres du mur du fond. Sa couleur, sa force et son angle changent selon la pièce ;
   • la lumière ambiante en dégradé (ciel / horizon / sol) ;
   • un brouillard léger, teinté, qui donne de la profondeur ;
   • un Volume d'étalonnage (exposition, contraste, saturation, tons froids / chauds, halo des lampes).
 Fondu doux d'une pièce à l'autre.

 Aperçu dans l'éditeur (sans Play) : actif, mais rien n'est enregistré dans la scène de Jeu.
 Avant chaque enregistrement, les réglages globaux (ambiant, brouillard) sont remis comme avant, puis réappliqués.
*/
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

[ExecuteAlways]
public class ToyAmbiance : MonoBehaviour
{
    [System.Serializable]
    public class Piece
    {
        public string nom = "Pièce";
        [Tooltip("Nom de l'objet décor (scène Niveau) qui délimite la pièce")] public string decor = "Map_";
        [Header("Soleil (lumière principale, avec ombres)")]
        public Color soleil = new Color(1f, 0.7f, 0.5f);
        [Range(0f, 3f)] public float soleilForce = 1.2f;
        [Tooltip("Hauteur du soleil (°)")] [Range(5f, 80f)] public float soleilHauteur = 42f;
        [Tooltip("Direction horizontale (°) : 0 = vient de face (côté caméra), négatif = de la gauche, positif = de la droite")] [Range(-80f, 80f)] public float soleilCap = 25f;
        [Header("Lumière ambiante (dégradé)")]
        public Color ciel = new Color(0.25f, 0.24f, 0.32f);
        public Color horizon = new Color(0.2f, 0.18f, 0.24f);
        public Color sol = new Color(0.16f, 0.13f, 0.18f);
        [Header("Brouillard")]
        public Color brouillard = new Color(0.3f, 0.28f, 0.4f);
        public float brouillardDebut = 3f, brouillardFin = 26f;
        [Header("Étalonnage")]
        [Range(-1f, 1f)] public float exposition = 0f;
        [Range(-50f, 50f)] public float contraste = 10f;
        [Range(-50f, 60f)] public float saturation = 12f;
        public Color ombres = new Color(0.45f, 0.52f, 0.72f);
        public Color hautesLumieres = new Color(0.8f, 0.64f, 0.52f);
        [Range(-100f, 100f)] public float temperature = 0f;
        [Range(0f, 1f)] public float halo = 0.35f;

        [System.NonSerialized] public Bounds boite;
        [System.NonSerialized] public bool trouvee;
    }

    public List<Piece> pieces = new List<Piece>();
    [Tooltip("Lumière directionnelle pilotée (créée si absente)")] public Light soleil;
    [Tooltip("Temps de fondu d'une pièce à l'autre (s)")] public float fondu = 1.5f;
    [Tooltip("Priorité des Volumes de pièce (au-dessus de Volume_Diorama)")] public float priorite = 5f;
    [Tooltip("En jeu : les murs du décor projettent leur ombre des deux côtés. Inutile avec la lumière de face, et coûteux (ombres x2) : laissé coupé")]
    public bool mursOpaques = false;
    [Tooltip("Aperçu dans l'éditeur, sans Play")] public bool apercuEditeur = true;
    [Header("Qualité automatique (borne)")]
    [Tooltip("En jeu : si l'image moyenne dépasse le seuil, coupe dans l'ordre les ombres du soleil, l'occlusion ambiante (SSAO) puis les reflets")]
    public bool qualiteAuto = true;
    [Tooltip("Aussi dans l'éditeur (plus lent que le jeu final : se déclencherait trop tôt)")] public bool qualiteAutoEditeur = false;
    [Tooltip("Temps d'image moyen au-delà duquel on allège (ms). 18 ms = environ 55 images/s")] public float seuilMs = 18f;
    [System.NonSerialized] public int niveauAllege;   // 0 = tout, 1 = sans ombres, 2 = sans SSAO, 3 = sans reflets
    float accMs; int accN; float attente = 3f;
    readonly List<ScriptableRendererFeature> ssaoCoupe = new List<ScriptableRendererFeature>();   // remis à la fin (sinon l'asset du renderer resterait modifié dans l'éditeur)
    [Tooltip("Baisse la saturation des bleus / violets (murs peints) : 0 = rien, 1 = gris")] [Range(0f, 1f)] public float bleusCalmes = 0.45f;

    float[] poids;
    readonly List<Volume> vols = new List<Volume>();
    Proto25DPlayer[] joueurs; float prochainScan, prochainControle; bool aSynchroniser = true;   // un Volume par pièce (pas dans Piece : Unity recrée la liste en entrant en Play)
    int courante = -1;
    bool pret; float prochaineRecherche;
    Color ciel, horizon, sol, fogC; float fogA, fogB;
    Color sunC; float sunI; Quaternion sunR;
    // réglages globaux d'origine (remis avant chaque enregistrement de scène, et à la désactivation)
    AmbientMode oMode; Color oSky, oEq, oGround, oFlat, oFogC; bool oFog; FogMode oFogMode; float oFogA, oFogB; bool sauve;

    void Reset() { pieces = ParDefaut(); }
    void OnValidate() { aSynchroniser = true; }   // un réglage a changé dans l'Inspector

    public static List<Piece> ParDefaut() => new List<Piece>
    {
        new Piece { nom = "Chambre (veilleuse chaude, nuit douce)", decor = "Map_N1_Chambre",
            soleil = new Color(1f, 0.88f, 0.78f), soleilForce = 2.3f, soleilHauteur = 45f, soleilCap = -40f,
            ciel = new Color(0.58f, 0.55f, 0.64f), horizon = new Color(0.52f, 0.44f, 0.5f), sol = new Color(0.24f, 0.2f, 0.3f),
            brouillard = new Color(0.3f, 0.3f, 0.48f), brouillardDebut = 3f, brouillardFin = 24f,
            exposition = 0.85f, contraste = 10f, saturation = 8f, ombres = new Color(0.42f, 0.48f, 0.75f), hautesLumieres = new Color(0.78f, 0.62f, 0.75f), temperature = 6f, halo = 0.45f },
        new Piece { nom = "Couloir de l'étage (lampes chaudes, aube qui pointe)", decor = "Map_N2_Couloir",
            soleil = new Color(1f, 0.66f, 0.62f), soleilForce = 1.2f, soleilHauteur = 40f, soleilCap = 30f,   // 17/12/2026 : 1,4 -> 1,2, expo 0,5 -> 0,25, halo 0,4 -> 0,3 (couloir trop lumineux)
            ciel = new Color(0.38f, 0.34f, 0.44f), horizon = new Color(0.26f, 0.2f, 0.26f), sol = new Color(0.18f, 0.14f, 0.18f),
            brouillard = new Color(0.26f, 0.2f, 0.3f), brouillardDebut = 3f, brouillardFin = 24f,
            exposition = 0.25f, contraste = 10f, saturation = 12f, ombres = new Color(0.45f, 0.48f, 0.72f), hautesLumieres = new Color(0.82f, 0.64f, 0.5f), temperature = 3f, halo = 0.3f },
        new Piece { nom = "Couloir du bas (aube bleue et rose)", decor = "Map_CI_CouloirInf",
            soleil = new Color(1f, 0.72f, 0.66f), soleilForce = 1.37f, soleilHauteur = 38f, soleilCap = -30f,
            ciel = new Color(0.31f, 0.36f, 0.5f), horizon = new Color(0.28f, 0.25f, 0.32f), sol = new Color(0.18f, 0.16f, 0.2f),
            brouillard = new Color(0.32f, 0.34f, 0.48f), brouillardDebut = 3f, brouillardFin = 26f,
            exposition = 0.35f, contraste = 9f, saturation = 11f, ombres = new Color(0.44f, 0.54f, 0.72f), hautesLumieres = new Color(0.82f, 0.66f, 0.6f), temperature = -3f, halo = 0.3f },
        new Piece { nom = "Cuisine (aube dorée par la fenêtre)", decor = "Map_N3_Cuisine",
            soleil = new Color(1f, 0.66f, 0.42f), soleilForce = 1.62f, soleilHauteur = 40f, soleilCap = -30f,
            ciel = new Color(0.38f, 0.38f, 0.48f), horizon = new Color(0.32f, 0.26f, 0.29f), sol = new Color(0.2f, 0.18f, 0.25f),
            brouillard = new Color(0.46f, 0.36f, 0.40f), brouillardDebut = 3f, brouillardFin = 28f,
            exposition = 0.35f, contraste = 11f, saturation = 15f, ombres = new Color(0.42f, 0.5f, 0.75f), hautesLumieres = new Color(0.85f, 0.62f, 0.48f), temperature = 5f, halo = 0.35f },
        new Piece { nom = "Salon (feu de cheminée et aube rose)", decor = "Map_SAL_Salon",
            soleil = new Color(1f, 0.6f, 0.55f), soleilForce = 1.49f, soleilHauteur = 36f, soleilCap = 35f,
            ciel = new Color(0.35f, 0.31f, 0.43f), horizon = new Color(0.31f, 0.23f, 0.24f), sol = new Color(0.2f, 0.14f, 0.17f),
            brouillard = new Color(0.36f, 0.26f, 0.34f), brouillardDebut = 3f, brouillardFin = 26f,
            exposition = 0.35f, contraste = 12f, saturation = 13f, ombres = new Color(0.48f, 0.46f, 0.72f), hautesLumieres = new Color(0.85f, 0.6f, 0.45f), temperature = 7f, halo = 0.45f },
        // 11/12/2026 : jardin de Rahman (X 59,6 → 75,5). Dehors : soleil rasant orange qui vient de la droite (JD_LUM_Couchant, x 75),
        // ciel violet (JD_LUM_Ciel_Violet), fenêtre et lanterne ambre ; plus lumineux et plus saturé que l'intérieur, brouillard rose loin.
        new Piece { nom = "Jardin (soleil rasant orange, ciel violet)", decor = "Map_JD_Jardin",
            soleil = new Color(1f, 0.74f, 0.52f), soleilForce = 1.7f, soleilHauteur = 28f, soleilCap = 45f,
            ciel = new Color(0.66f, 0.62f, 0.86f), horizon = new Color(0.66f, 0.54f, 0.54f), sol = new Color(0.36f, 0.4f, 0.3f),
            brouillard = new Color(0.72f, 0.58f, 0.66f), brouillardDebut = 6f, brouillardFin = 36f,
            exposition = 0.6f, contraste = 10f, saturation = 6f, ombres = new Color(0.5f, 0.56f, 0.78f), hautesLumieres = new Color(0.9f, 0.74f, 0.58f), temperature = 2f, halo = 0.35f },
        // 29/12/2026 : chapitre 2 (scène Proto25D_Chapitre2, chargée en plus). Même recette que la maison (soleil doux de face,
        // ambiant en dégradé, brouillard teinté, étalonnage) ; sous terre, une teinte par salle qui alterne froid et chaud.
        new Piece { nom = "Rue (aube bleue, réverbères)", decor = "Map_RT_Route",
            soleil = new Color(1f, 0.72f, 0.55f), soleilForce = 1.6f, soleilHauteur = 30f, soleilCap = 35f,
            ciel = new Color(0.5f, 0.52f, 0.72f), horizon = new Color(0.55f, 0.45f, 0.5f), sol = new Color(0.3f, 0.28f, 0.34f),
            brouillard = new Color(0.6f, 0.52f, 0.62f), brouillardDebut = 6f, brouillardFin = 40f,
            exposition = 0.45f, contraste = 10f, saturation = 8f, ombres = new Color(0.45f, 0.52f, 0.78f), hautesLumieres = new Color(0.9f, 0.7f, 0.55f), temperature = 2f, halo = 0.35f },
        new Piece { nom = "Égouts : collecteur (froid, néons cyan)", decor = "Map_EG_Collecteur",
            soleil = new Color(0.62f, 0.78f, 1f), soleilForce = 0.8f, soleilHauteur = 50f, soleilCap = -25f,
            ciel = new Color(0.3f, 0.4f, 0.55f), horizon = new Color(0.22f, 0.28f, 0.38f), sol = new Color(0.12f, 0.14f, 0.2f),
            brouillard = new Color(0.16f, 0.26f, 0.36f), brouillardDebut = 3f, brouillardFin = 22f,
            exposition = 0.5f, contraste = 12f, saturation = 14f, ombres = new Color(0.35f, 0.5f, 0.75f), hautesLumieres = new Color(0.75f, 0.85f, 0.9f), temperature = -8f, halo = 0.45f },
        new Piece { nom = "Égouts : station de pompage (sodium chaud, machines)", decor = "Map_EG_Pompage",
            soleil = new Color(1f, 0.8f, 0.55f), soleilForce = 1.0f, soleilHauteur = 45f, soleilCap = 30f,
            ciel = new Color(0.34f, 0.38f, 0.48f), horizon = new Color(0.3f, 0.27f, 0.26f), sol = new Color(0.14f, 0.14f, 0.16f),
            brouillard = new Color(0.3f, 0.28f, 0.26f), brouillardDebut = 3f, brouillardFin = 22f,
            exposition = 0.6f, contraste = 12f, saturation = 14f, ombres = new Color(0.38f, 0.5f, 0.72f), hautesLumieres = new Color(0.9f, 0.72f, 0.5f), temperature = 4f, halo = 0.4f },
        new Piece { nom = "Égouts : décharge (vert croupi, feux)", decor = "Map_EG_Decharge",
            soleil = new Color(0.85f, 0.95f, 0.65f), soleilForce = 0.95f, soleilHauteur = 40f, soleilCap = -35f,
            ciel = new Color(0.3f, 0.36f, 0.3f), horizon = new Color(0.28f, 0.26f, 0.2f), sol = new Color(0.14f, 0.13f, 0.1f),
            brouillard = new Color(0.24f, 0.3f, 0.22f), brouillardDebut = 3f, brouillardFin = 20f,
            exposition = 0.65f, contraste = 13f, saturation = 12f, ombres = new Color(0.4f, 0.52f, 0.6f), hautesLumieres = new Color(0.9f, 0.75f, 0.5f), temperature = 3f, halo = 0.4f },
        new Piece { nom = "Égouts : grande citerne (bleu profond)", decor = "Map_EG_Citerne",
            soleil = new Color(0.7f, 0.85f, 1f), soleilForce = 0.9f, soleilHauteur = 60f, soleilCap = 20f,
            ciel = new Color(0.32f, 0.45f, 0.62f), horizon = new Color(0.2f, 0.3f, 0.42f), sol = new Color(0.1f, 0.14f, 0.22f),
            brouillard = new Color(0.14f, 0.26f, 0.4f), brouillardDebut = 4f, brouillardFin = 28f,
            exposition = 0.45f, contraste = 12f, saturation = 16f, ombres = new Color(0.32f, 0.48f, 0.8f), hautesLumieres = new Color(0.7f, 0.88f, 0.95f), temperature = -10f, halo = 0.5f },
        new Piece { nom = "Égouts : repaire du rat (feux rouges, néon magenta)", decor = "Map_EG_Repaire",
            soleil = new Color(1f, 0.55f, 0.4f), soleilForce = 1.0f, soleilHauteur = 35f, soleilCap = -30f,
            ciel = new Color(0.36f, 0.24f, 0.34f), horizon = new Color(0.3f, 0.18f, 0.2f), sol = new Color(0.14f, 0.08f, 0.1f),
            brouillard = new Color(0.3f, 0.14f, 0.2f), brouillardDebut = 3f, brouillardFin = 20f,
            exposition = 0.35f, contraste = 14f, saturation = 16f, ombres = new Color(0.42f, 0.36f, 0.7f), hautesLumieres = new Color(0.95f, 0.6f, 0.42f), temperature = 8f, halo = 0.5f },
    };

    static bool Chapitre2(string decor) => decor == "Map_RT_Route" || decor.StartsWith("Map_EG_");

    // pièces ajoutées après coup aux valeurs par défaut (ex. le jardin) : ajoutées à la liste de la scène sans toucher aux réglages existants
    void CompleterPieces()
    {
        foreach (var d in ParDefaut())
        {
            int i = pieces.FindIndex(p => p.decor == d.decor);
            if (i < 0) pieces.Add(d);
            else if (Chapitre2(d.decor)) pieces[i] = d;   // chapitre 2 : réglages tenus dans ce fichier (ParDefaut), pas dans la scène Lumières
        }
    }

    // ------------------------------------------------------------------ cycle de vie
    void OnEnable()
    {
        pret = false;
#if UNITY_EDITOR
        EditorSceneManager.sceneSaving += AvantEnregistrement;
        EditorSceneManager.sceneSaved += ApresEnregistrement;
#endif
    }

    void OnDisable()
    {
#if UNITY_EDITOR
        EditorSceneManager.sceneSaving -= AvantEnregistrement;
        EditorSceneManager.sceneSaved -= ApresEnregistrement;
#endif
        Restaurer();
        foreach (var f in ssaoCoupe) if (f) f.SetActive(true);
        ssaoCoupe.Clear();
        DetruireVolumes();
        pret = false;
    }

#if UNITY_EDITOR
    void AvantEnregistrement(UnityEngine.SceneManagement.Scene s, string path) { if (!Application.isPlaying) Restaurer(); }
    void ApresEnregistrement(UnityEngine.SceneManagement.Scene s) { if (!Application.isPlaying && pret) { Sauver(); Appliquer(); } }
#endif

    bool Actif => Application.isPlaying || apercuEditeur;

    void Preparer()
    {
        if (pieces == null || pieces.Count == 0) pieces = ParDefaut();
        CompleterPieces();
        poids = new float[pieces.Count];
        DetruireVolumes();
        aSynchroniser = true;
        foreach (var p in pieces)
        {
            p.trouvee = false;
            var go = GameObject.Find(p.decor);   // scène Niveau : lien cherché au lancement (pas de lien entre scènes)
            if (go)
            {
                var rs = go.GetComponentsInChildren<Renderer>();
                if (rs.Length > 0) { p.boite = rs[0].bounds; foreach (var r in rs) p.boite.Encapsulate(r.bounds); p.trouvee = true; }
                if (Application.isPlaying && mursOpaques)
                    foreach (var r in rs) if (r.shadowCastingMode == ShadowCastingMode.On) r.shadowCastingMode = ShadowCastingMode.TwoSided;
            }
            vols.Add(CreerVolume(p));
        }
        if (!soleil)
        {
            var t = transform.parent ? transform.parent.Find("Lumieres_Soleil") : null;
            if (t) soleil = t.GetComponent<Light>();
        }
        Sauver();
        int i = PieceDe(PointDeVue());
        if (i < 0) i = 0;
        courante = i; poids[i] = 1f;
        var q = pieces[i];
        ciel = q.ciel; horizon = q.horizon; sol = q.sol; fogC = q.brouillard; fogA = q.brouillardDebut; fogB = q.brouillardFin;
        sunC = q.soleil; sunI = q.soleilForce; sunR = Direction(q);
        pret = true;
        Appliquer();
    }

    void Sauver()
    {
        if (sauve) return;
        oMode = RenderSettings.ambientMode; oSky = RenderSettings.ambientSkyColor; oEq = RenderSettings.ambientEquatorColor;
        oGround = RenderSettings.ambientGroundColor; oFlat = RenderSettings.ambientLight;
        oFog = RenderSettings.fog; oFogMode = RenderSettings.fogMode; oFogC = RenderSettings.fogColor;
        oFogA = RenderSettings.fogStartDistance; oFogB = RenderSettings.fogEndDistance;
        sauve = true;
    }

    void Restaurer()
    {
        if (!sauve) return;
        RenderSettings.ambientMode = oMode; RenderSettings.ambientSkyColor = oSky; RenderSettings.ambientEquatorColor = oEq;
        RenderSettings.ambientGroundColor = oGround; RenderSettings.ambientLight = oFlat;
        RenderSettings.fog = oFog; RenderSettings.fogMode = oFogMode; RenderSettings.fogColor = oFogC;
        RenderSettings.fogStartDistance = oFogA; RenderSettings.fogEndDistance = oFogB;
        sauve = false;
    }

    // un volume d'ambiance qui n'est pas à nous (doublon, ancien aperçu) doublerait l'exposition : murs blancs
    bool Orphelins()
    {
        foreach (var v in VolumesAmbiance())
            if (v && v.name.StartsWith("Volume_Map_") && !vols.Contains(v)) return true;
        foreach (var a in FindObjectsByType<ToyAmbiance>(FindObjectsSortMode.None))
            if (a != this && a.isActiveAndEnabled) { Debug.LogWarning("[Ambiance] deux ToyAmbiance actifs : relance le menu 10 pour retirer le doublon."); enabled = false; return false; }
        return false;
    }

    // les volumes sont « DontSave » : FindObjectsByType ne les voit pas, d'où Resources.FindObjectsOfTypeAll (objets de scène seulement)
    static List<Volume> VolumesAmbiance()
    {
        var l = new List<Volume>();
        foreach (var v in Resources.FindObjectsOfTypeAll<Volume>())
            if (v && v.gameObject.scene.IsValid() && v.name.StartsWith("Volume_Map_")) l.Add(v);
        return l;
    }

    void DetruireVolumes()
    {
        vols.Clear();
        // tous les volumes d'ambiance existants, même orphelins d'un ancien aperçu
        foreach (var v in VolumesAmbiance())
            if (v && v.name.StartsWith("Volume_Map_")) { if (Application.isPlaying) Destroy(v.gameObject); else DestroyImmediate(v.gameObject); }
    }

    // recopie les réglages de la pièce dans son profil (à chaque image : on voit tout de suite ce qu'on règle dans l'Inspector)
    void Synchro(Piece p, Volume v)
    {
        var prof = v.sharedProfile; if (!prof) return;
        if (prof.TryGet<ColorAdjustments>(out var ca)) { ca.postExposure.Override(p.exposition); ca.contrast.Override(p.contraste); ca.saturation.Override(p.saturation); }
        if (prof.TryGet<SplitToning>(out var st)) { st.shadows.Override(p.ombres); st.highlights.Override(p.hautesLumieres); }
        if (prof.TryGet<WhiteBalance>(out var wb)) wb.temperature.Override(p.temperature);
        if (prof.TryGet<Bloom>(out var bl)) { bl.intensity.Override(p.halo); bl.tint.Override(Color.Lerp(Color.white, p.hautesLumieres, 0.5f)); }
    }

    Volume CreerVolume(Piece p)
    {
        var go = new GameObject("Volume_" + p.decor);
        go.hideFlags = HideFlags.DontSave;
        go.transform.SetParent(transform, false);
        var v = go.AddComponent<Volume>();
        v.isGlobal = true; v.priority = priorite; v.weight = 0f;
        var prof = ScriptableObject.CreateInstance<VolumeProfile>();
        prof.hideFlags = HideFlags.DontSave;
        prof.name = "Ambiance_" + p.decor;
        var ca = prof.Add<ColorAdjustments>(true);
        ca.postExposure.Override(p.exposition); ca.contrast.Override(p.contraste); ca.saturation.Override(p.saturation);
        var st = prof.Add<SplitToning>(true);
        st.shadows.Override(p.ombres); st.highlights.Override(p.hautesLumieres);
        var wb = prof.Add<WhiteBalance>(true);
        wb.temperature.Override(p.temperature);
        // halo des lampes et des écrans (seuil bas mais intensité faible : doux, pas baveux)
        var bl = prof.Add<Bloom>(true);
        bl.threshold.Override(0.85f); bl.intensity.Override(p.halo); bl.scatter.Override(0.65f);
        bl.tint.Override(Color.Lerp(Color.white, p.hautesLumieres, 0.5f));
        // les murs peints en bleu saturent vite : on calme un peu les bleus et violets, sans toucher aux autres couleurs
        var cc = prof.Add<ColorCurves>(true);
        var hs = new TextureCurve(new[] { new Keyframe(0.52f, 0.5f), new Keyframe(0.64f, 0.5f - bleusCalmes * 0.5f), new Keyframe(0.72f, 0.5f - bleusCalmes * 0.4f), new Keyframe(0.82f, 0.5f) }, 0.5f, true, new Vector2(0f, 1f));
        cc.hueVsSat.Override(hs);
        v.sharedProfile = prof;
        return v;
    }

    static Quaternion Direction(Piece p)
    {
        // éclairage de diorama : la lumière principale vient du côté ouvert (caméra), en biais et d'en haut ; les murs du fond reçoivent les ombres
        return Quaternion.Euler(p.soleilHauteur, 180f + p.soleilCap, 0f);
    }

    // ------------------------------------------------------------------ pièce courante
    Vector3 PointDeVue()
    {
#if UNITY_EDITOR
        if (!Application.isPlaying && SceneView.lastActiveSceneView != null) return SceneView.lastActiveSceneView.pivot;
#endif
        if (joueurs == null || Time.unscaledTime >= prochainScan || System.Array.Exists(joueurs, j => !j))
        { joueurs = FindObjectsByType<Proto25DPlayer>(FindObjectsSortMode.None); prochainScan = Time.unscaledTime + 1f; }
        if (joueurs.Length > 0)
        {
            Vector3 m = Vector3.zero; foreach (var j in joueurs) m += j.transform.position; return m / joueurs.Length;
        }
        return Camera.main ? Camera.main.transform.position : Vector3.zero;
    }

    int PieceDe(Vector3 pos)
    {
        int best = -1; float vol = float.MaxValue;
        for (int i = 0; i < pieces.Count; i++)
        {
            var p = pieces[i]; if (!p.trouvee) continue;
            var b = p.boite; b.Expand(new Vector3(0.2f, 0.6f, 6f));    // en profondeur, le point de vue peut être devant le décor
            if (!b.Contains(pos)) continue;
            float v = b.size.x * b.size.y * b.size.z;
            if (v < vol) { vol = v; best = i; }
        }
        return best;
    }

    void Update()
    {
        if (!Actif) { if (pret) OnDisable(); return; }
        bool casse = vols.Count != pieces.Count; foreach (var v in vols) if (!v) casse = true;
        if (!casse && Time.unscaledTime >= prochainControle) { prochainControle = Time.unscaledTime + 5f; casse = Orphelins(); }
        // 29/12/2026 : une pièce d'une scène chargée après coup (chapitre 2) : on la cherche à nouveau toutes les 2 s
        if (!casse && pret && Time.unscaledTime >= prochaineRecherche)
        {
            prochaineRecherche = Time.unscaledTime + 2f;
            foreach (var pc in pieces) if (!pc.trouvee && GameObject.Find(pc.decor)) { casse = true; break; }
        }
        if (!pret || poids == null || poids.Length != pieces.Count || casse) Preparer();
        if (!pret) return;
        int i = PieceDe(PointDeVue());
        if (i >= 0) courante = i;
        float dt = Application.isPlaying ? Time.deltaTime : 1f;   // dans l'éditeur : changement immédiat
        float k = fondu <= 0f ? 1f : dt / fondu;
        for (int j = 0; j < pieces.Count; j++) poids[j] = Mathf.MoveTowards(poids[j], j == courante ? 1f : 0f, k);
        var p = pieces[courante];
        float t = Application.isPlaying ? 1f - Mathf.Exp(-4f * dt / Mathf.Max(0.05f, fondu)) : 1f;
        ciel = Color.Lerp(ciel, p.ciel, t); horizon = Color.Lerp(horizon, p.horizon, t); sol = Color.Lerp(sol, p.sol, t);
        fogC = Color.Lerp(fogC, p.brouillard, t); fogA = Mathf.Lerp(fogA, p.brouillardDebut, t); fogB = Mathf.Lerp(fogB, p.brouillardFin, t);
        sunC = Color.Lerp(sunC, p.soleil, t); sunI = Mathf.Lerp(sunI, p.soleilForce, t); sunR = Quaternion.Slerp(sunR, Direction(p), t);
        Appliquer();
        if (Application.isPlaying && qualiteAuto && (!Application.isEditor || qualiteAutoEditeur)) QualiteAuto();
    }

    void QualiteAuto()
    {
        if (niveauAllege >= 3) return;
        if (attente > 0f) { attente -= Time.unscaledDeltaTime; return; }   // laisse passer les à-coups du lancement
        accMs += Time.unscaledDeltaTime * 1000f; accN++;
        if (accN < 120) return;
        float moy = accMs / accN; accMs = 0f; accN = 0;
        if (moy <= seuilMs) return;
        niveauAllege++;
        if (niveauAllege == 1 && soleil) soleil.shadows = LightShadows.None;
        if (niveauAllege == 2)
        {
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            var list = urp ? typeof(UniversalRenderPipelineAsset).GetField("m_RendererDataList", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(urp) as ScriptableRendererData[] : null;
            if (list != null) foreach (var d in list) if (d) foreach (var f in d.rendererFeatures) if (f && f.isActive && f.GetType().Name == "ScreenSpaceAmbientOcclusion") { f.SetActive(false); ssaoCoupe.Add(f); }
        }
        if (niveauAllege == 3) foreach (var rp in FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None)) if (rp.name == "Sonde_Reflets") rp.enabled = false;
        Debug.Log($"[Ambiance] image moyenne {moy:F1} ms > {seuilMs} ms : qualité allégée (niveau {niveauAllege}).");
        attente = 2f;
    }

    void Appliquer()
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = ciel; RenderSettings.ambientEquatorColor = horizon; RenderSettings.ambientGroundColor = sol;
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = fogC;
        RenderSettings.fogStartDistance = fogA; RenderSettings.fogEndDistance = fogB;
        for (int j = 0; j < pieces.Count && j < vols.Count; j++) if (vols[j]) { if (aSynchroniser) Synchro(pieces[j], vols[j]); vols[j].weight = poids[j]; }
        aSynchroniser = false;
        if (soleil && Application.isPlaying)
        {
            soleil.color = sunC; soleil.intensity = sunI; soleil.transform.rotation = sunR;
        }
    }
}
