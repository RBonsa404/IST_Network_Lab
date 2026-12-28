using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

/// Le Mentor qui marche avec le joueur : il trouve son chemin sur le plan, pousse les portes, et attend quand on traîne derrière lui.
public class Accompagnateur : MonoBehaviour
{
    public Personnage p; public Transform joueur; public bool attendre = true; public float laisse = 5.5f; // m : au-delà, il s'arrête et attend
    readonly Queue<Vector3> reste = new(); Vector3 face, but; Task<List<Vector3>> calcul; PorteBattante[] portes; bool enRoute; public bool EnRoute => enRoute || p && p.EnMarche; public bool Attend { get; private set; } float depuis;
    public static Accompagnateur Creer(Personnage p, Transform joueur) { var a = p.gameObject.AddComponent<Accompagnateur>(); a.p = p; a.joueur = joueur; return a; }
    /// Va jusqu'à ce point, puis se tourne vers « vers ».
    public void Mener(Vector3 ou, Vector3 vers) { but = ou; face = vers - ou; face.y = 0; if (face.sqrMagnitude < .01f) face = p.transform.forward; reste.Clear(); calcul = null; Attend = false; depuis = 0; enRoute = true; }
    public void Poser(Vector3 ou, Vector3 vers) { enRoute = false; reste.Clear(); calcul = null; var f = vers - ou; f.y = 0; p.Poser(ou, f.sqrMagnitude < .01f ? p.transform.forward : f); }
    public void Rester() { enRoute = false; reste.Clear(); calcul = null; }
    float Loin => Vector3.Distance(Plat(joueur.position), Plat(p.transform.position)); static Vector3 Plat(Vector3 v) { v.y = 0; return v; }

    void Update()
    {
        if (!p || !p.gameObject.activeInHierarchy) return; if (p.EnMarche) { Portes(); Suivre(); } if (!enRoute || p.EnMarche) return;
        if (Vector3.Distance(Plat(p.transform.position), Plat(but)) < .12f && reste.Count == 0) { enRoute = false; Attend = false; return; }
        if (reste.Count == 0)
        {
            if (calcul == null) { if (!Plan.A || Plan.A.Pour(p.transform.position.y) == null) { depuis += Time.deltaTime; if (depuis > 12) { p.Aller(new[] { but }, face); enRoute = false; } return; } calcul = Plan.A.Chemin(p.transform.position, but); return; }
            if (!calcul.IsCompleted) return; var l = calcul.Result; calcul = null; if (l == null) { Debug.Log($"CORDON chemin introuvable vers {but}"); l = new() { p.transform.position, but }; } for (int i = 1; i < l.Count; i++) reste.Enqueue(l[i]); if (l.Count < 2) { enRoute = false; return; }
        }
        var y = p.transform.position.y; p.Aller(reste.Select(q => { q.y = y; return q; }).ToArray(), face); reste.Clear(); Suivre(); // tout le trajet d'un seul élan
    }
    /// On traîne derrière lui : il ralentit et attend, puis repart quand on revient.
    void Suivre() { if (!attendre || !joueur) { p.Retient = Attend = false; return; } bool derriere = Vector3.Distance(Plat(joueur.position), Plat(but)) > Vector3.Distance(Plat(p.transform.position), Plat(but)); Attend = derriere && p.Reste > 1 && Loin > (Attend ? laisse - 1.6f : laisse); p.Retient = Attend; }
    /// Il ouvre devant lui les portes qui ne sont pas fermées à clé.
    void Portes()
    {
        portes ??= FindObjectsByType<PorteBattante>(FindObjectsSortMode.None).Where(x => !x.GetComponentInParent<Accompagnateur>() && x.vantaux.Length > 0 && x.vantaux.Length <= 2).ToArray(); var o = p.transform.position;
        foreach (var d in portes) { if (!d || d.verrouillee || Mathf.Abs(d.transform.position.y - o.y) > 1.2f) continue; for (int i = 0; i < d.vantaux.Length; i++) { var ax = d.vantaux[i].axe; if (Vector3.Distance(Plat(ax.position), Plat(o)) < 1.9f && d.Angle(i) < 88) d.Pousser(i, 26); } }
    }
    /// Une place libre autour d'un appareil, devant lui et un peu de côté, à portée de voix du joueur mais jamais dans ses pieds.
    public static Vector3 Place(Transform devant, float recul, float cote, float sol)
    {
        var av = Vector3.ProjectOnPlane(devant.forward, Vector3.up).normalized; return Place(devant.position, av, recul, cote, sol);
    }
    public static Vector3 Place(Vector3 c, Vector3 av, float recul, float cote, float sol)
    {
        var dr = Vector3.Cross(Vector3.up, av); foreach (var (r, s) in new[] { (recul, cote), (recul, -cote), (recul + .3f, cote), (recul + .3f, -cote), (recul - .25f, cote * 1.3f), (recul - .25f, -cote * 1.3f), (recul + .6f, cote * .6f), (recul + .6f, -cote * .6f), (recul + .2f, 0f) }) { var q = c + av * r + dr * s; q.y = sol; if (Tient(q)) return q; } var z = c + av * recul; z.y = sol; return z;
    }
    public static bool Tient(Vector3 q) => !Physics.CheckCapsule(q + Vector3.up * .35f, q + Vector3.up * 1.5f, .24f, ~(1 << Joueur.Couche), QueryTriggerInteraction.Ignore) && Physics.Raycast(q + Vector3.up * .5f, Vector3.down, .7f, ~0, QueryTriggerInteraction.Ignore);
}
