using UnityEngine;

/*
 Bots du mode COURSE : ils remplacent les joueurs absents et jouent avec les mêmes commandes qu'un humain
 (joystick + B1 saut, B2 grappin, B3 boost/objet). Ils suivent le sens du circuit grâce au champ d'avancée
 de la carte (OutMap.Forward), sautent devant les murs et les trous, grimpent en sautant contre les murs,
 utilisent le grappin quand il faut monter ou franchir un vide, et changent de tactique s'ils restent bloqués.
*/
public class BotController : OutController
{
    public OutPlayer Player;
    public OutMap Map;
    readonly string skinName;

    float x, y;
    int bits, prevBits;
    float jumpHold, grappleHold, grappleCooldown, lastDir = 1;
    float bestProgress, stuckTimer, unstickUntil, think;

    public BotController(string skinName) { this.skinName = skinName; }

    public override float X => x;
    public override float Y => y;
    public override bool Button(int b) => (bits & (1 << (b - 1))) != 0;
    public override bool Down(int b) => Button(b) && (prevBits & (1 << (b - 1))) == 0;
    public override bool Up(int b) => !Button(b) && (prevBits & (1 << (b - 1))) != 0;
    public override string Name => "BOT";
    public override bool IsBot => true;

    static readonly RaycastHit2D[] hits = new RaycastHit2D[8];
    static ContactFilter2D noTriggers = new ContactFilter2D { useTriggers = false };

    bool Solid(Vector2 from, Vector2 dir, float dist)
    {
        int n = Physics2D.Raycast(from, dir, noTriggers, hits, dist);
        for (int i = 0; i < n; i++)
            if (!hits[i].collider.isTrigger && hits[i].collider.GetComponentInParent<OutPlayer>() == null) return true;
        return false;
    }

    // Appelé une fois par frame, avant les joueurs (OutGame)
    public void Tick(float dt)
    {
        prevBits = bits;
        bits = 0; x = 0; y = 0;
        if (Player == null || Map == null || !Player.Alive) return;
        if (Player.Frozen) {
            // compte à rebours (nouvelle manche) : l'avancée repart de 0, on oublie celle de la manche d'avant.
            // Sinon le bot se croyait bloqué en permanence et repartait à reculons pour « se débloquer ».
            bestProgress = Player.Progress; stuckTimer = 0; unstickUntil = 0;
            return;
        }

        Vector2 pos = Player.transform.position;
        Vector2 v = Player.Velocity;
        // direction du circuit, lissée en regardant un peu devant
        Vector2 fwd = Map.Gradient(pos, true);   // guide des bots : sans le chemin risqué
        fwd = (fwd + Map.Gradient(pos + fwd * 1.5f, true)).normalized;
        // direction presque verticale (haut du tube) : on reprend le sens donné case par case pour savoir de quel côté sortir
        if (Mathf.Abs(fwd.x) < .2f) { var f = Map.Forward(pos); if (Mathf.Abs(f.x) > .2f) fwd = new Vector2(Mathf.Sign(f.x) * .3f, fwd.y).normalized; }
        float dir = fwd.x > .2f ? 1 : fwd.x < -.2f ? -1 : lastDir;

        // bloqué ? (pas d'avancée depuis 1,5 s) → on tente autre chose pendant un moment
        if (Player.Progress > bestProgress + .5f) { bestProgress = Player.Progress; stuckTimer = 0; }
        else stuckTimer += dt;
        bool unstick = Time.time < unstickUntil;
        if (stuckTimer > 1.5f && !unstick) { unstickUntil = Time.time + .8f; stuckTimer = 0; unstick = true; }
        if (unstick) dir = -lastDir * (Mathf.Repeat(Time.time, 1.6f) < .8f ? 1 : -1);
        else lastDir = dir;
        x = dir;

        bool grounded = Player.IsGrounded;
        Vector2 chest = pos + Vector2.up * .7f;
        bool wallAhead = Solid(chest, new Vector2(dir, 0), .9f) || Solid(pos + Vector2.up * .2f, new Vector2(dir, 0), .7f);
        bool groundAhead = Solid(pos + new Vector2(dir * 1.3f, .4f), Vector2.down, 3f);
        bool goUp = fwd.y > .45f;
        // passage bas devant (bloc à hauteur de tête, libre au ras du sol) : on glisse dessous au lieu de sauter
        bool lowCeiling = Solid(pos + Vector2.up * 1.05f, new Vector2(dir, 0), 1.6f) && !Solid(pos + Vector2.up * .3f, new Vector2(dir, 0), 1.6f);
        bool underBlock = Player.Sliding && Solid(pos + Vector2.up * .3f, Vector2.up, 1.3f);
        if (grounded && (lowCeiling || underBlock)) { y = -1; wallAhead = false; }

        bool nearGround = Solid(pos + Vector2.up * .2f, Vector2.down, 3.5f);
        // vrai vide = pas de sol à 3, 6 et 10 u devant (les petits trous du toit, ~10 u, se sautent sans grappin)
        bool gapAhead = !Solid(pos + new Vector2(dir * 3f, .5f), Vector2.down, 9f) && !Solid(pos + new Vector2(dir * 6f, .5f), Vector2.down, 9f)
                        && !Solid(pos + new Vector2(dir * 10f, .5f), Vector2.down, 9f);
        // saut (on maintient le bouton pour un saut complet)
        jumpHold -= dt;
        if (grounded && !lowCeiling && !underBlock && jumpHold <= -.1f && (wallAhead || !groundAhead || goUp || (unstick && Random.value < .05f))) jumpHold = .28f;
        // saut contre un mur pour grimper
        if (!grounded && Player.WallNormalX != 0 && (goUp || wallAhead) && jumpHold <= -.12f) jumpHold = .18f;
        // double saut : en redescendant devant un mur ou au-dessus d'un vrai vide
        if (!grounded && Player.AirJumps > 0 && v.y < 1f && !Player.Grappling && (wallAhead || gapAhead) && jumpHold <= -.12f) jumpHold = .2f;
        if (jumpHold > 0) bits |= 1;

        // grappin : seulement pour monter, ou en tombant au-dessus d'un vrai vide (pas de sol sous soi ni plus loin devant).
        // Avant, un simple décollage en descendant une pente suffisait : avec le grappin long de la V5, le bot
        // s'accrochait au plafond de la pente, se balançait sur place et n'avançait plus.
        grappleCooldown -= dt;
        if (Player.Grappling) {
            grappleHold -= dt;
            // on lâche dès qu'on repart vers l'avant en remontant, si on touche le sol, ou au bout d'un moment
            bool releaseNow = grappleHold <= 0 || grounded || (v.y > 1.5f && v.x * dir > 6f) || (!goUp && v.x * dir > 12f);
            if (!releaseNow) bits |= 2; else grappleCooldown = .6f;
        }
        else if ((prevBits & 2) != 0) grappleCooldown = .4f;   // raté (pas de plafond) : on relâche avant de réessayer
        else if (grappleCooldown <= 0 && !grounded && !nearGround && v.y < .5f && (goUp || gapAhead)) {
            bits |= 2; grappleHold = 1f;
        }

        // boost en ligne droite, objet de temps en temps
        if (Player.Item != OutItem.None) { if (Random.value < .02f) bits |= 4; }
        else if (grounded && Mathf.Abs(fwd.x) > .7f && Player.Boost > .3f) bits |= 4;

        // de temps en temps une petite hésitation, pour ne pas jouer parfaitement
        think -= dt;
        if (think <= 0) think = Random.Range(2f, 5f);
        else if (think < .12f) x = 0;
    }
}
