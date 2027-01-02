/*
 ToyCamionPoubelle — camion poubelle de la rue du chapitre 2 (29/12/2026, refait le 30/12). Modèle et animations : Rafael
 (blender/GarbageTruck_RobloxRig.glb -> blender/export_camion.py -> Boss/GarbageTruck/GarbageTruck@Rolling|ThrowGarbage.fbx),
 placé par le menu « 10. Chapitre 2 » AU MILIEU DE LA CHAUSSÉE (vidée de ses objets), 7,8 m devant le centre du cadre.
 Il est solide (on ne le traverse pas). Sans le modèle, le camion de déménagement de Mathis sert de remplaçant.

 Le camion roule devant le cadre : Rolling en boucle (roues à la vitesse du camion), léger tangage, fumée d'échappement.

 JETS DE DÉCHETS (toutes les 2,8 → 1,6 s, parfois en salve de 2-3) :
   Le clip ThrowGarbage fait voler TOUS les déchets de la benne : on fige leur pose (benne pleine), et seul le déchet
   lancé quitte la benne — c'est la vraie pièce du modèle (même taille, même place), cachée dans la benne puis
   « rechargée » en douceur quelques secondes plus tard.
   1. un cercle rouge au sol suit le jouet de tête ; 2. la benne bascule, le déchet part en tir balistique en tournant,
   son ombre grossit ; 3. impact (écrasement, poussière, éclats, son). Sac : s'affale (obstacle plein) ; carton : un
   rebond puis plein ; canette / bouteille : rebondit puis roule vers les jouets. Des petits morceaux volent sur les côtés.
 ENCOMBRANTS À GLISSER (toutes les ~7 s, parfois 2-3 à la suite) : un vieux radiateur ou un meuble bas sur pieds tombe
   de la benne et se pose DEBOUT sur ses pieds : 11 cm de vide dessous (le jouet glissé fait 7 cm, debout 15 cm),
   trop haut pour un double saut. Une bande orange au sol prévient. Seuls les pieds sont aux bords, hors du couloir.
 Rien ne disparaît sous les yeux : les objets au sol sont retirés une fois sortis du cadre, derrière la caméra.
 Un déchet qui tombe sur un jouet ou qui le percute : -1 PV et petit recul (le dernier PV : règle de la rue).
*/
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ToyCamionPoubelle : MonoBehaviour
{
    [Tooltip("Modèle du camion (parent qui avance)")] public Transform visuel;
    [Tooltip("Animator du camion (clips Rolling et ThrowGarbage)")] public Animator anim;
    [Tooltip("Centre du camion … m devant le centre du cadre")] public float avance = 7.8f;
    public float intervalle = 2.0f, intervalleMin = 1.1f;
    [Tooltip("Rythme irrégulier : l'intervalle est multiplié par un tirage entre ces deux valeurs")] public Vector2 irregularite = new Vector2(0.4f, 1.6f);
    [Tooltip("Chance d'enchaîner aussitôt un second jet (rafale)")] [Range(0, 1)] public float chanceRafale = 0.25f;
    [Tooltip("Le déchet tombe … m devant le jouet de tête (min, max)")] public Vector2 distanceDevant = new Vector2(0.45f, 1.0f);
    public float vieSac = 9f, vitesseCanette = 0.4f;
    [Tooltip("Arrière de la benne, par rapport au centre du camion : … m vers l'arrière, … m de haut")] public Vector2 benne = new Vector2(2.45f, 0.95f);
    [Tooltip("Départ du déchet dans le clip ThrowGarbage (s)")] public float departJet = 1.2f;
    [Tooltip("Hauteur de la cloche au-dessus du point de départ (m)")] public Vector2 cloche = new Vector2(0.35f, 0.7f);
    [Tooltip("Gravité des déchets (m/s²)")] public float gravite = 9.81f;
    [Tooltip("Taille d'un déchet sans modèle (m)")] public float tailleDechet = 0.16f;
    [Tooltip("Chance de salve (2-4 déchets) après 6 s de rue")] [Range(0, 1)] public float chanceSalve = 0.5f;
    [Header("Encombrants à glisser")]
    [Tooltip("Un encombrant toutes les … s (au début ; un quart de moins à la fin)")] public float intervalleEncombrant = 7f;
    [Tooltip("Premier encombrant après … s de rue")] public float premierEncombrant = 8f;
    [Tooltip("Il tombe … m devant le jouet de tête (min, max)")] public Vector2 distanceEncombrant = new Vector2(1.8f, 2.4f);
    [Tooltip("Chance d'en jeter 2-3 à la suite après 20 s de rue")] [Range(0, 1)] public float chanceSerie = 0.4f;
    [Tooltip("Vide sous l'encombrant (m) : le jouet glissé fait 0,07, debout 0,15")] public float videDessous = 0.11f;
    public event System.Action OnJet;

    ToyChapitre2 chap; bool roule, parti; float tJet, tEnc, tRoute, finJet = -1f, verrou; Vector3 laneRef; Vector3 R = Vector3.left; Vector3 prevPos;
    readonly List<GameObject> dechets = new List<GameObject>();
    struct Modele { public Mesh m, contour; public Material mat, lig; public int kind; }
    readonly List<Modele> modeles = new List<Modele>();
    ParticleSystem poussiere, eclats, fumee; Material psMat, matOmbre, matCible, matBande;
    Texture2D texRond, texAnneau;
    static readonly string[] Prefixes = { "GarbageBag_", "CardboardBox_", "CrushedCan_", "PlasticBottle_", "WastePiece_" };

    // ------------------------------------------------------------------ déchets de la benne (pièces du modèle)
    class Piece
    {
        public Transform os; public SkinnedMeshRenderer r, contour; public int kind;
        public Vector3 lp, ls; public Quaternion lr; public bool pose, partie; public float retour = -1f, retourT = -1f;
    }
    readonly List<Piece> pieces = new List<Piece>(); bool piecesPretes, poseFaite;

    void PreparerPieces()
    {
        if (piecesPretes || !anim) return;
        piecesPretes = true;
        var os = new Dictionary<string, Transform>();
        foreach (var t in anim.GetComponentsInChildren<Transform>(true)) os[t.name] = t;
        var rs = anim.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        foreach (var r in rs)
        {
            if (r.name.Contains("Outline")) continue;
            int kind = System.Array.FindIndex(Prefixes, n => r.name.StartsWith(n)); if (kind < 0) continue;
            if (!os.TryGetValue(r.name + "_Bone", out var b)) continue;
            var p = new Piece { os = b, r = r, kind = kind };
            foreach (var c in rs) if (c.name == r.name + "_Outline") p.contour = c;
            pieces.Add(p);
        }
        // pose « benne pleine » lue dans le clip Rolling à t = 0 (l'Animator peut afficher la fin de ThrowGarbage, déchets éjectés)
        AnimationClip rolling = null;
        if (anim.runtimeAnimatorController)
            foreach (var c in anim.runtimeAnimatorController.animationClips) if (c && c.name.Contains("Rolling")) { rolling = c; break; }
        if (rolling)
        {
            rolling.SampleAnimation(anim.gameObject, 0f);
            foreach (var p in pieces) { p.lp = p.os.localPosition; p.lr = p.os.localRotation; p.ls = p.os.localScale; p.pose = true; }
            poseFaite = true;
        }
    }

    /// Prend dans la benne une pièce du type voulu (ou d'un autre type de déchet s'il n'en reste plus).
    Piece Prendre(int kind)
    {
        PreparerPieces();
        var libres = pieces.FindAll(x => !x.partie && x.pose && x.kind == kind);
        if (libres.Count == 0 && kind < 4) libres = pieces.FindAll(x => !x.partie && x.pose && x.kind < 4);
        if (libres.Count == 0) return null;
        var p = libres[Random.Range(0, libres.Count)];
        p.partie = true; p.retourT = -1f;
        p.retour = Mathf.Max(finJet, Time.time) + Random.Range(1.0f, 2.5f);
        return p;
    }

    void LateUpdate()
    {
        if (!anim) return;
        PreparerPieces();
        bool fige = finJet > 0f || Time.time < verrou;           // pendant ThrowGarbage : la benne reste pleine
        // 30/12/2026 : la pose « benne pleine » n'est relevée qu'UNE fois, avant le premier jet. La relever après chaque jet
        // figeait des déchets en l'air : le clip ralentit avec la vitesse du camion et n'était pas fini au moment du relevé.
        if (!poseFaite && finJet < 0f && Time.time >= verrou)   // secours sans clip Rolling
        {
            foreach (var p in pieces) if (p.os) { p.lp = p.os.localPosition; p.lr = p.os.localRotation; p.ls = p.os.localScale; p.pose = true; }
            poseFaite = true;
        }
        foreach (var p in pieces)
        {
            if (!p.os) continue;
            if (p.pose) { p.os.localPosition = p.lp; p.os.localRotation = p.lr; p.os.localScale = p.ls; }   // toujours dans la benne
            if (p.partie)
            {
                if (p.retour > 0f && Time.time > p.retour && !fige) { p.partie = false; p.retourT = Time.time; }
                else { p.os.localScale = Vector3.zero; continue; }
            }
            if (p.retourT > 0f)
            {   // la benne se « recharge » : la pièce revient en grossissant
                float k = (Time.time - p.retourT) / 0.6f;
                if (k < 1f) p.os.localScale = p.ls * Mathf.SmoothStep(0f, 1f, k); else p.retourT = -1f;
            }
        }
    }

    // ------------------------------------------------------------------ déroulé (appelé par ToyChapitre2)
    public void Demarrer(ToyChapitre2 c)
    {
        chap = c; roule = true; parti = false; tJet = 1.8f; tEnc = premierEncombrant; tRoute = 0f; laneRef = c.departRue;
        ToyGrosMessages.Cri("VROUM !", transform.position, ToyHudKit.Teal);   // petit cri au départ du camion (31/12/2026)
        if (Proto25DPlayer.All.Count > 0 && Proto25DPlayer.All[0]) R = Proto25DPlayer.All[0].right;
        if (visuel)
        {   // directement devant les jouets (sinon il partirait de l'ancienne place du camion de Mathis et reculerait à travers eux)
            visuel.gameObject.SetActive(true);
            Vector3 p = visuel.position; p += R * (Vector3.Dot(laneRef, R) + avance - Vector3.Dot(p, R));
            visuel.position = p; prevPos = p;
            Fumee();
        }
        Jouer("Rolling", 0f);
    }

    /// Survol de présentation (ToyIntroPartie) : le camion attend, moteur allumé, devant le départ de la rue.
    public void Presenter(Vector3 depart)
    {
        laneRef = depart;
        if (Proto25DPlayer.All.Count > 0 && Proto25DPlayer.All[0]) R = Proto25DPlayer.All[0].right;
        if (!visuel) return;
        visuel.gameObject.SetActive(true);
        Vector3 p = visuel.position; p += R * (Vector3.Dot(depart, R) + avance - Vector3.Dot(p, R));
        visuel.position = p; prevPos = p;
        Fumee(); Jouer("Rolling", 0f);
    }

    /// montre : faux quand la vidéo vient de montrer le carton tiré par les rats (le camion s'en va, sans carton).
    public void LacherCarton(Vector3 bouche, bool montre = true)
    {
        roule = false;
        foreach (var d in dechets) if (d) Destroy(d);
        dechets.Clear();
        if (!montre) { Partir(); return; }
        OnJet?.Invoke(); Jouer("ThrowGarbage", 0.1f); finJet = Time.time + 2.5f;
        var c = Boite("Carton_Jouets_Tombe", new Vector3(0.22f, 0.16f, 0.2f), new Color(.72f, .52f, .3f));
        c.transform.position = Benne() + Vector3.up * 0.1f;
        StartCoroutine(Glisser(c.transform, bouche));
    }
    public void Partir() { parti = true; finJet = -1f; verrou = Time.time + 0.45f; Jouer("Rolling", 0.2f); }

    IEnumerator Glisser(Transform c, Vector3 bouche)
    {
        yield return new WaitForSeconds(departJet * 0.8f);
        Vector3 a = c.position, b = bouche + Vector3.up * 0.1f; float t = 0f;
        while (t < 1f) { t += Time.deltaTime / 1.1f; c.position = Vector3.Lerp(a, b, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.5f; c.Rotate(0, 0, 400f * Time.deltaTime); yield return null; }
        t = 0f; while (t < 1f) { t += Time.deltaTime / 0.8f; c.position = b + Vector3.down * 1.6f * t * t; yield return null; }   // il tombe dans le trou
        Destroy(c.gameObject);
    }

    void Jouer(string clip, float fondu)
    {
        if (!anim || !anim.runtimeAnimatorController) return;
        if (fondu <= 0f) anim.Play(clip, 0, 0f); else anim.CrossFadeInFixedTime(clip, fondu, 0, 0f);
    }
    void Basculer()
    {
        OnJet?.Invoke();
        if (finJet < 0f) Jouer("ThrowGarbage", 0.12f);
        finJet = Time.time + 2.5f;
        ToyAudio.Sfx("aspiro_choc", 0.4f, 0.65f);                                   // la benne qui bascule
    }

    Vector3 Benne() => visuel ? visuel.position - R * benne.x + Vector3.up * benne.y : laneRef;

    // ------------------------------------------------------------------ boucle
    void Update()
    {
        if (Proto25DPlayer.All.Count > 0 && Proto25DPlayer.All[0]) R = Proto25DPlayer.All[0].right;
        if (finJet > 0f && Time.time > finJet) { finJet = -1f; verrou = Time.time + 0.45f; Jouer("Rolling", 0.25f); }
        if (visuel && anim)
        {   // les roues tournent avec la vitesse du camion (Rolling à 1 = 1,5 m/s) ; le jet se joue à vitesse normale
            float v = Vector3.Dot(visuel.position - prevPos, R) / Mathf.Max(Time.deltaTime, 1e-4f);
            prevPos = visuel.position;
            anim.speed = finJet < 0f ? Mathf.Clamp(Mathf.Abs(v) / 1.5f, 0.15f, 2f) : 1f;
            var holder = anim.transform.parent ? anim.transform.parent.parent : null;          // Holder > Pivot > modèle
            if (holder && holder != visuel) holder.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 6.3f) * 0.5f, 0f, Mathf.Sin(Time.time * 4.1f) * 0.7f);   // tangage du châssis
        }
        if (!roule && !parti) return;
        if (parti)
        {
            if (visuel) { visuel.position += R * 1.5f * Time.deltaTime; if (Vector3.Dot(visuel.position, R) > 110f) visuel.gameObject.SetActive(false); }
            return;
        }
        var fp = ToyCameraBlender34.FramePoint;
        Vector3 centre = fp ?? laneRef;
        if (visuel)
        {
            Vector3 want = visuel.position + R * (Vector3.Dot(centre, R) + avance - Vector3.Dot(visuel.position, R));
            visuel.position = Vector3.Lerp(visuel.position, want, 1f - Mathf.Exp(-2.5f * Time.deltaTime));
        }
        if (!ToyScreens.InGame || Proto25DPlayer.Frozen) return;
        tRoute += Time.deltaTime;
        tJet -= Time.deltaTime; tEnc -= Time.deltaTime;
        var lead = Tete();
        if (!lead) return;
        if (tEnc <= 0f && finJet < 0f)
        {   // encombrant(s) à glisser
            int n = tRoute > 20f && Random.value < chanceSerie ? Random.Range(2, 4) : 1;
            Basculer();
            float d0 = Random.Range(distanceEncombrant.x, distanceEncombrant.y);
            for (int i = 0; i < n; i++)
                StartCoroutine(Encombrant(lead, d0 + i * Random.Range(0.5f, 0.65f), departJet + i * 0.3f, i == 0));
            tEnc = intervalleEncombrant * Mathf.Lerp(1f, 0.75f, Mathf.Clamp01(tRoute / 50f)) + (n - 1) * 1.2f;
            tJet = Mathf.Max(tJet, 2.6f);
            return;
        }
        if (tJet <= 0f)
        {
            // rythme irrégulier (30/12) : intervalle tiré au hasard, parfois une rafale juste derrière, parfois un répit
            tJet = Mathf.Lerp(intervalle, intervalleMin, Mathf.Clamp01(tRoute / 50f)) * Random.Range(irregularite.x, irregularite.y);
            if (Random.value < chanceRafale) tJet = Random.Range(0.35f, 0.7f);
            Basculer();
            int n = tRoute > 6f && Random.value < chanceSalve ? Random.Range(2, 5) : 1;
            float d0 = Random.Range(distanceDevant.x, distanceDevant.y);
            for (int i = 0; i < n; i++)
                StartCoroutine(Jet(lead, d0 + i * 0.38f, Random.Range(0, 4), departJet + i * 0.22f, i == 0));
            int m = Random.Range(2, 5);
            for (int i = 0; i < m; i++) StartCoroutine(Detritus(departJet + Random.Range(0f, 0.3f)));   // petits morceaux sur les côtés
            tJet += (n - 1) * 0.35f;
            tEnc = Mathf.Max(tEnc, 1.5f);
        }
    }

    Proto25DPlayer Tete()
    {
        Proto25DPlayer lead = null; float best = float.MinValue;
        foreach (var p in Proto25DPlayer.All) if (p && p.controllable) { float a = Vector3.Dot(p.transform.position, R); if (a > best) { best = a; lead = p; } }
        return lead;
    }

    // ------------------------------------------------------------------ un jet de déchet
    /// Le sol de la chaussée sous « pos » (les déchets et encombrants déjà tombés ne comptent pas).
    Vector3 Sol(Vector3 pos)
    {
        var hits = Physics.RaycastAll(pos + Vector3.up * 1.0f, Vector3.down, 2.5f, Proto25DPlayer.SolidMask, QueryTriggerInteraction.Ignore);
        float best = float.MaxValue;
        foreach (var h in hits)
        {
            if (h.distance >= best || h.collider.GetComponentInParent<ToyEncombrant>() || h.collider.GetComponentInParent<ToyNettoyageRue>()) continue;
            best = h.distance; pos.y = h.point.y;
        }
        return pos;
    }
    /// Un encombrant est (ou va tomber) à moins de « marge » m de « pos », le long de la course.
    bool Occupe(Vector3 pos, float marge)
    {
        foreach (var e in encombrants) if (e && Mathf.Abs(Vector3.Dot(e.cible - pos, R)) < marge) return true;
        // 01/01/2027 : jamais sur une clé pas encore ramassée (recouverte par un déchet plein, elle devenait irrécupérable)
        foreach (var k in ToyKey.Tous)
            if (k && !k.Prise && Mathf.Abs(Vector3.Dot(k.transform.position - pos, R)) < Mathf.Max(marge, 0.45f) && Mathf.Abs(k.transform.position.y - pos.y) < 1.2f) return true;
        return false;
    }
    /// Avance « sol » le long de la course jusqu'à une place libre (sans dépasser l'arrière du camion) ; false s'il n'y en a pas.
    bool Liberer(ref Vector3 sol, float marge)
    {
        float max = visuel ? Vector3.Dot(visuel.position, R) - benne.x - 0.5f : float.MaxValue;
        for (int i = 0; i < 8 && Occupe(sol, marge); i++) sol = Sol(sol + R * 0.3f);
        return !Occupe(sol, marge) && Vector3.Dot(sol, R) <= max;
    }
    readonly List<ToyEncombrant> encombrants = new List<ToyEncombrant>();
    Vector3 Cible(Proto25DPlayer lead, float devant)
    {
        Vector3 sol = lead.transform.position; sol.y = lead.GroundY;
        if (visuel) devant = Mathf.Min(devant, Vector3.Dot(visuel.position, R) - benne.x - 0.5f - Vector3.Dot(sol, R));   // jamais sous le camion
        return Sol(sol + R * devant);
    }

    /// Vitesse de départ pour aller de a à b en passant par une cloche « haut » au-dessus du plus haut des deux ; renvoie la durée.
    float Balistique(Vector3 a, Vector3 b, float haut, out Vector3 v0)
    {
        float apex = Mathf.Max(a.y, b.y) + haut;
        float vy = Mathf.Sqrt(2f * gravite * (apex - a.y));
        float T = vy / gravite + Mathf.Sqrt(2f * Mathf.Max(0.001f, apex - b.y) / gravite);
        Vector3 hz = b - a; hz.y = 0f;
        v0 = hz / T + Vector3.up * vy;
        return T;
    }

    /// kind : 0 sac, 1 carton (restent au sol, pleins), 2 canette, 3 bouteille (roulent vers les jouets)
    IEnumerator Jet(Proto25DPlayer lead, float devant, int kind, float attente, bool premier)
    {
        // cercle rouge au sol : il suit le jouet de tête jusqu'au départ du déchet, puis se fige à l'endroit de la chute
        var cible = Plaque("Cible_Dechet", Cible_Mat()); var ombre = Plaque("Ombre_Dechet", Ombre_Mat());
        ombre.SetActive(false);
        Vector3 sol = lead ? Cible(lead, devant) : laneRef;
        float t = 0f;
        while (t < attente)
        {
            t += Time.deltaTime;
            if (lead) sol = Vector3.Lerp(sol, Cible(lead, devant), 1f - Mathf.Exp(-6f * Time.deltaTime));
            Poser(cible, sol, 0.18f + 0.03f * Mathf.Sin(t * 14f), new Color(1f, .25f, .2f, Mathf.Clamp01(t * 3f) * 0.85f));
            yield return null;
        }
        if (!Liberer(ref sol, 0.35f)) { Destroy(cible); Destroy(ombre); yield break; }        // jamais sur un encombrant
        // départ : la vraie pièce quitte la benne (elle y est cachée, la copie part de sa place, à sa taille)
        var pc = Prendre(kind);
        GameObject d; Vector3 p; float taille;
        if (pc != null)
        {
            kind = pc.kind; var b = pc.r.bounds; p = b.center; taille = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            d = DechetDe(pc.r.sharedMesh, pc.r.sharedMaterial, pc.contour ? pc.contour.sharedMesh : null, pc.contour ? pc.contour.sharedMaterial : null, kind, taille, false);
            d.transform.rotation = pc.r.transform.rotation;
        }
        else { taille = kind >= 2 ? tailleDechet * 0.6f : tailleDechet; d = Dechet(kind); p = Benne(); d.transform.rotation = Random.rotation; }
        dechets.Add(d);
        float demi = Mathf.Min(taille * 0.42f, kind >= 2 ? 0.05f : 0.14f);                // demi-hauteur posée au sol
        Vector3 but = sol + Vector3.up * demi;
        float T = Balistique(p, but, Random.Range(cloche.x, cloche.y), out var v);
        Vector3 axe = Random.onUnitSphere; float spin = kind == 0 ? Random.Range(180f, 320f) : kind == 1 ? Random.Range(260f, 480f) : Random.Range(600f, 1000f);
        d.transform.position = p;
        if (premier) ToyAudio.Sfx("saut", 0.25f, 0.55f);                                     // le « fwoup » du lancer
        float vol = 0f; ombre.SetActive(true); bool touche = false;
        float rayon = Mathf.Max(0.11f, taille * 0.45f);
        while (vol < T)
        {
            float dt = Time.deltaTime; vol += dt;
            v += Vector3.down * gravite * dt; p += v * dt;
            d.transform.position = p; d.transform.Rotate(axe, spin * dt, Space.World);
            float hauteur = Mathf.Max(0f, p.y - sol.y);
            Vector3 so = Sol(new Vector3(p.x, sol.y, p.z));
            Poser(ombre, so, Mathf.Lerp(taille * 0.9f, taille * 0.35f, Mathf.Clamp01(hauteur / 1.5f)), new Color(0f, 0f, 0f, Mathf.Lerp(0.6f, 0.12f, Mathf.Clamp01(hauteur / 1.5f))));
            Poser(cible, sol, 0.18f + 0.03f * Mathf.Sin(Time.time * 20f), new Color(1f, .15f, .15f, 0.9f));
            if (!touche && v.y < 0f)                                                          // un jouet sous le déchet qui descend
                foreach (var pl in Proto25DPlayer.All)
                    if (pl && (pl.transform.position + Vector3.up * 0.08f - p).sqrMagnitude < rayon * rayon) { Toucher(pl, p); touche = true; }
            yield return null;
        }
        Destroy(cible); Destroy(ombre);
        // impact
        p = but; d.transform.position = p;
        Poussiere(sol, kind <= 1 ? 26 : 12); Eclats(sol, kind == 0 ? 14 : kind == 1 ? 10 : 6, kind);
        ToyCameraManager.Shake(sol, kind <= 1 ? 0.007f : 0.003f);
        ToyAudio.Sfx(kind <= 1 ? "boum" : "atterrissage", 0.6f, kind == 0 ? 0.7f : kind == 1 ? 0.9f : 1.6f);
        if (!touche) foreach (var pl in Proto25DPlayer.All) if (pl && (pl.transform.position - sol).sqrMagnitude < rayon * rayon * 1.3f) Toucher(pl, sol);
        if (kind == 0) { yield return Affale(d.transform, sol, demi); for (int i = 0; i < 4; i++) Detritus_Sol(sol, taille); }
        else if (kind == 1) yield return Rebond(d.transform, sol, demi, 0.12f, 1, true);
        else yield return Rebond(d.transform, sol, demi, 0.1f, 2, false);
        if (!d) yield break;
        if (kind >= 2)
        {   // elle roule vers les jouets
            var r = d.AddComponent<ToyDechetRoulant>(); r.owner = this; r.vitesse = -vitesseCanette; r.R = R; r.rayon = Mathf.Max(0.02f, demi);
            Nettoyer(d, 20f);
        }
        else
        {   // obstacle plein, à sauter
            var col = d.GetComponent<Collider>(); if (col) col.isTrigger = false; d.layer = 0; Nettoyer(d, 40f);
        }
    }

    /// Le sac s'écrase puis reprend une forme affalée (plus large, plus bas), à plat.
    IEnumerator Affale(Transform d, Vector3 sol, float demi)
    {
        Quaternion r0 = d.rotation, r1 = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        Vector3 s0 = d.localScale; float t = 0f;
        while (t < 1f && d)
        {
            t += Time.deltaTime / 0.35f;
            float k = t < 0.3f ? t / 0.3f : 1f;
            d.rotation = Quaternion.Slerp(r0, r1, Mathf.SmoothStep(0, 1, Mathf.Min(1f, t * 2f)));
            float sq = t < 0.3f ? Mathf.Lerp(1f, 0.55f, k) : Mathf.Lerp(0.55f, 0.82f, (t - 0.3f) / 0.7f);
            d.localScale = new Vector3(s0.x * (2f - sq) * 0.95f, s0.y * sq, s0.z * (2f - sq) * 0.95f);
            d.position = sol + Vector3.up * demi * sq;
            yield return null;
        }
    }

    /// Rebonds décroissants (carton : bascule à plat ; canette : cliquetis), avec écrasement à chaque contact.
    IEnumerator Rebond(Transform d, Vector3 sol, float demi, float h0, int n, bool aPlat)
    {
        Vector3 s0 = d.localScale; Vector3 glisse = -R * Random.Range(0.05f, 0.12f);
        for (int i = 0; i < n && d; i++)
        {
            float h = h0 / (1f + i * 1.8f), T = 2f * Mathf.Sqrt(2f * h / gravite), t = 0f;
            Vector3 a = d.position; Quaternion r0 = d.rotation;
            Quaternion r1 = aPlat && i == n - 1 ? Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) : r0 * Quaternion.Euler(Random.Range(60f, 140f), 0f, Random.Range(-40f, 40f));
            while (t < T && d)
            {
                t += Time.deltaTime; float u = Mathf.Clamp01(t / T);
                d.position = new Vector3(a.x, sol.y + demi, a.z) + glisse * u + Vector3.up * (4f * h * u * (1f - u));
                d.rotation = Quaternion.Slerp(r0, r1, u);
                yield return null;
            }
            if (!d) yield break;
            glisse *= 0.5f;
            ToyAudio.Sfx("atterrissage", 0.3f / (i + 1), aPlat ? 1.0f : 1.8f + i * 0.2f);
            Poussiere(d.position - Vector3.up * demi, 5);
            float q = 0f; while (q < 1f && d) { q += Time.deltaTime / 0.12f; float sq = 1f - 0.25f * Mathf.Sin(q * Mathf.PI); d.localScale = new Vector3(s0.x * (2f - sq), s0.y * sq, s0.z * (2f - sq)); yield return null; }
            if (d) d.localScale = s0;
        }
    }

    /// 01/01/2027 : un déchet qui roule sur un jouet le bouscule, sans dégâts (seuls les déchets qui tombent SUR un jouet font mal).
    public void Bousculer(Proto25DPlayer p)
    {
        var pm = ToyPartyManager.Instance; if (!pm || !pm.InPlay(p)) return;
        p.Launch(-R * 0.35f + Vector3.up * 0.55f);
        ToyAudio.Sfx("atterrissage", 0.35f, 1.6f);
    }

    public void Toucher(Proto25DPlayer p, Vector3 from)
    {
        var pm = ToyPartyManager.Instance; if (!pm || !pm.InPlay(p) || p.Invulnerable) return;
        if (p.hp > 1)
        {
            p.PerdreCoeur(); p.AnimHurt();
            p.Launch(-R * 0.55f + Vector3.up * 0.9f);
            ToyPartyManager.Notify("AÏE ! DÉCHET !");
        }
        else ToyPartyManager.HurtByDanger(p, "Déchet");
    }

    // ------------------------------------------------------------------ encombrants à glisser dessous
    IEnumerator Encombrant(Proto25DPlayer lead, float devant, float attente, bool premier)
    {
        int type = Random.Range(0, 2);
        float h = type == 0 ? 0.62f : 0.6f, prof = type == 0 ? 0.12f : 0.26f, larg = 0.82f;
        // bande orange au sol : elle suit le jouet de tête jusqu'au départ, puis se fige
        var bande = Plaque("Alerte_Encombrant", Bande_Mat());
        Vector3 sol = lead ? Cible(lead, devant) : laneRef;
        if (premier) ToyPartyManager.Notify("GLISSE DESSOUS !");
        float t = 0f;
        while (t < attente)
        {
            t += Time.deltaTime;
            if (lead) sol = Vector3.Lerp(sol, Cible(lead, devant), 1f - Mathf.Exp(-6f * Time.deltaTime));
            PoserBande(bande, sol, larg, prof + 0.06f, new Color(1f, .55f, .1f, Mathf.Clamp01(t * 3f) * (0.55f + 0.35f * Mathf.Sin(t * 16f))));
            yield return null;
        }
        if (!Liberer(ref sol, 0.5f)) { Destroy(bande); yield break; }                         // pas de place libre : il n'est pas jeté
        var go = ConstruireEncombrant(type, h, prof, larg);
        var col = go.GetComponent<BoxCollider>(); col.enabled = false;
        var enc = go.GetComponent<ToyEncombrant>(); enc.cible = sol; encombrants.Add(enc);
        encombrants.RemoveAll(x => !x);
        dechets.Add(go);
        Vector3 p = Benne(), but = sol;
        float T = Balistique(p, but, Random.Range(0.45f, 0.7f), out var v), vol = 0f;
        Quaternion fin = Quaternion.LookRotation(R, Vector3.up);
        Quaternion rot = fin * Quaternion.Euler(Random.Range(-60f, 60f), Random.Range(-90f, 90f), Random.Range(-40f, 40f));
        Vector3 axe = Random.onUnitSphere; float spin = Random.Range(120f, 220f);
        ToyAudio.Sfx("saut", 0.3f, 0.4f);
        while (vol < T)
        {
            float dt = Time.deltaTime; vol += dt;
            v += Vector3.down * gravite * dt; p += v * dt;
            rot = Quaternion.AngleAxis(spin * dt, axe) * rot;
            float k = Mathf.Clamp01((vol / T - 0.6f) / 0.4f);                                 // il se redresse avant de toucher le sol
            go.transform.SetPositionAndRotation(p, Quaternion.Slerp(rot, fin, Mathf.SmoothStep(0f, 1f, k)));
            PoserBande(bande, sol, larg, prof + 0.06f, new Color(1f, .45f, .05f, 0.9f));
            yield return null;
        }
        Destroy(bande);
        go.transform.SetPositionAndRotation(but, fin);
        col.enabled = true;
        Poussiere(but, 34); Eclats(but, 8, 1);
        ToyCameraManager.Shake(but, 0.012f);
        ToyAudio.Sfx("boum", 0.8f, 0.6f);
        foreach (var pl in Proto25DPlayer.All)                                                 // tombé sur un jouet qui n'était pas glissé
            if (pl && !pl.IsSliding && Mathf.Abs(Vector3.Dot(pl.transform.position - but, R)) < prof * 0.5f + 0.04f) Toucher(pl, but);
        Nettoyer(go, 60f);
        // il oscille un peu sur ses pieds
        t = 0f;
        while (t < 0.6f && go)
        {
            t += Time.deltaTime;
            go.transform.rotation = fin * Quaternion.Euler(Mathf.Sin(t * 28f) * 6f * (1f - t / 0.6f), 0f, 0f);
            yield return null;
        }
        if (go) go.transform.rotation = fin;
    }

    /// type 0 : vieux radiateur en fonte (peint) ; type 1 : meuble bas sur pieds. Repère : z = sens de la course, x = travers.
    GameObject ConstruireEncombrant(int type, float h, float prof, float larg)
    {
        var go = new GameObject(type == 0 ? "Encombrant_Radiateur" : "Encombrant_Meuble");
        float y0 = videDessous;
        var bc = go.AddComponent<BoxCollider>(); bc.center = new Vector3(0f, y0 + h * 0.5f, 0f); bc.size = new Vector3(larg, h, prof);
        go.AddComponent<ToyEncombrant>();
        if (type == 0)
        {
            Color peint = Random.value < 0.5f ? new Color(.62f, .85f, .9f) : new Color(.98f, .86f, .6f);
            int n = 11; float pas = larg / n;
            for (int i = 0; i < n; i++)
            {
                float x = -larg * 0.5f + pas * (i + 0.5f);
                Bloc(go.transform, new Vector3(x, y0 + h * 0.5f, 0f), new Vector3(pas * 0.72f, h * 0.94f, prof), peint * (i % 2 == 0 ? 1f : 0.93f));
            }
            Bloc(go.transform, new Vector3(0f, y0 + h * 0.06f, 0f), new Vector3(larg, h * 0.09f, prof * 0.7f), peint * 0.85f);    // collecteur bas
            Bloc(go.transform, new Vector3(0f, y0 + h * 0.94f, 0f), new Vector3(larg, h * 0.09f, prof * 0.7f), peint * 0.85f);    // collecteur haut
            Bloc(go.transform, new Vector3(larg * 0.5f + 0.03f, y0 + h * 0.12f, 0f), new Vector3(0.05f, 0.05f, 0.05f), new Color(.85f, .2f, .25f));   // robinet rouge
            foreach (float s in new[] { -1f, 1f })
                Bloc(go.transform, new Vector3(s * (larg * 0.5f - 0.05f), y0 * 0.5f, 0f), new Vector3(0.06f, y0, prof * 1.3f), new Color(.25f, .25f, .3f));   // pieds
        }
        else
        {
            Color bois = Random.value < 0.5f ? new Color(.95f, .55f, .25f) : new Color(.55f, .78f, .45f);
            Bloc(go.transform, new Vector3(0f, y0 + h * 0.5f, 0f), new Vector3(larg, h, prof), bois);
            Bloc(go.transform, new Vector3(0f, y0 + h + 0.015f, 0f), new Vector3(larg + 0.04f, 0.03f, prof + 0.03f), bois * 0.8f);   // plateau
            foreach (float s in new[] { -1f, 1f })
            {
                Bloc(go.transform, new Vector3(s * larg * 0.25f, y0 + h * 0.5f, -prof * 0.5f - 0.006f), new Vector3(larg * 0.46f, h * 0.84f, 0.012f), bois * 1.12f);   // portes (côté jouets)
                Bloc(go.transform, new Vector3(s * 0.05f, y0 + h * 0.55f, -prof * 0.5f - 0.02f), new Vector3(0.025f, 0.06f, 0.02f), new Color(.98f, .82f, .3f));   // poignées dorées
                Bloc(go.transform, new Vector3(s * (larg * 0.5f - 0.04f), y0 * 0.5f, 0f), new Vector3(0.04f, y0, 0.04f), new Color(.3f, .22f, .18f));     // pieds
            }
        }
        foreach (var c in go.GetComponentsInChildren<Collider>()) if (c != bc) Destroy(c);
        return go;
    }
    static void Bloc(Transform parent, Vector3 lp, Vector3 s, Color c)
    {
        var b = GameObject.CreatePrimitive(PrimitiveType.Cube); b.transform.SetParent(parent, false);
        b.transform.localPosition = lp; b.transform.localScale = s;
        Object.Destroy(b.GetComponent<Collider>());
        b.GetComponent<Renderer>().material.color = c;
    }

    // ------------------------------------------------------------------ petits morceaux sur les côtés (sans collision)
    IEnumerator Detritus(float attente)
    {
        yield return new WaitForSeconds(attente);
        if (!visuel) yield break;
        var pc = Prendre(4);
        GameObject d; Vector3 p;
        if (pc != null)
        {
            var b = pc.r.bounds; p = b.center;
            d = DechetDe(pc.r.sharedMesh, pc.r.sharedMaterial, pc.contour ? pc.contour.sharedMesh : null, pc.contour ? pc.contour.sharedMaterial : null, 4, Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)), true);
            d.transform.rotation = pc.r.transform.rotation;
        }
        else { d = Dechet(Random.Range(2, 4), true); d.transform.localScale *= 0.6f; p = Benne(); }
        Vector3 cote = Vector3.Cross(R, Vector3.up) * (Random.value < 0.5f ? -1f : 1f) * Random.Range(0.45f, 0.95f);
        Vector3 b2 = Sol(p + cote - R * Random.Range(1.2f, 3.0f));
        float T = Balistique(p, b2, Random.Range(0.2f, 0.6f), out var v); float t = 0f;
        Vector3 axe = Random.onUnitSphere; float spin = Random.Range(300f, 800f);
        while (t < T && d) { float dt = Time.deltaTime; t += dt; v += Vector3.down * gravite * dt; p += v * dt; d.transform.position = p; d.transform.Rotate(axe, spin * dt, Space.World); yield return null; }
        if (!d) yield break;
        d.transform.position = b2 + Vector3.up * 0.02f; d.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        Poussiere(b2, 4); Nettoyer(d, 30f);
    }
    void Detritus_Sol(Vector3 sol, float taille)
    {
        PreparerModeles();
        var choix = modeles.FindAll(x => x.kind == 4);
        GameObject d;
        if (choix.Count > 0) { var m = choix[Random.Range(0, choix.Count)]; d = DechetDe(m.m, m.mat, m.contour, m.lig, 4, Random.Range(0.05f, 0.09f), true); }
        else { d = Dechet(Random.Range(2, 4), true); d.transform.localScale *= 0.4f; }
        Vector2 c = Random.insideUnitCircle * taille * 0.6f;
        d.transform.position = sol + new Vector3(c.x, 0.012f, c.y); d.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        Nettoyer(d, 40f);
    }

    /// L'objet reste tant qu'il est à l'écran ; il est retiré une fois derrière la caméra (ou au bout de « vieMax » s, en rétrécissant).
    void Nettoyer(GameObject d, float vieMax)
    {
        var n = d.GetComponent<ToyNettoyageRue>(); if (!n) n = d.AddComponent<ToyNettoyageRue>();
        n.R = R; n.fin = Time.time + vieMax;
    }

    // ------------------------------------------------------------------ déchets (copies des pièces du camion)
    void PreparerModeles()
    {
        if (modeles.Count > 0 || !visuel) return;
        var tous = visuel.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        foreach (var r in tous)
        {
            if (r.name.Contains("Outline") || !r.sharedMesh) continue;
            int kind = System.Array.FindIndex(Prefixes, n => r.name.StartsWith(n)); if (kind < 0) continue;
            var md = new Modele { m = r.sharedMesh, mat = r.sharedMaterial, kind = kind };
            foreach (var c in tous) if (c.name == r.name + "_Outline") { md.contour = c.sharedMesh; md.lig = c.sharedMaterial; }
            modeles.Add(md);
        }
    }

    /// Déchet sans pièce de benne disponible (sans modèle, ou benne vide) : copie d'un modèle du type, ou forme simple.
    GameObject Dechet(int kind, bool decor = false)
    {
        PreparerModeles();
        var choix = modeles.FindAll(x => x.kind == kind);
        if (choix.Count == 0)
        {
            var g = kind >= 2 ? Canette() : Boite(kind == 0 ? "Sac_Poubelle" : "Carton", new Vector3(0.16f, 0.13f, 0.14f), kind == 0 ? new Color(.12f, .12f, .14f) : new Color(.72f, .52f, .3f));
            if (decor) foreach (var c in g.GetComponentsInChildren<Collider>()) Destroy(c);
            g.layer = 2; return g;
        }
        var m = choix[Random.Range(0, choix.Count)];
        return DechetDe(m.m, m.mat, m.contour, m.lig, kind, kind >= 2 ? tailleDechet * 0.6f : tailleDechet, decor);
    }

    GameObject DechetDe(Mesh mesh, Material mat, Mesh contour, Material lig, int kind, float taille, bool decor)
    {
        var g = new GameObject(kind == 0 ? "Sac_Poubelle" : kind == 1 ? "Carton" : kind == 2 ? "Canette" : kind == 3 ? "Bouteille" : "Detritus");
        var b = mesh.bounds; float tm = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
        float echelle = taille / Mathf.Max(0.001f, tm);
        Partie(g.transform, mesh, mat, b, echelle, true);
        if (contour) Partie(g.transform, contour, lig, b, echelle, false);
        if (!decor)
        {
            if (kind >= 2) { var sc = g.AddComponent<SphereCollider>(); sc.isTrigger = true; sc.radius = taille * 0.5f; }
            else { var bc = g.AddComponent<BoxCollider>(); bc.size = b.size * echelle * 0.9f; bc.isTrigger = true; }
        }
        g.layer = 2;
        return g;
    }
    static void Partie(Transform g, Mesh mesh, Material mat, Bounds b, float echelle, bool ombre)
    {
        var c = new GameObject(mesh.name); c.transform.SetParent(g, false);
        c.transform.localScale = Vector3.one * echelle; c.transform.localPosition = -b.center * echelle;
        c.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = c.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
        mr.shadowCastingMode = ombre ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        c.layer = 2;
    }

    // ------------------------------------------------------------------ ombre, cible et bande au sol (plaques plates)
    Material Ombre_Mat()
    {
        if (!matOmbre) { Textures(); matOmbre = new Material(Shader.Find("Sprites/Default")) { mainTexture = texRond, renderQueue = 3001 }; }
        return matOmbre;
    }
    Material Cible_Mat()
    {
        if (!matCible) { Textures(); matCible = new Material(Shader.Find("Sprites/Default")) { mainTexture = texAnneau, renderQueue = 3002 }; }
        return matCible;
    }
    Material Bande_Mat()
    {
        if (!matBande) matBande = new Material(Shader.Find("Sprites/Default")) { mainTexture = Texture2D.whiteTexture, renderQueue = 3002 };
        return matBande;
    }
    void Textures()
    {
        if (texRond) return;
        texRond = new Texture2D(64, 64, TextureFormat.RGBA32, false); texAnneau = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
        {
            float r = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f)) / 31.5f;
            float a = Mathf.Clamp01(1f - r); texRond.SetPixel(x, y, new Color(1, 1, 1, Mathf.SmoothStep(0, 1, a * 1.6f)));
            float ring = Mathf.Clamp01(1f - Mathf.Abs(r - 0.8f) / 0.1f) + (r < 0.12f ? 1f : 0f) + Mathf.Clamp01(1f - r) * 0.25f;
            texAnneau.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(ring)));
        }
        texRond.Apply(); texAnneau.Apply();
    }
    GameObject Plaque(string nom, Material m)
    {
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad); q.name = nom; Destroy(q.GetComponent<Collider>());
        var r = q.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        q.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        r.material.color = new Color(1, 1, 1, 0);
        return q;
    }
    static void Poser(GameObject q, Vector3 p, float diametre, Color c)
    {
        q.transform.position = p + Vector3.up * 0.006f; q.transform.localScale = new Vector3(diametre, diametre, 1f);
        q.GetComponent<MeshRenderer>().material.color = c;
    }
    void PoserBande(GameObject q, Vector3 p, float travers, float long_, Color c)
    {
        q.transform.SetPositionAndRotation(p + Vector3.up * 0.006f, Quaternion.LookRotation(Vector3.down, R));   // y local = sens de la course
        q.transform.localScale = new Vector3(travers, long_, 1f);
        q.GetComponent<MeshRenderer>().material.color = c;
    }

    // ------------------------------------------------------------------ effets
    ParticleSystem Systeme(string nom, Color c, Vector2 vie, Vector2 vitesse, Vector2 taille, float grav, ParticleSystemShapeType forme, float rayon)
    {
        if (!psMat) { Textures(); psMat = new Material(Shader.Find("Sprites/Default")) { mainTexture = texRond }; }
        var go = new GameObject(nom); go.transform.SetParent(transform, false); go.transform.rotation = Quaternion.Euler(-90, 0, 0);
        var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var mm = ps.main; mm.loop = false; mm.playOnAwake = false; mm.startLifetime = new ParticleSystem.MinMaxCurve(vie.x, vie.y);
        mm.startSpeed = new ParticleSystem.MinMaxCurve(vitesse.x, vitesse.y); mm.startSize = new ParticleSystem.MinMaxCurve(taille.x, taille.y);
        mm.startColor = c; mm.simulationSpace = ParticleSystemSimulationSpace.World; mm.gravityModifier = grav; mm.maxParticles = 400;
        var em = ps.emission; em.rateOverTime = 0;
        var sh = ps.shape; sh.shapeType = forme; sh.radius = rayon;
        var col = ps.colorOverLifetime; col.enabled = true; var gr = new Gradient();
        gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1f, 0), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1) }); col.color = gr;
        var rd = go.GetComponent<ParticleSystemRenderer>(); rd.sharedMaterial = psMat; rd.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return ps;
    }
    void Poussiere(Vector3 p, int n)
    {
        if (!poussiere)
        {
            poussiere = Systeme("Fx_Poussiere_Dechets", new Color(0.62f, 0.6f, 0.57f, 0.7f), new Vector2(0.4f, 1.0f), new Vector2(0.15f, 0.6f), new Vector2(0.05f, 0.13f), 0.05f, ParticleSystemShapeType.Hemisphere, 0.06f);
            var sz = poussiere.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 0.6f, 1, 1.6f));
        }
        poussiere.transform.position = p + Vector3.up * 0.02f; poussiere.Emit(n);
    }
    void Eclats(Vector3 p, int n, int kind)
    {
        if (!eclats) eclats = Systeme("Fx_Eclats_Dechets", Color.white, new Vector2(0.4f, 0.8f), new Vector2(0.6f, 1.4f), new Vector2(0.012f, 0.03f), 1.2f, ParticleSystemShapeType.Hemisphere, 0.04f);
        var em = new ParticleSystem.EmitParams();
        Color[] cs = kind == 0 ? new[] { new Color(.1f, .1f, .12f), new Color(.85f, .82f, .7f), new Color(.4f, .6f, .3f) }
                   : kind == 1 ? new[] { new Color(.72f, .52f, .3f), new Color(.55f, .38f, .2f) }
                   : new[] { new Color(.85f, .85f, .9f), new Color(.9f, .2f, .25f), new Color(.3f, .7f, .9f) };
        eclats.transform.position = p + Vector3.up * 0.03f;
        for (int i = 0; i < n; i++) { em.startColor = cs[Random.Range(0, cs.Length)]; eclats.Emit(em, 1); }
    }
    void Fumee()
    {
        if (fumee || !visuel) return;
        fumee = Systeme("Fx_Echappement", new Color(0.35f, 0.35f, 0.38f, 0.45f), new Vector2(0.8f, 1.6f), new Vector2(0.1f, 0.3f), new Vector2(0.08f, 0.16f), -0.08f, ParticleSystemShapeType.Cone, 0.02f);
        var mm = fumee.main; mm.loop = true; mm.playOnAwake = true;
        var em = fumee.emission; em.rateOverTime = 14f;
        var sz = fumee.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 0.5f, 1, 2.6f));
        var sh = fumee.shape; sh.angle = 12f;
        fumee.transform.SetParent(visuel, false);
        fumee.transform.position = visuel.position + Vector3.up * 2.35f + R * 0.95f - Vector3.Cross(R, Vector3.up) * 0.85f;   // cheminée derrière la cabine
        fumee.transform.rotation = Quaternion.LookRotation(Vector3.up - R * 0.4f);
        fumee.Play();
    }

    GameObject Boite(string n, Vector3 s, Color c)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = n; g.transform.localScale = s;
        g.GetComponent<Renderer>().material.color = c;
        g.GetComponent<Collider>().isTrigger = true;
        return g;
    }
    GameObject Canette()
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); g.name = "Canette";
        g.transform.localScale = new Vector3(0.07f, 0.05f, 0.07f); g.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        g.GetComponent<Renderer>().material.color = new Color(.9f, .2f, .25f);
        Destroy(g.GetComponent<Collider>()); var sc = g.AddComponent<SphereCollider>(); sc.isTrigger = true; sc.radius = 0.6f;
        return g;
    }
}

