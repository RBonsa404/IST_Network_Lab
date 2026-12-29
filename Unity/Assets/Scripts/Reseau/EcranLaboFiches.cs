using System;
using System.Collections;
using System.IO;
using System.Linq;
using Reseau;
using UnityEngine;
using UnityEngine.UI;

/// Deux écrans du laboratoire : l'aide-mémoire (notions et commandes, niveau par niveau) et le parcours du joueur, à garder en image.
public partial class EcranLabo
{
    /// Un niveau se révise dès qu'on peut le jouer.
    static bool Atteint(Niveau n) { if (Libre) return true; var avant = Niveaux.LastOrDefault(x => x.n < n.n); return avant == null || (Medailles(avant.n) & 1) > 0; }

    // ------------------------------------------------------------------ aide-mémoire
    public void AideMemoire(int choisi = 0)
    {
        var p = Page("Aide"); Kit.Cadre("Titre", p, 96, 60, 900, 70).Texte("Aide-mémoire", 52, Kit.Blanc, TextAnchor.MiddleLeft, true); Kit.Cadre("Sous", p, 96, 132, 1300, 36).Texte("Une fiche par niveau atteint : l'essentiel, les mots de l'examen et les commandes.", 24, Kit.Gris); Kit.Bouton(p, 1480, 72, 340, 56, "Retour", Choisir, true);
        var l = Niveaux.ToList(); var n = l.FirstOrDefault(x => x.n == choisi) ?? l.LastOrDefault(Atteint) ?? l[0];
        for (int i = 0; i < l.Count; i++) { var k = l[i]; bool ok = Atteint(k); var b = Kit.Bouton(p, 96, 190 + 29 * i, 520, 28, $"{k.n}.  {(ok ? k.nouveaute : "à découvrir")}", () => AideMemoire(k.n), false, 18); b.coche = k.n == n.n; b.Actif = ok; b.Peindre(); }
        var f = Kit.Cadre("Fiche", p, 660, 190, 1164, 838); f.Fond(new(1, 1, 1, .045f), 16); Kit.Cadre("N", f, 40, 28, 1080, 50).Texte(n.nouveaute, 36, Kit.Blanc, TextAnchor.MiddleLeft, true); Etoiles(f, 40, 88, n.etoiles, 22); Kit.Cadre("O", f, 220, 82, 900, 34).Texte($"Niveau {n.n}, {n.titre}", 20, Kit.Gris); float y = 140;
        void Titre(string t) { Kit.Cadre("T", f, 40, y, 1080, 30).Texte(t, 20, Kit.Or, TextAnchor.MiddleLeft, true); y += 38; }
        if (Lecons.Cours(n.n) is { } co) { Titre("L'essentiel"); float h = Mathf.Ceil(co.Length * 21 * .5f / 1080) * 31 + 6; Kit.Cadre("C", f, 40, y, 1080, h).Texte(co, 21, Kit.Blanc, TextAnchor.UpperLeft); y += h + 18; }
        Titre("Les mots de l'examen"); { var t = string.Join(",  ", n.mots); float h = Mathf.Ceil(t.Length * 21 * .5f / 1080) * 31 + 4; Kit.Cadre("M", f, 40, y, 1080, h).Texte(t, 21, Kit.Blanc, TextAnchor.UpperLeft); y += h + 18; }
        Titre("Les commandes"); int parCol = n.commandes.Length <= 3 ? 3 : Mathf.CeilToInt(n.commandes.Length / 2f); for (int i = 0; i < n.commandes.Length; i++) { var c = Kit.Cadre("Cde", f, 40 + 540 * (i / parCol), y + 42 * (i % parCol), 524, 36); c.Fond(new(0, 0, 0, .28f), 7); Kit.Cadre("T", c, 14, 0, 500, 36).Texte(n.commandes[i], 18, new(.72f, .92f, .80f)).font = Mono; }
        y += 42 * Mathf.Min(parCol, n.commandes.Length) + 18; bool premiere = true; for (int i = 0; i < n.etapes.Length; i++) { if (Lecons.Etape(n.n, i) is not { } le) continue; float h = Mathf.Ceil(le.Length * 18 * .5f / 1044) * 26 + 10; if (y + h + (premiere ? 38 : 0) > 822) break; if (premiere) { Titre("Les explications du Mentor"); premiere = false; } Kit.Cadre("P", f, 40, y + 9, 8, 8).Fond(Kit.Or, 4); Kit.Cadre("E", f, 64, y, 1056, h).Texte(le, 18, Kit.Gris, TextAnchor.UpperLeft); y += h; }
    }

