/*
 ToyDemo — niveau démo (11/12/2026) : la chambre, avec les explications posées dans le niveau.
 On le lance depuis l'écran titre (« DÉMO : APPRENDRE À JOUER »). La chambre suit déjà l'ordre du tutoriel du level design
 (N1-CHAMBRE-LD : bac → briques → dominos → lit → mobile d'avions → bureau → commode → piste → porte), alors chaque zone
 reçoit son panneau : une bulle façon BD accrochée au décor, avec la commande à faire (borne, clavier, téléphone).
 Le compte à rebours est arrêté pendant la démo. Quand on passe la porte, « TU SAIS TOUT ! » puis retour à l'écran titre.
 Les textes et les positions (X Blender) se règlent dans l'Inspector de OUT_Demo pendant le Play, ou ci-dessous.
*/
using UnityEngine;

public class ToyDemo : MonoBehaviour
{
    public static bool Active;

    [System.Serializable]
    public class Panneau
    {
        public string titre, texte, touche;
        [Tooltip("Zone (X Blender) où le panneau s'affiche")] public float x0, x1;
        [Tooltip("X Blender où la bulle est accrochée")] public float ancre;
        [Tooltip("Hauteur minimale de la bulle (m)")] public float hauteur = 0.25f;
    }

    public float voie = 0.38f;                 // Y Blender de la voie de la chambre
    public float xFin = 8.2f;                  // après la porte : démo finie
    public Panneau[] panneaux =
    {
        new Panneau { titre = "COURIR",        touche = "JOYSTICK ◀ ▶   (Q D ou flèches)", texte = "Le carton des dons arrive à l'aube.\nFile vers la droite : la porte est au bout de la chambre.", x0 = -1f,  x1 = 0.62f, ancre = 0.45f, hauteur = 0.22f },
        new Panneau { titre = "SAUTER",        touche = "B1   (F ou Espace)",               texte = "Maintiens B1 pour sauter plus haut.\nEn l'air, B1 encore : double saut !",                  x0 = 0.62f, x1 = 1.19f, ancre = 0.95f, hauteur = 0.32f },
        new Panneau { titre = "GLISSER",       touche = "BAS   (S ou ↓)",                   texte = "En courant, glisse sous le tunnel\ndu château de dominos.",                         x0 = 1.19f, x1 = 1.88f, ancre = 1.50f, hauteur = 0.28f },
        new Panneau { titre = "DEUX CHEMINS",  touche = "",                                 texte = "Sur le lit c'est plus rapide,\ndessous c'est plus sûr. À toi de voir !",          x0 = 1.88f, x1 = 3.40f, ancre = 2.60f, hauteur = 0.55f },
        new Panneau { titre = "SAUT DE MUR",   touche = "B1 contre un mur",                 texte = "Collé à un mur en l'air, saute :\ntu rebondis de l'autre côté.",                 x0 = 3.40f, x1 = 3.95f, ancre = 3.65f, hauteur = 0.55f },
        new Panneau { titre = "GRAPPIN",       touche = "B2 maintenu   (G ou Maj)",         texte = "Accroche-toi au mobile d'avions, balance-toi,\npuis lâche B2 en haut pour t'envoler.", x0 = 3.95f, x1 = 4.60f, ancre = 4.25f, hauteur = 0.70f },
        new Panneau { titre = "LES CLÉS",      touche = "",                                 texte = "Ramasse les clés : chacune vaut 250 points.\nLes ♥ en haut à gauche, ce sont tes vies.", x0 = 4.60f, x1 = 5.80f, ancre = 5.15f, hauteur = 0.65f },
        new Panneau { titre = "BOOST",         touche = "B3   (H ou Ctrl)",                 texte = "Un coup de clé dans le dos :\nune pointe de vitesse pour filer.",                  x0 = 5.80f, x1 = 6.55f, ancre = 6.15f, hauteur = 1.35f },
        new Panneau { titre = "LE TOBOGGAN",   touche = "",                                 texte = "Laisse-toi glisser sur la piste :\nla porte t'emmène dans le couloir.",            x0 = 6.55f, x1 = 7.60f, ancre = 7.00f, hauteur = 1.30f },
    };

