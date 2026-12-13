/*
 Anatidae > Proto 2,5D > 6. Caméra Cinemachine (diorama)
 Monte la caméra « diorama » dans la scène ouverte (Proto25D_Couloir) et remplace l'ancienne Camera_25D :
   • génère un rail (Unity Splines) par pièce : pour chaque abscisse du couloir de jeu, on trouve le sol, puis on
     recule dans l'axe de la caméra (yaw / pitch ci-dessous) jusqu'au recul max, raccourci par les MURS de la pièce
     (les meubles du premier plan, eux, seront rendus transparents par ToyOcclusionFader) ;
   • crée CM_Jeu (SplineDolly + RotationComposer + GroupFraming + ToyHeightOffset), CM_Emote, le TargetGroup,
     le Volume (profondeur de champ Bokeh, bloom, vignette), les blends et les gestionnaires.
 Tous les réglages sont ensuite modifiables dans l'Inspector ; relancer le menu reconstruit le tout.
*/
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Cinemachine;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Splines;

public static class Proto25DCameraRigBuilder
{
    // ---- cadrage diorama (façon Little Nightmares)
    const float Yaw = 15f;          // angle trois-quarts : la caméra regarde un peu vers l'avant de la course
    const float Pitch = 12f;        // plongée légère
    const float Fov = 40f;          // focale resserrée
    const float MaxDistance = 1.35f, MinDistance = 0.45f, WallMargin = 0.10f;
    const float SampleStep = 0.25f;

    const string Dir = "Assets/Proto25D/Camera";

    [System.Serializable] class MapInfo { public float lane_y; public float[] spawn; public float[] bounds_x; }

    [MenuItem("Anatidae/Proto 2,5D/6. Caméra Cinemachine (diorama)")]
    public static void Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        Directory.CreateDirectory(Dir);
        var old = GameObject.Find("OUT_CAMERA"); if (old) Object.DestroyImmediate(old);
        var oldSys = GameObject.Find("OUT_Systemes"); if (oldSys) Object.DestroyImmediate(oldSys);
        var legacy = GameObject.Find("Camera_25D"); if (legacy) Object.DestroyImmediate(legacy);

        var player = Object.FindFirstObjectByType<Proto25DPlayer>();
        Vector3 right = player ? player.right : Vector3.right, depth = player ? player.depth : Vector3.forward;
        float y = Yaw * Mathf.Deg2Rad, p = Pitch * Mathf.Deg2Rad;
        Vector3 h = (depth * Mathf.Cos(y) + right * Mathf.Sin(y)).normalized;
        Vector3 fwd = (h * Mathf.Cos(p) - Vector3.up * Mathf.Sin(p)).normalized;

        var root = new GameObject("OUT_CAMERA");

        // ---------------- rails
        var temp = ToyCameraColliders.Build();                  // collisions caméra temporaires pour sonder les murs
        Physics.SyncTransforms();
        var rails = new List<ToyCameraRail>();
        // chambre (couloir de jeu Y 0,38) ; puis UN rail continu de l'étage au bout du salon (Y 2,15 partout depuis le rework)
        // rail « Maison » jusqu'au bout du jardin s'il existe (11/12/2026), sinon jusqu'au bout du salon
        string finInfo = File.Exists("Assets/Proto25D/Map/JD_Jardin_info.json") ? "Assets/Proto25D/Map/JD_Jardin_info.json" : "Assets/Proto25D/Map/SAL_Salon_info.json";
        float maisonFin = File.Exists(finInfo) ? JsonUtility.FromJson<MapInfo>(File.ReadAllText(finInfo)).bounds_x[1] : -1f;
        foreach (var lv in new[] { ("N1_Chambre", "Chambre", -1f), ("N2_Couloir", "Maison", maisonFin) })
        {
            var r = BuildRail(lv.Item1, lv.Item2, right, depth, fwd, root.transform, lv.Item3);
            if (r) rails.Add(r);
        }
        foreach (var c in temp) if (c) { c.gameObject.layer = 0; Object.DestroyImmediate(c); }

