/*
 ToyGameSettings (Adam, 11/12/2026) : paramètres choisis dans le menu, gardés sur la machine (PlayerPrefs).
 La difficulté reprend les préréglages du site (/equipe/reglages : facile, normal, panique) avec un cran « difficile » en plus.
 Elle règle, au lancement d'une partie : les points de vie, le temps avant le rappel par le fil de remontage,
 et la vitesse des dangers qui bougent (aspirateur-robot, jet de l'arroseur).
*/
using System.Collections.Generic;
using UnityEngine;

public static class ToyGameSettings
{
    public enum Difficulte { Facile, Normal, Difficile, Panique }

    public struct Reglage
    {
        public string nom, texte; public int vies; public float rappel, dangers;
    }

    public static Reglage De(Difficulte d) => d switch
    {
        Difficulte.Facile => new Reglage { nom = "Facile", texte = "5 vies, le fil te rattrape tard, les dangers vont doucement. Pour découvrir la maison.", vies = 5, rappel = 1.2f, dangers = 0.75f },
        Difficulte.Difficile => new Reglage { nom = "Difficile", texte = "2 vies et des dangers plus vifs. Il faut connaître le parcours.", vies = 2, rappel = 0.6f, dangers = 1.2f },
        Difficulte.Panique => new Reglage { nom = "Panique", texte = "1 seule vie, aspirateur et arroseur à fond. Pour les habitués de la borne.", vies = 1, rappel = 0.4f, dangers = 1.4f },
        _ => new Reglage { nom = "Normal", texte = "3 vies : le réglage de référence de l'équipe.", vies = 3, rappel = 0.8f, dangers = 1f },
    };

    public static Difficulte difficulte = Difficulte.Normal;
    public static int volume = 80;                 // %
    public static bool secousses = true;           // secousses de la caméra
    public static int qualite;                     // 0 = automatique, 1 = haute, 2 = légère

    public static readonly string[] Qualites = { "Automatique", "Haute", "Légère" };

    static bool charge;
    public static void Charger()
    {
        if (charge) return; charge = true;
        difficulte = (Difficulte)Mathf.Clamp(PlayerPrefs.GetInt("OUT_difficulte", 1), 0, 3);
        volume = Mathf.Clamp(PlayerPrefs.GetInt("OUT_volume", 80), 0, 100);
        secousses = PlayerPrefs.GetInt("OUT_secousses", 1) == 1;
        qualite = Mathf.Clamp(PlayerPrefs.GetInt("OUT_qualite", 0), 0, 2);
    }
    public static void Sauver()
    {
        PlayerPrefs.SetInt("OUT_difficulte", (int)difficulte); PlayerPrefs.SetInt("OUT_volume", volume);
        PlayerPrefs.SetInt("OUT_secousses", secousses ? 1 : 0); PlayerPrefs.SetInt("OUT_qualite", qualite);
        PlayerPrefs.Save();
    }

    /// Réglages de confort : appliqués tout de suite (son, secousses, qualité).
    public static void AppliquerConfort()
    {
        AudioListener.volume = volume / 100f;
        if (ToyCameraManager.Instance) ToyCameraManager.Instance.shakeGain = secousses ? 1f : 0f;
        var amb = Object.FindFirstObjectByType<ToyAmbiance>();
        if (amb)
        {
            amb.qualiteAuto = qualite == 0;
            if (amb.soleil) amb.soleil.shadows = qualite == 2 ? LightShadows.None : LightShadows.Soft;
        }
    }

    // vitesses d'origine des dangers (la scène est rechargée à chaque partie : pas de cumul)
    static readonly Dictionary<ToyHazard, (float patrouille, float periode)> origine = new Dictionary<ToyHazard, (float, float)>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Raz() { origine.Clear(); charge = false; }

    /// Règles de la partie : appliquées au lancement (points de vie, fil de remontage, dangers).
    public static void AppliquerPartie()
    {
        var r = De(difficulte);
        foreach (var p in Proto25DPlayer.All) { p.maxHp = r.vies; p.hp = r.vies; }
        if (ToyPartyManager.Instance) ToyPartyManager.Instance.leashGrace = r.rappel;
        foreach (var h in Object.FindObjectsByType<ToyHazard>(FindObjectsSortMode.None))
        {
            if (!origine.ContainsKey(h)) origine[h] = (h.patrolSpeed, h.pulsePeriod);
            var o = origine[h];
            h.patrolSpeed = o.patrouille * r.dangers;
            // le jet garde sa durée, seule l'attente entre deux jets raccourcit (jamais sous jet + avertissement)
            h.pulsePeriod = Mathf.Max(h.pulseOn + h.warnTime + 0.3f, o.periode / r.dangers);
        }
    }
}
