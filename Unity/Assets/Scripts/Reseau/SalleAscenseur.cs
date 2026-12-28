using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// L'ascenseur reste en service pendant les niveaux : on l'appelle du couloir, on choisit son étage dans la cabine, et l'on revient quand on veut.
public partial class SalleReseau
{
    bool enMouvement; readonly List<UnityEngine.UI.Image> temoins = new(); GameObject appels; public bool AscenseurLibre => !enMouvement && !EnTrajet;
    static int NiveauDe(float y) => Mathf.Clamp(Mathf.RoundToInt((y - .1f) / Cabine.Etg), 0, 2);
    /// Sur le même étage que la baie, tout est comme avant ; ailleurs, le repère ramène à l'ascenseur.
    bool Ailleurs => trajet && NiveauDe(main.transform.position.y) != 1;
    public bool Dedans { get { var p = cabine.transform.InverseTransformPoint(joueur.transform.position); return Mathf.Abs(p.x) < 1 && p.z > -1.05f && p.z < 1.1f && Mathf.Abs(p.y) < 1; } }

    void Desservir()
    {
        enMouvement = false; if (!trajet) return; cabine.Commander(Choisir); if (appels) return; appels = new GameObject("Appels_ascenseur"); temoins.Clear();
        for (int k = 0; k < 3; k++)
        {
            int q = k; var o = new GameObject("Appel_" + k, typeof(BoxCollider)); o.transform.SetParent(appels.transform, false); var c = cabine.transform.position; o.transform.position = new(c.x + .775f, k * Cabine.Etg + 1.075f, 1.38f); o.GetComponent<BoxCollider>().size = new(.10f, .26f, .03f);
            var e = o.AddComponent<Element>(); e.nom = "Bouton d'appel"; e.role = "Fait venir l'ascenseur"; e.geste = "Clic : appeler"; e.agir = () => Appeler(q);
            var t = new GameObject("Bouton", typeof(Canvas)); t.transform.SetParent(o.transform, false); t.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace; var r = (RectTransform)t.transform; r.sizeDelta = new(100, 100); r.localScale = Vector3.one * .0005f; r.localPosition = new(0, 0, .0035f); r.localRotation = Quaternion.identity; Kit.Cadre("Rond", r, 8, 8, 84, 84).Fond(new(.80f, .82f, .84f), 42); temoins.Add(Kit.Cadre("Temoin", r, 26, 26, 48, 48).Fond(new(.30f, .34f, .40f), 24));
        }
    }
    void Temoin(int k, bool oui) { if (k < temoins.Count && temoins[k]) temoins[k].color = oui ? new(1, .62f, .10f) : new(.30f, .34f, .40f); }
    /// Avec un cordon dans les mains, on ne monte pas : il resterait pris dans les portes.
    bool Encombre() { if (!main.Tenu && main.Porte == 0) return false; cabine.Refuser("Pose d'abord tes cordons : les portes les coinceraient"); return true; }

    public void Appeler(int k) { if (enMouvement || EnTrajet) return; if (cabine.Niveau == k) { if (!cabine.Ouverte) StartCoroutine(Servir(k, false)); return; } StartCoroutine(Servir(k, true)); }
    /// La cabine vient à cet étage, ouvre, attend qu'on entre ou qu'on parte, puis referme.
    IEnumerator Servir(int k, bool venir)
    {
        enMouvement = true; Temoin(k, true); if (venir) { int n = Mathf.Abs(k - cabine.Niveau); if (cabine.Ouverte) yield return cabine.Bouger(false); cabine.Caler(k); cabine.Regler(0); cabine.Vivante(false); cabine.Tourner(true); yield return new WaitForSeconds(1.2f + 3.6f * n); cabine.Tourner(false); }
        Afficher(k); cabine.Vivante(true); cabine.Gong(); yield return new WaitForSeconds(.35f); yield return cabine.Bouger(true); Temoin(k, false); enMouvement = false; yield return Guetter();
    }
    void Afficher(int k) { cabine.Etage(k.ToString(), Cabine.Noms[k]); for (int i = 0; i < 3; i++) cabine.Allumer(i, false); }
    /// Portes ouvertes : elles se ferment quand personne n'est plus dans la cabine ni devant elle.
    IEnumerator Guetter()
    {
        for (float t = 0; t < 2;) { yield return null; if (enMouvement) yield break; var p = cabine.transform.InverseTransformPoint(joueur.transform.position); bool pres = Mathf.Abs(p.y) < 1 && Mathf.Abs(p.x) < 1.3f && p.z > -2.1f; t = pres || MentorDevant() ? 0 : t + Time.deltaTime; }
        enMouvement = true; yield return cabine.Bouger(false); cabine.Vivante(false); enMouvement = false;
    }
    bool MentorDevant() { if (!mentor || !mentor.gameObject.activeInHierarchy) return false; var p = cabine.transform.InverseTransformPoint(mentor.transform.position); return Mathf.Abs(p.y) < 1 && Mathf.Abs(p.x) < .9f && p.z > -1.7f; }

    /// Un bouton de la cabine : on y va, avec le même trajet que pour venir.
    public void Choisir(int k)
    {
        if (enMouvement || EnTrajet || !Dedans) return; if (k == cabine.Niveau) { if (!cabine.Ouverte) StartCoroutine(Servir(k, false)); return; } if (Encombre()) return; StartCoroutine(Aller(k));
    }
    IEnumerator Aller(int k)
    {
        enMouvement = true; int de = cabine.Niveau; cabine.Allumer(k, true); if (cabine.Ouverte) yield return cabine.Bouger(false); if (!Dedans) { cabine.Allumer(k, false); enMouvement = false; yield return Servir(de, false); yield break; } // sorti pendant que ça fermait
        EnTrajet = true; var h = trajet.transform.position; h.y = k * Cabine.Etg; trajet.transform.position = h; trajet.gameObject.SetActive(true); trajet.Regler(0); trajet.Vivante(true); Mission(trajet); yield return null; Passer(cabine, trajet); yield return trajet.Voyage(de, k, () => true);
        cabine.Caler(k); cabine.Regler(0); cabine.Vivante(true); Mission(cabine); Afficher(k); Passer(trajet, cabine); yield return Rendre(); yield return new WaitForSeconds(.35f); yield return cabine.Bouger(true); enMouvement = false; yield return Guetter();
    }
    /// D'une cabine à l'autre : mêmes murs, même palier derrière la vitre, même place. Rien ne bouge à l'image.
    void Passer(Cabine a, Cabine z) { var cc = joueur.GetComponent<CharacterController>(); cc.enabled = false; joueur.transform.position = z.transform.TransformPoint(a.transform.InverseTransformPoint(joueur.transform.position)); cc.enabled = true; Physics.SyncTransforms(); }
    IEnumerator Rendre() { EnTrajet = false; yield return null; trajet.gameObject.SetActive(false); }
    Guide.Cible Retour() { var c = cabine.transform.position; if (Dedans) return new(cabine.Touche(1), "Premier étage", .07f); int k = NiveauDe(main.transform.position.y); return cabine.Niveau == k && cabine.Ouverte ? new(c + Vector3.up * 1.2f, "L'ascenseur", .6f) : new(new Vector3(c.x + .775f, k * Cabine.Etg + 1.075f, 1.38f), "Appeler l'ascenseur", .12f); }
}
