/*
 Gameplay des pièces du rez-de-chaussée (rework du 26/11/2026 : couloir inférieur, cuisine, salon), construit depuis
 Assets/Proto25D/Map/Rework_Gameplay.json (exporté par blender/niveaux/export_rework_json.py, mêmes données que les
 coupes de level design vérifiées). Remplace, pour ces pièces, les collisions déduites du décor :
   • plateformes : dalles fines (dessus) ; sol : dalle épaisse ; blocs : volumes pleins ; plafonds / obstacles ;
   • portes : bloc ouvert par un levier (le battant du décor pivote) ; tiroir à levier : marche qui apparaît ;
   • lanceur (grille-pain), coussins instables, piège (évier), dangers (plaques, chat, braises, aspirateur en patrouille) ;
   • clés K1 à K3, grappins, point de reprise à l'entrée de chaque pièce.
*/
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class Proto25DReworkBuilder
{
    public const string JsonPath = "Assets/Proto25D/Map/Rework_Gameplay.json";
    const float Depth = 0.30f;                 // épaisseur des collisions dans la profondeur (autour du couloir de jeu)

    [System.Serializable] public class Plat { public string name, kind; public float x0, x1, h; }
    [System.Serializable] public class Block { public string name, kind; public float x0, x1, h0, h1; }
    [System.Serializable] public class Pt { public string name; public float x, h; }
    [System.Serializable] public class Danger { public string name; public float x0, x1, h; }
    [System.Serializable] public class Climb { public string name; public float x0, x1, h0, h1, exit_x, exit_h; }
    [System.Serializable] public class Room { public string key, title; public float x0, x1; public Plat[] platforms; public Block[] blocks; public Pt[] grapples, levers, keys; public Danger[] dangers; public Climb[] climbs; }
    [System.Serializable] public class Data { public float floor, lane_y; public Room[] rooms; }

    public static bool Available => File.Exists(JsonPath);
    static readonly Dictionary<string, string> RoomFbx = new Dictionary<string, string> { { "CI", "Map_CI_CouloirInf" }, { "N3", "Map_N3_Cuisine" }, { "SAL", "Map_SAL_Salon" }, { "JD", "Map_JD_Jardin" } };
    static readonly Dictionary<string, string> RoomName = new Dictionary<string, string> { { "CI", "LE COULOIR D'EN BAS" }, { "N3", "LA CUISINE" }, { "SAL", "LE SALON" }, { "JD", "LE JARDIN" } };

    /// b2u : conversion Blender -> Unity (repères REF de la pièce) ; right / depth : axes du couloir de jeu.
    public static void Build(System.Func<float, float, float, Vector3> b2u, Vector3 right, Vector3 depth, List<Transform> grapple)
    {
        var data = JsonUtility.FromJson<Data>(File.ReadAllText(JsonPath));
        float F = data.floor, lane = data.lane_y;
        Vector3 P(float x, float h) => b2u(x, lane, F + h);
        Material M(string n) => AssetDatabase.LoadAssetAtPath<Material>($"Assets/Proto25D/Map/Materiaux/{n}.mat");
        var root = new GameObject("Gameplay_Maison_RDC").transform;

        foreach (var room in data.rooms)
        {
            var r = new GameObject("Gameplay_" + room.key).transform; r.SetParent(root, true);
            var decor = GameObject.Find(RoomFbx.TryGetValue(room.key, out var fn) ? fn : "");
            // calque de level design du FBX (dalles colorées, repères) : invisible en jeu
            if (decor) foreach (var mr in decor.GetComponentsInChildren<MeshRenderer>(true))
                    if (mr.name.Contains("_GP_") || mr.name.Contains("_MECA_")) mr.enabled = false;
            var decorRs = decor ? decor.GetComponentsInChildren<MeshRenderer>(true).Where(m => m.enabled).ToList() : new List<MeshRenderer>();

            BoxCollider Box(string name, float x0, float x1, float h0, float h1, bool trigger = false)
            {
                var go = new GameObject(name); go.transform.SetParent(r, true);
                Vector3 a = P(x0, h0), b = P(x1, h1);
                go.transform.position = (a + b) * 0.5f;
                go.transform.rotation = Quaternion.LookRotation(depth, Vector3.up);
                var bc = go.AddComponent<BoxCollider>(); bc.isTrigger = trigger;
                bc.size = new Vector3(Mathf.Max(0.01f, Mathf.Abs(Vector3.Dot(b - a, right))), Mathf.Max(0.01f, h1 - h0), Depth);
                return bc;
            }
            List<MeshRenderer> DecorNear(float x0, float x1, float hMin, float hMax, params string[] names) => decorRs.Where(m =>
            {
                var bb = m.bounds; float a0 = Mathf.Min(Vector3.Dot(bb.min, right), Vector3.Dot(bb.max, right)), a1 = Mathf.Max(Vector3.Dot(bb.min, right), Vector3.Dot(bb.max, right));
                float u0 = Mathf.Min(Vector3.Dot(P(x0, 0), right), Vector3.Dot(P(x1, 0), right)), u1 = Mathf.Max(Vector3.Dot(P(x0, 0), right), Vector3.Dot(P(x1, 0), right));
                bool overlap = Mathf.Min(a1, u1) - Mathf.Max(a0, u0) > -0.001f;   // les vitres font 1 cm
                return overlap && bb.max.y >= P(0, hMin).y && bb.min.y <= P(0, hMax).y && (names.Length == 0 || names.Any(n => m.name.Contains(n)));
            }).ToList();

            var doors = new List<(Block b, ToyOpenable o)>();
            var drawers = new List<(Plat p, ToyOpenable o)>();

            // ---- plateformes
            foreach (var p in room.platforms)
            {
                string n = $"Col_{room.key}_{p.kind}_{p.name}";
                if (p.kind == "sol") { Box(n, p.x0, p.x1, p.h - 0.2f, p.h); continue; }
                var slab = Box(n, p.x0, p.x1, p.h - 0.03f, p.h);
                switch (p.kind)
                {
                    case "levier":   // tiroir : la marche apparaît quand on tire la cuillère
                        var dr = slab.gameObject.AddComponent<ToyOpenable>(); dr.enableOnOpen = new Collider[] { slab };
                        dr.slide = DecorNear(p.x0, p.x1, p.h - 0.15f, p.h + 0.02f, "Tiroir")
                            .Where(m => m.bounds.center.y > P(0, p.h - 0.16f).y && m.bounds.center.y < P(0, p.h + 0.01f).y && !m.name.Contains("Joue"))   // ce tiroir-là seulement
                            .Select(m => m.transform).ToArray();
                        dr.slideOffset = -depth * 0.12f; drawers.Add((p, dr)); break;
                    case "lanceur":
                        var trig = Box(n + "_Declencheur", p.x0, p.x1, p.h, p.h + 0.06f, true);
                        var la = trig.gameObject.AddComponent<ToyLauncher>();
                        float tx = p.x1 + 1.9f;   // atterrissage : la plateforme la plus haute sous ce point, sans dépasser le lanceur
                        var land = room.platforms.Where(q => q != p && q.x0 <= tx && q.x1 >= tx && q.h <= p.h + 0.3f).OrderByDescending(q => q.h).FirstOrDefault();
                        la.target = P(tx, land != null ? land.h : 0f);
                        // le vol passe SOUS le plafond le plus bas du trajet (étagère au-dessus du plan de travail)
                        float ceil = float.MaxValue;
                        foreach (var q in room.blocks) if (q.h0 > p.h + 0.1f && q.x1 > p.x1 && q.x0 < tx) ceil = Mathf.Min(ceil, q.h0);
                        foreach (var q in room.platforms) if (q.h - 0.03f > p.h + 0.1f && q.x1 > p.x1 && q.x0 < tx) ceil = Mathf.Min(ceil, q.h - 0.03f);
                        la.apexAbove = Mathf.Clamp(ceil - 0.17f - p.h, 0.12f, 0.45f);
                        var toaster = DecorNear(p.x0, p.x1, p.h - 0.25f, p.h + 0.02f).Where(m => m.bounds.size.magnitude < 1.2f).OrderBy(m => m.bounds.size.magnitude).LastOrDefault();
                        if (toaster) la.popVisual = toaster.transform; break;
                    case "trampoline":   // filet-trampoline (bout de l'allée du jardin) : renvoie le jouet sur la plateforme nommée après « > »
                        var tgtName = p.name.Contains(">") ? p.name.Substring(p.name.IndexOf('>') + 1).Trim() : "";
                        var tgt = room.platforms.FirstOrDefault(q => q.name == tgtName);
                        var tTrig = Box(n + "_Declencheur", p.x0, p.x1, p.h, p.h + 0.06f, true); var tLa = tTrig.gameObject.AddComponent<ToyLauncher>();
                        float tlx = tgt != null ? (tgt.x0 + tgt.x1) * 0.5f : p.x0 - 3f, tlh = tgt != null ? tgt.h : 0f;
                        tLa.target = P(tlx, tlh); tLa.apexAbove = Mathf.Max(0.3f, tlh - p.h + 0.25f);       // le sommet passe 25 cm au-dessus de la cible
                        tLa.popVisual = ToyProps.Trampoline(r, (P(p.x0, p.h) + P(p.x1, p.h)) * 0.5f, Mathf.Abs(Vector3.Dot(P(p.x1, 0f) - P(p.x0, 0f), right)), p.h, Depth * 0.9f, depth,
                            M("N3_Pot_Ficelle"), M("LD_Grappin_Or"), M("N2_Aspirateur_Noir"));
                        break;
                    case "instable":
                        var un = slab.gameObject.AddComponent<ToyUnstable>();
                        un.visuals = DecorNear(p.x0, p.x1, p.h - 0.25f, p.h + 0.05f, "Coussin", "coussin").Select(m => m.transform).ToArray(); break;
                    case "rabats":   // carton ouvert : ses rabats se plient quand le jouet atterrit dessus et se redressent quand il saute (ToyFlaps)
                        var fl = slab.gameObject.AddComponent<ToyFlaps>();
                        var flapRs = DecorNear(p.x0 - 0.05f, p.x1 + 0.05f, p.h - 0.1f, p.h + 0.4f, "Rabat");
                        fl.flaps = flapRs.Select(m => m.transform).ToArray(); fl.axis = depth;
                        float uMid = (Vector3.Dot(P(p.x0, 0), right) + Vector3.Dot(P(p.x1, 0), right)) * 0.5f;
                        fl.hinges = flapRs.Select(m => Vector3.Dot(m.bounds.center, right) < uMid ? P(p.x0, p.h) : P(p.x1, p.h)).ToArray();   // la charnière est le bord du carton le plus proche
                        break;
                    case "caisse":   // volume VISIBLE qui comble un trou du décor : pile de journaux ficelée (jardin), pas de plateforme invisible
                        ToyProps.NewspaperStack(r, (P(p.x0, 0f) + P(p.x1, p.h)) * 0.5f, Mathf.Abs(Vector3.Dot(P(p.x1, 0f) - P(p.x0, 0f), right)), p.h, Depth * 0.9f, right, depth, M("M_Pages_Papier"), M("N3_Pot_Ficelle"));
                        break;
                    case "piege":
                        Box(n + "_Zone", p.x0, p.x1, p.h, p.h + 0.12f, true).gameObject.AddComponent<ToyHazard>().Init(ToyHazard.Kind.Trap, p.name); break;
                    case "danger":
                        Box(n + "_Zone", p.x0 + 0.02f, p.x1 - 0.02f, p.h, p.h + 0.05f, true).gameObject.AddComponent<ToyHazard>().Init(ToyHazard.Kind.Danger, p.name); break;
                }
            }
            // ---- zones de grimpe (treillis du jardin) : on s'accroche au mur et on monte, sans sauter (ToyClimbZone)
            if (room.climbs != null) foreach (var c in room.climbs)
            {
                var cz = Box("Grimpe_" + c.name, c.x0, c.x1, c.h0, c.h1, true);
                var zone = cz.gameObject.AddComponent<ToyClimbZone>(); zone.label = c.name; zone.exitTarget = P(c.exit_x, c.exit_h);
            }
            // ---- blocs
            foreach (var b in room.blocks)
            {
                if (b.kind == "bloc" && b.h1 - b.h0 < 0.005f) continue;
                var bc = Box($"Col_{room.key}_{b.kind}_{(string.IsNullOrEmpty(b.name) ? "bloc" : b.name)}", b.x0, b.x1, b.h0, b.h1);
                if (b.kind != "porte") continue;
                var op = bc.gameObject.AddComponent<ToyOpenable>(); op.disableOnOpen = new Collider[] { bc };
                var leaves = DecorNear(b.x0 - 0.2f, b.x1 + 0.2f, b.h0, b.h1, "Porte", "porte", "Barriere", "barriere", "Battant", "Vitre", "Portillon")
                    .Where(m => !m.name.Contains("Chambranle") && !m.name.Contains("Encadrement")).ToList();
                op.swing = leaves.Select(m => m.transform).ToArray();
                // charnière : bord vertical du battant côté mur du fond ; il pivote vers la pièce suivante
                if (leaves.Count > 0)
                {
                    var lb = leaves[0].bounds; foreach (var m in leaves) lb.Encapsulate(m.bounds);
                    Vector3 far = lb.center + depth * (Mathf.Abs(Vector3.Dot(lb.extents, depth)));
                    op.hinge = new Vector3(far.x, lb.min.y, far.z);
                }
                else op.hinge = P(b.x1 + 0.02f, 0f);
                op.hingeAxis = Vector3.up; op.swingAngle = -80f;
                doors.Add((b, op));
            }
            // ---- dangers (zones) : l'aspirateur fait des allers-retours au sol
            foreach (var d in room.dangers)
            {
                if (d.name.Contains("aspirateur"))
                {
                    var bot = Box($"Danger_{room.key}_Aspirateur", d.x0, d.x0 + 0.30f, 0f, 0.09f, true);
                    var hz = bot.gameObject.AddComponent<ToyHazard>(); hz.Init(ToyHazard.Kind.Danger, "l'aspirateur");
                    var rbb = bot.gameObject.AddComponent<Rigidbody>(); rbb.isKinematic = true;
                    hz.patrol = true; hz.patrolA = bot.transform.position; hz.patrolB = P(d.x1 - 0.15f, 0.045f); hz.patrolSpeed = 0.3f; if (room.key == "CI") { hz.patrolA = P(25.42f, 0.045f); hz.patrolB = P(27.56f, 0.045f); bot.transform.position = hz.patrolA; hz.patrolParked = true; hz.patrolStartU = (P(26.5f, 0f).x - hz.patrolA.x) / (hz.patrolB.x - hz.patrolA.x); hz.wakeDistance = 6f; }
                    var vacPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Proto25D/Personnage/Aspirateur/RobotVacuum.fbx");
                    if (vacPrefab != null)
                    {
                        var vis = (GameObject)Object.Instantiate(vacPrefab); vis.name = "Aspirateur_Robot"; vis.transform.SetParent(bot.transform, false);
                        vis.transform.localPosition = new Vector3(0, -0.043f, 0); vis.transform.localRotation = Quaternion.Euler(-90f, 180f, 0);
                        foreach (var rr in vis.GetComponentsInChildren<Renderer>()) rr.sharedMaterials = System.Array.ConvertAll(rr.sharedMaterials, m => VacMat(m != null ? m.name : "Black"));
                        foreach (var rr2 in vis.GetComponentsInChildren<Renderer>()) if (rr2.name.StartsWith("Broom")) rr2.enabled = false; // le balai-anse fait ressembler le robot à une marmite
                        var an0 = vis.GetComponent<Animation>(); if (an0 != null) Object.DestroyImmediate(an0); // clips du FBX inutilisés
                        var atk = vis.AddComponent<ToyBossAttacks>(); atk.hazard = hz;
                        continue;
                    }
                    var vis0 = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.DestroyImmediate(vis0.GetComponent<Collider>());
                    vis0.name = "Aspirateur_Robot"; vis0.transform.SetParent(bot.transform, false); vis0.transform.localScale = new Vector3(0.30f, 0.04f, 0.30f);
                    vis0.GetComponent<MeshRenderer>().sharedMaterial = M("N2_Aspirateur_Noir");
                    continue;
                }
                var dz = Box($"Danger_{room.key}_{d.name}", d.x0, d.x1, d.h - 0.02f, d.h + 0.06f, true).gameObject.AddComponent<ToyHazard>(); dz.Init(ToyHazard.Kind.Danger, d.name);
                if (d.name.Contains("arroseur")) { dz.pulse = true; dz.pulsePeriod = 3.4f; dz.pulseOn = 1.4f; dz.pulseVisualName = "JD_Arroseur_Gouttes"; dz.spray = true; dz.sprayHeadName = "JD_Arroseur_Tete"; dz.sprayLand = P((d.x0 + d.x1) * 0.5f, 0f); dz.spraySpread = (d.x1 - d.x0) * 0.5f; }   // jet périodique : gouttes visibles = zone dangereuse
            }
            // ---- grappins
            foreach (var g in room.grapples)
            {
                var go = new GameObject($"Grappin_{room.key}_{g.name}"); go.transform.SetParent(r, true); go.transform.position = P(g.x, g.h);
                grapple.Add(go.transform);
                var v = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(v.GetComponent<Collider>());
                v.transform.SetParent(go.transform, false); v.transform.localScale = Vector3.one * 0.03f; v.GetComponent<MeshRenderer>().sharedMaterial = M("LD_Grappin_Or");
                if (room.key == "CI" && g.name.StartsWith("G2"))   // 18/12/2026 : la lanterne du hall se balance quand on s'y accroche
                {
                    var lamp = decorRs.Where(m => m.name.StartsWith("CI_G2_") && !m.name.Contains("Rosace")).ToList();
                    var rosace = decorRs.FirstOrDefault(m => m.name == "CI_G2_Rosace");
                    if (lamp.Count > 0)
                    {
                        var sw = new GameObject("Balancier_CI_G2 lanterne").AddComponent<ToySwingLamp>(); sw.transform.SetParent(r, true);
                        sw.pivot = rosace ? new Vector3(go.transform.position.x, rosace.bounds.min.y, go.transform.position.z) : go.transform.position + Vector3.up * 1.0f;
                        sw.axis = depth; sw.visuals = lamp.Select(m => m.transform).ToArray(); sw.grapplePoint = go.transform; sw.lightName = "CI_LUM_G2_Lanterne";
                        sw.length = Mathf.Max(0.3f, sw.pivot.y - go.transform.position.y);
                        foreach (var m in lamp) GameObjectUtility.SetStaticEditorFlags(m.gameObject, 0);   // static = regroupé au rendu : ne bougerait pas
                    }
                }
                if (room.key == "JD" && g.name.StartsWith("G2")) ToyProps.GrappleHook(r, go.transform.position, depth, 0.44f, M("N2_Aspirateur_Noir"), M("LD_Grappin_Or"));   // crochet visible au mur (le mur de la maison est à 0,44 m de la voie)
            }
            // ---- leviers : relié à la porte la plus proche, sinon au tiroir le plus proche
            foreach (var l in room.levers)
            {
                var go = new GameObject($"Levier_{room.key}_{l.name}"); go.transform.SetParent(r, true); go.transform.position = P(l.x, l.h);
                var sc = go.AddComponent<SphereCollider>(); sc.isTrigger = true; sc.radius = 0.07f;
                var lv = go.AddComponent<ToyLever>(); lv.label = l.name;
                var door = doors.Where(d => Mathf.Abs((d.b.x0 + d.b.x1) * 0.5f - l.x) < 0.6f).Select(d => d.o).FirstOrDefault();
                var drawer = drawers.Where(d => Mathf.Abs((d.p.x0 + d.p.x1) * 0.5f - l.x) < 0.6f).Select(d => d.o).FirstOrDefault();
                lv.targets = new[] { door ? door : drawer }.Where(o => o).ToArray();
                var h = GameObject.CreatePrimitive(PrimitiveType.Capsule); Object.DestroyImmediate(h.GetComponent<Collider>());
                h.name = "Poignee"; h.transform.SetParent(go.transform, false); h.transform.localScale = new Vector3(0.02f, 0.035f, 0.02f);
                h.GetComponent<MeshRenderer>().sharedMaterial = M("LD_Palier_SUP_Magenta"); lv.handle = h.transform;
                if (lv.targets.Length == 0) Debug.LogWarning($"[Proto25D] levier sans cible : {room.key} {l.name}");
            }
            // ---- clés
            foreach (var k in room.keys)
            {
                var key = GameObject.CreatePrimitive(PrimitiveType.Sphere); key.name = $"Cle_{room.key}_{k.name}";
                key.transform.SetParent(r, true); key.transform.position = P(k.x, k.h + 0.03f); key.transform.localScale = Vector3.one * 0.04f;
                var sc = key.GetComponent<SphereCollider>(); sc.isTrigger = true; sc.radius = 1.5f;     // 6 cm (échelle 0,04)
                key.GetComponent<MeshRenderer>().sharedMaterial = M("LD_Cle_Secrete_Vert");
                var tk = key.AddComponent<ToyKey>(); tk.room = RoomName.TryGetValue(room.key, out var rn) ? rn : room.key; tk.label = k.name;
            }
            // ---- point de reprise à l'entrée
            // couloir inférieur : son entrée (x0 = 12,3) est SOUS l'escalier (zone secrète, plafond qui descend à 0,2 m) ;
            // on réapparaissait coincé là après une chute. La reprise est au pied de l'escalier (spawn du niveau, x 15,5).
            float cpX = room.key == "CI" ? 15.5f : room.x0 + 0.2f;
            var cp = Box($"Reprise_{room.key}", cpX - 0.15f, cpX + 0.15f, 0f, 2.5f, true).gameObject.AddComponent<ToyCheckpoint>();
            cp.roomName = RoomName.TryGetValue(room.key, out var nm) ? nm : room.title; cp.respawn = P(cpX, 0.005f);
            Debug.Log($"[Proto25D] Gameplay {room.key} : {room.platforms.Length} plateformes, {room.blocks.Length} blocs, {doors.Count} portes, {room.levers.Length} leviers, {room.keys.Length} clés");
        }

        static Material VacMat(string n)
        {
            string path = "Assets/Proto25D/Personnage/Aspirateur/Vac_" + n + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m != null) return m;
            Color c = n switch { "BodyDark" => new Color(.16f,.17f,.20f), "PlateGrey" => new Color(.42f,.44f,.48f), "RimSilver" => new Color(.75f,.77f,.80f),
                "GlowRed" => new Color(1f,.1f,.08f), "BrowRed" => new Color(.8f,.08f,.08f), "EyeCore" => new Color(1f,.85f,.6f),
                "Bristles" => new Color(.25f,.2f,.15f), "BristleTips" => new Color(.8f,.7f,.4f), _ => new Color(.06f,.06f,.07f) };
            m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.color = c; m.name = "Vac_" + n;
            if (n == "GlowRed") { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * 2.5f); }
            AssetDatabase.CreateAsset(m, path); return m;
        }

        static Dictionary<string, AnimationClip> VacClips()
        {
            const string dir = "Assets/Proto25D/Personnage/Aspirateur/";
            var res = new Dictionary<string, AnimationClip>();
            var all = new List<AnimationClip>();
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(dir + "RobotVacuum.fbx")) if (o is AnimationClip c && !c.name.StartsWith("__preview")) all.Add(c);
            var names = new HashSet<string>(); foreach (var c in all) names.Add(c.name.Substring(c.name.IndexOf('|') + 1));
            foreach (var n in names)
            {
                string path = dir + "Vac_" + n + ".anim";
                var m = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if (m == null)
                {
                    m = new AnimationClip { legacy = true, frameRate = 30 };
                    foreach (var c in all) if (c.name.EndsWith("|" + n))
                        foreach (var b in AnimationUtility.GetCurveBindings(c)) { if (b.path.EndsWith("Rim") || b.propertyName.StartsWith("m_LocalPosition")) continue; /* rotation mal convertie : l'anneau se dressait en anse */ AnimationUtility.SetEditorCurve(m, b, AnimationUtility.GetEditorCurve(c, b)); }
                    m.wrapMode = (n == "Idle" || n == "Walk" || n == "Run") ? WrapMode.Loop : WrapMode.Once;
                    AssetDatabase.CreateAsset(m, path);
                }
                res[n] = m;
            }
            return res;
        }
    }
}
