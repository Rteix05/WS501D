using System;
using System.Collections.Generic;
using Anatidae;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/*
 Écrans de fin en style B4, à la place de ceux du prefab Anatidae (le HighscoreManager sert toujours
 à lire et envoyer les scores) :
 - saisie du nom (3 caractères) avec les commandes du gagnant : haut/bas = lettre, gauche/droite = case,
   B1 = valider, B2 = effacer ;
 - tableau des records de la borne, avec le nouveau score mis en valeur.
*/
public class OutScores : MonoBehaviour
{
    const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
    const float NameTimeout = 25f;   // sans action, le nom est validé tel quel

    RectTransform nameUI, boardUI;
    TextMeshProUGUI nameScore, nameWho, nameHint;
    RawImage namePortrait; Image namePortraitFrame;
    readonly TextMeshProUGUI[] letters = new TextMeshProUGUI[3];
    readonly RectTransform[] letterBoxes = new RectTransform[3];
    RectTransform cursorUp, cursorDown;
    readonly TextMeshProUGUI[] boardRows = new TextMeshProUGUI[10];
    readonly Image[] boardBacks = new Image[10];
    TextMeshProUGUI boardHint;

    OutController ctrl;
    readonly char[] entry = new char[3];
    int cursor, lastDirY, lastDirX;
    float repeatAt, lastInput;
    Action<string> onDone;

    public bool EnteringName => nameUI != null && nameUI.gameObject.activeSelf;
    public bool ShowingBoard => boardUI != null && boardUI.gameObject.activeSelf;

    // ---------- Construction ----------
    public void Build(Transform canvas)
    {
        var C = new Vector2(.5f, .5f);

        // Saisie du nom
        nameUI = Stretch("Saisie du nom", canvas);
        OutArt.UIImage("fond", nameUI, C, Vector2.zero, new Vector2(1920, 1080), OutArt.Yellow);
        var dots = OutArt.UIImage("trame", nameUI, new Vector2(1, 1), new Vector2(-260, -240), new Vector2(900, 900), OutArt.Red, OutArt.Halftone);
        dots.transform.rotation = Quaternion.Euler(0, 0, 180);
        OutArt.UITitle("TOP 10 !", nameUI, new Vector2(.5f, 1), new Vector2(0, -120), 150, OutArt.White, OutArt.Red);
        namePortraitFrame = OutArt.UIPanel("Portrait", nameUI, C, new Vector2(-520, 110), new Vector2(230, 230), OutArt.Red, 8, 12)
            .Find("fill").GetComponent<Image>();
        namePortrait = RawImg(namePortraitFrame.transform.parent, 230);
        nameWho = OutArt.UIText("", nameUI, C, new Vector2(-520, -45), new Vector2(520, 60), 48, OutArt.Black, true);
        var scorePanel = OutArt.UIPanel("Score", nameUI, C, new Vector2(-520, -150), new Vector2(380, 110), OutArt.Black, 0, 10);
        nameScore = OutArt.UIText("", scorePanel, C, Vector2.zero, new Vector2(370, 110), 84, OutArt.Yellow, true);
        OutArt.UIText("TON NOM", nameUI, C, new Vector2(220, 250), new Vector2(700, 80), 70, OutArt.Black, true);
        for (int i = 0; i < 3; i++) {
            var box = OutArt.UIPanel("Lettre " + (i + 1), nameUI, C, new Vector2(20 + i * 210, 40), new Vector2(170, 220), OutArt.White, 8, 14);
            letters[i] = OutArt.UIText("A", box, C, new Vector2(0, -6), new Vector2(170, 220), 190, OutArt.Black, true);
            letterBoxes[i] = box;
        }
        cursorUp = Arrow(nameUI, 0); cursorDown = Arrow(nameUI, 180);
        nameHint = OutArt.UIText("HAUT / BAS : LETTRE    GAUCHE / DROITE : CASE    B1 : VALIDER    B2 : EFFACER",
            nameUI, new Vector2(.5f, 0), new Vector2(0, 90), new Vector2(1800, 60), 34, OutArt.Black, false);

        // Tableau des records
        boardUI = Stretch("Records", canvas);
        OutArt.UIImage("fond", boardUI, C, Vector2.zero, new Vector2(1920, 1080), OutArt.Yellow);
        var dots2 = OutArt.UIImage("trame", boardUI, new Vector2(0, 0), new Vector2(260, 240), new Vector2(900, 900), OutArt.Red, OutArt.Halftone);
        dots2.transform.rotation = Quaternion.Euler(0, 0, 0);
        OutArt.UITitle("MEILLEURS TEMPS", boardUI, new Vector2(.5f, 1), new Vector2(0, -110), 130, OutArt.White, OutArt.Red);
        var panel = OutArt.UIPanel("Tableau", boardUI, C, new Vector2(0, -40), new Vector2(1100, 760), OutArt.White, 10, 18);
        panel.localRotation = Quaternion.Euler(0, 0, -1f);
        for (int i = 0; i < 10; i++) {
            float y = 340 - i * 72;
            boardBacks[i] = OutArt.UIImage("surlignage", panel, C, new Vector2(0, y - 20), new Vector2(1060, 66), OutArt.Red);
            boardRows[i] = OutArt.UIText("", panel, C, new Vector2(0, y - 20), new Vector2(980, 66), 54, OutArt.Black, true, 0, TextAlignmentOptions.Left);
        }
        boardHint = OutArt.UIText("APPUIE SUR UN BOUTON", boardUI, new Vector2(.5f, 0), new Vector2(0, 45), new Vector2(1600, 60), 44, OutArt.Black, true);
        HideAll();
    }

