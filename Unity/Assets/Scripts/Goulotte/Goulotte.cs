using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Goulotte Mosaic 50 x 130 à deux compartiments : corps à la longueur voulue, couvercles coupés autour des appareils, embouts et joints. Repère : X vers la droite du mur, +Z vers la salle, plan de pose à z = 0, axe à y = 0.
public class Goulotte : MonoBehaviour
{
    public const float Barre = 2, Profondeur = .05f, AxeCompartiment = .0255f; // m ; barres de 2 m
    [System.Serializable] public class Appareil { public float x, largeur = .1063f; public bool haut = true; }
    public GameObject corps, couvercle, embout, joint; public PhysicsMaterial matiere;
    public float longueur = 2; public bool emboutGauche = true, emboutDroit = true; public List<Appareil> appareils = new();

    // Les modèles s'étendent vers -X (droite du mur vue de la salle) : on les pose par leur extrémité.
    GameObject Piece(GameObject m, string nom, float x, float y, float etirement, bool miroir)
    {
        var o = Instantiate(m, transform); o.name = nom; o.transform.localPosition = new Vector3(x, y, Profondeur); o.transform.localScale = new Vector3(etirement, 1, 1); o.transform.localRotation = Quaternion.Euler(0, 0, miroir ? 180 : 0); return o;
    }
    /// Morceaux de couvercle entre les appareils, coupés aussi tous les 2 m.
    public List<(float a, float b)> Coupes(bool haut)
    {
        var l = new List<(float, float)>(); float x = 0;
        void Morceau(float a, float b) { while (b - a > Barre + 1e-4f) { l.Add((a, a + Barre)); a += Barre; } if (b - a > 1e-4f) l.Add((a, b)); }
        foreach (var p in appareils.Where(p => p.haut == haut).OrderBy(p => p.x)) { Morceau(x, p.x - p.largeur / 2); x = p.x + p.largeur / 2; }
        Morceau(x, longueur); return l;
    }
    /// Position où poser un appareil : centre de sa face, à fleur du couvercle.
    public Vector3 Place(Appareil p) => transform.TransformPoint(p.x, p.haut ? AxeCompartiment : -AxeCompartiment, Profondeur);

    public void Monter()
    {
        for (int i = transform.childCount - 1; i >= 0; i--) DestroyImmediate(transform.GetChild(i).gameObject);
        foreach (var c in GetComponents<BoxCollider>()) DestroyImmediate(c);
        for (float x = 0; x < longueur - 1e-4f; x += Barre) { float l = Mathf.Min(Barre, longueur - x); Piece(corps, "Corps", x + l, 0, l, false); }
        foreach (bool haut in new[] { true, false })
        {
            var co = Coupes(haut); float y = haut ? 0 : -.051f; foreach (var (a, b) in co) Piece(couvercle, "Couvercle", b, y, b - a, false);
            for (int i = 1; i < co.Count; i++) if (co[i].a - co[i - 1].b < 1e-3f) Piece(joint, "Joint", co[i].a, y, 1, false);
        }
        if (emboutGauche) Piece(embout, "Embout", 0, 0, 1, true); if (emboutDroit) Piece(embout, "Embout", longueur, 0, 1, false);
        void Bo(float x0, float x1, float y0, float y1, float z0, float z1) { var c = gameObject.AddComponent<BoxCollider>(); c.center = new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2); c.size = new Vector3(x1 - x0, y1 - y0, z1 - z0); c.sharedMaterial = matiere; }
        Bo(0, longueur, -.065f, .065f, 0, .0018f); foreach (int s in new[] { 1, -1 }) { Bo(0, longueur, s > 0 ? .0632f : -.065f, s > 0 ? .065f : -.0632f, 0, .035f); Bo(0, longueur, s > 0 ? .048f : -.065f, s > 0 ? .065f : -.048f, .035f, .05f); }
        Bo(0, longueur, -.003f, .003f, 0, .05f); foreach (bool haut in new[] { true, false }) foreach (var (a, b) in Coupes(haut)) Bo(a, b, haut ? .003f : -.048f, haut ? .048f : -.003f, .045f, .05f);
    }
}
