/*
 Aspirateur-robot (boss du couloir) : lance au hasard une de ses quatre attaques pendant qu'il patrouille.
 Les attaques sont animées par code (le robot penche, pivote, saute ou tourne sur lui-même) : les clips du modèle
 d'origine ne se convertissent pas bien en FBX. Pendant l'attaque il s'arrête (sauf la charge, qui fonce) et une zone
 de dégâts (devant lui ou tout autour) s'active sur le moment fort.
*/
using UnityEngine;

public class ToyBossAttacks : MonoBehaviour
{
    public ToyHazard hazard;                       // n'attaque que lorsque le robot est sorti de sa station
    public Vector2 pause = new Vector2(1.5f, 4f);  // délai aléatoire entre deux attaques
    ParticleSystem psSuck, psBlast, psTrail; Transform broomPivot; Material psMat; Quaternion rest; Vector3 restPos; float next; int cur = -1, last = -1; float t0; GameObject zone; BoxCollider zc;

    // nom, durée, fenêtre active (part de la durée), centre et taille de la zone (z = devant), vitesse de déplacement pendant la fenêtre
    static readonly string[] Names = { "Aspiration", "Balayage de brosse", "Souffle de poussière", "Charge tournoyante" };
    static readonly float[] Dur = { 1.6f, 1.3f, 1.5f, 2.0f };
    static readonly float[] From = { .30f, .25f, .35f, .20f }, To = { .85f, .70f, .75f, .90f }, Move = { 0f, 0f, 0f, 2.6f };
    static readonly Vector3[] Ctr = { new Vector3(0, .12f, .45f), new Vector3(0, .10f, .35f), new Vector3(0, .15f, 0), new Vector3(0, .10f, .15f) };
    static readonly Vector3[] Size = { new Vector3(.6f, .30f, .75f), new Vector3(.6f, .22f, .55f), new Vector3(.6f, .35f, 1.3f), new Vector3(.6f, .25f, .60f) };

    void Start()
    {
        rest = transform.localRotation; restPos = transform.localPosition;
        next = Time.time + Random.Range(pause.x, pause.y);
        if (hazard) BuildFx();
        if (!hazard) return;
        zone = new GameObject("Zone_Attaque"); zone.transform.SetParent(hazard.transform, false); zone.layer = hazard.gameObject.layer;
        zc = zone.AddComponent<BoxCollider>(); zc.isTrigger = true;
        zone.AddComponent<ToyHazard>().Init(ToyHazard.Kind.Danger, "l'aspirateur");
        zone.SetActive(false);
    }

    void Update()
    {
        if (cur < 0)
        {
            if (Time.time < next) return;
            if (hazard && hazard.patrolParked && !hazard.Out) { next = Time.time + 0.5f; return; }
            do { cur = Random.Range(0, Names.Length); } while (cur == last);
            last = cur; t0 = Time.time; return;
        }
        float f = (Time.time - t0) / Dur[cur];
        if (f >= 1f) { Finish(); return; }
        bool on = f >= From[cur] && f <= To[cur];
        if (zone) { if (on && !zone.activeSelf) { zc.center = Ctr[cur]; zc.size = Size[cur]; zone.SetActive(true); } else if (!on && zone.activeSelf) zone.SetActive(false); }
        if (hazard) hazard.speedMul = on ? Move[cur] : 0f;
        Fx(f, on);
        float s = Mathf.Sin(f * Mathf.PI);                 // 0 → 1 → 0 sur la durée
        float pitch = 0, yaw = 0, hop = 0;
        switch (cur)
        {
            case 0: pitch = 16f * s; hop = 0.01f * Mathf.Sin(f * 30f); break;                       // se penche en avant et vibre : aspire
            case 1: pitch = 5f * s; break;                                                          // le balai fait le travail
            case 2: hop = 0.07f * Mathf.Abs(Mathf.Sin(f * Mathf.PI * 2f)); pitch = -10f * s; break; // saute et souffle
            default: yaw = f * 720f; pitch = 8f * s; break;                                         // tourne sur lui-même en fonçant
        }
        transform.localRotation = Quaternion.Euler(pitch, yaw, 0) * rest;
        transform.localPosition = restPos + Vector3.up * hop;
    }

    void Finish()
    {
        cur = -1; Fx(2f, false); transform.localRotation = rest; transform.localPosition = restPos;
        if (zone) zone.SetActive(false); if (hazard) hazard.speedMul = 1f;
        next = Time.time + Random.Range(pause.x, pause.y);
    }

    // ---------------------------------------------------------------- effets visibles
    static Material Find(Transform root, string n) { foreach (var r in root.GetComponentsInChildren<Renderer>()) foreach (var m in r.sharedMaterials) if (m && m.name == n) return m; return null; }

