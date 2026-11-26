using System.Collections.Generic;
using TMPro;
using UnityEngine;

/*
 Juice : onomatopées BD, éclats de particules, secousses d'écran, traits (corde ratée, grappin doré).
 Tout est en temps réel (unscaled) pour rester animé pendant les ralentis.
*/
public class OutFx : MonoBehaviour
{
    static OutFx instance;
    public static float ShakeAmount;

    class Bit { public Transform t; public Vector2 v; public float life, max; public SpriteRenderer sr; }
    class PopText { public Transform t; public float life; public float baseScale; }
    class LineFx { public LineRenderer lr; public float life, max; }

    readonly List<Bit> bits = new();
    readonly List<PopText> pops = new();
    readonly List<LineFx> lines = new();

    void Awake() => instance = this;

    public static void Shake(float amount) => ShakeAmount = Mathf.Max(ShakeAmount, amount);

    // Onomatopée façon BD : texte Bangers penché, contour noir, ombre dure, qui « pop »
    public static void Pop(string text, Vector3 pos, Color color, float size)
    {
        if (instance == null) return;
        var root = new GameObject("Pop " + text).transform;
        root.SetParent(instance.transform, false);
        root.position = new Vector3(pos.x, pos.y, 0);
        root.rotation = Quaternion.Euler(0, 0, Random.Range(-12f, 12f));
        var shadow = OutArt.WorldText(text, root, new Vector2(.12f, -.12f), size, OutArt.Black, 40);
        shadow.outlineWidth = .3f;
        var t = OutArt.WorldText(text, root, Vector2.zero, size, color, 41);
        t.outlineWidth = .3f;
        root.localScale = Vector3.zero;
        instance.pops.Add(new PopText { t = root, life = 0, baseScale = 1 });
    }

    public static void Burst(Vector3 pos, Color color, int n)
    {
        if (instance == null) return;
        for (int i = 0; i < n; i++) {
            var sr = OutArt.Box("éclat", instance.transform, pos, Vector2.one * Random.Range(.12f, .25f), color, 30);
            OutArt.Box("contour", sr.transform, Vector2.zero, Vector2.one * 1.5f, OutArt.Black, 29);
            float a = Random.Range(0f, Mathf.PI * 2);
            instance.bits.Add(new Bit {
                t = sr.transform, sr = sr,
                v = new Vector2(Mathf.Cos(a), Mathf.Abs(Mathf.Sin(a)) + .3f) * Random.Range(4f, 9f),
                max = Random.Range(.35f, .6f)
            });
        }
    }

    public static void Line(Vector2 a, Vector2 b, Color color, float duration, float width = .09f)
    {
        if (instance == null) return;
        var lr = new GameObject("trait").AddComponent<LineRenderer>();
        lr.transform.SetParent(instance.transform, false);
        lr.sharedMaterial = OutArt.SpriteMaterial;
        lr.startWidth = lr.endWidth = width;
        lr.startColor = lr.endColor = color;
        lr.positionCount = 2; lr.SetPosition(0, a); lr.SetPosition(1, b);
        lr.sortingOrder = 25;
        instance.lines.Add(new LineFx { lr = lr, max = duration });
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        ShakeAmount = Mathf.MoveTowards(ShakeAmount, 0, dt * 1.5f);

        for (int i = pops.Count - 1; i >= 0; i--) {
            var p = pops[i]; p.life += dt;
            float s = p.life < .12f ? Mathf.Lerp(0, 1.25f, p.life / .12f) : Mathf.Lerp(1.25f, 1f, (p.life - .12f) / .1f);
            p.t.localScale = Vector3.one * s;
            p.t.position += Vector3.up * dt * .8f;
            if (p.life > .75f) { Destroy(p.t.gameObject); pops.RemoveAt(i); }
        }
        for (int i = bits.Count - 1; i >= 0; i--) {
            var b = bits[i]; b.life += Time.deltaTime;
            b.v.y -= 25f * Time.deltaTime;
            b.t.position += (Vector3)(b.v * Time.deltaTime);
            b.t.Rotate(0, 0, 400 * Time.deltaTime);
            if (b.life > b.max) { Destroy(b.t.gameObject); bits.RemoveAt(i); }
        }
        for (int i = lines.Count - 1; i >= 0; i--) {
            var l = lines[i]; l.life += dt;
            if (l.life > l.max) { Destroy(l.lr.gameObject); lines.RemoveAt(i); }
        }
    }

    public static void ClearAll()
    {
        if (instance == null) return;
        foreach (Transform c in instance.transform) Destroy(c.gameObject);
        instance.bits.Clear(); instance.pops.Clear(); instance.lines.Clear();
    }
}
