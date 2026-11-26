/*
 Ce qu'un levier ouvre : une porte (le bloc de collision disparaît, le battant pivote sur sa charnière),
 une barrière, ou un tiroir (il coulisse vers le joueur et devient une marche).
*/
using UnityEngine;

public class ToyOpenable : MonoBehaviour
{
    public Collider[] disableOnOpen = new Collider[0];   // blocs qui laissent passer une fois ouvert
    public Collider[] enableOnOpen = new Collider[0];    // marches qui apparaissent (tiroir)
    public Transform[] swing = new Transform[0];         // battants : pivotent autour de la charnière
    public Vector3 hinge, hingeAxis = Vector3.up;
    public float swingAngle = 80f;
    public Transform[] slide = new Transform[0];         // tiroirs : coulissent
    public Vector3 slideOffset;
    public float duration = 0.6f;
    public bool IsOpen { get; private set; }

    float t = -1f, done;
    void Awake() { foreach (var c in enableOnOpen) if (c) c.enabled = false; }

    public void Open()
    {
        if (IsOpen) return;
        IsOpen = true; t = 0f; done = 0f;
        foreach (var c in disableOnOpen) if (c) c.enabled = false;
        foreach (var c in enableOnOpen) if (c) c.enabled = true;
    }

    void Update()
    {
        if (t < 0f || t >= 1f) return;
        t = Mathf.Min(1f, t + Time.deltaTime / Mathf.Max(0.01f, duration));
        float e = t * t * (3f - 2f * t);                      // Ease In Out
        float d = e - done; done = e;
        foreach (var s in swing) if (s) s.RotateAround(hinge, hingeAxis, swingAngle * d);
        foreach (var s in slide) if (s) s.position += slideOffset * d;
    }
}
