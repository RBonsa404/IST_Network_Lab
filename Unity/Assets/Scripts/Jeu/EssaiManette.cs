using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.XInput;
using UnityEngine.UI;
using Reseau;

/// Essai automatique de la manette : « -manette dossier ». Une manette simulée joue les menus, écrit le prénom, marche, prend un lot de cordons, tape dans la console. Remet la partie d'avant.
public class EssaiManette : MonoBehaviour
{
    string d; StreamWriter f; int faux; string partie; byte[] avant; Gamepad pad; Main m; Joueur j;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Lancer() { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-manette"); if (i < 0) return; var o = new GameObject("EssaiManette"); DontDestroyOnLoad(o); o.AddComponent<EssaiManette>().d = a[i + 1]; }
    void V(string n, bool ok, string t = "") { if (!ok) faux++; f.WriteLine($"{n} : {t} {(ok ? "OK" : "ECART")}"); f.Flush(); }
    IEnumerator Photo(string n, float attente = .4f) { yield return new WaitForSecondsRealtime(attente); yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes($"{d}/{n}.jpg", t.EncodeToJPG(88)); Destroy(t); }
    IEnumerator Attendre(Func<bool> q, float max, string quoi) { float t = 0; while (!q() && t < max) { t += Time.unscaledDeltaTime; yield return null; } if (quoi != null) V(quoi, t < max, $"{t:F1} s"); }
    void Etat(Vector2 l, Vector2 r, params GamepadButton[] b) { var s = new GamepadState { leftStick = l, rightStick = r }; foreach (var x in b) if (x == GamepadButton.LeftTrigger) s.leftTrigger = 1; else if (x == GamepadButton.RightTrigger) s.rightTrigger = 1; else s = s.WithButton(x); InputSystem.QueueStateEvent(pad, s); }
    IEnumerator Appuyer(GamepadButton b, float duree = .05f) { Etat(default, default, b); yield return new WaitForSecondsRealtime(duree); Etat(default, default); yield return new WaitForSecondsRealtime(.08f); }
    /// Mène le curseur à un bouton avec la croix seule, comme le ferait un joueur, puis valide.
    IEnumerator Aller(string nom)
    {
        var b = FindObjectsByType<Bouton>(FindObjectsSortMode.None).FirstOrDefault(x => x.texte && x.texte.text == nom && x.isActiveAndEnabled); if (!b) { V("bouton « " + nom + " »", false, "introuvable"); yield break; } var r = (RectTransform)b.transform; int k = 0;
        for (; k < 16 && !RectTransformUtility.RectangleContainsScreenPoint(r, Manette.Curseur); k++) { var q = (Vector2)r.TransformPoint(r.rect.center) - Manette.Curseur; bool vert = Mathf.Abs(q.y) > r.rect.height * r.lossyScale.y * .5f; if (k % 5 == 4) vert = !vert; yield return Appuyer(vert ? q.y > 0 ? GamepadButton.DpadUp : GamepadButton.DpadDown : q.x > 0 ? GamepadButton.DpadRight : GamepadButton.DpadLeft); }
        V("atteindre « " + nom + " » à la croix", RectTransformUtility.RectangleContainsScreenPoint(r, Manette.Curseur), k + " appuis"); yield return Appuyer(GamepadButton.South); yield return new WaitForSecondsRealtime(.25f);
    }
    static readonly string[] rangs = { "", "1234567890", "azertyuiop", "qsdfghjklm", "wxcvbn.-/:" }; int kl, kc;
    IEnumerator Ecrire(string s) { foreach (char c in s) { if (c == ' ') { yield return Appuyer(GamepadButton.North); continue; } int l = Array.FindIndex(rangs, x => x.Contains(c)), q = rangs[l].IndexOf(c); while (kl != l) { yield return Appuyer(l > kl ? GamepadButton.DpadDown : GamepadButton.DpadUp); kl += Math.Sign(l - kl); } while (kc != q) { yield return Appuyer(q > kc ? GamepadButton.DpadRight : GamepadButton.DpadLeft); kc += Math.Sign(q - kc); } yield return Appuyer(GamepadButton.South); } }

    IEnumerator Start()
    {
        Directory.CreateDirectory(d); f = new StreamWriter(d + "/manette.txt"); Sauvegarde.Ailleurs = d; partie = Path.Combine(d, "partie.json"); avant = File.Exists(partie) ? File.ReadAllBytes(partie) : null; if (avant != null) File.Delete(partie); Application.runInBackground = true; InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; Application.logMessageReceived += (s, p, t) => { if (t == LogType.Exception) V("erreur", false, s + " " + p.Split('\n').FirstOrDefault()); }; StartCoroutine(Garde());
        pad = InputSystem.AddDevice<DualShockGamepad>(); yield return Attendre(() => Ecrans.Actif && Ecrans.Actif.isActiveAndEnabled, 60, "arrivée à l'accueil"); yield return new WaitForSecondsRealtime(2.5f); yield return Appuyer(GamepadButton.DpadUp); V("manette reconnue", Manette.Active); yield return Photo("01-accueil");
        yield return Console(); yield return Aller("Paramètres"); yield return Aller("Commandes"); yield return Photo("05-commandes"); yield return Appuyer(GamepadButton.East); yield return new WaitForSecondsRealtime(.4f);
        yield return Aller("Nouvelle partie"); yield return new WaitForSecondsRealtime(.5f); var ch = FindFirstObjectByType<InputField>(); if (ch) ch.text = ""; kl = 2; kc = 0; yield return Ecrire("awa"); yield return Photo("06-prenom"); V("prénom écrit", ch && ch.text.ToLower() == "awa", ch ? ch.text : "pas de champ"); yield return Appuyer(GamepadButton.Start); yield return Attendre(() => Ecrans.Actif.EnJeu, 5, "entrée au club"); yield return new WaitForSecondsRealtime(2);
        m = FindFirstObjectByType<Main>(); j = m.GetComponent<Joueur>(); yield return Marcher(); yield return Lots();
        File.Delete(partie); if (avant != null) File.WriteAllBytes(partie, avant); f.WriteLine("MANETTE " + (faux == 0 ? "OK" : "ECART " + faux)); f.Close(); Application.Quit();
    }
    IEnumerator Garde() { yield return new WaitForSecondsRealtime(170); f.WriteLine("MANETTE ECART : trop long"); f.Close(); if (avant != null) File.WriteAllBytes(partie, avant); Application.Quit(2); }

    IEnumerator Console()
    {
        yield return Aller("Le laboratoire"); var l = EcranLabo.Ouvert; V("laboratoire", l); if (!l) yield break; yield return Photo("02-niveaux", .1f); l.Jouer(Programme.Numero(13)); l.OuvrirAppareil("R1"); var c = l.Terminal("R1"); yield return new WaitForSecondsRealtime(.4f); kl = 2; kc = 0; yield return Ecrire("en"); yield return Appuyer(GamepadButton.Start); yield return new WaitForSecondsRealtime(.2f); V("commande envoyée", c.Tout.Contains("en\n"), "enable tapé au clavier de l'écran");
        yield return Ecrire("sh"); yield return Photo("03-console"); int av = c.ligne.Length; yield return Appuyer(GamepadButton.West); V("effacer", c.ligne.Length == av - 1, $"« {c.ligne} »"); yield return Ecrire("ow ip"); yield return Photo("04-propositions"); yield return Appuyer(GamepadButton.East); yield return new WaitForSecondsRealtime(.2f); yield return Photo("04b-clavier-ferme"); l.SendMessage("Fermer"); yield return new WaitForSecondsRealtime(.6f);
    }

    IEnumerator Marcher()
    {
        var o = j.transform; yield return Photo("07-jeu"); float l0 = o.eulerAngles.y; Etat(default, new(1, 0)); yield return new WaitForSecondsRealtime(.5f); Etat(default, default); yield return null; float tourne = Mathf.Abs(Mathf.DeltaAngle(l0, o.eulerAngles.y)); V("regard au stick droit", tourne > 40 && tourne < 130, $"{tourne:F0}° en 0,5 s"); float mieux = 0; for (int k = 0; k < 4 && mieux < .8f; k++) { var p0 = o.position; Etat(new(0, 1), default); yield return new WaitForSecondsRealtime(1.2f); Etat(default, default); mieux = Mathf.Max(mieux, Vector3.Distance(p0, o.position)); Etat(default, new(1, 0)); yield return new WaitForSecondsRealtime(.5f); Etat(default, default); yield return null; } V("marche au stick gauche", mieux > .8f, $"{mieux:F2} m en 1,2 s");
        yield return Appuyer(GamepadButton.East); yield return new WaitForSecondsRealtime(.5f); V("accroupi", j.Accroupi); var a = o.position; yield return Appuyer(GamepadButton.East); yield return new WaitForSecondsRealtime(1); var e = o.position - a; e.y = 0; V("relevé sans glisser", !j.Accroupi && e.magnitude < .01f, $"{e.magnitude * 100:F1} cm"); yield return Appuyer(GamepadButton.DpadLeft); yield return Photo("08-carnet"); V("carnet", m.GetComponent<Affichage>().CarnetOuvert); yield return Appuyer(GamepadButton.DpadLeft);
        yield return Appuyer(GamepadButton.Start); yield return new WaitForSecondsRealtime(.3f); V("pause", Ecrans.Actif.Ouvert && Time.timeScale == 0); yield return Photo("09-pause", .1f); yield return Appuyer(GamepadButton.East); yield return new WaitForSecondsRealtime(.3f); V("reprise", !Ecrans.Actif.Ouvert && Time.timeScale == 1);
    }

    void Voir(Vector3 cible, Vector3 depuis) { j.transform.position = depuis - Vector3.up * 1.62f; j.tete.position = depuis; j.tete.rotation = Quaternion.LookRotation(cible - depuis); }
    IEnumerator Lots()
    {
        var h = m.GetComponent<Prologue>(); var libres = FindObjectsByType<Branchement>(FindObjectsSortMode.None).Where(b => !b.Port(0) && !b.Port(1)).ToArray(); m.GetComponent<CharacterController>().enabled = false; j.bloque = true; h.coffret.Placer(112); Physics.SyncTransforms(); var o = h.bac.center; var ba = h.coffret.transform; Vector3 av = ba.forward; Voir(o, o + av * .3f + Vector3.up * .65f); yield return new WaitForSecondsRealtime(.4f);
        Branchement vise = null; foreach (var b in libres.Where(b => b.rj45B && !b.name.StartsWith("Croise")).OrderByDescending(b => b.GetComponent<CableSouple>().Points[0].y)) { var t = b.GetComponent<CableSouple>().boutA; Voir(t.TransformPoint(0, .003f, -.02f), t.position + av * .2f + Vector3.up * .55f); yield return null; yield return null; if (m.Geste != null && m.Geste.Contains("lot")) { vise = b; break; } } V("lot proposé", vise, m.Geste); yield return Photo("10-lot-propose", .1f); if (!vise) yield break;
        yield return Appuyer(GamepadButton.West); yield return new WaitForSecondsRealtime(1); V("lot de cinq", m.Tenu && m.Porte == 4, $"un en main, {m.Porte} au bras"); var g = m.Tenu; if (!g) yield break; Voir(o + av * 1, o + av * .9f + Vector3.up * .8f); j.tete.rotation = Quaternion.LookRotation(av); yield return Photo("11-lot-en-main", 1.2f); var c = g.GetComponent<CableSouple>(); var main = (Vector3)c.Points[0]; float loin = c.Points.ToArray().Max(p => Vector3.Distance(p, main)); V("cordon entier dans la main", loin < c.longueur * 1.02f && !c.Points.ToArray().Any(p => float.IsNaN(p.x) || p.y < -.3f), $"point le plus loin à {loin:F2} m pour {c.longueur:F2} m");
        // brancher les deux bouts : le suivant doit venir tout seul
        var sw = ba.parent.Find("Switch").GetComponentsInChildren<PortRJ45>().Where(p => !p.Cordon).Take(2).ToArray(); m.pilote = false; for (int k = 0; k < 2; k++) { int e = m.BoutTenu; var p = sw[k].transform.position; Voir(p, p + av * .55f + Vector3.up * .05f); yield return new WaitForSecondsRealtime(.9f); if (k == 0) yield return Photo("12-brancher", .1f); Etat(default, default, GamepadButton.RightTrigger); yield return Attendre(() => g.Enclenche(e), 5, null); V("bout " + (k + 1) + " branché à la gâchette", g.Enclenche(e), m.Vise); Etat(default, default); yield return new WaitForSecondsRealtime(.4f); }
        V("le suivant vient en main", m.Tenu && m.Tenu != g && m.Porte == 3, $"{m.Porte} au bras"); var s2 = m.Tenu; yield return Photo("13-suivant", .3f);
        if (s2) { yield return Appuyer(GamepadButton.West); yield return new WaitForSecondsRealtime(.3f); V("remis au bras, un autre sort", m.Tenu && m.Tenu != s2 && m.Porte == 3, $"{m.Porte} au bras"); }
        // sauvegarder les bras chargés : chaque cordon garde sa place d'avant
        var portes = Main.Bras.Keys.ToArray(); V("sauvegarde", portes.Length == m.Porte && portes.All(x => Sauvegarde.Lever(x, x.GetComponent<Branchement>()).points[0].y > -.2f), "les cordons au bras sont gardés à leur place d'avant"); pad = InputSystem.AddDevice<XInputController>(); Voir(o, o + av * .4f + Vector3.up * .7f); yield return Appuyer(GamepadButton.LeftStick); yield return Photo("14-xbox", .5f);
        Etat(default, default, GamepadButton.LeftShoulder); yield return null;
    }
}
