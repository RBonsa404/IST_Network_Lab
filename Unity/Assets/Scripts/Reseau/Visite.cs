using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// La visite guidée : le Mentor présente le matériel pièce par pièce, au premier étage, puis pose trois questions.
/// À chaque fois : le repère montre l'objet, on le regarde, il explique.
public class Visite : MonoBehaviour
{
    public static bool Demandee; public static bool Faite { get => Prefs.GetInt("visite_faite", 0) == 1; set { Prefs.SetInt("visite_faite", value ? 1 : 0); Prefs.Save(); } }
    public static bool Possible => SalleReseau.Possible(1);
    public static void Entrer() { Demandee = true; SalleReseau.Entrer(1, false); }
    SalleReseau s; Accompagnateur suite; Transform etage; public string Station { get; private set; } = ""; public bool Attend { get; private set; } public bool Finie { get; private set; } public int Questions { get; private set; } public readonly List<string> Manque = new();
    const float SOL = 3.61f; Guide.Cible? cible;

    public void Lancer(SalleReseau salle) { s = salle; suite = s.Suite; s.vise = () => cible; StartCoroutine(Jouer()); }
    IEnumerable<Transform> Tous(string debut) { foreach (var t in etage.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith(debut, StringComparison.OrdinalIgnoreCase)) yield return t; }
    static Transform Dans(Transform racine, string bout) => racine ? racine.GetComponentsInChildren<Transform>(true).Where(t => t.name.Contains(bout)).OrderByDescending(t => t.position.y).FirstOrDefault() : null;
    /// L'œil s'est-il vraiment posé dessus ? La marge dépend de la taille de l'objet et de la distance.
    bool Regarde(Guide.Cible c, float loin) { var o = s.main.oeil.transform; var v = c.p - o.position; float d = v.magnitude; return d < loin && Vector3.Angle(o.forward, v) < Mathf.Min(24, Mathf.Atan2(c.taille * .55f, d) * Mathf.Rad2Deg + 4); }
    /// Du côté où l'appareil se regarde : derrière une baie, on verrait autre chose que ce que dit le Mentor.
    bool EnFace(Guide.Cible c) { if (c.ici is not { } i) return true; var a = i - c.p; var b = s.main.oeil.transform.position - c.p; a.y = b.y = 0; return Vector3.Dot(a, b) > 0; }
    IEnumerator Montrer(string id, Guide.Cible? c, string but, float loin = 2.6f)
    {
        Station = id; if (c is not { } k) { Manque.Add(id); s.Dit(Paroles.De(id)); yield return Ecouter(); yield break; }
        cible = k; s.Repere.Avance(); s.vue.Fixer(but, "Approche du repère orange et regarde-le"); Attend = true; float t = 0, cache = 0; while (t < .3f) { bool vu = Regarde(k, loin), libre = vu && EnFace(k) && Guide.Degage(s.main.oeil.transform.position, k); t = libre ? t + Time.deltaTime : 0; if (vu && !libre && (cache += Time.deltaTime) > 1.5f) { cache = -1000; s.vue.Fixer(but, "Quelque chose le cache : mets-toi bien en face"); } yield return null; } Attend = false; s.Dit(Paroles.De(id)); yield return Ecouter();
    }
    IEnumerator Ecouter() { s.vue.Fixer("Écouter le Mentor", $"{Touches.Nom(Geste.Suivante)} : passer à la suite"); yield return null; while (s.vue.Parle) { if (s.vue.AttendQui == SalleReseau.Ment && s.mentor) cible = new(s.mentor.tete.position, "Le Mentor", .4f); yield return null; } cible = null; }
    IEnumerator Aller(string piece, Vector3 ou, Vector3 vers, string but)
    {
        Station = piece; if (suite) suite.Mener(ou, vers); s.vue.Fixer(but, "Suis le Mentor : le plan montre le chemin"); s.Repere.Avance(); Attend = true; while (SalleReseau.PieceDe(s.main.transform.position) != piece) { cible = new(vers.y > SOL + .2f ? vers : vers + Vector3.up * 1.2f, but, .5f); yield return null; } Attend = false; cible = null;
    }
    static Guide.Cible? Sur(Transform t, string nom) => Guide.Sur(t, nom);
    static void Ouvrir(Transform baie) { if (baie && baie.GetComponentInChildren<PorteBattante>() is { } p) p.Placer(0, 100); }
    static Vector3 Pres(Transform t, float recul, float cote) => Accompagnateur.Place(t, recul, cote, SOL);
    Transform Baie(string piece, Vector3 pres, Func<Transform, bool> f = null) => Tous("Baie_").Where(t => t.parent.name.IndexOf(piece, StringComparison.OrdinalIgnoreCase) >= 0 && (f == null || f(t))).OrderBy(t => (t.position - pres).sqrMagnitude).FirstOrDefault();

