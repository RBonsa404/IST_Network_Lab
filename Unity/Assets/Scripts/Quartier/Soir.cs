using System;
using System.Linq;
using UnityEngine;

/// La tombée de la nuit : le soleil suit l'heure de l'histoire, puis les lampes et les fenêtres du quartier s'allument.
public class Soir : MonoBehaviour
{
    [Serializable] public class Feu { public Vector3 p; public float candelas, portee; public Light source; }
    public Light soleil, lune; public Feu[] feux = Array.Empty<Feu>(); public Material vitres, lampes; public static float Hauteur { get; private set; } = 9; public static Vector3 Azimut => new(0, 63, 0); public float tourne; /* degrés : le quartier est tourné dans la scène de la Maison */ public static Soir Actif; float pose = 99; Camera oeil; Feu[] pres = Array.Empty<Feu>(); float prochain; public Feu[] Proches => pres;

    /// Hauteur du soleil en degrés : 9 à 17 h ; à 12° de latitude, fin décembre, il descend de 0,232° par minute (hypothèse : trajet droit).
    public static float A(float minutes) => minutes < 720 ? (minutes - 380) * .232f : 9 - (minutes - 1020) * .232f; // le matin, lever vers 6 h 20
    static readonly float[] hs = { -9, -6, -3, 0, 3, 6, 9 }, evs = { 3.3f, 4.3f, 6.5f, 9, 10.4f, 11.1f, 11.5f };
    /// Exposition de l'œil dehors, du plein jour à la rue éclairée.
    public static float Ev(float h) { if (h >= 9) return 11.5f; for (int i = 0; i < 6; i++) if (h < hs[i + 1]) return Mathf.Lerp(evs[i], evs[i + 1], Mathf.InverseLerp(hs[i], hs[i + 1], h)); return 11.5f; }
    public static bool Nuit => Hauteur < -1.5f; // les lampes publiques s'allument vers 17 h 45
    void OnEnable() { Actif = this; pose = 99; Regler(A(HeureJeu.Debut)); if (Application.isPlaying) Harmattan.Poser(transform); } void OnDisable() { if (Application.isPlaying) Harmattan.Oter(); Allumer(false); if (Actif == this) Actif = null; }
    void Allumer(bool oui) { if (vitres) vitres.SetColor("_EmissiveColor", oui ? new Color(16, 10.5f, 5.5f) : Color.black); if (lampes) lampes.SetColor("_EmissiveColor", oui ? new Color(1500, 1180, 820) : Color.black); }
    public void Regler(float h)
    {
        Hauteur = h; if (Mathf.Abs(h - pose) < .1f) return; pose = h; if (soleil) { soleil.transform.rotation = Quaternion.Euler(h, (HeureJeu.Minutes < 720 ? -1 : 1) * Azimut.y + tourne, 0); soleil.enabled = h > -17; soleil.shadows = h > 0 ? LightShadows.Soft : LightShadows.None; } if (lune) lune.enabled = h < -4; Allumer(Nuit); Harmattan.Suivre(h); prochain = 0;
    }
#if CLUB_LEGER
    const int NOMBRE = 6; const float PORTEE = 90;
#else
    const int NOMBRE = 24; const float PORTEE = 160; // sans ombre pour la plupart : tout le boulevard s'éclaire
#endif
    /// Seules les lampes les plus proches éclairent vraiment ; les autres restent des points lumineux.
    public void Choisir(Vector3 p) { pres = Nuit ? feux.Where(f => (f.p - p).sqrMagnitude < PORTEE * PORTEE).OrderBy(f => (f.p - p).sqrMagnitude - f.portee * f.portee).Take(NOMBRE).ToArray() : Array.Empty<Feu>(); foreach (var f in feux) if (f.source) f.source.enabled = Array.IndexOf(pres, f) >= 0; }
    void LateUpdate() { Regler(A(HeureJeu.Minutes)); if (Time.time < prochain) return; prochain = Time.time + .5f; if (!oeil || !oeil.isActiveAndEnabled) oeil = Camera.main; if (oeil) Choisir(oeil.transform.position); }
}
