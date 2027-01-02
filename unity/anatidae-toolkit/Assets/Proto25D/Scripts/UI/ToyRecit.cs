/*
 ToyRecit — les textes d'histoire qui apparaissent en cours de jeu (01/01/2027, lore validé : docs/LORE-PROPOSITION.md).
 Une case de BD en bas à droite (titre + une ligne), 5,5 s, une seule à la fois (les suivantes attendent leur tour).
 Chaque texte ne s'affiche qu'une fois par partie. Déclencheurs :
   • la position du jouet de tête (X Blender, un peu après l'entrée de chaque pièce, pour laisser passer le nom de la pièce) ;
   • des événements : début de partie, première clé ramassée (chapitre 1 / chapitre 2), Hulo libéré.
 Rien pendant le tutoriel, la démo, les cinématiques, le survol de la map, les menus et les écrans de fin.
 Pour changer un texte : le tableau « Lignes » ci-dessous. Rien n'est posé dans les scènes : l'objet se crée tout seul.
*/
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(95)]
public class ToyRecit : MonoBehaviour
{
    struct Ligne { public int chap; public float x; public string id, titre, texte; }

    // chap 1 = maison, 2 = rue et égouts ; x = X Blender qui déclenche (‑1 = événement, voir id)
    static readonly Ligne[] Lignes =
    {
        // ---------------------------------------------------------------- chapitre 1 : la maison
        new Ligne { chap = 1, x = -1f,   id = "depart",   titre = "HULO A DISPARU…",             texte = "Son étagère est vide. Des morceaux de sa clé mènent vers la porte : suis-les !" },
        new Ligne { chap = 1, x = -1f,   id = "cle1",     titre = "UNE CLÉ DE HULO !",           texte = "Elles tombent de son carton. Ramasse-les : elles serviront à le remonter." },
        new Ligne { chap = 1, x = 9.3f,  id = "couloir",  titre = "LE CARTON EST PASSÉ PAR ICI", texte = "Chut… La nuit, la maison appartient à Ginger et à Aspiro." },
        new Ligne { chap = 1, x = 14.0f, id = "enbas",    titre = "UNE PLUME DE HULO…",          texte = "Accrochée à la rampe, avec un coin de carton. Il n'est plus très loin." },
        new Ligne { chap = 1, x = 30.5f, id = "cuisine",  titre = "LA CUISINE DE GINGER",        texte = "Des griffures sur un vieux trou de souris muré… Qui vivait là avant ?" },
        new Ligne { chap = 1, x = 45.0f, id = "salon",    titre = "LE DOMAINE D'ASPIRO",         texte = "Il aspire tout, même les dernières cachettes des rats." },
        new Ligne { chap = 1, x = 61.0f, id = "jardin",   titre = "CE BRUIT DE MOTEUR…",         texte = "Dans la rue, le camion poubelle. Le carton de Hulo est dedans !" },
        // ---------------------------------------------------------------- chapitre 2 : la rue et les égouts
        new Ligne { chap = 2, x = -1f,   id = "rue",      titre = "HULO EST DANS CE CAMION",     texte = "Ses yeux clignotent entre les rabats du carton. Ne le lâche pas !" },
        new Ligne { chap = 2, x = -1f,   id = "cle2",     titre = "ENCORE UNE CLÉ !",            texte = "Les rats ont traîné son carton jusqu'ici : les clés tombent encore." },
        new Ligne { chap = 2, x = 102.5f, id = "collect", titre = "DES OBJETS DE LA MAISON ?",   texte = "Bouchons, papier peint, chaussette… Quelqu'un les a emportés ici." },
        new Ligne { chap = 2, x = 119.0f, id = "pompes",  titre = "ILS SAVENT BRICOLER",         texte = "Des machines volées et rafistolées. Coupe la vapeur avec la vanne." },
        new Ligne { chap = 2, x = 134.6f, id = "razor",   titre = "L'ATELIER DE RAZOR",          texte = "Des jouets démontés partout… Il veut faire pareil avec Hulo !" },
        new Ligne { chap = 2, x = 145.5f, id = "decharge", titre = "UNE MAISON EN DÉCHETS",      texte = "Les rats ont reconstruit la maison qu'ils ont perdue." },
        new Ligne { chap = 2, x = 161.5f, id = "citerne", titre = "« ILS NOUS ONT CHASSÉS »",    texte = "Chassés… de la maison ? Attention, l'eau monte !" },
        new Ligne { chap = 2, x = 175.0f, id = "ring",    titre = "LE RING DE BRUISER",          texte = "Tout le gang est venu voir le combat. Pas de retour possible." },
        new Ligne { chap = 2, x = 187.5f, id = "terr",    titre = "« LE MOUCHARD »",             texte = "Le portrait de Hulo est placardé partout. Le Rat King le croit coupable." },
        new Ligne { chap = 2, x = 217.5f, id = "repaire", titre = "ON ARRÊTE DE FUIR",           texte = "Hulo est là, au fond du repaire. Cette fois, on va le chercher." },
        new Ligne { chap = 2, x = -1f,   id = "libre",    titre = "HULO EST LIBRE !",            texte = "Ensemble, filez vers la sortie avant l'aube !" },
    };

    static ToyRecit inst;
    readonly HashSet<string> vus = new HashSet<string>();
    readonly Queue<Ligne> file = new Queue<Ligne>();
    Ligne courante; float reste = -1f, age;
    int clesPrec = -1;

