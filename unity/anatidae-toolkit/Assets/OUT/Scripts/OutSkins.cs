using UnityEngine;

/*
 Skins des coureurs, dessinés par code avec les aides d'OutArt (style BD : aplats, contours noirs).
 Pivot aux pieds, ~1,4 unité de haut, regard vers la droite. Le jeu anime les pivots des membres.
 Tous les skins portent un foulard à la couleur du joueur : c'est ce qui distingue les 4 joueurs.
 - Jordan : un homme en costume de canard
 - Jamal : un rappeur tout en noir (bonnet, grosses lunettes noires, doudoune, chaîne dorée)
 - Mamie Turbo : une grand-mère en survêtement, bigoudis et lunettes rondes
 - Nitro : un mannequin de crash-test
*/
public enum OutSkinId { Jordan, Jamal, Mamie, Nitro }

public class OutSkinRig
{
    public Transform legL, legR, armL, armR, head;
}

public static class OutSkins
{
    public const int Count = 4;
    public static readonly string[] Names = { "JORDAN", "JAMAL", "MAMIE TURBO", "NITRO" };

    // Mini-dialogues de victoire (comme dans SpeedRunners) : une réplique au hasard à chaque manche gagnée
    public static readonly string[][] RoundLines = {
        new[] { "COIN COIN ! ÇA VEUT DIRE « OUT » EN CANARD.", "MÊME EN COSTUME, JE VOUS PLUME.", "LE CANARD EST TOUJOURS DEBOUT !" },
        new[] { "TROP FACILE. J'AI MÊME PAS ENLEVÉ MES LUNETTES.", "TOUT EN NOIR, TOUT DEVANT.", "VOUS M'AVEZ VU PASSER ? NON ? NORMAL." },
        new[] { "À MON ÂGE, ON NE FREINE PLUS !", "QUI VEUT UN BONBON ? PERSONNE ? TANT PIS.", "J'AI FAIT LES SOLDES, MOI. ÇA, C'EST RIEN." },
        new[] { "IMPACT CONFIRMÉ. ADVERSAIRE ÉJECTÉ.", "CRASH-TEST RÉUSSI. POUR VOUS, MOINS.", "AUCUN DOMMAGE DÉTECTÉ. CHEZ MOI." },
    };
    // Réplique de la victoire finale, sur le podium
    public static readonly string[] WinLines = {
        "LES CANARDS, C'EST FAIT POUR VOLER. PAS POUR PERDRE.",
        "LE PODIUM, C'EST MA SCÈNE. MERCI, MERCI.",
        "ET MAINTENANT, TOUT LE MONDE À TABLE !",
        "RAPPORT FINAL : 100 % DE VICTOIRE.",
    };

    public static string RandomRoundLine(OutSkinId id)
    {
        var lines = RoundLines[(int)id];
        return lines[Random.Range(0, lines.Length)];
    }

    static readonly Color SkinLight = OutArt.Hex("#F2C6A0");
    static readonly Color SkinDark = OutArt.Hex("#5C3A21");
    static readonly Color Duck = OutArt.Hex("#FFC93C");
    static readonly Color Orange = OutArt.Hex("#FF8C1A");
    static readonly Color Puffer = OutArt.Hex("#1E1E1E");
    static readonly Color PufferLine = OutArt.Hex("#3A3A3A");
    static readonly Color Gold = OutArt.Hex("#FFC300");
    static readonly Color Denim = OutArt.Hex("#2B2D42");
    static readonly Color Pink = OutArt.Hex("#FF4FA3");
    static readonly Color Dummy = OutArt.Hex("#D9D9D9");

    const float LegLen = .5f, ArmLen = .42f;
    static readonly Vector2 HeadPos = new(.05f, 1.3f);

    // Ordres d'affichage (order = base) :
    // order     : membres arrière          order + 2 : corps (contour à + 1)
    // order + 3 : détails du corps         order + 4/5 : tête (contour / remplissage), foulard
    // order + 6 : visage, accessoires, bras avant
    public static OutSkinRig Build(OutSkinId id, Transform visual, Color playerColor, int order)
    {
        var rig = new OutSkinRig();
        switch (id) {
            case OutSkinId.Jordan: BuildJordan(rig, visual, order); break;
            case OutSkinId.Jamal: BuildJamal(rig, visual, order); break;
            case OutSkinId.Mamie: BuildMamie(rig, visual, order); break;
            default: BuildNitro(rig, visual, order); break;
        }
        // Foulard commun à la couleur du joueur
        OutArt.OutlinedBox("Foulard", visual, new Vector2(0, 1.02f), new Vector2(.5f, .1f), playerColor, order + 4, .05f, 0);
        return rig;
    }

