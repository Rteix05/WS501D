/*
 ToyCameraBlender34 — caméra 3/4 fixe reprise de la vue Blender + poursuite façon SpeedRunners (10/12/2026).

 Vue : la vue 3D laissée dans blender/derniereversionrafael.blend (« User Perspective », objectif 50 mm), relevée par MCP :
   position (4,0294 ; -0,1867 ; 1,0495), visée sur le couloir de jeu en (5,04 ; 0,38 ; 0,89), rotation (82,16° ; 0° ; -60,72°).
   Conversion Blender (Z haut, main droite) -> Unity (Y haut, main gauche) du projet : Unity = (-x, z, -y)
   (vérifiée sur MECA_G1_Grappin_AvionRouge : Blender (4,25 ; 0,38 ; 1,25) = Unity (-4,25 ; 1,25 ; -0,38)).
   -> décalage caméra - point visé = (1,0106 ; 0,1595 ; 0,5667), rotation Unity (7,84° ; 240,72° ; 0°),
      champ vertical 44,1° en 16:9 (même champ horizontal que la vue Blender, 71,5°).

 Suivi : la caméra garde cette orientation fixe et glisse en diagonale (SmoothDamp) derrière le jouet suivi, avec un
 léger look-ahead dans le sens de la course. Les jouets restent sur leur couloir 2D (axe de profondeur verrouillé).

 Poursuite (multi J1/J2, OUT!) : la caméra suit le jouet le plus avancé sur l'axe de progression, recule un peu (zoom)
 selon l'écart entre les jouets, avec auto-scroll optionnel en OUT!. L'élimination hors cadre est faite par
 ToyPartyManager (WorldToViewportPoint sur cette même caméra, marge screenMargin) : PV + fil de remontage en solo/coop,
 OUT! en versus — rien n'est dupliqué ici.

 Actif = le CinemachineBrain est coupé (la caméra diorama Cinemachine reprend la main si on décoche « actif »).
*/
using Unity.Cinemachine;
using UnityEngine;

[DefaultExecutionOrder(200)]          // après les jouets, le gestionnaire de partie et ToyCameraManager
public class ToyCameraBlender34 : MonoBehaviour
{
    [Tooltip("Coché : vue 3/4 Blender + poursuite. Décoché : caméra diorama Cinemachine d'avant")] public bool actif = true;

    [Header("Vue 3/4 (relevée dans Blender, convertie en Unity)")]
    [Tooltip("Position de la caméra par rapport au point visé (m, repère Unity)")] public Vector3 positionOffset = new Vector3(1.0106f, 0.1595f, 0.5667f);
    [Tooltip("Rotation fixe de la caméra (°, repère Unity)")] public Vector3 rotationEuler = new Vector3(7.840f, 240.720f, 0f);
    [Tooltip("Champ de vision vertical (°)")] public float fieldOfView = 44.1f;
    [Tooltip("Hauteur du point visé au-dessus des pieds du jouet (m)")] public float pivotHeight = 0.12f;
    public float nearClip = 0.02f;

    [Header("Suivi")]
    [Tooltip("Lissage le long du couloir et en profondeur (s)")] public float smoothTime = 0.22f;
    [Tooltip("Lissage vertical (s) : la caméra suit le dernier sol touché, les sauts sont absorbés")] public float verticalSmoothTime = 0.45f;
    [Tooltip("Anticipation devant le jouet, dans le sens de la course (m)")] public float lookAhead = 0.22f;
    [Tooltip("Vitesse (m/s) à laquelle l'anticipation est complète")] public float lookAheadFullSpeed = 0.9f;
    [Tooltip("Lissage de l'anticipation (s)")] public float lookAheadSmooth = 0.35f;
    [Tooltip("Au-delà de cette distance (m), la caméra se replace d'un coup (téléportation, reprise)")] public float snapDistance = 3f;

    [Header("Poursuite (multi / OUT!)")]
    [Tooltip("Recul (× décalage) quand les jouets sont groupés")] public float reculMin = 1f;
    [Tooltip("Recul (× décalage) quand l'écart atteint « écart pour recul max »")] public float reculMax = 1.45f;
    [Tooltip("Écart (m, le long du couloir) entre le premier et le dernier jouet pour le recul max")] public float ecartReculMax = 1.2f;
    [Tooltip("OUT! : la caméra avance d'elle-même à cette vitesse minimale (m/s ; 0 = pas d'auto-scroll)")] public float autoScroll = 0f;
    [Tooltip("OUT! : la caméra ne revient jamais en arrière")] public bool pasDeRetourEnArriere = true;

    [Header("Collision")]
    [Tooltip("Décoché (défaut) : la caméra garde son recul et les murs qui cachent les jouets s'effacent (trame). Coché : la caméra reste dans la pièce (glisse le long du couloir, puis se rapproche)")] public bool collisionMurs = false;
    public float rayonCollision = 0.06f;
    [Tooltip("Distance minimale caméra -> point visé (m)")] public float distanceMini = 0.35f;
    readonly RaycastHit[] wallHits = new RaycastHit[16];

    Camera cam; CinemachineBrain brain;
    Vector3 vel; float yVel, lookVel, look, groundY, recul = 1f, reculVel, anchorAlong; bool init;
    Proto25DPlayer followed;

