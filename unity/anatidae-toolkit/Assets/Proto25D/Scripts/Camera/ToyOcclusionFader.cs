/*
 Lisibilité du premier plan : un meuble ou un jouet du décor qui passe entre la caméra et un perso devient
 « troué » (trame de Bayer, shader Proto25D/LitDither), d'autant plus qu'il est proche de l'objectif.
 Les murs et cloisons ne sont jamais effacés (ils bornent déjà le recul de la caméra).

 Fonctionnement : SphereCast de la caméra vers chaque jouet sur les collisions caméra (calque 30). Les renderers
 touchés reçoivent temporairement une copie « dither » de leurs matériaux ; l'opacité glisse vers sa cible, puis
 les matériaux d'origine sont remis quand l'objet redevient opaque (aucun coût hors occlusion).
*/
using System.Collections.Generic;
using UnityEngine;

public class ToyOcclusionFader : MonoBehaviour
{
    public Camera cam;
    [Tooltip("Rayon du SphereCast (m) : un peu plus large que le jouet")] public float radius = 0.07f;
    [Tooltip("Opacité mini d'un objet tout près de l'objectif")] public float minFade = 0.12f;
    [Tooltip("Opacité d'un objet juste devant le jouet")] public float nearPlayerFade = 0.45f;
    [Tooltip("Vitesse de fondu (par seconde)")] public float fadeSpeed = 4f;

    class Entry { public Renderer r; public Material[] original, dithered; public float fade = 1f, target = 1f; }
    readonly Dictionary<Renderer, Entry> entries = new Dictionary<Renderer, Entry>();
    readonly Dictionary<Material, Material> ditherCache = new Dictionary<Material, Material>();
    readonly RaycastHit[] hits = new RaycastHit[32];
    [Tooltip("Proto25D/LitDither (référencé ici pour être inclus dans le build)")] public Shader ditherShader;
    MaterialPropertyBlock mpb; static readonly int FadeId = Shader.PropertyToID("_Fade");

    void Awake()
    {
        if (!ditherShader) ditherShader = Shader.Find("Proto25D/LitDither");
        mpb = new MaterialPropertyBlock();
        if (!cam) cam = Camera.main;
        ToyCameraColliders.EnsureBuilt();
    }

    // pendant le fondu d'un rail à l'autre (passage de porte), la caméra traverse un mur : on l'efface aussi
    static bool WallsToo => ToyCameraManager.Instance && ToyCameraManager.Instance.Blending;

    void LateUpdate()
    {
        if (!cam || !ditherShader) return;
        if (mpb == null) mpb = new MaterialPropertyBlock();     // (rechargement de scripts en Play)
        foreach (var e in entries.Values) e.target = 1f;
        Vector3 o = cam.transform.position;
        foreach (var p in Proto25DPlayer.All)
        {
            Vector3 chest = p.transform.position + Vector3.up * 0.08f;
            Vector3 d = chest - o; float len = d.magnitude;
            if (len < 0.05f) continue;
            int n = Physics.SphereCastNonAlloc(o, radius, d / len, hits, len - 0.06f, ToyCameraColliders.SceneMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var col = hits[i].collider; if (!col || (ToyCameraColliders.IsWall(col) && !WallsToo)) continue;
                // plus l'objet est proche de l'objectif, plus il s'efface (dither piloté par la distance)
                Fade(col, Mathf.Clamp01(hits[i].distance / Mathf.Max(0.01f, len)));
            }
            // un objet qui CONTIENT la caméra n'est pas vu par le SphereCast : on le teste à part
            int m = Physics.OverlapSphereNonAlloc(o, radius * 0.5f, inside, ToyCameraColliders.SceneMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < m; i++) if (inside[i] && (!ToyCameraColliders.IsWall(inside[i]) || WallsToo)) Fade(inside[i], 0f);
        }
        var done = new List<Renderer>();
        foreach (var e in entries.Values)
        {
            if (!e.r) { done.Add(e.r); continue; }
            e.fade = Mathf.MoveTowards(e.fade, e.target, fadeSpeed * Time.deltaTime);
            if (e.fade >= 0.999f && e.target >= 1f) { e.r.sharedMaterials = e.original; e.r.SetPropertyBlock(null); done.Add(e.r); continue; }
            if (e.r.sharedMaterial != e.dithered[0]) e.r.sharedMaterials = e.dithered;
            e.r.GetPropertyBlock(mpb); mpb.SetFloat(FadeId, e.fade); e.r.SetPropertyBlock(mpb);
        }
        foreach (var r in done) entries.Remove(r);
    }

    readonly Collider[] inside = new Collider[8];
    void Fade(Collider col, float k)
    {
        var r = col.GetComponent<Renderer>(); if (!r || r is SkinnedMeshRenderer) return;
        if (r.GetComponentInParent<Proto25DPlayer>()) return;
        if (!entries.TryGetValue(r, out var e)) { e = new Entry { r = r, original = r.sharedMaterials }; e.dithered = MakeDithered(e.original); entries[r] = e; }
        e.target = Mathf.Min(e.target, Mathf.Lerp(minFade, nearPlayerFade, k));
    }

    Material[] MakeDithered(Material[] src)
    {
        var res = new Material[src.Length];
        for (int i = 0; i < src.Length; i++)
        {
            var m = src[i]; if (!m) continue;
            if (!ditherCache.TryGetValue(m, out var dm))
            {
                dm = new Material(ditherShader) { name = m.name + " (dither)" };
                if (m.HasProperty("_BaseMap")) { dm.SetTexture("_BaseMap", m.GetTexture("_BaseMap")); dm.SetTextureScale("_BaseMap", m.GetTextureScale("_BaseMap")); dm.SetTextureOffset("_BaseMap", m.GetTextureOffset("_BaseMap")); }
                if (m.HasProperty("_BaseColor")) dm.SetColor("_BaseColor", m.GetColor("_BaseColor"));
                if (m.HasProperty("_Smoothness")) dm.SetFloat("_Smoothness", m.GetFloat("_Smoothness"));
                if (m.HasProperty("_Metallic")) dm.SetFloat("_Metallic", m.GetFloat("_Metallic"));
                if (m.HasProperty("_EmissionColor") && m.IsKeywordEnabled("_EMISSION")) dm.SetColor("_EmissionColor", m.GetColor("_EmissionColor"));
                if (m.HasProperty("_EmissionMap") && m.GetTexture("_EmissionMap")) dm.SetTexture("_EmissionMap", m.GetTexture("_EmissionMap"));
                ditherCache[m] = dm;
            }
            res[i] = dm;
        }
        return res;
    }

    void OnDisable()
    {
        foreach (var e in entries.Values) if (e.r) { e.r.sharedMaterials = e.original; e.r.SetPropertyBlock(null); }
        entries.Clear();
    }
}