    // ---------- Jordan : homme en costume de canard ----------
    static void BuildJordan(OutSkinRig rig, Transform v, int o)
    {
        rig.legL = Leg(v, "JambeG", -.08f, Orange, o);
        rig.legR = Leg(v, "JambeD", .08f, Orange, o);
        foreach (var leg in new[] { rig.legL, rig.legR })   // pattes palmées
            OutArt.OutlinedBox("Patte", leg, new Vector2(.08f, -LegLen), new Vector2(.24f, .07f), Orange, o, .04f, 0);
        rig.armL = Arm(v, "BrasG", -.05f, Duck, o, OutArt.White);

        OutArt.OutlinedBox("Corps", v, new Vector2(0, .75f), new Vector2(.58f, .62f), Duck, o + 2, .09f, 0);
        Shade(v, new Vector2(.58f, .62f), Duck, o + 2);
        var belly = OutArt.SpriteObj("Ventre", v, OutArt.Circle, new Vector2(.08f, .72f), 1f, OutArt.White, o + 3);
        belly.transform.localScale = new Vector3(.3f, .4f, 1);

        rig.head = Head(v, Duck, o, .66f, .52f, new Vector2(.05f, 1.32f));
        // touffe de plumes sur la capuche
        foreach (var p in new[] { new Vector2(-.12f, .3f), new Vector2(-.03f, .35f), new Vector2(.06f, .3f) }) {
            OutArt.SpriteObj("Plume contour", rig.head, OutArt.Circle, p, .17f, OutArt.Black, o + 3);
            Front(OutArt.SpriteObj("Plume", rig.head, OutArt.Circle, p, .11f, Duck, o + 3).transform);
        }
        // visage dans l'ouverture de la capuche
        OutArt.SpriteObj("Visage", rig.head, OutArt.Circle, new Vector2(.08f, -.04f), .3f, SkinLight, o + 6);
        Front(OutArt.SpriteObj("Oeil", rig.head, OutArt.Circle, new Vector2(.03f, 0), .055f, OutArt.Black, o + 6).transform);
        Front(OutArt.SpriteObj("Oeil", rig.head, OutArt.Circle, new Vector2(.13f, 0), .055f, OutArt.Black, o + 6).transform);
        // bec orange au-dessus du visage (le haut de la capuche)
        Front(OutArt.OutlinedBox("Bec", rig.head, new Vector2(.3f, .12f), new Vector2(.28f, .09f), Orange, o + 6, .04f, 0));
        Front(OutArt.OutlinedBox("Bec bas", rig.head, new Vector2(.28f, .05f), new Vector2(.22f, .06f), Orange, o + 6, .04f, 0));

        rig.armR = Arm(v, "BrasD", .05f, Duck, o + 6, OutArt.White);
    }

    // ---------- Jamal : rappeur tout en noir ----------
    static void BuildJamal(OutSkinRig rig, Transform v, int o)
    {
        rig.legL = Leg(v, "JambeG", -.08f, Denim, o);
        rig.legR = Leg(v, "JambeD", .08f, Denim, o);
        foreach (var leg in new[] { rig.legL, rig.legR }) {   // grosses chaussures noires, semelle blanche
            OutArt.OutlinedBox("Chaussure", leg, new Vector2(.07f, -LegLen), new Vector2(.27f, .13f), OutArt.Black, o, .04f, 0);
            Front(OutArt.Box("Semelle", leg, new Vector2(.07f, -LegLen - .055f), new Vector2(.27f, .035f), OutArt.White, o).transform);
        }
        rig.armL = Arm(v, "BrasG", -.05f, Puffer, o, SkinDark);

        // doudoune matelassée
        OutArt.OutlinedBox("Doudoune", v, new Vector2(0, .75f), new Vector2(.62f, .64f), Puffer, o + 2, .09f, 0);
        foreach (float y in new[] { .62f, .75f, .88f })
            OutArt.Box("Matelassé", v, new Vector2(0, y), new Vector2(.58f, .03f), PufferLine, o + 3);
        // chaîne dorée en V
        foreach (var p in new[] { new Vector2(-.12f, .97f), new Vector2(-.06f, .9f), new Vector2(.01f, .86f), new Vector2(.08f, .9f), new Vector2(.14f, .97f) })
            OutArt.SpriteObj("Chaîne", v, OutArt.Circle, p, .07f, Gold, o + 5);

        rig.head = Head(v, SkinDark, o, .62f, .48f, HeadPos);
        // bonnet noir avec revers
        OutArt.OutlinedBox("Bonnet", rig.head, new Vector2(-.02f, .22f), new Vector2(.5f, .22f), OutArt.Black, o + 6, .05f, 0);
        Front(OutArt.Box("Revers", rig.head, new Vector2(-.02f, .12f), new Vector2(.52f, .07f), PufferLine, o + 6).transform);
        // grosses lunettes de soleil noires, opaques, qui cachent les yeux
        Front(OutArt.OutlinedBox("Lunettes", rig.head, new Vector2(.1f, -.01f), new Vector2(.38f, .14f), OutArt.Black, o + 6, .03f, 0));
        Front(Front(OutArt.Box("Reflet", rig.head, new Vector2(.19f, .03f), new Vector2(.07f, .03f), OutArt.White, o + 6).transform));
        Mouth(rig.head, new Vector2(.15f, -.14f), .09f, o + 6);   // petit sourire en coin

        rig.armR = Arm(v, "BrasD", .05f, Puffer, o + 6, SkinDark);
    }

