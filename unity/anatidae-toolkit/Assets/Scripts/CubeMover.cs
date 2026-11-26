using UnityEngine;

/*
 Mini-jeu (exercice 2e) : déplace un cube avec le joystick du joueur.
 Le cube du joueur 2 n'apparaît que quand le joueur 2 touche ses commandes.
*/
public class CubeMover : MonoBehaviour
{
    [Range(1, 2)] public int player = 1;
    public float speed = 8f;
    public float deadZone = 0.2f;     // ignore les petites valeurs du joystick au repos
    public bool hiddenUntilInput = false;

    Renderer rend;
    string H, V;

    void Awake()
    {
        H = $"P{player}_Horizontal";
        V = $"P{player}_Vertical";
        rend = GetComponent<Renderer>();
        if (hiddenUntilInput) rend.enabled = false;
    }

    void Update()
    {
        Vector2 input = new Vector2(Input.GetAxisRaw(H), Input.GetAxisRaw(V));
        if (Mathf.Abs(input.x) < deadZone) input.x = 0f;
        if (Mathf.Abs(input.y) < deadZone) input.y = 0f;
        input = Vector2.ClampMagnitude(input, 1f);

        bool anyButton = false;
        for (int b = 1; b <= 6; b++) anyButton |= Input.GetButton($"P{player}_B{b}");
        if (!rend.enabled && (input != Vector2.zero || anyButton || Input.GetButton($"P{player}_Start")))
            rend.enabled = true;

        transform.position += (Vector3)(input * speed * Time.deltaTime);

        // Rester dans l'écran
        var cam = Camera.main;
        if (cam != null && cam.orthographic) {
            float h = cam.orthographicSize - 0.5f;
            float w = cam.orthographicSize * cam.aspect - 0.5f;
            transform.position = new Vector3(
                Mathf.Clamp(transform.position.x, -w, w),
                Mathf.Clamp(transform.position.y, -h, h),
                transform.position.z);
        }

        // Petit feedback : le cube tourne quand il bouge, et grossit quand on appuie sur un bouton
        transform.Rotate(new Vector3(input.y, -input.x, 0f) * 360f * Time.deltaTime, Space.World);
        float target = anyButton ? 1.3f : 1f;
        transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * target, 15f * Time.deltaTime);
    }
}
