/*
 Gère le "bouton blanc" et le minuteur d'inactivité.
*/

using UnityEngine;
using System.Runtime.InteropServices;
using TMPro;

public class MenuManager : MonoBehaviour
{
    [SerializeField] TMP_Text quitText;
    // Réglables par le jeu (ex. 30 s pour le squelette de l'exercice, 60 s dans le cahier des charges)
    public static float AfkTime = 60f;
    float afkTimer = 0f;
    public static float HeldQuitTime = 1.5f;   // cahier des charges : 1,5 s maximum
    static bool externalActivity;
    // Activité venant d'ailleurs que la borne (ex. manettes téléphone) : remet le minuteur d'inactivité à zéro
    public static void NotifyActivity() => externalActivity = true;
    float heldQuitTimer = 0f;
    const string MenuMessage = "Retour au menu";

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    public static extern void BackToMenu();
#else
    // Hors navigateur, la fonction JS n'existe pas : dans l'éditeur on arrête juste le mode Play
    // (sinon l'appel plante à chaque frame et remplit le log).
    public static void BackToMenu()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
#endif

    void Update()
    {
        if (heldQuitTimer >= HeldQuitTime || afkTimer >= AfkTime) {
            BackToMenu();
        }

        if (Input.GetButton("Coin"))
            heldQuitTimer += Time.deltaTime;
        else
            heldQuitTimer = 0f;

        if (Mathf.Abs(Input.GetAxisRaw("P1_Horizontal")) > 0.5f || Mathf.Abs(Input.GetAxisRaw("P1_Vertical")) > 0.5f || Input.GetButton("P1_Start") || Input.GetButton("P1_B1") || Input.GetButton("P1_B2") || Input.GetButton("P1_B3") || Input.GetButton("P1_B4") || Input.GetButton("P1_B5") || Input.GetButton("P1_B6") ||
            Mathf.Abs(Input.GetAxisRaw("P2_Horizontal")) > 0.5f || Mathf.Abs(Input.GetAxisRaw("P2_Vertical")) > 0.5f || Input.GetButton("P2_Start") || Input.GetButton("P2_B1") || Input.GetButton("P2_B2") || Input.GetButton("P2_B3") || Input.GetButton("P2_B4") || Input.GetButton("P2_B5") || Input.GetButton("P2_B6") || externalActivity)
            afkTimer = 0f;
        else
            afkTimer += Time.deltaTime;
        externalActivity = false;

        if (heldQuitTimer != 0 || afkTimer - AfkTime + 6f > 0f) {
            quitText.gameObject.SetActive(true);
            quitText.text = MenuMessage + new string('.', (int)Mathf.Min(Mathf.Max(heldQuitTimer * 3f, afkTimer - AfkTime + 10f * 0.4f), 3));
        } else quitText.gameObject.SetActive(false);
    }

    public void OnApplicationQuit()
    {
        BackToMenu();
    }
}
