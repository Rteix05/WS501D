using UnityEngine;

/*
 Un coureur façon SpeedRunners (voir GAMEPLAY.md) :
 - course au joystick, accélération progressive ;
 - B1 : saut (+ saut contre les murs) ;
 - B2 maintenu : grappin vers le haut-avant, ne s'accroche qu'aux plafonds dentelés, on balance puis on lâche ;
 - joystick bas : glissade (passe sous les murs, fait tomber l'adversaire, accélère en descente) ;
 - B3 : utilise l'objet tenu, sinon boost (jauge remplie par les losanges bleus).
 La borne autorise 3 boutons maximum : d'où B3 partagé entre objet et boost.
*/
public enum OutItem { None, Crates, GoldHook, Shield }

public class OutPlayer : MonoBehaviour
{
    // Réglages (à ajuster en playtest)
    const float RunMax = 11f, BoostMax = 16f;
    const float GroundAccel = 40f, AirAccel = 22f, GroundBrake = 45f, OverspeedDecay = 6f;
    const float SlideDecel = 5f, SlideMinSpeed = 2.5f;
    // carte agrandie (échelle 0,25 u/px) : saut ≈ 5,6 u de haut (v²/2g avec g = 39,2), pour garder les mêmes passages
    const float JumpSpeed = 21f, WallJumpX = 12.5f, WallSlideMax = 5f;
    // balancement plus fort que la v1 : comme dans SpeedRunners, on remonte presque à l'horizontale avant de lâcher
    const float GrappleLength = 32f, SwingForce = 30f;   // carte V5 : plafonds plus hauts (couloirs de 28 à 32 u)
    const float SuperSpeed = 14.5f;    // au-delà : « SUPER VITESSE ! » + traits de vitesse
    const float BigAirTime = 1.6f;     // temps en l'air (sans grappin) pour un « GROS SAUT ! »
    const float BoostDrain = .4f;
    const float Coyote = .1f, JumpBuffer = .12f;
    const float AirJumpSpeed = 18f;    // double saut : un peu moins haut que le saut normal (~4,1 u)
    static readonly Vector2 StandSize = new(.8f, 1.4f), SlideSize = new(.8f, .7f);

    public int Index;            // 0 à 3 (couleur, carte du HUD)
    public int Num => Index + 1;
    public OutController Ctrl;   // borne / clavier / téléphone
    public Color Color;
    public bool Alive = true;
    public bool Frozen = true;   // pendant le compte à rebours
    public float Boost = .5f;    // 0 → 1 (4 crans)
    public OutItem Item;
    public float MaxX;           // distance parcourue dans la manche (mesurée le long du circuit par OutGame)
    public float Progress;       // avancée « déroulée » sur le circuit (tours compris)
    public int ItemsUsed;
    // stats du bilan de fin de match (comme « 2x Tackle, 1x Big Air, 48x Super Speed » dans SpeedRunners)
    public int Tackles, BigAirs, SuperSpeeds;
    public bool Sliding { get; private set; }
    public int AirJumps { get; private set; }   // double saut : 1 saut en l'air, rendu au sol ou au grappin
    public bool Grappling => joint != null && joint.enabled;
    public bool Shielded => shieldTimer > 0;
    public bool Boosting { get; private set; }
    public float Facing { get; private set; } = 1;

    public System.Func<OutPlayer, OutPlayer> FindTargetAhead;   // fourni par OutGame (grappin doré)

