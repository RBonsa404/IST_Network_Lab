using System.Collections;
using System.Collections.Generic;
using Reseau;
using UnityEngine;

/// Après un ping, une lueur parcourt les vrais cordons de la salle, dans l'ordre exact calculé par le réseau simulé.
/// Idée tirée des simulateurs de centre de données, où l'on voit les données circuler ; ici rien n'est décoratif : chaque trait est une étape du trajet.
public class FluxDonnees : MonoBehaviour
{
    const float VITESSE = 1.1f, TRAINE = .09f; const int MAXI = 16; // m/s et m : ralenti exprès, une vraie trame traverse un cordon en quelques nanosecondes
    static FluxDonnees actif; public static bool EnCours => actif; public int Passes { get; private set; } public static int Dernier { get; private set; }
    LineRenderer trait; Canvas toile; UnityEngine.UI.Text texte;

    public static void Passer(SalleReseau s, List<Etape> trajet)
    {
        Arreter(); if (!Reglages.A.flux || s == null || trajet == null || trajet.Count == 0) return; var o = new GameObject("Flux_donnees"); o.transform.SetParent(s.transform, false); actif = o.AddComponent<FluxDonnees>(); actif.StartCoroutine(actif.Suivre(s, trajet));
    }
    public static void Arreter() { if (actif) Destroy(actif.gameObject); actif = null; }
    void OnDestroy() { if (trait && trait.sharedMaterial) Destroy(trait.sharedMaterial); if (toile) Destroy(toile.gameObject); if (actif == this) actif = null; }

    IEnumerator Suivre(SalleReseau s, List<Etape> trajet)
    {
        var sh = Shader.Find("Sprites/Default"); if (!sh) { Destroy(gameObject); yield break; }
        trait = gameObject.AddComponent<LineRenderer>(); trait.material = new Material(sh); trait.useWorldSpace = true; trait.numCapVertices = 4; trait.numCornerVertices = 2; trait.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; trait.receiveShadows = false; trait.widthCurve = new AnimationCurve(new Keyframe(0, .002f), new Keyframe(1, .012f)); trait.positionCount = 0;
        toile = Kit.Toile("Flux_texte", 30); var c = Kit.Cadre("Etape", (RectTransform)toile.transform, 510, 96, 900, 60); c.Fond(Kit.Encre, 12); texte = Kit.Cadre("T", c, 20, 4, 860, 52).Texte("", 22, Kit.Blanc, TextAnchor.MiddleCenter);
        yield return new WaitForSeconds(.35f); int n = 0; Dernier = 0;
        foreach (var e in trajet)
        {
            if (e.sortie?.autre == null || n >= MAXI) continue; var a = s.PortDe(e.sortie); var b = s.PortDe(e.sortie.autre); if (!a || !b) continue; var br = a.Cordon; if (!br || b.Cordon != br || !br.TryGetComponent<CableSouple>(out var cable)) continue;
            var l = Chemin(cable, a); if (l.Count < 2) continue; n++; string p = e.trame.proto ?? e.trame.type; Color k = e.perdu ? Kit.Rouge : p.StartsWith("ARP") ? new Color(1, .72f, .2f) : p.StartsWith("DHCP") ? new Color(.75f, .5f, 1) : new Color(.35f, 1, .55f); trait.startColor = new(k.r, k.g, k.b, 0); trait.endColor = k; texte.text = e.texte; texte.color = e.perdu ? Kit.Rouge : Kit.Blanc;
            float L = SalleReseau.Long(l), fin = e.perdu ? L * .5f : L + TRAINE; for (float d = 0; d < fin; d += VITESSE * Time.deltaTime) { if (!cable) break; Tracer(l, Mathf.Max(0, d - TRAINE), Mathf.Min(d, L)); yield return null; } trait.positionCount = 0; Dernier = Passes = n; yield return new WaitForSeconds(.12f);
        }
        var c0 = Cause(trajet); if (c0 != null) { texte.text = c0; texte.color = Kit.Rouge; yield return new WaitForSeconds(Mathf.Clamp(c0.Length * .07f, 3.5f, 7)); } else if (n > 0) yield return new WaitForSeconds(1.2f);
        Destroy(gameObject);
    }
    /// Pourquoi le message n'est pas arrivé : la dernière perte, sauf si une vraie réponse est revenue après elle.
    public static string Cause(List<Etape> l)
    {
        string c = null; bool rep = false; foreach (var e in l) if (e.perdu) c = e.texte; else if (e.texte.Contains(" reçoit : ") && !(e.trame.proto ?? "").StartsWith("ICMP_") || e.trame.proto == "ICMP!" && e.sortie?.autre != null && e.sortie.autre.ap == l[0].ap) { c = null; rep = true; } return c ?? (!rep && l.Exists(e => e.trame.proto == "ICMP?") ? "Aucune réponse : le message est parti, mais il n'a trouvé personne." : null);
    }
    /// La ligne du cordon, du port de départ au port d'arrivée.
    static List<Vector3> Chemin(CableSouple c, PortRJ45 depart) { var l = new List<Vector3>(); if (!c.Points.IsCreated) return l; for (int i = 0; i < c.Points.Length; i++) l.Add(c.Points[i]); if (l.Count > 1 && (l[0] - depart.transform.position).sqrMagnitude > (l[^1] - depart.transform.position).sqrMagnitude) l.Reverse(); return l; }
    void Tracer(List<Vector3> l, float d0, float d1)
    {
        int n = 0; trait.positionCount = l.Count + 2; float s = 0; bool ouvert = false;
        for (int i = 1; i < l.Count; i++) { float q = (l[i] - l[i - 1]).magnitude, f = s + q; if (q > 1e-6f) { if (!ouvert && d0 <= f) { trait.SetPosition(n++, Vector3.Lerp(l[i - 1], l[i], (d0 - s) / q)); ouvert = true; } if (ouvert && d1 <= f) { trait.SetPosition(n++, Vector3.Lerp(l[i - 1], l[i], (d1 - s) / q)); break; } if (ouvert) trait.SetPosition(n++, l[i]); } s = f; }
        trait.positionCount = n;
    }
}
