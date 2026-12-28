using System;
using System.Linq;
using Reseau;
using UnityEngine;
using UnityEngine.UI;
using Input = Entree;

/// Suite du laboratoire : l'atelier libre, où l'on monte ce qu'on veut, et l'entraînement au calcul d'adresses.
public partial class EcranLabo
{
    // ------------------------------------------------------------------ atelier libre
    const string CleAtelier = "atelier"; bool Libre0 => courant != null && courant.n == 0; float garde0;
    public void AtelierLibre() { var n = Atelier.Niveau(); var p = new Partie(n); Atelier.Remonter(p.monde, Prefs.GetString(CleAtelier, "")); if (p.monde.etiquettes.Count == 0) { Atelier.Ajouter(p.monde, "S"); Atelier.Ajouter(p.monde, "P"); Atelier.Ajouter(p.monde, "P"); } conseil = null; Installer(n, p); }
    void GarderAtelier() { if (!Libre0 || partie == null) return; Prefs.SetString(CleAtelier, Atelier.Garder(partie.monde)); Prefs.Save(); }
    void PoserAppareil(string genre) { var n = Atelier.Ajouter(partie.monde, genre); if (n == null) { message.text = $"L'atelier s'arrête à {Atelier.Max} appareils."; message.color = Kit.Or; return; } Ranger(); GarderAtelier(); OuvrirAppareil(n); Tableau(); }
    void Retirer() { if (ouvert == null || partie.monde.etiquettes.Count <= 1) return; var n = ouvert; terminaux.Remove(n); ouverts.Remove(n); premier = null; Atelier.Enlever(partie.monde, n); Ranger(); GarderAtelier(); OuvrirAppareil(partie.monde.etiquettes.First().Key); Tableau(); }
    void TableauAtelier()
    {
        float y = 28; void Dire(string t, int s, Color c, float h, bool g = false) { Kit.Cadre("T", gauche, 28, y, 388, h).Texte(t, s, c, TextAnchor.UpperLeft, g); y += h; } void B(string t, Action f, bool fort = false) { Kit.Bouton(gauche, 28, y, 384, 54, t, f, fort, 21); y += 62; }
        Dire("Rien à réussir ici", 26, Kit.Blanc, 40, true); Dire("Pose des appareils, relie-les avec +, règle-les. Tout est gardé pour la prochaine fois.", 19, Kit.Gris, 92); Dire($"{partie.monde.etiquettes.Count} appareils sur {Atelier.Max}", 18, Kit.Or, 34); B("Ajouter un routeur", () => PoserAppareil("R")); B("Ajouter un switch", () => PoserAppareil("S")); B("Ajouter un poste", () => PoserAppareil("P")); y += 14; B(ouvert == null ? "Retirer" : "Retirer " + ouvert, Retirer); B("Tout vider", () => { Prefs.DeleteKey(CleAtelier); AtelierLibre(); });
        y += 20; Dire("Des idées", 20, Kit.Blanc, 32, true); foreach (var i in new[] { "Deux VLAN sur deux switchs, reliés par un seul câble.", "Trois routeurs en triangle, avec OSPF, puis coupe un lien.", "Un poste qui reçoit son adresse d'un routeur, à deux switchs de là." }) Dire("•  " + i, 18, Kit.Gris, 56);
    }