    const float Duree = 5.5f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (inst) return;
        inst = new GameObject("ToyRecit").AddComponent<ToyRecit>();
        DontDestroyOnLoad(inst.gameObject);
    }

    static bool Visible() =>
        ToyScreens.InGame && !ToyScreens.InLobby && !ToyDemo.Active && !ToyPartyManager.MasquerHud && !ToyBoss.CinematicPlaying
        && !ToyIntroPartie.EnCours && !ToyFinChapitre.Visible && !ToyEcransDefaite.Actif && !ToyRoomTransition.Playing;

    static float Lead() { float m = float.MinValue; foreach (var p in Proto25DPlayer.All) if (p) m = Mathf.Max(m, -p.transform.position.x); return m; }

    void Declencher(string id)
    {
        if (vus.Contains(id)) return;
        foreach (var l in Lignes) if (l.id == id) { vus.Add(id); file.Enqueue(l); return; }
    }

    void Update()
    {
        var hud = ToyHud.Instance;
        if (!hud || !ToyScreens.InGame || ToyScreens.InLobby || ToyDemo.Active) { if (!ToyScreens.InGame) Vider(); return; }
        float ecoule = hud.totalSeconds - ToyHud.Remaining;
        if (ecoule < 0.5f && vus.Count > 0 && !ToyIntroPartie.EnCours) Vider();            // nouvelle partie (ou chapitre rejoué)
        var pm = ToyPartyManager.Instance; if (pm && pm.mode == ToyPartyManager.Mode.OutVersus) return;

        var c2 = ToyChapitre2.Instance;
        bool chap2 = c2 && c2.phase != ToyChapitre2.Phase.Maison;
        bool jouable = !Proto25DPlayer.Frozen && !ToyIntroPartie.EnCours && Proto25DPlayer.All.Count > 0;
        if (jouable)
        {
            float lead = Lead();
            if (!chap2 && !ToyChapitre2.DepartAuChapitre2)
            {
                if (ecoule > 1.5f) Declencher("depart");
                foreach (var l in Lignes) if (l.chap == 1 && l.x > 0f && lead >= l.x) Declencher(l.id);
            }
            if (chap2)
            {
                if (c2.phase == ToyChapitre2.Phase.Rue) Declencher("rue");
                if (c2.phase == ToyChapitre2.Phase.Liberes) Declencher("libre");
                if (c2.phase == ToyChapitre2.Phase.Egouts || c2.phase == ToyChapitre2.Phase.Liberes)
                    foreach (var l in Lignes) if (l.chap == 2 && l.x > 0f && lead >= l.x && lead < l.x + 12f) Declencher(l.id);
            }
            // première clé ramassée (du chapitre en cours)
            int cles = 0; foreach (var kv in ToyKey.Count) if (ToyHud.ChapitreDe(kv.Key) == (chap2 ? 2 : 1)) cles += kv.Value.got;
            bool dansRue = chap2 && c2.phase != ToyChapitre2.Phase.Egouts && c2.phase != ToyChapitre2.Phase.Liberes;   // « cle2 » parle des rats : pas avant les égouts
            if (clesPrec >= 0 && cles > clesPrec && !dansRue) Declencher(chap2 ? "cle2" : "cle1");
            clesPrec = cles;
        }

        // affichage : une case à la fois, le temps ne passe que quand elle est visible
        if (reste < 0f && file.Count > 0 && Visible()) { courante = file.Dequeue(); reste = Duree; age = 0f; }
        if (reste >= 0f && Visible()) { reste -= Time.deltaTime; age += Time.deltaTime; if (reste <= 0f) reste = -1f; }
    }

    void Vider() { vus.Clear(); file.Clear(); reste = -1f; clesPrec = -1; }

    void OnGUI()
    {
        if (reste < 0f || !Visible()) return;
        float k = Screen.height / 1080f; var m = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1));
        float W = Screen.width / k;
        float entree = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(age / 0.35f)), sortie = Mathf.Clamp01(reste / 0.4f);
        float a = entree * sortie;
        var old = GUI.color; GUI.color = new Color(1, 1, 1, a);
        const float w = 780f, h = 128f;
        var r = new Rect(W - w - 40f + (1f - entree) * 120f, (ToyConseils.Visible ? 720f : 1080f - 46f) - h, w, h);
        var mr = GUI.matrix; ToyHudKit.Rot(-1.5f, r.center);
        ToyHudKit.Box(new Rect(r.x + 6, r.y + 8, r.width, r.height), ToyHudKit.A(ToyHudKit.Ink, .6f), 20f);      // ombre
        ToyHudKit.Box(r, ToyHudKit.Cream, 20f, ToyHudKit.Ink, 5f);
        var t = new Rect(r.x + 22, r.y - 22, courante.titre.Length * 19f + 40f, 46f);
        ToyHudKit.Box(t, ToyHudKit.Ink, 14f);
        GUI.Label(t, courante.titre, ToyHudKit.St(ToyHudKit.Bungee, 26, ToyHudKit.Gold));
        GUI.Label(new Rect(r.x + 28, r.y + 34, r.width - 56, r.height - 44), courante.texte, ToyHudKit.St(ToyHudKit.Archivo, 25, ToyHudKit.Ink, TextAnchor.MiddleLeft, true));
        GUI.matrix = mr;
        GUI.color = old; GUI.matrix = m;
    }
}
