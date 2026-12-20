/*
 ToyIconeCle — icône 2D de la clé de remontage pour l'interface (19/12/2026).
 Le modèle 3D (Resources/Cles/Cle_Remontage) est rendu une seule fois dans une texture par une caméra cachée,
 sur un calque à part, loin sous la map. Si le rendu échoue, Get() rend null et l'UI dessine une clé simple.
*/
using UnityEngine;

public static class ToyIconeCle
{
    static Texture2D tex; static bool fait;
    const int Calque = 31, Taille = 256;

    /// À appeler hors OnGUI (Update) : prépare l'icône la première fois.
    public static void Preparer() { if (!fait) { fait = true; tex = Rendre(); } }
    public static Texture Get() => tex;

    static Texture2D Rendre()
    {
        var modele = Resources.Load<GameObject>("Cles/Cle_Remontage"); if (!modele) return null;
        var root = new GameObject("IconeCle_Rendu"); root.transform.position = new Vector3(0, -500, 0);
        GameObject camGo = null, lumGo = null; RenderTexture rt = null;
        try
        {
            var go = Object.Instantiate(modele, root.transform);
            go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.Euler(0, 0, -28f) * Quaternion.Euler(-90f, 0, 0);   // la clé est modélisée à plat : on la redresse, papillon face caméra
            var anim = go.GetComponent<Animation>(); if (anim) { anim.playAutomatically = false; anim.Stop(); }
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Calque;
            var rs = go.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) return null;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);

            camGo = new GameObject("IconeCle_Camera"); var c = camGo.AddComponent<Camera>();
            c.enabled = false; c.orthographic = true; c.orthographicSize = Mathf.Max(b.extents.x, b.extents.y) * 1.12f;
            c.transform.position = b.center + Vector3.back * (b.extents.z + 2f); c.transform.rotation = Quaternion.identity;
            c.nearClipPlane = 0.01f; c.farClipPlane = b.extents.z * 2f + 4f;
            c.cullingMask = 1 << Calque; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0, 0, 0, 0);
            c.allowHDR = false; c.allowMSAA = false;

            lumGo = new GameObject("IconeCle_Lumiere"); var l = lumGo.AddComponent<Light>();
            l.type = LightType.Directional; l.intensity = 1.15f; l.cullingMask = 1 << Calque; l.shadows = LightShadows.None;
            lumGo.transform.rotation = Quaternion.Euler(35f, 25f, 0f);

            rt = new RenderTexture(Taille, Taille, 24, RenderTextureFormat.ARGB32); c.targetTexture = rt;
            c.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var t2 = new Texture2D(Taille, Taille, TextureFormat.RGBA32, false) { name = "IconeCle", hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            t2.ReadPixels(new Rect(0, 0, Taille, Taille), 0, 0); t2.Apply(); RenderTexture.active = prev;
            c.targetTexture = null;
            // contrôle : au moins quelques pixels opaques, sinon on laisse l'UI dessiner la clé simple
            int op = 0; foreach (var p in t2.GetPixels32()) if (p.a > 40) op++;
            if (op < 200) { Object.Destroy(t2); return null; }
            return t2;
        }
        finally
        {
            Object.Destroy(root); if (camGo) Object.Destroy(camGo); if (lumGo) Object.Destroy(lumGo);
            if (rt) { rt.Release(); Object.Destroy(rt); }
        }
    }
}
