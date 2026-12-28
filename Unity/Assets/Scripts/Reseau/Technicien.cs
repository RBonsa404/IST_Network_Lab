using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Le poste du technicien : un portable sur sa desserte à roulettes, l'adaptateur USB-série et le câble console.
/// Rien ne s'ouvre tant que le câble n'est pas branché aux deux bouts, par le joueur.
/// Repère : origine au sol sous le plateau, l'utilisateur est du côté -Z et regarde vers +Z.
public class Technicien : MonoBehaviour
{
    public Transform portable; public CableSouple console, adaptateur; public Renderer dalle; public Texture attente, pret;
    /// Où sont les choses sur le plateau, en mètres. Le raccord DE-9 est à droite du portable ; la fiche USB attend devant lui ; la fiche RJ45 est pincée au bord arrière.
    static readonly Vector3 Raccord = new(.262f, .9605f, .10f), UsbPosee = new(.165f, .9546f, -.17f), Pince = new(.10f, .9535f, .205f), PortUsb = new(.1799f, .0082f, -.055f); const float Enfonce = .0187f;
    public bool Usb { get; private set; } public bool EnGeste { get; private set; } public Branchement Fil { get; private set; } public Action Change; bool monte;
    Quaternion R(Vector3 av, Vector3 ha) => transform.rotation * Quaternion.LookRotation(av, ha);
    Vector3 P(Vector3 l) => transform.TransformPoint(l);
    Vector3 UsbBranchee => portable.TransformPoint(PortUsb) - portable.right * Enfonce;
    /// La prise où la fiche RJ45 est enclenchée, ou rien.
    public PortRJ45 Prise => Fil && Fil.Port(0) && Fil.Enclenche(0) ? Fil.Port(0) : null;

    /// Pose la desserte derrière une baie, du côté des prises console, et range les câbles.
    public void Installer(Transform baie)
    {
        transform.SetPositionAndRotation(baie.TransformPoint(-.74f, 0, -.95f), baie.rotation); Physics.SyncTransforms(); Ranger();
    }
    public void Ranger()
    {
        StopAllCoroutines(); EnGeste = false; Usb = false; Fil = console.GetComponent<Branchement>(); Fil.Detacher(); console.gameObject.SetActive(true); adaptateur.gameObject.SetActive(true); Vector3 av = Vector3.forward, ha = Vector3.up;
        // adaptateur : raccord DE-9 côté A, fiche USB côté B
        adaptateur.boutA.SetPositionAndRotation(P(Raccord), R(av, ha)); adaptateur.boutB.SetPositionAndRotation(P(UsbPosee), R(-Vector3.right, ha));
        { Vector3 a = Raccord + new Vector3(0, 0, -.0614f), d = UsbPosee + new Vector3(.0536f, 0, 0); Tendre(adaptateur, h => new[] { a, a + new Vector3(0, h * .15f, -.03f), new Vector3(.262f, .955f + h, -.07f), new Vector3(.262f, .955f + h * .15f, -.14f), d + new Vector3(.022f, 0, .004f), d }, 0, .20f); }
        adaptateur.Ceder(0, false); adaptateur.Ceder(1, false); adaptateur.Tenir(0, P(Raccord), R(av, ha)); adaptateur.Tenir(1, P(UsbPosee), R(-Vector3.right, ha));
        // câble console : fiche RJ45 pincée au bord, boucle qui pend derrière la desserte, raccord DE-9
        console.boutA.SetPositionAndRotation(P(Pince), R(-av, ha)); console.boutB.SetPositionAndRotation(P(Raccord), R(-av, ha));
        { Vector3 a = Pince + new Vector3(0, .0033f, .02165f), d = Raccord + new Vector3(0, 0, .0455f); float z = .262f; Tendre(console, h => new[] { a, new Vector3(a.x, a.y, z - .012f), new Vector3(a.x + .002f, a.y - .05f, z + .012f), new Vector3(a.x + .01f, a.y - h * .6f, z + .02f), new Vector3((a.x + d.x) / 2, a.y - h, z + .025f), new Vector3(d.x - .01f, a.y - h * .6f, z + .02f), new Vector3(d.x - .002f, d.y - .05f, z + .012f), new Vector3(d.x, d.y, z - .012f), d }, .1f, .93f); }
        Fil.Figer(0, P(Pince), R(-av, ha)); Fil.Figer(1, P(Raccord), R(-av, ha));
        if (!monte) { monte = true; var e = portable.gameObject.AddComponent<Element>(); e.nom = "Portable du technicien"; e.role = "Il parle aux appareils Cisco par le câble console : 9600 bauds, 8 bits, sans parité."; var u = adaptateur.boutB.gameObject.AddComponent<Element>(); u.nom = "Fiche USB du câble console"; u.role = "Un adaptateur : la série d'un côté, l'USB de l'autre. Les portables n'ont plus de prise série."; u.agir = Basculer; Fil.Change += (_, _, _, _) => Peindre(); }
        Peindre();
    }
    /// Trace une courbe de la longueur exacte du câble en cherchant la hauteur de la boucle.
    void Tendre(CableSouple c, Func<float, Vector3[]> forme, float lo, float hi)
    {
        List<Vector3> l = null; float a = lo, b = hi; for (int i = 0; i < 30; i++) { float h = (a + b) / 2; l = SalleReseau.Courbe(forme(h)); if (SalleReseau.Long(l) < c.longueur) a = h; else b = h; } float ec = SalleReseau.Long(l) - c.longueur; if (Mathf.Abs(ec) > .004f) Debug.Log($"CORDON courbe de {c.name} : {ec * 1000:F0} mm d'écart"); c.Poser(l.Select(P).ToArray(), transform.up, transform.up);
    }
    public void Basculer() { if (!EnGeste) StartCoroutine(Glisser(!Usb)); }
    IEnumerator Glisser(bool vers)
    {
        EnGeste = true; if (!vers) { Usb = false; Peindre(); } Vector3 d = portable.right, pose = P(UsbPosee), fond = UsbBranchee, devant = fond + d * .035f, haut = Vector3.Lerp(pose, devant, .5f) + transform.up * .03f; var q0 = R(-Vector3.right, Vector3.up); var q1 = Quaternion.LookRotation(-d, portable.up);
        for (float t = 0; t < 1; t += Time.deltaTime / .95f) { float s = vers ? t : 1 - t; Vector3 p; if (s < .62f) { float u = Mathf.SmoothStep(0, 1, s / .62f); p = Vector3.Lerp(Vector3.Lerp(pose, haut, u), Vector3.Lerp(haut, devant, u), u); } else p = Vector3.Lerp(devant, fond, Mathf.SmoothStep(0, 1, (s - .62f) / .38f)); adaptateur.Tenir(1, p, Quaternion.Slerp(q0, q1, s / .5f)); yield return null; }
        adaptateur.Tenir(1, vers ? fond : pose, vers ? q1 : q0); Usb = vers; EnGeste = false; Bouton.Son?.Invoke("clic"); Peindre(); Change?.Invoke();
    }
    void Peindre()
    {
        adaptateur.boutB.GetComponent<Element>().geste = Usb ? "Clic : débrancher du portable" : "Clic : brancher au portable"; var b = new MaterialPropertyBlock(); bool on = Usb && Prise; var t = on ? pret : attente; if (t) { b.SetTexture("_EmissiveColorMap", t); b.SetTexture("_BaseColorMap", t); } b.SetVector("_EmissiveColor", Vector4.one * 160); dalle.SetPropertyBlock(b);
    }
}
