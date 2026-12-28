using UnityEngine;

/// Voyants du Catalyst 9200L : un seul objet, une petite texture émissive de 64 cases. Couleurs et rythmes d'après le guide d'installation (annexe B).
public class VoyantsSwitch : MonoBehaviour
{
    public enum Rythme { Eteint, Fixe, Clignote, Lent, Alterne } // Lent : 100 ms allumé, 1 900 ms éteint (1 000 Mb/s) ; Alterne : vert et orange
    public const int Sfp = 24, Status = 28, Duplex = 29, Speed = 30, Systeme = 31, Actif = 32, Pile = 33, Console = 34, Balise = 35, BaliseArriere = 36, ConsoleRJ45 = 37, Mgmt = 38, AlimAC = 39, AlimPS = 40;
    public static readonly Color Vert = new(.10f, 1, .22f), Orange = new(1, .42f, .03f), Bleu = new(.10f, .35f, 1);
    public Renderer[] rendus; public float periode = .5f, luminance = 600; // voyants en cd/m² et demi-période du clignotement : hypothèse
    readonly Rythme[] rythme = new Rythme[64]; readonly Color[] teinte = new Color[64]; readonly Color[] cases = new Color[64]; Texture2D tex; MaterialPropertyBlock bloc; bool change = true;

    /// Port de 1 à 24.
    public static int Port(int n) => n - 1;
    public void Regler(int i, Rythme r, Color c) { if (rythme[i] == r && teinte[i] == c) return; rythme[i] = r; teinte[i] = c; change = true; }
    public void Eteindre() { for (int i = 0; i < 64; i++) Regler(i, Rythme.Eteint, Color.black); }
    public Color Lue(int i) => cases[i];
    void Update() => Pas(Time.time);

    public void Pas(float t)
    {
        bool a = Mathf.Repeat(t, 2 * periode) < periode, lent = Mathf.Repeat(t, 2) < .1f;
        for (int i = 0; i < 64; i++)
        {
            var c = rythme[i] switch { Rythme.Fixe => teinte[i], Rythme.Clignote => a ? teinte[i] : Color.black, Rythme.Lent => lent ? teinte[i] : Color.black, Rythme.Alterne => a ? Vert : Orange, _ => Color.black };
            if (c != cases[i]) { cases[i] = c; change = true; }
        }
        if (!change) return; change = false;
        if (!tex) { tex = new Texture2D(64, 1, TextureFormat.RGBAHalf, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave }; bloc = new MaterialPropertyBlock(); }
        tex.SetPixels(cases); tex.Apply(false); bloc.SetTexture("_EmissiveColorMap", tex); bloc.SetVector("_EmissiveColor", Vector4.one * luminance); foreach (var r in rendus) r.SetPropertyBlock(bloc);
    }
    void OnDestroy() { if (tex) { if (Application.isPlaying) Destroy(tex); else DestroyImmediate(tex); } }
}