    IEnumerator Jouer()
    {
        yield return null; etage = GameObject.Find("Mobilier").transform.Find("Etage_1"); s.vue.Fixer("Rejoindre le Mentor", "Il t'attend dans le couloir"); while (s.EnTrajet) yield return null;
        var lb = s.LaBaie.racine; var rep = Baie("partiteur", new(1.4f, SOL, 6)); var coeur = Baie("serveurs", new(7.5f, SOL, 4.2f), t => Dans(t, "Routeur_")); var srv = Baie("serveurs", new(9.5f, SOL, 6.4f), t => Dans(t, "Serveur_R250")); foreach (var b in new[] { rep, coeur, srv, lb }) Ouvrir(b);
        foreach (var po in FindObjectsByType<PorteBattante>(FindObjectsSortMode.None)) { var q = po.transform.position; if (!po.verrouillee && po.vantaux.Length is (1 or 2) && Mathf.Abs(q.y - SOL) < 1.2f && q.x > -7.6f && q.x < 7 && !po.GetComponentsInParent<Transform>().Any(t => t.name.StartsWith("Baie_"))) for (int i = 0; i < po.vantaux.Length; i++) po.Placer(i, 96); } // pendant la visite, les salles restent ouvertes
        if (s.tech) s.tech.gameObject.SetActive(false); // sa desserte prend la moitié de l'allée : elle arrive quand le Mentor en parle
        // le couloir
        Station = "ment_v01"; Attend = true; while (SalleReseau.PieceDe(s.main.transform.position) != "Couloir") { cible = s.mentor ? new(s.mentor.tete.position, "Le Mentor", .4f) : null; yield return null; } Attend = false; s.Dit(Paroles.De("ment_v01")); s.Dit(Paroles.De("ment_v02")); yield return Ecouter();
        var bo = GameObject.Find("Bornes"); Transform borne = null; if (bo) foreach (Transform t in bo.transform) if (Mathf.Abs(t.position.y - SOL - 2.5f) < 1.1f && SalleReseau.PieceDe(t.position) == "Couloir" && (!borne || (t.position - s.main.transform.position).sqrMagnitude < (borne.position - s.main.transform.position).sqrMagnitude)) borne = t;
        yield return Montrer("ment_v03", Sur(borne, "La borne Wi-Fi"), "Regarder la borne Wi-Fi, au plafond", 4.5f);
        // le répartiteur
        if (rep) { yield return Aller("Répartiteur", Pres(rep, 1.5f, .9f), rep.position, "Le répartiteur"); yield return Montrer("ment_v04", new Guide.Cible(rep.position + Vector3.up * 1.5f + rep.forward * .5f, "La baie de l'étage", .6f) { ici = Guide.Devant(rep, 1.4f) }, "Regarder la baie de l'étage", 3.2f); } else Manque.Add("répartiteur");
        // le laboratoire
        yield return Aller("Labo réseau B", Pres(lb, 1.6f, 1.2f), lb.position, "Le laboratoire"); s.Dit(Paroles.De("ment_v05")); yield return Ecouter(); yield return Montrer("ment_v06", new Guide.Cible(lb.position + Vector3.up * 1.2f + lb.forward * .5f, "La baie", .7f) { ici = Guide.Devant(lb, 1.4f) }, "Regarder la baie", 3.4f);
        yield return Montrer("ment_v07", Guide.Face(Dans(lb, "Panneau_"), "Panneau de brassage", lb), "Regarder le panneau de brassage"); yield return Montrer("ment_v08", Guide.Face(Dans(lb, "Passe_fils"), "Passe-fils", lb), "Regarder le passe-fils"); yield return Montrer("ment_v09", Guide.Face(Dans(lb, "Switch_"), "Switch", lb), "Regarder le switch"); var ro = Dans(lb, "Routeur_"); yield return Montrer("ment_v10", Guide.Face(ro, "Routeur", lb), "Regarder le routeur"); yield return Montrer("ment_v11", Guide.Face(Dans(ro, "Module_SFP"), "Module", lb, .95f), "Regarder le module, à droite des deux prises du routeur", 2.2f); yield return Montrer("ment_v12", Guide.Face(Dans(lb, "Bandeau_"), "Bandeau de prises", lb), "Regarder le bandeau, tout en bas"); if (s.tech) { s.tech.gameObject.SetActive(true); s.tech.Installer(lb); } yield return Montrer("ment_v13", Sur(s.tech.portable, "Le portable du technicien"), "Passer derrière la baie et regarder le portable", 2.4f);
        // la table de présentation
        var table = GameObject.Find("Table_presentation"); if (table)
        {
            var t = table.transform; yield return Aller("Supervision", Pres(t, 1.0f, 1.15f), t.position, "La table de présentation"); s.Dit(Paroles.De("ment_v14")); yield return Ecouter();
            foreach (var (id, n, nom, but) in new[] { ("ment_v15", "Pare_feu", "Pare-feu", "Regarder le pare-feu"), ("ment_v16", "Telephone", "Téléphone IP", "Regarder le téléphone"), ("ment_v17", "Testeur", "Testeur de câble", "Regarder le testeur"), ("ment_v18", "Cordon", "Cordon réseau", "Regarder le cordon réseau") }) yield return Montrer(id, Sur(t.GetComponentsInChildren<Transform>().FirstOrDefault(x => x != t && x.name.StartsWith(n)), nom), but, 1.9f);
        } else Manque.Add("table");
        // la salle des serveurs
        if (srv && coeur)
        {
            var d = srv.position - coeur.position; d.y = 0; var a = srv.position + srv.forward * .62f + Vector3.right * 1.9f; a.y = SOL; yield return Aller("Serveurs", Accompagnateur.Tient(a) ? a : Pres(srv, .7f, 1.4f), srv.position, "La salle des serveurs"); s.Dit(Paroles.De("ment_v19")); yield return Ecouter();
            yield return Montrer("ment_v20", Guide.Face(Dans(srv, "Serveur_R250"), "Un serveur", srv, 1), "Regarder un serveur"); yield return Montrer("ment_v21", Guide.Face(Dans(srv, "Onduleur_"), "L'onduleur", srv, 1), "Regarder l'onduleur, en bas de la baie"); yield return Montrer("ment_v22", new Guide.Cible(new(13.4f, SOL + 1.2f, 5.3f), "L'allée froide", .9f), "Regarder l'allée, entre les baies", 9); yield return Montrer("ment_v23", new Guide.Cible(new(16.7f, SOL + 1.2f, 5.3f), "Les climatiseurs", 1.4f), "Regarder les climatiseurs, au bout", 8);
            // trois questions
            var c = Pres(coeur, .75f, 1.75f); if (suite) suite.Mener(c, coeur.position); yield return Montrer("ment_v24", new Guide.Cible(coeur.position + Vector3.up * 1.6f + coeur.forward * .5f, "Cette baie", .5f) { ici = Guide.Devant(coeur, 1.2f) }, "Se mettre devant la première baie", 1.9f);
            foreach (var (id, bon) in new[] { ("ment_v25", "Switch_"), ("ment_v26", "Routeur_"), ("ment_v27", "Panneau_") }) yield return Question(id, bon, coeur);
        } else Manque.Add("serveurs");
        s.Dit(Paroles.De("ment_v31")); yield return Ecouter(); Station = "fin"; Faite = true; Finie = true; s.vue.Fixer(null); s.FinirVisite();
    }
    IEnumerator Question(string id, string bon, Transform baie)
    {
        Station = id; s.Dit(Paroles.De(id)); string but = Paroles.De(id).Replace("Montre-moi", "Regarder"); s.vue.Fixer(but, "Garde les yeux dessus deux secondes"); cible = null; var l = Tous("Baie_").Where(x => (x.position - baie.position).sqrMagnitude < 9).SelectMany(x => x.Cast<Transform>().Where(t => t.name.StartsWith("U")).Select(t => (t, c: Guide.Face(t, "", x).Value.p, av: x.forward))).ToArray(); /* l'appareil de la baie d'en face est une bonne réponse aussi */; Transform vu = null; float tenu = 0, debut = Time.time; int faux = 0; bool aide = false; string dernier = null; Attend = true;
        while (true)
        {
            var o = s.main.oeil.transform; Transform m = null; float ma = 6; foreach (var (t, c, av) in l) { var v = c - o.position; if (v.magnitude > 2.4f || Vector3.Dot(v, av) > 0) continue; float el = Mathf.Abs(Mathf.DeltaAngle(Mathf.Asin(v.normalized.y) * Mathf.Rad2Deg, Mathf.Asin(o.forward.y) * Mathf.Rad2Deg)), az = Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg, o.eulerAngles.y)); if (az < 17 && el < ma) { ma = el; m = t; } }
            if (m != vu) { vu = m; tenu = 0; } else if (m && !(s.vue.Parle && tenu > 1)) tenu += Time.deltaTime;
            if (vu && tenu > 1.8f) { if (vu.name.Contains(bon)) break; if (vu.name != dernier && !vu.name.Contains("Passe_fils")) { dernier = vu.name; faux++; s.vue.Oublier(SalleReseau.Ment); s.Dit(Paroles.De("ment_v29")); } tenu = 0; }
            if (!aide && (faux >= 2 || Time.time - debut > 45)) { aide = true; s.Dit(Paroles.De("ment_v30")); cible = Guide.Face(l.First(x => x.t.parent == baie && x.t.name.Contains(bon)).t, "C'est lui", baie); } yield return null;
        }
        Attend = false; Questions++; cible = null; s.vue.Oublier(SalleReseau.Ment); s.Dit(Paroles.De("ment_v28")); yield return Ecouter();
    }
}