    int current = -1; float since; float endAt = -1f; int hp = -1; float hurtTip = -9f;
    readonly System.Collections.Generic.Dictionary<string, GUIStyle> styles = new System.Collections.Generic.Dictionary<string, GUIStyle>();
    static readonly Color Panel = new Color(.13f, .11f, .24f, .95f), Edge = new Color(.38f, .33f, .6f, 1f), Gold = new Color(1f, .8f, .2f), Teal = new Color(.1f, .75f, .65f), Pink = new Color(1f, .3f, .62f), Lilac = new Color(.82f, .78f, 1f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (FindFirstObjectByType<ToyDemo>()) return;
        var d = new GameObject("OUT_Demo").AddComponent<ToyDemo>(); DontDestroyOnLoad(d.gameObject);
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => { if (d && m == UnityEngine.SceneManagement.LoadSceneMode.Single) { d.current = -1; d.endAt = -1f; d.hp = -1; d.hurtTip = -9f; } };
    }

    Proto25DPlayer Lead() { Proto25DPlayer l = null; foreach (var p in Proto25DPlayer.All) if (p && (!l || -p.transform.position.x > -l.transform.position.x)) l = p; return l; }

    void Update()
    {
        if (!Active || !ToyScreens.InGame) return;
        var l = Lead(); if (!l) return;
        float x = -l.transform.position.x;
        int n = -1; for (int i = 0; i < panneaux.Length; i++) if (x >= panneaux[i].x0 && x < panneaux[i].x1) n = i;
        if (n != current) { current = n; since = Time.time; }
        if (hp >= 0 && l.hp < hp) hurtTip = Time.time;
        hp = l.hp;
        if (x > xFin && endAt < 0) endAt = Time.time;
        if (endAt > 0 && Time.time - endAt > 6f) { endAt = -1; ToyScreens.BackToTitle(); }
    }