    // ---------- Mamie Turbo : grand-mère sportive ----------
    static void BuildMamie(OutSkinRig rig, Transform v, int o)
    {
        rig.legL = Leg(v, "JambeG", -.08f, Pink, o);
        rig.legR = Leg(v, "JambeD", .08f, Pink, o);
        foreach (var leg in new[] { rig.legL, rig.legR })   // baskets blanches
            OutArt.OutlinedBox("Basket", leg, new Vector2(.07f, -LegLen), new Vector2(.24f, .1f), OutArt.White, o, .04f, 0);
        rig.armL = Arm(v, "BrasG", -.05f, Pink, o, SkinLight);

        OutArt.OutlinedBox("Survêtement", v, new Vector2(0, .75f), new Vector2(.55f, .6f), Pink, o + 2, .09f, 0);
        Shade(v, new Vector2(.55f, .6f), Pink, o + 2);
        foreach (float x in new[] { -.17f, .17f })
            OutArt.Box("Bande", v, new Vector2(x, .75f), new Vector2(.05f, .56f), OutArt.White, o + 3);

        rig.head = Head(v, SkinLight, o, .62f, .48f, HeadPos);
        // chignon blanc à l'arrière
        OutArt.SpriteObj("Chignon contour", rig.head, OutArt.Circle, new Vector2(-.2f, .22f), .32f, OutArt.Black, o + 3);
        Front(OutArt.SpriteObj("Chignon", rig.head, OutArt.Circle, new Vector2(-.2f, .22f), .25f, OutArt.White, o + 3).transform);
        // bigoudis
        var curlers = new[] { (new Vector2(-.06f, .27f), OutArt.Blue), (new Vector2(.06f, .29f), Pink), (new Vector2(.17f, .23f), OutArt.Blue) };
        foreach (var (p, c) in curlers) {
            OutArt.SpriteObj("Bigoudi contour", rig.head, OutArt.Circle, p, .15f, OutArt.Black, o + 6);
            Front(OutArt.SpriteObj("Bigoudi", rig.head, OutArt.Circle, p, .1f, c, o + 6).transform);
        }
        // lunettes rondes
        foreach (float x in new[] { .06f, .2f }) {
            OutArt.SpriteObj("Lunette", rig.head, OutArt.Circle, new Vector2(x, 0), .14f, OutArt.Black, o + 6);
            Front(OutArt.SpriteObj("Verre", rig.head, OutArt.Circle, new Vector2(x, 0), .08f, SkinLight, o + 6).transform);
        }

        Mouth(rig.head, new Vector2(.14f, -.13f), .11f, o + 6);
        rig.armR = Arm(v, "BrasD", .05f, Pink, o + 6, SkinLight);
    }