    // ------------------------------------------------------------------ calcul d'adresses
    static readonly System.Random tirage = new(); readonly int[] justes = new int[3]; // série en cours, bonnes réponses, questions
    int Tour { get => Prefs.GetInt("calcul_record", 0); set { Prefs.SetInt("calcul_record", value); Prefs.Save(); } }
    public Question question; Action<int> choisir; int sujet = -1;
    public void Entrainement(int s = -1) { sujet = s; Array.Clear(justes, 0, 3); Demander(); }
    void Demander()
    {
        int niv = 1 + Mathf.Min(2, justes[0] / 5), k = sujet >= 0 ? sujet : tirage.Next(Exercices.Sujets.Length); var q = question = Exercices.Tirer(tirage, k, niv); partie = null; var p = Page("Calcul"); Kit.Cadre("T", p, 96, 60, 1000, 70).Texte("Calcul d'adresses", 52, Kit.Blanc, TextAnchor.MiddleLeft, true); Kit.Cadre("S", p, 96, 132, 1200, 36).Texte("Cinq bonnes réponses d'affilée, et les questions deviennent plus dures.", 24, Kit.Gris); Kit.Bouton(p, 1480, 72, 340, 56, "Niveaux", Choisir, true);
        float x = 96; void Sujet(string t, int i) { float l = 34 + t.Length * 10.5f; var b = Kit.Bouton(p, x, 196, l, 46, t, () => Entrainement(i), false, 18); b.coche = sujet == i; b.Peindre(); x += l + 8; } Sujet("Tout mélangé", -1); for (int i = 0; i < Exercices.Sujets.Length; i++) Sujet(Exercices.Sujets[i], i);
        int lignes = q.texte.Count(c => c == '\n'); var z = Kit.Cadre("Question", p, 96, 280, 1728, 250); z.Fond(Kit.Encre, 18); Kit.Cadre("N", z, 40, 22, 900, 32).Texte($"{q.sujet}, difficulté {niv} sur 3", 20, Kit.Or); Kit.Cadre("Q", z, 40, 62, 1648, 176).Texte(q.texte, lignes > 0 ? 27 : 40, Kit.Blanc, lignes > 0 ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft, lignes == 0);
        var compte = Kit.Cadre("Serie", p, 96, 950, 1100, 40).Texte("", 24, Kit.Gris); void Compter() => compte.text = $"Série en cours : {justes[0]}      Meilleure série : {Tour}      Bonnes réponses : {justes[1]} sur {justes[2]}"; Compter(); var bs = new Bouton[q.choix.Length]; var cases = new Image[q.choix.Length]; bool dit = false;
        for (int i = 0; i < q.choix.Length; i++) { int c = i; cases[i] = Kit.Cadre("Case", p, 96 + i % 2 * 874, 560 + i / 2 * 92, 854, 78).Fond(Kit.Encre, 14); bs[i] = Kit.Bouton(p, 96 + i % 2 * 874, 560 + i / 2 * 92, 854, 78, $"{i + 1}.   {q.choix[i]}", () => choisir(c), false, 30); }
        choisir = c => { if (dit) { Demander(); return; } if (c >= q.choix.Length) return; dit = true; bool bon = c == q.bonne; justes[2]++; if (bon) { justes[0]++; justes[1]++; if (justes[0] > Tour) Tour = justes[0]; Bouton.Son?.Invoke("etape"); } else justes[0] = 0; Compter(); for (int i = 0; i < bs.Length; i++) { if (i == q.bonne) cases[i].color = new(Vert.r * .5f, Vert.g * .5f, Vert.b * .5f, 1); else if (i == c) cases[i].color = new(Kit.Rouge.r * .5f, Kit.Rouge.g * .5f, Kit.Rouge.b * .5f, 1); bs[i].enabled = false; } var e = Kit.Cadre("Pourquoi", p, 96, 762, 1728, 150); e.Fond(new(1, 1, 1, .05f), 16); Kit.Cadre("P", e, 40, 14, 1280, 122).Texte($"<b>{(bon ? "Juste." : "Non : " + q.choix[q.bonne] + ".")}</b>  {q.pourquoi}", 25, Kit.Blanc); Kit.Bouton(e, 1400, 42, 290, 66, "Suivante", Demander, true, 25); };
    }
    /// Au clavier : 1 à 4 pour répondre, Entrée pour la suite.
    void ClavierCalcul() { if (question == null || choisir == null || page == null || page.name != "Calcul") return; for (int i = 0; i < 4; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i)) { choisir(i); return; } if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) if (page.GetComponentsInChildren<Bouton>().Any(b => b.texte.text == "Suivante")) Demander(); }
    public void Repondre(int i) => choisir(i); // pour l'essai automatique

    // ------------------------------------------------------------------ la panne du jour
    static string Jour => DateTime.Now.ToString("yyyy-MM-dd"); static bool PanneFaite => Prefs.GetString("panne_jour", "") == Jour;
    static int SeriePannes { get { string d = Prefs.GetString("panne_jour", ""); return d == Jour || d == DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd") ? Prefs.GetInt("panne_serie", 0) : 0; } }
    public void PanneDuJour() { conseil = null; Jouer(Programme.PanneDuJour(Programme.DuJour(DateTime.Now))); }
    /// Une panne réparée compte une fois par jour ; un jour sauté remet la série à un.
    static void PanneReparee() { if (PanneFaite) return; int s = SeriePannes + 1; Prefs.SetInt("panne_serie", s); Prefs.SetString("panne_jour", Jour); }

    // ------------------------------------------------------------------ le journal de l'enseignant
    static void Noter(Niveau n, Partie p) { string k = "_" + n.n; int t = Mathf.RoundToInt(p.secondes), v = Prefs.GetInt("temps" + k, 0); Prefs.SetInt("temps" + k, v == 0 ? t : Mathf.Min(v, t)); Prefs.SetInt("essais" + k, Prefs.GetInt("essais" + k, 0) + 1); Prefs.SetInt("indices" + k, p.indices); Prefs.SetString("reprises" + k, string.Join(" ", n.reproches(p.monde))); Prefs.SetString("date" + k, DateTime.Now.ToString("yyyy-MM-dd HH:mm")); }
    /// Un tableau que l'enseignant ouvre dans un tableur. Il reste sur cette machine : rien n'est envoyé.
    public static string Journal(string dossier = null)
    {
        dossier ??= System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "IST Network Lab"); System.IO.Directory.CreateDirectory(dossier); string qui = Sauvegarde.Lire()?.prenom ?? ""; static string C(string t) => "\"" + (t.Length > 0 && t[0] is '=' or '+' or '-' or '@' ? "'" + t : t).Replace("\"", "\"\"") + "\"";
        var o = new System.Text.StringBuilder("Prénom;Niveau;Titre;Étoiles;Réussi;Travail propre;Sans indice;Meilleur score;Meilleur temps (min);Fois terminé;Indices au dernier essai;À reprendre au dernier essai;Dernière fois\r\n");
        foreach (var n in Programme.Complet) { string k = "_" + n.n; int m = Medailles(n.n); static string ON(bool b) => b ? "oui" : "non"; o.Append(string.Join(";", C(qui), n.n, C(n.titre), n.etoiles, ON((m & 1) > 0), ON((m & 2) > 0), ON((m & 4) > 0), Prefs.GetInt("points" + k, 0), (Prefs.GetInt("temps" + k, 0) / 60f).ToString("0.0", new System.Globalization.CultureInfo("fr-FR")), Prefs.GetInt("essais" + k, 0), Prefs.GetInt("indices" + k, 0), C(Prefs.GetString("reprises" + k, "")), C(Prefs.GetString("date" + k, "")))).Append("\r\n"); }
        string f = System.IO.Path.Combine(dossier, $"journal-{DateTime.Now:yyyy-MM-dd-HHmm}.csv"); System.IO.File.WriteAllText(f, o.ToString(), new System.Text.UTF8Encoding(true)); return f;
    }
}
