using UnityEngine;

/// Unité centrale : bouton de marche à course réelle, voyant, écran relié.
public class UniteCentrale : MonoBehaviour
{
    public Transform bouton; public Renderer[] voyant; public PortRJ45 reseau; public EcranPoste ecran; public float course = .0006f, luminance = 400;
    public bool Allume { get; private set; } MaterialPropertyBlock bloc;

    public void Enfoncer(bool oui) => bouton.localPosition = new Vector3(0, 0, oui ? -course : 0);
    public void Appuyer() => Alimenter(!Allume);
    public void Alimenter(bool oui)
    {
        Allume = oui; reseau.vitesse = oui ? 1000 : 0; bloc ??= new MaterialPropertyBlock(); bloc.SetVector("_EmissiveColor", Vector4.one * (oui ? luminance : 0)); foreach (var r in voyant) r.SetPropertyBlock(bloc);
        if (ecran) ecran.Afficher(oui);
    }
}