    GUIStyle St(int size, Color c, TextAnchor a = TextAnchor.MiddleCenter)
    {
        string k = size + "|" + c + "|" + a;
        if (!styles.TryGetValue(k, out var s)) { s = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = FontStyle.Bold, alignment = a, wordWrap = false, clipping = TextClipping.Overflow }; s.normal.textColor = c; styles[k] = s; }
        return s;
    }
    static void Box(Rect r, Color fill, float radius, Color edge, float bw = 3f)
    {
        GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, fill, Vector4.zero, new Vector4(radius, radius, radius, radius));
        if (bw > 0) GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, edge, new Vector4(bw, bw, bw, bw), new Vector4(radius, radius, radius, radius));
    }
    void Outlined(Rect r, string s, int size, Color c, TextAnchor a = TextAnchor.MiddleCenter)
    {
        var o = new Color(.06f, .04f, .14f, 1f);
        foreach (var d in new[] { new Vector2(-3, 0), new Vector2(3, 0), new Vector2(0, -3), new Vector2(0, 3), new Vector2(-2, -2), new Vector2(2, 2), new Vector2(-2, 2), new Vector2(2, -2) })
            GUI.Label(new Rect(r.x + d.x, r.y + d.y, r.width, r.height), s, St(size, o, a));
        GUI.Label(r, s, St(size, c, a));
    }

    void OnGUI()
    {
        if (!Active || !ToyScreens.InGame) return;
        var cam = Camera.main; if (!cam) return;
        float k = Screen.height / 1080f; var m0 = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1)); float W = Screen.width / k;

        // badge « DÉMO » sous le compte à rebours
        var badge = new Rect(W / 2 - 150, 176, 300, 46);
        Box(new Rect(badge.x + 3, badge.y + 6, badge.width, badge.height), new Color(0, 0, 0, .35f), 23, Color.clear, 0);
        Box(badge, Teal, 23, Color.white, 4); Outlined(badge, "DÉMO · temps arrêté", 22, Color.white);

        if (endAt > 0)
        {
            float a = Mathf.Clamp01((Time.time - endAt) * 2f);
            var r = new Rect(W / 2 - 480, 330, 960, 300); var mm = GUI.matrix; GUIUtility.ScaleAroundPivot(Vector2.one * Mathf.Lerp(.6f, 1f, a), r.center);
            Bubble(r, Gold);
            Outlined(new Rect(r.x, r.y + 30, r.width, 110), "TU SAIS TOUT !", 90, Gold);
            Outlined(new Rect(r.x, r.y + 150, r.width, 50), "Chaque pièce de la maison a ses pièges et son boss.", 28, Color.white);
            Outlined(new Rect(r.x, r.y + 200, r.width, 50), "Retour à l'écran titre : choisis SOLO ou À DEUX !", 28, Lilac);
            GUI.matrix = mm; GUI.matrix = m0; return;
        }

        var l = Lead();
        if (current >= 0 && l)
        {
            var p = panneaux[current];
            float h = Mathf.Max(p.hauteur, l.transform.position.y + 0.30f);
            Vector3 sp = cam.WorldToScreenPoint(new Vector3(-p.ancre, h, -voie));
            if (sp.z > 0)
            {
                float a = Mathf.Clamp01((Time.time - since) * 4f);
                Vector2 c = new Vector2(sp.x / k, (Screen.height - sp.y) / k);
                float w = 620, hh = string.IsNullOrEmpty(p.touche) ? 170 : 220;
                var r = new Rect(Mathf.Clamp(c.x - w / 2, 30, W - w - 30), Mathf.Clamp(c.y - hh - 40, 240, 1080 - hh - 160), w, hh);
                var mm = GUI.matrix; GUIUtility.ScaleAroundPivot(Vector2.one * Mathf.Lerp(.5f, 1f, a), new Vector2(c.x, r.yMax));
                Bubble(r, Gold);
                Outlined(new Rect(Mathf.Clamp(c.x, r.x + 40, r.xMax - 40) - 30, r.yMax - 14, 60, 60), "▼", 52, Panel);   // la pointe de la bulle
                var tag = new Rect(r.x + 26, r.y - 22, 300, 48); Box(tag, Pink, 24, Color.white, 4); Outlined(tag, p.titre, 28, Color.white);
                Outlined(new Rect(r.xMax - 110, r.y - 20, 90, 44), (current + 1) + "/" + panneaux.Length, 24, Lilac);
                float y = r.y + 36;
                if (!string.IsNullOrEmpty(p.touche))
                {
                    var kr = new Rect(r.x + 30, y, r.width - 60, 50); Box(kr, new Color(.22f, .19f, .4f), 25, Gold, 3);
                    Outlined(kr, p.touche, 28, Gold); y += 62;
                }
                var lines = p.texte.Split('\n');
                for (int i = 0; i < lines.Length; i++) Outlined(new Rect(r.x + 20, y + i * 40, r.width - 40, 40), lines[i], 25, Color.white);
                GUI.matrix = mm;
            }
        }

        if (Time.time - hurtTip < 4f)
        {
            var r = new Rect(30, 260, 520, 120); Bubble(r, Pink);
            Outlined(new Rect(r.x, r.y + 14, r.width, 44), "AÏE ! −1 ♥", 34, Pink);
            Outlined(new Rect(r.x, r.y + 60, r.width, 40), "Le fil de remontage te ramène en lieu sûr.", 22, Color.white);
        }
        GUI.matrix = m0;
    }

    static void Bubble(Rect r, Color accent)
    {
        Box(new Rect(r.x + 6, r.y + 9, r.width, r.height), new Color(0, 0, 0, .4f), 34, Color.clear, 0);
        Box(r, Panel, 34, accent, 5);
        Box(new Rect(r.x + 6, r.y + 6, r.width - 12, r.height * .4f), new Color(1, 1, 1, .06f), 28, Color.clear, 0);
    }
}