    // ---------- Nitro : mannequin de crash-test ----------
    static void BuildNitro(OutSkinRig rig, Transform v, int o)
    {
        rig.legL = Leg(v, "JambeG", -.08f, Dummy, o);
        rig.legR = Leg(v, "JambeD", .08f, Dummy, o);
        foreach (var leg in new[] { rig.legL, rig.legR }) {
            Joint(leg, LegLen / 2f, o);
            OutArt.OutlinedBox("Pied", leg, new Vector2(.06f, -LegLen), new Vector2(.2f, .08f), Dummy, o, .04f, 0);
        }
        rig.armL = Arm(v, "BrasG", -.05f, Dummy, o);
        Joint(rig.armL, ArmLen / 2f, o);

        OutArt.OutlinedBox("Corps", v, new Vector2(0, .75f), new Vector2(.55f, .6f), Dummy, o + 2, .09f, 0);
        Shade(v, new Vector2(.55f, .6f), Dummy, o + 2);
        Target(v, new Vector2(.08f, .78f), .18f, o + 3);

        rig.head = Head(v, Dummy, o, .62f, .48f, HeadPos);
        OutArt.OutlinedBox("Casque", rig.head, new Vector2(-.01f, .2f), new Vector2(.5f, .18f), OutArt.Black, o + 6, .04f, 0);
        Target(rig.head, new Vector2(-.04f, -.03f), .13f, o + 6);
        Mouth(rig.head, new Vector2(.13f, -.12f), .12f, o + 6);

        rig.armR = Arm(v, "BrasD", .05f, Dummy, o + 6);
        Joint(rig.armR, ArmLen / 2f, o + 6);
    }

    // ---------- Éléments communs ----------
    static Transform Head(Transform v, Color fill, int o, float outline, float size, Vector2 pos)
    {
        var head = new GameObject("Tête").transform;
        head.SetParent(v, false);
        head.localPosition = pos;
        OutArt.SpriteObj("Contour", head, OutArt.Circle, Vector2.zero, outline, OutArt.Black, o + 4);
        OutArt.SpriteObj("Tête", head, OutArt.Circle, Vector2.zero, size, fill, o + 5);
        return head;
    }

    static Transform Leg(Transform v, string name, float x, Color c, int order) => Limb(v, name, new Vector2(x, .48f), LegLen, c, order);
    // Bras avec une main ronde au bout (contour noir)
    static Transform Arm(Transform v, string name, float x, Color c, int order, Color? hand = null)
    {
        var t = Limb(v, name, new Vector2(x, .95f), ArmLen, c, order);
        Front(Front(OutArt.SpriteObj("Main contour", t, OutArt.Circle, new Vector2(0, -ArmLen), .17f, OutArt.Black, order).transform));
        Front(Front(Front(OutArt.SpriteObj("Main", t, OutArt.Circle, new Vector2(0, -ArmLen), .11f, hand ?? c, order).transform)));
        return t;
    }

    // Ombre BD en aplat sur le bas du corps + petit reflet, par-dessus le remplissage du corps
    static void Shade(Transform v, Vector2 size, Color body, int order)
    {
        Front(OutArt.Box("Ombre", v, new Vector2(0, .75f - size.y * .3f), new Vector2(size.x, size.y * .4f), Color.Lerp(body, OutArt.Black, .3f), order).transform);
        Front(OutArt.Box("Reflet", v, new Vector2(-size.x * .3f, .8f), new Vector2(size.x * .1f, size.y * .45f), Color.Lerp(body, OutArt.White, .45f), order).transform);
    }

    static void Mouth(Transform head, Vector2 pos, float width, int order) =>
        Front(Front(OutArt.Box("Bouche", head, pos, new Vector2(width, .028f), OutArt.Black, order).transform));

    // Membre : pivot à l'articulation, trait noir avec un trait de couleur par-dessus
    static Transform Limb(Transform v, string name, Vector2 pivot, float len, Color color, int order)
    {
        var t = new GameObject(name).transform;
        t.SetParent(v, false);
        t.localPosition = pivot;
        OutArt.Box("Contour", t, new Vector2(0, -len / 2f), new Vector2(.13f, len + .04f), OutArt.Black, order);
        Front(OutArt.Box("Couleur", t, new Vector2(0, -len / 2f), new Vector2(.07f, len - .02f), color, order).transform);
        return t;
    }

    // Articulation noire de mannequin, au milieu du membre
    static void Joint(Transform limb, float y, int order) =>
        Front(Front(OutArt.SpriteObj("Articulation", limb, OutArt.Circle, new Vector2(0, -y), .1f, OutArt.Black, order).transform));

    // Cible de crash-test : disque jaune et croix noire
    static void Target(Transform parent, Vector2 pos, float size, int order)
    {
        OutArt.SpriteObj("Cible", parent, OutArt.Circle, pos, size, Gold, order);
        Front(OutArt.Box("Croix", parent, pos, new Vector2(size, size * .16f), OutArt.Black, order).transform);
        Front(OutArt.Box("Croix", parent, pos, new Vector2(size * .16f, size), OutArt.Black, order).transform);
    }

    // Même ordre d'affichage : un peu plus près de la caméra pour passer devant
    static Transform Front(Transform t)
    {
        var p = t.localPosition;
        p.z -= .01f;
        t.localPosition = p;
        return t;
    }
}
