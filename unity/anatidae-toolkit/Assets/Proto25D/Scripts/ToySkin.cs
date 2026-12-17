/*
 ToySkin — choix du personnage jouable (11/12/2026) : Cosmo, Clic, Banane Agent, DuckBot.
 La liste vient de Resources/ToySkins (ToySkinList, rempli par le menu « 9. Persos jouables »).
 Changer de perso remplace le modèle sous le Pivot du joueur (même taille de 0,15 m, pieds au même endroit),
 branche son Animator (contrôleur de Cosmo surchargé avec les animations du perso) et relance la recherche des os
 des scripts de « jus » (ToyProcedural, ToyPersonality, ToyGrappleFx). La physique ne change pas.
 Touches : F4 = perso du J1, F5 = perso du J2 (ToyPartyManager). Le choix est gardé (PlayerPrefs).
*/
using UnityEngine;

[DisallowMultipleComponent]
public class ToySkin : MonoBehaviour
{
    public int index = -1;                       // -1 = modèle d'origine de la scène (Cosmo)
    Proto25DPlayer p;
    Transform original, origParent;                          // l'échelle d'origine (Cosmo), rangée quand un autre perso est porté
    Vector3 origLocalPos; Quaternion origLocalRot; Vector3 origLocalScale;
    float bottomY, height; Vector3 centerLocal; bool measured;
    static Transform rangement;

    public static ToySkinList List => list ? list : (list = Resources.Load<ToySkinList>("ToySkins"));
    static ToySkinList list;
    public static int Count => List ? List.persos.Length : 0;
    public string Nom => List && index >= 0 && index < Count ? List.persos[index].nom : "Cosmo";

    void Awake() { p = GetComponent<Proto25DPlayer>(); }

    void Measure()
    {
        if (measured || !p || !p.animator) return;
        original = Top(p.animator.transform); origParent = original.parent;
        origLocalPos = original.localPosition; origLocalRot = original.localRotation; origLocalScale = original.localScale;
        var b = Bounds(original);
        bottomY = original.parent.InverseTransformPoint(new Vector3(b.center.x, b.min.y, b.center.z)).y;
        centerLocal = original.parent.InverseTransformPoint(b.center);
        height = p.height > 0f ? p.height : b.size.y;
        foreach (var t in original.GetComponentsInChildren<Transform>(true))   // repère : le dos de Cosmo (sac à dos)
            if (t.name == "Backpack" && BackDir(original, out var d)) { cosmoBack = d; hasCosmoBack = true; break; }
        measured = true;
    }

