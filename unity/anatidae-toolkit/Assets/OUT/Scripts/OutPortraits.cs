using UnityEngine;

/*
 Portraits des skins pour l'interface (HUD, sélection, mini-dialogues).
 Chaque place (0 à 3) a son personnage, construit loin du circuit et filmé (tête et buste) par une petite caméra
 qui rend dans une RenderTexture, sur fond de la couleur du joueur. L'UI l'affiche avec une RawImage.
*/
public class OutPortraits : MonoBehaviour
{
    const int Size = 256;

    class Slot
    {
        public Transform root, visual;
        public Camera cam;
        public RenderTexture rt;
        public OutSkinId skin;
        public bool built;
        public OutSkinRig rig;
    }

    readonly Slot[] slots = new Slot[4];

    public Texture Get(int i) => Ensure(i).rt;

    // Construit (ou reconstruit si le skin a changé) le personnage de la place i
    public void Set(int i, OutSkinId skin)
    {
        var s = Ensure(i);
        if (s.built && s.skin == skin) return;
        if (s.visual != null) Destroy(s.visual.gameObject);
        s.visual = new GameObject("Visuel").transform;
        s.visual.SetParent(s.root, false);
        s.rig = OutSkins.Build(skin, s.visual, OutArt.PlayerColors[i], 0);
        // pose « portrait » : bras un peu écartés
        s.rig.armL.localRotation = Quaternion.Euler(0, 0, -20);
        s.rig.armR.localRotation = Quaternion.Euler(0, 0, 25);
        s.skin = skin; s.built = true;
    }

    Slot Ensure(int i)
    {
        if (slots[i] != null) return slots[i];
        var s = new Slot();
        s.root = new GameObject("Portrait " + (i + 1)).transform;
        s.root.SetParent(transform, false);
        s.root.position = new Vector3(-900f - i * 30f, 0f, 0f);   // loin du circuit et du podium
        s.rt = new RenderTexture(Size, Size, 16) { name = "Portrait " + (i + 1) };
        s.rt.Create();
        var camGo = new GameObject("Caméra portrait");
        camGo.transform.SetParent(s.root, false);
        camGo.transform.localPosition = new Vector3(.08f, 1.12f, -10f);   // cadré sur la tête et le buste
        s.cam = camGo.AddComponent<Camera>();
        s.cam.orthographic = true;
        s.cam.orthographicSize = .72f;
        s.cam.clearFlags = CameraClearFlags.SolidColor;
        s.cam.backgroundColor = OutArt.PlayerColors[i];
        s.cam.targetTexture = s.rt;
        s.cam.depth = -10;
        slots[i] = s;
        return s;
    }

    void Update()
    {
        // petite respiration pour que les portraits vivent un peu
        for (int i = 0; i < slots.Length; i++) {
            var s = slots[i];
            if (s == null || s.visual == null) continue;
            s.visual.localScale = new Vector3(1f, 1f + Mathf.Sin(Time.unscaledTime * 2.5f + i) * .025f, 1f);
        }
    }
}
