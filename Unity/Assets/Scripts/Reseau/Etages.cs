using UnityEngine;

/// Un étage vide de monde ne se dessine pas : les meubles d'un étage ne vivent que si le joueur y est, ou s'en approche par l'escalier.
public class Etages : MonoBehaviour
{
    public Transform[] etages; public float hauteur = 3.6f; Camera oeil; int bas = -1, haut = -1;
    void LateUpdate() { if (!oeil || !oeil.isActiveAndEnabled) oeil = Camera.main; if (oeil) Regler(oeil.transform.position.y); }
    public void Regler(float y) { float e = (y - 1.62f) / hauteur; int b = Mathf.Clamp(Mathf.FloorToInt(e + .12f), 0, etages.Length - 1), h = Mathf.Clamp(Mathf.CeilToInt(e - .12f), 0, etages.Length - 1); if (b == bas && h == haut) return; bas = b; haut = h; for (int i = 0; i < etages.Length; i++) etages[i].gameObject.SetActive(i >= Mathf.Min(b, h) && i <= Mathf.Max(b, h)); }
}