/// Canette ou bouteille qui roule vers les jouets : elle bouscule le jouet touché, sans dégâts (01/01/2027).
public class ToyDechetRoulant : MonoBehaviour
{
    public ToyCamionPoubelle owner; public float vitesse, rayon = 0.03f; public Vector3 R; bool fait;
    void Update() { transform.position += R * vitesse * Time.deltaTime; transform.Rotate(Vector3.Cross(R, Vector3.up), vitesse / rayon * Mathf.Rad2Deg * Time.deltaTime, Space.World); }
    void OnTriggerEnter(Collider o)
    {
        if (fait) return; var p = o.GetComponentInParent<Proto25DPlayer>(); if (!p || !owner) return;
        fait = true; owner.Bousculer(p); Destroy(gameObject, 0.05f);
    }
}

/// Encombrant à glisser dessous : un jouet debout qui le percute est arrêté (et prévenu).
public class ToyEncombrant : MonoBehaviour
{
    [HideInInspector] public Vector3 cible;
    static float dernier;
    // 30/12/2026 : il ne devient plus transparent quand on passe devant (demande de Rafael), il reste toujours visible.
    /// Collé contre l'encombrant à l'arrêt, une glissade normale ne démarre pas (il faut de l'élan) : « bas » la lance quand même.
    void OnCollisionStay(Collision c)
    {
        var p = c.collider.GetComponentInParent<Proto25DPlayer>(); if (!p || p.IsSliding || !p.WantsDown) return;
        p.ForceSlide(Vector3.Dot(transform.position - p.transform.position, p.right));
    }
    void OnCollisionEnter(Collision c)
    {
        var p = c.collider.GetComponentInParent<Proto25DPlayer>(); if (!p || p.IsSliding) return;
        if (Time.time - dernier < 1.5f) return; dernier = Time.time;
        ToyPartyManager.Notify("GLISSE DESSOUS !");
        ToyAudio.Sfx("atterrissage", 0.35f, 0.7f);
    }
}

/// Objet de la rue retiré seulement une fois derrière la caméra (hors du cadre), ou au bout de sa vie en rétrécissant.
public class ToyNettoyageRue : MonoBehaviour
{
    public Vector3 R = Vector3.left; public float fin = float.MaxValue; float t0 = -1f; Vector3 s0;
    void Update()
    {
        var fp = ToyCameraBlender34.FramePoint;
        if (fp.HasValue && Vector3.Dot(transform.position - fp.Value, R) < -3.2f) { Destroy(gameObject); return; }   // passé derrière la caméra
        if (Time.time < fin) return;
        if (t0 < 0f) { t0 = Time.time; s0 = transform.localScale; }
        float k = (Time.time - t0) / 0.5f;
        if (k >= 1f) Destroy(gameObject); else transform.localScale = s0 * (1f - k * k);
    }
}
