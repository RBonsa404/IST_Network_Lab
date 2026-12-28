using System;
using System.Linq;
using UnityEngine;

/// Fluke MicroScanner2 : mesure le cordon réellement branché et dessine l'écran segment par segment, selon le manuel (p. 12 à 27).
public class TesteurCable : MonoBehaviour
{
    public float luminance = 25; // cd/m², écran rétroéclairé : hypothèse
    public enum Touche { Port, Haut, Bas, Mode, Marche }
    public enum Mode { Cable, Tonalite, PoE }
    /// Ce que l'appareil voit au bout de sa prise. fils : broche lointaine de chaque broche, 0 si rien ; ouvert : place de la coupure, 0 si aucune.
    public class Mesure { public bool branche, adaptateur; public float longueur; public int[] fils = new int[8]; public float[] ouvert = new float[8]; public int vitesse, courtA, courtB; public bool blindage; }

    public Texture2D segments; public Renderer[] ecrans; public PortRJ45 port; public Transform[] touches; public float course = .0005f, periode = .4f; // demi-période du clignotement : hypothèse
    public bool Allume { get; private set; } public Mode Fonction { get; private set; } public int Paire { get; private set; } = -1; public Mesure Lue { get; private set; } = new();
    static readonly int[] Colonnes = { 1, 2, 3, 6, 4, 5, 7, 8 }; // ordre des fils à l'écran
    static readonly byte[] Chiffre = { 0x3F, 0x06, 0x5B, 0x4F, 0x66, 0x6D, 0x7D, 0x07, 0x7F, 0x6F };
    const float Extinction = 600; // 10 minutes sans action
    int[][] pixels; byte[] force; Color32[] image; readonly bool[] etat = new bool[256], voulu = new bool[256]; readonly bool[] clignote = new bool[256]; Texture2D tex; MaterialPropertyBlock bloc; bool coaxial; float dernier, prochain; Vector3[] repos;
    static readonly Color32 Fond = new(196, 214, 206, 255), Encre = new(34, 40, 42, 255), FondEteint = new(112, 116, 92, 255);

    public bool Segment(int i) => etat[i];
    void Update() => Pas(Time.time);

    public void Enfoncer(Touche t, bool bas) { repos ??= touches.Select(x => x.localPosition).ToArray(); touches[(int)t].localPosition = repos[(int)t] + (bas ? Vector3.back * course : Vector3.zero); }

    public void Appuyer(Touche t, float maintenant)
    {
        dernier = maintenant; prochain = 0; if (t == Touche.Marche) { Allume = !Allume; Fonction = Mode.Cable; Paire = -1; coaxial = false; return; }
        if (!Allume) return;
        switch (t)
        {
            case Touche.Port: coaxial = !coaxial; Paire = -1; break;
            case Touche.Mode: Fonction = (Mode)(((int)Fonction + 1) % 3); Paire = -1; break;
            case Touche.Haut: if (Fonction == Mode.Cable && Lue.branche) Paire = Paire == 3 ? -1 : Paire + 1; break;
            case Touche.Bas: if (Fonction == Mode.Cable && Lue.branche) Paire = Paire == -1 ? 3 : Paire - 1; break;
        }
    }

    /// Lit le cordon branché sur la prise RJ45.
    public Mesure Mesurer()
    {
        var m = new Mesure(); var b = port ? port.Cordon : null; if (!b || !port.Enclenche) return m;
        int ici = port.Bout; var loin = b.Port(1 - ici); if (loin && !loin.Enclenche) loin = null; m.branche = true; m.longueur = b.GetComponent<CableSouple>().longueur; m.adaptateur = loin && loin.adaptateurDistant; m.vitesse = loin ? loin.vitesse : 0;
        for (int i = 0; i < 8; i++)
        {
            int a = ici == 0 ? i : Array.IndexOf(b.fils, i + 1); if (a < 0) { m.ouvert[i] = .01f; continue; } // a : fil vu du bout A
            float c = b.coupure[a]; if (c > 0) m.ouvert[i] = Mathf.Clamp(ici == 0 ? c : 1 - c, .01f, .99f); else if (m.adaptateur) m.fils[i] = ici == 0 ? b.fils[a] : a + 1;
        }
        return m;
    }

    public void Pas(float t)
    {
        if (Allume && t - dernier > Extinction) Allume = false;
        if (t >= prochain) { prochain = t + .5f; Lue = Allume && !coaxial && Fonction == Mode.Cable ? Mesurer() : new Mesure(); if (!Lue.branche) Paire = -1; }
        Array.Clear(voulu, 0, 256); Array.Clear(clignote, 0, 256); if (Allume) Composer(); bool visible = Mathf.Repeat(t, 2 * periode) < periode; for (int i = 1; i < 256; i++) if (clignote[i] && !visible) voulu[i] = false;
        Dessiner();
    }

    void On(params int[] s) { foreach (int i in s) voulu[i] = true; }
    void Flash(int i) { voulu[i] = clignote[i] = true; }
    void Sept(int debut, int n, bool flash = false) { for (int k = 0; k < 7; k++) if ((Chiffre[n] >> k & 1) != 0) { if (flash) Flash(debut + k); else On(debut + k); } }

