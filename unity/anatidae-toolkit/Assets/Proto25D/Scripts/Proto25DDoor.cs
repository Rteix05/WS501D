/*
 Prototype 2,5D — porte entre deux couloirs de jeu (chambre -> couloir).
 Quand un jouet dépasse « triggerAlong » sur le couloir de jeu d'origine, l'écran fond au noir,
 TOUS les jouets sont placés au départ du niveau suivant (qui devient le point de reprise) et la caméra suit.
*/
using UnityEngine;

public class Proto25DDoor : MonoBehaviour
{
    public Proto25DPlayer player;    // ancien champ (un seul joueur), gardé pour compatibilité
    public Proto25DCamera cam;       // ancienne caméra (optionnelle)
    public Vector3 depthAxis = Vector3.forward;
    public float fromDepth;          // profondeur du couloir de jeu d'origine
    public float triggerAlong;       // abscisse (le long de player.right) de la porte
    public Vector3 target;           // départ du niveau suivant
    public string label = "Le couloir";

    float fade; bool moving;

    void Update()
    {
        if (!moving)
            foreach (var p in Proto25DPlayer.All)
            {
                Vector3 pos = p.transform.position;
                bool inFromLane = Mathf.Abs(Vector3.Dot(pos, depthAxis) - fromDepth) < 0.3f;
                if (inFromLane && Vector3.Dot(pos, p.right) > triggerAlong) { moving = true; break; }
            }
        if (moving)
        {
            fade += Time.deltaTime * 4f;
            if (fade >= 1f)
            {
                int i = 0;
                foreach (var p in Proto25DPlayer.All) p.TeleportTo(target - p.right * 0.12f * i++, true);
                if (cam && cam.isActiveAndEnabled) cam.Snap();
                if (ToyCameraManager.Instance) ToyCameraManager.Instance.OnPlayersWarped();
                moving = false;
            }
        }
        else fade = Mathf.Max(0, fade - Time.deltaTime * 2.5f);
    }

    void OnGUI()
    {
        if (fade <= 0) return;
        var c = GUI.color; GUI.color = new Color(0, 0, 0, Mathf.Clamp01(fade));
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = new Color(1, 1, 1, Mathf.Clamp01(fade));
        var st = new GUIStyle(GUI.skin.label) { fontSize = 42, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        GUI.Label(new Rect(0, 0, Screen.width, Screen.height), label, st);
        GUI.color = c;
    }
}
