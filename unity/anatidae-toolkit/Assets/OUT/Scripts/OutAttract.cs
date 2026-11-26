using UnityEngine;

/*
 Scène animée de la page d'accueil (attract mode) : les 4 persos courent sur place devant des rayons BD,
 la ville rouge défile, de temps en temps l'un d'eux saute en vrille. Construite loin du circuit (Spot) ;
 OutGame y place la caméra pendant l'écran d'accueil et affiche le logo, le slogan et le QR code par-dessus.
*/
public class OutAttract : MonoBehaviour
{
    public static readonly Vector2 Spot = new(-1500f, 0f);
    public static readonly Vector3 CameraPos = new(Spot.x, Spot.y + 3.2f, -10f);
    public const float CameraSize = 6f;
    const float RunnerScale = 2.1f;

    class Runner { public Transform root, visual; public OutSkinRig rig; public float phase, jumpAt, jumpT; public float baseX; }

    Transform root, rays, city;
    readonly Runner[] runners = new Runner[4];
    readonly System.Collections.Generic.List<Transform> lines = new();

    public void Show()
    {
        if (root != null) return;
        root = new GameObject("Accueil").transform;
        root.SetParent(transform, false);
        root.position = Spot;

        // fond jaune + rayons qui tournent + trames
        OutArt.Box("Fond", root, new Vector2(0, 3), new Vector2(80, 40), OutArt.Yellow, -40);
        rays = new GameObject("Rayons").transform; rays.SetParent(root, false); rays.localPosition = new Vector3(0, 4.5f, 0);
        for (int i = 0; i < 12; i++) {
            var r = OutArt.Box("Rayon", rays, Vector2.zero, new Vector2(70f, 2.2f), OutArt.Hex("#FFD000"), -39);
            r.transform.localRotation = Quaternion.Euler(0, 0, i * 15f);
        }
        foreach (var (p, rot) in new[] { (new Vector2(-9f, 8f), 180f), (new Vector2(9.5f, 7f), 180f) }) {
            var t = OutArt.SpriteObj("Trame", root, OutArt.Halftone, p, 1.3f, OutArt.Red, -37);
            t.transform.localRotation = Quaternion.Euler(0, 0, rot);
        }

        // ville rouge qui défile derrière les coureurs
        city = new GameObject("Ville").transform; city.SetParent(root, false);
        float x = -24f;
        while (x < 24f) {
            float w = Random.Range(2.5f, 5f), h = Random.Range(2.5f, 6f);
            var b = OutArt.OutlinedBox("Immeuble", city, new Vector2(x + w / 2f, h / 2f), new Vector2(w, h), OutArt.Red, -34, .1f, 0);
            for (float wy = h / 2f - .8f; wy > -h / 2f + .6f; wy -= 1f)
                for (float wx = -w / 2f + .6f; wx < w / 2f - .4f; wx += .9f)
                    if (Random.value < .5f) OutArt.Box("fenêtre", b, new Vector2(wx, wy), new Vector2(.25f, .38f), OutArt.Black, -33);
            x += w + Random.Range(.1f, .6f);
        }

        // sol noir avec liseré blanc
        OutArt.Box("Sol", root, new Vector2(0, -10f), new Vector2(80, 20), OutArt.Black, -20);
        OutArt.Box("Liseré", root, new Vector2(0, -.08f), new Vector2(80, .1f), OutArt.White, -19);

        // les 4 coureurs, décalés comme dans une course
        float[] xs = { 4.5f, 1.2f, -2.2f, -5.6f };
        for (int i = 0; i < 4; i++) {
            var r = new Runner { baseX = xs[i], phase = i * 1.3f, jumpAt = Time.unscaledTime + 1.5f + i * 1.7f };
            r.root = new GameObject("Coureur " + (i + 1)).transform; r.root.SetParent(root, false);
            r.root.localPosition = new Vector3(xs[i], 0, 0);
            r.visual = new GameObject("Visuel").transform; r.visual.SetParent(r.root, false);
            r.visual.localScale = Vector3.one * RunnerScale;
            r.rig = OutSkins.Build((OutSkinId)i, r.visual, OutArt.PlayerColors[i], 10 + i * 10);
            runners[i] = r;
        }
        // traits de vitesse
        for (int i = 0; i < 14; i++) {
            var l = OutArt.Box("Trait", root, new Vector2(Random.Range(-14f, 14f), Random.Range(.5f, 7f)), new Vector2(Random.Range(1.5f, 4f), .08f), OutArt.White, -30).transform;
            lines.Add(l);
        }
    }

    public void Hide()
    {
        if (root != null) Destroy(root.gameObject);
        root = null; lines.Clear();
    }

    void Update()
    {
        if (root == null) return;
        float t = Time.unscaledTime, dt = Time.unscaledDeltaTime;
        rays.localRotation = Quaternion.Euler(0, 0, t * 8f);

        // la ville et les traits défilent vers la gauche
        foreach (Transform b in city) {
            var p = b.localPosition; p.x -= 3f * dt;
            if (p.x < -26f) p.x += 50f;
            b.localPosition = p;
        }
        foreach (var l in lines) {
            var p = l.localPosition; p.x -= 22f * dt;
            if (p.x < -16f) { p.x = 16f; p.y = Random.Range(.5f, 7f); }
            l.localPosition = p;
        }

        foreach (var r in runners) {
            if (r == null) continue;
            r.phase += dt * 11f;
            float s = Mathf.Sin(r.phase);
            // saut en vrille de temps en temps
            float y = 0f, spin = 0f;
            if (t >= r.jumpAt) { r.jumpT += dt; if (r.jumpT > .8f) { r.jumpT = 0; r.jumpAt = t + Random.Range(3f, 6f); } }
            if (r.jumpT > 0) {
                float k = r.jumpT / .8f;
                y = Mathf.Sin(k * Mathf.PI) * 3.2f;
                spin = -360f * Mathf.SmoothStep(0, 1, k);
                Pose(r, 110, 80, 150, -150);
            }
            else {
                y = Mathf.Abs(Mathf.Cos(r.phase)) * .18f;   // rebond de course
                Pose(r, s * 55, -s * 55, -s * 65, s * 65);
            }
            r.root.localPosition = new Vector3(r.baseX + Mathf.Sin(t * .7f + r.baseX) * .6f, y, 0);
            // rotation autour du centre du corps
            var rot = Quaternion.Euler(0, 0, spin + (r.jumpT > 0 ? 0 : -14f));
            r.visual.localRotation = rot;
            Vector3 c = new Vector3(0, .7f * RunnerScale, 0);
            r.visual.localPosition = c - rot * c;
        }
    }

    static void Pose(Runner r, float legL, float legR, float armL, float armR)
    {
        r.rig.legL.localRotation = Quaternion.Euler(0, 0, legL);
        r.rig.legR.localRotation = Quaternion.Euler(0, 0, legR);
        r.rig.armL.localRotation = Quaternion.Euler(0, 0, armL);
        r.rig.armR.localRotation = Quaternion.Euler(0, 0, armR);
    }
}
