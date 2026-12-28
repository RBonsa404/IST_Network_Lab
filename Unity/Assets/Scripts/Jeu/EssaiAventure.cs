using System;
using System.Collections;
using System.IO;
using System.Linq;
using Reseau;
using UnityEngine;

/// Essai automatique : du bilan du prologue aux niveaux, en appuyant sur les boutons comme un joueur. Lancer avec -aventure <dossier>. Il garde ses réglages à part, jamais ceux du joueur.
public class EssaiAventure : MonoBehaviour
{
    string d; StreamWriter j; int faux;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Lancer() { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-aventure"); if (i < 0) return; var o = new GameObject("EssaiAventure"); DontDestroyOnLoad(o); o.AddComponent<EssaiAventure>().d = a[i + 1]; }
    void V(string n, bool ok, string x = "") { j.WriteLine($"{n} : {x} {(ok ? "OK" : "ECART")}"); j.Flush(); if (!ok) faux++; }
    void Erreur(string m, string p, LogType t) { if (t == LogType.Exception) V("erreur", false, m + " " + p.Split('\n')[0]); }
    IEnumerator Photo(string n, float attente = .8f) { yield return new WaitForSecondsRealtime(attente); yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes($"{d}/{n}.jpg", t.EncodeToJPG(88)); Destroy(t); }
    bool Clic(string t) { var b = FindObjectsByType<Bouton>(FindObjectsSortMode.None).FirstOrDefault(x => x.texte && x.texte.text == t && x.isActiveAndEnabled); V("bouton « " + t + " »", b); if (b) b.Appuyer(); return b; }
    IEnumerator Attendre(Func<bool> f, string quoi) { float t = 0; while (!f() && t < 90) { t += Time.unscaledDeltaTime; yield return null; } V(quoi, f(), $"{t:F1} s"); }
    static bool Accueil => Ecrans.Actif && Ecrans.Actif.isActiveAndEnabled && !Ecrans.Actif.EnJeu && (Ecrans.Actif.Ouvert || EcranLabo.Ouvert);
    static bool Salle(int n) => SalleReseau.Actif && SalleReseau.Actif.Partie != null && SalleReseau.Actif.Partie.niveau.n == n && !SalleReseau.Actif.EnTrajet;
    static bool Plan(int n) => Accueil && EcranLabo.Ouvert && EcranLabo.Ouvert.partie != null && EcranLabo.Ouvert.partie.niveau.n == n;
    /// Joue le niveau par ses commandes, puis « Terminer le niveau », comme après un vrai travail.
    IEnumerator Finir(int n, bool salle)
    {
        var p = salle ? SalleReseau.Actif.Partie : EcranLabo.Ouvert.partie; if (salle) { SalleReseau.Actif.AllerDevant(); yield return new WaitForSecondsRealtime(1); SalleReseau.Actif.Ouvrir(p.monde.etiquettes.First(x => !p.monde.lointains.ContainsKey(x.Key)).Key); yield return new WaitForSecondsRealtime(.5f); }
        if (SolutionsNiveaux.S.TryGetValue(n, out var sol)) for (int k = 0; k < sol.Length; k++) { if (p.etape > k) continue; sol[k](p.monde); p.Avancer(35); p.Regarder(); for (float w = 0; p.etape <= k && w < 6; w += Time.unscaledDeltaTime) { p.Avancer(Time.unscaledDeltaTime * 10); p.Regarder(); yield return null; } }
        V($"niveau {n} joué", p.Terminee, $"étape {p.etape} sur {p.niveau.etapes.Length}"); yield return new WaitForSecondsRealtime(1); if (salle) { EcranLabo.Ouvert.SendMessage("Fermer"); yield return new WaitForSecondsRealtime(.4f); SalleReseau.Actif.Ouvrir(p.monde.etiquettes.First(x => !p.monde.lointains.ContainsKey(x.Key)).Key); yield return new WaitForSecondsRealtime(.6f); } /* le joueur revient à un poste pour terminer */ if (Clic("Terminer le niveau")) yield return Photo($"{n:00}-bilan");
    }
    IEnumerator Garde() { yield return new WaitForSecondsRealtime(300); V("durée", false, "arrêté après cinq minutes"); j.WriteLine("AVENTURE ECART " + faux); j.Close(); Application.Quit(); }
    IEnumerator Start()
    {
        StartCoroutine(Garde());
        Directory.CreateDirectory(d); j = new StreamWriter(d + "/aventure.txt"); Sauvegarde.Ailleurs = d; Application.logMessageReceived += Erreur; Application.runInBackground = true; Lancement.Vus = true; for (int i = 0; i < 40; i++) Prefs.DeleteKey("niveau_" + i); Prefs.DeleteKey("prologue_fini");
        File.Delete(d + "/partie.json"); yield return Attendre(() => Accueil, "arrivée à l'accueil"); yield return Photo("01-accueil-neuf", 4); V("aventure proposée d'office", Aventure.Prochain?.n == 1 && !Aventure.Commencee);
        Ecrans.Actif.Bilan("Premier brassage", 92, new[] { ("Postes en ligne", "20 sur 20", true), ("Heure de fin", "20 h 10", true) }, new[] { "Une étiquette dit toujours les deux bouts." }); yield return Photo("02-bilan-prologue"); Clic("Revenir à l'accueil"); yield return new WaitForSecondsRealtime(1); yield return Attendre(() => Accueil, "retour à l'accueil"); File.WriteAllText(d + "/partie.json", JsonUtility.ToJson(new Sauvegarde { prenom = "Essai", heure = "17:00", scene = 2 })); Ecrans.Actif.SendMessage("Accueil"); yield return Photo("03-accueil-plein", 1.5f); File.Delete(d + "/partie.json"); Ecrans.Actif.SendMessage("Accueil"); yield return Photo("04-accueil-suite", 1);
        Ecrans.Actif.Bilan("Premier brassage", 92, new[] { ("Postes en ligne", "20 sur 20", true) }, new[] { "Une étiquette dit toujours les deux bouts." }); yield return new WaitForSecondsRealtime(.5f); Visite.Faite = false; Clic("Continuer l'aventure"); yield return Attendre(() => SalleReseau.Actif && SalleReseau.Actif.EnVisite && !SalleReseau.Actif.EnTrajet, "du bilan du prologue à la visite guidée"); yield return Photo("05-visite", 3); SalleReseau.Actif.GetComponent<Visite>().StopAllCoroutines(); Visite.Faite = true; SalleReseau.Actif.FinirVisite(); yield return new WaitForSecondsRealtime(.5f); yield return Photo("05-visite-finie"); Clic("Commencer le niveau 1"); yield return Attendre(() => Salle(1), "de la visite au niveau 1"); yield return Photo("05-niveau-1", 5); yield return Finir(1, true);
        Clic("Niveau 2 : suivant"); yield return Attendre(() => Salle(2), "niveau 2 dans la salle"); yield return Photo("06-niveau-2", 4); SalleReseau.Actif.SendMessage("Quitter"); yield return new WaitForSecondsRealtime(1); yield return Attendre(() => Accueil, "sortie vers l'accueil"); V("pas la liste des niveaux", !EcranLabo.Ouvert); yield return Photo("07-accueil-niveau-2", 1.5f); V("l'aventure reprend au niveau 2", Aventure.Prochain?.n == 2);
        // de la salle au plan, puis du plan à la salle
        for (int i = 2; i <= 15; i++) Prefs.SetInt("niveau_" + i, 1); Ecrans.Actif.SendMessage("Accueil"); yield return new WaitForSecondsRealtime(.6f); Clic("Continuer l'aventure"); yield return Attendre(() => Salle(16), "niveau 16 dans la salle"); yield return Finir(16, true); Clic("Niveau 17 : suivant"); yield return new WaitForSecondsRealtime(1); yield return Attendre(() => Plan(17), "niveau 17 sur le plan"); yield return Photo("08-niveau-17", 1);
        Prefs.SetInt("niveau_17", 1); EcranLabo.Ouvert.Jouer(Programme.Numero(18)); yield return new WaitForSecondsRealtime(.5f); { var l = EcranLabo.Ouvert; l.SendMessage("Bilan"); } yield return new WaitForSecondsRealtime(.6f); Clic("Niveau 19 : suivant"); yield return Attendre(() => Salle(19), "niveau 19, retour dans la salle"); yield return Photo("09-niveau-19", 3);
        for (int i = 0; i < 40; i++) Prefs.DeleteKey("niveau_" + i); Prefs.DeleteKey("prologue_fini"); Prefs.DeleteKey("visite_faite"); Prefs.Save(); j.WriteLine("AVENTURE " + (faux == 0 ? "OK" : "ECART " + faux)); j.Close(); Application.Quit();
    }
}
