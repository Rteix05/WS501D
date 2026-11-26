using UnityEngine;

/*
 Podium de l'écran de victoire : le skin du gagnant en grand, bras levés, sur fond de rayons BD.
 Construit loin du circuit (Spot) ; OutGame y place la caméra pendant l'écran de résultats.
*/
public class OutVictory : MonoBehaviour
{
    public static readonly Vector2 Spot = new(-500f, 0f);
    const float Scale = 4f;

    Transform root, character;
    OutSkinRig rig;
    float nextPop;

    public void Show(OutSkinId skin, Color color)
    {
        Hide();
        root = new GameObject("Podium").transform;
        root.SetParent(transform, false);
        root.position = Spot;

        // fond jaune + rayons en éventail + trame rouge
        OutArt.Box("Fond", root, new Vector2(4f, 3f), new Vector2(60f, 30f), OutArt.Yellow, -30);
        var rayColor = OutArt.Hex("#FFD000");
        for (int i = 0; i < 12; i++) {
            var ray = OutArt.Box("Rayon", root, Vector2.zero, new Vector2(60f, 1.6f), rayColor, -29);
            ray.transform.localPosition = new Vector3(0f, 2.5f, 0f);
            ray.transform.localRotation = Quaternion.Euler(0, 0, i * 15f);
        }
        var dots = OutArt.SpriteObj("Trame", root, OutArt.Halftone, new Vector2(-1f, 6f), 1.6f, OutArt.Red, -27);
        dots.transform.localRotation = Quaternion.Euler(0, 0, 180);

        // podium « 1 »
        OutArt.OutlinedBox("Podium", root, new Vector2(0f, -1.2f), new Vector2(7f, 2.4f), OutArt.White, 45, .15f, .3f);
        OutArt.WorldText("1", root, new Vector2(0f, -1.25f), 2.4f, OutArt.Red, 46);

        // le gagnant, ×4
        character = new GameObject("Gagnant").transform;
        character.SetParent(root, false);
        character.localScale = Vector3.one * Scale;
        rig = OutSkins.Build(skin, character, color, 50);
        nextPop = Time.unscaledTime + .8f;
    }

    public void Hide()
    {
        if (root != null) Destroy(root.gameObject);
        root = null; character = null; rig = null;
    }

    void Update()
    {
        if (character == null) return;
        float t = Time.unscaledTime;
        // petit rebond et bras levés en V (avec une légère oscillation)
        character.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(t * 3f)) * .35f, 0f);
        float wave = Mathf.Sin(t * 6f) * 10f;
        rig.armL.localRotation = Quaternion.Euler(0, 0, -150f + wave);
        rig.armR.localRotation = Quaternion.Euler(0, 0, 150f - wave);
        rig.legL.localRotation = Quaternion.Euler(0, 0, -8f);
        rig.legR.localRotation = Quaternion.Euler(0, 0, 8f);

        if (t >= nextPop) {
            string[] words = { "YEAH!", "OUT!", "BOOM!" };
            OutFx.Pop(words[Random.Range(0, words.Length)], (Vector3)Spot + new Vector3(Random.Range(-2.5f, 2.5f), 7.2f, 0f), OutArt.White, 1.6f);
            nextPop = t + 1.4f;
        }
    }
}