    float WallDistance(Vector3 from, Vector3 to, out Vector3 dir, out float len)
    {
        Vector3 d = to - from; len = d.magnitude; dir = d / Mathf.Max(1e-4f, len);
        int n = Physics.SphereCastNonAlloc(from, rayonCollision, dir, wallHits, len, ToyCameraColliders.SceneMask, QueryTriggerInteraction.Ignore);
        float best = len;
        for (int i = 0; i < n; i++) if (wallHits[i].collider && ToyCameraColliders.IsWall(wallHits[i].collider) && wallHits[i].distance > 0f) best = Mathf.Min(best, wallHits[i].distance);
        return best;
    }

    static ToyCameraBlender34 instance;
    /// Jouets téléportés (nouvelle manche, rappel, porte) : la caméra se replace d'un coup, l'avance OUT! repart du jouet.
    public static void Warped() { if (instance) instance.init = false; }
    void OnEnable() { init = false; instance = this; }
    void OnDisable() { if (brain) brain.enabled = true; ToyOcclusionFader.WallsRequested = false; }

    void LateUpdate()
    {
        if (!cam) { var cm = ToyCameraManager.Instance; cam = cm && cm.outputCamera ? cm.outputCamera : Camera.main; if (cam) brain = cam.GetComponent<CinemachineBrain>(); }
        if (!cam) return;
        if (brain) brain.enabled = !actif;
        ToyOcclusionFader.WallsRequested = actif && !collisionMurs;
        if (!actif) { init = false; return; }

        var party = ToyPartyManager.Instance;
        bool versus = party && party.mode == ToyPartyManager.Mode.OutVersus;
        // jouets en jeu (ni OUT!, ni K.O., ni ramenés par le fil)
        Proto25DPlayer leader = null, last = null; float lead = float.MinValue, tail = float.MaxValue;
        foreach (var p in Proto25DPlayer.All)
        {
            if (party && !party.InPlay(p)) continue;
            float a = Vector3.Dot(p.transform.position, p.right);
            if (a > lead) { lead = a; leader = p; }
            if (a < tail) { tail = a; last = p; }
        }
        if (!leader) { if (followed) leader = followed; else return; }
        followed = leader;
        Vector3 R = leader.right, D = leader.depth;
        Vector3 lp = leader.transform.position;

        // point visé : le jouet de tête (axe de progression), sur son couloir, à la hauteur de son dernier sol
        float along = Vector3.Dot(lp, R);
        if (versus)
        {
            if (!init || along < anchorAlong - snapDistance) anchorAlong = along;   // nouvelle manche / téléportation : on repart du jouet
            float minAlong = pasDeRetourEnArriere ? anchorAlong : float.MinValue;
            anchorAlong = Mathf.Max(minAlong + autoScroll * Time.deltaTime, along);
            along = anchorAlong;
        }
        float vx = Vector3.Dot(leader.Velocity, R);
        float wantLook = lookAhead * Mathf.Clamp(vx / Mathf.Max(0.01f, lookAheadFullSpeed), -1f, 1f);
        look = Mathf.SmoothDamp(look, wantLook, ref lookVel, lookAheadSmooth);

        float spread = leader && last && leader != last ? lead - tail : 0f;
        float wantRecul = Mathf.Lerp(reculMin, reculMax, Mathf.Clamp01(spread / Mathf.Max(0.01f, ecartReculMax)));
        recul = Mathf.SmoothDamp(recul, wantRecul, ref reculVel, 0.5f);

        float wantGround = leader.IsGrounded ? lp.y : Mathf.Min(leader.GroundY, lp.y);   // en l'air : on ne monte pas avec le saut
        Vector3 pivot = R * (along + look) + D * Vector3.Dot(lp, D) + Vector3.up * (wantGround + pivotHeight);
        Vector3 want = pivot + positionOffset * recul;
        // collision avec les murs : contre un mur de bout de pièce, la caméra glisse le long du couloir (elle garde son
        // recul, le jouet est décentré) ; si ça ne suffit pas (cloison de face), elle se rapproche du jouet.
        if (collisionMurs)
        {
            for (int it = 0; it < 4; it++)
            {
                want = pivot + positionOffset * recul;
                float best = WallDistance(pivot, want, out Vector3 dir, out float len);
                if (best >= len) break;
                float k = Vector3.Dot(dir, R);
                if (Mathf.Abs(k) < 0.2f || it == 3) { want = pivot + dir * Mathf.Max(distanceMini, best - rayonCollision); break; }
                pivot += R * (-Mathf.Sign(k)) * ((len - best) * Mathf.Abs(k) + rayonCollision);
            }
        }

        if (!init || (cam.transform.position - want).sqrMagnitude > snapDistance * snapDistance)
        { cam.transform.position = want; groundY = want.y; vel = Vector3.zero; yVel = 0f; init = true; }
        else
        {
            Vector3 cur = cam.transform.position;
            Vector3 flat = Vector3.SmoothDamp(new Vector3(cur.x, 0f, cur.z), new Vector3(want.x, 0f, want.z), ref vel, smoothTime);
            groundY = Mathf.SmoothDamp(cur.y, want.y, ref yVel, verticalSmoothTime);
            cam.transform.position = new Vector3(flat.x, groundY, flat.z);
        }
        cam.transform.rotation = Quaternion.Euler(rotationEuler);
        cam.fieldOfView = fieldOfView;
        cam.nearClipPlane = nearClip;
    }
}
