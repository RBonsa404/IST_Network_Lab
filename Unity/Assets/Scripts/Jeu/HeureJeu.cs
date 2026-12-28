using UnityEngine;

/// Heure de l'histoire, en minutes depuis minuit. Le prologue commence à 17 h ; les scènes la font avancer.
public static class HeureJeu
{
    public const float Debut = 17 * 60; static float t0, m0 = Debut; public static float Vitesse = 1; // minutes d'histoire par minute réelle
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Lancer() { Vitesse = 1; Regler(Debut); }
    public static float Minutes => m0 + (Time.time - t0) / 60 * Vitesse;
    public static void Regler(float minutes) { m0 = minutes; t0 = Time.time; }
    public static string Texte { get { int m = Mathf.FloorToInt(Minutes); return $"{m / 60 % 24} h {m % 60:00}"; } }
}
