/*
 ToyCameraManager — chef d'orchestre de la caméra « diorama » 2,5D de OUT! (Cinemachine 3 + Splines + URP).

 Hiérarchie (créée par Anatidae > Proto 2,5D > 6. Caméra Cinemachine) :
   OUT_CAMERA
   ├─ Main Camera        Camera + CinemachineBrain (blends perso) + post-traitement URP
   ├─ CM_Jeu             CinemachineCamera (priorité 10)
   │   │                 Position : CinemachineSplineDolly (rail de la pièce, auto-dolly « point le plus proche »)
   │   │                 Rotation : CinemachineRotationComposer (amorti X faible / Y fort, zone morte verticale, anticipation)
   │   │                 Extensions : CinemachineGroupFraming (recul min/max multi) + ToyHeightOffset (hauteur de plateforme)
   │   └─ CM_Emote       CinemachineCamera enfant (priorité 0 -> 20 pendant une emote), zoom avant Ease In Out
   ├─ Cible_Groupe       CinemachineTargetGroup (jouets + points de grappin, poids dynamiques)
   ├─ Rail_*             SplineContainer + ToyCameraRail (un par pièce)
   └─ Volume_Diorama     Volume global : profondeur de champ Bokeh (mise au point pilotée ici), bloom, vignette

 Ce script :
   • remplit le TargetGroup : chaque jouet (poids donné par ToyPartyManager) + son point de grappin (poids réduit)
     et la zone d'atterrissage devant l'ancre, avec des poids qui montent / descendent en douceur (pas de saut de cadre) ;
   • choisit le rail de la pièce où se trouve le groupe (coupe franche au changement de pièce) ;
   • règle la hauteur de la caméra sur le dernier sol touché (les sauts et doubles sauts sont absorbés) ;
   • allonge l'anticipation pendant les glissades ;
   • bascule sur CM_Emote quand un jouet seul à l'écran lance une emote, et revient au moindre input ;
   • met au point la profondeur de champ sur la distance caméra -> jouets.
*/
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[DefaultExecutionOrder(-50)]   // avant le CinemachineBrain (LateUpdate)
public class ToyCameraManager : MonoBehaviour
{
    public static ToyCameraManager Instance { get; private set; }

    [Header("Références (remplies par le builder)")]
    public Camera outputCamera;
    public CinemachineCamera mainCam;
    public CinemachineCamera emoteCam;
    public CinemachineSplineDolly dolly;
    public CinemachineRotationComposer composer;
    public CinemachineGroupFraming framing;
    public ToyHeightOffset heightOffset;
    public CinemachineTargetGroup group;
    public ToyCameraRail[] rails;
    public Volume volume;

    /// Une caméra par rail (chambre, maison) : changer de couloir de jeu = fondu Cinemachine entre les deux
    /// (la parallaxe change en douceur, pas de coupure).
    [System.Serializable] public class RailCam
    {
        public ToyCameraRail rail; public CinemachineCamera cam; public CinemachineSplineDolly dolly;
        public CinemachineRotationComposer composer; public CinemachineGroupFraming framing; public ToyHeightOffset height;
    }
    public RailCam[] railCams = new RailCam[0];
    [Tooltip("Yaw de l'angle trois-quarts (°), recopié du builder")] public float yawDegrees = 15f;
    CinemachineBrain brain;
    /// Vrai pendant le fondu d'un rail à l'autre (ToyOcclusionFader efface alors aussi les murs traversés).
    public bool Blending => brain && brain.IsBlending;

    [Header("Réglages (source unique : ToyTuning)")]
    public ToyTuning tuning;
    ToyTuning T => tuning ? tuning : ToyTuning.Fallback;
    float playerRadius => T.playerRadius;   float anchorWeight => T.anchorWeight;   float landingWeight => T.landingWeight;
    float landingAhead => T.landingAhead;   float weightSpeed => T.weightSpeed;
    float platformDeadZone => T.platformDeadZone; float riseTime => T.riseTime; float fallTime => T.fallTime; float maxRise => T.maxRise;
    float lookaheadRun => T.lookaheadRun;   float lookaheadSlide => T.lookaheadSlide;

    [Header("Emote")]
    public int emotePriority = 20;

