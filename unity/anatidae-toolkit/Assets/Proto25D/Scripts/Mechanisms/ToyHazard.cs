/*
 Zones du décor qui agissent sur le jouet (volume déclencheur) :
   • Danger (plaques chaudes, braises, chat endormi, aspirateur) : -1 PV, le fil ramène au dernier sol sûr ;
   • Piège (fond de l'évier savonneux) : on avance au ralenti tant qu'on y est.
 Option « patrouille » : la zone fait des allers-retours (aspirateur-robot du couloir).
 Option « jet périodique » (arroseur du jardin) : la zone ne blesse que pendant le jet ; le reste du temps on peut passer.
*/
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class ToyHazard : MonoBehaviour
{
    public enum Kind { Danger, Trap }
    public Kind kind = Kind.Danger;
    public string label = "Danger";
    [Header("Piège")] public float trapSpeedMul = 0.5f;
    [Header("Patrouille (optionnel)")]
    public bool patrol; public Vector3 patrolA, patrolB; public float patrolSpeed = 0.3f;
    public bool patrolParked; public float patrolStartU = 0.5f, wakeDistance = 3.5f; // part de sa station et sort quand un joueur approche
    bool awake; public bool Out => awake; public float speedMul = 1f; float endPause;
    [Header("Jet périodique (optionnel)")]
    public bool pulse; public float pulsePeriod = 3.4f, pulseOn = 1.4f, pulseOffset = 0f;
    public string pulseVisualName;               // objet du décor montré seulement pendant le jet (gouttes)
    [Header("Jet de gouttes (optionnel, avec le jet périodique)")]
    public bool spray; public Vector3 sprayLand; public string sprayHeadName; public float spraySpread = 0.15f, sprayAngle = 38f;
    public float warnTime = 0.8f;                // avertissement avant le jet : la tête tremble et ça goutte
    ParticleSystem sprayPs, warnPs; Transform headT; Vector3 headBase;
    GameObject pulseVisual; bool pulseActive = true; readonly List<Proto25DPlayer> inside = new List<Proto25DPlayer>();
    float u; int dir = 1;
    public bool Armed => !pulse || pulseActive;
    void Start()
    {
        if (pulse && !string.IsNullOrEmpty(pulseVisualName)) pulseVisual = GameObject.Find(pulseVisualName);
        if (pulse && spray) BuildSpray();
        if (pulse) SetPulse(false);
    }
    // Gouttes qui partent de la tête de l'arroseur (derrière le couloir) et retombent en arc sur le couloir de jeu.
    void BuildSpray()
    {
        var head = GameObject.Find(sprayHeadName); if (!head) return;
        headT = head.transform; headBase = headT.localPosition;
        var hr = head.GetComponent<Renderer>(); Vector3 o = hr ? hr.bounds.center : head.transform.position;
        if (pulseVisual) { pulseVisual.SetActive(false); pulseVisual = null; }     // l'ancien décor de gouttes ne touchait pas le couloir
        Vector3 flat = sprayLand - o; flat.y = 0f; float R = flat.magnitude; if (R < 0.05f) return;
        float th = sprayAngle * Mathf.Deg2Rad, g = Mathf.Abs(Physics.gravity.y), drop = o.y - sprayLand.y;
        float v = Mathf.Sqrt(g * R * R / (2f * Mathf.Cos(th) * Mathf.Cos(th) * (drop + R * Mathf.Tan(th))));
        float t = R / (v * Mathf.Cos(th));
        var go = new GameObject("Jet_Gouttes"); go.transform.SetParent(transform, true); go.transform.position = o;
        go.transform.rotation = Quaternion.LookRotation(flat.normalized * Mathf.Cos(th) + Vector3.up * Mathf.Sin(th), Vector3.up);
        sprayPs = go.AddComponent<ParticleSystem>(); sprayPs.Stop();
        var main = sprayPs.main; main.simulationSpace = ParticleSystemSimulationSpace.World; main.loop = true;
        main.startLifetime = t * 1.6f; main.startSpeed = new ParticleSystem.MinMaxCurve(v * 0.97f, v * 1.03f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.010f, 0.016f); main.gravityModifier = 1f; main.maxParticles = 400;
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.55f, 0.82f, 1f, 0.95f), new Color(0.85f, 0.95f, 1f, 0.95f));
        var em = sprayPs.emission; em.rateOverTime = 140f;
        var sh = sprayPs.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = Mathf.Atan(spraySpread / R) * Mathf.Rad2Deg; sh.radius = 0.004f;
        var col = sprayPs.collision; col.enabled = true; col.type = ParticleSystemCollisionType.World; col.mode = ParticleSystemCollisionMode.Collision3D;
        col.collidesWith = ~0; col.lifetimeLoss = 1f; col.bounce = 0f; col.dampen = 1f; col.quality = ParticleSystemCollisionQuality.High; col.maxCollisionShapes = 256;
        col.sendCollisionMessages = true;      // la goutte s'arrête au sol ; si elle touche le jouet, il est blessé
        go.AddComponent<SprayHit>().owner = this;
        var rend = go.GetComponent<ParticleSystemRenderer>(); rend.renderMode = ParticleSystemRenderMode.Mesh;
        var sph = GameObject.CreatePrimitive(PrimitiveType.Sphere); rend.mesh = sph.GetComponent<MeshFilter>().sharedMesh; Destroy(sph);
        var sd = Shader.Find("Universal Render Pipeline/Unlit"); if (!sd) sd = Shader.Find("Sprites/Default");
        var mat = new Material(sd); mat.color = new Color(0.6f, 0.85f, 1f, 1f); if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.6f, 0.85f, 1f, 1f));
        rend.sharedMaterial = mat; rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        // avertissement : quelques gouttes qui perlent de la tête (sans collision : elles ne blessent pas)
        var wg = new GameObject("Avertissement_Gouttes"); wg.transform.SetParent(go.transform, false); wg.transform.position = o + Vector3.up * 0.02f;
        warnPs = wg.AddComponent<ParticleSystem>(); warnPs.Stop();
        var wm = warnPs.main; wm.simulationSpace = ParticleSystemSimulationSpace.World; wm.startLifetime = 0.35f; wm.startSpeed = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
        wm.startSize = new ParticleSystem.MinMaxCurve(0.007f, 0.011f); wm.gravityModifier = 1f; wm.startColor = new Color(0.7f, 0.9f, 1f, 0.9f); wm.maxParticles = 60;
        var we = warnPs.emission; we.rateOverTime = 45f; var ws = warnPs.shape; ws.shapeType = ParticleSystemShapeType.Cone; ws.angle = 55f; ws.radius = 0.004f;
        wg.transform.rotation = Quaternion.LookRotation(Vector3.up);
        var wr = wg.GetComponent<ParticleSystemRenderer>(); wr.renderMode = ParticleSystemRenderMode.Mesh; wr.mesh = rend.mesh; wr.sharedMaterial = mat; wr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    void SetPulse(bool on)
    {
        pulseActive = on;
        if (pulseVisual) pulseVisual.SetActive(on);
        if (sprayPs) { if (on) sprayPs.Play(); else sprayPs.Stop(true, ParticleSystemStopBehavior.StopEmitting); }
        if (on && !spray) foreach (var p in inside.ToArray()) if (p) ToyPartyManager.HurtByDanger(p, label);   // quelqu'un est dans la zone quand le jet part
    }
    readonly Dictionary<Proto25DPlayer, float> lastHit = new Dictionary<Proto25DPlayer, float>();
    public float hitCooldown = 2.0f;   // > durée du jet : un jet = au plus 1 PV
    public class SprayHit : MonoBehaviour { public ToyHazard owner; void OnParticleCollision(GameObject other) { if (owner) owner.DropHit(other); } }
    void DropHit(GameObject other)
    {
        var p = other.GetComponentInParent<Proto25DPlayer>(); if (!p) return;
        if (lastHit.TryGetValue(p, out var t) && Time.time - t < hitCooldown) return;
        lastHit[p] = Time.time; ToyPartyManager.HurtByDanger(p, label);
    }
    public void Init(Kind k, string l) { kind = k; label = l; }
    /// Un jouet vient d'être touché par ce danger (les boss marquent une pause).
    public event System.Action<Proto25DPlayer> OnHit;
    /// Renvoie true si ce jouet ne doit pas être blessé en entrant (ex. il attaque le boss qui porte cette zone).
    public System.Func<Proto25DPlayer, bool> ignorer;

    void OnTriggerEnter(Collider other)
    {
        var p = other.GetComponentInParent<Proto25DPlayer>(); if (!p) return;
        if (kind == Kind.Trap) { p.speedMul = trapSpeedMul; return; }
        p.dangerContacts++;
        if (ignorer != null && ignorer(p)) return;      // boss : le jouet est en train de l'attaquer (lui retombe dessus, glisse dans son dos)
        if (pulse && spray) return;                     // arroseur : seules les gouttes qui touchent le jouet font mal
        if (pulse) { if (!inside.Contains(p)) inside.Add(p); if (!pulseActive) return; }
        if (p.Invulnerable) { enAttente.Add(p); return; }
        ToyPartyManager.HurtByDanger(p, label);
        OnHit?.Invoke(p);
    }
    /// Entré dans la zone pendant ses 3 s de protection : s'il y est encore à la fin, il est touché (sinon il pourrait y rester sans risque).
    readonly HashSet<Proto25DPlayer> enAttente = new HashSet<Proto25DPlayer>();
    void OnTriggerStay(Collider other)
    {
        if (enAttente.Count == 0) return;
        var p = other.GetComponentInParent<Proto25DPlayer>(); if (!p || p.Invulnerable || !enAttente.Contains(p)) return;
        if (ignorer != null && ignorer(p)) return;
        enAttente.Remove(p);
        if (pulse && !pulseActive) return;
        ToyPartyManager.HurtByDanger(p, label);
        OnHit?.Invoke(p);
    }
    void OnTriggerExit(Collider other)
    {
        var p = other.GetComponentInParent<Proto25DPlayer>(); if (!p) return;
        if (kind == Kind.Trap) p.speedMul = 1f; else { p.dangerContacts = Mathf.Max(0, p.dangerContacts - 1); inside.Remove(p); enAttente.Remove(p); }
    }

    void Update()
    {
        if (!pulse || !spray || !warnPs) return;
        float t = Mathf.Repeat(Time.time + pulseOffset, Mathf.Max(0.1f, pulsePeriod));
        bool warn = t >= pulsePeriod - warnTime;
        if (warn && !warnPs.isPlaying) warnPs.Play(); else if (!warn && warnPs.isPlaying) warnPs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        if (headT) headT.localPosition = warn ? headBase + new Vector3(Mathf.Sin(Time.time * 70f) * 0.004f, 0f, Mathf.Cos(Time.time * 53f) * 0.003f) : headBase;   // la tête tremble
    }

    void FixedUpdate()
    {
        if (pulse)
        {
            float t = Mathf.Repeat(Time.time + pulseOffset, Mathf.Max(0.1f, pulsePeriod));
            bool on = t < pulseOn; if (on != pulseActive) SetPulse(on);
        }
        if (!patrol) return;
        if (patrolParked && !awake)
        {
            u = patrolStartU; dir = -1;
            foreach (var pl in Object.FindObjectsByType<Proto25DPlayer>(FindObjectsSortMode.None))
                if (Mathf.Abs(pl.transform.position.x - transform.position.x) < wakeDistance) { awake = true; break; }
            if (!awake) { transform.position = Vector3.Lerp(patrolA, patrolB, u); return; }
        }
        float len = Mathf.Max(0.01f, Vector3.Distance(patrolA, patrolB));
        var look = Quaternion.LookRotation((patrolB - patrolA).normalized * dir, Vector3.up);
        if (endPause > 0f) { endPause -= Time.fixedDeltaTime; transform.rotation = Quaternion.RotateTowards(transform.rotation, look, 420f * Time.fixedDeltaTime); return; }
        u += dir * patrolSpeed * speedMul * Time.fixedDeltaTime / len;
        if (u >= 1f) { u = 1f; dir = -1; endPause = 0.6f; } else if (u <= 0f) { u = 0f; dir = 1; endPause = 0.6f; }
        var pos = Vector3.Lerp(patrolA, patrolB, u);
        var rb = GetComponent<Rigidbody>(); if (rb) rb.MovePosition(pos); else transform.position = pos;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, look, 420f * Time.fixedDeltaTime);
    }
}
