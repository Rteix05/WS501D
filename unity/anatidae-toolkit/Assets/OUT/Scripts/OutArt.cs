using TMPro;
using UnityEngine;
using UnityEngine.UI;

/*
 Style B4 « comics 2D » de la maquette Figma : aplats, contours noirs épais, ombres dures, trames.
 Tous les sprites sont générés par code (pas d'assets à importer).
*/
public static class OutArt
{
    // Palette B4
    public static readonly Color Yellow = Hex("#FFE600");
    public static readonly Color Red = Hex("#E63946");
    public static readonly Color Black = Hex("#111111");
    public static readonly Color White = Hex("#F5F5F5");
    public static readonly Color Blue = Hex("#3A86FF");
    public static readonly Color[] PlayerColors = { Hex("#E63946"), Hex("#3A86FF"), Hex("#2BB673"), Hex("#9B5DE5") };   // P1 à P4 (docs/UI.md)

    public static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

    static Sprite square, circle, diamond, teeth, halftone, gradientH;
    static Material spriteMat;
    static TMP_FontAsset bangers, archivo;

    public static Sprite Square => square ??= MakeSquare();
    public static Sprite Circle => circle ??= MakeCircle(64);
    public static Sprite Diamond => diamond ??= MakeDiamond(64);
    public static Sprite Teeth => teeth ??= MakeTeeth();
    public static Sprite Halftone => halftone ??= MakeHalftone(512, 24);
    public static Sprite GradientH => gradientH ??= MakeGradient();

    public static TMP_FontAsset Bangers => bangers ??= Resources.Load<TMP_FontAsset>("Fonts/Bangers SDF");
    public static TMP_FontAsset Archivo => archivo ??= Resources.Load<TMP_FontAsset>("Fonts/ArchivoBlack SDF");

    // Matériau des sprites (pris sur un SpriteRenderer : toujours inclus dans le build)
    public static Material SpriteMaterial
    {
        get {
            if (spriteMat == null) {
                var go = new GameObject("tmp");
                spriteMat = go.AddComponent<SpriteRenderer>().sharedMaterial;
                Object.Destroy(go);
            }
            return spriteMat;
        }
    }

