/*
 Clé secrète (K1 à K3 de chaque pièce) : elle tourne et flotte ; le jouet la ramasse en passant dessus.
 Le compte par pièce est affiché par ToyPartyManager.
 Visuel (11/12/2026) : la clé de remontage 3D (Resources/Cles/Cle_Remontage) remplace la sphère verte de blockout ;
 la sphère reste l'objet de jeu (déclencheur), seul son rendu est masqué.
*/
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
public class ToyKey : MonoBehaviour
{
    public string room = "";
    public string label = "Clé";
    [Tooltip("Largeur de la clé 3D dans le monde (m)")] public float tailleVisuel = 0.12f;
    [Tooltip("Halo doré autour de la clé")] public bool halo = true;
    public Color couleurHalo = new Color(1f, 0.78f, 0.3f, 0.55f);
    [Tooltip("Diamètre du halo (m)")] public float tailleHalo = 0.32f;
    static GameObject modele; static bool modeleCherche;
    static Material matHalo; static Texture2D texHalo;
    Transform visuel, support, haloT; Animation anim; MaterialPropertyBlock mpbHalo; Renderer haloR;
    float finCollecte = -1f;
    public static readonly Dictionary<string, (int got, int total)> Count = new Dictionary<string, (int, int)>();
    Vector3 basePos; bool taken; float vanish = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() => Count.Clear();
    void Start()
    {
        basePos = transform.position;
        if (!modeleCherche) { modele = Resources.Load<GameObject>("Cles/Cle_Remontage"); modeleCherche = true; }
        if (modele)
        {
            var mr = GetComponent<MeshRenderer>(); if (mr) mr.enabled = false;   // la sphère ne sert plus qu'à la détection
            // support : porte la taille (la sphère est à l'échelle 0,04) ; l'animation « Collect » anime la clé elle-même
            support = new GameObject("Cle_Support").transform;
            support.SetParent(transform, false);
            float s = transform.lossyScale.x > 1e-5f ? 1f / transform.lossyScale.x : 1f;
            support.localScale = Vector3.one * s * (tailleVisuel / 0.14f);               // le modèle fait 0,14 m de large
            visuel = Instantiate(modele, support).transform;
            visuel.name = "Cle_Remontage";
            anim = visuel.GetComponent<Animation>();
            if (anim) { anim.playAutomatically = false; anim.Stop(); }
            foreach (var col in visuel.GetComponentsInChildren<Collider>()) Destroy(col);
            foreach (var r in visuel.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        if (halo) CreerHalo();
        Count[room] = Count.TryGetValue(room, out var c) ? (c.got, c.total + 1) : (0, 1);
    }
    void OnTriggerEnter(Collider other)
    {
        if (taken || !other.GetComponentInParent<Proto25DPlayer>()) return;
        taken = true; var c = Count[room]; Count[room] = (c.got + 1, c.total);
        // animation de récupération du modèle (squash, étirement, envol en tourbillon)
        var clip = anim ? ClipCollect() : null;
        if (clip) { anim.Play(clip.name); finCollecte = Time.time + clip.length + 0.05f; }
        ToyPartyManager.Notify($"CLÉ ! {label}  ({c.got + 1}/{c.total})");
    }
    AnimationClip ClipCollect()
    {
        foreach (AnimationState st in anim) if (st.clip && st.clip.name.EndsWith("Collect")) return st.clip;
        return null;
    }

    void CreerHalo()
    {
        if (!texHalo)
        {
            const int S = 64;
            texHalo = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "HaloCle" };
            var px = new Color[S * S];
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float dx = x / (S - 1f) * 2f - 1f, dy = y / (S - 1f) * 2f - 1f, d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - d); a = a * a * (0.6f + 0.4f * a);                 // cœur doux, bord qui s'éteint
                px[y * S + x] = new Color(1f, 1f, 1f, a);
            }
            texHalo.SetPixels(px); texHalo.Apply(false, true);
        }
        if (!matHalo)
        {
            var sh = Shader.Find("Proto25D/RaiLumiere");                                       // additif, sans ombre ni profondeur
            if (!sh) return;
            matHalo = new Material(sh) { name = "HaloCle", mainTexture = texHalo };
            matHalo.SetFloat("_NearFade", 0.1f);
        }
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = "Cle_Halo"; Destroy(q.GetComponent<Collider>());
        haloT = q.transform; haloT.SetParent(transform, false);
        haloR = q.GetComponent<Renderer>(); haloR.sharedMaterial = matHalo;
        haloR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; haloR.receiveShadows = false;
        mpbHalo = new MaterialPropertyBlock();
    }

    void MajHalo(float force, float echelle)
    {
        if (!haloT) return;
        var cam = Camera.main;
        if (cam) haloT.rotation = Quaternion.LookRotation(haloT.position - cam.transform.position, Vector3.up);
        float s = transform.lossyScale.x > 1e-5f ? 1f / transform.lossyScale.x : 1f;
        haloT.localScale = Vector3.one * s * tailleHalo * echelle;
        var c = couleurHalo; c.a *= force;
        mpbHalo.SetColor("_Color", c); haloR.SetPropertyBlock(mpbHalo);
    }

    void Update()
    {
        transform.Rotate(Vector3.up, 120f * Time.deltaTime, Space.World);
        if (!taken)
        {
            transform.position = basePos + Vector3.up * Mathf.Sin(Time.time * 3f) * 0.01f;
            MajHalo(0.8f + 0.2f * Mathf.Sin(Time.time * 4.2f), 1f);                          // halo qui respire
            return;
        }
        if (finCollecte > 0f)
        {
            // le modèle joue « Collect » ; le halo éclate puis s'éteint
            float k = 1f - Mathf.Clamp01((finCollecte - Time.time) / 0.45f);
            MajHalo(1.6f * (1f - k), 1f + 1.8f * k);
            transform.position += Vector3.up * Time.deltaTime * 0.12f;
            if (Time.time >= finCollecte) gameObject.SetActive(false);
            return;
        }
        MajHalo(vanish, 1f + (1f - vanish));
        vanish = Mathf.MoveTowards(vanish, 0f, Time.deltaTime * 4f);
        transform.position += Vector3.up * Time.deltaTime * 0.3f; transform.localScale = Vector3.one * vanish * 0.04f;
        if (visuel) visuel.Rotate(Vector3.up, 600f * Time.deltaTime, Space.World);   // (sans animation) tourbillon en disparaissant
        if (vanish <= 0f) gameObject.SetActive(false);
    }
}