    // ------------------------------------------------------------------ parcours
    static string NomParcours { get { var t = Prefs.GetString("nom_parcours"); return t != "" ? t : Sauvegarde.Lire() is { prenom: { Length: > 0 } q } ? q : ""; } }
    public void Parcours()
    {
        var p = Page("Parcours"); int faits = Niveaux.Count(n => (Medailles(n.n) & 1) > 0), total = Niveaux.Count(), med = Niveaux.Sum(n => Bits(Medailles(n.n))); bool fini = faits == total;
        var outils = Kit.Plein("Outils", p); Kit.Cadre("Titre", outils, 96, 30, 700, 60).Texte("Mon parcours", 42, Kit.Blanc, TextAnchor.MiddleLeft, true); Kit.Bouton(outils, 1480, 34, 340, 56, "Retour", Choisir, true);
        var c = Kit.Cadre("Carte", p, 210, 116, 1500, 844); c.Fond(Kit.Encre, 22); var bord = Kit.Cadre("Filet", c, 0, 0, 1500, 10); bord.Fond(Kit.Or, 5);
        float x = 60; if (Ecrans.Actif is { } e) { foreach (var t in new[] { e.logoClub, e.logoIst, e.logoDedsec }) { if (!t) continue; float h = 84, w = h * t.width / t.height; var f = Kit.Cadre("Logo", c, x, 44, w + 28, h + 20); f.Fond(Kit.Nuit, 12); var im = Kit.Cadre("Im", f, 14, 10, w, h).gameObject.AddComponent<RawImage>(); im.texture = t; im.raycastTarget = false; x += w + 46; } }
        Kit.Cadre("Type", c, 860, 52, 580, 44).Texte(fini ? "Parcours complet" : "Parcours en cours", 34, Kit.Or, TextAnchor.MiddleRight, true); Kit.Cadre("Jeu", c, 860, 98, 580, 34).Texte("IST Network Lab, formation aux réseaux", 21, Kit.Gris, TextAnchor.MiddleRight);
        var nom = Kit.Cadre("Nom", c, 60, 190, 1380, 84); var champ = nom.gameObject.AddComponent<InputField>(); var fi = nom.Fond(new(1, 1, 1, .05f), 12, true); var tx = Kit.Zone("Texte", nom, Vector2.zero, Vector2.one, new(24, 0), new(-24, 0)).Texte("", 46, Kit.Blanc, TextAnchor.MiddleLeft, true); tx.supportRichText = false; var vide = Kit.Zone("Vide", nom, Vector2.zero, Vector2.one, new(24, 0), new(-24, 0)).Texte("Clique ici pour écrire ton nom", 32, new(1, 1, 1, .38f)); champ.textComponent = tx; champ.placeholder = vide; champ.targetGraphic = fi; champ.characterLimit = 36; champ.customCaretColor = true; champ.caretColor = Kit.Or; champ.selectionColor = new(1, .68f, .12f, .35f); champ.onValidateInput += (s, i, k) => char.IsLetter(k) || k is '-' or ' ' or '\'' ? k : '\0'; champ.text = NomParcours; champ.onEndEdit.AddListener(v => { Prefs.SetString("nom_parcours", v.Trim()); Prefs.Save(); });
        void Chiffre(int i, string v, string q) { var k = Kit.Cadre("K", c, 60 + 350 * i, 300, 330, 116); k.Fond(new(1, 1, 1, .045f), 14); Kit.Cadre("V", k, 0, 12, 330, 58).Texte(v, v.Length > 13 ? 28 : 40, Kit.Blanc, TextAnchor.MiddleCenter, true); Kit.Cadre("Q", k, 0, 70, 330, 32).Texte(q, 19, Kit.Gris, TextAnchor.MiddleCenter); }
        int pts = Niveaux.Sum(n => Prefs.GetInt("points_" + n.n, 0)); Chiffre(0, $"{faits} sur {total}", faits > 1 ? "niveaux réussis" : "niveau réussi"); Chiffre(1, $"{med} sur {total * 3}", med > 1 ? "médailles" : "médaille"); Chiffre(2, faits > 0 ? $"{Mathf.RoundToInt(pts / (float)faits)} sur 100" : "0 sur 100", "points en moyenne"); Chiffre(3, DateTime.Now.ToString("d MMMM yyyy", new System.Globalization.CultureInfo("fr-FR")), "à la date du");
        Kit.Cadre("Acquis", c, 60, 440, 900, 32).Texte("Notions travaillées", 22, Kit.Or, TextAnchor.MiddleLeft, true); int j = 0; foreach (var n in Niveaux) { bool ok = (Medailles(n.n) & 1) > 0; float cx = 60 + 462 * (j / 10), cy = 482 + 30 * (j % 10); Kit.Cadre("P", c, cx, cy + 9, 12, 12).Fond(ok ? Vert : new(1, 1, 1, .14f), 6); Kit.Cadre("T", c, cx + 24, cy, 430, 30).Texte(n.nouveaute, 19, ok ? Kit.Blanc : Eteint); j++; }
        Kit.Cadre("Pied", c, 60, 794, 1380, 32).Texte("Bilan de jeu du Club Informatique de l'IST, écrit par le jeu sur ce PC. Ce n'est pas un diplôme.", 17, Kit.Gris);
        Bouton garder = null; garder = Kit.Bouton(outils, 740, 984, 440, 62, "Enregistrer l'image", () => StartCoroutine(Photographier(outils, garder)), true, 26);
    }
    /// L'écran sans les boutons, écrit dans Documents.
    IEnumerator Photographier(RectTransform outils, Bouton b)
    {
        UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null); var g = outils.gameObject.AddComponent<CanvasGroup>(); g.alpha = 0; g.interactable = false; yield return null; yield return new WaitForEndOfFrame(); string dit;
        try { var t = ScreenCapture.CaptureScreenshotAsTexture(); string d = DossierParcours ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "IST Network Lab"); Directory.CreateDirectory(d); string f = Path.Combine(d, $"Parcours {DateTime.Now:yyyy-MM-dd HH-mm}.png"); File.WriteAllBytes(f, t.EncodeToPNG()); Destroy(t); dit = "Écrit dans Documents"; } catch (Exception e) { Debug.LogWarning("Parcours non écrit : " + e.Message); dit = "Impossible d'écrire dans Documents"; }
        if (!g) yield break; Destroy(g); if (b) b.texte.text = dit;
    }
    public static string DossierParcours; // essais : écrire ailleurs que dans les documents du joueur
}