    // ---------- Génération de textures ----------
    static Texture2D NewTex(int w, int h)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        return t;
    }

    static Sprite MakeSquare()
    {
        var t = NewTex(4, 4); t.filterMode = FilterMode.Point;
        var px = new Color[16]; for (int i = 0; i < 16; i++) px[i] = Color.white;
        t.SetPixels(px); t.Apply();
        return Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(.5f, .5f), 4);
    }

    static Sprite MakeCircle(int s)
    {
        var t = NewTex(s, s); float r = s / 2f;
        for (int y = 0; y < s; y++) for (int x = 0; x < s; x++) {
            float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(r, r));
            t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(r - d)));
        }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(.5f, .5f), s);
    }

    static Sprite MakeDiamond(int s)
    {
        var t = NewTex(s, s); float r = s / 2f;
        for (int y = 0; y < s; y++) for (int x = 0; x < s; x++) {
            float d = Mathf.Abs(x + .5f - r) + Mathf.Abs(y + .5f - r);
            t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(r - d)));
        }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(.5f, .5f), s);
    }

    // Dents blanches sous les plafonds accrochables (1 dent = 1 unité, à répéter en Tiled)
    static Sprite MakeTeeth()
    {
        int w = 32, h = 16;
        var t = NewTex(w, h); t.wrapMode = TextureWrapMode.Repeat;
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) {
            float edge = h * (1f - Mathf.Abs((x + .5f) / w * 2f - 1f));   // triangle pointe en bas
            t.SetPixel(x, y, (h - 1 - y) < edge ? Color.white : Color.clear);
        }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(.5f, 1f), 32, 0, SpriteMeshType.FullRect);
    }

    // Trame de points rouges qui grossissent vers le bas
    static Sprite MakeHalftone(int s, int step)
    {
        var t = NewTex(s, s);
        var clear = new Color[s * s]; t.SetPixels(clear);
        for (int cy = step / 2; cy < s; cy += step)
            for (int cx = (cy / step % 2) * step / 2; cx < s; cx += step) {
                float r = Mathf.Lerp(1.5f, step * .42f, 1f - (float)cy / s);
                for (int y = (int)(cy - r - 1); y <= cy + r + 1; y++)
                    for (int x = (int)(cx - r - 1); x <= cx + r + 1; x++) {
                        if (x < 0 || y < 0 || x >= s || y >= s) continue;
                        float a = Mathf.Clamp01(r - Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy)));
                        if (a > 0) t.SetPixel(x, y, new Color(1, 1, 1, a));
                    }
            }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(.5f, .5f), s / 8f);
    }

    static Sprite MakeGradient()
    {
        var t = NewTex(256, 1);
        for (int x = 0; x < 256; x++) t.SetPixel(x, 0, new Color(1, 1, 1, Mathf.Pow(1f - x / 255f, 1.6f)));
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, 256, 1), new Vector2(0, .5f), 1);
    }

    // ---------- Monde ----------
    public static SpriteRenderer Box(string name, Transform parent, Vector2 center, Vector2 size, Color color, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = center;
        go.transform.localScale = new Vector3(size.x, size.y, 1);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Square; sr.color = color; sr.sortingOrder = order;
        return sr;
    }

    public static SpriteRenderer SpriteObj(string name, Transform parent, Sprite sprite, Vector2 pos, float scale, Color color, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = Vector3.one * scale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite; sr.color = color; sr.sortingOrder = order;
        return sr;
    }

    // Aplat avec contour noir et ombre portée dure (décalée en bas à droite)
    public static Transform OutlinedBox(string name, Transform parent, Vector2 center, Vector2 size, Color fill, int order, float outline = .12f, float shadow = .2f)
    {
        var root = new GameObject(name).transform;
        root.SetParent(parent, false);
        root.localPosition = center;
        if (shadow > 0) Box("shadow", root, new Vector2(shadow, -shadow), size + Vector2.one * outline * 2, Black, order - 2);
        Box("outline", root, Vector2.zero, size + Vector2.one * outline * 2, Black, order - 1);
        Box("fill", root, Vector2.zero, size, fill, order);
        return root;
    }

    public static TextMeshPro WorldText(string text, Transform parent, Vector2 pos, float size, Color color, int order, bool bangers = true)
    {
        var go = new GameObject("txt");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        var t = go.AddComponent<TextMeshPro>();
        t.font = bangers ? Bangers : Archivo;
        t.text = text; t.fontSize = size * 10f; t.color = color;   // size = hauteur en unités monde
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.outlineWidth = .25f; t.outlineColor = Black;
        t.sortingOrder = order;
        return t;
    }

    // ---------- UI ----------
    public static RectTransform UIRect(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(.5f, .5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    public static Image UIImage(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color color, Sprite sprite = null)
    {
        var img = UIRect(name, parent, anchor, pos, size).gameObject.AddComponent<Image>();
        img.color = color; img.sprite = sprite; img.raycastTarget = false;
        return img;
    }

    // Case de BD : ombre noire dure + contour noir + aplat
    public static RectTransform UIPanel(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color fill, float outline = 6, float shadow = 10)
    {
        var root = UIRect(name, parent, anchor, pos, size);
        if (shadow > 0) UIImage("shadow", root, new Vector2(.5f, .5f), new Vector2(shadow, -shadow), size + Vector2.one * outline * 2, Black);
        UIImage("outline", root, new Vector2(.5f, .5f), Vector2.zero, size + Vector2.one * outline * 2, Black);
        UIImage("fill", root, new Vector2(.5f, .5f), Vector2.zero, size, fill);
        return root;
    }

    public static TextMeshProUGUI UIText(string text, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, float fontSize, Color color, bool bangers = true, float outline = 0f, TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        var t = UIRect("txt", parent, anchor, pos, size).gameObject.AddComponent<TextMeshProUGUI>();
        t.font = bangers ? Bangers : Archivo;
        t.text = text; t.fontSize = fontSize; t.color = color;
        t.alignment = align; t.textWrappingMode = TextWrappingModes.NoWrap; t.raycastTarget = false;
        if (outline > 0) { t.outlineWidth = outline; t.outlineColor = Black; }
        return t;
    }

    // Gros titre façon logo OUT! : blanc, contour noir, ombre rouge puis noire
    public static RectTransform UITitle(string text, Transform parent, Vector2 anchor, Vector2 pos, float fontSize, Color fill, Color shadow)
    {
        var root = UIRect("title", parent, anchor, pos, new Vector2(1600, fontSize * 1.3f));
        float d = fontSize * .06f;
        UIText(text, root, new Vector2(.5f, .5f), new Vector2(d * 2, -d * 2), root.sizeDelta, fontSize, Black, true, .3f);
        UIText(text, root, new Vector2(.5f, .5f), new Vector2(d, -d), root.sizeDelta, fontSize, shadow, true, .3f);
        UIText(text, root, new Vector2(.5f, .5f), Vector2.zero, root.sizeDelta, fontSize, fill, true, .3f);
        return root;
    }
}
