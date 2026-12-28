using UnityEngine;

/// Prise 2P+T. Le repère de l'objet est celui d'une fiche branchée à fond : avant = vers le fond, haut = côté broche de terre.
public class PriseSecteur : MonoBehaviour
{
    public GameObject eclipses; public BandeauPrises bandeau;
    [field: SerializeField] public Transform Fiche { get; private set; }
    public bool SousTension => !bandeau || bandeau.SousTension;

    /// Pose la fiche à fond ; les broches effacent les éclipses. Refusé si la prise est occupée.
    public bool Brancher(Transform fiche)
    {
        if (Fiche) return false; Fiche = fiche; fiche.SetPositionAndRotation(transform.position, transform.rotation); if (eclipses) eclipses.SetActive(false); return true;
    }
    public Transform Debrancher() { var f = Fiche; Fiche = null; if (eclipses) eclipses.SetActive(true); return f; }
}