    [Header("Profondeur de champ")]
    [Tooltip("Bokeh en éditeur / PC. Sur WebGL (borne), un flou gaussien moins coûteux est utilisé.")] public bool bokehOnWebGL = false;
    [Tooltip("27/11/2026 : flou gaussien léger (arrière-plan lointain seulement) partout. Décoché = ancien Bokeh f/4,5 (flou fort, premier plan compris)")] public bool flouLeger = true;
    [Tooltip("Le flou commence à cette distance (m) derrière le jouet")] public float flouDebut = 1.5f;
    [Tooltip("Flou maximal à cette distance (m) derrière le jouet")] public float flouFin = 6f;
    public float focusSmoothing = 0.25f;
    public float aperture = 4.5f, focalLength = 50f;   // f/4,5 : ~12 cm nets à 1 m (effet miniature sans flouter le jouet)

    // état
    readonly Dictionary<Transform, float> weights = new Dictionary<Transform, float>();
    readonly Dictionary<Transform, float> wanted = new Dictionary<Transform, float>();
    readonly Dictionary<Proto25DPlayer, Transform> landingPts = new Dictionary<Proto25DPlayer, Transform>();
    readonly Dictionary<Proto25DPlayer, float> playerWeights = new Dictionary<Proto25DPlayer, float>();
    ToyCameraRail currentRail;
    float platformY, platformVel, focus, focusVel;
    DepthOfField dof;

    void Awake()
    {
        Instance = this;
        ToyCameraColliders.EnsureBuilt();
        if (volume && volume.profile) volume.profile.TryGet(out dof);
        if (dof)
        {
            bool gaussian = flouLeger || (Application.platform == RuntimePlatform.WebGLPlayer && !bokehOnWebGL);
            if (gaussian) { dof.gaussianMaxRadius.Override(0.5f); dof.highQualitySampling.Override(true); }
            dof.mode.Override(gaussian ? DepthOfFieldMode.Gaussian : DepthOfFieldMode.Bokeh);
            dof.aperture.Override(aperture); dof.focalLength.Override(focalLength);
        }
    }
    void OnDestroy() { if (Instance == this) Instance = null; }

    // ---------------------------------------------------------------- jus : secousses et coup de zoom (ToyJuice, 04/12/2026)
    [Header("Jus")]
    [Tooltip("Gain global des secousses (0 = aucune)")] public float shakeGain = 1f;
    [Tooltip("Gain global des coups de zoom (0 = aucun)")] public float kickGain = 1f;
    CinemachineImpulseSource impulse; float fovKick, fovKickVel, appliedKick;
    /// Petite secousse de caméra au point donné (amplitude en m, à l'échelle du jouet : 0,003 à 0,01).
    public static void Shake(Vector3 at, float amp)
    {
        var m = Instance; if (!m || m.shakeGain <= 0f) return;
        if (!m.impulse) m.SetupImpulse();
        m.impulse.GenerateImpulseAtPositionWithVelocity(at, Random.insideUnitSphere.normalized * amp * m.shakeGain);
    }
    /// Coup de zoom (degrés de FOV ajoutés, + = on s'élargit), qui revient tout seul en douceur.
    public static void Kick(float degrees) { var m = Instance; if (m) m.fovKick += degrees * m.kickGain; }
    void SetupImpulse()
    {
        impulse = gameObject.GetComponent<CinemachineImpulseSource>();
        if (!impulse) impulse = gameObject.AddComponent<CinemachineImpulseSource>();
        var d = impulse.ImpulseDefinition;
        d.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
        d.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
        d.ImpulseDuration = 0.18f;
        impulse.ImpulseDefinition = d;
        void Listen(CinemachineCamera c) { if (c && !c.GetComponent<CinemachineImpulseListener>()) { var l = c.gameObject.AddComponent<CinemachineImpulseListener>(); l.Gain = 1f; l.UseCameraSpace = true; } }
        Listen(mainCam); Listen(emoteCam);
        if (railCams != null) foreach (var rc in railCams) if (rc != null) Listen(rc.cam);
    }
    void OnEnable() { RenderPipelineManager.beginCameraRendering += BeginCam; RenderPipelineManager.endCameraRendering += EndCam; }
    void OnDisable() { RenderPipelineManager.beginCameraRendering -= BeginCam; RenderPipelineManager.endCameraRendering -= EndCam; }
    void BeginCam(ScriptableRenderContext ctx, Camera c)
    {
        if (c != outputCamera || Mathf.Abs(fovKick) < 0.01f) { appliedKick = 0f; return; }
        appliedKick = fovKick; c.fieldOfView += appliedKick;
    }
    void EndCam(ScriptableRenderContext ctx, Camera c) { if (c == outputCamera && appliedKick != 0f) { c.fieldOfView -= appliedKick; appliedKick = 0f; } }

