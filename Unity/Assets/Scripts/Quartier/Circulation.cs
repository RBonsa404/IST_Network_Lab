using System.Collections.Generic;
using UnityEngine;

/// Les véhicules du boulevard. Comptages de Ouagadougou : deux déplacements sur trois à moto parmi les engins à moteur, le reste en voiture et en taxi. On roule à droite.
public class Circulation : MonoBehaviour
{
    public GameObject berline, taxi, quatre, moto; public Material[] peintures, casques, vestes; public Material phare, feu; public int nombre = 26;
    class Engin { public Transform t; public int voie; public float z, v, vise, longueur, cote; public Light l; } readonly List<Engin> tous = new(); static readonly float[] voies = { -47.9f, -51.6f, -60.4f, -64.1f }; const float BOUT = 238, SOL = -.12f; bool nuit, pose; float prochain;
    // vitesses en ville : hypothèses, 36 à 50 km/h
    void Start()
    {
        var h = new System.Random(50); float R(float a, float b) => a + (float)h.NextDouble() * (b - a);
        for (int i = 0; i < nombre; i++) { double d = h.NextDouble(); var m = d < .66 ? moto : d < .72 ? taxi : d < .90 ? berline : quatre; var o = Instantiate(m, transform); bool mo = m == moto; int vo = mo ? h.Next(2) * 3 : h.Next(4); var e = new Engin { t = o.transform, voie = vo, z = -BOUT + 2 * BOUT * (i + R(0, .7f)) / nombre, vise = mo ? R(10, 13.5f) : R(10.5f, 14), longueur = mo ? 2 : 4.8f, cote = mo ? R(.6f, 1.5f) : R(-.2f, .2f) }; e.v = e.vise; tous.Add(e); if (m != taxi) Teindre(o, "carrosserie", peintures[h.Next(peintures.Length)]); if (mo) { Teindre(o, "casque", casques[h.Next(casques.Length)]); Teindre(o, "veste", vestes[h.Next(vestes.Length)]); } }
    }
    static void Teindre(GameObject o, string n, Material m) { foreach (var r in o.GetComponentsInChildren<Renderer>(true)) { var l = r.sharedMaterials; for (int i = 0; i < l.Length; i++) if (l[i] && l[i].name == n) l[i] = m; r.sharedMaterials = l; } }
    void Update()
    {
        if (!pose || nuit != Soir.Nuit) { pose = true; nuit = Soir.Nuit; if (phare) phare.SetColor("_EmissiveColor", nuit ? new Color(2600, 2300, 1800) : Color.black); if (feu) feu.SetColor("_EmissiveColor", nuit ? new Color(180, 6, 4) : Color.black); }
        float dt = Mathf.Min(.1f, Time.deltaTime);
        foreach (var e in tous)
        {
            int s = e.voie < 2 ? 1 : -1; float libre = 99; foreach (var f in tous) if (f != e && f.voie == e.voie && Mathf.Abs(f.cote - e.cote) < 1.1f) { float d = Mathf.Repeat((f.z - e.z) * s, 2 * BOUT); if (d < libre) libre = d - (f.longueur + e.longueur) / 2; }
            float v = Mathf.Min(e.vise, Mathf.Max(0, (libre - 2) / 1.2f)); e.v = Mathf.MoveTowards(e.v, v, (v < e.v ? 5 : 1.6f) * dt); e.z += e.v * s * dt; if (e.z * s > BOUT) e.z -= 2 * BOUT * s;
            float x = voies[e.voie] + e.cote * s + .12f * Mathf.Sin(e.z * .06f + e.vise * 9); e.t.SetLocalPositionAndRotation(new Vector3(x, SOL, e.z), Quaternion.Euler(0, s > 0 ? 0 : 180, 0));
        }
    }
    void OnDisable() { if (phare) phare.SetColor("_EmissiveColor", Color.black); if (feu) feu.SetColor("_EmissiveColor", Color.black); }
}
