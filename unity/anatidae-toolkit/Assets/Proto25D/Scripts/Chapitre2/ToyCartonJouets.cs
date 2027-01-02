/*
 ToyCartonJouets — carton des jouets prisonniers, au fond du repaire des égouts (chapitre 2, 29/12/2026).
 Un jouet qui le touche l'ouvre (ToyChapitre2.Liberer). « attendreBoss » (coché par le builder quand le rat est là) :
 il reste fermé tant que le rat motard (ToyRatBoss) n'est pas K.O.
*/
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class ToyCartonJouets : MonoBehaviour
{
    [Tooltip("Coché : le carton reste fermé tant que le boss n'est pas vaincu (Ouvrir() appelé par le boss)")] public bool attendreBoss;
    [Tooltip("Barreaux / couvercle cachés à l'ouverture")] public GameObject[] barreaux;
    [Tooltip("Carton de Rafael (clip EXIT_BOX) et jouet à sauver (CRYING_IN_BOX, EXIT_BOX, IDLE, PANIC), 01/01/2027")] public Animator carton, hibou;
    public bool Ouvert { get; private set; }

    void Awake() { GetComponent<Collider>().isTrigger = true; inst = this; montre = false; }
    void Start() { ToyBoss.ResetAllEvent += Fermer; Fermer(); }
    void OnDestroy() { ToyBoss.ResetAllEvent -= Fermer; }

    // ---- 02/01/2027 (Rafael) : on voit Hulo pleurer. Rabats entrouverts (les larmes sont dans le clip CRYING_IN_BOX) ; gros plan dans le survol des égouts ----
    static ToyCartonJouets inst; static bool montre;
    [Tooltip("Image du clip EXIT_BOX où les rabats laissent voir Hulo (0 = fermé, 1 = fin)")] public float rabats = 0.2f;
    public static void Montrer(bool oui)
    {
        if (montre == oui) return; montre = oui;
        if (!inst || inst.Ouvert) return;
        if (inst.carton) { inst.carton.Play("EXIT_BOX", 0, oui ? inst.rabats : 0f); inst.carton.speed = 0f; }
        if (inst.hibou) inst.hibou.Play("CRYING_IN_BOX", 0, 0f);
        if (oui) ToyAudio.Sfx("hulo_hulule", 0.7f, 0.85f, 0f);
    }

    /// Début de partie : le jouet pleure dans le carton fermé.
    void Fermer()
    {
        if (Ouvert) return;
        if (carton) { carton.Play("EXIT_BOX", 0, 0f); carton.speed = 0f; }
        if (hibou) { hibou.speed = 1f; hibou.Play("CRYING_IN_BOX", 0, 0f); }
    }

    IEnumerator Sortie()
    {
        if (carton) { carton.speed = 1f; carton.Play("EXIT_BOX", 0, 0f); }
        if (hibou) { hibou.speed = 1f; hibou.Play("EXIT_BOX", 0, 0f); }
        yield return new WaitForSeconds(4.5f);                              // EXIT_BOX : 240 images à 24 i/s ≈ 10 s, on enchaîne avant la fin
        if (hibou) hibou.CrossFadeInFixedTime("IDLE", 0.4f);
    }

    void OnTriggerEnter(Collider o)
    {
        if (Ouvert || (attendreBoss && !ToyRatBoss.EstVaincu)) return;   // 29/12/2026 : le rat K.O., le carton s'ouvre au contact
        if (o.GetComponentInParent<Proto25DPlayer>()) Ouvrir();
    }

    public void Ouvrir()
    {
        if (Ouvert) return; Ouvert = true;
        if (barreaux != null) foreach (var b in barreaux) if (b) b.SetActive(false);
        if (carton || hibou) StartCoroutine(Sortie());
        ToyPartyManager.Notify("HULO EST LIBRE !");
        ToyChapitre2.Liberer();
    }
}