    void Start()
    {
        var c = GroupCenter(); platformY = AveragePlatform(c.y);
        SelectRail(c, true);
        focus = outputCamera ? Vector3.Distance(outputCamera.transform.position, c) : 1f;
    }

    /// Poids d'un jouet dans le cadrage (ToyPartyManager : 1 = cadré, 0 = ignoré, ex. éliminé ou en versus le leader seul).
    public void SetPlayerWeight(Proto25DPlayer p, float w) { playerWeights[p] = w; }

    /// À appeler après une téléportation (porte, rappel) : la caméra se replace sans glisser à travers le décor.
    public void OnPlayersWarped()
    {
        ToyCameraBlender34.Warped();
        var c = GroupCenter();
        platformY = AveragePlatform(c.y); platformVel = 0;
        SelectRail(c, true);
        if (mainCam) mainCam.PreviousStateIsValid = false;
    }

    void LateUpdate()
    {
        if (!mainCam || !group) return;
        float dt = Time.deltaTime;
        ApplyTuning();
        if (!impulse) SetupImpulse();
        fovKick = Mathf.Clamp(Mathf.SmoothDamp(fovKick, 0f, ref fovKickVel, 0.22f, Mathf.Infinity, Mathf.Max(dt, 1e-4f)), -6f, 8f);
        UpdateTargets(dt);
        Vector3 c = GroupCenter();
        SelectRail(c, false);
        UpdateRailLag(c);
        UpdateHeight(c, dt);
        UpdateLookahead(dt);
        UpdateEmote();
        UpdateFocus(c, dt);
    }

    /// Recopie la configuration dans les composants Cinemachine (à chaque image : on peut régler en Play).
    void ApplyTuning()
    {
        if (!brain && outputCamera) outputCamera.TryGetComponent(out brain);
        if (brain) brain.DefaultBlend.Time = T.defaultBlend;
        if (railCams != null && railCams.Length > 0) foreach (var rc in railCams) ApplyTo(rc.composer, rc.dolly, rc.framing, rc.cam);
        else ApplyTo(composer, dolly, framing, mainCam);
    }
    void ApplyTo(CinemachineRotationComposer cp, CinemachineSplineDolly dl, CinemachineGroupFraming fr, CinemachineCamera cm)
    {
        if (cp)
        {
            var cs = cp.Composition;
            cs.ScreenPosition = T.screenPosition;
            cs.DeadZone = new ScreenComposerSettings.DeadZoneSettings { Enabled = true, Size = T.deadZone };
            cs.HardLimits = new ScreenComposerSettings.HardLimitSettings { Enabled = true, Size = T.hardLimits, Offset = Vector2.zero };
            cp.Composition = cs;
            cp.Damping = T.composerDamping;
            var la = cp.Lookahead; la.Smoothing = T.lookaheadSmoothing; cp.Lookahead = la;   // la durée est pilotée par UpdateLookahead
        }
        if (dl) { var d = dl.Damping; d.Position = T.dollyDamping; dl.Damping = d; }
        if (fr) { fr.FramingSize = T.framingSize; fr.Damping = T.framingDamping; fr.DollyRange = T.dollyRange; fr.FovRange = T.fovRange; }
        if (cm) { var l = cm.Lens; l.FieldOfView = T.lensFov; cm.Lens = l; }
    }

