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
        original = p.animator.transform.parent; origParent = original.parent;
        origLocalPos = original.localPosition; origLocalRot = original.localRotation; origLocalScale = original.localScale;
        var b = Bounds(original);
        bottomY = original.parent.InverseTransformPoint(new Vector3(b.center.x, b.min.y, b.center.z)).y;
        centerLocal = original.parent.InverseTransformPoint(b.center);
        height = p.height > 0f ? p.height : b.size.y;
        measured = true;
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
        Transform current = p.animator.transform.parent;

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
            var m = Instantiate(entry.modele, scaler, false); m.name = entry.nom + "_Modele";
            m.transform.localPosition = Vector3.zero;
            if (entry.rotationY != 0f) m.transform.Rotate(Vector3.up, entry.rotationY, Space.World);   // modèle exporté face à l'arrière
            foreach (var c in m.GetComponentsInChildren<Collider>()) Destroy(c);
            an = m.GetComponentInChildren<Animator>(); if (!an) an = m.AddComponent<Animator>();
            if (entry.controleur) an.runtimeAnimatorController = entry.controleur;
            if (entry.avatar) an.avatar = entry.avatar;
            an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            an.Update(0f);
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
    public static readonly string[] EnTravaux = { "Clic" };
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
