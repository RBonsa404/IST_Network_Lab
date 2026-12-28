using System;
using UnityEngine;

/// Bandeau à interrupteur lumineux : le voyant blanc de la touche s'allume quand les prises sont alimentées.
public class BandeauPrises : MonoBehaviour
{
    public Transform touche; public Renderer[] rendusTouche; public float angle = 6, duree = .06f, luminance = 150; // voyant en cd/m², débattement et durée : hypothèses
    public bool alimente = true, ferme; public event Action<bool> Change;
    public bool SousTension => alimente && ferme;
    float pos = float.NaN; bool lu; MaterialPropertyBlock bloc;

    public void Basculer() { ferme = !ferme; }
    void Update() => Pas(Time.deltaTime);
    public void Pas(float dt)
    {
        float but = ferme ? 1 : -1; if (float.IsNaN(pos)) pos = but;
        pos = Mathf.MoveTowards(pos, but, 2 * dt / duree); touche.localRotation = Quaternion.Euler(-pos * angle, 0, 0);
        bool t = alimente && (ferme ? pos > .9f : pos > -.9f); if (bloc != null && t == lu) return; // le contact suit la touche
        lu = t; bloc ??= new MaterialPropertyBlock(); bloc.SetVector("_EmissiveColor", t ? new Vector4(.9f, .95f, 1, 1) * luminance : Vector4.zero); foreach (var r in rendusTouche) r.SetPropertyBlock(bloc); Change?.Invoke(t);
    }
}
