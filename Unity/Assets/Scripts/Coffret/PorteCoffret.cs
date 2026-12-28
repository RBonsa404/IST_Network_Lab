using System;
using UnityEngine;

/// Porte vitrée du coffret : pivot à 115° au plus, verrou à came quart de tour, clé amovible.
public class PorteCoffret : MonoBehaviour
{
    public Transform porte, came, cle; public float ouvertureMax = 115, inertie = .32f, frottement = .05f, amorti = .25f; // kg·m² (3,3 kg sur 0,54 m) ; frottement et amorti en N·m, hypothèses
    public bool verrouillee = true, clePresente = true; public event Action<bool> Verrou; [NonSerialized] public Func<bool> gene; public bool Coincee { get; private set; } // gene : vrai si quelque chose dépasse du coffret
    public float Angle { get; private set; } public float Came { get; private set; } public bool Fermee => Angle < .5f; public bool Bougee => vitesse != 0;
    float vitesse, couple; Quaternion rp, rc, rk; bool lu;
    void Lire() { if (lu) return; lu = true; rp = porte.localRotation; rc = came.localRotation; rk = cle.localRotation; Came = verrouillee ? 0 : 90; }

    /// Couple de la main sur la porte, en N·m ; positif pour ouvrir. À redonner à chaque pas.
    public void Pousser(float nm) => couple = nm;
    /// Quart de tour de clé : impossible sans clé ou porte ouverte.
    public bool Tourner(bool verrouiller) { if (!clePresente || !Fermee) return false; if (verrouillee != verrouiller) { verrouillee = verrouiller; Verrou?.Invoke(verrouiller); } return true; }
    /// La clé ne sort que verrou en position fermée ou ouverte, jamais au milieu du tour.
    public bool Prendre() { if (!clePresente || Came > 1 && Came < 89) return false; clePresente = false; return true; }

    /// Remet la porte où elle était, serrure ouverte.
    public void Placer(float a) { Lire(); verrouillee = false; Came = 90; Angle = Mathf.Clamp(a, 0, ouvertureMax); vitesse = 0; Pas(0); Poser(); }
    void FixedUpdate() => Pas(Time.fixedDeltaTime);
    public void Pas(float dt)
    {
        Lire(); Came = Mathf.MoveTowards(Came, verrouillee ? 0 : 90, 300 * dt); bool bloque = Fermee && Came < 60; float c = couple; couple = 0;
        if (bloque) { vitesse = 0; Angle = 0; }
        else
        {
            if (vitesse == 0 && Mathf.Abs(c) <= frottement) { Poser(); return; }
            float s = Mathf.Sign(vitesse != 0 ? vitesse : c), v = vitesse + (c - s * frottement - amorti * vitesse) / inertie * dt; if (vitesse != 0 && v * vitesse < 0 && Mathf.Abs(c) <= frottement) v = 0;
            vitesse = v; Angle += vitesse * Mathf.Rad2Deg * dt; if (vitesse > 0) Coincee = false; else if (vitesse < 0 && Angle <= 14 && Angle > 8 && gene != null && gene()) { Angle = 14; vitesse = 0; Coincee = true; } if (Angle <= 0) { Angle = 0; vitesse = 0; } else if (Angle >= ouvertureMax) { Angle = ouvertureMax; vitesse = vitesse > .3f ? -.15f * vitesse : 0; }
        }
        Poser();
    }
    void Poser() { porte.localRotation = rp * Quaternion.Euler(0, Angle, 0); var q = Quaternion.Euler(0, 0, -Came); came.localRotation = rc * q; cle.localRotation = rk * q; if (cle.gameObject.activeSelf != clePresente) cle.gameObject.SetActive(clePresente); }
}
