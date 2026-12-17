/*
 ToyUIKit (Adam, 11/12/2026) : boîte à outils de l'interface des menus d'OUT!
   • couleurs de la DA (jaune OUT!, nuit, crème), polices du projet (Bangers pour les titres, Archivo Black pour le reste) ;
   • formes dessinées par le code (rectangle arrondi, rond, halo, clé de remontage, flèche, étoile…) : aucune image à importer ;
   • petits sons d'interface synthétisés (déplacement, validation, retour, décompte).
 Tout est créé au lancement : rien n'est enregistré dans les scènes.
*/
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class ToyUIKit
{
    // ---------------------------------------------------------------- couleurs (mêmes que le site)
    public static readonly Color Jaune = new Color(1f, 0.878f, 0f);
    public static readonly Color JauneClair = new Color(1f, 0.94f, 0.55f);
    public static readonly Color Nuit = new Color(0.035f, 0.035f, 0.1f);
    public static readonly Color Nuit2 = new Color(0.09f, 0.08f, 0.22f);
    public static readonly Color Encre = new Color(0.06f, 0.06f, 0.08f);
    public static readonly Color Creme = new Color(1f, 0.97f, 0.9f);
    public static readonly Color Rose = new Color(1f, 0.45f, 0.62f);
    public static readonly Color Sarcelle = new Color(0.12f, 0.78f, 0.76f);
    public static readonly Color Aube = new Color(1f, 0.62f, 0.38f);

    // ---------------------------------------------------------------- polices
    static TMP_FontAsset titre, corps;
    public static TMP_FontAsset Titre { get { if (!titre) titre = Resources.Load<TMP_FontAsset>("Fonts/Bangers SDF"); return titre ? titre : TMP_Settings.defaultFontAsset; } }
    public static TMP_FontAsset Corps { get { if (!corps) corps = Resources.Load<TMP_FontAsset>("Fonts/ArchivoBlack SDF"); return corps ? corps : TMP_Settings.defaultFontAsset; } }

    // ---------------------------------------------------------------- formes (champs de distance signée, anticrénelées)
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    delegate float Forme(float x, float y);   // x, y dans [-1, 1] ; < 0 à l'intérieur

    static Sprite Dessiner(string nom, int S, Forme f, float bord = 0f, bool doux = false)
    {
        if (cache.TryGetValue(nom, out var sp) && sp) return sp;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { name = "UI_" + nom, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[S * S];
        for (int j = 0; j < S; j++) for (int i = 0; i < S; i++)
        {
            float x = (i + 0.5f) / S * 2f - 1f, y = (j + 0.5f) / S * 2f - 1f;
            float a = doux ? f(x, y) : Mathf.Clamp01(0.5f - f(x, y) * S * 0.5f);
            px[j * S + i] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255));
        }
        tex.SetPixels32(px); tex.Apply(false, true);
        sp = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(bord, bord, bord, bord));
        sp.name = nom; cache[nom] = sp;
        return sp;
    }

    static float Rond(float x, float y, float cx, float cy, float r) => Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r;
    static float Boite(float x, float y, float cx, float cy, float hx, float hy)
    {
        float dx = Mathf.Abs(x - cx) - hx, dy = Mathf.Abs(y - cy) - hy;
        return Mathf.Sqrt(Mathf.Max(dx, 0) * Mathf.Max(dx, 0) + Mathf.Max(dy, 0) * Mathf.Max(dy, 0)) + Mathf.Min(Mathf.Max(dx, dy), 0f);
    }

    /// Rectangle arrondi étirable (9 tranches) : fonds de cartes, boutons, pastilles.
    public static Sprite Arrondi => Dessiner("Arrondi", 96, (x, y) => Boite(x, y, 0, 0, 0.5f, 0.5f) - 0.5f, 48f);
    /// Contour seul du rectangle arrondi (bordure fine des panneaux de verre).
    public static Sprite ArrondiContour => Dessiner("ArrondiContour", 96, (x, y) => Mathf.Abs(Boite(x, y, 0, 0, 0.5f, 0.5f) - 0.5f + 0.05f) - 0.035f, 48f);
    /// Ombre douce étirable (sous les panneaux et les cartes).
    public static Sprite Ombre => Dessiner("Ombre", 96, (x, y) => { float d = Boite(x, y, 0, 0, 0.0f, 0.0f) - 0.0f; float a = Mathf.Clamp01(1f - d); return a * a * a; }, 48f, true);
    public static Sprite RondPlein => Dessiner("Rond", 128, (x, y) => Rond(x, y, 0, 0, 0.96f));
    public static Sprite Anneau => Dessiner("Anneau", 128, (x, y) => Mathf.Abs(Rond(x, y, 0, 0, 0.86f)) - 0.08f);
    public static Sprite Halo => Dessiner("Halo", 128, (x, y) => { float d = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y)); return d * d * (0.6f + 0.4f * d); }, 0, true);
    public static Sprite Fleche => Dessiner("Fleche", 64, (x, y) => Mathf.Max(-x - 0.45f, Mathf.Abs(y) * 1.15f + x * 0.75f - 0.5f));   // triangle pointe à droite
    /// Clé de remontage papillon (deux ailes percées, tige, panneton) : le symbole d'OUT!
    public static Sprite Cle => Dessiner("Cle", 128, (x, y) =>
    {
        float ailes = Mathf.Min(Rond(x, y, -0.4f, 0.38f, 0.34f), Rond(x, y, 0.4f, 0.38f, 0.34f));
        ailes = Mathf.Max(ailes, -Mathf.Min(Rond(x, y, -0.42f, 0.4f, 0.13f), Rond(x, y, 0.42f, 0.4f, 0.13f)));
        float moyeu = Rond(x, y, 0, 0.3f, 0.2f);
        float tige = Boite(x, y, 0, -0.32f, 0.09f, 0.55f);
        float bas = Boite(x, y, 0, -0.84f, 0.26f, 0.09f);
        return Mathf.Min(Mathf.Min(ailes, moyeu), Mathf.Min(tige, bas));
    });
    public static Sprite Etoile => Dessiner("Etoile", 96, (x, y) =>
    {
        float a = Mathf.Atan2(y, x) + Mathf.PI / 2f, r = Mathf.Sqrt(x * x + y * y);
        float k = Mathf.Pow(0.5f + 0.5f * Mathf.Cos(5f * a), 2.2f);
        return r - (0.42f + 0.52f * k);
    });
    public static Sprite Lune => Dessiner("Lune", 128, (x, y) => Mathf.Max(Rond(x, y, 0, 0, 0.9f), -Rond(x, y, 0.42f, 0.28f, 0.72f)));

    /// Dégradé (texture 1 × 256 ou 256 × 1) entre deux couleurs.
    public static Sprite Degrade(string nom, Color a, Color b, bool vertical)
    {
        if (cache.TryGetValue(nom, out var sp) && sp) return sp;
        int W = vertical ? 1 : 256, H = vertical ? 256 : 1;
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "UI_" + nom };
        for (int k = 0; k < 256; k++) { var c = Color.Lerp(a, b, Mathf.SmoothStep(0, 1, k / 255f)); if (vertical) tex.SetPixel(0, k, c); else tex.SetPixel(k, 0, c); }
        tex.Apply(false, true);
        sp = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f)); sp.name = nom; cache[nom] = sp;
        return sp;
    }

    // ---------------------------------------------------------------- construction de l'interface
    public static RectTransform Boite(Transform parent, string nom, Vector2 ancreMin, Vector2 ancreMax, Vector2 pos, Vector2 taille, Vector2? pivot = null)
    {
        var go = new GameObject(nom, typeof(RectTransform));
        var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
        rt.anchorMin = ancreMin; rt.anchorMax = ancreMax; rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = taille;
        return rt;
    }
    public static RectTransform Plein(Transform parent, string nom) => Boite(parent, nom, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

    public static Image Img(Transform parent, string nom, Sprite sp, Color c, Vector2 ancre, Vector2 pos, Vector2 taille, bool decoupe = false)
    {
        var rt = Boite(parent, nom, ancre, ancre, pos, taille);
        var im = rt.gameObject.AddComponent<Image>(); im.sprite = sp; im.color = c; im.raycastTarget = false;
        if (decoupe) im.type = Image.Type.Sliced;
        return im;
    }
    public static Image Fond(Transform parent, string nom, Sprite sp, Color c)
    {
        var rt = Plein(parent, nom);
        var im = rt.gameObject.AddComponent<Image>(); im.sprite = sp; im.color = c; im.raycastTarget = false;
        return im;
    }

    public static TextMeshProUGUI Texte(Transform parent, string nom, string s, TMP_FontAsset police, float taille, Color c, TextAlignmentOptions align, Vector2 ancre, Vector2 pos, Vector2 boite)
    {
        var rt = Boite(parent, nom, ancre, ancre, pos, boite);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = police; t.fontSize = taille; t.color = c; t.alignment = align; t.text = s;
        t.raycastTarget = false; t.enableWordWrapping = true; t.overflowMode = TextOverflowModes.Overflow;
        return t;
    }

    // ---------------------------------------------------------------- sons d'interface (synthétisés)
    static readonly Dictionary<string, AudioClip> sons = new Dictionary<string, AudioClip>();
    static AudioSource source;

    static AudioClip Bip(string nom, float f0, float f1, float duree, float volume, bool carre = false, float f2 = 0f)
    {
        if (sons.TryGetValue(nom, out var c) && c) return c;
        const int R = 44100; int n = Mathf.CeilToInt(R * duree);
        var d = new float[n]; float ph = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            float f = f2 > 0f && t > 0.5f ? f2 : Mathf.Lerp(f0, f1, t);
            ph += 2f * Mathf.PI * f / R;
            float s = carre ? Mathf.Sign(Mathf.Sin(ph)) * 0.35f : Mathf.Sin(ph);
            s += 0.25f * Mathf.Sin(ph * 2f);                                // un peu de brillance
            float env = Mathf.Min(1f, i / (R * 0.004f)) * Mathf.Pow(1f - t, 1.6f);   // attaque courte, chute douce
            d[i] = s * env * volume;
        }
        c = AudioClip.Create("UI_" + nom, n, 1, R, false); c.SetData(d, 0); sons[nom] = c;
        return c;
    }

    public enum Son { Deplacer, Valider, Retour, Changer, Tic, Go, Pause }
    public static void Jouer(Son s)
    {
        if (!source)
        {
            var go = new GameObject("Interface_Sons") { hideFlags = HideFlags.HideAndDontSave };
            Object.DontDestroyOnLoad(go);
            source = go.AddComponent<AudioSource>(); source.playOnAwake = false; source.spatialBlend = 0f; source.ignoreListenerPause = true;
        }
        AudioClip c = s switch
        {
            Son.Deplacer => Bip("deplacer", 620f, 700f, 0.05f, 0.25f),
            Son.Valider => Bip("valider", 660f, 880f, 0.16f, 0.35f, false, 1320f),
            Son.Retour => Bip("retour", 520f, 330f, 0.12f, 0.3f),
            Son.Changer => Bip("changer", 760f, 820f, 0.06f, 0.28f, true),
            Son.Tic => Bip("tic", 600f, 600f, 0.14f, 0.35f, true),
            Son.Go => Bip("go", 880f, 1480f, 0.42f, 0.4f, true),
            _ => Bip("pause", 440f, 560f, 0.14f, 0.3f),
        };
        source.PlayOneShot(c);
    }
}