    // ---------------------------------------------------------------- groupe de cibles
    void UpdateTargets(float dt)
    {
        wanted.Clear();
        foreach (var p in Proto25DPlayer.All)
        {
            float w = playerWeights.TryGetValue(p, out var pw) ? pw : 1f;
            if (w <= 0f) continue;
            wanted[p.transform] = w;
            // grappin : l'ancre et la zone d'atterrissage entrent dans le cadre avec un poids réduit
            if (p.IsGrappling && p.Anchor)
            {
                wanted[p.Anchor] = anchorWeight * w;
                if (!landingPts.TryGetValue(p, out var lp) || !lp)
                {
                    lp = new GameObject($"Atterrissage_J{p.playerIndex + 1}").transform; lp.SetParent(transform, false);
                    landingPts[p] = lp;
                }
                lp.position = new Vector3(0, p.GroundY, 0) + Vector3.ProjectOnPlane(p.Anchor.position + p.right * p.Facing * landingAhead, Vector3.up);
                wanted[lp] = landingWeight * w;
            }
        }
        // les poids glissent vers leur cible ; une cible à 0 est retirée du groupe
        foreach (var t in wanted.Keys) if (!weights.ContainsKey(t)) weights[t] = 0f;
        var keys = new List<Transform>(weights.Keys);
        foreach (var t in keys)
        {
            float target = t && wanted.TryGetValue(t, out var w) ? w : 0f;
            float cur = Mathf.MoveTowards(weights[t], target, weightSpeed * dt);
            if (!t || (cur <= 0.001f && target <= 0f)) weights.Remove(t); else weights[t] = cur;
        }
        var list = group.Targets; list.Clear();
        foreach (var kv in weights)
            list.Add(new CinemachineTargetGroup.Target { Object = kv.Key, Weight = kv.Value, Radius = kv.Key.GetComponent<Proto25DPlayer>() ? playerRadius : 0.05f });
    }

    Vector3 GroupCenter()
    {
        Vector3 s = Vector3.zero; float tw = 0;
        foreach (var p in Proto25DPlayer.All)
        {
            float w = playerWeights.TryGetValue(p, out var pw) ? pw : 1f;
            if (w <= 0) continue; s += p.transform.position * w; tw += w;
        }
        return tw > 0 ? s / tw : (group ? group.transform.position : transform.position);
    }

    float AveragePlatform(float fallback)
    {
        float s = 0, tw = 0;
        foreach (var p in Proto25DPlayer.All)
        {
            float w = playerWeights.TryGetValue(p, out var pw) ? pw : 1f;
            if (w <= 0) continue;
            // au grappin, la plateforme visée compte à moitié : la caméra prépare l'arrivée en hauteur
            float y = p.IsGrappling && p.Anchor ? Mathf.Lerp(p.GroundY, p.Anchor.position.y - 0.35f, 0.5f) : p.GroundY;
            s += y * w; tw += w;
        }
        return tw > 0 ? s / tw : fallback;
    }

    // ---------------------------------------------------------------- rail de la pièce
    void SelectRail(Vector3 c, bool force)
    {
        if (rails == null || rails.Length == 0) return;
        ToyCameraRail best = null; float bs = float.MaxValue;
        foreach (var r in rails) { if (!r) continue; float s = r.Match(c); if (s < bs) { bs = s; best = r; } }
        if (!best || (best == currentRail && !force)) return;
        bool changed = best != currentRail;
        currentRail = best;
        if (railCams != null && railCams.Length > 0)
        {
            // le rail actif prend la main ; le Brain fait le fondu (EaseInOut) depuis l'autre caméra
            foreach (var rc in railCams)
            {
                bool on = rc.rail == best;
                if (rc.cam) rc.cam.Priority.Value = on ? 10 : 5;
                if (on) { mainCam = rc.cam; dolly = rc.dolly; composer = rc.composer; framing = rc.framing; heightOffset = rc.height; }
            }
            if (force && mainCam) mainCam.PreviousStateIsValid = false;
            return;
        }
        if (!dolly) return;
        dolly.Spline = best.Container;
        if (changed && mainCam) mainCam.PreviousStateIsValid = false;     // coupe franche (changement de pièce)
    }

    System.Collections.Generic.IEnumerable<(ToyCameraRail rail, CinemachineSplineDolly dolly, ToyHeightOffset height, CinemachineRotationComposer comp)> Cams()
    {
        if (railCams != null && railCams.Length > 0) { foreach (var rc in railCams) yield return (rc.rail, rc.dolly, rc.height, rc.composer); }
        else yield return (currentRail, dolly, heightOffset, composer);
    }

