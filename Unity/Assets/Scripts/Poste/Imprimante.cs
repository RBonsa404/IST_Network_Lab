using UnityEngine;

/// Imprimante réseau (fiche 22) : écran à deux lignes, port Ethernet gigabit, bouton de marche.
public class Imprimante : MonoBehaviour
{
    public Renderer[] ecran; public Texture contenu; public float luminance = 60; // cd/m² : hypothèse
    public PortRJ45 reseau; public Transform bouton; public bool Allume { get; private set; } MaterialPropertyBlock bloc;

    public void Allumer(bool oui)
    {
        Allume = oui; reseau.vitesse = oui ? 1000 : 0; bloc ??= new MaterialPropertyBlock(); if (contenu) bloc.SetTexture("_EmissiveColorMap", contenu);
        bloc.SetVector("_EmissiveColor", Vector4.one * (oui ? luminance : 0)); foreach (var r in ecran) r.SetPropertyBlock(bloc);
    }
    public void Enfoncer(bool oui) => bouton.localPosition = Vector3.back * (oui ? .0006f : 0);
}
