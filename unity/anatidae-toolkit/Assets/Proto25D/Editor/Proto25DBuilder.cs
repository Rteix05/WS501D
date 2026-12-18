/*
 Prototype 2,5D : assemble la scène « Proto25D_Couloir » à partir des exports Blender :
   Map/N1_Chambre.fbx (+ json)  -> départ dans le bac à jouets
   Map/N2_Couloir.fbx (+ json)  -> atteint par la porte de la chambre
   Personnage/Cosmo@*.fbx       -> un FBX par animation (clips Legacy)
 puis build WebGL dans <anatidae-arcade>/public/proto25d (jeu séparé : la scène OUT! et les
 Build Profiles ne sont pas modifiés).
 Menus : Anatidae > Proto 2,5D > ...   Batch : -executeMethod Proto25DBuilder.BatchAll / RebuildAndTest
*/
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Proto25DBuilder
{
    const string Root = "Assets/Proto25D";
    const string CharDir = Root + "/Personnage";
    const string ScenePath = Root + "/Proto25D_Couloir.unity";
    const string MatDir = Root + "/Map/Materiaux";
    const string AnatidaeArcadeKey = "Anatidae_ArcadePath";   // même réglage que AnatidaeBuild (build OUT!)

    [System.Serializable] class LightInfo { public string name, type; public float[] pos, dir, color; public float energy, spot, size; }
    [System.Serializable] class EmisInfo { public string name; public float[] color; public float strength; }
    [System.Serializable] class MapInfo { public float lane_y; public float[] spawn; public LightInfo[] lights; public EmisInfo[] emissive; public float[] world; public float[] bounds_x; }

    static readonly string[] Looping = { "Idle", "NormalRun", "MaxSpeedSprint", "Falling", "Slide", "Grapple", "Gangnam", "Cry" };
    // objets du décor qui ne reçoivent PAS de collision automatique
    static readonly string[] NoCollider = { "Parquet", "Plancher", "Mur", "Lambris", "Plinthe", "Cimaise", "Plafond", "LED", "Tapis", "TAPIS", "Frange",
        "Cable", "Feuille", "Liane", "Tige", "Petiole", "Mouton", "Cadre", "Applique", "Patere", "Manteau", "Parka", "Sweat", "Echarpe",
        "SacDos", "Casquette", "Charge_", "Tringle", "Boost", "GP_", "Cuisine", "Porte", "Contremarche", "Limon", "Rampe", "MainCourante",
        "SousFace", "Escalier_Marche", "Chausson", "Balle", "Mousse", "Gravier", "Terreau", "Plafonnier", "Interrupteur", "Prise", "Veilleuse", "REF_",
        "MOBILE", "Pylone", "Lampe", "ECH_", "MECA_", "LD_", "ARCHI_", "POSTER", "PST_", "DESSIN", "SUSP_", "PISTE", "Corniche", "Fenetre", "Exterieur" };

    class Level { public string name; public MapInfo info; public GameObject go; public Vector3 O, AX, AY, AZ;
        public Vector3 B2U(float x, float y, float z) => O + AX * x + AY * y + AZ * z;
        public Vector3 Dir(float x, float y, float z) => (AX * x + AY * y + AZ * z).normalized; }

    // ---------------------------------------------------------------- import
    [MenuItem("Anatidae/Proto 2,5D/1. Réglages d'import")]
    public static void ConfigureImporters()
    {
        foreach (var path in Directory.GetFiles(CharDir, "Cosmo@*.fbx").Select(p => p.Replace('\\', '/')))
        {
            var mi = (ModelImporter)AssetImporter.GetAtPath(path);
            string clip = Path.GetFileNameWithoutExtension(path).Split('@')[1];
            mi.animationType = ModelImporterAnimationType.Legacy;
            mi.importAnimation = true; mi.importLights = false; mi.importCameras = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            var def = mi.defaultClipAnimations;
            if (def.Length > 0)
            {
                var c = def[0]; c.name = clip; c.loopTime = Looping.Contains(clip);
                c.wrapMode = c.loopTime ? WrapMode.Loop : WrapMode.ClampForever;
                mi.clipAnimations = new[] { c };
            }
            mi.SaveAndReimport();
        }
        foreach (var f in new[] { "N1_Chambre", "N2_Couloir", "CI_CouloirInf", "N3_Cuisine", "SAL_Salon", "JD_Jardin" })
        {
            var map = (ModelImporter)AssetImporter.GetAtPath($"{Root}/Map/{f}.fbx");
            if (map == null) continue;
            map.importAnimation = false; map.importLights = false; map.importCameras = false; map.isReadable = true;
            map.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            map.SaveAndReimport();
        }
        Debug.Log("[Proto25D] Import réglé.");
    }

    // ---------------------------------------------------------------- scène
    [MenuItem("Anatidae/Proto 2,5D/2. Construire la scène")]
    public static void BuildScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Directory.CreateDirectory(MatDir);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.11f, 0.10f, 0.24f);
        RenderSettings.skybox = null;

        var room = LoadLevel("N1_Chambre");
        var hall = LoadLevel("N2_Couloir");
        // rework de la maison (26/11/2026) : le rez-de-chaussée continue vers la droite sur le même couloir de jeu (Y 2,15)
        var rdc = new[] { "CI_CouloirInf", "N3_Cuisine", "SAL_Salon", "JD_Jardin" }.Where(n => File.Exists($"{Root}/Map/{n}.fbx")).Select(LoadLevel).ToList();
        Vector3 right = room.AX.normalized, depth = room.AY.normalized;
        Debug.Log($"[Proto25D] Axes Blender->Unity  X={room.AX}  Y={room.AY}  Z={room.AZ}");

        var mats = new Dictionary<string, Material>();
        var grapple = new List<Transform>();
        bool rework = Proto25DReworkBuilder.Available;
        foreach (var lv in new[] { room, hall }.Concat(rdc))
        {
            PrepareMaterials(lv, mats);
            // pièces du rework : collisions et mécanismes depuis Rework_Gameplay.json (pas depuis le décor)
            if (!rework || !rdc.Contains(lv)) BuildColliders(lv, right, depth, grapple);
            BuildLights(lv, depth);
        }
        if (rework) Proto25DReworkBuilder.Build((x, yy, z) => hall.B2U(x, yy, z), right, depth, grapple);
        LevelFixes(room, hall, depth, grapple);
        // murs de bout de niveau
        AddWall("Col_Mur_Chambre_Gauche", room, room.info.bounds_x[0] - 0.08f, depth);
        AddWall("Col_Mur_Couloir_Gauche", hall, hall.info.bounds_x[0] - 0.08f, depth);
        var last = rdc.Count > 0 ? rdc[rdc.Count - 1] : hall;           // mur de fin : au bout de la dernière pièce
        AddWall("Col_Mur_Fin_Maison", last, last.info.bounds_x[1] + 0.08f, depth);
        // zones de boost : piste de la chambre + chevrons de l'escalier
        foreach (var t in room.go.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("MECA_Boost_")))
            AddBoost(t.name, t.position + Vector3.up * 0.05f, depth, new Vector3(0.14f, 0.18f, 0.4f));
        foreach (int i in new[] { 2, 5, 8, 11 })
            AddBoost($"Boost_Marche_{i:00}", hall.B2U(12.30f + 0.25f * i + 0.12f, hall.info.lane_y, -0.2f * (i + 1) + 0.06f), depth, new Vector3(0.35f, 0.25f, 0.4f));

        var lroot = GameObject.Find("Lumieres") ?? new GameObject("Lumieres");
        var rim = new GameObject("Lumiere_Ambiance_Directionnelle"); rim.transform.parent = lroot.transform;
        var rl = rim.AddComponent<Light>(); rl.type = LightType.Directional; rl.intensity = 0.25f; rl.color = new Color(0.55f, 0.45f, 1f);
        rim.transform.rotation = Quaternion.LookRotation((depth * 1.0f - Vector3.up * 1.2f + right * 0.3f).normalized);

        // Cosmo : départ dans le bac à jouets de la chambre
        var player = BuildPlayer(room.B2U(room.info.spawn[0], room.info.spawn[1], room.info.spawn[2]), right, depth, grapple);
        var pc = player.GetComponent<Proto25DPlayer>();

        // caméra figée, basse et en biais (maquette)
        var camGo = new GameObject("Camera_25D"); var cam = camGo.AddComponent<Camera>(); camGo.tag = "MainCamera";
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.012f, 0.012f, 0.045f);
        cam.fieldOfView = 50f; cam.nearClipPlane = 0.03f; cam.farClipPlane = 60f;
        camGo.AddComponent<AudioListener>();
        var cf = camGo.AddComponent<Proto25DCamera>();
        cf.target = player.transform; cf.right = right; cf.depth = depth; cf.ComputeRotation(); cf.Snap();

        // porte chambre -> couloir : passage SANS COUPURE (le jouet traverse la porte dans la profondeur,
        // la caméra glisse du rail de la chambre à celui de la maison)
        var door = new GameObject("Passage_Chambre_vers_Couloir").AddComponent<ToyLaneDoor>();
        door.doorAlong = Vector3.Dot(room.B2U(7.59f, room.info.lane_y, 0), right);
        door.laneA = Vector3.Dot(room.B2U(0, room.info.lane_y, 0), depth);
        door.laneB = Vector3.Dot(hall.B2U(0, hall.info.lane_y, 0), depth);
        door.floorY = room.B2U(0, 0, 0).y;
        door.labelB = "LE COULOIR";

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        // 26/11/2026 : Animator (Blend Trees) + caméra diorama Cinemachine à la place de Camera_25D
        Proto25DAnimatorBuilder.Build();
        Proto25DCameraRigBuilder.Build();
        Proto25DLighting.Apply();                          // 27/11/2026 : lumières moins agressives (menu 8)
        Proto25DSceneSplit.Split();                        // 10/12/2026 : jeu / niveau / lumières en scènes additives
        Debug.Log("[Proto25D] Scène construite : " + ScenePath);
    }

    static Level LoadLevel(string name)
    {
        var lv = new Level { name = name, info = JsonUtility.FromJson<MapInfo>(File.ReadAllText($"{Root}/Map/{name}_info.json")) };
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Map/{name}.fbx");
        lv.go = (GameObject)PrefabUtility.InstantiatePrefab(asset); lv.go.name = "Map_" + name;
        PrefabUtility.UnpackPrefabInstance(lv.go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        var all = lv.go.GetComponentsInChildren<Transform>(true);
        Transform F(string n) => all.First(t => t.name == n);
        lv.O = F("REF_O").position; lv.AX = F("REF_X").position - lv.O; lv.AY = F("REF_Y").position - lv.O; lv.AZ = F("REF_Z").position - lv.O;
        return lv;
    }

    static void PrepareMaterials(Level lv, Dictionary<string, Material> mats)
    {
        var emis = lv.info.emissive.GroupBy(e => e.name).ToDictionary(g => g.Key, g => g.First());
        foreach (var r in lv.go.GetComponentsInChildren<MeshRenderer>(true))
        {
            var ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++)
            {
                var m = ms[i]; if (!m) continue;
                if (!mats.TryGetValue(m.name, out var c))
                {
                    string safe = string.Concat(m.name.Split(Path.GetInvalidFileNameChars()));
                    string p = $"{MatDir}/{safe}.mat";
                    AssetDatabase.DeleteAsset(p);
                    c = new Material(m) { name = m.name };
                    if (emis.TryGetValue(m.name, out var e))
                    {
                        c.EnableKeyword("_EMISSION");
                        c.SetColor("_EmissionColor", new Color(e.color[0], e.color[1], e.color[2]) * Mathf.Clamp(e.strength * 0.25f, 0.6f, 4f));
                        c.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                    }
                    if (c.HasProperty("_Glossiness")) c.SetFloat("_Glossiness", Mathf.Min(c.GetFloat("_Glossiness"), 0.45f));
                    Proto25DUrp.ToUrpLit(c);                       // projet en URP depuis le 26/11/2026
                    if (c.HasProperty("_Smoothness")) c.SetFloat("_Smoothness", Mathf.Min(c.GetFloat("_Smoothness"), 0.45f));
                    AssetDatabase.CreateAsset(c, p);
                    mats[m.name] = c;
                }
                ms[i] = c;
            }
            r.sharedMaterials = ms;
        }
    }

    // ---------------------------------------------------------------- corrections de level design (chambre, couloir)
    // Faites ici (et pas dans le .blend) pour survivre à chaque réexport de la map. Coordonnées Blender : x = avancée, z = hauteur.
    static readonly (string lv, string name, float x, float z)[] ExtraGrapples =
    {
        // règle : ~0,45 m devant et ~0,65 m au-dessus de la main sur la plateforme de départ (visée par défaut à 55°)
        ("N1", "Etoile du mobile (château -> lit)",           2.15f, 1.38f),
        ("N1", "Avion du mobile (oreillers -> tête de lit)", 4.05f, 1.52f),
        ("N1", "Patère (bureau -> commode)",                  6.05f, 1.62f),
        ("N2", "Crochet (arche -> multiprise)",               7.75f, 1.00f),
        ("N2", "Applique 2 (commode -> range-chaussures)",   10.55f, 1.55f),
        ("N2", "Chargeur avant la barrière",                 11.60f, 1.32f),
    };
    static void LevelFixes(Level room, Level hall, Vector3 depth, List<Transform> grapple)
    {
        var gold = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/LD_Grappin_Or.mat");
        foreach (var g in ExtraGrapples)
        {
            var lv = g.lv == "N1" ? room : hall;
            var go = new GameObject($"Grappin_{g.lv}_Ajout_{g.name}"); go.transform.SetParent(lv.go.transform, true);
            go.transform.position = lv.B2U(g.x, lv.info.lane_y, g.z);
            var v = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(v.GetComponent<Collider>());
            v.name = "Repere"; v.transform.SetParent(go.transform, false); v.transform.localScale = Vector3.one * 0.03f;
            if (gold) v.GetComponent<MeshRenderer>().sharedMaterial = gold;
            grapple.Add(go.transform);
        }
        // chambre, entre le lit et le bureau : l'accoudoir gauche de la chaise (décor) faisait un mur de 0,64 m au bout du
        // cartable (0,30) -> on restait coincé dans le creux. On garde la route prévue : cartable 0,30 -> assise 0,46 -> accoudoir droit 0,64 -> bureau 0,76
        foreach (var c in room.go.GetComponentsInChildren<Collider>(true))
            if (c.name.StartsWith("CHAISE_Accoudoir_G")) Object.DestroyImmediate(c);
        // escalier : la pente de collision (N2_GP_P13) est une dalle de 1 cm -> à ~5 m/s on passe à travers (mesuré au banc : 1,8 m sous
        // les marches). On l'épaissit à 25 cm VERS LE BAS : le dessus, où l'on marche, ne bouge pas.
        foreach (var bc in hall.go.GetComponentsInChildren<BoxCollider>(true))
        {
            if (!bc.name.Contains("Pente")) continue;
            Vector3 ls = bc.transform.lossyScale, sz = bc.size;
            // axe local de la normale = celui dont la taille est la plus petite ; son sens « vers le haut » = celui qui monte en Y
            int ax = sz.x <= sz.y && sz.x <= sz.z ? 0 : (sz.y <= sz.z ? 1 : 2);
            float scale = Mathf.Abs(ls[ax]); if (scale < 1e-6f) continue;
            Vector3 axis = ax == 0 ? bc.transform.right : ax == 1 ? bc.transform.up : bc.transform.forward;
            float upSign = axis.y >= 0 ? 1f : -1f;
            float want = 0.25f / scale, old = sz[ax];
            var c = bc.center; c[ax] -= upSign * (want - old) * 0.5f; sz[ax] = want;
            // et on la prolonge de 0,40 m vers le HAUT : il restait ~15 cm de vide entre le bord du palier et le début de la pente,
            // Cosmo y tombait, glissait en arrière sur le coin et finissait sous l'escalier (trace du banc)
            int lx = sz.x >= sz.y && sz.x >= sz.z ? 0 : (sz.y >= sz.z ? 1 : 2);
            Vector3 lax = lx == 0 ? bc.transform.right : lx == 1 ? bc.transform.up : bc.transform.forward;
            float ext = 0.40f / Mathf.Abs(ls[lx]), upL = lax.y >= 0 ? 1f : -1f;
            sz[lx] += ext; c[lx] += upL * ext * 0.5f;
            bc.size = sz; bc.center = c;
        }
        // couloir, au bout : le range-chaussures (0,61) et la barrière bébé (0,78) font un puits dont on ne ressort pas.
        // La boîte de rangement de repli prévue par le plan (N2-COULOIR-LD) n'est plus dans la map : on la remet.
        var carton = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/CI_Carton.mat");
        // trois cartons en escalier : sol -> 0,22 -> 0,42 -> 0,60 -> barrière 0,78. Chaque marche se prend en UN saut (0,26) :
        // contre la barrière, le 2e saut devient un saut mural qui renvoie en arrière (testé au banc : 2 cartons ne suffisent pas)
        foreach (var (bn, bx0, bx1, bh) in new[] { ("N2_LD_Carton_Repli_1", 11.46f, 11.66f, 0.22f), ("N2_LD_Carton_Repli_2", 11.66f, 11.86f, 0.42f), ("N2_LD_Carton_Repli_3", 11.86f, 12.06f, 0.60f) })
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube); box.name = bn;
            box.transform.SetParent(hall.go.transform, true);
            box.transform.position = hall.B2U((bx0 + bx1) * 0.5f, hall.info.lane_y, bh * 0.5f);
            box.transform.rotation = Quaternion.LookRotation(depth, Vector3.up);
            box.transform.localScale = new Vector3(bx1 - bx0, bh, 0.26f);
            if (carton) box.GetComponent<MeshRenderer>().sharedMaterial = carton;
        }
    }

    // calque gameplay : GP_* (chambre), N2_GP_*, CI_GP_*, N3_GP_*, SAL_GP_* ; grappins : MECA_G1.., *_GP_G1.. (G1 à G9)
    static bool IsGameplay(string n) => n.StartsWith("GP_") || n.Contains("_GP_");
    static bool IsGrapple(string n) => System.Text.RegularExpressions.Regex.IsMatch(n, @"(^MECA_G\d|_GP_G\d)");

    static void BuildColliders(Level lv, Vector3 right, Vector3 depth, List<Transform> grapple)
    {
        float laneD = Vector3.Dot(lv.B2U(0, lv.info.lane_y, 0), depth);
        var filters = lv.go.GetComponentsInChildren<MeshFilter>(true);
        // 1) plateformes du calque gameplay
        var gp = filters.Where(f => IsGameplay(f.name)).ToList();
        var gpBounds = gp.Select(f => (f, b: f.GetComponent<MeshRenderer>().bounds)).ToList();
        foreach (var (f, b) in gpBounds)
        {
            var go = f.gameObject; string n = go.name; go.GetComponent<MeshRenderer>().enabled = false;
            if (IsGrapple(n)) { grapple.Add(go.transform); continue; }
            if (n.Contains("Balle_Mobile") || n.Contains("Trajet")) continue;
            if (n.Contains("Pente")) { go.AddComponent<BoxCollider>(); continue; }   // escalier : dalle inclinée
            float top = b.max.y;
            float floorY = top > -0.5f ? 0f : -2.6f;
            string nl = n.ToLowerInvariant();
            bool thin = nl.Contains("etagere") || nl.Contains("étagère") || nl.Contains("plafond") || nl.Contains("_sol") || nl.StartsWith("sol") || nl.Contains("barriere") || nl.Contains("cimaise");
            float bottom = b.min.y;
            if (!thin)
            {
                // on descend jusqu'à la plateforme / au plafond qui est juste dessous (même zone en X), sinon jusqu'au sol
                bottom = floorY;
                foreach (var (f2, b2) in gpBounds)
                {
                    if (f2 == f || IsGrapple(f2.name)) continue;
                    float ov = Mathf.Min(Vector3.Dot(b.max, right), Vector3.Dot(b.min, right)) ;
                    float a0 = Mathf.Min(Vector3.Dot(b.min, right), Vector3.Dot(b.max, right)), a1 = Mathf.Max(Vector3.Dot(b.min, right), Vector3.Dot(b.max, right));
                    float c0 = Mathf.Min(Vector3.Dot(b2.min, right), Vector3.Dot(b2.max, right)), c1 = Mathf.Max(Vector3.Dot(b2.min, right), Vector3.Dot(b2.max, right));
                    bool overlapX = Mathf.Min(a1, c1) - Mathf.Max(a0, c0) > 0.01f;
                    if (overlapX && b2.max.y < top - 0.02f && b2.max.y > bottom) bottom = b2.max.y;
                }
            }
            var blk = new GameObject("Col_" + n); blk.transform.SetParent(lv.go.transform, true);
            Vector3 c = b.center; c = c - depth * Vector3.Dot(c, depth) + depth * laneD;   // recentré sur le couloir de jeu
            blk.transform.position = new Vector3(c.x, (top + bottom) * 0.5f, c.z);
            blk.transform.rotation = Quaternion.LookRotation(depth, Vector3.up);
            float along = Mathf.Abs(Vector3.Dot(b.size, right));
            blk.AddComponent<BoxCollider>().size = new Vector3(Mathf.Max(0.01f, along), Mathf.Max(0.01f, top - bottom), 0.3f);
        }
        // 2) sol, piste de voitures
        foreach (var f in filters)
        {
            string n = f.name;
            if (n == "N2_Plancher_Dalle" || n == "ARCHI_Sol_Dalle") { f.gameObject.AddComponent<BoxCollider>(); continue; }
            if (n == "PISTE_Voitures") { f.gameObject.AddComponent<MeshCollider>(); continue; }
            if (n.StartsWith("MECA_") || n.StartsWith("ECH_")) { var mr = f.GetComponent<MeshRenderer>(); if (mr) mr.enabled = false; }
            if (IsGrapple(n) && !grapple.Contains(f.transform)) grapple.Add(f.transform);   // grappins de la chambre (MECA_G1/G2)
        }
        var rdc = filters.Where(f => f.name.StartsWith("N2_RDC_Parquet_Lame")).Select(f => f.GetComponent<MeshRenderer>().bounds).ToList();
        if (rdc.Count > 0)
        {
            var bb = rdc[0]; foreach (var x in rdc) bb.Encapsulate(x);
            var floor = new GameObject("Col_Sol_RDC"); var bc = floor.AddComponent<BoxCollider>();
            floor.transform.position = bb.center - Vector3.up * 0.1f; bc.size = new Vector3(bb.size.x, 0.2f + bb.size.y, bb.size.z);
        }
        // 3) objets du décor qui croisent le couloir de jeu
        foreach (var f in filters)
        {
            var go = f.gameObject; string n = go.name;
            if (IsGameplay(n) || NoCollider.Any(k => n.Contains(k)) || go.GetComponent<Collider>()) continue;
            var mr = go.GetComponent<MeshRenderer>(); if (!mr || !mr.enabled) continue;
            var b = mr.bounds;
            float d0 = Mathf.Min(Vector3.Dot(b.min, depth), Vector3.Dot(b.max, depth));
            float d1 = Mathf.Max(Vector3.Dot(b.min, depth), Vector3.Dot(b.max, depth));
            if (d1 < laneD - 0.05f || d0 > laneD + 0.05f) continue;
            if (b.size.y < 0.015f) continue;
            go.AddComponent<BoxCollider>();
        }
    }

    static void AddWall(string name, Level lv, float bx, Vector3 depth)
    {
        var w = new GameObject(name); var bc = w.AddComponent<BoxCollider>();
        w.transform.position = lv.B2U(bx, lv.info.lane_y, 0.5f); bc.size = new Vector3(0.16f, 12f, 1.2f);
        w.transform.rotation = Quaternion.LookRotation(depth, Vector3.up);
    }
    static void AddBoost(string name, Vector3 pos, Vector3 depth, Vector3 size)
    {
        var z = new GameObject(name); z.transform.position = pos; z.transform.rotation = Quaternion.LookRotation(depth, Vector3.up);
        var bc = z.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = size; z.AddComponent<Proto25DBoostPad>();
    }

    static void BuildLights(Level lv, Vector3 depth)
    {
        var lroot = GameObject.Find("Lumieres") ?? new GameObject("Lumieres");
        foreach (var l in lv.info.lights)
        {
            var go = new GameObject(l.name); go.transform.parent = lroot.transform;
            go.transform.position = lv.B2U(l.pos[0], l.pos[1], l.pos[2]);
            var dir = lv.Dir(l.dir[0], l.dir[1], l.dir[2]);
            go.transform.rotation = Quaternion.LookRotation(dir, Mathf.Abs(dir.y) > 0.95f ? depth : Vector3.up);
            var lt = go.AddComponent<Light>();
            lt.color = new Color(l.color[0], l.color[1], l.color[2]);
            bool fill = l.name.Contains("Remplissage") || l.name.Contains("Plafond");
            switch (l.type)
            {
                case "SPOT": lt.type = LightType.Spot; lt.spotAngle = Mathf.Clamp(l.spot, 20, 150); break;
                case "AREA": lt.type = fill ? LightType.Point : LightType.Spot; lt.spotAngle = 130; break;
                case "SUN": lt.type = LightType.Directional; lt.intensity = Mathf.Clamp(l.energy * 0.3f, 0.1f, 0.6f); break;
                default: lt.type = LightType.Point; break;
            }
            if (lt.type != LightType.Directional)
            {
                lt.intensity = fill ? 0.9f : Mathf.Clamp(l.energy / 5f, 0.5f, 3f);
                lt.range = fill ? 4.5f : Mathf.Clamp(0.6f + Mathf.Sqrt(l.energy) * 0.45f, 0.9f, 5f);
            }
            bool key = l.name.Contains("Cuisine") || l.name.Contains("Lampe") || l.name.Contains("Applique_G1") || l.name.Contains("SUSP") || l.name.Contains("Couloir_Chaud");
            lt.shadows = key ? LightShadows.Soft : LightShadows.None;
            lt.renderMode = LightRenderMode.ForcePixel;
        }
    }

    static GameObject BuildPlayer(Vector3 spawn, Vector3 right, Vector3 depth, List<Transform> grapple)
    {
        var player = new GameObject("Cosmo_Joueur");
        player.transform.position = spawn;
        player.AddComponent<Rigidbody>(); player.AddComponent<CapsuleCollider>();
        var pc = player.AddComponent<Proto25DPlayer>();
        pc.right = right; pc.depth = depth; pc.spawn = spawn; pc.grapplePoints = grapple.ToArray();

        var pivot = new GameObject("Pivot").transform; pivot.SetParent(player.transform, false);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CharDir + "/Cosmo@Idle.fbx"));
        PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        model.name = "Cosmo_Modele";
        var scaler = new GameObject("Echelle_0.15m").transform; scaler.SetParent(pivot, false);
        model.transform.SetParent(scaler, false);
        foreach (var c in model.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        var idle = AssetDatabase.LoadAllAssetsAtPath(CharDir + "/Cosmo@Idle.fbx").OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
        if (idle) idle.SampleAnimation(model, 0f);

        var rs = model.GetComponentsInChildren<Renderer>().Where(r => !r.name.Contains("Outline")).ToArray();
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        float s = pc.height / b.size.y; scaler.localScale = Vector3.one * s;
        rs = model.GetComponentsInChildren<Renderer>().Where(r => !r.name.Contains("Outline")).ToArray();
        b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        scaler.position += Vector3.up * (player.transform.position.y - b.min.y);
        Vector3 c0 = b.center; c0.y = 0; Vector3 p0 = player.transform.position; p0.y = 0;
        scaler.position += (p0 - c0);

        Material MakeMat(string file, string shader, System.Action<Material> setup)
        {
            string p = $"{CharDir}/{file}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (!m) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, p); }
            m.shader = Shader.Find(shader); setup?.Invoke(m); EditorUtility.SetDirty(m); return m;
        }
        var mSuit = MakeMat("Cosmo_Combinaison", "Proto25D/CouleurVertex", null);
        var mLine = MakeMat("Cosmo_Contour", "Proto25D/Contour", null);
        var mGlow = MakeMat("Cosmo_Lumineux", "Proto25D/Lumineux", null);
        var logoTex = AssetDatabase.LoadAssetAtPath<Texture2D>(CharDir + "/Cosmo_Texture.png");
        var mLogo = MakeMat("Cosmo_Logo", "Standard", m => {
            m.mainTexture = logoTex; m.SetFloat("_Mode", 2); m.SetInt("_SrcBlend", 5); m.SetInt("_DstBlend", 10); m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_ALPHABLEND_ON"); m.renderQueue = 3000; Proto25DUrp.ToUrpLit(m); });
        foreach (var r in model.GetComponentsInChildren<Renderer>())
        {
            r.shadowCastingMode = r.name.Contains("Outline") ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
            var ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++)
            {
                string mn = ms[i] ? ms[i].name : "";
                ms[i] = mn.Contains("Outline") || r.name.Contains("Outline") ? mLine : mn.StartsWith("Glow") ? mGlow : mn.Contains("Logo") ? mLogo : mSuit;
            }
            r.sharedMaterials = ms;
        }

        var all = model.GetComponentsInChildren<Transform>();
        var head = all.FirstOrDefault(t => t.name == "Head"); var face = all.FirstOrDefault(t => t.name == "Visor") ?? all.FirstOrDefault(t => t.name == "Face");
        float yaw = 90f;
        if (head && face)
        {
            var fr = model.GetComponentsInChildren<Renderer>().FirstOrDefault(r => r.name == face.name);
            var hr = model.GetComponentsInChildren<Renderer>().FirstOrDefault(r => r.name == head.name);
            Vector3 f = (fr ? fr.bounds.center : face.position) - (hr ? hr.bounds.center : head.position); f.y = 0;
            if (f.sqrMagnitude > 1e-8f) yaw = Vector3.SignedAngle(f.normalized, right, Vector3.up);
        }
        pc.yawRight = yaw; pivot.localRotation = Quaternion.Euler(0, yaw, 0);
        Debug.Log($"[Proto25D] Cosmo : échelle {s:F4}, yaw droite {yaw:F1}°");

        // Animator (Blend Trees, clips intégrés de Cosmo) : voir Proto25DAnimatorBuilder
        pc.pivot = pivot;
        Proto25DAnimatorBuilder.Equip(pc, model);

        var rope = player.AddComponent<LineRenderer>();
        rope.positionCount = 2; rope.startWidth = rope.endWidth = 0.006f; rope.enabled = false;
        var ropeMat = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Corde_Grappin.mat");
        if (!ropeMat) { ropeMat = new Material(Shader.Find("Sprites/Default")); AssetDatabase.CreateAsset(ropeMat, Root + "/Corde_Grappin.mat"); }
        rope.sharedMaterial = ropeMat; rope.startColor = rope.endColor = new Color(1f, 0.8f, 0.2f);
        pc.rope = rope;
        player.AddComponent<Proto25DAutopilot>().player = pc;
        return player;
    }

    // ---------------------------------------------------------------- captures de contrôle
    [MenuItem("Anatidae/Proto 2,5D/3. Captures de contrôle")]
    public static void Captures()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var cam = Object.FindFirstObjectByType<Camera>(); var player = Object.FindFirstObjectByType<Proto25DPlayer>();
        var cf = cam.GetComponent<Proto25DCamera>();   // null avec la caméra Cinemachine : la caméra reste où le rig l'a placée
        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Proto25D_Captures")); Directory.CreateDirectory(dir);
        foreach (var f in Directory.GetFiles(dir)) File.Delete(f);
        var room = LoadRefs("Map_N1_Chambre"); var hall = LoadRefs("Map_N2_Couloir");
        var shots = new (string name, Level lv, float x, float lane, float z, string clip)[] {
            ("01_chambre_bac_depart", room, 0.30f, 0.38f, 0.23f, "Idle"), ("02_chambre_chateau", room, 1.10f, 0.38f, 0.0f, "NormalRun"),
            ("03_chambre_sous_lit", room, 2.70f, 0.38f, 0.0f, "Slide"), ("04_chambre_bureau", room, 5.10f, 0.38f, 0.76f, "NormalRun"),
            ("05_couloir_tapis", hall, 6.70f, 2.15f, 0.15f, "Jump"), ("06_couloir_commode", hall, 9.20f, 2.15f, 0.0f, "Slide"),
            ("07_couloir_escalier", hall, 13.6f, 2.15f, -1.04f, "MaxSpeedSprint"), ("08_chambre_tiroir_silhouette", room, 5.70f, 0.38f, 0.86f, "Jump") };
        var anim = player.anim;
        if (!anim) { Debug.LogWarning("[Proto25D] Captures : prévues pour l'ancien système (Legacy) — utiliser le test pilote automatique (5)."); return; }
        var rt = new RenderTexture(1280, 720, 24); cam.targetTexture = rt;
        foreach (var s in shots)
        {
            player.transform.position = s.lv.B2U(s.x, s.lane, s.z);
            var clip = anim.GetClip(s.clip); if (clip) clip.SampleAnimation(anim.gameObject, 0.25f);
            if (cf) { cf.ComputeRotation(); cf.Snap(); }
            cam.Render();
            RenderTexture.active = rt; var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, s.name + ".png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
        cam.targetTexture = null; RenderTexture.active = null; Object.DestroyImmediate(rt);
        Debug.Log("[Proto25D] Captures dans " + dir);
    }
    static Level LoadRefs(string goName)
    {
        var all = GameObject.Find(goName).GetComponentsInChildren<Transform>(true);
        var lv = new Level(); Transform F(string n) => all.First(t => t.name == n);
        lv.O = F("REF_O").position; lv.AX = F("REF_X").position - lv.O; lv.AY = F("REF_Y").position - lv.O; lv.AZ = F("REF_Z").position - lv.O;
        return lv;
    }

    // ---------------------------------------------------------------- build WebGL séparé
    // Accès anticipé (17/12/2026) : écran de mot de passe avant le chargement du jeu. Le jeu (.data, .wasm) n'est
    // téléchargé qu'une fois le mot de passe accepté ; il est retenu dans le navigateur. Protection côté client
    // seulement (empreinte FNV-1a du mot de passe dans la page) : ça écarte les curieux, ce n'est pas un vrai verrou.
    // Manettes téléphone de la bêta en ligne (18/12/2026) : relais serveur-manettes hébergé sur Render (render.yaml).
    // La page en https le donne au jeu (window.outManettes) ; servie en http (borne locale), le jeu garde localhost:8080.
    const string ManettesEnLigne = "out-manettes.onrender.com";

    const string BetaGate = @"<style>
      #out-gate { position: fixed; inset: 0; z-index: 10; display: flex; align-items: center; justify-content: center;
        background: radial-gradient(ellipse at 50% 30%, #3b2a6b 0%, #1a1030 55%, #0d0818 100%); font-family: 'Segoe UI', Arial, sans-serif; color: #fff4e0; }
      #out-gate form { width: min(440px, 88vw); padding: 36px 34px 30px; border-radius: 22px; background: rgba(20, 12, 40, .82);
        border: 2px solid rgba(255, 196, 60, .55); box-shadow: 0 18px 60px rgba(0, 0, 0, .55); text-align: center; }
      #out-gate img { width: 62%; max-width: 260px; margin: -4px auto 10px; display: block; }
      #out-gate h1 { margin: 0 0 6px; font-size: 15px; letter-spacing: .22em; color: #ffc43c; font-weight: 800; }
      #out-gate p { margin: 0 0 20px; font-size: 14px; opacity: .8; }
      #out-gate input { width: 100%; box-sizing: border-box; padding: 14px 16px; border-radius: 12px; border: 2px solid #5b4a8a;
        background: #120b24; color: #fff; font-size: 18px; letter-spacing: .18em; text-align: center; text-transform: uppercase; outline: none; }
      #out-gate input:focus { border-color: #ffc43c; }
      #out-gate button { margin-top: 14px; width: 100%; padding: 14px; border: 0; border-radius: 12px; cursor: pointer;
        background: linear-gradient(#ffd45c, #f0a020); color: #2a1600; font-size: 20px; font-weight: 900; letter-spacing: .12em; }
      #out-gate .err { color: #ff6b6b; min-height: 20px; margin-top: 10px; font-size: 14px; }
    </style>
    <div id=""out-gate"" style=""display: none"">
      <form autocomplete=""off"">
        <img src=""logo.png"" alt=""OUT!"" onerror=""this.style.display='none'"">
        <h1>ACCÈS ANTICIPÉ</h1>
        <p>Bêta privée : entre le mot de passe pour jouer.</p>
        <input type=""password"" placeholder=""MOT DE PASSE"" aria-label=""Mot de passe"">
        <button type=""submit"">ENTRER</button>
        <div class=""err""></div>
      </form>
    </div>
    <script>
      (function () {
        var CLE = 'out-beta-acces', EMPREINTE = 0x18363e15;
        function fnv(s) { var h = 0x811c9dc5; for (var i = 0; i < s.length; i++) { h ^= s.charCodeAt(i); h = Math.imul(h, 0x01000193) >>> 0; } return h >>> 0; }
        var lancer = window.createUnityInstance;
        window.createUnityInstance = function (canvas, config, progres) {
          return new Promise(function (ok, ko) {
            function go() { var g = document.getElementById('out-gate'); if (g) g.remove(); if (!config.workerUrl) config.workerUrl = 'Build/worker-vide.js'; config.cacheControl = function (u) { return u && (u === config.dataUrl || /\.bundle/.test(u)) ? 'must-revalidate' : 'no-store'; }; lancer(canvas, config, progres).then(ok, ko); }
            var memo = null; try { memo = localStorage.getItem(CLE); } catch (e) {}
            if (memo === String(EMPREINTE)) { go(); return; }
            var gate = document.getElementById('out-gate'), form = gate.querySelector('form'), champ = gate.querySelector('input'), err = gate.querySelector('.err');
            gate.style.display = 'flex'; champ.focus();
            form.addEventListener('submit', function (e) {
              e.preventDefault();
              if (fnv(champ.value.trim().toUpperCase()) === EMPREINTE) { try { localStorage.setItem(CLE, String(EMPREINTE)); } catch (x) {} go(); }
              else { err.textContent = 'Mot de passe incorrect.'; champ.value = ''; champ.focus(); }
            });
          });
        };
      })();
    </script>";

    [MenuItem("Anatidae/Proto 2,5D/4. Build WebGL (proto25d)")]
    public static void BuildWebGL()
    {
        // dossier anatidae-arcade : à côté du projet, ou à côté du dépôt (projet dans WSA501D/unity/), ou celui choisi pour le build OUT!
        string arcade = new[] { Path.Combine(Application.dataPath, "..", "..", "anatidae-arcade"), Path.Combine(Application.dataPath, "..", "..", "..", "..", "anatidae-arcade"),
            EditorPrefs.GetString(AnatidaeArcadeKey, "") }.Where(d => !string.IsNullOrEmpty(d)).Select(Path.GetFullPath).FirstOrDefault(d => File.Exists(Path.Combine(d, "server.js")));
        if (arcade == null) { Debug.LogError("[Proto25D] Dossier anatidae-arcade introuvable (menu Anatidae > Changer le dossier anatidae-arcade)."); return; }
        string target = Path.Combine(arcade, "public", "proto25d");
        string merged = Proto25DSceneSplit.MergeForBuild();  // les 3 scènes additives fusionnées en une copie temporaire
        var opts = new BuildPlayerOptions { scenes = new[] { merged }, locationPathName = target, target = BuildTarget.WebGL, options = BuildOptions.None };
        // en ligne (Vercel, 100 Mo max par envoi) : gzip + décompression dans le navigateur, sans réglage du serveur.
        // Les réglages du projet (build de la borne) sont rétablis après.
        var oldFmt = PlayerSettings.WebGL.compressionFormat; bool oldFallback = PlayerSettings.WebGL.decompressionFallback;
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip; PlayerSettings.WebGL.decompressionFallback = true;
        UnityEditor.Build.Reporting.BuildReport report;
        try { report = BuildPipeline.BuildPlayer(opts); }
        finally { PlayerSettings.WebGL.compressionFormat = oldFmt; PlayerSettings.WebGL.decompressionFallback = oldFallback; }
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) { Debug.LogError("[Proto25D] Build échoué : " + report.summary.result); return; }
        string html = Path.Combine(target, "index.html");
        if (File.Exists(html))
        {
            string t = File.ReadAllText(html);
            t = t.Replace("style=\"width: 1920px; height: 1080px; background: #231F20\"", "style=\"display: block; width: 100vw; height: 100vh; object-fit: contain; background: #111111\"");
            t = t.Replace("// matchWebGLToCanvasSize: false,", "matchWebGLToCanvasSize: false, //");
            t = t.Replace("<body style=\"text-align: center; padding: 0; border: 0; margin: 0;\">", "<body style=\"text-align: center; padding: 0; border: 0; margin: 0; overflow: hidden; background: #111111;\">");
            t = t.Replace("<title>Unity Web Player | OUT!</title>", "<title>OUT! — bêta (accès anticipé)</title>");
            t = t.Replace("<script src=\"Build/proto25d.loader.js\"></script>", "<script src=\"Build/proto25d.loader.js\"></script>\n<script>window.outManettes = '" + ManettesEnLigne + "';</script>\n" + BetaGate);
            File.WriteAllText(html, t);
            // le chargeur de 6000.0.40 (gzip + décompression dans le navigateur) réclame un workerUrl que la page ne donne pas
            File.WriteAllText(Path.Combine(target, "Build", "worker-vide.js"), "// vide\n");
            string logo = Path.Combine(Application.dataPath, "Proto25D", "Resources", "UI", "Menu", "logo-out.png");
            if (File.Exists(logo)) File.Copy(logo, Path.Combine(target, "logo.png"), true);
        }
        File.WriteAllText(Path.Combine(target, "info.json"),
            "{\n  \"name\": \"OUT! – bêta\",\n  \"description\": \"Accès anticipé : fuis le carton des dons et traverse toute la maison avant l'aube.\",\n  \"creator\": \"Groupe WS501D\",\n  \"year\": 2026,\n  \"type\": \"Arcade\",\n  \"players\": \"1-2\",\n  \"config\": { \"scoreType\": \"score\", \"scoreSort\": \"desc\" }\n}\n");
        string cap = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Proto25D_Captures", "04_chambre_bureau.png"));
        if (File.Exists(cap)) File.Copy(cap, Path.Combine(target, "thumbnail.png"), true);
        Debug.Log("[Proto25D] Build OK -> " + target);
    }

    // ---------------------------------------------------------------- test automatique
    [MenuItem("Anatidae/Proto 2,5D/5. Test pilote automatique")]
    public static void AutopilotTest()
    {
        EditorSceneManager.OpenScene(ScenePath);
        PlayerPrefs.SetInt("Proto25D_Autopilot", 1); PlayerPrefs.Save();
        if (Application.isBatchMode)
        {
            double t0 = EditorApplication.timeSinceStartup;
            EditorApplication.update += () => { if (EditorApplication.timeSinceStartup - t0 > 300) { Debug.LogError("[Proto25D] Test : délai dépassé"); EditorApplication.Exit(2); } };
        }
        EditorApplication.EnterPlaymode();
    }

    public static void RebuildAndTest() { BuildScene(); AutopilotTest(); }

    [MenuItem("Anatidae/Proto 2,5D/Ouvrir la scène du proto")]
    public static void OpenProtoScene() { EditorSceneManager.OpenScene(ScenePath); }

    public static void BatchAll()
    {
        ConfigureImporters();
        BuildScene();
        Captures();
        if (!System.Environment.GetCommandLineArgs().Contains("-noWebGL")) BuildWebGL();
    }
}
