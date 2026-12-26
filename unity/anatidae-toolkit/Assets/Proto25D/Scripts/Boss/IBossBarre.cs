/// Ce que la barre de vie de boss du HUD (ToyHud.DrawBoss) lit : Ginger (ToyBoss) et l'aspirateur-robot (ToyAspirateurBoss).
public interface IBossBarre
{
    string NomBarre { get; }
    int PvMax { get; }
    /// 0..1 : vie affichée (suit les PV en douceur), et part « fantôme » qui descend plus lentement après un coup.
    float PvLisse { get; }
    float PvFantome { get; }
    float DernierCoup { get; }
    /// Dernier soin (+1 PV toutes les 45 s) : la barre passe au vert
    float DernierSoin { get; }
    bool EnRepos { get; }
    bool Vaincu { get; }
    /// 0..1 du repos restant
    float Repos01 { get; }
    /// Secondes avant le prochain repos
    float AvantRepos { get; }
    /// Texte de l'état « au repos » (ex. « AU REPOS · GLISSE-LUI DESSUS ! »)
    string TexteRepos { get; }
    /// Mot du compte à rebours avant le repos (« REPOS », « RECHARGE »)
    string MotRepos { get; }
}
