using UnityEngine;

/// Port RJ45. Le repère de l'objet est celui de la fiche branchée à fond : avant = vers le fond, haut = côté ergot.
public class PortRJ45 : MonoBehaviour
{
    public Transform volet; public float course = .0122f; // le volet coulisse vers le haut
    public int vitesse; public bool adaptateurDistant; // Mb/s annoncés par un port Ethernet actif ; adaptateur de schéma de câblage du testeur
    public Branchement Cordon { get; internal set; } public int Bout { get; internal set; } public bool Enclenche { get; internal set; }
    public static readonly System.Collections.Generic.List<PortRJ45> Actifs = new(); void OnEnable() => Actifs.Add(this); void OnDisable() => Actifs.Remove(this);
    Vector3 bas; float levee; bool lu;

    /// Levée du volet, de 0 (fermé) à 1 (ouvert).
    public void Lever(float f) { if (!volet) return; if (!lu) { bas = volet.localPosition; lu = true; } if (f == levee) return; levee = f; volet.localPosition = bas + Vector3.up * (course * f); }
    public float Levee => levee;
}
