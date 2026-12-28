using UnityEngine;

/// Écran du poste : image affichée quand il reçoit un signal, voyant, dalle inclinable de -5 à +23 degrés (fiche 13).
public class EcranPoste : MonoBehaviour
{
    public Renderer[] image; public Transform dalle; public Texture contenu; public float luminance = 250; // cd/m² (fiche 13)
    public bool Signal { get; private set; } public float Inclinaison { get; private set; } MaterialPropertyBlock bloc;

    public void Afficher(bool signal) { Signal = signal; bloc ??= new MaterialPropertyBlock(); if (contenu) bloc.SetTexture("_EmissiveColorMap", contenu); bloc.SetVector("_EmissiveColor", Vector4.one * (signal ? luminance : 0)) /* SetColor convertirait la valeur */; foreach (var r in image) r.SetPropertyBlock(bloc); }
    /// Positif : le haut part vers l'arrière.
    public void Incliner(float degres) { Inclinaison = Mathf.Clamp(degres, -5, 23); dalle.localRotation = Quaternion.Euler(-Inclinaison, 0, 0); }
}
