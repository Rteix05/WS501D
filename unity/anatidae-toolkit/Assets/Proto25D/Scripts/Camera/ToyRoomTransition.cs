/*
 ToyRoomTransition — courtes cinématiques de passage d'une pièce à l'autre (11/12/2026).
 Quand le premier jouet franchit une porte (chambre > couloir de l'étage, pied de l'escalier > couloir du bas,
 couloir du bas > cuisine, cuisine > salon, salon > jardin), la caméra quitte la vue de jeu et le suit de près,
 de côté : elle l'attend devant le passage, le regarde le franchir puis l'accompagne dans la nouvelle pièce,
 avec des bandes noires et le nom de la pièce. Environ 2,6 s, puis retour en douceur à la caméra de jeu.
 • Le joueur garde la main ; s'il ne touche à rien, une petite poussée l'aide à franchir le seuil.
 • Personne n'est éliminé et le défilement attend pendant ce temps (même drapeau que les boss).
 • Une fois par passage et par session. Pas en mode OUT! (versus), où le rythme prime.
 • Chambre > couloir (17/12/2026) : la cinématique part dès l'arrivée sur le toboggan et conduit le jouet elle-même :
   il glisse, atterrit, passe la porte (ToyLaneDoor, sans téléportation) et avance jusqu'au tapis (xReprise), où l'on reprend la main.
 Abscisses en X de Blender (le long de la maison), hauteurs en Y de Unity.
*/
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ToyRoomTransition : MonoBehaviour
{
    [System.Serializable]
    public class Passage
    {
        public string titre = "LA PIÈCE";
        public string sousTitre = "";
        [Tooltip("X (Blender) de la porte : la cinématique part quand un jouet le dépasse")] public float x = 0f;
        [Tooltip("Au-delà de ce X, trop tard (on ne la joue plus)")] public float xMax = 1f;
        public float hauteurMin = -9f, hauteurMax = 9f;
        [Tooltip("Passage dans la profondeur (porte de la chambre, ToyLaneDoor) : Y de Blender entre ces deux valeurs")] public bool profondeur;
        public float profondeurMin = 0f, profondeurMax = 9f;
        [Tooltip("Petite poussée vers l'avant si le joueur ne touche à rien")] public bool aide = true;
        [Tooltip("Porte dans la profondeur : cadrage quand le jouet s'enfonce vers le couloir suivant (côté, hauteur, recul)")] public bool suitPorte;
        public Vector3 cameraPorte = new Vector3(0.18f, 0.12f, 0.42f);
        [Tooltip("Y de Blender des deux couloirs de jeu (départ, arrivée) pour suivre la porte")] public float voieDepart = 0.38f, voieArrivee = 2.15f;
        [Tooltip("Caméra au début : côté (+ = devant le jouet), hauteur, recul (m)")] public Vector3 cameraDebut = new Vector3(0.45f, 0.05f, 0.50f);
        [Tooltip("Caméra à la fin : côté, hauteur, recul (m)")] public Vector3 cameraFin = new Vector3(-0.30f, 0.16f, 0.72f);
        public float duree = 2.6f;
        [Tooltip("> 0 : la cinématique conduit le jouet et ne rend la main qu'une fois ce X (Blender) dépassé dans le couloir d'arrivée")] public float xReprise = 0f;
    }

    public bool actif = true;
    public List<Passage> passages = Defaults();
    [Tooltip("Petite poussée vers l'avant (s) au début, si le joueur ne touche à rien")] public float aideDuree = 1.1f;
    public float fov = 42f;

    static readonly HashSet<string> seen = new HashSet<string>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { seen.Clear(); Playing = false; }
    public static bool Playing { get; private set; }

    Passage current; float bars, title; Vector3 camSmooth; bool camInit;
    GUIStyle big, small;

    public static List<Passage> Defaults() => new List<Passage>
    {
        // la porte de la chambre : le jouet s'enfonce dans la profondeur (ToyLaneDoor), la caméra le suit par-derrière
        // dès le toboggan (piste de voitures) : on voit le jouet glisser, aller à la porte puis s'enfoncer dans le couloir
        new Passage { titre = "LE COULOIR DE L'ÉTAGE", sousTitre = "Sortir de la chambre sans bruit…", x = 6.45f, xReprise = 8.3f, xMax = 7.9f, hauteurMin = 0.12f, hauteurMax = 1.4f,
                      profondeur = true, profondeurMin = 0.2f, profondeurMax = 0.6f, aide = true, suitPorte = true,
                      cameraDebut = new Vector3(0.30f, 0.12f, 0.55f), cameraFin = new Vector3(0.05f, 0.08f, 0.45f), cameraPorte = new Vector3(0.20f, 0.12f, 0.40f), duree = 5.0f },
        new Passage { titre = "LE COULOIR DU BAS", sousTitre = "Le carton des dons attend près de l'entrée.", x = 15.05f, xMax = 17.6f, hauteurMin = -2.75f, hauteurMax = -2.2f,
                      cameraDebut = new Vector3(0.40f, 0.20f, 0.55f), cameraFin = new Vector3(-0.30f, 0.12f, 0.75f) },
        new Passage { titre = "LA CUISINE", sousTitre = "Ça sent les croquettes… et le chat.", x = 29.05f, xMax = 30.8f, hauteurMin = -2.75f, hauteurMax = -1.6f },
        new Passage { titre = "LE SALON", sousTitre = "L'aube pointe par la baie vitrée.", x = 43.6f, xMax = 45.4f, hauteurMin = -2.75f, hauteurMax = 1.2f },
        new Passage { titre = "LE JARDIN", sousTitre = "Dehors ! Encore un effort avant le lever du jour.", x = 59.7f, xMax = 61.6f, hauteurMin = -3.2f, hauteurMax = 1.2f,
                      cameraDebut = new Vector3(0.50f, 0.10f, 0.60f), cameraFin = new Vector3(-0.35f, 0.22f, 0.90f), duree = 2.9f },
    };

    void Update()
    {
        if (!actif || Playing || ToyBoss.CinematicPlaying || ToyScreens.InLobby || !Application.isPlaying) return;
        var party = ToyPartyManager.Instance;
        if (party && party.mode == ToyPartyManager.Mode.OutVersus) return;
        foreach (var pl in Proto25DPlayer.All)
        {
            if (!pl || !pl.gameObject.activeInHierarchy) continue;
            float bx = -pl.transform.position.x, h = pl.transform.position.y;
            foreach (var ps in passages)
            {
                if (seen.Contains(ps.titre) || bx < ps.x || bx > ps.xMax || h < ps.hauteurMin || h > ps.hauteurMax) continue;
                float by = -pl.transform.position.z;
                if (ps.profondeur && (by < ps.profondeurMin || by > ps.profondeurMax)) continue;
                seen.Add(ps.titre);
                StartCoroutine(Play(ps, pl));
                return;
            }
        }
    }

    IEnumerator Play(Passage ps, Proto25DPlayer pl)
    {
        Playing = true; ToyBoss.CinematicPlaying = true; current = ps; camInit = false;
        float t = 0f, dur = Mathf.Max(1f, ps.duree);
        bool drive = ps.xReprise > 0f; float reachedAt = -1f;           // conduite jusqu'au tapis
        float stuckT = 0f, lastBx = -pl.transform.position.x;
        while (pl && (drive ? (reachedAt < 0f || t - reachedAt < 0.5f) && t < 15f : t < dur))
        {
            t += Time.deltaTime;
            if (drive)
            {
                bool there = -pl.transform.position.z > ps.voieArrivee - 0.08f && -pl.transform.position.x >= ps.xReprise;
                if (there && reachedAt < 0f) reachedAt = t;
                Proto25DPlayer.CineAssist = reachedAt < 0f ? 1f : 0f; Proto25DPlayer.CineLock = reachedAt < 0f;
                // bloqué par un petit obstacle (multiprise du couloir) : le jouet saute tout seul
                float bxNow = -pl.transform.position.x;
                stuckT = reachedAt < 0f && pl.controllable && pl.IsGrounded && bxNow - lastBx < 0.004f ? stuckT + Time.deltaTime : 0f; lastBx = bxNow;
                if (stuckT > 0.25f) { pl.cineJumpUntil = Time.time + 0.12f; stuckT = -0.6f; }
            }
            else Proto25DPlayer.CineAssist = ps.aide && t < aideDuree && pl.IsGrounded ? 1f : 0f;
            float u = Mathf.SmoothStep(0f, 1f, drive ? Mathf.Clamp01(t / 4.5f) : t / dur);
            Vector3 R = pl.right, D = pl.depth, up = Vector3.up;
            Vector3 focus = pl.transform.position + up * 0.07f;
            Vector3 o = Vector3.Lerp(ps.cameraDebut, ps.cameraFin, u);
            if (ps.suitPorte)
            {
                float by = -pl.transform.position.z;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ps.voieDepart + 0.05f, ps.voieDepart + 0.6f, by));
                o = Vector3.Lerp(o, ps.cameraPorte, k);
                if (!drive && by > ps.voieArrivee - 0.08f && t < dur - 0.9f) t = dur - 0.9f;      // arrivé dans le couloir : on termine
            }
            Vector3 target = focus + R * o.x + up * o.y - D * o.z;
            camSmooth = camInit ? Vector3.Lerp(camSmooth, target, 1f - Mathf.Exp(-Time.deltaTime * 8f)) : target; camInit = true;
            ToyCameraBlender34.CinePos = camSmooth;
            ToyCameraBlender34.CineRot = Quaternion.LookRotation(focus + R * 0.04f - camSmooth, up);
            ToyCameraBlender34.CineFov = fov;
            float left = drive ? (reachedAt < 0f ? 9f : 0.5f - (t - reachedAt)) : dur - t;   // temps avant la fin
            float w = Mathf.Clamp01(t / 0.35f) * Mathf.Clamp01(left / 0.45f);
            ToyCameraBlender34.CineWeight = Mathf.SmoothStep(0f, 1f, w);
            bars = Mathf.Clamp01(t / 0.3f) * Mathf.Clamp01(left / 0.35f);
            title = Mathf.Clamp01((t - 0.35f) / 0.3f) * Mathf.Clamp01((left - 0.3f) / 0.3f);
            yield return null;
        }
        Stop();
    }

    void Stop()
    {
        Proto25DPlayer.CineAssist = 0f; Proto25DPlayer.CineLock = false;
        ToyCameraBlender34.CineWeight = 0f;
        if (Playing) ToyBoss.CinematicPlaying = false;
        Playing = false; bars = 0f; title = 0f; current = null;

    }

    void OnDisable() { if (Playing) Stop(); }

    /// Nouvelle partie (game over) : les passages se rejouent.
    public static void ResetSeen() => seen.Clear();

    void OnGUI()
    {
        if (current == null || bars <= 0f || !ToyScreens.InGame) return;   // jamais par-dessus les menus (fin, nom, pause)
        float H = Screen.height, W = Screen.width, bh = H * 0.10f * bars;
        var old = GUI.color;
        GUI.color = Color.black;
        GUI.DrawTexture(new Rect(0, 0, W, bh), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0, H - bh, W, bh), Texture2D.whiteTexture);
        if (big == null) { big = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, font = Resources.Load<Font>("UI/Polices/Bungee"), clipping = TextClipping.Overflow }; small = new GUIStyle(big) { font = Resources.Load<Font>("UI/Polices/Archivo-Bold") }; }
        big.fontSize = Mathf.RoundToInt(H * 0.06f); small.fontSize = Mathf.RoundToInt(H * 0.028f);
        float slide = (1f - title) * W * 0.05f;
        GUI.color = new Color(0f, 0f, 0f, title * 0.6f);
        GUI.Label(new Rect(W * 0.06f + slide + 3, H * 0.70f + 3, W, H * 0.09f), current.titre, big);
        GUI.color = new Color(1f, 0.86f, 0.35f, title);
        GUI.Label(new Rect(W * 0.06f + slide, H * 0.70f, W, H * 0.09f), current.titre, big);
        GUI.color = new Color(1f, 1f, 1f, title);
        GUI.Label(new Rect(W * 0.06f + slide, H * 0.785f, W, H * 0.05f), current.sousTitre, small);
        GUI.color = old;
    }
}
