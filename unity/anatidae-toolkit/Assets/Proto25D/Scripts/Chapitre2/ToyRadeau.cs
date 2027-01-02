/*
 ToyRadeau — objet du carton (valise, tapis, coussin) qui flotte sur le canal des égouts (chapitre 2, 29/12/2026) :
 petit balancement vertical ; il s'enfonce un peu quand un jouet est dessus. Le visuel (même X) suit le collider.
*/
using UnityEngine;

public class ToyRadeau : MonoBehaviour
{
    public float amplitude = 0.012f, periode = 2.2f, enfoncement = 0.025f;
    [Tooltip("Visuel du radeau (trouvé par nom EG_Radeau_<n> s'il est vide)")] public Transform visuel;
    Vector3 base0, vis0; float charge, phase; int contacts;

    void Start()
    {
        base0 = transform.position; phase = Random.value * 6.28f;
        if (!visuel)
        {
            string n = name.Replace("Col_EG_GP_Radeau_", "EG_Radeau_");
            foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (t.name == n) { visuel = t; break; }
        }
        if (visuel) vis0 = visuel.position;
    }
    void OnCollisionEnter(Collision c) { if (c.collider.GetComponentInParent<Proto25DPlayer>()) contacts++; }
    void OnCollisionExit(Collision c) { if (c.collider.GetComponentInParent<Proto25DPlayer>()) contacts = Mathf.Max(0, contacts - 1); }

    void FixedUpdate()
    {
        charge = Mathf.MoveTowards(charge, contacts > 0 ? 1f : 0f, Time.fixedDeltaTime * 3f);
        float dy = Mathf.Sin(Time.time * 6.28f / periode + phase) * amplitude - charge * enfoncement;
        transform.position = base0 + Vector3.up * dy;
        if (visuel) visuel.position = vis0 + Vector3.up * dy;
    }
}
