using System.Collections.Generic;
using UnityEngine;

/*
 Mécanismes de la carte V3 (repris de SpeedRunners) :
 - LaunchPad : lanceur au sol (ou anneau du tube) qui propulse vers le haut à une hauteur donnée ;
 - SpeedPad  : boost au sol, lance le coureur à pleine vitesse dans le sens des chevrons ;
 - OutDoor   : porte / trappe rayée jaune et noir qui pivote sur sa charnière ;
 - OutLever  : levier au sol, passer dessus ouvre sa porte quelques secondes.
*/
public class LaunchPad : MonoBehaviour
{
    public float Speed;            // vitesse verticale donnée (u/s)
    public float PushX;            // tremplin : vitesse horizontale donnée (0 = on garde la sienne)
    public bool Ring;              // anneau du tube (en l'air) plutôt que plaque au sol
    public Transform Visual;
    readonly Dictionary<OutPlayer, float> last = new();
    float squash;

    // vitesse pour monter de h unités avec la gravité des coureurs (gravityScale 4)
    public static float SpeedFor(float h) => Mathf.Sqrt(2f * Physics2D.gravity.magnitude * 4f * h);

    void OnTriggerEnter2D(Collider2D o) => Try(o);
    void OnTriggerStay2D(Collider2D o) => Try(o);

    void Try(Collider2D o)
    {
        var p = o.GetComponentInParent<OutPlayer>();
        if (p == null || !p.Alive) return;
        if (last.TryGetValue(p, out float t) && Time.time - t < .35f) return;
        if (p.Velocity.y > Speed * .8f) return;   // déjà propulsé
        last[p] = Time.time;
        p.Launch(Speed, PushX);
        squash = 1f;
        OutFx.Burst(transform.position, OutArt.Red, 6);
        if (!Ring) OutFx.Pop("BOING!", transform.position + new Vector3(0, 1.6f), OutArt.White, 1.4f);
    }

    void Update()
    {
        if (Visual == null) return;
        squash = Mathf.MoveTowards(squash, 0, Time.deltaTime * 4f);
        float s = 1f + Mathf.Sin(squash * Mathf.PI) * .35f;
        Visual.localScale = Ring ? Vector3.one * s : new Vector3(1f, s, 1f);
    }
}

public class SpeedPad : MonoBehaviour
{
    public float Dir = 1;
    public const float PadSpeed = 19f;   // au-dessus de la super vitesse (14,5)
    float lastPop;

    void OnTriggerStay2D(Collider2D o)
    {
        var p = o.GetComponentInParent<OutPlayer>();
        if (p == null || !p.Alive || !p.IsGrounded) return;
        if (p.Velocity.x * Dir >= PadSpeed - .5f) return;
        p.SpeedPad(Dir, PadSpeed);
        if (Time.time - lastPop > .6f) {
            lastPop = Time.time;
            OutFx.Burst(p.transform.position, OutArt.Blue, 6);
            OutFx.Pop("ZOOM!", p.transform.position + new Vector3(0, 1.8f), OutArt.Blue, 1.4f);
        }
    }
}

public class OutDoor : MonoBehaviour
{
    public int Pivot;              // 0 = charnière à gauche, 1 = à droite (trappes), 2 = en haut (porte)
    public Vector2 Center, Size;   // rectangle fermé (monde)
    public BoxCollider2D Col;
    public Transform Bar;
    float openUntil, angle;

    public bool IsOpen => !Col.enabled;

    public void Open(float duration)
    {
        openUntil = Mathf.Max(openUntil, Time.time + duration);
        if (Col.enabled) {
            Col.enabled = false;
            OutFx.Shake(.15f);
            OutFx.Burst(Center, OutArt.Yellow, 6);
        }
    }

    void Update()
    {
        // on ne referme pas sur quelqu'un : on attend que la place soit libre
        if (!Col.enabled && Time.time >= openUntil && !Occupied()) Col.enabled = true;
        float target = Col.enabled ? 0 : 90;
        angle = Mathf.MoveTowards(angle, target, 540f * Time.deltaTime);
        // sens d'ouverture : les trappes basculent vers le bas, la porte vers l'intérieur du raccourci
        float sign = Pivot == 1 ? 1 : -1;
        Bar.localRotation = Quaternion.Euler(0, 0, angle * sign);
    }

    bool Occupied()
    {
        foreach (var c in Physics2D.OverlapBoxAll(Center, Size + Vector2.one * .3f, 0))
            if (c.GetComponentInParent<OutPlayer>() != null) return true;
        return false;
    }
}

public class OutLever : MonoBehaviour
{
    public OutDoor Door;
    public float Duration = 3f;
    public Transform Handle;
    public bool HangAngle;         // levier suspendu : petit balancement au lieu de basculer
    float busyUntil, angle = 35f;

    void OnTriggerEnter2D(Collider2D o) => Try(o);
    void OnTriggerStay2D(Collider2D o) => Try(o);

    void Try(Collider2D o)
    {
        if (Time.time < busyUntil || Door == null) return;
        var p = o.GetComponentInParent<OutPlayer>();
        if (p == null || !p.Alive) return;
        busyUntil = Time.time + Duration;
        Door.Open(Duration);
        OutFx.Pop("CLAC!", transform.position + new Vector3(0, 2f), OutArt.Yellow, 1.5f);
        p.Ctrl?.Buzz(60);
    }

    void Update()
    {
        float a = HangAngle ? 18f : 35f;
        angle = Mathf.MoveTowards(angle, Time.time < busyUntil ? -a : (HangAngle ? 0f : a), 400f * Time.deltaTime);
        Handle.localRotation = Quaternion.Euler(0, 0, angle);
    }
}
