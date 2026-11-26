using System;
using UnityEngine;

/*
 Fond « désert au coucher du soleil » de la carte V5 (même dessin que la maquette Figma, page Map).
 Données : Resources/OutDesert.json, exporté par Assets/OUT/Editor/export_desert.py.txt
 (ciel en dégradé, soleil + halo + trame, 5 couches de plateaux / collines / cactus en triangles,
 en px d'un écran 1920×1080, y vers le bas ; les couches font 2 écrans de large et se répètent sans couture).
 Le fond suit la caméra et garde la même composition quel que soit le zoom ; chaque couche défile
 à sa vitesse (parallaxe 0,1 au loin → 0,7 au premier plan), le soleil reste fixe.
*/
public class OutDesert : MonoBehaviour
{
    [Serializable] class Layer { public string color; public float par; public float[] tris; }
    [Serializable] class Data
    {
        public float w, h, tile, sunX, sunY, sunR, haloR;
        public string[] sky;
        public string sun, glow;
        public float[] dots;
        public Layer[] layers;
    }

    const float RefOrtho = 17f;     // zoom de référence : vitesse de défilement des couches
    Data d;
    Transform[] layerT;
    float pxPerUnit;

    public static OutDesert Create()
    {
        var json = Resources.Load<TextAsset>("OutDesert");
        if (json == null) { Debug.LogError("OutDesert : Resources/OutDesert.json introuvable."); return null; }
        var go = new GameObject("Fond désert");
        var desert = go.AddComponent<OutDesert>();
        desert.d = JsonUtility.FromJson<Data>(json.text);
        desert.Build();
        return desert;
    }

    // px de l'écran de référence (y vers le bas) → coordonnées locales (centre de l'écran = 0, y vers le haut)
    Vector3 P(float x, float y) => new(x - d.w / 2f, d.h / 2f - y, 0);

    void Build()
    {
        pxPerUnit = d.h / (2f * RefOrtho);
        // Ciel : bandes en dégradé, plus larges que l'écran (écrans plus larges que 16:9)
        var sky = new Mesh();
        int n = d.sky.Length;
        var v = new Vector3[n * 2]; var c = new Color[n * 2]; var t = new int[(n - 1) * 6];
        for (int i = 0; i < n; i++) {
            float y = d.h * i / (n - 1);
            v[2 * i] = P(-d.w, i == 0 ? -d.h : y); v[2 * i + 1] = P(2 * d.w, i == 0 ? -d.h : y);
            if (i == n - 1) { v[2 * i] = P(-d.w, 2 * d.h); v[2 * i + 1] = P(2 * d.w, 2 * d.h); }
            c[2 * i] = c[2 * i + 1] = OutArt.Hex(d.sky[i]);
        }
        for (int i = 0; i < n - 1; i++) {
            int a = 2 * i;
            t[6 * i] = a; t[6 * i + 1] = a + 2; t[6 * i + 2] = a + 1;
            t[6 * i + 3] = a + 1; t[6 * i + 4] = a + 2; t[6 * i + 5] = a + 3;
        }
        sky.vertices = v; sky.colors = c; sky.triangles = t;
        Add("Ciel", transform, sky, -40);
        // Halo (dégradé radial transparent) et soleil
        Add("Halo", transform, Disc(d.sunX, d.sunY, d.haloR, OutArt.Hex(d.glow) * new Color(1, 1, 1, .9f), OutArt.Hex(d.glow) * new Color(1, 1, 1, 0)), -39);
        Add("Soleil", transform, Disc(d.sunX, d.sunY, d.sunR, OutArt.Hex(d.sun), OutArt.Hex(d.sun)), -38);
        Add("Trame du soleil", transform, Tris(d.dots, OutArt.Hex(d.glow)), -37);
        // Couches en parallaxe, chacune en 3 copies côte à côte (défilement sans couture)
        layerT = new Transform[d.layers.Length];
        for (int i = 0; i < d.layers.Length; i++) {
            var L = d.layers[i];
            var lt = new GameObject($"Couche {i + 1} (parallaxe {L.par})").transform;
            lt.SetParent(transform, false);
            var mesh = Tris(L.tris, OutArt.Hex(L.color));
            for (int k = -1; k <= 1; k++) {
                var copy = Add("tuile", lt, mesh, -36 + i);
                copy.localPosition = new Vector3(k * d.tile, 0, 0);
            }
            layerT[i] = lt;
        }
    }

    Mesh Disc(float cx, float cy, float r, Color center, Color edge)
    {
        const int seg = 64;
        var v = new Vector3[seg + 1]; var c = new Color[seg + 1]; var t = new int[seg * 3];
        v[0] = P(cx, cy); c[0] = center;
        for (int i = 0; i < seg; i++) {
            float a = 2 * Mathf.PI * i / seg;
            v[i + 1] = P(cx + r * Mathf.Cos(a), cy + r * Mathf.Sin(a)); c[i + 1] = edge;
            t[3 * i] = 0; t[3 * i + 1] = 1 + (i + 1) % seg; t[3 * i + 2] = 1 + i;
        }
        var m = new Mesh { vertices = v, colors = c, triangles = t };
        return m;
    }

    Mesh Tris(float[] p, Color col)
    {
        int nv = p.Length / 2;
        var v = new Vector3[nv]; var c = new Color[nv]; var t = new int[nv];
        for (int i = 0; i < nv; i++) { v[i] = P(p[2 * i], p[2 * i + 1]); c[i] = col; t[i] = i; }
        // triangles dans les deux sens d'enroulement : on les rend tous visibles quel que soit leur sens
        for (int i = 0; i + 2 < nv; i += 3) {
            Vector3 a = v[t[i]], b = v[t[i + 1]], e = v[t[i + 2]];
            if ((b.x - a.x) * (e.y - a.y) - (b.y - a.y) * (e.x - a.x) > 0) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
        }
        var m = new Mesh { indexFormat = nv > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
        m.vertices = v; m.colors = c; m.triangles = t;
        return m;
    }

    static Transform Add(string name, Transform parent, Mesh mesh, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = OutArt.SpriteMaterial;
        mr.sortingOrder = order;
        return go.transform;
    }

    // Appelé chaque image par OutGame : le fond suit la caméra, chaque couche défile à sa vitesse
    public void Follow(Camera cam, float camX)
    {
        var p = cam.transform.position;
        transform.position = new Vector3(p.x, p.y, 0);
        transform.localScale = Vector3.one * (2f * cam.orthographicSize / d.h);
        for (int i = 0; i < layerT.Length; i++) {
            float s = Mathf.Repeat(camX * d.layers[i].par * pxPerUnit, d.tile);
            layerT[i].localPosition = new Vector3(-s, 0, 0);
        }
    }
}
