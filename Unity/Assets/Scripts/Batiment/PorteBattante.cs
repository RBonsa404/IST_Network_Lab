using UnityEngine;

/// Porte à un ou deux vantaux : on pousse, elle tourne sur ses paumelles et s'arrête par frottement. Angle 0 = fermée.
public class PorteBattante : MonoBehaviour
{
    [System.Serializable] public class Vantail { public Transform axe; public int sens = 1; [System.NonSerialized] public float angle, vitesse, couple; }
    public Vantail[] vantaux = { }; public float ouvertureMax = 100, inertie = 5.5f, frottement = 1.2f, amorti = 3; public bool verrouillee; // kg·m² (24 kg sur 0,83 m), N·m, N·m·s : hypothèses
    public float Angle(int i) => vantaux[i].angle; public bool Fermee(int i) => vantaux[i].angle < .5f; public bool Bougee { get; private set; }
    public void Pousser(int i, float nm) => vantaux[i].couple = nm;
    public void Placer(int i, float degres) { var v = vantaux[i]; v.angle = Mathf.Clamp(degres, 0, ouvertureMax); v.vitesse = 0; v.axe.localRotation = Quaternion.Euler(0, v.sens * v.angle, 0); }
    public void Pas(float dt)
    {
        Bougee = false; foreach (var v in vantaux)
        {
            if (verrouillee && v.angle < .5f) { v.couple = v.vitesse = 0; continue; }
            float w = v.vitesse + (v.couple - amorti * v.vitesse) / inertie * dt, f = frottement / inertie * dt; w = Mathf.Abs(w) <= f ? 0 : w - Mathf.Sign(w) * f; v.angle += w * Mathf.Rad2Deg * dt; // le frottement arrête sans repartir en arrière
            if (v.angle <= 0) { v.angle = 0; w = Mathf.Max(w, 0); } if (v.angle >= ouvertureMax) { v.angle = ouvertureMax; w = Mathf.Min(w, 0); }
            v.vitesse = w; v.couple = 0; if (w != 0) Bougee = true; v.axe.localRotation = Quaternion.Euler(0, v.sens * v.angle, 0);
        }
    }
    void FixedUpdate() => Pas(Time.fixedDeltaTime);
}
