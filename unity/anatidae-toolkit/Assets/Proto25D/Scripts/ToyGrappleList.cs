/*
 Points de grappin du niveau (scène Proto25D_Couloir_Niveau).
 Unity n'enregistre pas les références d'une scène à l'autre : le joueur (scène de jeu) ne peut pas
 pointer directement vers le décor. Cette liste, rangée avec le décor, donne ses points à chaque
 joueur qui n'en a pas (J1, J2 créés en cours de partie...). Un joueur qui a déjà ses propres points
 (banc de réglage, test) n'est pas modifié.
*/
using System.Linq;
using UnityEngine;

public class ToyGrappleList : MonoBehaviour
{
    public Transform[] points;

    void Update()
    {
        foreach (var p in Proto25DPlayer.All)
        {
            if (!p || (p.grapplePoints != null && p.grapplePoints.Any(t => t))) continue;
            p.grapplePoints = points;
        }
    }
}
