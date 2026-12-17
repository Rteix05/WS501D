/*
 ToyMenu : interface des menus d'OUT! (proto 2,5D), dans le même style que le HUD de la partie (ToyHud) :
 cartes nuit violette à bord lavande épais, ombre portée dure, reflet, bande d'accent ; textes cernés ;
 or, sarcelle, rouge et rose « VITE !! » ; segments colorés ; visages des jouets dans des anneaux.
 Créée toute seule au lancement de la scène du proto : rien n'est ajouté aux scènes Jeu, Niveau ou Lumières.

   • Écran titre (en entrant dans le jeu) : le décor flouté derrière, logo OUT!, Cosmo qui tourne sur son socle.
       JOUER → choix du mode (Solo, Coop à deux, OUT! versus), puis décompte 3, 2, 1, COURS !
       PARAMÈTRES (difficulté, volume, secousses, qualité), COMMENT JOUER, LES JOUETS (vitrine 3D), CRÉDITS, QUITTER.
   • Pause pendant la partie (Start, Échap ou P) : reprendre, recommencer, paramètres, aide, quitter la partie.
   • Retour à l'écran titre après 60 s sans aucune action (cahier des charges de la borne).
 Commandes : haut / bas (et gauche / droite pour changer une valeur), B1 ou Entrée pour valider, B2 ou Échap pour revenir.
 La souris marche aussi (survol et clic).
 Pas lancée quand le pilote automatique ou le banc de réglage tournent (ToyMenu.Desactive pour les scripts de test).
*/
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using K = ToyUIKit;

[DefaultExecutionOrder(200)]
public class ToyMenu : MonoBehaviour
{
    public static ToyMenu Instance { get; private set; }
    /// Pour les scripts de test : pas de menu du tout.
    public static bool Desactive;
    public static bool EnJeu => Instance && Instance.ecran == Ecran.Aucun;

    enum Ecran { Aucun, Titre, Modes, Parametres, Aide, Jouets, Credits, Pause, Confirmer, Decompte }

    static ToyPartyManager.Mode? demarrageDirect;   // « Recommencer » : la scène est rechargée puis la partie repart sans l'écran titre
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Raz() { Instance = null; demarrageDirect = null; Desactive = false; SceneManager.sceneLoaded -= Charge; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init() { SceneManager.sceneLoaded -= Charge; SceneManager.sceneLoaded += Charge; Creer(); }
    static void Charge(Scene s, LoadSceneMode m) => Creer();
    static void Creer()
    {
        if (Instance || Desactive) return;
        bool proto = FindFirstObjectByType<Proto25DSceneLoader>(FindObjectsInactive.Include) || FindFirstObjectByType<ToyPartyManager>(FindObjectsInactive.Include);
        if (!proto) return;
        new GameObject("Interface_Menus").AddComponent<ToyMenu>();
    }

    // ------------------------------------------------------------------ couleurs du HUD (ToyHud)
    static readonly Color Panel = new Color(.13f, .11f, .24f, .93f), Edge = new Color(.38f, .33f, .6f, 1f), Gold = new Color(1f, .8f, .2f),
        Teal = new Color(.1f, .75f, .65f), Red = new Color(1f, .3f, .38f), Dim = new Color(.28f, .26f, .4f), Lav = new Color(.82f, .78f, 1f),
        Ink = new Color(.06f, .04f, .14f, 1f), Pink = new Color(1f, .3f, .62f);
    static readonly Color[] PlayerCol = { new Color(.95f, .26f, .28f), new Color(.25f, .5f, 1f), new Color(1f, .55f, .1f), new Color(.2f, .78f, .4f) };
    static Color A(Color c, float a) => new Color(c.r, c.g, c.b, a);

    // ------------------------------------------------------------------ éléments de menu
    class Carte { public RectTransform rt; public Image ombre, bord, fond, reflet, accent; }
    class Item
    {
        public RectTransform rt; public CanvasGroup cg; public Image zone; public Carte carte;
        public Color bordOff = Edge, bordOn = Gold, fondOff = Panel, fondOn = Panel;
        public readonly List<(Graphic g, Color off, Color on)> teintes = new List<(Graphic, Color, Color)>();
        public TextMeshProUGUI numero, valeurTxt; public Func<string> valeur;
        public Image[] pips; public Func<int> pipsVal; public Color[] pipsCouleurs;
        public Action valider; public Action<int> changer; public float s;   // s : sélection animée (0 → 1)
        public float decalage = 12f, lever, largeurBarre; public Vector2 base0; public string info;
    }
    class Liste { public readonly List<Item> items = new List<Item>(); public int sel; public bool horizontal; public RectTransform barre; public CanvasGroup barreCg; public Image barreCle; }
    class Page { public RectTransform rt; public CanvasGroup cg; public Liste liste; public Action retour; public Action ouverte; public TextMeshProUGUI info; public float ouvertA; }

    Ecran ecran = Ecran.Titre, avantSousMenu = Ecran.Titre;
    readonly Dictionary<Ecran, Page> pages = new Dictionary<Ecran, Page>();
    Canvas canvas; RectTransform racine; CanvasGroup fondTitre, fondPause, voile;
    TextMeshProUGUI decompte, descDifficulte, noteDifficulte, puceDifficulte, confirmerTxt; Image anneauDecompte;
    readonly TextMeshProUGUI[] statsVal = new TextMeshProUGUI[4];
    RectTransform logo, logoOmbre, cleFond, autocollant; Image haloLogo, haloCosmo; RawImage vueTitre;
    readonly List<(RectTransform rt, Image im, float vitesse, float phase)> poussieres = new List<(RectTransform, Image, float, float)>();
    Action confirmerOui; Ecran confirmerRetour;
    float inactif, debutPartie, tempsPause; bool pret;
    ToyPartyManager.Mode modeEnCours = ToyPartyManager.Mode.Solo;
    readonly Dictionary<Proto25DPlayer, bool> controleAvantPause = new Dictionary<Proto25DPlayer, bool>();
    Volume flou;

    void Awake() { Instance = this; }
    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        Time.timeScale = 1f; ToyPartyManager.MasquerHud = false;
        if (studio) Destroy(studio); if (rtJouet) rtJouet.Release();
        if (flou && flou.sharedProfile) Destroy(flou.sharedProfile);
    }

    IEnumerator Start()
    {
        // on attend que les 3 scènes soient là (le chargeur de scènes réveille le jeu)
        while (Proto25DPlayer.All.Count == 0 || !ToyPartyManager.Instance) yield return null;
        if (Desactive || Proto25DAutopilot.Active || PlayerPrefs.GetInt("Proto25D_Autopilot", 0) == 1 || FindFirstObjectByType<ToyTuningBench>()
            || FindFirstObjectByType<ToyScreens>())   // écrans de Rafael (titre, persos, démo, scores) présents : pas de 2e écran titre par-dessus
        { Destroy(gameObject); yield break; }
        ToyGameSettings.Charger();
        yield return null;                                         // la caméra et l'ambiance ont fait leur Start
        ToyGameSettings.AppliquerConfort();
        Construire();
        pret = true;
        if (demarrageDirect.HasValue) { var m = demarrageDirect.Value; demarrageDirect = null; Lancer(m, true); }
        else Ouvrir(Ecran.Titre, true);
    }

    // ================================================================== construction
    const float H = 60f;                                  // hauteur d'une ligne de menu
    static Vector2 HG => new Vector2(0, 1);               // ancre en haut à gauche (positions en pixels de référence 1920 × 1080)