        // ---------------- groupe de cibles
        var groupGo = new GameObject("Cible_Groupe"); groupGo.transform.SetParent(root.transform, false);
        var group = groupGo.AddComponent<CinemachineTargetGroup>();
        group.PositionMode = CinemachineTargetGroup.PositionModes.GroupCenter;
        group.RotationMode = CinemachineTargetGroup.RotationModes.Manual;
        if (player) group.Targets.Add(new CinemachineTargetGroup.Target { Object = player.transform, Weight = 1f, Radius = 0.36f });

        // ---------------- caméra de sortie
        var camGo = new GameObject("Main Camera"); camGo.transform.SetParent(root.transform, false); camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.012f, 0.012f, 0.045f);
        cam.fieldOfView = Fov; cam.nearClipPlane = 0.02f; cam.farClipPlane = 60f;
        camGo.AddComponent<AudioListener>();
        var urp = cam.GetUniversalAdditionalCameraData(); urp.renderPostProcessing = true;
        var brain = camGo.AddComponent<CinemachineBrain>();
        camGo.AddComponent<ToyCameraBlender34>();     // vue 3/4 Blender + poursuite (10/12/2026) ; décocher « actif » = caméra diorama
        ToyCourseZone.CreateDefaults(root.transform);  // zones de sens du parcours (couloir du bas : aller-retour)
        brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 0.8f);
        brain.CustomBlends = MakeBlends();

        // ---------------- CM_Jeu_<rail> : une caméra par rail (rail + composition + recul de groupe).
        // Changer de couloir de jeu (porte chambre -> couloir) = fondu entre deux caméras : pas de coupure.
        var railCams = new List<ToyCameraManager.RailCam>();
        foreach (var rail in rails)
        {
            var cgo = new GameObject("CM_Jeu_" + rail.label); cgo.transform.SetParent(root.transform, false);
            var c = cgo.AddComponent<CinemachineCamera>();
            c.Priority.Value = rail == rails[0] ? 10 : 5;
            c.StandbyUpdate = CinemachineVirtualCameraBase.StandbyUpdateMode.Always;   // prête à prendre le relais sans saut
            c.Lens = new LensSettings { FieldOfView = Fov, NearClipPlane = 0.02f, FarClipPlane = 60f };
            c.Target.TrackingTarget = group.transform;
            var d = cgo.AddComponent<CinemachineSplineDolly>();
            d.Spline = rail.Container;
            d.PositionUnits = PathIndexUnit.Distance;                     // en mètres : PositionOffset aussi
            d.CameraRotation = CinemachineSplineDolly.RotationMode.Default;     // l'orientation vient du Composer
            d.Damping = new CinemachineSplineDolly.DampingSettings { Enabled = true, Position = new Vector3(0.35f, 0.6f, 0.35f), Angular = 0f };
            d.AutomaticDolly.Enabled = true;
            d.AutomaticDolly.Method = new SplineAutoDolly.NearestPointToTarget { PositionOffset = -rail.meanDistance * Mathf.Sin(y), SearchResolution = 4, SearchIteration = 3 };
            var cp = cgo.AddComponent<CinemachineRotationComposer>();
            var cs = cp.Composition;
            cs.ScreenPosition = new Vector2(-0.04f, -0.06f);           // un peu à gauche et sous le centre : on voit où l'on va et au-dessus
            cs.DeadZone = new ScreenComposerSettings.DeadZoneSettings { Enabled = true, Size = new Vector2(0.06f, 0.26f) };   // zone morte verticale : sauts absorbés
            cs.HardLimits = new ScreenComposerSettings.HardLimitSettings { Enabled = true, Size = new Vector2(0.75f, 0.8f), Offset = Vector2.zero };
            cp.Composition = cs;
            cp.Damping = new Vector2(0.35f, 1.8f);                    // X réactif, Y très amorti
            cp.Lookahead = new LookaheadSettings { Enabled = true, Time = 0.22f, Smoothing = 8f, IgnoreY = true };
            cp.CenterOnActivate = true;
            var f = cgo.AddComponent<CinemachineGroupFraming>();
            f.FramingMode = CinemachineGroupFraming.FramingModes.HorizontalAndVertical;
            f.FramingSize = 0.62f; f.Damping = 1.2f;
            f.SizeAdjustment = CinemachineGroupFraming.SizeAdjustmentModes.DollyThenZoom;
            f.LateralAdjustment = CinemachineGroupFraming.LateralAdjustmentModes.ChangeRotation;
            f.DollyRange = new Vector2(-0.45f, 0.10f);                 // le rail est déjà au recul max permis par les murs
            f.FovRange = new Vector2(34f, 50f);                        // au-delà : on élargit la focale
            var ho = cgo.AddComponent<ToyHeightOffset>();
            railCams.Add(new ToyCameraManager.RailCam { rail = rail, cam = c, dolly = d, composer = cp, framing = f, height = ho });
        }
        var first = railCams[0];
        var cm = first.cam; var dolly = first.dolly; var comp = first.composer; var fr = first.framing; var hOff = first.height;
        var cmGo = root;   // CM_Emote est rattachée au rig

        // ---------------- CM_Emote : enfant, zoom avant pendant une emote
        var emGo = new GameObject("CM_Emote"); emGo.transform.SetParent(root.transform, false);
        var em = emGo.AddComponent<CinemachineCamera>();
        em.Priority.Value = 0;
        em.Lens = new LensSettings { FieldOfView = 30f, NearClipPlane = 0.02f, FarClipPlane = 60f };
        if (player) { em.Follow = player.transform; em.LookAt = player.transform; }
        var fol = emGo.AddComponent<CinemachineFollow>();
        var ts = fol.TrackerSettings; ts.BindingMode = Unity.Cinemachine.TargetTracking.BindingMode.WorldSpace; ts.PositionDamping = new Vector3(0.3f, 0.3f, 0.3f); fol.TrackerSettings = ts;
        fol.FollowOffset = -fwd * 0.50f + Vector3.up * 0.02f - right * 0.06f;
        var ecomp = emGo.AddComponent<CinemachineRotationComposer>();
        ecomp.TargetOffset = new Vector3(0, 0.08f, 0);
        ecomp.Damping = new Vector2(0.4f, 0.4f);

        // ---------------- Volume : profondeur de champ + bloom + vignette
        var volGo = new GameObject("Volume_Diorama"); volGo.transform.SetParent(root.transform, false);
        var vol = volGo.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 1;
        vol.sharedProfile = MakeProfile();

        // ---------------- gestionnaires
        var sys = new GameObject("OUT_Systemes");
        var mgr = sys.AddComponent<ToyCameraManager>();
        mgr.outputCamera = cam; mgr.mainCam = cm; mgr.emoteCam = em; mgr.dolly = dolly; mgr.composer = comp; mgr.framing = fr;
        mgr.heightOffset = hOff; mgr.group = group; mgr.rails = rails.ToArray(); mgr.volume = vol; mgr.yawDegrees = Yaw;
        mgr.railCams = railCams.ToArray();
        var fader = sys.AddComponent<ToyOcclusionFader>(); fader.cam = cam; fader.ditherShader = Shader.Find("Proto25D/LitDither");
        var party = sys.AddComponent<ToyPartyManager>();
        party.leashMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Proto25D/Corde_Grappin.mat");

        foreach (var door in Object.FindObjectsByType<Proto25DDoor>(FindObjectsSortMode.None)) door.cam = null;

        // caméra placée tout de suite (aperçu en éditeur)
        if (player && rails.Count > 0)
        {
            Vector3 t = player.transform.position + Vector3.up * 0.12f;
            camGo.transform.SetPositionAndRotation(t - fwd * rails[0].meanDistance, Quaternion.LookRotation(fwd, Vector3.up));
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveOpenScenes(); // scènes additives : enregistre aussi niveau/lumières
        ToyTuningOps.AssignCurrentToScene();       // les réglages viennent de Tuning_CURRENT
        Debug.Log($"[Proto25D] Caméra diorama montée : {rails.Count} rails, yaw {Yaw}°, pitch {Pitch}°, FOV {Fov}°.");
    }

    // ------------------------------------------------------------------ rail d'une pièce
    static ToyCameraRail BuildRail(string level, string label, Vector3 right, Vector3 depth, Vector3 fwd, Transform parent, float endX = -1f)
    {
        var map = GameObject.Find("Map_" + level); if (!map) { Debug.LogWarning("[Proto25D] pièce absente : " + level); return null; }
        var all = map.GetComponentsInChildren<Transform>(true);
        Transform F(string n) => all.First(t => t.name == n);
        Vector3 O = F("REF_O").position, AX = F("REF_X").position - O, AY = F("REF_Y").position - O, AZ = F("REF_Z").position - O;
        var info = JsonUtility.FromJson<MapInfo>(File.ReadAllText($"Assets/Proto25D/Map/{level}_info.json"));
        if (endX > 0f) info.bounds_x[1] = endX;                       // rail prolongé sur les pièces suivantes
        Vector3 B2U(float x, float yy, float z) => O + AX * x + AY * yy + AZ * z;

        var pts = new List<Vector3>(); var floors = new List<float>(); var dists = new List<float>(); float prevFloor = float.NaN;
        int solid = Proto25DPlayer.SolidMask & ~ToyCameraColliders.Mask;
        for (float x = info.bounds_x[0] + 0.15f; x <= info.bounds_x[1] - 0.15f + 1e-3f; x += SampleStep)
        {
            Vector3 lane = B2U(x, info.lane_y, 0);
            // sol du couloir de jeu : premier appui sous le niveau 0 de la pièce (escalier compris)
            float floorY = lane.y;
            var hits = Physics.RaycastAll(lane + Vector3.up * 0.25f, Vector3.down, 3.5f, solid, QueryTriggerInteraction.Ignore)
                              .Where(hh => hh.normal.y > 0.6f).OrderBy(hh => hh.distance).ToArray();
            // sol suivi en continuité (étage -> escalier -> rez-de-chaussée sous le plancher de l'étage)
            if (hits.Length > 0) floorY = float.IsNaN(prevFloor) ? hits[0].point.y : hits.OrderBy(hh => Mathf.Abs(hh.point.y - prevFloor)).First().point.y;
            prevFloor = floorY;
            Vector3 tgt = new Vector3(lane.x, floorY, lane.z) + Vector3.up * 0.12f;
            // recul : jusqu'au mur le plus proche dans l'axe de la caméra
            float dist = MaxDistance;
            foreach (var hh in Physics.SphereCastAll(tgt, 0.08f, -fwd, MaxDistance + WallMargin, ToyCameraColliders.SceneMask, QueryTriggerInteraction.Ignore))
                if (ToyCameraColliders.IsWall(hh.collider) && hh.distance > 0.05f) dist = Mathf.Min(dist, hh.distance - WallMargin);
            pts.Add(tgt); floors.Add(floorY); dists.Add(Mathf.Clamp(dist, MinDistance, MaxDistance));
        }
        if (pts.Count < 2) return null;
        // lissage : on prend le plus court des voisins (jamais dans un mur) puis une moyenne glissante (pas d'à-coups)
        var dmin = dists.Select((d, i) => Mathf.Min(d, Mathf.Min(dists[Mathf.Max(0, i - 1)], dists[Mathf.Min(dists.Count - 1, i + 1)]))).ToList();
        var ds = dmin.Select((d, i) => { float s = 0; int n = 0; for (int k = -2; k <= 2; k++) { int j = i + k; if (j < 0 || j >= dmin.Count) continue; s += Mathf.Min(dmin[j], dists[i] + 0.05f); n++; } return s / n; }).ToList();
        // sol lissé (médiane sur 3) : un petit carton sous l'axe ne fait pas sauter la caméra
        var fs = floors.Select((f, i) => { var w = new[] { floors[Mathf.Max(0, i - 1)], f, floors[Mathf.Min(floors.Count - 1, i + 1)] }.OrderBy(v => v).ToArray(); return w[1]; }).ToList();

        var go = new GameObject("Rail_" + label); go.transform.SetParent(parent, false);
        var container = go.AddComponent<SplineContainer>();
        var spline = container.Spline; spline.Clear();
        var keep = new List<int>();
        for (int i = 0; i < pts.Count; i++)
        {
            Vector3 tgt = new Vector3(pts[i].x, fs[i] + 0.12f, pts[i].z);
            // un nœud trop près d'un mur (bout de pièce, angle) est rapproché du jouet, sinon supprimé
            float dd = ds[i]; bool free = false;
            for (; dd >= MinDistance - 1e-3f; dd -= 0.05f)
            {
                var near = Physics.OverlapSphere(tgt - fwd * dd, 0.09f, ToyCameraColliders.SceneMask, QueryTriggerInteraction.Ignore);
                if (!near.Any(c => ToyCameraColliders.IsWall(c))) { free = true; break; }
            }
            if (!free) continue;
            ds[i] = dd; keep.Add(i);
            spline.Add(new BezierKnot((float3)(tgt - fwd * dd)), TangentMode.AutoSmooth);
        }
        pts = keep.Select(i => pts[i]).ToList(); fs = keep.Select(i => fs[i]).ToList(); ds = keep.Select(i => ds[i]).ToList();
        var rail = go.AddComponent<ToyCameraRail>();
        rail.label = label; rail.right = right; rail.depth = depth;
        rail.alongMin = Vector3.Dot(B2U(info.bounds_x[0], info.lane_y, 0), right);
        rail.alongMax = Vector3.Dot(B2U(info.bounds_x[1], info.lane_y, 0), right);
        if (rail.alongMin > rail.alongMax) (rail.alongMin, rail.alongMax) = (rail.alongMax, rail.alongMin);
        rail.laneDepth = Vector3.Dot(B2U(0, info.lane_y, 0), depth);
        rail.meanDistance = ds.Average();
        rail.floorAlong = pts.Select(q => Vector3.Dot(q, right)).ToArray();
        rail.floorY = fs.ToArray();
        rail.cameraHeight = 0.12f + Mathf.Sin(Pitch * Mathf.Deg2Rad) * rail.meanDistance;
        Debug.Log($"[Proto25D] Rail {label} : {pts.Count} nœuds, recul {ds.Min():F2}–{ds.Max():F2} m (moy. {rail.meanDistance:F2})");
        return rail;
    }

    // ------------------------------------------------------------------ blends et profil
    static CinemachineBlenderSettings MakeBlends()
    {
        string p = Dir + "/OUT_Blends.asset";
        var b = AssetDatabase.LoadAssetAtPath<CinemachineBlenderSettings>(p);
        if (!b) { b = ScriptableObject.CreateInstance<CinemachineBlenderSettings>(); AssetDatabase.CreateAsset(b, p); }
        b.CustomBlends = new[]
        {
            new CinemachineBlenderSettings.CustomBlend { From = "**ANY CAMERA**", To = "CM_Emote", Blend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 1.1f) },
            new CinemachineBlenderSettings.CustomBlend { From = "CM_Emote", To = "**ANY CAMERA**", Blend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseOut, 0.25f) },
            // passage de porte : la caméra glisse d'un rail à l'autre (parallaxe), sans coupure
            new CinemachineBlenderSettings.CustomBlend { From = "CM_Jeu_Chambre", To = "CM_Jeu_Maison", Blend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 1.3f) },
            new CinemachineBlenderSettings.CustomBlend { From = "CM_Jeu_Maison", To = "CM_Jeu_Chambre", Blend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 1.3f) },
        };
        EditorUtility.SetDirty(b);
        return b;
    }

    static VolumeProfile MakeProfile()
    {
        string p = Dir + "/OUT_Diorama_Volume.asset";
        var prof = AssetDatabase.LoadAssetAtPath<VolumeProfile>(p);
        if (!prof) { prof = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(prof, p); }
        T Get<T>() where T : VolumeComponent { if (!prof.TryGet<T>(out var c)) { c = prof.Add<T>(true); AssetDatabase.AddObjectToAsset(c, prof); } return c; }
        var dof = Get<DepthOfField>();
        dof.mode.Override(DepthOfFieldMode.Bokeh); dof.focusDistance.Override(1.2f); dof.focalLength.Override(50f); dof.aperture.Override(4.5f);
        dof.bladeCount.Override(6); dof.bladeCurvature.Override(0.9f);
        dof.gaussianStart.Override(1.5f); dof.gaussianEnd.Override(3.5f); dof.gaussianMaxRadius.Override(1f);
        Proto25DLighting.TuneVolume(prof);                 // tonemapping Neutral + bloom et vignette adoucis (27/11/2026)
        EditorUtility.SetDirty(prof);
        AssetDatabase.SaveAssets();
        return prof;
    }
}
