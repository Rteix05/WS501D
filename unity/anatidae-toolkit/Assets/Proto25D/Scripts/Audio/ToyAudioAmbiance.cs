/*
 ToyAudioAmbiance — sons qui manquaient à OUT! (Adam, 29/12/2026).
 Ne modifie pas ToyAudio : il passe par ses fonctions Sfx / Boucle, donc les fichiers viennent aussi de Resources/Audio/.
 Si un fichier manque, le son est simplement muet (pas de son synthétisé pour ces noms).

   pas_1 … pas_4      pas du jouet (petits chocs de plastique), un par foulée, alternés
   mecanisme          cliquetis du ressort remonté, en boucle, plus fort quand le jouet court
   amb_chambre        ambiance de nuit de la chambre (boucle)
   amb_couloir        maison silencieuse, horloge lointaine (couloirs de l'étage et du bas)
   amb_cuisine        ronron du frigo (cuisine)
   amb_salon          feu de cheminée qui crépite (salon)
   amb_jardin         grillons et oiseaux avant l'aube (jardin)
   boss_arrivee       coup de tonnerre de cinéma quand la musique d'un boss démarre
   voix_3, voix_2, voix_1, voix_run   voix grave « Three, two, one, RUN! » calée sur le décompte de ToyIntroPartie
                      (un chiffre toutes les ToyIntroPartie.PasDecompte = 0,9 s)

 Voir docs/SONS.md (§ Ambiances et pas) et docs/SONS-CREDITS.md pour la source et la licence de chaque fichier.
*/
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(95)]
public class ToyAudioAmbiance : MonoBehaviour
{
    static ToyAudioAmbiance inst;
    static readonly string[] Ambiances = { "amb_chambre", "amb_couloir", "amb_couloir", "amb_cuisine", "amb_salon", "amb_jardin" };
    static readonly float[] DebutPiece = { 0f, 7.8f, 12.3f, 29f, 43.5f, 59.6f };      // = ToyHud.RoomX (X Blender)
    const float VolumeAmbiance = 0.22f;

    readonly Dictionary<string, float> volAmb = new Dictionary<string, float>();
    readonly Dictionary<Proto25DPlayer, float> foulee = new Dictionary<Proto25DPlayer, float>();
    int pasSuivant; float mecaVol; string bossPrec;
    bool decomptePrec; float decompteT; int voixDite;
    static readonly string[] Voix = { "voix_3", "voix_2", "voix_1", "voix_run" };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (inst) return;
        inst = new GameObject("OUT_AudioAmbiance").AddComponent<ToyAudioAmbiance>();
        DontDestroyOnLoad(inst.gameObject);
    }

    static bool EnPartie =>
        ToyScreens.Current == ToyScreens.Screen.Jeu && !ToyScreens.InLobby && !ToyCinematiqueIntro.EnCours && !ToyEcransDefaite.Actif;

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        bool jeu = EnPartie;
        bool calme = ToyBoss.CinematicPlaying || ToyRoomTransition.Playing || ToyIntroPartie.EnCours;
        float vd = ToyDemo.Active ? 0.5f : 1f;

        // ---- ambiance de la pièce où se trouve le premier jouet (fondu de 1,5 s entre deux pièces)
        string voulue = null;
        if (jeu)
            foreach (var p in Proto25DPlayer.All)
                if (p) { voulue = Ambiances[Piece(-p.transform.position.x)]; break; }
        float cible = VolumeAmbiance * vd * (calme ? 0.5f : 1f) * (ToyBossArene.MusiqueBoss != null ? 0.45f : 1f);
        foreach (var n in Ambiances)
        {
            volAmb.TryGetValue(n, out float v);
            v = Mathf.MoveTowards(v, n == voulue ? cible : 0f, dt / 1.5f * VolumeAmbiance);
            volAmb[n] = v;
            ToyAudio.Boucle(n, v);
        }

        // ---- pas et cliquetis du mécanisme
        float vitesseMax = 0f;
        foreach (var p in Proto25DPlayer.All)
        {
            if (!p) continue;
            var vel = p.Velocity; float vx = Mathf.Abs(vel.x);
            bool marche = jeu && !calme && p.IsGrounded && !p.IsSliding && !p.IsClimbing && !p.IsGrappling && vx > 0.25f;
            if (marche) vitesseMax = Mathf.Max(vitesseMax, vx);
            foulee.TryGetValue(p, out float f);
            if (!marche) { foulee[p] = 0.6f; continue; }                // le premier pas tombe vite après l'arrêt
            f += vx * Time.deltaTime / 0.13f;                             // une foulée tous les 13 cm (jouet de 15 cm)
            if (f >= 1f)
            {
                f -= 1f; pasSuivant = (pasSuivant + 1) % 4;
                ToyAudio.Sfx("pas_" + (pasSuivant + 1), (0.22f + 0.12f * Mathf.Clamp01(vx / 2f)) * vd, 1f, 0.08f);
            }
            foulee[p] = f;
        }
        if (foulee.Count > 8) { var morts = new List<Proto25DPlayer>(); foreach (var k in foulee.Keys) if (!k) morts.Add(k); foreach (var k in morts) foulee.Remove(k); }
        mecaVol = Mathf.MoveTowards(mecaVol, vitesseMax > 0f ? 0.16f * Mathf.Clamp01(vitesseMax / 1.5f) * vd : 0f, dt * 0.8f);
        ToyAudio.Boucle("mecanisme", mecaVol, 0.9f + 0.25f * Mathf.Clamp01(vitesseMax / 2f));

        // ---- décompte du départ : même horloge que ToyIntroPartie (temps réel, pas de 50 ms max)
        bool dec = ToyIntroPartie.Decompte;
        if (dec && !decomptePrec) { decompteT = 0f; voixDite = 0; }
        if (dec)
        {
            decompteT += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            while (voixDite < Voix.Length && decompteT >= voixDite * ToyIntroPartie.PasDecompte)
            { ToyAudio.Sfx(Voix[voixDite], voixDite == 3 ? 1f : 0.9f, 1f, 0f); voixDite++; }
        }
        decomptePrec = dec;

        // ---- arrivée d'un boss : coup de tonnerre quand sa musique démarre
        string boss = ToyBossArene.MusiqueBoss;
        if (boss != null && boss != bossPrec && jeu) ToyAudio.Sfx("boss_arrivee", 0.95f, 1f, 0f);
        bossPrec = boss;
    }

    static int Piece(float xBlender)
    {
        for (int i = DebutPiece.Length - 1; i > 0; i--) if (xBlender >= DebutPiece[i]) return i;
        return 0;
    }
}
