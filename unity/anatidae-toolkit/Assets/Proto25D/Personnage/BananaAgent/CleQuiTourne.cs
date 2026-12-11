using UnityEngine;

/// <summary>
/// Fait tourner la clé de remontage dans le dos de Banane Agent pendant toutes les animations
/// (course, saut, attente…), par-dessus l'Animator. Dans les animations Cle_Tourne, Remontage et
/// Ressort_Vide, c'est l'animation elle-même qui tourne la clé : on la laisse faire.
/// </summary>
[DisallowMultipleComponent]
public class CleQuiTourne : MonoBehaviour
{
    [Tooltip("Tours par seconde (1 = un tour par seconde, comme l'animation Cle_Tourne)")]
    public float toursParSeconde = 1f;

    [Tooltip("La clé tourne plus vite quand le jouet court (multiplié par la vitesse du paramètre Speed de l'Animator, si présent)")]
    public bool suivreLaVitesse = true;

    [Tooltip("Vide = cherché automatiquement (nœud « Cle_Pivot »)")]
    public Transform pivot;

    static readonly int SpeedId = Animator.StringToHash("Speed");
    static readonly string[] ClipsQuiTournentDeja = { "Banane_Cle_Tourne", "Banane_Remontage", "Banane_Ressort_Vide" };

    Animator animator;
    bool aSpeed;
    float angle;

    void Awake()
    {
        if (!pivot)
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.name == "Cle_Pivot") { pivot = t; break; }
        animator = GetComponentInChildren<Animator>();
        if (animator && animator.runtimeAnimatorController)
            foreach (var p in animator.parameters)
                if (p.nameHash == SpeedId && p.type == AnimatorControllerParameterType.Float) { aSpeed = true; break; }
    }

    void LateUpdate()
    {
        if (!pivot || AnimationTourneDeja()) return;
        float vitesse = toursParSeconde;
        if (suivreLaVitesse && aSpeed) vitesse *= Mathf.Lerp(0.6f, 2f, Mathf.Clamp01(animator.GetFloat(SpeedId)));
        angle = (angle + vitesse * 360f * Time.deltaTime) % 360f;
        // l'Animator a posé la clé pour cette image : on ajoute la rotation autour de l'axe de la tige (−Z local)
        pivot.localRotation *= Quaternion.AngleAxis(angle, Vector3.back);
    }

    bool AnimationTourneDeja()
    {
        if (!animator || !animator.isActiveAndEnabled) return false;
        foreach (var info in animator.GetCurrentAnimatorClipInfo(0))
            if (info.weight > 0.5f && System.Array.IndexOf(ClipsQuiTournentDeja, info.clip.name) >= 0) return true;
        return false;
    }
}