    /// Angle trois-quarts : la caméra se tient un peu EN ARRIÈRE du point du rail le plus proche du groupe,
    /// sans jamais sortir du rail (sinon, en bout de pièce, elle passerait derrière le mur).
    void UpdateRailLag(Vector3 c)
    {
        foreach (var (rail, dl, _, _) in Cams())
        {
            if (!rail || !dl || !(dl.AutomaticDolly.Method is SplineAutoDolly.NearestPointToTarget np)) continue;
            var spline = rail.Container.Spline;
            Vector3 local = rail.transform.InverseTransformPoint(c);
            UnityEngine.Splines.SplineUtility.GetNearestPoint(spline, (Unity.Mathematics.float3)local, out _, out float t, 4, 2);
            float lag = rail.meanDistance * Mathf.Sin(Mathf.Abs(yawDegrees) * Mathf.Deg2Rad);
            np.PositionOffset = -Mathf.Min(lag, t * spline.GetLength());
        }
    }

    // ---------------------------------------------------------------- hauteur : plateformes, pas sauts
    void UpdateHeight(Vector3 c, float dt)
    {
        float wantY = AveragePlatform(c.y);
        if (Mathf.Abs(wantY - platformY) > platformDeadZone)
            platformY = Mathf.SmoothDamp(platformY, wantY, ref platformVel, wantY > platformY ? riseTime : fallTime, Mathf.Infinity, dt);
        else platformVel = 0f;
        foreach (var (rail, _, h, _) in Cams())
        {
            if (!rail || !h) continue;
            float floor = rail.FloorAt(Vector3.Dot(c, rail.right));
            h.offset = Mathf.Clamp(platformY - floor, -0.2f, maxRise);
        }
    }

    // ---------------------------------------------------------------- anticipation : glissade = on dévoile plus loin
    void UpdateLookahead(float dt)
    {
        bool slide = false;
        foreach (var p in Proto25DPlayer.All) if (p.IsSliding) { slide = true; break; }
        foreach (var (_, _, _, cp) in Cams())
        {
            if (!cp) continue;
            var la = cp.Lookahead;
            la.Time = Mathf.MoveTowards(la.Time, slide ? lookaheadSlide : lookaheadRun, dt * (slide ? 1.5f : 0.6f));
            cp.Lookahead = la;
        }
    }

    // ---------------------------------------------------------------- emote : caméra enfant prioritaire
    void UpdateEmote()
    {
        if (!emoteCam) return;
        Proto25DPlayer who = null; int active = 0;
        foreach (var p in Proto25DPlayer.All)
        {
            float w = playerWeights.TryGetValue(p, out var pw) ? pw : 1f;
            if (w <= 0) continue; active++;
            if (p.IsEmoting) who = p;
        }
        // en multi, on ne zoome pas sur un seul jouet (les autres sortiraient du cadre)
        bool on = who != null && active == 1;
        if (on && emoteCam.Follow != who.transform) { emoteCam.Follow = who.transform; emoteCam.LookAt = who.transform; }
        emoteCam.Priority.Value = on ? emotePriority : 0;
    }

    // ---------------------------------------------------------------- profondeur de champ
    void UpdateFocus(Vector3 c, float dt)
    {
        if (!dof || !outputCamera) return;
        float d = Vector3.Distance(outputCamera.transform.position, c + Vector3.up * 0.07f);
        focus = Mathf.SmoothDamp(focus, d, ref focusVel, focusSmoothing, Mathf.Infinity, dt);
        if (dof.mode.value == DepthOfFieldMode.Bokeh) dof.focusDistance.Override(focus);
        else { dof.gaussianStart.Override(focus + flouDebut); dof.gaussianEnd.Override(focus + flouFin); }
    }

    /// Vrai si le point est dans le cadre de la caméra de sortie (marge en fraction d'écran).
    public bool IsOnScreen(Vector3 world, float margin = 0f)
    {
        if (!outputCamera) return true;
        var v = outputCamera.WorldToViewportPoint(world);
        return v.z > 0 && v.x > -margin && v.x < 1 + margin && v.y > -margin && v.y < 1 + margin;
    }
}
