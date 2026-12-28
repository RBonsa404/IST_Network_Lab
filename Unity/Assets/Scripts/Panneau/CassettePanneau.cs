using System;
using UnityEngine;

/// Cassette du panneau LCS3 : la languette rouge la libère, elle coulisse vers l'avant et se reverrouille à fond (notice LE09727AD).
public class CassettePanneau : MonoBehaviour
{
    public int premierPort = 1; public float course = .118f, saut = .006f; // course limitée par l'anneau de la tige ; petit bond du ressort : hypothèse
    public bool Verrouillee { get; private set; } = true; public float Sortie { get; private set; } public event Action<bool> Verrou;
    Vector3 fond; bool lu;

    public void Appuyer() { if (!Verrouillee) return; Verrouillee = false; Placer(saut); Verrou?.Invoke(false); }
    /// Déplace la cassette (en mètres, positif vers l'avant). Sans effet tant qu'elle est verrouillée.
    public void Glisser(float d) { if (Verrouillee || d == 0) return; Placer(Mathf.Clamp(Sortie + d, 0, course)); if (Sortie <= 0) { Verrouillee = true; Verrou?.Invoke(true); } }
    void Placer(float s) { if (!lu) { fond = transform.localPosition; lu = true; } Sortie = s; transform.localPosition = fond + Vector3.forward * s; }
}