    void Composer()
    {
        On(54, coaxial ? 32 : 33); if (Fonction == Mode.Tonalite) { On(2, 9, 47); return; } if (Fonction == Mode.PoE) { On(8, 47); return; }
        Flash(1); var m = Lue; if (!m.branche) return;
        if (m.vitesse > 0) { On(47, 49, 51, 53, 46); int v = m.vitesse; if (v >= 1000) { Sept(60, 1); v -= 1000; Sept(67, 0); Sept(74, 0); Sept(81, 0); } else { Sept(67, v / 100); Sept(74, v / 10 % 10); Sept(81, v % 10); } return; } // place de la vitesse à l'écran : hypothèse
        bool court = m.courtA > 0, seule = Paire >= 0; int p0 = 2 * Paire; float lg = m.longueur;
        if (seule) { On(31); float o = Mathf.Max(m.ouvert[Colonnes[p0] - 1], m.ouvert[Colonnes[p0 + 1] - 1]); if (o > 0) { lg *= o; } }
        Nombre(lg); On(47);
        bool loin = m.adaptateur && !court && (!seule || m.ouvert[Colonnes[p0] - 1] == 0 && m.ouvert[Colonnes[p0 + 1] - 1] == 0); if (court) On(48, 35); else if (loin) { On(49, 50, 36); Sept(38, 1); } else On(49);
        for (int c = 0; c < 8; c++)
        {
            if (seule && c / 2 != Paire) continue; int n = Colonnes[c] - 1, autre = Colonnes[c ^ 1] - 1; float o = m.ouvert[n]; if (o == 0 && !m.adaptateur) o = m.ouvert[autre]; // sans adaptateur, les deux fils de la paire paraissent coupés
            bool pris = court && (Colonnes[c] == m.courtA || Colonnes[c] == m.courtB), faux = m.fils[n] > 0 && m.fils[n] != n + 1; int hauteur = pris ? 2 : o > 0 ? Mathf.Clamp(Mathf.RoundToInt(o * 4), 1, 3) : 4;
            for (int j = 0; j < hauteur; j++) if (pris) Flash(132 + 4 * c + j); else On(132 + 4 * c + j);
            if (faux) Flash(123 + c); else On(123 + c);
            if (loin && m.fils[n] > 0) Sept(60 + 7 * c, m.fils[n], faux);
            if (faux || court || m.adaptateur && o > 0 && m.ouvert[autre] == 0) On(55); // pas d'alerte si les deux fils d'une paire sont coupés (manuel p. 16)
        }
        if (court) { int a = Array.IndexOf(Colonnes, m.courtA), b = Array.IndexOf(Colonnes, m.courtB); for (int c = Mathf.Min(a, b); c < Mathf.Max(a, b); c++) Flash(168 + c); }
        if (m.blindage && !seule) { On(131, 164, 165, 166, 167); if (loin) Sept(116, 0); }
    }

    void Nombre(float x) { int d = Mathf.Min(1999, Mathf.RoundToInt(x * 10)); if (d >= 1000) { On(4); d -= 1000; Sept(10, d / 100); } else if (d >= 100) Sept(10, d / 100); Sept(17, d / 10 % 10); Sept(24, d % 10); On(5, 7); }

    void Dessiner()
    {
        if (pixels == null)
        {
            var src = segments.GetPixels32(); force = new byte[src.Length]; image = new Color32[src.Length]; var n = new int[256]; for (int i = 0; i < src.Length; i++) { force[i] = src[i].a; if (src[i].a > 0) n[src[i].r]++; }
            pixels = n.Select(k => new int[k]).ToArray(); Array.Clear(n, 0, 256); for (int i = 0; i < src.Length; i++) if (src[i].a > 0) { int s = src[i].r; pixels[s][n[s]++] = i; }
            tex = new Texture2D(segments.width, segments.height, TextureFormat.RGBA32, true) { anisoLevel = 8, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave }; bloc = new MaterialPropertyBlock(); fondVu = default;
        }
        var fond = Allume ? Fond : FondEteint; bool change = false; if (!fond.Equals(fondVu)) { fondVu = fond; Array.Fill(image, fond); Array.Clear(etat, 0, 256); change = true; }
        for (int s = 1; s < 256; s++) { if (voulu[s] == etat[s]) continue; etat[s] = voulu[s]; change = true; bool on = etat[s]; foreach (int i in pixels[s]) image[i] = on ? Color32.Lerp(fond, Encre, force[i] / 255f) : fond; }
        if (!change) return; tex.SetPixels32(image); tex.Apply(true); bloc.SetTexture("_BaseColorMap", tex); bloc.SetTexture("_EmissiveColorMap", tex); bloc.SetVector("_EmissiveColor", Vector4.one * (Allume ? luminance : 0)); foreach (var r in ecrans) r.SetPropertyBlock(bloc);
    }
    Color32 fondVu;
    void OnDestroy() { if (tex) { if (Application.isPlaying) Destroy(tex); else DestroyImmediate(tex); } }
}
