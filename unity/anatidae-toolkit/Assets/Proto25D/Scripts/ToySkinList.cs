/*
 Liste des personnages jouables (Resources/ToySkins.asset), remplie par le menu « 9. Persos jouables ».
 Un perso sans modèle = le modèle d'origine de la scène (Cosmo).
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
    }
    public Perso[] persos = new Perso[0];
}