    // ------------------------------------------------------------------ sens du modèle (17/12/2026)
    // Le dos du jouet (sac à dos de Cosmo, clé de remontage des autres) doit être du même côté que celui de Cosmo,
    // mesuré dans le repère du Pivot (indépendant du sens de course). Sinon le perso court à reculons : on le retourne.
    static Vector3 cosmoBack; static bool hasCosmoBack;
    static readonly string[] BackParts = { "Backpack", "WindKey", "Key", "Cle_Rondelle", "Cle_Pivot", "Cle_Dos" };
    bool BackDir(Transform root, out Vector3 dir)
    {
        dir = Vector3.zero;
        Transform torso = null, back = null;
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (!torso && t.name == "Torso") torso = t;
            if (!back) foreach (var n in BackParts) if (t.name == n) { back = t; break; }
        }
        if (!torso || !back || !p.pivot) return false;
        var bb = back.GetComponent<Renderer>(); var tb = torso.GetComponent<Renderer>();
        Vector3 bp = bb ? bb.bounds.center : back.position, tp = tb ? tb.bounds.center : torso.position;
        dir = p.pivot.InverseTransformDirection(bp - tp); dir.y = 0f;
        if (dir.sqrMagnitude < 1e-8f) return false;
        dir.Normalize(); return true;
    }

    /// Objet le plus haut du modèle porté, juste sous le Pivot (échelle, puis orientation, puis modèle animé).
    Transform Top(Transform t)
    {
        Transform stop = origParent ? origParent : p.pivot;
        for (var x = t; x; x = x.parent) if (x.parent == stop) return x;
        return t.parent;
    }

    static Bounds Bounds(Transform t)
    {
        var rs = t.GetComponentsInChildren<Renderer>();
        Bounds b = new Bounds(t.position, Vector3.zero); bool f = false;
        foreach (var r in rs)
        {
            if (r is LineRenderer || r is ParticleSystemRenderer || r.name.Contains("Outline")) continue;
            if (!f) { b = r.bounds; f = true; } else b.Encapsulate(r.bounds);
        }
        return b;
    }

    /// Porte le perso n° i de la liste (Cosmo = celui dont le nom est « Cosmo » : on remet le modèle d'origine).
    public void Apply(int i)
    {
        if (!p) p = GetComponent<Proto25DPlayer>();
        if (!List || Count == 0 || !p || !p.animator) return;
        i = ((i % Count) + Count) % Count;
        if (Locked(i)) { int c = IndexOf("Cosmo"); if (!Locked(c)) i = c; else for (int k = 0; k < Count && Locked(i); k++) i = (i + 1) % Count; }
        Measure();
        var entry = List.persos[i];
        var pivotParent = origParent ? origParent : p.pivot;      // (l'original peut être rangé ailleurs)
        Transform current = Top(p.animator.transform);

        // range le modèle porté (l'original est gardé, les autres sont détruits)
        if (current == original && index < 0 && entry.nom == "Cosmo") { index = i; return; }   // Cosmo d'origine déjà porté
        if (current == original)
        {
            if (!entry.modele) { index = i; return; }          // Cosmo déjà porté
            if (!rangement) { var g = new GameObject("Persos_Ranges (inactif)"); g.SetActive(false); rangement = g.transform; }   // hors du joueur : ses os ne sont plus trouvés
            original.SetParent(rangement, false);
        }
        else if (current) { current.SetParent(null); Destroy(current.gameObject); }

        Transform scaler; Animator an;
        if (!entry.modele)
        {
            scaler = original; scaler.SetParent(pivotParent, false);
            scaler.localPosition = origLocalPos; scaler.localRotation = origLocalRot; scaler.localScale = origLocalScale;
            an = scaler.GetComponentInChildren<Animator>(true);
        }
        else
        {
            scaler = new GameObject("Echelle_0.15m_" + entry.nom).transform;
            scaler.SetParent(pivotParent, false);
            scaler.localRotation = origLocalRot; scaler.localPosition = Vector3.zero; scaler.localScale = Vector3.one;
            // demi-tour (modèle exporté face à l'arrière) posé sur un objet intermédiaire : l'Animator réécrit à chaque image
            // la rotation de la racine du modèle (le nœud racine du FBX y est fusionné), un Rotate dessus était effacé
            // et DuckBot / Clic couraient à reculons (17/12/2026)
            var orient = new GameObject("Orientation_" + entry.nom).transform;
            orient.SetParent(scaler, false);
            if (entry.rotationY != 0f) orient.localRotation = Quaternion.AngleAxis(entry.rotationY, scaler.InverseTransformDirection(pivotParent.up));
            var m = Instantiate(entry.modele, orient, false); m.name = entry.nom + "_Modele";
            m.transform.localPosition = Vector3.zero;
            foreach (var c in m.GetComponentsInChildren<Collider>()) Destroy(c);
            an = m.GetComponentInChildren<Animator>(); if (!an) an = m.AddComponent<Animator>();
            if (entry.controleur) an.runtimeAnimatorController = entry.controleur;
            if (entry.avatar) an.avatar = entry.avatar;
            an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            an.Update(0f);
            if (hasCosmoBack && BackDir(m.transform, out var back))
            {
                float dot = Vector3.Dot(back, cosmoBack);
                if (dot < 0f) orient.localRotation = Quaternion.AngleAxis(180f, scaler.InverseTransformDirection(pivotParent.up)) * orient.localRotation;
            }
            // même hauteur que Cosmo, pieds et centre au même endroit
            var b = Bounds(scaler);
            float k = b.size.y > 1e-5f ? height / b.size.y * entry.echelle : 1f;
            scaler.localScale = Vector3.one * k;
            b = Bounds(scaler);
            Vector3 cl = pivotParent.InverseTransformPoint(b.center);
            float by = pivotParent.InverseTransformPoint(new Vector3(b.center.x, b.min.y, b.center.z)).y;
            scaler.localPosition += new Vector3(centerLocal.x - cl.x, bottomY - by, centerLocal.z - cl.z);
            foreach (var r in m.GetComponentsInChildren<Renderer>())
                r.shadowCastingMode = r.name.Contains("Outline") ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
        }
        p.animator = an; p.anim = null;
        index = i;
        Rebind(scaler, an);
    }

    void Rebind(Transform scaler, Animator an)
    {
        var proc = GetComponent<ToyProcedural>();
        if (proc) { proc.enabled = false; proc.Setup(p, an.transform); proc.enabled = true; }
        var pers = GetComponent<ToyPersonality>(); if (pers) pers.FindBones();
        var fx = GetComponent<ToyGrappleFx>(); if (fx) fx.FindBones();
        p.SendMessage("OnSkinChanged", SendMessageOptions.DontRequireReceiver);
    }

    /// Persos « en travaux » : visibles au choix du jouet mais pas jouables pour l'instant (11/12/2026 : Clic).
    public static readonly string[] EnTravaux = { };   // 17/12/2026 : Clic (le singe) devient jouable
    public static bool Locked(int i) => List && i >= 0 && i < Count && System.Array.IndexOf(EnTravaux, List.persos[i].nom) >= 0;
    public void Next(int step = 1)
    {
        int i = index < 0 ? IndexOf("Cosmo") : index, s = step == 0 ? 1 : (int)Mathf.Sign(step);
        for (int k = 0; k < Count; k++) { i = (((i + s) % Count) + Count) % Count; if (!Locked(i)) break; }
        Apply(i); Save();
    }
    public static int IndexOf(string nom)
    {
        if (!List) return 0;
        for (int i = 0; i < Count; i++) if (List.persos[i].nom == nom) return i;
        return 0;
    }
    public void Save() { if (p) { PlayerPrefs.SetInt("OUT_Perso_J" + (p.playerIndex + 1), index); PlayerPrefs.Save(); } }
    public static int Saved(int playerIndex, int fallback) => PlayerPrefs.GetInt("OUT_Perso_J" + (playerIndex + 1), fallback);
}