    Rigidbody2D rb;
    BoxCollider2D col;
    DistanceJoint2D joint;
    LineRenderer rope;
    public OutSkinId Skin;
    Transform visual, head, legL, legR, armL, armR;
    SpriteRenderer bubble;
    TrailRenderer trail;
    readonly ContactPoint2D[] contacts = new ContactPoint2D[16];
    readonly RaycastHit2D[] wallHits = new RaycastHit2D[8];
    bool grounded; Vector2 groundNormal = Vector2.up; float wallNormalX;
    float lastGrounded = -1, lastJumpPress = -1, noSnapUntil, stunTimer, shieldTimer, runPhase, lastWhoosh = -9;
    float squash = 1;
    // roulade à l'atterrissage, vrille en lâchant le grappin
    const float RollDuration = .38f, FlipDuration = .45f;
    float rollTimer, flipTimer;
    float airTime, lastSuperPop = -9f;
    bool superSpeed;
    Transform marker;                  // losange à la couleur du joueur au-dessus de la tête
    TrailRenderer[] speedLines;        // traits de vitesse en super vitesse
    Vector2 airVel;   // vitesse juste avant le contact (pour savoir si l'atterrissage est violent)

    // ---------- Création ----------
    public static OutPlayer Create(int index, OutController ctrl, Vector2 pos, OutSkinId skin)
    {
        var go = new GameObject("Joueur " + (index + 1));
        go.transform.position = pos;
        var p = go.AddComponent<OutPlayer>();
        p.Index = index;
        p.Ctrl = ctrl;
        p.Skin = skin;
        p.Color = OutArt.PlayerColors[index];
        p.Build();
        return p;
    }

    void Build()
    {
        rb = gameObject.AddComponent<Rigidbody2D>();
        rb.gravityScale = 4f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.sharedMaterial = new PhysicsMaterial2D("SansFriction") { friction = 0f, bounciness = 0f };
        col = gameObject.AddComponent<BoxCollider2D>();
        SetSize(StandSize);

        // Personnage : le skin choisi (OutSkins), avec un foulard et une écharpe à la couleur du joueur
        visual = new GameObject("Visuel").transform;
        visual.SetParent(transform, false);
        int o = 10 + Index * 8;
        var rig = OutSkins.Build(Skin, visual, Color, o + 1);
        legL = rig.legL; legR = rig.legR; armL = rig.armL; armR = rig.armR; head = rig.head;

        var scarf = new GameObject("Écharpe"); scarf.transform.SetParent(visual, false); scarf.transform.localPosition = new Vector2(-.15f, 1.05f);
        trail = scarf.AddComponent<TrailRenderer>();
        trail.sharedMaterial = OutArt.SpriteMaterial;
        trail.time = .25f; trail.minVertexDistance = .1f;
        trail.widthCurve = new AnimationCurve(new Keyframe(0, .35f), new Keyframe(1, 0));
        trail.startColor = Color; trail.endColor = new Color(Color.r, Color.g, Color.b, 0);
        trail.sortingOrder = o;

        bubble = OutArt.SpriteObj("Bouclier", transform, OutArt.Circle, new Vector2(0, .75f), 2.2f, new Color(OutArt.Blue.r, OutArt.Blue.g, OutArt.Blue.b, .3f), o + 6);
        bubble.enabled = false;

        // repère du joueur, comme la flèche de couleur de SpeedRunners (ne tourne pas avec le corps)
        marker = new GameObject("Repère").transform;
        marker.SetParent(transform, false);
        marker.localPosition = new Vector2(0, 2.15f);
        var mk = OutArt.SpriteObj("contour", marker, OutArt.Diamond, Vector2.zero, .55f, OutArt.Black, o + 7);
        mk.transform.localScale = new Vector3(.42f, .55f, 1);
        var mf = OutArt.SpriteObj("couleur", marker, OutArt.Diamond, Vector2.zero, .38f, Color, o + 7);
        mf.transform.localScale = new Vector3(.28f, .38f, 1);
        mf.transform.localPosition = new Vector3(0, 0, -.01f);

        // traits de vitesse (3 fines traînées blanches) pour la super vitesse
        speedLines = new TrailRenderer[3];
        for (int i = 0; i < 3; i++) {
            var lt = new GameObject("Trait de vitesse").AddComponent<TrailRenderer>();
            lt.transform.SetParent(transform, false);
            lt.transform.localPosition = new Vector2(0, .35f + i * .4f);
            lt.sharedMaterial = OutArt.SpriteMaterial;
            lt.time = .3f; lt.minVertexDistance = .15f;
            lt.widthCurve = new AnimationCurve(new Keyframe(0, .07f), new Keyframe(1, 0));
            lt.startColor = OutArt.White; lt.endColor = new Color(1, 1, 1, 0);
            lt.sortingOrder = o - 1; lt.emitting = false;
            speedLines[i] = lt;
        }

        rope = new GameObject("Corde").AddComponent<LineRenderer>();
        rope.transform.SetParent(transform, false);
        rope.sharedMaterial = OutArt.SpriteMaterial;
        rope.startWidth = rope.endWidth = .09f;
        rope.startColor = rope.endColor = OutArt.Black;
        rope.positionCount = 2; rope.sortingOrder = o; rope.enabled = false;
    }

