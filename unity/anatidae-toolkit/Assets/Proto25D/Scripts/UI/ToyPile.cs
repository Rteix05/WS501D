/*
 ToyPile — pile de messages au centre, sous le chrono (02/01/2027, Rafael : « les messages se superposent sur le HUD »).

 Un message qui s'affiche au centre demande sa place : float y = ToyPile.Y("bandeau", 92f);
 Il reçoit la première hauteur libre sous le chrono, le compteur « TIENS BON » de la rue, la barre de vie d'un boss et les
 messages plus importants (Ordre). Il glisse quand un autre arrive ou s'en va. Ne plus mettre de y fixe entre 200 et 700.
*/
using System.Collections.Generic;
using UnityEngine;

public static class ToyPile
{
    static readonly string[] Ordre = { "panique", "vite", "bandeau", "message" };      // du plus haut au plus bas
    class Place { public float h, vu = -9f, y = -1f, maj; }
    static readonly Dictionary<string, Place> places = new Dictionary<string, Place>();

    /// Première hauteur libre sous ce qui est toujours affiché (repère 1080).
    static float Base()
    {
        var c2 = ToyChapitre2.Instance;
        if (c2 && c2.TitreVisible) return 650f;
        if (c2 && c2.DansLaRue) return 380f;
        if (ToyBoss.Barre || ToyAspirateurBoss.Barre || ToyRatBoss.Barre) return 334f;
        return 228f;
    }

    public static float Y(string id, float hauteur)
    {
        float now = Time.unscaledTime;
        if (!places.TryGetValue(id, out var p)) places[id] = p = new Place();
        bool nouveau = now - p.vu > 0.15f;
        p.h = hauteur; p.vu = now;
        float y = Base();
        foreach (var o in Ordre)
        {
            if (o == id) break;
            if (places.TryGetValue(o, out var q) && now - q.vu < 0.15f) y += q.h + 10f;
        }
        if (nouveau || p.y < 0f) p.y = y;                                                  // il arrive : directement à sa place
        else if (Event.current.type == EventType.Repaint) p.y = Mathf.MoveTowards(p.y, y, (now - p.maj) * 1100f);
        if (Event.current.type == EventType.Repaint) p.maj = now;
        return p.y;
    }
}
