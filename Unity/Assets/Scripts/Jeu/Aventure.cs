using System.Linq;
using Reseau;

/// Le mode aventure : après le prologue, les niveaux se suivent dans la Maison du Réseau, à pied. Les deux qui demandent la borne ou les téléphones se jouent sur le plan, puis on retourne dans la salle.
public static class Aventure
{
    public static bool EnCours; public static int Attendu; /* niveau à ouvrir sur le plan dès l'arrivée à l'accueil */
    public static bool PrologueFini { get => Prefs.GetInt("prologue_fini", 0) == 1; set { Prefs.SetInt("prologue_fini", value ? 1 : 0); Prefs.Save(); } }
    static bool Reussi(int n) => (EcranLabo.Medailles(n) & 1) > 0;
    public static bool Commencee => PrologueFini || Programme.Complet.Any(x => Reussi(x.n));
    /// Le premier niveau pas encore réussi ; rien quand tout est fait.
    public static Niveau Prochain => Programme.Complet.FirstOrDefault(x => !Reussi(x.n));
    /// Depuis l'accueil. Rend faux si le niveau se joue sur le plan : c'est alors à l'écran d'accueil de l'ouvrir.
    public static bool Entrer(int n) { EnCours = true; if (n == 1 && !Visite.Faite && Visite.Possible) { Visite.Entrer(); return true; } if (!SalleReseau.Possible(n)) return false; SalleReseau.Entrer(n); return true; }
}
