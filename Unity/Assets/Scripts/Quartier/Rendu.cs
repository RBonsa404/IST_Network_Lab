using UnityEngine;

/// Un seul jeu, deux rendus : le complet (HDRP) pour les machines puissantes, le léger (URP, symbole CLUB_LEGER) pour les petites. Le reste du jeu ne connaît que cette classe.
public abstract class Rendu : MonoBehaviour
{
    public static readonly string[] Noms = { "Bas", "Moyen", "Élevé", "Ultra" };
#if CLUB_LEGER
    public const bool Complet = false;
#else
    public const bool Complet = true;
#endif
    public static Rendu Actif { get; protected set; }
    /// La version est un choix du joueur ; les niveaux de qualité existent dans les deux.
    public static bool VeutComplet(Reglages r) => r.rendu < 0 ? Complet : r.rendu == 1;
    public abstract void Appliquer(Reglages r);
    protected virtual void OnEnable() { Actif = this; Reglages.Change += Rafraichir; } protected virtual void OnDisable() { Reglages.Change -= Rafraichir; if (Actif == this) Actif = null; }
    void Rafraichir() => Appliquer(Reglages.A);
    protected static void Commun(Reglages r)
    {
        QualitySettings.globalTextureMipmapLimit = 2 - Mathf.Clamp(r.textures, 0, 2); QualitySettings.anisotropicFiltering = r.textures == 0 ? AnisotropicFiltering.Disable : AnisotropicFiltering.Enable; QualitySettings.lodBias = new[] { .8f, 1, 1.6f, 2.5f }[Mathf.Clamp(r.details, 0, 3)]; QualitySettings.skinWeights = r.personnages == 0 ? SkinWeights.TwoBones : SkinWeights.FourBones;
        double hz = Screen.currentResolution.refreshRateRatio.value; if (hz < 20) hz = 60; int pas = r.ips > 0 ? Mathf.RoundToInt((float)hz / r.ips) : 1; bool juste = r.ips <= 0 || r.ips > hz - 2 || pas is >= 1 and <= 4 && Mathf.Abs((float)hz / pas - r.ips) < 3.5f; if (r.ips > hz - 2) pas = 1; // la limite suit l'écran quand elle en est une fraction : plus régulier
        QualitySettings.vSyncCount = r.synchro && juste ? pas : 0; Application.targetFrameRate = r.synchro && juste || r.ips <= 0 ? -1 : r.ips; foreach (var c in Camera.allCameras) if (c.CompareTag("MainCamera")) c.fieldOfView = r.champ;
    }
}
