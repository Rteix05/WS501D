/*
 Liste des personnages jouables (Resources/ToySkins.asset), remplie par le menu « 9. Persos jouables ».
 Un perso sans modèle = le modèle d'origine de la scène (Cosmo).
 Emotes (29/12/2026) : chaque perso a les siennes, remplies par le menu « 9b. Emotes des persos » (aussi appelé par le 9).
*/
using UnityEngine;

[CreateAssetMenu(menuName = "OUT!/Liste des persos jouables")]
public class ToySkinList : ScriptableObject
{
    [System.Serializable]
    public class Perso
    {
        public string nom = "Cosmo";
        [Tooltip("Vide = Cosmo, le modèle déjà dans la scène")] public GameObject modele;
        public RuntimeAnimatorController controleur;
        public Avatar avatar;
        [Tooltip("Correction de taille (1 = même hauteur que Cosmo, 0,15 m)")] public float echelle = 1f;
        [Tooltip("Correction d'orientation autour de la verticale (degrés) : 180 si le perso court à reculons")] public float rotationY = 0f;
        [Tooltip("Emotes livrées avec le perso (clips de son propre squelette)")] public AnimationClip[] emotes = new AnimationClip[0];
        [Tooltip("Nom affiché de chaque emote, dans le même ordre")] public string[] emoteNoms = new string[0];
    }
    public Perso[] persos = new Perso[0];
    [Tooltip("Clip de l'état « Emote » du contrôleur de Cosmo (Gangnam), remplacé à la volée par l'emote choisie")] public AnimationClip emoteSlot;
}
