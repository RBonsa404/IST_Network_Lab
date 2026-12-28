using UnityEngine;
using UnityEngine.Rendering;
#if !CLUB_LEGER
using UnityEngine.Rendering.HighDefinition;
#endif

/// L'œil s'habitue : dedans, l'exposition des pièces ; dehors, celle du plein jour, avec des ombres plus longues. Passage sur 2 m.
[RequireComponent(typeof(Volume))]
public class Dehors : MonoBehaviour
{
    public Bounds[] pieces; Volume v; Camera oeil;
#if !CLUB_LEGER
    UnityEngine.Rendering.HighDefinition.Exposure ex;
#endif

    public void Regler(Vector3 p) { float d = 99; foreach (var b in pieces) d = Mathf.Min(d, Mathf.Sqrt(b.SqrDistance(p))); if (!v) v = GetComponent<Volume>(); v.weight = Mathf.SmoothStep(0, 1, d / 2);
#if !CLUB_LEGER
        if (Application.isPlaying) { if (!ex) v.profile.TryGet(out ex); if (ex) ex.fixedExposure.value = Soir.Ev(Soir.Hauteur); } // l'œil s'habitue aussi à la nuit
#endif
    }
    void LateUpdate() { if (!oeil || !oeil.isActiveAndEnabled) oeil = Camera.main; if (oeil) Regler(oeil.transform.position); }
}