    static RectTransform Stretch(string name, Transform parent)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    static RawImage RawImg(Transform parent, float size)
    {
        var img = new GameObject("Image", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        var rt = (RectTransform)img.transform;
        rt.SetParent(parent, false);
        rt.sizeDelta = new Vector2(size, size);
        img.raycastTarget = false;
        return img;
    }

    // Petite flèche (carré tourné à 45°) au-dessus ou en dessous de la case active
    static RectTransform Arrow(Transform parent, float rot)
    {
        var a = OutArt.UIImage("flèche", parent, new Vector2(.5f, .5f), Vector2.zero, new Vector2(46, 46), OutArt.Red).rectTransform;
        a.localRotation = Quaternion.Euler(0, 0, 45 + rot);
        return a;
    }

    public void HideAll()
    {
        nameUI.gameObject.SetActive(false);
        boardUI.gameObject.SetActive(false);
    }

    // ---------- Saisie du nom ----------
    public void BeginNameEntry(OutController controller, string who, string scoreText, Texture portrait, Color color, string defaultName, Action<string> done)
    {
        ctrl = controller; onDone = done;
        string start = string.IsNullOrEmpty(defaultName) ? "AAA" : defaultName.ToUpper();
        for (int i = 0; i < 3; i++) entry[i] = i < start.Length && Alphabet.IndexOf(start[i]) >= 0 ? start[i] : 'A';
        cursor = 0; lastDirX = lastDirY = 0; lastInput = Time.unscaledTime;
        nameWho.text = who;
        nameScore.text = scoreText;
        namePortrait.texture = portrait;
        namePortraitFrame.color = color;
        boardUI.gameObject.SetActive(false);
        nameUI.gameObject.SetActive(true);
        RefreshName();
    }

    void RefreshName()
    {
        for (int i = 0; i < 3; i++) {
            letters[i].text = entry[i].ToString();
            letterBoxes[i].localScale = Vector3.one * (i == cursor ? 1.1f : 1f);
            letters[i].color = i == cursor ? OutArt.Red : OutArt.Black;
        }
        var p = letterBoxes[cursor].anchoredPosition;
        cursorUp.anchoredPosition = p + new Vector2(0, 150);
        cursorDown.anchoredPosition = p + new Vector2(0, -150);
    }

    void Update()
    {
        if (!EnteringName || ctrl == null) return;
        MenuManager.NotifyActivity();   // pas de retour à l'accueil de la borne pendant la saisie
        float now = Time.unscaledTime;
        int dy = ctrl.Y > .5f ? 1 : ctrl.Y < -.5f ? -1 : 0;
        int dx = ctrl.X > .5f ? 1 : ctrl.X < -.5f ? -1 : 0;
        bool changed = false;

        // haut / bas : lettre (avec répétition si on maintient)
        if (dy != 0 && (dy != lastDirY || now >= repeatAt)) {
            int idx = (Alphabet.IndexOf(entry[cursor]) + (dy > 0 ? 1 : -1) + Alphabet.Length) % Alphabet.Length;
            entry[cursor] = Alphabet[idx];
            repeatAt = now + (dy != lastDirY ? .35f : .09f);
            changed = true;
        }
        // gauche / droite : case
        if (dx != 0 && dx != lastDirX) { cursor = Mathf.Clamp(cursor + dx, 0, 2); changed = true; }
        lastDirY = dy; lastDirX = dx;

        if (ctrl.Down(1)) {
            if (cursor < 2) cursor++;
            else { Finish(); return; }
            changed = true;
        }
        if (ctrl.Down(2) && cursor > 0) { cursor--; changed = true; }

        if (changed) { lastInput = now; RefreshName(); ctrl.Buzz(20); }
        if (now - lastInput > NameTimeout) Finish();

        float pulse = 1f + Mathf.Sin(now * 8f) * .08f;
        cursorUp.localScale = cursorDown.localScale = Vector3.one * pulse;
    }

    void Finish()
    {
        nameUI.gameObject.SetActive(false);
        var cb = onDone; onDone = null; ctrl = null;
        cb?.Invoke(new string(entry));
    }

    // ---------- Tableau des records ----------
    public void ShowBoard(List<OutRecords.Entry> list, string highlightName, float highlightScore)
    {
        nameUI.gameObject.SetActive(false);
        boardUI.gameObject.SetActive(true);
        bool highlighted = false;
        for (int i = 0; i < 10; i++) {
            bool has = list != null && i < list.Count;
            boardRows[i].gameObject.SetActive(has || i == 0);
            boardBacks[i].gameObject.SetActive(false);
            if (!has) { if (i == 0) boardRows[i].text = "   PAS ENCORE DE RECORD"; continue; }
            var e = list[i];
            bool mine = !highlighted && highlightName != null && e.name == highlightName && Mathf.Abs(e.score - highlightScore) < .011f;
            if (mine) highlighted = true;
            string rank = i == 0 ? "<color=#E63946>1.</color>" : $"{i + 1}.";
            boardRows[i].text = $"{rank}<pos=12%>{e.name}<pos=66%>{OutRecords.Format(e.score)}";
            boardRows[i].color = mine ? OutArt.White : OutArt.Black;
            boardBacks[i].gameObject.SetActive(mine);
            boardRows[i].fontSize = i == 0 ? 62 : 54;
        }
        boardHint.text = "APPUIE SUR UN BOUTON POUR CONTINUER";
    }
}