    ParticleSystem Ps(string name, Vector3 pos, Quaternion rot, Color c, float size, float life, float speed, ParticleSystemShapeType shape, float angle, float radius)
    {
        var go = new GameObject(name); go.transform.SetParent(hazard.transform, false); go.transform.localPosition = pos; go.transform.localRotation = rot;
        var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m = ps.main; m.loop = true; m.playOnAwake = false; m.startLifetime = life; m.startSpeed = speed; m.startSize = size; m.startColor = c; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 300; m.gravityModifier = -0.02f;
        var e = ps.emission; e.rateOverTime = 0;
        var sh = ps.shape; sh.shapeType = shape; sh.angle = angle; sh.radius = radius;
        var col = ps.colorOverLifetime; col.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0f, 0), new GradientAlphaKey(0.9f, 0.2f), new GradientAlphaKey(0f, 1) }); col.color = g;
        var rd = go.GetComponent<ParticleSystemRenderer>(); rd.sharedMaterial = psMat;
        return ps;
    }

    void BuildFx()
    {
        psMat = new Material(Shader.Find("Sprites/Default"));
        var back = Quaternion.LookRotation(Vector3.back);
        psSuck = Ps("Fx_Aspiration", new Vector3(0, .12f, .95f), back, new Color(.85f, .8f, .7f, 1), .035f, .55f, 1.6f, ParticleSystemShapeType.Cone, 22f, .22f);
        psBlast = Ps("Fx_Souffle", new Vector3(0, .12f, 0), Quaternion.Euler(90, 0, 0), new Color(.9f, .85f, .75f, 1), .06f, .6f, 1.4f, ParticleSystemShapeType.Circle, 0f, .12f);
        psTrail = Ps("Fx_Charge", new Vector3(0, .05f, -.15f), Quaternion.LookRotation(Vector3.back), new Color(.8f, .75f, .65f, 1), .05f, .5f, .5f, ParticleSystemShapeType.Cone, 30f, .12f);
        // balai : manche + collier + brosse, qui pivote en avant du robot et tape le sol
        var stick = Find(transform, "Vac_BodyDark"); var red = Find(transform, "Vac_BrowRed"); var bris = Find(transform, "Vac_Bristles") ?? stick; var tips = Find(transform, "Vac_BristleTips") ?? bris;
        broomPivot = new GameObject("Balai").transform; broomPivot.SetParent(hazard.transform, false); broomPivot.localPosition = new Vector3(0, .12f, .12f);
        Part(PrimitiveType.Cylinder, "Manche", new Vector3(0, 0, .26f), Quaternion.Euler(90, 0, 0), new Vector3(.018f, .26f, .018f), stick);
        Part(PrimitiveType.Cylinder, "Collier", new Vector3(0, 0, .05f), Quaternion.Euler(90, 0, 0), new Vector3(.03f, .02f, .03f), red);
        Part(PrimitiveType.Cube, "Brosse", new Vector3(0, 0, .53f), Quaternion.identity, new Vector3(.20f, .06f, .05f), bris);
        Part(PrimitiveType.Cube, "Pointes", new Vector3(0, 0, .57f), Quaternion.identity, new Vector3(.20f, .035f, .02f), tips);
        broomPivot.gameObject.SetActive(false);
    }

    void Part(PrimitiveType t, string n, Vector3 p, Quaternion r, Vector3 sc, Material m)
    {
        var go = GameObject.CreatePrimitive(t); Destroy(go.GetComponent<Collider>()); go.name = n; go.transform.SetParent(broomPivot, false);
        go.transform.localPosition = p; go.transform.localRotation = r; go.transform.localScale = sc; if (m) go.GetComponent<Renderer>().sharedMaterial = m;
    }

    void Rate(ParticleSystem ps, float rate) { if (!ps) return; var e = ps.emission; e.rateOverTime = rate; if (rate > 0 && !ps.isPlaying) ps.Play(); }

    void Fx(float f, bool on)
    {
        if (!hazard) return;
        bool done = f >= 1f;
        Rate(psSuck, !done && cur == 0 && on ? 120 : 0);
        Rate(psTrail, !done && cur == 3 && on ? 70 : 0);
        if (psBlast) { var e = psBlast.emission; if (!done && cur == 2 && on && !blastDone) { psBlast.Emit(70); blastDone = true; } if (done || cur != 2 || !on) { if (!on) blastDone = false; } }
        if (broomPivot)
        {
            bool show = !done && cur == 1 && f >= From[1] - 0.12f && f <= To[1] + 0.12f;
            if (broomPivot.gameObject.activeSelf != show) broomPivot.gameObject.SetActive(show);
            if (show)
            {
                float k = Mathf.Clamp01((f - From[1]) / (To[1] - From[1])) * 3f;      // trois coups
                float saw = k - Mathf.Floor(k);
                float pitch = Mathf.Lerp(-70f, 16f, saw * saw * (3f - 2f * saw));       // levé → frappe le sol
                broomPivot.localRotation = Quaternion.Euler(pitch, 0, 0);
            }
        }
    }
    bool blastDone;
}
