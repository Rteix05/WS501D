/*
 ToyCorrectifsNiveau — retouches de la map appliquées au lancement (19/12/2026, Rafael), sans modifier la scène Niveau
 de Rahman (Proto25D_Couloir_Niveau.unity). Rien n'est enregistré : à reporter dans sa scène (ou dans rework_layout.py)
 quand il le souhaite, puis supprimer la ligne correspondante ici.

 Salon :
 • Cheminée : les deux montants (jambages) n'avaient pas de collision ; ils deviennent des blocs pleins jusqu'au
   manteau, à fleur de celui-ci : on les escalade avec GRIMPER pour monter sur le manteau, puis vers la bibliothèque.
 • Clé K3 : elle était sous le meuble TV suspendu, dans un interstice de 10 cm (glissade obligatoire, très dur à
   atteindre). Elle passe sur le manteau de la cheminée, côté salon : il faut grimper la cheminée pour l'avoir.
 • Clé K1 : elle était sous le canapé, pile sur Aspiro (il dort là). Elle passe sur la table basse (on y monte par le pouf).

 Couloir du bas (26/12/2026) :
 • Clé K3 « dans le carton DONS » : depuis que le carton est un bloc plein (13/12), elle était enfermée dedans,
   inatteignable. Elle passe sur le carton, au-dessus des rabats ouverts (X 24,90) : on y monte par les cartons 3 et 4.
*/
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ToyCorrectifsNiveau
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        Appliquer();
        SceneManager.sceneLoaded += (s, m) => Appliquer();
    }

    static void Appliquer()
    {
        // calque et matériau des collisions du salon (on copie ceux du manteau)
        GameObject manteau = GameObject.Find("Col_SAL_bloc_manteau");
        if (!manteau) return;                                                     // pas la map de la maison
        Transform parent = manteau.transform.parent;
        if (parent && parent.Find("Col_SAL_bloc_jambage cheminée 1")) return;    // déjà fait (chargement additif)

        // jambages de la cheminée (x Unity = -X Blender ; couloir de jeu z -2.30 .. -2.00), du sol de l'âtre au manteau
        Bloc(manteau, parent, "Col_SAL_bloc_jambage cheminée 1", -54.45f, -54.05f, -2.52f, -1.55f);
        Bloc(manteau, parent, "Col_SAL_bloc_jambage cheminée 2", -52.70f, -52.30f, -2.52f, -1.55f);

        // clé K3 du salon : du dessous du meuble TV au manteau de la cheminée
        foreach (var k in Object.FindObjectsByType<ToyKey>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (k.name.StartsWith("Cle_SAL_K3"))
            {
                k.transform.position = new Vector3(-52.62f, -1.33f, -2.15f);
                k.label = "K3 sur la cheminée"; k.name = "Cle_SAL_K3 sur la cheminée";
            }
            else if (k.name.StartsWith("Cle_SAL_K1"))
            {
                k.transform.position = new Vector3(-46.26f, -2.04f, -2.15f);
                k.label = "K1 sur la table basse"; k.name = "Cle_SAL_K1 sur la table basse";
            }
            else if (k.name.StartsWith("Cle_CI_K3"))
            {
                k.transform.position = new Vector3(-24.90f, -1.00f, -2.15f);   // dessus du carton des DONS (y -1.10)
                k.label = "K3 sur le carton DONS"; k.name = "Cle_CI_K3 sur le carton DONS";
            }
    }

    static void Bloc(GameObject modele, Transform parent, string nom, float x0, float x1, float y0, float y1)
    {
        var go = new GameObject(nom) { layer = modele.layer };
        if (parent) go.transform.SetParent(parent, false);
        go.transform.position = new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, -2.15f);
        var b = go.AddComponent<BoxCollider>(); b.size = new Vector3(x1 - x0, y1 - y0, 0.30f);
        var src = modele.GetComponent<Collider>(); if (src) b.sharedMaterial = src.sharedMaterial;
    }
}