    void Construire()
    {
        if (!EventSystem.current)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule)); es.transform.SetParent(transform);
            // la borne n'a pas les axes par défaut (Horizontal, Submit…) : on donne ceux qui existent (la navigation reste gérée ici)
            var mi = es.GetComponent<StandaloneInputModule>();
            mi.horizontalAxis = "P1_Horizontal"; mi.verticalAxis = "P1_Vertical"; mi.submitButton = "P1_B4"; mi.cancelButton = "P1_B5";
        }
        CreerFlou();
        canvas = new GameObject("Canvas_Menus", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)).GetComponent<Canvas>();
        canvas.transform.SetParent(transform, false);
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 50;
        var sc = canvas.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 1f;   // toujours 1080 de haut (borne 16:9)
        racine = (RectTransform)canvas.transform;

        // fond du titre : le décor flouté, assombri à gauche (colonne de lecture) et en bas, poussières de lumière
        fondTitre = Groupe("Fond_Titre");
        K.Fond(fondTitre.transform, "Teinte", null, new Color(0.05f, 0.03f, 0.12f, 0.3f));
        var g = K.Fond(fondTitre.transform, "Colonne", K.Degrade("ColonneHud", new Color(0.06f, 0.05f, 0.13f, 0.93f), new Color(0.07f, 0.05f, 0.15f, 0f), false), Color.white);
        g.rectTransform.anchorMax = new Vector2(0.6f, 1f);
        K.Fond(fondTitre.transform, "Bas", K.Degrade("BasV", new Color(0, 0, 0, 0.65f), new Color(0, 0, 0, 0f), true), Color.white).rectTransform.anchorMax = new Vector2(1, 0.28f);
        cleFond = K.Img(fondTitre.transform, "Cle_Fond", K.Cle, A(Lav, 0.04f), new Vector2(1, 0.5f), new Vector2(-470, -20), new Vector2(1100, 1100)).rectTransform;
        for (int i = 0; i < 40; i++)
        {
            var d = K.Img(fondTitre.transform, "Poussiere", K.Halo, new Color(1f, 0.9f, 0.6f, 0.5f), Vector2.zero, Vector2.zero, Vector2.one * UnityEngine.Random.Range(6f, 22f));
            d.rectTransform.anchoredPosition = new Vector2(UnityEngine.Random.Range(0f, 1920f), UnityEngine.Random.Range(0f, 1080f));
            poussieres.Add((d.rectTransform, d, UnityEngine.Random.Range(10f, 36f), UnityEngine.Random.Range(0f, 10f)));
        }
        fondPause = Groupe("Fond_Pause");
        K.Fond(fondPause.transform, "Voile", null, new Color(0.05f, 0.03f, 0.12f, 0.4f));
        K.Fond(fondPause.transform, "Colonne", K.Degrade("ColonneHud", Color.white, Color.white, false), Color.white).rectTransform.anchorMax = new Vector2(0.6f, 1f);

        ConstruireTitre(); ConstruireModes(); ConstruireParametres(); ConstruireAide(); ConstruireJouets(); ConstruireCredits(); ConstruirePause(); ConstruireConfirmer();

        foreach (var pg in pages.Values) pg.rt.gameObject.SetActive(false);
        anneauDecompte = K.Img(racine, "Anneau_Decompte", K.Anneau, Gold, new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(520, 520));
        anneauDecompte.gameObject.SetActive(false);
        decompte = K.Texte(racine, "Decompte", "", K.Titre, 360, Gold, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(1400, 420));
        Cerne(decompte, 0.24f);
        decompte.gameObject.SetActive(false);

        voile = Groupe("Voile_Transition"); K.Fond(voile.transform, "Noir", null, Color.black); voile.alpha = 0f;
        CreerStudio();
    }

    /// Flou du décor derrière les menus (profondeur de champ + vignette), poids animé : rien n'est touché dans les volumes des scènes.
    void CreerFlou()
    {
        var go = new GameObject("Volume_Menus"); go.transform.SetParent(transform, false);
        flou = go.AddComponent<Volume>(); flou.isGlobal = true; flou.priority = 1000f; flou.weight = 0f;
        var prof = ScriptableObject.CreateInstance<VolumeProfile>(); flou.sharedProfile = prof;
        var d = prof.Add<DepthOfField>(true);
        d.mode.Override(DepthOfFieldMode.Gaussian); d.gaussianStart.Override(0.05f); d.gaussianEnd.Override(0.7f);
        d.gaussianMaxRadius.Override(1.5f); d.highQualitySampling.Override(true);
        var v = prof.Add<Vignette>(true); v.intensity.Override(0.36f); v.smoothness.Override(0.6f); v.color.Override(new Color(0.03f, 0.01f, 0.08f));
    }

    CanvasGroup Groupe(string nom)
    {
        var rt = K.Plein(racine, nom); var cg = rt.gameObject.AddComponent<CanvasGroup>(); cg.alpha = 0f; cg.blocksRaycasts = false; return cg;
    }
    Page NouvellePage(Ecran e, Action retour)
    {
        var rt = K.Plein(racine, "Ecran_" + e); var cg = rt.gameObject.AddComponent<CanvasGroup>(); cg.alpha = 0f;
        var p = new Page { rt = rt, cg = cg, retour = retour, liste = new Liste() }; pages[e] = p; return p;   // reste active le temps de la construction (mesure des textes)
    }
    /// Texte cerné comme ceux du HUD : contour sombre épais + ombre dure décalée.
    static void Cerne(TextMeshProUGUI t, float epaisseur, bool ombre = true)
    {
        t.fontMaterial.EnableKeyword(ShaderUtilities.Keyword_Outline);
        t.outlineWidth = epaisseur; t.outlineColor = Ink;
        if (!ombre) return;
        t.fontMaterial.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        t.fontMaterial.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0, 0, 0, 0.5f));
        t.fontMaterial.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.55f); t.fontMaterial.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.85f);
        t.fontMaterial.SetFloat(ShaderUtilities.ID_UnderlayDilate, epaisseur * 2.2f);
        t.fontMaterial.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0f);
    }
    static void Etirer(Graphic g, float gauche, float bas, float droite, float haut)
    {
        var r = g.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(gauche, bas); r.offsetMax = new Vector2(droite, haut);
    }
    static TextMeshProUGUI Gauche(Transform parent, string nom, string s, TMP_FontAsset police, float taille, Color c, Vector2 pos, float largeur, float hauteur)
    {
        var t = K.Texte(parent, nom, s, police, taille, c, TextAlignmentOptions.TopLeft, HG, pos, new Vector2(largeur, hauteur));
        t.rectTransform.pivot = new Vector2(0, 1); t.rectTransform.anchoredPosition = pos; return t;
    }
    static Image Arrondi(Transform parent, string nom, Color c, float rayon)
    {
        var im = K.Img(parent, nom, K.Arrondi, c, Vector2.zero, Vector2.zero, Vector2.zero, true);
        im.pixelsPerUnitMultiplier = 48f / Mathf.Max(1f, rayon); return im;
    }

    /// Carte façon bande dessinée du HUD : ombre portée dure, bord lavande épais, fond nuit, reflet, bande d'accent.
    Carte NouvelleCarte(Transform parent, string nom, Vector2 ancre, Vector2 pivot, Vector2 pos, Vector2 taille, Color accent, float rayon = 30f, float bordure = 4f)
    {
        var c = new Carte { rt = K.Boite(parent, nom, ancre, ancre, pos, taille, pivot) };
        c.ombre = Arrondi(c.rt, "Ombre", new Color(0, 0, 0, .38f), rayon); Etirer(c.ombre, 5, -8, 5, -8);
        c.bord = Arrondi(c.rt, "Bord", Edge, rayon); Etirer(c.bord, 0, 0, 0, 0);
        c.fond = Arrondi(c.rt, "Fond", Panel, rayon - bordure); Etirer(c.fond, bordure, bordure, -bordure, -bordure);
        c.reflet = Arrondi(c.rt, "Reflet", new Color(1, 1, 1, .07f), rayon * .8f); Etirer(c.reflet, 5, 0, -5, -5);
        c.reflet.rectTransform.anchorMin = new Vector2(0, 1); c.reflet.rectTransform.offsetMin = new Vector2(5, -Mathf.Min(taille.y * 0.42f, 64f));
        if (accent.a > 0f)
        {
            c.accent = Arrondi(c.rt, "Accent", accent, 2.5f); Etirer(c.accent, rayon, 0, -rayon, -6);
            c.accent.rectTransform.anchorMin = new Vector2(0, 1); c.accent.rectTransform.offsetMin = new Vector2(rayon, -11);
        }
        return c;
    }
    /// Pastille sarcelle comme « NIVEAU 1 » du HUD.
    RectTransform Etiquette(Transform parent, string s, Vector2 pos, Color fond, Color texte, float taille = 18f)
    {
        var t = K.Texte(parent, "Txt", s, K.Corps, taille, texte, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero, new Vector2(600, 34));
        t.characterSpacing = 4;
        float w = t.GetPreferredValues(s).x + 34f, h = taille + 18f;
        var rt = K.Boite(parent, "Etiquette", HG, HG, pos, new Vector2(w, h), new Vector2(0, 1));
        var f = Arrondi(rt, "Fond", fond, h * 0.5f); Etirer(f, 0, 0, 0, 0);
        t.rectTransform.SetParent(rt, false); t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        t.rectTransform.anchoredPosition = new Vector2(0, 1); t.rectTransform.sizeDelta = new Vector2(w, h);
        return rt;
    }
    void Kicker(Transform parent, string s, Vector2 pos) => Etiquette(parent, s, pos, Teal, new Color(.05f, .12f, .15f));
    /// Autocollant rose bordé de blanc, penché, comme « VITE !! ».
    RectTransform Autocollant(Transform parent, string s, Vector2 pos, float angle, float taille = 44f)
    {
        var t = K.Texte(parent, "Txt", s, K.Titre, taille, Color.white, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero, new Vector2(900, 80));
        float w = t.GetPreferredValues(s).x + 60f, h = taille * 1.45f;
        var rt = K.Boite(parent, "Autocollant", HG, HG, pos, new Vector2(w, h), new Vector2(0.5f, 0.5f)); rt.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
        var o = Arrondi(rt, "Ombre", new Color(0, 0, 0, .4f), h * 0.5f); Etirer(o, 4, -7, 4, -7);
        var b = Arrondi(rt, "Bord", Color.white, h * 0.5f); Etirer(b, 0, 0, 0, 0);
        var f = Arrondi(rt, "Fond", Pink, h * 0.5f - 5f); Etirer(f, 5, 5, -5, -5);
        t.rectTransform.SetParent(rt, false); t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        t.rectTransform.anchoredPosition = new Vector2(0, 2); t.rectTransform.sizeDelta = new Vector2(w, h);
        Cerne(t, 0.22f, false);
        rt.localRotation = Quaternion.Euler(0, 0, angle);
        return rt;
    }
    TextMeshProUGUI GrandTitre(Transform parent, string s, Vector2 pos, float taille = 120)
    {
        var t = Gauche(parent, "Titre", s, K.Titre, taille, Color.white, pos, 1500, taille * 1.15f);
        Cerne(t, 0.2f); return t;
    }
    TextMeshProUGUI Info(Page p, Vector2 pos, float largeur = 620)
    {
        p.info = Gauche(p.rt, "Info", "", K.Corps, 21, A(Lav, 0.8f), pos, largeur, 60); p.info.characterSpacing = 1; return p.info;
    }

    /// Visage rond d'un jouet (Resources/UI/Head_0..3 : Clic, Kwak, Cosmo, Banane) dans l'anneau de sa couleur, comme dans le HUD.
    static readonly Texture2D[] tetes = new Texture2D[4];
    RectTransform Visage(Transform parent, int perso, Vector2 ancre, Vector2 pos, float taille)
    {
        var rt = K.Boite(parent, "Visage", ancre, ancre, pos, new Vector2(taille, taille));
        var o = K.Img(rt, "Ombre", K.RondPlein, new Color(0, 0, 0, .38f), new Vector2(0.5f, 0.5f), new Vector2(4, -7), new Vector2(taille, taille));
        K.Img(rt, "Anneau", K.RondPlein, PlayerCol[perso], new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(taille, taille));
        float b = Mathf.Max(4f, taille * .09f);
        var masque = K.Img(rt, "Masque", K.RondPlein, new Color(.14f, .12f, .26f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(taille - 2 * b, taille - 2 * b));
        masque.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        if (!tetes[perso]) tetes[perso] = Resources.Load<Texture2D>("UI/Head_" + perso);
        if (tetes[perso])
        {
            var img = new GameObject("Tete", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            img.rectTransform.SetParent(masque.transform, false); Etirer(img, 0, 0, 0, 0); img.texture = tetes[perso]; img.raycastTarget = false;
            float ar = tetes[perso].width / (float)tetes[perso].height;     // recadrage carré (comme ScaleAndCrop)
            img.uvRect = ar > 1f ? new Rect((1f - 1f / ar) * 0.5f, 0, 1f / ar, 1) : new Rect(0, (1f - ar) * 0.5f, 1, ar);
        }
        return rt;
    }

    /// Barre d'aide en bas : touches en pastilles du HUD (« B1 VALIDER »…).
    float aideX = 110, aideY = 52;   // position de la barre d'aide (en bas à gauche, sauf la boîte de confirmation)
    void Aide(Transform parent, params (string touche, string action)[] aides)
    {
        float x = aideX;
        foreach (var (touche, action) in aides)
        {
            var tt = K.Texte(parent, "Touche", touche, K.Corps, 17, Color.white, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero, new Vector2(400, 38));
            float w = Mathf.Max(44f, tt.GetPreferredValues(touche).x + 28f);
            var chip = K.Boite(parent, "Pastille", Vector2.zero, Vector2.zero, new Vector2(x + w * 0.5f, aideY), new Vector2(w, 38));
            var o = Arrondi(chip, "Ombre", new Color(0, 0, 0, .38f), 19); Etirer(o, 3, -5, 3, -5);
            var b = Arrondi(chip, "Bord", Edge, 19); Etirer(b, 0, 0, 0, 0);
            var f = Arrondi(chip, "Fond", Panel, 16); Etirer(f, 3, 3, -3, -3);
            tt.rectTransform.SetParent(chip, false); tt.rectTransform.anchorMin = tt.rectTransform.anchorMax = new Vector2(0.5f, 0.5f); tt.rectTransform.anchoredPosition = new Vector2(0, 1); tt.rectTransform.sizeDelta = new Vector2(w, 38);
            var ta = K.Texte(parent, "Action", action, K.Corps, 17, Lav, TextAlignmentOptions.MidlineLeft, Vector2.zero, Vector2.zero, new Vector2(400, 34));
            ta.characterSpacing = 3; Cerne(ta, 0.18f, false);
            float wa = ta.GetPreferredValues(action).x + 8f;
            ta.rectTransform.sizeDelta = new Vector2(wa, 34); ta.rectTransform.anchoredPosition = new Vector2(x + w + 12 + wa * 0.5f, aideY);
            x += w + 12 + wa + 36;
        }
    }
    static readonly (string, string)[] AideNav = { ("HAUT / BAS", "CHOISIR"), ("B1", "VALIDER"), ("B2", "RETOUR") };
    static readonly (string, string)[] AideRetour = { ("B1 / B2", "RETOUR") };

    // ---- boutons en liste verticale : une pilule dorée (bord encre, ombre dure) glisse d'un choix à l'autre
    void Barre(Page p)
    {
        if (p.liste.barre) return;
        var rt = K.Boite(p.rt, "Selection", HG, HG, Vector2.zero, new Vector2(100, H), new Vector2(0, 1));
        p.liste.barreCg = rt.gameObject.AddComponent<CanvasGroup>(); p.liste.barreCg.blocksRaycasts = false;
        var o = Arrondi(rt, "Ombre", new Color(0, 0, 0, .4f), H * .5f); Etirer(o, 4, -7, 4, -7);
        var b = Arrondi(rt, "Bord", Ink, H * .5f); Etirer(b, 0, 0, 0, 0);
        var f = Arrondi(rt, "Fond", Gold, H * .5f - 4f); Etirer(f, 4, 4, -4, -4);
        var r = Arrondi(rt, "Reflet", new Color(1, 1, 1, .35f), 3f); Etirer(r, 26, 0, -26, -10); r.rectTransform.anchorMin = new Vector2(0, 1); r.rectTransform.offsetMin = new Vector2(26, -15);
        p.liste.barreCle = K.Img(rt, "Cle", K.Cle, Ink, new Vector2(0, 0.5f), new Vector2(38, 0), new Vector2(32, 32));
        p.liste.barre = rt;
    }
    Item Bouton(Page p, string label, Vector2 pos, float largeur, Action valider, string info = null, bool numero = true)
    {
        Barre(p);
        var it = new Item { valider = valider, info = info };
        it.rt = K.Boite(p.rt, "Bouton_" + label, HG, HG, pos, new Vector2(largeur, H), new Vector2(0, 1)); it.base0 = pos;
        it.cg = it.rt.gameObject.AddComponent<CanvasGroup>();
        it.zone = it.rt.gameObject.AddComponent<Image>(); it.zone.color = Color.clear;   // zone de clic
        if (numero)
        {
            it.numero = K.Texte(it.rt, "Numero", (p.liste.items.Count + 1).ToString("00"), K.Corps, 16, Lav, TextAlignmentOptions.Center, new Vector2(0, 0.5f), new Vector2(38, 0), new Vector2(50, 30));
            it.numero.characterSpacing = 2;
            it.teintes.Add((it.numero, A(Lav, 0.55f), A(Lav, 0f)));
        }
        var t = K.Texte(it.rt, "Txt", label, K.Corps, 30, Color.white, TextAlignmentOptions.MidlineLeft, new Vector2(0, 0.5f), new Vector2(72 + (largeur - 80) * 0.5f, 2), new Vector2(largeur - 80, H));
        t.characterSpacing = 2; t.enableWordWrapping = false; Cerne(t, 0.2f, false);
        it.teintes.Add((t, Color.white, Ink));
        it.largeurBarre = Mathf.Min(largeur, 72 + t.GetPreferredValues(label).x + 40);
        Souris(it, p.liste);
        p.liste.items.Add(it); return it;
    }
    Item Reglage(Page p, string label, Vector2 pos, float largeur, Func<string> valeur, Action<int> changer, int nbPips = 0, Func<int> pipsVal = null, Color[] couleurs = null)
    {
        var it = Bouton(p, label, pos, largeur, null, null, false);
        it.valeur = valeur; it.changer = changer; it.decalage = 0f; it.largeurBarre = largeur;
        var droite = new Vector2(1, 0.5f);
        var fg = K.Img(it.rt, "Gauche", K.Fleche, Gold, droite, new Vector2(-396, 0), new Vector2(22, 22)); fg.rectTransform.localRotation = Quaternion.Euler(0, 0, 180);
        var fd = K.Img(it.rt, "Droite", K.Fleche, Gold, droite, new Vector2(-36, 0), new Vector2(22, 22));
        it.valeurTxt = K.Texte(it.rt, "Valeur", valeur(), K.Corps, 26, Gold, TextAlignmentOptions.Center, droite, new Vector2(-216, nbPips > 0 ? 8 : 1), new Vector2(300, 40));
        it.valeurTxt.enableWordWrapping = false; it.valeurTxt.characterSpacing = 2; Cerne(it.valeurTxt, 0.2f, false);
        it.teintes.Add((it.valeurTxt, Gold, Ink)); it.teintes.Add((fg, Gold, Ink)); it.teintes.Add((fd, Gold, Ink));
        if (nbPips > 0)
        {
            it.pips = new Image[nbPips]; it.pipsVal = pipsVal; it.pipsCouleurs = couleurs;
            float w = Mathf.Min(44f, 250f / nbPips - 5f), tot = nbPips * (w + 5f) - 5f;
            for (int i = 0; i < nbPips; i++)
            {
                it.pips[i] = K.Img(it.rt, "Segment", K.Arrondi, Gold, droite, new Vector2(-216 - tot * 0.5f + w * 0.5f + i * (w + 5f), -16), new Vector2(w, 8), true);
                it.pips[i].pixelsPerUnitMultiplier = 48f / 4f;
            }
        }
        Clic(fg.gameObject, () => { Choisir(p.liste, it); it.changer(-1); K.Jouer(K.Son.Changer); MajTextes(); });
        Clic(fd.gameObject, () => { Choisir(p.liste, it); it.changer(+1); K.Jouer(K.Son.Changer); MajTextes(); });
        return it;
    }
    /// Carte cliquable (listes horizontales) : le bord passe du lavande à l'or quand elle est choisie.
    Item CarteItem(Page p, string nom, Vector2 pos, Vector2 taille, Action valider, Color accent, float rayon = 34f)
    {
        var it = new Item { valider = valider, decalage = 0f, bordOn = accent.a > 0 ? accent : Gold };
        it.carte = NouvelleCarte(p.rt, nom, HG, new Vector2(0, 1), pos, taille, accent, rayon);
        it.rt = it.carte.rt; it.base0 = pos;
        it.cg = it.rt.gameObject.AddComponent<CanvasGroup>();
        it.zone = it.carte.fond;
        Souris(it, p.liste); p.liste.items.Add(it); return it;
    }

    // ---- souris
    class Survol : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        public Action entre, clic;
        public void OnPointerEnter(PointerEventData e) => entre?.Invoke();
        public void OnPointerClick(PointerEventData e) => clic?.Invoke();
    }
    void Souris(Item it, Liste l)
    {
        it.zone.raycastTarget = true;
        var s = it.zone.gameObject.AddComponent<Survol>();
        s.entre = () => { if (l.items[l.sel] != it) { Choisir(l, it); K.Jouer(K.Son.Deplacer); } };
        s.clic = () => { Valider(it); MajTextes(); };
    }
    void Clic(GameObject go, Action a)
    {
        var g = go.GetComponent<Graphic>(); if (g) g.raycastTarget = true;
        go.AddComponent<Survol>().clic = a;
    }
    static void Choisir(Liste l, Item it) { int i = l.items.IndexOf(it); if (i >= 0) l.sel = i; }
    void Valider(Item it)
    {
        if (it.valider != null) { K.Jouer(K.Son.Valider); it.valider(); }
        else if (it.changer != null) { K.Jouer(K.Son.Changer); it.changer(+1); }
    }

    // ================================================================== écrans
    void ConstruireTitre()
    {
        var p = NouvellePage(Ecran.Titre, () => Confirmer("Quitter OUT! ?", Quitter, Ecran.Titre));
        // Cosmo sur son socle, à droite (vue 3D de la vitrine)
        haloCosmo = K.Img(p.rt, "Halo_Cosmo", K.Halo, new Color(1f, 0.75f, 0.25f, 0.3f), new Vector2(1, 0.5f), new Vector2(-480, -80), new Vector2(900, 900));
        vueTitre = VueStudio(p.rt, new Vector2(1, 0.5f), new Vector2(-480, -70), 740);
        // logo : OUT! doré cerné, double rose décalé, autocollant « la nuit du grand tri »
        haloLogo = K.Img(p.rt, "Halo_Logo", K.Halo, new Color(1f, 0.78f, 0.2f, 0.2f), HG, new Vector2(400, -250), new Vector2(900, 700));
        var ombre = Gauche(p.rt, "Logo_Ombre", "OUT!", K.Titre, 270, Pink, new Vector2(130, -84), 900, 300);
        Cerne(ombre, 0.22f, false); logoOmbre = ombre.rectTransform;
        var lt = Gauche(p.rt, "Logo", "OUT!", K.Titre, 270, Gold, new Vector2(116, -72), 900, 300);
        Cerne(lt, 0.22f, false); logo = lt.rectTransform;
        autocollant = Autocollant(p.rt, "LA NUIT DU GRAND TRI", new Vector2(420, -370), -5f, 34f);
        Gauche(p.rt, "Accroche", "Un jouet oublié. Une nuit pour sortir de la maison.\nCours avant l'aube.", K.Corps, 22, Lav, new Vector2(124, -440), 700, 80).lineSpacing = 8;
        float y = -548; const float pas = 62, L = 520;
        Bouton(p, "JOUER", new Vector2(110, y), L, () => Ouvrir(Ecran.Modes), "Seul, à deux ou en duel : choisis ton mode."); y -= pas;
        Bouton(p, "PARAMÈTRES", new Vector2(110, y), L, () => SousMenu(Ecran.Parametres), "Difficulté, volume, secousses, qualité."); y -= pas;
        Bouton(p, "COMMENT JOUER", new Vector2(110, y), L, () => SousMenu(Ecran.Aide), "Les commandes et le but du jeu."); y -= pas;
        Bouton(p, "LES JOUETS", new Vector2(110, y), L, () => SousMenu(Ecran.Jouets), "Fais connaissance avec la bande."); y -= pas;
        Bouton(p, "CRÉDITS", new Vector2(110, y), L, () => SousMenu(Ecran.Credits), "L'équipe derrière OUT!"); y -= pas;
        Bouton(p, "QUITTER", new Vector2(110, y), L, () => Confirmer("Quitter OUT! ?", Quitter, Ecran.Titre), "Retour à la borne.");
        Info(p, new Vector2(124, y - 76));
        // difficulté en haut à droite : petite carte du HUD avec pastille sarcelle
        var chip = NouvelleCarte(p.rt, "Difficulte", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -24), new Vector2(380, 76), Teal, 30f);
        Etiquette(chip.rt, "DIFFICULTÉ", new Vector2(22, -21), Teal, new Color(.05f, .12f, .15f), 15f);
        puceDifficulte = K.Texte(chip.rt, "Txt", "", K.Titre, 44, Color.white, TextAlignmentOptions.MidlineRight, new Vector2(1, 0.5f), new Vector2(-24 - 100, 0), new Vector2(200, 60));
        Cerne(puceDifficulte, 0.2f, false);
        Aide(p.rt, AideNav);
    }

    void ConstruireModes()
    {
        var p = NouvellePage(Ecran.Modes, () => Ouvrir(Ecran.Titre));
        p.liste.horizontal = true;
        Kicker(p.rt, "JOUER", new Vector2(120, -86));
        GrandTitre(p.rt, "CHOISIS TON MODE", new Vector2(112, -130));
        var modes = new (string nom, string joueurs, string texte, ToyPartyManager.Mode m, Color accent)[]
        {
            ("SOLO", "1 JOUEUR", "Traverse la maison avant l'aube. Tu tombes ? Le fil de remontage te ramène… contre une vie.", ToyPartyManager.Mode.Solo, Gold),
            ("COOP", "2 JOUEURS", "À deux, on s'entraide : un jouet K.O. revient par le fil derrière celui de tête.", ToyPartyManager.Mode.Coop, Teal),
            ("OUT!", "2 JOUEURS · VERSUS", "La caméra suit le premier. Celui qui sort de l'écran est OUT! Le dernier en jeu gagne.", ToyPartyManager.Mode.OutVersus, Red),
        };
        for (int i = 0; i < modes.Length; i++)
        {
            var md = modes[i]; var m = md.m;
            var it = CarteItem(p, "Carte_" + md.nom, new Vector2(120 + i * 520, -330), new Vector2(480, 540), () => Lancer(m, false), md.accent, 40f);
            it.lever = 16f;
            var haut = new Vector2(0.5f, 1);
            var halo = K.Img(it.rt, "Halo", K.Halo, md.accent, haut, new Vector2(0, -140), new Vector2(340, 340));
            it.teintes.Add((halo, A(md.accent, 0f), A(md.accent, 0.4f)));
            // les visages des jouets (Cosmo pour l'instant, comme dans le HUD) ; J1 et J2 dans le mode à deux
            if (md.m == ToyPartyManager.Mode.Solo) Visage(it.rt, 2, haut, new Vector2(0, -140), 170);
            else
            {
                Visage(it.rt, 2, haut, new Vector2(-72, -140), 150);
                Visage(it.rt, 2, haut, new Vector2(72, -140), 150);
                if (md.m == ToyPartyManager.Mode.OutVersus) Autocollant(it.rt, "VS", new Vector2(240, -150), -8f, 40f);
            }
            var nom = K.Texte(it.rt, "Nom", md.nom, K.Titre, 104, Color.white, TextAlignmentOptions.Center, haut, new Vector2(0, -290), new Vector2(440, 115));
            Cerne(nom, 0.2f);
            var tag = Etiquette(it.rt, md.joueurs, new Vector2(0, -350), md.accent, Ink, 16f);
            tag.anchorMin = tag.anchorMax = haut; tag.pivot = new Vector2(0.5f, 1); tag.anchoredPosition = new Vector2(0, -350);
            var tx = K.Texte(it.rt, "Texte", md.texte, K.Corps, 20, Lav, TextAlignmentOptions.Top, haut, new Vector2(0, -460), new Vector2(400, 130));
            tx.lineSpacing = 6;
            it.teintes.Add((nom, Color.white, Gold)); it.teintes.Add((tx, A(Lav, 0.7f), Lav));
        }
        noteDifficulte = Gauche(p.rt, "Difficulte", "", K.Corps, 20, Lav, new Vector2(124, -905), 1500, 34);
        noteDifficulte.characterSpacing = 2; Cerne(noteDifficulte, 0.15f, false);
        Aide(p.rt, ("GAUCHE / DROITE", "CHOISIR"), ("B1", "C'EST PARTI"), ("B2", "RETOUR"));
    }

    void ConstruireParametres()
    {
        var p = NouvellePage(Ecran.Parametres, () => Ouvrir(avantSousMenu));
        Kicker(p.rt, "PARAMÈTRES", new Vector2(120, -86));
        GrandTitre(p.rt, "OPTIONS", new Vector2(112, -130));
        var panneau = NouvelleCarte(p.rt, "Panneau", HG, HG, new Vector2(90, -316), new Vector2(1180, 560), Gold, 40f);
        panneau.rt.SetAsFirstSibling();
        float y = -360; const float pas = 86, L = 1100;
        var diffCouleurs = new[] { Teal, Gold, new Color(1f, .55f, .1f), Red };
        Reglage(p, "DIFFICULTÉ", new Vector2(130, y), L, () => ToyGameSettings.De(ToyGameSettings.difficulte).nom.ToUpper(),
            d => { ToyGameSettings.difficulte = (ToyGameSettings.Difficulte)(((int)ToyGameSettings.difficulte + d + 4) % 4); ToyGameSettings.Sauver(); },
            4, () => (int)ToyGameSettings.difficulte + 1, diffCouleurs); y -= 64;
        descDifficulte = Gauche(p.rt, "Description", "", K.Corps, 20, Lav, new Vector2(200, y), 900, 50); y -= 72;
        var volCouleurs = new Color[10]; for (int i = 0; i < 10; i++) volCouleurs[i] = Color.Lerp(Teal, Gold, i / 9f);
        Reglage(p, "VOLUME", new Vector2(130, y), L, () => ToyGameSettings.volume + " %",
            d => { ToyGameSettings.volume = Mathf.Clamp(ToyGameSettings.volume + d * 10, 0, 100); ToyGameSettings.Sauver(); ToyGameSettings.AppliquerConfort(); },
            10, () => ToyGameSettings.volume / 10, volCouleurs); y -= pas;
        Reglage(p, "SECOUSSES DE L'ÉCRAN", new Vector2(130, y), L, () => ToyGameSettings.secousses ? "OUI" : "NON",
            d => { ToyGameSettings.secousses = !ToyGameSettings.secousses; ToyGameSettings.Sauver(); ToyGameSettings.AppliquerConfort(); }); y -= pas;
        Reglage(p, "QUALITÉ GRAPHIQUE", new Vector2(130, y), L, () => ToyGameSettings.Qualites[ToyGameSettings.qualite].ToUpper(),
            d => { ToyGameSettings.qualite = (ToyGameSettings.qualite + d + 3) % 3; ToyGameSettings.Sauver(); ToyGameSettings.AppliquerConfort(); }); y -= pas + 40;
        Bouton(p, "RETOUR", new Vector2(110, y), 420, () => Ouvrir(avantSousMenu), null, false);
        var note = Gauche(p.rt, "Note", "", K.Corps, 20, Pink, new Vector2(560, y - 18), 1200, 34);
        Cerne(note, 0.15f, false);
        p.ouverte = () => note.text = avantSousMenu == Ecran.Pause ? "La difficulté s'appliquera à la prochaine partie (Recommencer)." : "";
        Aide(p.rt, ("HAUT / BAS", "CHOISIR"), ("GAUCHE / DROITE", "CHANGER"), ("B2", "RETOUR"));
    }

    void ConstruireAide()
    {
        var p = NouvellePage(Ecran.Aide, () => Ouvrir(avantSousMenu));
        Kicker(p.rt, "AIDE", new Vector2(120, -86));
        GrandTitre(p.rt, "COMMENT JOUER", new Vector2(112, -130));
        var cmd = new (string touche, string action)[]
        {
            ("GAUCHE / DROITE", "Courir"),
            ("B1  ·  Z / ESPACE", "Sauter, et encore une fois en l'air : double saut"),
            ("B2  ·  G / MAJ", "Grappin : s'accrocher aux points dorés et se balancer"),
            ("B3  ·  H / CTRL", "Turbo"),
            ("BAS  ·  S", "Glisser sous les meubles"),
            ("START  ·  ÉCHAP", "Pause"),
        };
        float y = -330;
        foreach (var c in cmd)
        {
            var chip = NouvelleCarte(p.rt, "Touche", HG, HG, new Vector2(120, y), new Vector2(300, 56), new Color(0, 0, 0, 0), 28f, 3f);
            var tt = K.Texte(chip.rt, "Txt", c.touche, K.Corps, 17, Gold, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0, 1), new Vector2(300, 56)); tt.characterSpacing = 2;
            var at = Gauche(p.rt, "Action", c.action, K.Corps, 23, Color.white, new Vector2(456, y - 13), 640, 60); Cerne(at, 0.18f, false);
            y -= 76;
        }
        var carte = NouvelleCarte(p.rt, "But", HG, HG, new Vector2(1130, -330), new Vector2(660, 520), Gold, 40f);
        Etiquette(carte.rt, "LE BUT", new Vector2(40, -36), Teal, new Color(.05f, .12f, .15f), 16f);
        var ti = Gauche(carte.rt, "Titre", "SORS DE LA MAISON", K.Titre, 64, Color.white, new Vector2(40, -84), 600, 80); Cerne(ti, 0.2f);
        var tx = Gauche(carte.rt, "Texte",
            "Les parents ont fait le grand tri : tu es dans le carton des dons.\n\n" +
            "Traverse la chambre, le couloir, la cuisine, le salon, puis le jardin avant l'aube.\n\n" +
            "Ramasse les clés de remontage dorées. Tu tombes ou tu sors de l'écran ? Le fil de remontage te ramène, mais tu perds une vie.",
            K.Corps, 20, Lav, new Vector2(44, -178), 580, 320);
        tx.lineSpacing = 6;
        Bouton(p, "RETOUR", new Vector2(110, -820), 420, () => Ouvrir(avantSousMenu), null, false);
        Aide(p.rt, AideRetour);
    }

    // ---- vitrine des jouets : Cosmo en 3D (copie du jouet du joueur), les autres avec leur visage
    GameObject studio; RenderTexture rtJouet; Transform plateau; RawImage vueJouet; TextMeshProUGUI ficheNom, ficheTexte; RectTransform ficheRole, ficheBientot; Image ficheHalo;
    readonly RectTransform[] ficheVisages = new RectTransform[4];
    static readonly (string nom, string role, string texte, bool en3D, int tete)[] Jouets =
    {
        ("COSMO", "L'ASTRONAUTE", "Le premier jouet à avoir pris vie dans le proto. Combinaison bombée, casque à hublot et une clé dans le dos. Il court, glisse et se balance au grappin.", true, 2),
        ("CLIC", "LE MENEUR", "Tête de tôle sous une capuche sarcelle, clé papillon dorée dans le dos. Un jouet à manivelle qu'on a oublié… et qui refuse de finir dans le carton.", false, 0),
        ("KWAK", "LE CANARD À RESSORT", "Il cancane à chaque saut et ne regarde jamais où il atterrit. Le plus rapide en ligne droite.", false, 1),
        ("AGENT BANANE", "L'ESPION", "Lunettes noires, costume impeccable et une clé qui tourne sans arrêt. Toujours là où on ne l'attend pas.", false, 3),
    };
    RawImage VueStudio(Transform parent, Vector2 ancre, Vector2 pos, float taille)
    {
        var v = new GameObject("Vue3D", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        var r = v.rectTransform; r.SetParent(parent, false); r.anchorMin = r.anchorMax = ancre; r.anchoredPosition = pos; r.sizeDelta = new Vector2(taille, taille);
        v.raycastTarget = false; v.color = Color.white; v.enabled = false; return v;
    }
    void ConstruireJouets()
    {
        var p = NouvellePage(Ecran.Jouets, () => Ouvrir(avantSousMenu));
        Kicker(p.rt, "BONUS", new Vector2(120, -86));
        GrandTitre(p.rt, "LES JOUETS", new Vector2(112, -130));
        float y = -340;
        foreach (var j in Jouets) { Bouton(p, j.nom, new Vector2(110, y), 460, null).valider = () => K.Jouer(K.Son.Changer); y -= 66; }
        Bouton(p, "RETOUR", new Vector2(110, y - 30), 460, () => Ouvrir(avantSousMenu), null, false);
        // fiche : la vue 3D (ou le visage) à gauche, le texte à droite
        var cadre = NouvelleCarte(p.rt, "Vitrine", HG, HG, new Vector2(660, -316), new Vector2(1140, 600), Gold, 44f);
        ficheHalo = K.Img(cadre.rt, "Halo", K.Halo, new Color(1f, 0.8f, 0.3f, 0.35f), new Vector2(0.25f, 0.5f), Vector2.zero, new Vector2(560, 560));
        vueJouet = VueStudio(cadre.rt, new Vector2(0.25f, 0.5f), new Vector2(0, 0), 600);
        for (int i = 0; i < 4; i++) { ficheVisages[i] = Visage(cadre.rt, i, new Vector2(0.25f, 0.5f), Vector2.zero, 300); ficheVisages[i].gameObject.SetActive(false); }
        K.Img(cadre.rt, "Separateur", null, A(Edge, 0.7f), HG, new Vector2(570, -300), new Vector2(3, 500));
        ficheNom = Gauche(cadre.rt, "Nom", "", K.Titre, 100, Gold, new Vector2(614, -40), 500, 120); Cerne(ficheNom, 0.2f);
        ficheTexte = Gauche(cadre.rt, "Texte", "", K.Corps, 20, Lav, new Vector2(620, -230), 470, 280); ficheTexte.lineSpacing = 6;
        ficheBientot = Autocollant(cadre.rt, "BIENTÔT EN JEU", new Vector2(780, -530), -4f, 30f);
        Aide(p.rt, AideNav);
    }
    void CreerStudio()
    {
        var joueur = Proto25DPlayer.All.Count > 0 ? Proto25DPlayer.All[0] : null;
        var pivot = joueur ? joueur.transform.Find("Pivot") : null;
        if (!pivot) return;
        studio = new GameObject("Vitrine_Jouets"); studio.transform.position = new Vector3(0, -300, 0);
        plateau = new GameObject("Plateau").transform; plateau.SetParent(studio.transform, false);
        var copie = Instantiate(pivot.gameObject, plateau); copie.name = "Cosmo_Vitrine";
        copie.transform.localPosition = Vector3.zero; copie.transform.localRotation = Quaternion.identity;
        foreach (var mb in copie.GetComponentsInChildren<MonoBehaviour>(true)) Destroy(mb);
        foreach (var c in copie.GetComponentsInChildren<Collider>(true)) Destroy(c);
        var an = copie.GetComponentInChildren<Animator>(); if (an) { an.updateMode = AnimatorUpdateMode.UnscaledTime; an.applyRootMotion = false; }
        var socle = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(socle.GetComponent<Collider>());
        socle.transform.SetParent(plateau, false); socle.transform.localScale = new Vector3(0.16f, 0.006f, 0.16f); socle.transform.localPosition = new Vector3(0, -0.006f, 0);
        var ms = new Material(Shader.Find("Universal Render Pipeline/Lit")); ms.SetColor("_BaseColor", new Color(1f, 0.75f, 0.15f)); ms.SetFloat("_Metallic", 0.7f); ms.SetFloat("_Smoothness", 0.7f);
        socle.GetComponent<Renderer>().sharedMaterial = ms;
        float h = joueur.height;
        var cam = new GameObject("Camera_Vitrine").AddComponent<Camera>(); cam.transform.SetParent(studio.transform, false);
        cam.transform.localPosition = new Vector3(0, h * 0.62f, -0.5f); cam.transform.LookAt(studio.transform.position + Vector3.up * h * 0.5f);
        cam.fieldOfView = 24f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 3f;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0, 0, 0, 0);
        var data = cam.GetComponent<UniversalAdditionalCameraData>();
        if (!data) data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = false; data.renderShadows = false;
        rtJouet = new RenderTexture(900, 900, 24, RenderTextureFormat.ARGB32) { name = "Vitrine", antiAliasing = 4 };
        cam.targetTexture = rtJouet;
        foreach (var v in new[] { vueJouet, vueTitre }) if (v) { v.texture = rtJouet; v.enabled = true; }
        Lumiere(studio.transform, new Vector3(-0.35f, 0.4f, -0.35f), new Color(1f, 0.86f, 0.7f), 0.55f);
        Lumiere(studio.transform, new Vector3(0.4f, 0.25f, 0.25f), new Color(0.45f, 0.5f, 1f), 0.7f);    // contre-jour froid
        Lumiere(studio.transform, new Vector3(0f, 0.1f, -0.45f), new Color(1f, 0.6f, 0.4f), 0.2f);
        studio.SetActive(ecran == Ecran.Titre || ecran == Ecran.Jouets);
    }
    static void Lumiere(Transform parent, Vector3 pos, Color c, float i)
    {
        var l = new GameObject("Lumiere_Vitrine").AddComponent<Light>(); l.transform.SetParent(parent, false); l.transform.localPosition = pos;
        l.type = LightType.Point; l.color = c; l.intensity = i; l.range = 1.2f; l.shadows = LightShadows.None;
    }
    int ficheAffichee = -1;
    void MajJouets()
    {
        var l = pages[Ecran.Jouets].liste; int i = Mathf.Clamp(l.sel, 0, Jouets.Length - 1);
        var j = Jouets[i];
        if (ficheAffichee != i)
        {
            ficheAffichee = i;
            ficheNom.text = j.nom; ficheTexte.text = j.texte;
            if (ficheRole) Destroy(ficheRole.gameObject);
            ficheRole = Etiquette(ficheNom.transform.parent, j.role, new Vector2(620, -170), PlayerCol[j.tete], Ink, 16f);
            ficheBientot.gameObject.SetActive(!j.en3D);
            bool vue = j.en3D && rtJouet; vueJouet.gameObject.SetActive(vue);
            for (int k = 0; k < 4; k++) ficheVisages[k].gameObject.SetActive(!vue && k == j.tete);
            ficheHalo.color = A(PlayerCol[j.tete], 0.35f);
        }
        var fv = ficheVisages[j.tete]; if (fv.gameObject.activeSelf) fv.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.unscaledTime * 1.4f) * 5f);
    }

    void ConstruireCredits()
    {
        var p = NouvellePage(Ecran.Credits, () => Ouvrir(avantSousMenu));
        Kicker(p.rt, "CRÉDITS", new Vector2(120, -86));
        GrandTitre(p.rt, "MERCI !", new Vector2(112, -130));
        var carte = NouvelleCarte(p.rt, "Equipe", HG, HG, new Vector2(110, -330), new Vector2(1280, 420), Gold, 44f);
        Etiquette(carte.rt, "UN JEU DE", new Vector2(46, -40), Teal, new Color(.05f, .12f, .15f), 16f);
        string[] noms = { "ADAM", "RAFAEL", "RAHMAN" };
        for (int i = 0; i < noms.Length; i++)
        {
            var n = Gauche(carte.rt, "Nom", noms[i], K.Titre, 128, i == 1 ? Color.white : Gold, new Vector2(50 + i * 400, -92), 400, 150); Cerne(n, 0.2f);
        }
        K.Img(carte.rt, "Ligne", null, A(Edge, 0.8f), HG, new Vector2(640, -280), new Vector2(1180, 3));
        var ec = Gauche(carte.rt, "Ecole", "ÉQUIPE WS501D   ·   BUT MMI   ·   IUT DE TROYES   ·   2026", K.Corps, 19, Lav, new Vector2(50, -308), 1200, 34); ec.characterSpacing = 4;
        Autocollant(carte.rt, "MERCI D'AVOIR JOUÉ !", new Vector2(1010, -372), -4f, 38f);
        Bouton(p, "RETOUR", new Vector2(110, -820), 420, () => Ouvrir(avantSousMenu), null, false);
        Aide(p.rt, AideRetour);
    }

    void ConstruirePause()
    {
        var p = NouvellePage(Ecran.Pause, Reprendre);
        Kicker(p.rt, "PARTIE EN PAUSE", new Vector2(120, -96));
        GrandTitre(p.rt, "PAUSE", new Vector2(110, -140), 190);
        float y = -420; const float pas = 62, L = 560;
        Bouton(p, "REPRENDRE", new Vector2(110, y), L, Reprendre, "Retour dans la maison, là où tu en étais."); y -= pas;
        Bouton(p, "RECOMMENCER", new Vector2(110, y), L, () => Confirmer("Recommencer depuis le début ?", () => Recharger(modeEnCours), Ecran.Pause), "Même mode, tout repart de zéro."); y -= pas;
        Bouton(p, "PARAMÈTRES", new Vector2(110, y), L, () => SousMenu(Ecran.Parametres), "Volume, secousses, qualité."); y -= pas;
        Bouton(p, "COMMENT JOUER", new Vector2(110, y), L, () => SousMenu(Ecran.Aide), "Les commandes et le but du jeu."); y -= pas;
        Bouton(p, "QUITTER LA PARTIE", new Vector2(110, y), L, () => Confirmer("Quitter la partie ?", () => Recharger(null), Ecran.Pause), "Retour à l'écran titre.");
        Info(p, new Vector2(124, y - 76));
        var carte = NouvelleCarte(p.rt, "Partie", new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-120, -10), new Vector2(540, 500), Gold, 40f);
        Etiquette(carte.rt, "TA PARTIE", new Vector2(40, -36), Teal, new Color(.05f, .12f, .15f), 16f);
        string[] labels = { "MODE", "DIFFICULTÉ", "TEMPS", "CLÉS" };
        for (int i = 0; i < 4; i++)
        {
            float yy = -100 - i * 96;
            Gauche(carte.rt, "Label", labels[i], K.Corps, 16, A(Lav, 0.75f), new Vector2(44, yy), 300, 30).characterSpacing = 6;
            statsVal[i] = Gauche(carte.rt, "Valeur", "", K.Titre, 56, Color.white, new Vector2(42, yy - 24), 460, 66); Cerne(statsVal[i], 0.2f);
            if (i < 3) K.Img(carte.rt, "Ligne", null, A(Edge, 0.6f), HG, new Vector2(270, yy - 88), new Vector2(460, 3));
        }
        Aide(p.rt, ("HAUT / BAS", "CHOISIR"), ("B1", "VALIDER"), ("START", "REPRENDRE"));
    }

    void ConstruireConfirmer()
    {
        var p = NouvellePage(Ecran.Confirmer, () => Ouvrir(confirmerRetour));
        p.liste.horizontal = true;
        K.Fond(p.rt, "Voile", null, new Color(0.03f, 0.01f, 0.08f, 0.55f));
        var carte = NouvelleCarte(p.rt, "Carte", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860, 380), Red, 44f);
        K.Img(carte.rt, "Cle", K.Cle, Gold, new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(64, 64));
        confirmerTxt = K.Texte(carte.rt, "Question", "", K.Titre, 76, Color.white, TextAlignmentOptions.Center, new Vector2(0.5f, 1), new Vector2(0, -164), new Vector2(800, 110));
        Cerne(confirmerTxt, 0.2f);
        foreach (var (lab, x, oui) in new[] { ("OUI", 960 - 330f, true), ("NON", 960 + 20f, false) })
        {
            var it = CarteItem(p, "Bouton_" + lab, new Vector2(x, -540 - 50), new Vector2(310, 72), oui ? () => confirmerOui?.Invoke() : (Action)(() => Ouvrir(confirmerRetour)), new Color(0, 0, 0, 0), 36f);
            it.bordOn = Ink; it.fondOn = Gold;
            var t = K.Texte(it.rt, "Txt", lab, K.Corps, 28, Color.white, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0, 1), new Vector2(310, 72));
            t.characterSpacing = 4; Cerne(t, 0.2f, false); it.teintes.Add((t, Color.white, Ink));
        }
        aideX = 680; aideY = 300;
        Aide(p.rt, ("GAUCHE / DROITE", "CHOISIR"), ("B1", "VALIDER"), ("B2", "ANNULER"));
        aideX = 110; aideY = 52;
    }

    // ================================================================== navigation entre écrans
    void Ouvrir(Ecran e, bool immediat = false)
    {
        if (e == Ecran.Titre && ecran != Ecran.Titre) avantSousMenu = Ecran.Titre;
        ecran = e;
        foreach (var kv in pages) if (kv.Key == e) { kv.Value.rt.gameObject.SetActive(true); kv.Value.rt.SetAsLastSibling(); }
        voile.transform.SetAsLastSibling();
        if (pages.TryGetValue(e, out var p))
        {
            if (e == Ecran.Confirmer) p.liste.sel = 1;     // « Non » par défaut
            p.ouverte?.Invoke();
            p.ouvertA = Time.unscaledTime;
            if (immediat) p.cg.alpha = 1f;
        }
        if (studio) studio.SetActive(e == Ecran.Jouets || e == Ecran.Titre);
        MajTextes();
    }
    void SousMenu(Ecran e) { avantSousMenu = ecran == Ecran.Pause ? Ecran.Pause : Ecran.Titre; Ouvrir(e); }
    void Confirmer(string question, Action oui, Ecran retour) { confirmerTxt.text = question; confirmerOui = oui; confirmerRetour = retour; Ouvrir(Ecran.Confirmer); }

    bool partieEnCours;                                   // vrai dès « COURS ! » : les menus ouverts ensuite sont ceux de la pause
    bool EnPause => partieEnCours && ecran != Ecran.Aucun && ecran != Ecran.Decompte;

    void MajTextes()
    {
        var r = ToyGameSettings.De(ToyGameSettings.difficulte);
        if (puceDifficulte) puceDifficulte.text = "<color=#FFCC33>" + r.nom.ToUpper() + "</color>";
        if (noteDifficulte) noteDifficulte.text = "DIFFICULTÉ  <color=#FFCC33>" + r.nom.ToUpper() + "</color>   ·   " + r.vies + (r.vies > 1 ? " VIES" : " VIE") + "   ·   À CHANGER DANS PARAMÈTRES";
        if (descDifficulte) descDifficulte.text = r.texte;
        foreach (var p in pages.Values) foreach (var it in p.liste.items) if (it.valeur != null) it.valeurTxt.text = it.valeur();
        if (statsVal[0] && ecran == Ecran.Pause)
        {
            int cles = 0, total = 0; foreach (var kv in ToyKey.Count) { cles += kv.Value.got; total += kv.Value.total; }
            float t = Mathf.Max(0f, tempsPause - debutPartie); int mn = (int)(t / 60f), s = (int)(t % 60f);
            statsVal[0].text = modeEnCours == ToyPartyManager.Mode.Solo ? "SOLO" : modeEnCours == ToyPartyManager.Mode.Coop ? "COOP À DEUX" : "OUT! VERSUS";
            statsVal[1].text = r.nom.ToUpper();
            statsVal[2].text = $"{mn:00}:{s:00}";
            statsVal[3].text = $"<color=#FFCC33>{cles}</color> / {total}";
        }
    }

    // ================================================================== partie
    void Lancer(ToyPartyManager.Mode mode, bool direct) => StartCoroutine(Demarrer(mode, direct));
    IEnumerator Demarrer(ToyPartyManager.Mode mode, bool direct)
    {
        modeEnCours = mode;
        ecran = Ecran.Decompte;
        Time.timeScale = 1f;
        var pm = ToyPartyManager.Instance;
        if (!direct) { K.Jouer(K.Son.Valider); voile.alpha = 0f; for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 0.3f) { voile.alpha = t; yield return null; } voile.alpha = 1f; }
        else voile.alpha = 1f;
        // nombre de jouets selon le mode (le J2 est la copie du J1, comme avec F2)
        int voulu = mode == ToyPartyManager.Mode.Solo ? 1 : 2;
        if (pm && Proto25DPlayer.All.Count != voulu) { pm.TogglePlayer2(); yield return null; }
        ToyGameSettings.AppliquerPartie();
        if (pm) { pm.mode = mode; pm.ResetRound(); }
        ToyGameSettings.AppliquerPartie();                        // ResetRound remet les PV : on les règle après
        foreach (var p in Proto25DPlayer.All) p.controllable = false;
        if (studio) studio.SetActive(false);
        yield return null; yield return null;
        for (float t = 1f; t > 0f; t -= Time.unscaledDeltaTime / 0.45f) { voile.alpha = t; yield return null; }
        voile.alpha = 0f;
        // décompte
        decompte.gameObject.SetActive(true); anneauDecompte.gameObject.SetActive(true);
        anneauDecompte.transform.SetAsLastSibling(); decompte.transform.SetAsLastSibling();
        foreach (var s in new[] { "3", "2", "1", "COURS !" })
        {
            bool go = s.Length > 1; decompte.text = s; decompte.color = go ? Gold : Color.white;
            K.Jouer(go ? K.Son.Go : K.Son.Tic);
            if (go) { foreach (var p in Proto25DPlayer.All) p.controllable = true; ecran = Ecran.Aucun; partieEnCours = true; debutPartie = Time.time; inactif = 0f; ToyHud.Relancer(); }
            float d = go ? 0.8f : 0.62f;
            for (float t = 0; t < d; t += Time.unscaledDeltaTime)
            {
                float u = t / d; float e = 1f - Mathf.Pow(1f - Mathf.Clamp01(u * 3f), 3f);
                decompte.rectTransform.localScale = Vector3.one * Mathf.Lerp(go ? 1.8f : 1.5f, 1f, e);
                decompte.rectTransform.localRotation = Quaternion.Euler(0, 0, go ? Mathf.Lerp(-8f, -3f, e) : 0f);
                decompte.alpha = u < 0.75f ? 1f : 1f - (u - 0.75f) / 0.25f;
                float ua = 1f - Mathf.Pow(1f - u, 2f);
                anneauDecompte.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.55f, go ? 2.4f : 1.4f, ua);
                anneauDecompte.color = A(go ? Gold : Color.white, (1f - u) * 0.5f);
                yield return null;
            }
        }
        decompte.gameObject.SetActive(false); anneauDecompte.gameObject.SetActive(false);
    }

    void Pause()
    {
        if (ecran != Ecran.Aucun) return;
        controleAvantPause.Clear();
        foreach (var p in Proto25DPlayer.All) { controleAvantPause[p] = p.controllable; p.controllable = false; }
        tempsPause = Time.time; Time.timeScale = 0f;
        K.Jouer(K.Son.Pause);
        pages[Ecran.Pause].liste.sel = 0;
        Ouvrir(Ecran.Pause);
    }
    void Reprendre()
    {
        K.Jouer(K.Son.Retour);
        ecran = Ecran.Aucun; Time.timeScale = 1f;
        foreach (var p in Proto25DPlayer.All) p.controllable = !controleAvantPause.TryGetValue(p, out var c) || c;
        inactif = 0f;
    }

    /// Recharge la scène du proto (remet les clés, portes et dangers à zéro). direct : relance la partie sans l'écran titre.
    void Recharger(ToyPartyManager.Mode? direct)
    {
        demarrageDirect = direct; Time.timeScale = 1f; ToyKey.Count.Clear(); ToyPartyManager.MasquerHud = false;
        var loader = FindFirstObjectByType<Proto25DSceneLoader>();
        var sc = loader ? loader.gameObject.scene : (ToyPartyManager.Instance ? ToyPartyManager.Instance.gameObject.scene : SceneManager.GetActiveScene());
#if UNITY_EDITOR
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(sc.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
        if (sc.buildIndex >= 0) SceneManager.LoadScene(sc.buildIndex);
        else { demarrageDirect = null; if (ToyPartyManager.Instance) ToyPartyManager.Instance.ResetRound(); Ouvrir(direct.HasValue ? Ecran.Aucun : Ecran.Titre); if (direct.HasValue) Lancer(direct.Value, true); }
#endif
    }

    void Quitter()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        if (Application.CanStreamedLevelBeLoaded("Anatidae Welcome")) SceneManager.LoadScene("Anatidae Welcome"); else Application.Quit();
#endif
    }

    // ================================================================== entrées
    float repete; int dernierV, dernierH; Vector3 sourisAvant;
    static int Axe(string a) { try { float v = Input.GetAxisRaw(a); return v > 0.5f ? 1 : v < -0.5f ? -1 : 0; } catch { return 0; } }
    static bool Bouton(string b) { try { return Input.GetButtonDown(b); } catch { return false; } }
    static bool Touche(params KeyCode[] ks) { foreach (var k in ks) if (Input.GetKeyDown(k)) return true; return false; }

    void Update()
    {
        if (!pret) return;
        float dt = Time.unscaledDeltaTime;
        bool activite = Input.anyKey || Axe("P1_Horizontal") != 0 || Axe("P1_Vertical") != 0 || Axe("P2_Horizontal") != 0 || Axe("P2_Vertical") != 0 || (Input.mousePosition - sourisAvant).sqrMagnitude > 1f;
        sourisAvant = Input.mousePosition;
        inactif = activite ? 0f : inactif + dt;

        if (ecran == Ecran.Aucun)
        {
            ToyPartyManager.MasquerHud = false;
            if (Touche(KeyCode.Escape, KeyCode.P) || Bouton("P1_Start") || Bouton("P2_Start")) Pause();
            else if (inactif > 60f) Recharger(null);            // borne : retour au titre après 60 s sans rien faire
        }
        else if (ecran != Ecran.Decompte)
        {
            ToyPartyManager.MasquerHud = true;
            if (!EnPause) foreach (var p in Proto25DPlayer.All) p.controllable = false;   // écran titre : le décor vit, les jouets attendent
            if (EnPause && inactif > 60f) Recharger(null);
            Naviguer(dt);
        }
        Animer(dt);
    }

    void Naviguer(float dt)
    {
        if (!pages.TryGetValue(ecran, out var p)) return;
        var l = p.liste;
        // haut / bas (et gauche / droite) avec répétition quand on reste appuyé
        int v = 0, h = 0;
        if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.Z) || Input.GetKey(KeyCode.W)) v = -1;
        if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S)) v = 1;
        int bv = -(Axe("P1_Vertical") + Axe("P2_Vertical")); if (bv != 0) v = Math.Sign(bv);
        if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.A)) h = -1;
        if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) h = 1;
        int bh = Axe("P1_Horizontal") + Axe("P2_Horizontal"); if (bh != 0) h = Math.Sign(bh);
        bool nouveau = v != dernierV || h != dernierH;
        repete -= dt;
        int pv = 0, ph = 0;
        if ((v != 0 || h != 0) && (nouveau || repete <= 0f)) { pv = v; ph = h; repete = nouveau ? 0.38f : 0.11f; }
        dernierV = v; dernierH = h;

        int deplacement = l.horizontal ? ph : pv;
        int changement = l.horizontal ? 0 : ph;
        if (l.horizontal && pv != 0) deplacement = pv;
        if (deplacement != 0 && l.items.Count > 0) { l.sel = (l.sel + deplacement + l.items.Count) % l.items.Count; K.Jouer(K.Son.Deplacer); }
        if (changement != 0 && l.items.Count > 0 && l.items[l.sel].changer != null) { l.items[l.sel].changer(changement); K.Jouer(K.Son.Changer); MajTextes(); }

        if (Touche(KeyCode.Return, KeyCode.KeypadEnter, KeyCode.Space, KeyCode.F) || Bouton("P1_B1") || Bouton("P2_B1"))
        { if (l.items.Count > 0) { Valider(l.items[l.sel]); MajTextes(); } }
        else if (Touche(KeyCode.Escape, KeyCode.Backspace) || Bouton("P1_B2") || Bouton("P2_B2") || (ecran == Ecran.Pause && (Bouton("P1_Start") || Bouton("P2_Start"))))
        { if (ecran != Ecran.Pause) K.Jouer(K.Son.Retour); p.retour?.Invoke(); }
    }

    // ================================================================== animation
    static float Sortie(float u) => 1f - Mathf.Pow(1f - Mathf.Clamp01(u), 3f);
    void Animer(float dt)
    {
        float k = 1f - Mathf.Exp(-dt * 14f), lent = 1f - Mathf.Exp(-dt * 6f);
        float t = Time.unscaledTime;
        bool titre = !partieEnCours && ecran != Ecran.Aucun && ecran != Ecran.Decompte;
        bool pause = EnPause;
        fondTitre.alpha = Mathf.Lerp(fondTitre.alpha, titre ? 1f : 0f, lent);
        fondPause.alpha = Mathf.Lerp(fondPause.alpha, pause ? 1f : 0f, lent);
        if (flou) flou.weight = Mathf.Lerp(flou.weight, titre || pause ? 1f : 0f, lent);
        foreach (var kv in pages)
        {
            var p = kv.Value; bool on = kv.Key == ecran || (ecran == Ecran.Confirmer && kv.Key == confirmerRetour);
            p.cg.alpha = Mathf.Lerp(p.cg.alpha, on ? 1f : 0f, k);
            p.cg.blocksRaycasts = p.cg.interactable = kv.Key == ecran;
            p.rt.anchoredPosition = new Vector2(Mathf.Lerp(p.rt.anchoredPosition.x, on ? 0f : -30f, k), 0f);
            if (!on && p.cg.alpha < 0.01f && p.rt.gameObject.activeSelf) { p.rt.gameObject.SetActive(false); p.rt.anchoredPosition = new Vector2(30f, 0f); }
            if (!p.rt.gameObject.activeSelf) continue;
            var l = p.liste; float ouvert = t - p.ouvertA;
            Item choisi = null;
            for (int i = 0; i < l.items.Count; i++)
            {
                var it = l.items[i]; bool sel = i == l.sel && kv.Key == ecran;
                if (i == l.sel) choisi = it;
                it.s = Mathf.Lerp(it.s, sel ? 1f : 0f, k);
                // entrée en cascade
                float e = Sortie((ouvert - 0.06f - i * 0.045f) / 0.4f);
                it.cg.alpha = e;
                if (it.carte != null)
                {
                    it.carte.bord.color = Color.Lerp(it.bordOff, it.bordOn, it.s);
                    it.carte.fond.color = Color.Lerp(it.fondOff, it.fondOn, it.s);
                    var o = it.carte.ombre.rectTransform; float d = Mathf.Lerp(1f, 1.8f, it.s);   // la carte choisie se soulève : ombre plus loin
                    o.offsetMin = new Vector2(5f * d, -8f * d); o.offsetMax = new Vector2(5f * d, -8f * d);
                }
                foreach (var (g, off, onc) in it.teintes) g.color = Color.Lerp(off, onc, it.s);
                it.rt.anchoredPosition = it.base0 + new Vector2(it.decalage * it.s - (1f - e) * 50f, it.lever * it.s + (l.horizontal ? -(1f - e) * 40f : 0f));
                if (l.horizontal) it.rt.localScale = Vector3.one * Mathf.Lerp(1f, it.lever > 0 ? 1.025f : 1.05f, it.s);
                if (it.pips != null)
                {
                    int n = it.pipsVal != null ? it.pipsVal() : 0;
                    for (int q = 0; q < it.pips.Length; q++)
                    {
                        var c = it.pipsCouleurs != null ? it.pipsCouleurs[Mathf.Min(q, it.pipsCouleurs.Length - 1)] : Gold;
                        it.pips[q].color = q < n ? Color.Lerp(c, Ink, it.s) : Color.Lerp(Dim, A(Ink, 0.25f), it.s);
                    }
                }
            }
            // pilule de sélection qui glisse vers le choix
            if (l.barre && choisi != null)
            {
                var b = l.barre;
                var cible = choisi.base0 + new Vector2(-4f, 0f);
                bool premier = ouvert < 0.05f;
                b.anchoredPosition = premier ? cible : Vector2.Lerp(b.anchoredPosition, cible, 1f - Mathf.Exp(-dt * 18f));
                b.sizeDelta = new Vector2(premier ? choisi.largeurBarre : Mathf.Lerp(b.sizeDelta.x, choisi.largeurBarre, 1f - Mathf.Exp(-dt * 16f)), H);
                l.barreCg.alpha = choisi.cg.alpha * (kv.Key == ecran ? 1f : 0.35f);
                l.barreCle.color = A(Ink, choisi.s);
                l.barreCle.rectTransform.localRotation = Quaternion.Euler(0, 0, -t * 220f);       // la clé se remonte
            }
            if (p.info && choisi != null && choisi.info != null && p.info.text != choisi.info) p.info.text = choisi.info;
        }
        // titre : le logo arrive en rebond, se balance ; l'autocollant frétille ; Cosmo et sa lueur respirent
        var pt = pages[Ecran.Titre]; float ot = t - pt.ouvertA;
        if (logo)
        {
            float e = Mathf.Clamp01(ot / 0.7f); float rebond = 1f + Mathf.Sin(e * Mathf.PI * 1.5f) * (1f - e) * 0.18f;
            float rot = 4f + Mathf.Sin(t * 1.3f) * 1.2f;
            logo.localRotation = logoOmbre.localRotation = Quaternion.Euler(0, 0, rot);
            logo.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, Sortie(e)) * rebond;
            logoOmbre.localScale = logo.localScale;
            logoOmbre.anchoredPosition = new Vector2(116, -72) + new Vector2(14f, -12f) * Sortie((ot - 0.15f) / 0.4f);
        }
        if (autocollant)
        {
            float e = Sortie((ot - 0.35f) / 0.35f);
            autocollant.localRotation = Quaternion.Euler(0, 0, -5f + 1.5f * Mathf.Sin(t * 2.2f));
            autocollant.localScale = Vector3.one * (e < 1f ? Mathf.Lerp(1.6f, 1f, e) : 1f + 0.03f * Mathf.Abs(Mathf.Sin(t * 3f)));
            autocollant.GetComponent<CanvasGroup>().alpha = e;
        }
        if (haloLogo) haloLogo.color = new Color(1f, 0.78f, 0.2f, 0.16f + 0.05f * Mathf.Sin(t * 1.7f));
        if (haloCosmo) haloCosmo.color = new Color(1f, 0.75f, 0.25f, 0.24f + 0.06f * Mathf.Sin(t * 1.1f));
        if (vueTitre) vueTitre.color = new Color(1, 1, 1, Sortie((ot - 0.2f) / 0.6f));
        if (cleFond) cleFond.localRotation = Quaternion.Euler(0, 0, -t * 6f);
        if (plateau) plateau.localRotation = Quaternion.Euler(0, t * 36f, 0);
        foreach (var (rt, im, v, ph) in poussieres)
        {
            var pos = rt.anchoredPosition; pos.y += v * dt; pos.x += Mathf.Sin(t * 0.6f + ph) * 8f * dt;
            if (pos.y > 1100f) { pos.y = -20f; pos.x = UnityEngine.Random.Range(0f, 1920f); }
            rt.anchoredPosition = pos;
            im.color = new Color(1f, 0.9f, 0.6f, 0.2f + 0.22f * Mathf.Sin(t * 2f + ph * 3f));
        }
        if (ecran == Ecran.Jouets) MajJouets();
    }
}
