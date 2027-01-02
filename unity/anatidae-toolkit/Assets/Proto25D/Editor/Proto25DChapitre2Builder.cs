/*
 Anatidae > Proto 2,5D > 10. Chapitre 2 (rue + égouts)   — 29/12/2026, plan : docs/niveaux/CHAPITRE-2-LD.md
 Construit la scène additive Proto25D_Chapitre2.unity à partir des exports Blender
   Map/RT_Route.fbx  (rue de Mathis, X Blender 75,5 – 99,5)      et     Map/EG_Egouts.fbx (égouts, X 99,5 – 180)
 (export : blender -b niveau_route_v1.blend -P blender/niveaux/export_unity_proto25d.py -- <Map> RT_Route EG_Egouts).
 Calque gameplay lu par nom (blender/niveaux/build_egouts.py) :
   EG_GP_P..       plateforme : collision = la boîte exacte (pas d'extension jusqu'au sol comme au chapitre 1)
   EG_GP_Radeau_.. radeau : plateforme qui flotte (petit balancement)
   EG_GP_G..       point de grappin           EG_GP_Eau_..  eau : danger          EG_GP_Cle_..  clé (pièce selon X)
   EG_MECA_Echelle_ / Vanne_ / Jet_ / Crue_ / Passage_ / Boss_Depart / Carton_Jouets / Sortie_Chapitre
 Rue : sol plein, couvercle de la bouche d'égout (X 99,75 – 100,65), camion provisoire (celui de Mathis, Rafael fera le vrai).
 Ne touche à aucune autre scène ; la scène est ajoutée aux Build Settings et au chargeur de la scène Jeu.
 Relancer le menu reconstruit tout (la scène du chapitre 2 est à Rafael pour l'instant ; lumières : Adam).
*/
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Proto25DChapitre2Builder
{
    // 02/01/2027 (Rafael) : rats coincés ou trop proches, déplacés à la main. Prioritaires sur les marqueurs de build_egouts.py.
    // x = X Blender, h = hauteur au-dessus du sol des égouts, ronde = demi-largeur de la ronde.
    const float Proto25DFloorEgouts = -7.5f;
    static readonly Dictionary<string, (float x, float h, float ronde)> PostesPnj = new Dictionary<string, (float x, float h, float ronde)>
    {
        ["Rat_2_Z1"] = (104.2f, 1.13f, 0.5f), ["Rat_3_Z1"] = (106.6f, 1.13f, 0.3f),          // le 3 était dans un trou de 1 m, à 1,4 m du 4
        ["Soldat_2"] = (122.6f, 0.72f, 1.0f), ["Soldat_3"] = (127.35f, 1.13f, 0.5f),          // étaient entre les barricades : station de pompage
        ["Soldat_4"] = (215.25f, 2.85f, 0.35f),                                              // devant la porte du repaire
    };

    const string Root = "Assets/Proto25D", ScenePath = Root + "/Proto25D_Chapitre2.unity", MatDir = Root + "/Map/Materiaux_Chapitre2";
    const float F = -2.6f;                // sol de la rue (Z Blender)
    [System.Serializable] class LightInfo { public string name, type; public float[] pos, dir, color; public float energy, spot, size; }
    [System.Serializable] class EmisInfo { public string name; public float[] color; public float strength; }
    [System.Serializable] class MapInfo { public float lane_y; public float[] spawn; public LightInfo[] lights; public EmisInfo[] emissive; public float[] bounds_x; }
    class Level { public MapInfo info; public GameObject go; public Vector3 O, AX, AY, AZ; public Vector3 B2U(float x, float y, float z) => O + AX * x + AY * y + AZ * z; }

    static readonly Vector3 R = Vector3.left, D = Vector3.back;   // Blender +X = Unity -X ; profondeur : Blender +Y = Unity -Z
    static Vector3 P(float x, float z) => new Vector3(-x, z, -2.15f);      // point du couloir de jeu (Y Blender 2,15)

    static readonly (float x0, string nom)[] Pieces = { (99.5f, "LE COLLECTEUR"), (117.5f, "LA STATION DE POMPAGE"), (134f, "L'ATELIER DE RAZOR"), (144f, "LA DÉCHARGE"),
        (160f, "LA GRANDE CITERNE"), (174f, "LE RING DE BRUISER"), (186f, "LE TERRITOIRE DU RAT KING"), (216f, "LE REPAIRE") };   // 3 zones (01/01/2027)
    static string PieceDe(float x) { string n = "LA RUE"; foreach (var p in Pieces) if (x >= p.x0) n = p.nom; return n; }

    [MenuItem("Anatidae/Proto 2,5D/10. Chapitre 2 (rue + égouts)")]
    public static void Build()
    {
        if (!File.Exists($"{Root}/Map/EG_Egouts.fbx")) { EditorUtility.DisplayDialog("Chapitre 2", "Map/EG_Egouts.fbx manque : exporter d'abord les égouts depuis Blender.", "OK"); return; }
        // scène créée EN PLUS des scènes ouvertes (rien n'est fermé ni sauvé chez les autres), puis refermée
        var old = SceneManager.GetSceneByPath(ScenePath); if (old.IsValid()) EditorSceneManager.CloseScene(old, true);
        var actif = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        Directory.CreateDirectory(MatDir);
        if (Directory.Exists(TexDir)) ImporterTextures();
        var mats = new Dictionary<string, Material>();
        var root = new GameObject("CHAPITRE_2");
        var grappins = new List<Transform>();

        Level rue = File.Exists($"{Root}/Map/RT_Route.fbx") ? Load("RT_Route", root.transform, mats) : null;
        var eg = Load("EG_Egouts", root.transform, mats);
        RangerParSalle(eg);
        var gp = new GameObject("CH2_Gameplay").transform; gp.SetParent(root.transform);

        // ---------------- rue
        if (rue != null) { RueColliders(rue, gp); ViderChaussee(rue); }
        Plein("Col_Sol_Rue", 75.4f, 99.75f, F - 0.4f, F, gp);
        Plein("Col_Trottoir_Fin", 100.65f, 232.4f, F - 0.4f, F, gp);
        var couvercle = Plein("Col_Couvercle_Bouche", 99.75f, 100.65f, F - 0.1f, F, gp);
        var cv = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.DestroyImmediate(cv.GetComponent<Collider>());
        cv.name = "Couvercle_Bouche_Visuel"; cv.transform.SetParent(gp); cv.transform.position = new Vector3(-100.2f, F + 0.004f, -2.15f); cv.transform.localScale = new Vector3(0.8f, 0.004f, 0.8f);
        cv.GetComponent<MeshRenderer>().sharedMaterial = Mat("CH2_Fonte", new Color(.22f, .22f, .27f), 0.5f);
        var murFin = Plein("Col_Mur_Fin_Rue", 101.0f, 101.15f, F, F + 3f, gp);

        // ---------------- égouts : calque gameplay
        float laneD = -2.15f;
        var filtres = eg.go.GetComponentsInChildren<MeshFilter>(true);
        var meca = new Dictionary<string, Bounds>();
        int nP = 0, nE = 0, nK = 0, nR = 0;
        foreach (var f in filtres)
        {
            string n = f.name; var mr = f.GetComponent<MeshRenderer>(); if (!mr) continue;
            var b = mr.bounds;
            if (n.StartsWith("EG_MECA_")) { meca[n] = b; mr.enabled = false; continue; }
            if (n.StartsWith("EG_Brume") || n.StartsWith("EG_Rayon_")) { mr.enabled = false; continue; }   // brume et rayons des rendus Blender
            if (!n.StartsWith("EG_GP_")) continue;                                    // égouts v2 : seul le calque GP a des collisions
            mr.enabled = false;
            if (System.Text.RegularExpressions.Regex.IsMatch(n, @"^EG_GP_G\d")) { grappins.Add(f.transform); continue; }
            if (n.StartsWith("EG_GP_Eau_"))
            {
                var z = Boite("Danger_" + n, b, laneD, true, gp, 0.05f); z.gameObject.AddComponent<ToyHazard>().Init(ToyHazard.Kind.Danger, "l'eau des égouts"); nE++; continue;
            }
            if (n.StartsWith("EG_GP_Cle_"))
            {
                var key = GameObject.CreatePrimitive(PrimitiveType.Sphere); key.name = "Cle_" + n.Substring(10);
                key.transform.SetParent(gp); key.transform.position = new Vector3(b.center.x, b.center.y + 0.03f, laneD); key.transform.localScale = Vector3.one * 0.04f;
                var sc = key.GetComponent<SphereCollider>(); sc.isTrigger = true; sc.radius = 1.5f;
                key.GetComponent<MeshRenderer>().sharedMaterial = Mat("CH2_Cle", new Color(.2f, .9f, .5f), 0.6f);
                var tk = key.AddComponent<ToyKey>(); tk.room = PieceDe(-b.center.x); tk.label = n.Substring(10).Replace('_', ' '); nK++; continue;
            }
            var col = Boite("Col_" + n, b, laneD, false, gp, 0.3f); nP++;
            if (n.StartsWith("EG_GP_Radeau_"))
            {
                col.gameObject.AddComponent<ToyRadeau>(); nR++;
                // 01/01/2027 : la collision monte jusqu'au dessus du visuel (valise, tapis roulé : on s'enfonçait dedans)
                var vis = eg.go.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "EG_" + n.Substring(6));
                if (vis)
                {
                    float haut = float.MinValue; foreach (var r in vis.GetComponentsInChildren<Renderer>(true)) haut = Mathf.Max(haut, r.bounds.max.y);
                    var bc = col.GetComponent<BoxCollider>();
                    if (haut > b.max.y + 0.03f) { float bas = b.min.y; bc.size = new Vector3(bc.size.x, haut - bas, bc.size.z); col.position = new Vector3(col.position.x, (haut + bas) * 0.5f, col.position.z); }
                }
            }
        }

        // ---------------- mécanismes
        var jets = new List<Collider>();
        foreach (var kv in meca.Where(k => k.Key.StartsWith("EG_MECA_Jet_")))
        {
            var b = kv.Value; var z = Boite("Jet_" + kv.Key.Substring(12), b, laneD, true, gp, 0.12f);
            var hz = z.gameObject.AddComponent<ToyHazard>(); hz.Init(ToyHazard.Kind.Danger, "le jet d'eau");
            int i = int.Parse(kv.Key.Substring(12)); hz.pulse = true; hz.pulsePeriod = 2.4f; hz.pulseOn = 1.0f; hz.pulseOffset = i == 2 ? 1.2f : 0f;
            var vis = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.DestroyImmediate(vis.GetComponent<Collider>());
            vis.name = "Jet_Eau_Visuel_" + i; vis.transform.SetParent(z, false); vis.transform.localScale = new Vector3(b.size.x * 0.7f, b.size.y * 0.5f, b.size.x * 0.7f);   // colonne de vapeur à la taille du jet
            vis.GetComponent<MeshRenderer>().sharedMaterial = Mat("CH2_Jet", new Color(.55f, .9f, 1f, .6f), 0.9f, true);
            hz.pulseVisualName = vis.name;
            jets.Add(z.GetComponent<Collider>());
        }
        ToyLever vanneCrue = null;
        foreach (var kv in meca.Where(k => k.Key.StartsWith("EG_MECA_Vanne_")))
        {
            var go = new GameObject("Vanne_" + kv.Key.Substring(14)); go.transform.SetParent(gp); go.transform.position = new Vector3(kv.Value.center.x, kv.Value.center.y, laneD);
            var sc = go.AddComponent<SphereCollider>(); sc.isTrigger = true; sc.radius = 0.15f;
            var lv = go.AddComponent<ToyLever>(); lv.label = "LA VANNE";
            if (kv.Key.EndsWith("E2") || kv.Key.EndsWith("Z2"))
            {
                var op = go.AddComponent<ToyOpenable>(); op.disableOnOpen = jets.ToArray(); lv.targets = new[] { op }; lv.label = "LA VANNE : JETS COUPÉS";
                foreach (var j in jets) j.GetComponent<ToyHazard>().pulseVisualName = null;   // les visuels restent pilotés par le collider coupé
            }
            else { vanneCrue = lv; lv.label = "LA VANNE DE CRUE"; }
        }
        foreach (var kv in meca.Where(k => k.Key.StartsWith("EG_MECA_Echelle_")))
        {
            var b = kv.Value; var z = Boite("Echelle_" + kv.Key.Substring(16), b, laneD, true, gp, 0.2f);
            var cz = z.gameObject.AddComponent<ToyClimbZone>(); cz.label = "Échelle"; cz.exitTarget = new Vector3(b.center.x + R.x * 0.12f, b.max.y - 0.08f, laneD);
        }
        foreach (var kv in meca.Where(k => k.Key.StartsWith("EG_MECA_Crue_")))
        {
            var b = kv.Value; var crue = new GameObject("Crue_Bassin").AddComponent<ToyCrue>(); crue.transform.SetParent(gp);
            var z = Boite("Crue_Danger", b, laneD, true, crue.transform, 0.06f); z.gameObject.AddComponent<ToyHazard>().Init(ToyHazard.Kind.Danger, "la crue");
            crue.zone = z.GetComponent<BoxCollider>(); crue.vanne = vanneCrue;
            crue.bas = b.min.y; crue.haut = b.max.y; crue.duree = 30f;
            var s = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(s.GetComponent<Collider>());
            s.name = "Crue_Surface"; s.transform.SetParent(crue.transform); s.transform.position = new Vector3(b.center.x, crue.bas, -1.6f); s.transform.localScale = new Vector3(b.size.x, 0.02f, 1.7f);
            s.GetComponent<MeshRenderer>().sharedMaterial = Mat("CH2_Crue", new Color(.2f, .55f, .75f, .75f), 0.95f, true);
            crue.surface = s.transform;
        }
        foreach (var kv in meca.Where(k => k.Key.StartsWith("EG_MECA_Passage_")))
        {
            var b = kv.Value; float x = -b.center.x + 0.25f;
            var cp = Boite("Reprise_" + kv.Key.Substring(16), new Bounds(new Vector3(-x, b.min.y + 0.6f, laneD), new Vector3(0.3f, 1.2f, 0.3f)), laneD, true, gp, 0.6f).gameObject.AddComponent<ToyCheckpoint>();
            cp.roomName = PieceDe(x + 0.1f); cp.respawn = new Vector3(-x, b.min.y + 0.01f, laneD);
        }
        // arrivée dans le collecteur
        var cp0 = Boite("Reprise_Collecteur", new Bounds(P(100.9f, F - 4.9f + 0.6f), new Vector3(0.3f, 1.2f, 0.3f)), laneD, true, gp, 0.6f).gameObject.AddComponent<ToyCheckpoint>();
        cp0.roomName = "LE COLLECTEUR"; cp0.respawn = P(100.9f, F - 4.9f + 0.01f);

        var bossDepart = new GameObject("CH2_Boss_Depart (Rafael : placer le boss ici)"); bossDepart.transform.SetParent(gp);
        if (meca.TryGetValue("EG_MECA_Boss_Depart", out var bb)) bossDepart.transform.position = new Vector3(bb.center.x, bb.min.y, laneD);
        ToyCartonJouets prison = null;
        if (meca.TryGetValue("EG_MECA_Carton_Jouets", out var cb))
        {
            var z = Boite("Carton_Jouets_Prisonniers", cb, laneD, true, gp, 0.4f); prison = z.gameObject.AddComponent<ToyCartonJouets>();
            var cage = eg.go.GetComponentsInChildren<Transform>(true).Where(t => t.name.Contains("Cage") || t.name.Contains("Barreau")).Select(t => t.gameObject).ToArray();
            prison.barreaux = cage;
            // 01/01/2027 : le carton et le jouet à sauver de Rafael (MovingBox.glb, MechaOwl.glb) remplacent la cage
            if (Directory.Exists("Assets/Proto25D/Boss/CartonJouets") && Directory.Exists("Assets/Proto25D/Boss/MechaOwl"))
            {
                foreach (var c in cage) c.SetActive(false);
                prison.barreaux = new GameObject[0];
                var pos = new Vector3(cb.center.x, cb.min.y, laneD - 0.25f);
                var mc = Proto25DBossBuilder.Prepare("CartonJouets", "EXIT_BOX");
                var carton = Proto25DBossBuilder.MakeModel(gp, "Carton_Jouets_Modele", pos, mc, 1f, 0f);
                Proto25DBossBuilder.Hauteur(carton, 0.34f);
                var mo = Proto25DBossBuilder.Prepare("MechaOwl", "IDLE");
                var hibou = Proto25DBossBuilder.MakeModel(gp, "Hibou_A_Sauver", pos, mo, 1f, 0f);
                Proto25DBossBuilder.Hauteur(hibou, 0.16f);
                foreach (var h in new[] { carton, hibou }) h.transform.Find("Pivot").rotation = Quaternion.LookRotation(Vector3.back, Vector3.up);   // face à la caméra
                prison.carton = carton.GetComponentInChildren<Animator>(); prison.hibou = hibou.GetComponentInChildren<Animator>();
            }
        }
        float xSortie = meca.TryGetValue("EG_MECA_Sortie_Chapitre", out var sb) ? -sb.center.x - 0.1f : 231.3f;
        // ---------------- le Rat King (modèle et animations de Rafael, 29/12/2026 ; arrivée à moto le 01/01/2027)
        float xSortieBoss = meca.TryGetValue("EG_MECA_Arene_Boss", out var ab) ? -ab.min.x : 229.35f;
        if (Directory.Exists("Assets/Proto25D/Boss/RatKing"))
        {
            var mr = Proto25DBossBuilder.Prepare("RatKing", "Idle");
            var rat = Proto25DBossBuilder.MakeModel(gp, "Boss_RatKing", bossDepart.transform.position, mr, 0.07f, 0f);   // ≈ 0,52 m : gros à côté du jouet (0,15 m), sans boucher la vue de 3/4
            var rb = rat.AddComponent<ToyRatBoss>();
            rb.pivot = rat.transform.Find("Pivot"); rb.anim = rat.GetComponentInChildren<Animator>();
            rb.pvMax = 10; rb.invulnerable = 1.2f;                                          // plus solide que Ginger et Aspiro (6 PV), petit répit entre deux coups
            // repaire décalé de 52 m par l'agrandissement des égouts (3 zones)
            rb.xSortieArene = xSortieBoss; rb.xMin = xSortieBoss - 6.55f; rb.xMax = xSortieBoss - 1.15f; rb.declencheur = xSortieBoss - 7.95f;
            rb.xTrone = xSortieBoss - 3.52f; rb.xAtterrissage = xSortieBoss - 3.35f;
            if (Directory.Exists("Assets/Proto25D/Boss/RatKingMoto"))
            {
                var mm = Proto25DBossBuilder.Prepare("RatKingMoto", "SpawnMoto");
                var moto = Proto25DBossBuilder.MakeModel(rb.pivot, "Moto_RatKing", bossDepart.transform.position, mm, 1f, 0f);   // enfant du Pivot du rat : même échelle, elle le suit pendant l'arrivée
                moto.transform.Find("Pivot").localScale = Vector3.one;
                rb.moto = moto.GetComponentInChildren<Animator>(); rb.motoPere = rb.pivot;
                rb.sousTitre = "il garde Hulo, « le mouchard » qui a fait chasser les rats !";
            }
            if (prison) prison.attendreBoss = true;
        }
        // ---------------- RAZOR et BRUISER (sous-boss, 01/01/2027) : une arène chacun, puis une version affaiblie dans le territoire
        SousBoss(meca, gp, eg.go, laneD, "Razor", "RAZOR", "le mécano du gang veut démonter Hulo pour ses pièces !", "EG_MECA_SousBoss_Razor", "EG_MECA_Arene_Razor", 0.45f, 5, true,
                 "WrenchSlam", "DirtyDash");
        SousBoss(meca, gp, eg.go, laneD, "Bruiser", "BRUISER", "le cogneur du gang garde le passage", "EG_MECA_SousBoss_Bruiser", "EG_MECA_Arene_Bruiser", 0.48f, 5, true,
                 "HeavyPipeSmash", "SuddenBoost");
        SousBoss(meca, gp, eg.go, laneD, "Razor", "RAZOR", "", "EG_MECA_Garde_Razor", "EG_MECA_Garde_Razor", 0.42f, 3, false, "WrenchSlam", "DirtyDash");
        SousBoss(meca, gp, eg.go, laneD, "Bruiser", "BRUISER", "", "EG_MECA_Garde_Bruiser", "EG_MECA_Garde_Bruiser", 0.45f, 3, false, "HeavyPipeSmash", "SuddenBoost");
        // ---------------- rats de base et soldats : un saut sur la tête les met K.O.
        int nPnj = 0;
        if (Directory.Exists("Assets/Proto25D/Boss/RatSoldat"))
        {
            var ms = Proto25DBossBuilder.Prepare("RatSoldat", "Idle");
            foreach (var kv in meca.Where(k => k.Key.StartsWith("EG_MECA_Pnj_")).OrderBy(k => k.Key))
            {
                var b = kv.Value; bool soldat = kv.Key.Contains("Soldat");
                if (-b.center.x < 102.5f) continue;                                           // pas sur le quai où l'on tombe dans les égouts
                // pas sous une passerelle basse (on doit pouvoir lui sauter sur la tête) : on cherche une place libre le long du marqueur
                Physics.SyncTransforms();
                float? libre = null; float solY = b.min.y; bool poste = PostesPnj.TryGetValue(kv.Key.Replace("EG_MECA_Pnj_", ""), out var po);
                if (poste) { libre = -po.x; solY = Proto25DFloorEgouts + po.h; }
                if (!poste) foreach (float o in new[] { 0f, 0.4f, -0.4f, 0.8f, -0.8f, 1.2f, -1.2f, 1.6f, -1.6f })
                {
                    var tete = new Vector3(b.center.x - o, b.min.y + 0.25f, laneD);
                    bool sol = Physics.Raycast(tete, Vector3.down, out var hs, 0.4f, Proto25DPlayer.SolidMask, QueryTriggerInteraction.Ignore) && Mathf.Abs(hs.point.y - b.min.y) < 0.06f;
                    if (sol && !ToyRatSoldat.Couvert(tete)) { libre = b.center.x - o; break; }
                }
                if (!libre.HasValue) { Debug.Log($"[Chapitre 2] {kv.Key} : pas de place dégagée, rat non posé"); continue; }
                var go = Proto25DBossBuilder.MakeModel(gp, kv.Key.Replace("EG_MECA_Pnj_", "Pnj_"), new Vector3(libre.Value, solY, laneD), ms, 1f, 0f);
                Proto25DBossBuilder.Hauteur(go, soldat ? 0.26f : 0.22f);
                var rs = go.AddComponent<ToyRatSoldat>();
                rs.pivot = go.transform.Find("Pivot"); rs.anim = go.GetComponentInChildren<Animator>(); rs.soldat = soldat;
                rs.ronde = poste ? po.ronde : Mathf.Clamp(b.size.x / 2f - 0.1f, 0.15f, 1.2f);
                rs.hauteurTete = soldat ? 0.24f : 0.2f;
                nPnj++;
            }
        }

        // ---------------- déroulé, camion provisoire
        var ch = new GameObject("ToyChapitre2").AddComponent<ToyChapitre2>(); ch.transform.SetParent(root.transform);
        ch.couvercle = couvercle; ch.couvercleVisuel = cv; ch.murFinRue = murFin; ch.prison = prison; ch.xSortie = xSortie;
        ch.grappins = grappins.ToArray();
        var camion = new GameObject("Camion_Poubelle").AddComponent<ToyCamionPoubelle>(); camion.transform.SetParent(root.transform);
        var modele = rue != null ? rue.go.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.StartsWith("RT_Camion")) : null;
        if (Directory.Exists("Assets/Proto25D/Boss/GarbageTruck"))
        {   // le camion poubelle animé de Rafael (blender/export_camion.py) : il roule (Rolling) et jette des déchets (ThrowGarbage)
            float xc = modele ? modele.position.x : -95f;
            if (modele) modele.gameObject.SetActive(false);                    // le camion de déménagement de Mathis reste dans la scène, caché
            // sur la voie du fond (Y 4,0) et loin devant : on le voit en entier au-dessus du couloir de jeu, et ses déchets volent vers les jouets
            // 30/12 : au milieu de la chaussée (Y 2,15, comme le couloir de jeu), environ 3 m devant les jouets : on le suit vraiment
            var piv = new GameObject("Camion_Visuel").transform; piv.SetParent(camion.transform); piv.position = new Vector3(xc, F, -2.15f);
            camion.avance = 7.8f;
            var bc = piv.gameObject.AddComponent<BoxCollider>(); bc.center = new Vector3(0f, 1.25f, 0f); bc.size = new Vector3(5.1f, 2.5f, 2.2f);   // on ne traverse pas le camion
            var rb = piv.gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.interpolation = RigidbodyInterpolation.Interpolate;
            var mt = Proto25DBossBuilder.Prepare("GarbageTruck", "Rolling");
            var t = Proto25DBossBuilder.MakeModel(piv, "Camion_Poubelle_Modele", piv.position, mt, 0.21f, 0.21f);   // 5,2 m de long, roues posées sur la rue
            t.transform.Find("Pivot").rotation = Quaternion.LookRotation(Vector3.left, Vector3.up);   // la cabine vers l'avant de la poursuite (X Blender croissant)
            camion.visuel = piv; camion.anim = t.GetComponentInChildren<Animator>();
        }
        else if (modele)
        {
            var piv = new GameObject("Camion_Visuel").transform; piv.SetParent(camion.transform); piv.position = new Vector3(modele.position.x, F, -2.6f);
            modele.SetParent(piv, true);
            foreach (var c in modele.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            camion.visuel = piv;
        }
        ch.camion = camion;

        // ---------------- lumières des égouts (réglages fins : Adam)
        Lumieres(eg); if (rue != null) Lumieres(rue);

        EditorSceneManager.SaveScene(scene, ScenePath);
        if (actif.IsValid()) SceneManager.SetActiveScene(actif);
        EditorSceneManager.CloseScene(scene, true);
        AjouterAuxBuildSettings();
        Debug.Log($"[Chapitre 2] Scène construite : {nP} plateformes ({nR} radeaux), {grappins.Count} grappins, {nK} clés, {nE} zones d'eau, {jets.Count} jets, {nPnj} rats (1 coup), sortie X {xSortie:F2}");
        AjouterAuChargeur();
    }

    /// Sous-boss RAZOR / BRUISER (ToyRatBoss sans moto) : au marqueur « quoi », combat entre les bords du marqueur « arene ».
    static void SousBoss(Dictionary<string, Bounds> meca, Transform gp, GameObject carte, float laneD, string modele, string nom, string sous, string quoi, string arene,
                         float hauteur, int pv, bool cine, string batte, string charge)
    {
        if (!Directory.Exists("Assets/Proto25D/Boss/" + modele) || !meca.TryGetValue(quoi, out var q) || !meca.TryGetValue(arene, out var a)) return;
        var m = Proto25DBossBuilder.Prepare(modele, "Idle");
        var go = Proto25DBossBuilder.MakeModel(gp, (cine ? "SousBoss_" : "Garde_") + modele, new Vector3(q.center.x, a.min.y, laneD), m, 1f, 0f);
        Proto25DBossBuilder.Hauteur(go, hauteur);
        var rb = go.AddComponent<ToyRatBoss>();
        rb.estRoi = false; rb.cinematique = cine; rb.nomAffiche = nom; rb.sousTitre = sous;
        rb.pivot = go.transform.Find("Pivot"); rb.anim = go.GetComponentInChildren<Animator>();
        float x0 = -a.max.x, x1 = -a.min.x, xq = -q.center.x;                              // X Blender
        rb.xSortieArene = x1; rb.xMin = x0 + 0.9f; rb.xMax = x1 - 0.9f; rb.declencheur = x0 + (cine ? 0.4f : 0.2f);
        rb.xTrone = xq; rb.xAtterrissage = xq; rb.troneHaut = 0f;
        // 01/01/2027 : en attendant, il se tient derrière le couloir de jeu, mais jamais DANS un objet du décor (vu dans le survol)
        rb.troneDerriere = 0f;
        var pied = new Vector3(q.center.x, a.min.y, laneD);
        if (cine) foreach (float d in new[] { 0.9f, 1.1f, 0.7f, 0.5f, 0.35f, 0.2f, 0f })
            if (EspaceLibre(pied + Vector3.back * d, hauteur, hauteur * 0.45f, carte)) { rb.troneDerriere = d; break; }
        if (!EspaceLibre(pied + Vector3.back * rb.troneDerriere, hauteur, hauteur * 0.45f, carte))
            Debug.LogWarning($"[Chapitre 2] {nom} ({quoi}) : pas de place libre trouvée, il reste sur le couloir de jeu");
        else Debug.Log($"[Chapitre 2] {nom} ({quoi}) : place libre à {rb.troneDerriere:F2} m derrière le couloir");
        rb.pvMax = pv; rb.invulnerable = cine ? 0.8f : 0.6f;                               // Ginger et Aspiro : 6 PV
        rb.hauteurTete = hauteur * 0.92f; rb.rayon = hauteur * 0.3f;
        rb.clipBatte = batte; rb.clipQueue = batte; rb.clipVentre = batte; rb.clipCharge = charge; rb.clipElan = "SuddenBoost";
        rb.clipKO = "LosingBalance"; rb.clipSonne = "PanickedLookBack"; rb.clipSpawn = "Landing";
        if (!cine) { rb.intervalleRepos = 12f; rb.vitessePoursuite = 0.45f; }
    }

    /// Volume (pieds en « pied », hauteur h, demi-largeur r) sans collision de jeu ni objet de décor visible qui le traverse.
    static bool EspaceLibre(Vector3 pied, float h, float r, GameObject carte)
    {
        Physics.SyncTransforms();
        var c = pied + Vector3.up * (h * 0.5f + 0.03f); var ext = new Vector3(r, h * 0.5f - 0.02f, r);
        foreach (var col in Physics.OverlapBox(c, ext, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
            if (col.gameObject.layer != 2) return false;
        // le décor des égouts est fusionné par matériau (gros maillages) : on teste les triangles, via des MeshCollider temporaires
        var boite = new Bounds(c, ext * 2f);
        var temp = new List<MeshCollider>(); bool libre = true;
        foreach (var mr in carte.GetComponentsInChildren<MeshRenderer>())
        {
            if (!mr.enabled || !mr.bounds.Intersects(boite) || mr.GetComponent<Collider>()) continue;   // calque GP, marqueurs : cachés
            var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
            temp.Add(mr.gameObject.AddComponent<MeshCollider>());
        }
        if (temp.Count > 0)
        {
            Physics.SyncTransforms();
            foreach (var col in Physics.OverlapBox(c + Vector3.up * 0.02f, ext - new Vector3(0, 0.02f, 0), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                if (col is MeshCollider mc && temp.Contains(mc)) { libre = false; break; }
        }
        foreach (var mc in temp) Object.DestroyImmediate(mc);
        if (!libre) return false;
        return true;
    }

    // ------------------------------------------------------------------ chargement et matériaux
    static Level Load(string name, Transform parent, Dictionary<string, Material> mats)
    {
        var lv = new Level { info = JsonUtility.FromJson<MapInfo>(File.ReadAllText($"{Root}/Map/{name}_info.json")) };
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Map/{name}.fbx");
        lv.go = (GameObject)PrefabUtility.InstantiatePrefab(asset); lv.go.name = "Map_" + name; lv.go.transform.SetParent(parent);
        PrefabUtility.UnpackPrefabInstance(lv.go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        var all = lv.go.GetComponentsInChildren<Transform>(true);
        Transform Fd(string n) => all.FirstOrDefault(t => t.name == n);
        if (Fd("REF_O")) { lv.O = Fd("REF_O").position; lv.AX = Fd("REF_X").position - lv.O; lv.AY = Fd("REF_Y").position - lv.O; lv.AZ = Fd("REF_Z").position - lv.O; }
        else { lv.O = Vector3.zero; lv.AX = Vector3.left; lv.AY = Vector3.back; lv.AZ = Vector3.up; }
        var emis = (lv.info.emissive ?? new EmisInfo[0]).GroupBy(e => e.name).ToDictionary(g => g.Key, g => g.First());
        foreach (var r in lv.go.GetComponentsInChildren<MeshRenderer>(true))
        {
            var ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++)
            {
                var m = ms[i]; if (!m) continue;
                if (!mats.TryGetValue(m.name, out var c))
                {
                    string p = $"{MatDir}/{string.Concat(m.name.Split(Path.GetInvalidFileNameChars()))}.mat";
                    AssetDatabase.DeleteAsset(p);
                    c = new Material(m) { name = m.name };
                    if (emis.TryGetValue(m.name, out var e))
                    {
                        c.EnableKeyword("_EMISSION");
                        c.SetColor("_EmissionColor", new Color(e.color[0], e.color[1], e.color[2]) * Mathf.Clamp(e.strength * 0.25f, 0.6f, 4f));
                        c.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                    }
                    Proto25DUrp.ToUrpLit(c);
                    if (c.HasProperty("_Smoothness")) c.SetFloat("_Smoothness", Mathf.Min(c.GetFloat("_Smoothness"), 0.45f));
                    foreach (var tr in Transparents) if (m.name.StartsWith(tr.nom)) Transparent(c, tr.alpha, tr.emission);
                    // émissifs plafonnés comme ceux de la maison (menu 8 « Lumières confortables ») : halo doux, pas de taches brûlées
                    if (c.IsKeywordEnabled("_EMISSION") && c.HasProperty("_EmissionColor"))
                    { var ec = c.GetColor("_EmissionColor"); if (ec.maxColorComponent > Proto25DLighting.EmissionMax) c.SetColor("_EmissionColor", ec * (Proto25DLighting.EmissionMax / ec.maxColorComponent)); }
                    Texturer(c);
                    AssetDatabase.CreateAsset(c, p); mats[m.name] = c;
                }
                ms[i] = c;
            }
            r.sharedMaterials = ms;
        }
        // REF_*, caméras de rendu : cachés
        foreach (var t in all) if (t && (t.name.StartsWith("REF_") || t.name.Contains("_CAM_"))) { var mr = t.GetComponent<MeshRenderer>(); if (mr) mr.enabled = false; }
        return lv;
    }

    // ---- textures (29/12/2026) : les motifs procéduraux de Blender n'arrivent pas dans Unity. On pose des textures répétées
    // (blender/niveaux/textures_egouts.py -> Map/Textures_Chapitre2), claires et multipliées par la couleur du matériau :
    // la teinte reste celle de Blender, comme les aplats de la maison, avec en plus joints, blocs et relief (normal map).
    // Les UV des égouts sont en mètres (projection cubique de build_egouts.py) : tuile = taille d'un motif en mètres.
    const string TexDir = Root + "/Map/Textures_Chapitre2";
    static readonly (string prefixe, string tex, float tuile, float relief)[] Textures =
    {
        ("EG_Pierre_Bleue", "Pierre", 1.4f, 0.9f), ("EG_Pierre_Quai", "Pierre", 1.0f, 0.8f), ("EG_Brique_Sale", "Briques", 0.6f, 1f),
        ("EG_Beton_Vieux", "Beton", 1.8f, 0.6f), ("EG_Beton_Mouille", "Beton", 1.3f, 0.5f), ("EG_Beton_Panneaux", "Panneaux", 1.6f, 0.7f),
        ("EG_Carrelage_Sale", "Carrelage", 1.0f, 0.6f), ("EG_Trottoir", "Carrelage", 2.4f, 0.5f), ("EG_Terre", "Beton", 0.8f, 0.6f),
        ("EG_Bois_Palette", "Bois", 0.5f, 0.7f), ("EG_Bois_Pourri", "Bois", 0.7f, 0.7f),
        ("EG_Metal_Rouille", "Rouille", 0.7f, 0.6f), ("EG_Acier_Sale", "Metal", 0.8f, 0.4f), ("EG_Metal_Peint", "Metal", 0.8f, 0.4f), ("EG_Tuyau_Gris", "Metal", 0.8f, 0.3f),
    };

    static void ImporterTextures()
    {
        foreach (var p in Directory.GetFiles(TexDir, "*.png"))
        {
            var ti = AssetImporter.GetAtPath(p.Replace('\\', '/')) as TextureImporter; if (!ti) continue;
            bool normal = p.EndsWith("_N.png");
            var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (ti.textureType == type && ti.wrapMode == TextureWrapMode.Repeat && ti.maxTextureSize == 512) continue;
            ti.textureType = type; ti.wrapMode = TextureWrapMode.Repeat; ti.mipmapEnabled = true; ti.anisoLevel = 4; ti.maxTextureSize = 512;
            ti.sRGBTexture = !normal; ti.SaveAndReimport();
        }
    }

    static void Texturer(Material c)
    {
        foreach (var t in Textures)
        {
            if (!c.name.StartsWith(t.prefixe)) continue;
            var alb = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/EG_Tex_{t.tex}.png");
            var nrm = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/EG_Tex_{t.tex}_N.png");
            if (!alb) return;
            var sc = Vector2.one / t.tuile;
            c.SetTexture("_BaseMap", alb); c.SetTextureScale("_BaseMap", sc);
            if (nrm) { c.SetTexture("_BumpMap", nrm); c.SetTextureScale("_BumpMap", sc); c.SetFloat("_BumpScale", t.relief); c.EnableKeyword("_NORMALMAP"); }
            // la texture est claire (≈ 0,9) : on remonte un peu la couleur pour garder la même valeur moyenne
            var col = c.GetColor("_BaseColor"); c.SetColor("_BaseColor", new Color(Mathf.Min(1, col.r * 1.1f), Mathf.Min(1, col.g * 1.1f), Mathf.Min(1, col.b * 1.1f), col.a));
            return;
        }
    }

    /// Les lots du décor rangés par salle (Map_EG_<salle>) : ToyAmbiance (scène Lumières) y lit la boîte de chaque salle
    /// pour en changer l'ambiance, comme pour les pièces de la maison.
    public static readonly (string code, string decor)[] Salles =
    {
        ("Z1", "Map_EG_Collecteur"), ("Z2", "Map_EG_Pompage"), ("Z3", "Map_EG_Decharge"), ("Z4", "Map_EG_Citerne"), ("Z5", "Map_EG_Repaire"),
    };
    static void RangerParSalle(Level eg)
    {
        foreach (var s in Salles)
        {
            var g = new GameObject(s.decor).transform; g.SetParent(eg.go.transform, false);
            foreach (var t in eg.go.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("EG_Lot_" + s.code + "_") && !t.name.EndsWith("_Terre")).ToList())
                t.SetParent(g, true);
        }
    }

    /// Matériaux à transparence des égouts (le FBX les importe opaques) : rayons de lumière, cascades, brume.
    static readonly (string nom, float alpha, float emission)[] Transparents = { ("EG_Rayon_Lumiere", 0.05f, 0.25f), ("EG_Cascade", 0.55f, 1f), ("EG_Brume", 0f, 0f) };
    static void Transparent(Material m, float alpha, float emission)
    {
        var col = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white; col.a = alpha; m.SetColor("_BaseColor", col);
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", m.GetColor("_EmissionColor") * emission);
        m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetOverrideTag("RenderType", "Transparent");
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3000;
        if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0);
    }

    static Material Mat(string name, Color c, float smooth, bool transparent = false)
    {
        string p = $"{MatDir}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, p); }
        m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth);
        if (transparent)
        {
            m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3000;
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    // ------------------------------------------------------------------ collisions
    /// Boîte calée sur le couloir de jeu (profondeur fixe), aux dimensions exactes de « b » en X et Y.
    static Transform Boite(string name, Bounds b, float laneD, bool trigger, Transform parent, float profondeur)
    {
        var go = new GameObject(name); go.transform.SetParent(parent);
        go.transform.position = new Vector3(b.center.x, b.center.y, laneD);
        var bc = go.AddComponent<BoxCollider>(); bc.size = new Vector3(Mathf.Max(0.01f, b.size.x), Mathf.Max(0.01f, b.size.y), Mathf.Max(profondeur, 0.3f)); bc.isTrigger = trigger;
        return go.transform;
    }
    static Collider Plein(string name, float x0, float x1, float z0, float z1, Transform parent)
    {
        var b = new Bounds(); b.SetMinMax(new Vector3(-x1, z0, -2.3f), new Vector3(-x0, z1, -2.0f));
        return Boite(name, b, -2.15f, false, parent, 0.3f).GetComponent<Collider>();
    }

    // décor des égouts qui croise le couloir de jeu (caisses, cartons, déchets) : collision automatique, sauf habillage
    static readonly string[] SansCollision = { "Mur", "Voute", "Pilastre", "Arche", "Niche", "Neon", "Tuyau", "Eau", "Ride", "Cascade", "Garde", "Echelle", "Echelon",
        "Coupe", "Socle", "Terre", "Trottoir", "Puits", "Porte", "Quai", "Radeau", "Grappin", "Chaine", "Anneau", "Vanne", "Canal", "Grille", "Cage", "Barreau", "LUM", "CAM", "REF_" };
    static void AutoCollider(MeshFilter f, float laneD)
    {
        var go = f.gameObject; string n = go.name;
        if (SansCollision.Any(k => n.Contains(k)) || go.GetComponent<Collider>()) return;
        var b = go.GetComponent<MeshRenderer>().bounds;
        if (b.max.z < laneD - 0.05f || b.min.z > laneD + 0.05f || b.size.y < 0.02f) return;
        go.AddComponent<BoxCollider>();
    }

    // rue de Mathis : ses repères (GP_Evt, GP_Ombre, GP_Trajectoire…) ne sont pas des plateformes ; les vrais blocs RT_GP_P.. le sont
    /// 30/12/2026 (Rafael : « enlève tout ce qui est sur la route pour que le camion avance vraiment ») : les objets de Mathis
    /// posés sur la chaussée (Y Blender 1,0 → 3,35 : objets lancés, plots, poubelle, voiture garée, figurine) sont cachés.
    /// Le camion poubelle roule dessus, et ce sont ses propres déchets qu'on esquive. Rien n'est supprimé du .blend.
    static void ViderChaussee(Level rue)
    {
        int n = 0;
        foreach (Transform t in rue.go.transform)
        {
            if (!t.gameObject.activeSelf || t.name.StartsWith("GP_") || t.name.Contains("Faisceau") || t.name.StartsWith("REF_")) continue;
            var rs = t.GetComponentsInChildren<Renderer>(true); if (rs.Length == 0) continue;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            float y0 = -b.max.z, y1 = -b.min.z, x0 = -b.max.x, x1 = -b.min.x;
            if (y1 < 1.0f || y0 > 3.35f || b.max.y < F + 0.06f || b.size.x > 6f || x1 < 75.5f || x0 > 102.5f) continue;
            t.gameObject.SetActive(false); n++;
        }
        Debug.Log($"[Chapitre 2] Chaussée vidée : {n} objets cachés");
    }

    static void RueColliders(Level rue, Transform gp)
    {
        foreach (var f in rue.go.GetComponentsInChildren<MeshFilter>(true))
        {
            string n = f.name; var mr = f.GetComponent<MeshRenderer>(); if (!mr) continue;
            if (n.StartsWith("GP_") || n.Contains("_GP_")) mr.enabled = false;
            if (n.StartsWith("RT_GP_P")) Boite("Col_" + n, mr.bounds, -2.15f, false, gp, 0.3f);
        }
    }

    static void Lumieres(Level lv)
    {
        if (lv.info.lights == null) return;
        var lroot = new GameObject("Lumieres_" + lv.go.name).transform; lroot.SetParent(lv.go.transform.parent);
        foreach (var l in lv.info.lights)
        {
            var go = new GameObject(l.name); go.transform.SetParent(lroot);
            go.transform.position = lv.B2U(l.pos[0], l.pos[1], l.pos[2]);
            var dir = (lv.AX * l.dir[0] + lv.AY * l.dir[1] + lv.AZ * l.dir[2]).normalized;
            if (dir.sqrMagnitude > 0.5f) go.transform.rotation = Quaternion.LookRotation(dir, Mathf.Abs(dir.y) > 0.95f ? D : Vector3.up);
            // 29/12/2026 : mêmes règles que les pièces de la maison (Proto25DLighting.AddMissingRoomLights puis Tune) :
            // le soleil et l'ambiant de ToyAmbiance portent la lisibilité, les lampes ne font que des accents doux.
            var lt = go.AddComponent<Light>(); lt.color = new Color(l.color[0], l.color[1], l.color[2]);
            bool fill = l.name.Contains("Remplissage") || l.name.Contains("Plafond");
            switch (l.type)
            {
                case "SPOT": lt.type = LightType.Spot; lt.spotAngle = Mathf.Clamp(l.spot, 20, 150); break;
                case "AREA": lt.type = fill ? LightType.Point : LightType.Spot; lt.spotAngle = 130; break;
                case "SUN": lt.type = LightType.Directional; break;
                default: lt.type = LightType.Point; break;
            }
            lt.range = fill ? 4.5f : Mathf.Clamp(0.6f + Mathf.Sqrt(l.energy) * 0.45f, 0.9f, 5f);
            if (lt.type == LightType.Directional) lt.enabled = false;     // un seul soleil : celui de ToyAmbiance (scène Lumières)
            Proto25DLighting.Tune(lt, true);
            // néons : petites lumières de couleur, comme les LED de la maison mais plus larges (ils éclairent le tunnel)
            if (l.name.Contains("Neon")) { lt.intensity = Proto25DLighting.LampMax * 0.7f; lt.range = Mathf.Max(lt.range, 2.2f); }
            if (l.name.Contains("Feu") || l.name.Contains("Clignote") || l.name.Contains("Trone"))
            {
                var v = go.AddComponent<ToyLumiereVivante>();
                v.mode = l.name.Contains("Clignote") && !l.name.Contains("Feu") ? ToyLumiereVivante.Mode.Panne : ToyLumiereVivante.Mode.Feu;
            }
        }
    }

    // ------------------------------------------------------------------ build settings et chargeur
    static void AjouterAuxBuildSettings()
    {
        var list = EditorBuildSettings.scenes.ToList();
        if (!list.Any(s => s.path == ScenePath)) { list.Add(new EditorBuildSettingsScene(ScenePath, true)); EditorBuildSettings.scenes = list.ToArray(); }
    }
    static void AjouterAuChargeur()
    {
        foreach (var l in Object.FindObjectsByType<Proto25DSceneLoader>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (l.scenePaths.Contains(ScenePath)) continue;
            Undo.RecordObject(l, "Chapitre 2");
            l.scenePaths = l.scenePaths.Concat(new[] { ScenePath }).ToArray();
            EditorUtility.SetDirty(l); EditorSceneManager.MarkSceneDirty(l.gameObject.scene);
            EditorSceneManager.SaveScene(l.gameObject.scene);
            Debug.Log("[Chapitre 2] Ajouté au chargeur de " + l.gameObject.scene.name);
        }
    }
}
