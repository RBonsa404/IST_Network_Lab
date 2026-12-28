using System;
using UnityEngine;

/// Réseau du club : poste, prise murale, câble du mur, panneau, cordon, port du switch. Démarrage du Catalyst 9200L et voyants d'après la fiche 1.
public class ReseauClub : MonoBehaviour
{
    public PortRJ45[] murales = new PortRJ45[24], panneau = new PortRJ45[24], ports = new PortRJ45[24]; // la prise murale n arrive au port n du panneau
    public Transform ficheSwitch; public VoyantsSwitch voyants;
    public float autotest = 60, chargement = 180, ecoute = 30; // s : autotest « environ 1 minute » et attente STP « jusqu'à 30 s », fiche 1 ; chargement : hypothèse
    public float acceleration = 1; // pour les essais
    public enum Phase { Eteint, Autotest, Chargement, Pret }
    public enum Lien { Aucun, Attente, Actif, Bloque }
    public Phase Etat { get; private set; } public event Action<Phase> Demarrage; public event Action<int, Lien> Change;
    readonly Lien[] lien = new Lien[24]; readonly float[] depuis = new float[24]; readonly int[] debit = new int[24], boucle = new int[24]; float t, prochain; PriseSecteur[] prises;

    public Lien EtatPort(int n) => lien[n - 1]; public int Debit(int n) => debit[n - 1];
    public int Actifs { get { int k = 0; foreach (var l in lien) if (l == Lien.Actif) k++; return k; } }
    public bool Alimente { get { prises ??= FindObjectsByType<PriseSecteur>(FindObjectsSortMode.None); foreach (var p in prises) if (p.Fiche == ficheSwitch) return p.SousTension; return false; } }
    void Awake() { if (ficheSwitch) ficheSwitch.GetComponentInParent<CableSouple>().scelleB = true; } // avant que le câble ne reprenne sa place
    void Update() => Pas(Time.deltaTime * acceleration);

    public void Pas(float dt)
    {
        bool sous = Alimente; if (!sous) { if (Etat != Phase.Eteint) Passer(Phase.Eteint); t = 0; } else { if (Etat == Phase.Eteint) { t = 0; Passer(Phase.Autotest); } t += dt; if (Etat == Phase.Autotest && t >= autotest) Passer(Phase.Chargement); if (Etat == Phase.Chargement && t >= autotest + chargement) Passer(Phase.Pret); }
        if (Etat == Phase.Pret) for (int i = 0; i < 24; i++) if (lien[i] == Lien.Attente && (depuis[i] += dt) >= ecoute) { lien[i] = Lien.Actif; Change?.Invoke(i + 1, Lien.Actif); Voyant(i); }
        if ((prochain -= dt / Mathf.Max(acceleration, .01f)) > 0) return; prochain = .1f; Sonder();
    }

    void Passer(Phase p)
    {
        Etat = p; Array.Clear(lien, 0, 24); Array.Clear(depuis, 0, 24); var v = voyants; v.Eteindre(); var V = VoyantsSwitch.Vert; var F = VoyantsSwitch.Rythme.Fixe; if (p == Phase.Eteint) { Demarrage?.Invoke(p); return; }
        v.Regler(VoyantsSwitch.AlimAC, F, V); v.Regler(VoyantsSwitch.AlimPS, F, V); v.Regler(VoyantsSwitch.Systeme, p == Phase.Pret ? F : VoyantsSwitch.Rythme.Clignote, V);
        if (p == Phase.Autotest) { for (int i = 0; i < 28; i++) v.Regler(i, F, V); foreach (int i in new[] { VoyantsSwitch.Actif, VoyantsSwitch.Pile, VoyantsSwitch.Console, VoyantsSwitch.Status, VoyantsSwitch.Duplex, VoyantsSwitch.Speed }) v.Regler(i, F, V); }
        if (p == Phase.Pret) { v.Regler(VoyantsSwitch.Actif, F, V); v.Regler(VoyantsSwitch.Status, F, V); prochain = 0; } Demarrage?.Invoke(p);
    }

    void Sonder()
    {
        for (int i = 0; i < 24; i++)
        {
            int d = Etat == Phase.Pret ? Suivre(ports[i], out boucle[i]) : 0; if (d == 0) boucle[i] = 0; debit[i] = d; bool bloque = boucle[i] > 0 && boucle[i] < i + 1; // boucle : STP laisse passer le port de plus petit numéro et bloque l'autre
            var l = d == 0 ? Lien.Aucun : bloque ? Lien.Bloque : lien[i] is Lien.Aucun or Lien.Bloque ? Lien.Attente : lien[i]; if (l == lien[i]) continue; lien[i] = l; depuis[i] = 0; Change?.Invoke(i + 1, l); if (Etat == Phase.Pret) Voyant(i);
        }
    }
    void Voyant(int i) => voyants.Regler(i, lien[i] == Lien.Aucun ? VoyantsSwitch.Rythme.Eteint : lien[i] == Lien.Actif ? VoyantsSwitch.Rythme.Clignote : VoyantsSwitch.Rythme.Fixe, lien[i] == Lien.Actif ? VoyantsSwitch.Vert : VoyantsSwitch.Orange);

    /// Débit du lien vu de ce port, 0 sans lien. Suit les fils un par un, à travers les murs.
    public int Suivre(PortRJ45 p, out int portBoucle)
    {
        portBoucle = 0; Span<int> fil = stackalloc int[8]; for (int k = 0; k < 8; k++) fil[k] = k + 1; // broche atteinte par chaque fil parti du port
        for (int saut = 0; saut < 6; saut++)
        {
            var b = p ? p.Cordon : null; if (!b || !p.Enclenche) return 0; int ici = p.Bout; var q = b.Port(1 - ici); if (!q || !q.Enclenche) return 0;
            for (int k = 0; k < 8; k++) if (fil[k] > 0) { int a = ici == 0 ? fil[k] - 1 : Array.IndexOf(b.fils, fil[k]); fil[k] = a < 0 || b.coupure[a] > 0 ? 0 : ici == 0 ? b.fils[a] : a + 1; }
            int n = Array.IndexOf(panneau, q); if (n >= 0) { p = murales[n]; if (!p) return 0; continue; } n = Array.IndexOf(murales, q); if (n >= 0) { p = panneau[n]; if (!p) return 0; continue; }
            n = Array.IndexOf(ports, q); if (n >= 0) { portBoucle = n + 1; if (n + 1 == Array.IndexOf(ports, p) + 1) return 0; return Paires(fil, 1000); }
            return q.vitesse > 0 ? Paires(fil, q.vitesse) : 0;
        }
        return 0;
    }
    /// 1 000 Mb/s demande quatre paires, 100 Mb/s les paires 1-2 et 3-6. Le croisement se corrige seul (Auto-MDIX) ; une paire doit arriver sur une paire.
    static int Paires(Span<int> f, int max)
    {
        bool Ok(int x, int y) => x > 0 && y > 0 && (x, y) is (1, 2) or (2, 1) or (3, 6) or (6, 3) or (4, 5) or (5, 4) or (7, 8) or (8, 7); if (!Ok(f[0], f[1]) || !Ok(f[2], f[5])) return 0; bool quatre = Ok(f[3], f[4]) && Ok(f[6], f[7]); return max >= 1000 && !quatre ? 100 : max; // repli à 100 Mb/s : hypothèse
    }
}