    void SetSize(Vector2 s) { col.size = s; col.offset = new Vector2(0, s.y / 2f); }

    // ---------- Boucle ----------
    void Update()
    {
        if (!Alive) return;
        if (!Frozen && stunTimer <= 0 && Ctrl.Down(1)) lastJumpPress = Time.time;
        if (!Frozen && stunTimer <= 0) {
            if (Ctrl.Down(2)) TryGrapple();
            if (Ctrl.Up(2)) Release(true);
            if (Ctrl.Down(3) && Item != OutItem.None) UseItem();
            if (Ctrl.Up(1) && rb.linearVelocity.y > 0 && !Grappling)   // saut à hauteur variable
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * .5f);
        }
        UpdateVisual();
    }

    void FixedUpdate()
    {
        if (!Alive) return;
        float dt = Time.fixedDeltaTime;
        ReadContacts();
        if (grounded) { lastGrounded = Time.time; AirJumps = 1; }
        if (Grappling) AirJumps = 1;
        shieldTimer -= dt;
        bubble.enabled = Shielded;

        Vector2 v = rb.linearVelocity;
        if (Frozen) { rb.linearVelocity = new Vector2(0, v.y); return; }

        float x = 0; bool down = false, boostHeld = false;
        if (stunTimer > 0) stunTimer -= dt;
        else {
            x = Ctrl.X;
            down = Ctrl.Y < -.5f;
            boostHeld = Ctrl.Button(3) && Item == OutItem.None;
        }
        if (Mathf.Abs(x) > .3f) Facing = Mathf.Sign(x);

        // Boost
        Boosting = boostHeld && Boost > 0;
        if (Boosting) {
            Boost = Mathf.Max(0, Boost - BoostDrain * dt);
            if (Time.time - lastWhoosh > 1.5f && Mathf.Abs(v.x) > RunMax * .8f) {
                lastWhoosh = Time.time;
                OutFx.Pop("WHOOSH!", transform.position + new Vector3(-2f * Facing, 1.6f), Color, 2f);
            }
        }
        float max = Boosting ? BoostMax : RunMax;
        float accelMul = Boosting ? 1.5f : 1f;

        // Glissade
        bool wantSlide = down && grounded && Mathf.Abs(v.x) > SlideMinSpeed;
        if (wantSlide && !Sliding) { Sliding = true; SetSize(SlideSize); }
        else if (Sliding && (!down || Mathf.Abs(v.x) < 1f) && HasHeadroom()) { Sliding = false; SetSize(StandSize); }

        if (Grappling) {
            // Balancement : on pousse dans le sens de la corde (tangente)
            Vector2 toAnchor = (joint.connectedAnchor - (Vector2)transform.position).normalized;
            Vector2 tangent = new Vector2(toAnchor.y, -toAnchor.x);            // vers la droite quand on est sous l'ancre
            float push = (Mathf.Abs(x) > .1f ? x : Facing * .4f) * SwingForce * (Boosting ? 1.6f : 1f);
            rb.AddForce(tangent * push * rb.mass);
            // l'ancre est sortie de l'écran par la gauche ou on est passé au-dessus : on lâche
            if (toAnchor.y < -.2f) Release(true);
        }
        else if (grounded && Time.time > noSnapUntil) {
            // Au sol : vitesse projetée sur la pente (la gravité accélère naturellement en descente)
            Vector2 t = new Vector2(groundNormal.y, -groundNormal.x);
            float s = Vector2.Dot(v, t);
            if (Sliding) {
                bool downhill = Mathf.Abs(t.y) > .05f && Mathf.Sign(-t.y) == Mathf.Sign(s);
                if (!downhill) s = Mathf.MoveTowards(s, 0, SlideDecel * dt);
                else s += Mathf.Sign(s) * 6f * dt;   // bonus en descente
                // sous un mur on ne peut pas se relever : on garde assez de vitesse pour ressortir
                if (!HasHeadroom()) s = (Mathf.Abs(s) > .1f ? Mathf.Sign(s) : Facing) * Mathf.Max(Mathf.Abs(s), 3f);
            }
            else if (Mathf.Abs(x) > .1f) {
                float target = x * max;
                if (Mathf.Abs(s) > max && Mathf.Sign(s) == Mathf.Sign(x)) s = Mathf.MoveTowards(s, target, OverspeedDecay * dt);
                else s = Mathf.MoveTowards(s, target, (Mathf.Sign(s) != Mathf.Sign(x) ? GroundBrake : GroundAccel * accelMul) * dt);
            }
            else s = Mathf.MoveTowards(s, 0, GroundBrake * dt);
            v = t * s;
            rb.linearVelocity = v;
        }
        else {
            // En l'air
            if (Mathf.Abs(x) > .1f) {
                float target = x * max;
                if (!(Mathf.Abs(v.x) > max && Mathf.Sign(v.x) == Mathf.Sign(x)))
                    v.x = Mathf.MoveTowards(v.x, target, AirAccel * accelMul * dt);
            }
            // Glissement contre un mur
            if (wallNormalX != 0 && Mathf.Sign(x) == -wallNormalX && v.y < -WallSlideMax) v.y = -WallSlideMax;
            rb.linearVelocity = v;
        }

        // Saut (tampon + coyote time), saut contre les murs
        if (Time.time - lastJumpPress < JumpBuffer && !Grappling) {
            if (Time.time - lastGrounded < Coyote) {
                if (Sliding && HasHeadroom()) { Sliding = false; SetSize(StandSize); }
                if (!Sliding) Jump(new Vector2(rb.linearVelocity.x, JumpSpeed));
            }
            else if (wallNormalX != 0) {
                Facing = wallNormalX;
                Jump(new Vector2(wallNormalX * WallJumpX, JumpSpeed * .95f));
                OutFx.Burst(transform.position + new Vector3(-wallNormalX * .4f, .7f), OutArt.White, 4);
            }
            else if (AirJumps > 0) {
                // double saut : on garde l'élan, on peut changer de sens en tenant l'autre direction
                AirJumps--;
                float vx = rb.linearVelocity.x;
                if (Mathf.Abs(x) > .3f && Mathf.Sign(x) != Mathf.Sign(vx)) vx = x * RunMax * .6f;
                Jump(new Vector2(vx, AirJumpSpeed));
                flipTimer = FlipDuration;   // petite vrille
                OutFx.Burst(transform.position, Color, 6);
            }
        }
        airVel = rb.linearVelocity;   // avant le pas de physique : sert à détecter un atterrissage violent
    }

    void Jump(Vector2 v)
    {
        rb.linearVelocity = v;
        lastJumpPress = -1; lastGrounded = -1;
        noSnapUntil = Time.time + .12f;
        squash = 1.35f;
        OutFx.Burst(transform.position, OutArt.White, 4);
    }

    void ReadContacts()
    {
        bool wasGrounded = grounded;
        grounded = false; wallNormalX = 0; groundNormal = Vector2.up;
        int n = rb.GetContacts(contacts);
        for (int i = 0; i < n; i++) {
            var nrm = contacts[i].normal;
            if (nrm.y > .6f) { grounded = true; groundNormal = nrm; }
            else if (Mathf.Abs(nrm.x) > .7f) wallNormalX = Mathf.Sign(nrm.x);
        }
        // Saut contre les murs plus tolérant : un mur à moins de 0,25 u compte aussi (pas besoin d'être collé)
        if (!grounded && wallNormalX == 0) {
            foreach (float side in new[] { -1f, 1f }) {
                int n2 = rb.Cast(new Vector2(side, 0), wallHits, .25f);
                for (int i = 0; i < n2; i++)
                    if (!wallHits[i].collider.isTrigger && Mathf.Abs(wallHits[i].normal.x) > .7f
                        && wallHits[i].collider.GetComponentInParent<OutPlayer>() == null) { wallNormalX = -side; break; }
                if (wallNormalX != 0) break;
            }
        }
        if (grounded && !wasGrounded && airTime > BigAirTime) {
            BigAirs++;
            OutFx.Pop("GROS SAUT !", transform.position + Vector3.up * 2.6f, OutArt.Yellow, 1.3f);
        }
        if (grounded && !wasGrounded) {
            // atterrissage rapide en pleine course : roulade (on garde l'élan), sinon simple écrasement
            if (airVel.y < -24f && Mathf.Abs(airVel.x) > 6f && !Sliding && !Stunned) {   // chute plus haute qu'un saut
                rollTimer = RollDuration;
                OutFx.Burst(transform.position, OutArt.White, 6);
            }
            else squash = .7f;
        }
    }

    bool HasHeadroom()
    {
        var hits = Physics2D.OverlapBoxAll((Vector2)transform.position + new Vector2(0, StandSize.y / 2f + .05f), StandSize - new Vector2(.1f, .15f), 0);
        foreach (var h in hits) if (h != col && !h.isTrigger && h.GetComponentInParent<OutPlayer>() == null) return false;
        return true;
    }

    // ---------- Grappin ----------
    void TryGrapple()
    {
        if (Grappling) return;
        Vector2 from = (Vector2)transform.position + Vector2.up * .9f;
        float[] angles = { 60, 52, 68, 45, 75 };   // tir en diagonale vers l'avant, avec un peu d'aide à la visée
        foreach (float a in angles) {
            Vector2 dir = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad) * Facing, Mathf.Sin(a * Mathf.Deg2Rad));
            var hit = FirstSolid(from, dir);
            // seulement un plafond (surface tournée vers le bas), comme dans SpeedRunners
            if (hit.collider != null && hit.collider.GetComponent<GrappleSurface>() != null && hit.normal.y < -.3f) { Attach(hit.point); return; }
        }
        // Raté : la corde part dans le vide un court instant
        Vector2 miss = from + new Vector2(.5f * Facing, .866f) * GrappleLength * .6f;
        OutFx.Line(from, miss, OutArt.Black, .12f);
    }

    RaycastHit2D FirstSolid(Vector2 from, Vector2 dir)
    {
        var hits = Physics2D.RaycastAll(from, dir, GrappleLength);
        foreach (var h in hits) {
            if (h.collider.isTrigger || h.collider.GetComponentInParent<OutPlayer>() != null) continue;
            return h;
        }
        return default;
    }

    void Attach(Vector2 point)
    {
        if (joint == null) joint = gameObject.AddComponent<DistanceJoint2D>();
        joint.enabled = true;
        joint.autoConfigureConnectedAnchor = false;
        joint.autoConfigureDistance = false;
        joint.connectedBody = null;
        joint.anchor = new Vector2(0, .9f);
        joint.connectedAnchor = point;
        joint.distance = Vector2.Distance((Vector2)transform.position + joint.anchor, point);
        joint.maxDistanceOnly = true;
        joint.enableCollision = true;
        rope.enabled = true;
        if (Sliding && HasHeadroom()) { Sliding = false; SetSize(StandSize); }
        OutFx.Pop("CLAC!", point + new Vector2(1.2f * Facing, -.6f), OutArt.White, 1.4f);
    }

    public void Release(bool withBoost)
    {
        if (!Grappling) return;
        joint.enabled = false;
        rope.enabled = false;
        // Lâcher en remontant vers l'avant donne un petit élan (le timing compte, comme dans SpeedRunners)
        var v = rb.linearVelocity;
        if (withBoost && v.y > 0 && Mathf.Sign(v.x) == Facing) {
            rb.linearVelocity = new Vector2(v.x * 1.08f, v.y + 2f);
            if (v.magnitude > 8f) flipTimer = FlipDuration;   // bel élan : vrille
        }
        noSnapUntil = Time.time + .1f;
    }

    // ---------- Mécanismes de la carte ----------
    // Lanceur / anneau du tube : propulsion vers le haut, on garde la vitesse horizontale
    public void Launch(float vy, float vx = 0)
    {
        if (!Alive) return;
        if (Grappling) Release(false);
        var v = rb.linearVelocity;
        if (vx != 0 && v.x * Mathf.Sign(vx) < Mathf.Abs(vx)) { v.x = vx; Facing = Mathf.Sign(vx); }   // tremplin : poussée horizontale
        rb.linearVelocity = new Vector2(v.x, Mathf.Max(v.y, vy));
        lastGrounded = -1;
        noSnapUntil = Time.time + .25f;
        squash = 1.4f;
    }

    // Boost au sol : pleine vitesse dans le sens des chevrons (redescend ensuite doucement)
    public void SpeedPad(float dir, float speed)
    {
        var v = rb.linearVelocity;
        rb.linearVelocity = new Vector2(dir * speed, v.y);
        Facing = dir;
    }

    // ---------- Objets ----------
    public void GiveItem(OutItem item) { if (Item == OutItem.None) Item = item; }

    void UseItem()
    {
        var item = Item; Item = OutItem.None; ItemsUsed++;
        switch (item) {
            case OutItem.Crates:
                int n = Random.value < .5f ? 1 : 3;
                for (int i = 0; i < n; i++) {
                    Vector2 p = (Vector2)transform.position + new Vector2(-Facing * (1.3f + i * 1.0f), .6f);
                    OutLevel.DropCrate(p, this);
                }
                OutFx.Pop("POF!", transform.position + new Vector3(-Facing * 1.5f, 2f), OutArt.White, 1.5f);
                break;
            case OutItem.Shield:
                shieldTimer = 6f;   // proposition GAMEPLAY.md : 6 s max, absorbe 1 coup
                OutFx.Pop("BOUCLIER!", transform.position + Vector3.up * 2.4f, OutArt.Blue, 1.4f);
                break;
            case OutItem.GoldHook:
                var target = FindTargetAhead?.Invoke(this);
                if (target == null) { OutFx.Pop("RATÉ...", transform.position + Vector3.up * 2.4f, OutArt.White, 1.2f); break; }
                OutFx.Line((Vector2)transform.position + Vector2.up * .9f, (Vector2)target.transform.position + Vector2.up * .9f, OutArt.Hex("#FFC300"), .3f, .16f);
                if (target.AbsorbHit()) break;
                SwapWith(target);
                target.Stun(.5f);
                OutFx.Pop("CHOP!", target.transform.position + Vector3.up * 2.4f, OutArt.Hex("#FFC300"), 2f);
                break;
        }
    }

    void SwapWith(OutPlayer other)
    {
        Release(false); other.Release(false);
        var (pa, pb) = (transform.position, other.transform.position);
        var (va, vb) = (rb.linearVelocity, other.rb.linearVelocity);
        rb.position = pb; other.rb.position = pa;
        transform.position = pb; other.transform.position = pa;
        rb.linearVelocity = vb; other.rb.linearVelocity = va;
        trail.Clear(); other.trail.Clear();
    }

    // Retourne vrai si le bouclier a absorbé le coup
    public bool AbsorbHit()
    {
        if (!Shielded) return false;
        shieldTimer = 0;
        OutFx.Burst(transform.position + Vector3.up * .75f, OutArt.Blue, 10);
        OutFx.Pop("PLOP!", transform.position + Vector3.up * 2.4f, OutArt.Blue, 1.4f);
        return true;
    }

    public void Stun(float duration = .6f)
    {
        if (AbsorbHit()) return;
        Release(false);
        stunTimer = duration;
        rb.linearVelocity = new Vector2(rb.linearVelocity.x * .2f, Mathf.Max(rb.linearVelocity.y, 4f));
        OutFx.Shake(.25f);
    }

    public bool Stunned => stunTimer > 0;
    public bool IsGrounded => grounded;          // utilisé par les bots
    public float WallNormalX => wallNormalX;

    public void AddBoost(float amount) => Boost = Mathf.Min(1f, Boost + amount);

    public void Kill()
    {
        Alive = false;
        Release(false);
        rb.simulated = false;
        visual.gameObject.SetActive(false);
        marker.gameObject.SetActive(false);
        foreach (var l in speedLines) l.emitting = false;
        bubble.enabled = false;
        OutFx.Burst(transform.position + Vector3.up * .7f, Color, 16);
    }

    public Vector2 Velocity => rb.linearVelocity;

    // Remise à zéro au début de chaque manche
    public void Respawn(Vector2 pos)
    {
        Release(false);
        transform.position = pos; rb.position = pos;
        rb.linearVelocity = Vector2.zero; rb.simulated = true;
        Alive = true; Frozen = true; MaxX = 0; Progress = 0;
        airTime = 0; superSpeed = false;
        marker.gameObject.SetActive(true);
        foreach (var l in speedLines) { l.emitting = false; l.Clear(); }
        Boost = .5f; Item = OutItem.None; stunTimer = 0; shieldTimer = 0;
        if (Sliding) { Sliding = false; SetSize(StandSize); }
        visual.gameObject.SetActive(true);
        trail.Clear();
    }

    // ---------- Animation ----------
    void UpdateVisual()
    {
        if (Grappling) {
            rope.SetPosition(0, transform.position + Vector3.up * .9f);
            rope.SetPosition(1, joint.connectedAnchor);
        }
        var v = rb.linearVelocity;
        float speed = Mathf.Abs(v.x);
        squash = Mathf.Lerp(squash, 1f, 12f * Time.deltaTime);
        visual.localScale = new Vector3(Facing * (2f - squash), squash, 1);

        rollTimer = Mathf.Max(0, rollTimer - Time.deltaTime);
        flipTimer = Mathf.Max(0, flipTimer - Time.deltaTime);

        // lean > 0 : penché en arrière ; lean < 0 : vers l'avant (-360 = un tour complet vers l'avant)
        float lean = 0;
        bool limbsDone = false;
        if (Stunned) {
            lean = Mathf.Sin(Time.time * 40f) * 15f;
            SetLimbs(160, -160, 120, -120);
        }
        else if (rollTimer > 0) {
            // roulade à l'atterrissage : un tour vers l'avant, en boule
            lean = -360f * (1f - rollTimer / RollDuration);
            SetLimbs(110, 80, 130, 100, 40f);
        }
        else if (flipTimer > 0) {
            // vrille en lâchant le grappin, comme Spider-Man entre deux toiles
            lean = -360f * (1f - flipTimer / FlipDuration);
            SetLimbs(100, 70, 160, -160, 40f);
        }
        else if (Sliding) {
            lean = 65f;                     // couché en arrière, pieds devant
            SetLimbs(-80, -100, 150, 170);
        }
        else if (Grappling) {
            // corps dans l'axe de la corde, bras avant tendu vers le point d'accroche,
            // l'autre bras en arrière, jambes qui balancent avec l'élan
            Vector2 toAnchor = joint.connectedAnchor - ((Vector2)transform.position + Vector2.up * .9f);
            float worldZ = Mathf.Atan2(-toAnchor.x, toAnchor.y) * Mathf.Rad2Deg * .85f;
            lean = Facing < 0 ? -worldZ : worldZ;
            ApplyBody(lean);
            Vector2 local = visual.InverseTransformVector(toAnchor).normalized;   // tient compte du retournement
            float armAngle = Mathf.Atan2(local.x, -local.y) * Mathf.Rad2Deg;
            Vector2 tangent = new Vector2(toAnchor.y, -toAnchor.x).normalized;
            float swing = Mathf.Clamp(-Vector2.Dot(v, tangent) * Facing * 3f, -60f, 60f);
            SetLimbs(swing + 20f, swing - 25f, armAngle - 80f, armAngle, 25f);
            limbsDone = true;
        }
        else if (!grounded && wallNormalX != 0 && v.y < 0) {
            // glissade contre un mur : main au mur, jambes repliées
            lean = 8f;
            SetLimbs(60, 20, 150, 120);
        }
        else if (!grounded) {
            if (v.y > 2f) { lean = -12f; SetLimbs(70, 10, 150, -50); }      // saut : genoux montés, bras tendu
            else {                                                         // chute : bras qui moulinent
                float f = Mathf.Sin(Time.time * 18f) * 35f;
                lean = -4f; SetLimbs(30 + f * .3f, -20 - f * .3f, 140 + f, 120 - f);
            }
        }
        else {
            runPhase += speed * Time.deltaTime * 1.7f;
            float s = Mathf.Sin(runPhase) * Mathf.Clamp01(speed / 3f);
            lean = -Mathf.Clamp(speed, 0, 16) * 1.2f;
            SetLimbs(s * 55, -s * 55, -s * 65, s * 65);
            // petit rebond de course
            squash = Mathf.Min(squash, 1f - Mathf.Abs(Mathf.Cos(runPhase)) * .05f * Mathf.Clamp01(speed / 6f));
        }
        if (!limbsDone) ApplyBody(lean);
        trail.emitting = speed > 4f || Grappling || rollTimer > 0;

        // temps en l'air (pour le « GROS SAUT ! »), sans compter le grappin
        if (grounded || Grappling) airTime = 0; else airTime += Time.deltaTime;

        // super vitesse : texte (pas trop souvent) + traits de vitesse
        bool nowSuper = v.magnitude > SuperSpeed && !Frozen;
        if (nowSuper && !superSpeed) {
            SuperSpeeds++;
            if (Time.time - lastSuperPop > 3f) {
                lastSuperPop = Time.time;
                OutFx.Pop("SUPER VITESSE !", transform.position + new Vector3(0, 2.6f), OutArt.Yellow, 1.2f);
            }
        }
        superSpeed = nowSuper;
        foreach (var l in speedLines) l.emitting = superSpeed;

        // le repère flotte au-dessus de la tête
        marker.localPosition = new Vector2(0, 2.15f + Mathf.Sin(Time.time * 4f + Index) * .08f);
        trail.time = Boosting ? .45f : .25f;
    }

    // Incline / fait tourner le visuel autour du centre du corps (et pas des pieds)
    void ApplyBody(float lean)
    {
        // le visuel est retourné (scale x négatif) quand on va à gauche : on inverse aussi l'inclinaison
        var rot = Quaternion.Euler(0, 0, Facing < 0 ? -lean : lean);
        visual.localRotation = rot;
        Vector3 center = new Vector3(0, .7f, 0);
        visual.localPosition = center - rot * new Vector3(0, .7f * visual.localScale.y, 0);
    }

    void SetLimbs(float legL_, float legR_, float armL_, float armR_, float speed = 20f)
    {
        float k = Mathf.Clamp01(speed * Time.deltaTime);
        legL.localRotation = Quaternion.Slerp(legL.localRotation, Quaternion.Euler(0, 0, legL_), k);
        legR.localRotation = Quaternion.Slerp(legR.localRotation, Quaternion.Euler(0, 0, legR_), k);
        armL.localRotation = Quaternion.Slerp(armL.localRotation, Quaternion.Euler(0, 0, armL_), k);
        armR.localRotation = Quaternion.Slerp(armR.localRotation, Quaternion.Euler(0, 0, armR_), k);
    }
}
