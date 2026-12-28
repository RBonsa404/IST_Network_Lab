using System;
using System.Collections.Generic;
using UnityEngine;

/// Branche les deux bouts d'un cordon : guidage dans le port, efforts, ergot qui s'enclenche et qu'il faut presser pour débrancher.
/// La main est un ressort : l'effort vient de l'écart entre la main et la fiche, plafonné à la force d'une main.
[RequireComponent(typeof(CableSouple))]
public class Branchement : MonoBehaviour
{
    [Header("Efforts (N), fiche 11")] public float enclenchement = 15, retenue = 50, glissement = 6, volet = 1; // 15 N et 50 N : hypothèses, sous la norme pour le premier
    [Header("Main")] public float raideurMain = 4000, forceMain = 80, vitesseGuidee = .3f; // N/m, N, m/s
    public bool rj45A = true, rj45B = true; // faux pour un bout DE-9 ou USB
    [Header("Câblage")] public int[] fils = { 1, 2, 3, 4, 5, 6, 7, 8 }; // broche du bout B reliée à chaque broche du bout A
    public float[] coupure = new float[8]; // 0 : fil intact ; sinon place de la coupure depuis le bout A, de 0 à 1
    /// Câblage d'un cordon croisé T568A / T568B : paires 1-2 et 3-6 échangées.
    public static int[] Croise => new[] { 3, 6, 1, 4, 5, 2, 7, 8 };
    /// Bout, port, vrai si enclenché ou faux si sorti, vrai si l'ergot a cédé.
    public event Action<int, PortRJ45, bool, bool> Change; public static event Action<PortRJ45, bool, bool> Tous;

    // Reculs en mm depuis le fond, relevés sur les modèles. L'ergot plie de 0 à 10° entre 5 et 2 mm, puis se relève à 0,35 mm
    const float Jeu = .35f, Entree = 7.93f, Devant = 10.6f, Sortie = 14, Capture = 16; const float AngleMax = 12;
    class Etat { public PortRJ45 port; public float recul, force, angle; public bool tenu, presse, enclenche; public Vector3 pos; public Quaternion rot; public Transform[] ergots; public Quaternion[] repos; }
    readonly Etat[] b = { new(), new() }; CableSouple c; static readonly List<PortRJ45> ports = new();

    public static void Recenser() { ports.Clear(); if (!Application.isPlaying) ports.AddRange(FindObjectsByType<PortRJ45>(FindObjectsSortMode.None)); }
    static List<PortRJ45> Ports => Application.isPlaying ? PortRJ45.Actifs : ports;
    /// Tous les cordons de la scène, tenus à jour : fouiller la scène à chaque image coûtait près de 2 ms.
    public static readonly List<Branchement> Actifs = new();
    public PortRJ45 Port(int e) => b[e].port; public bool Enclenche(int e) => b[e].enclenche; public float Recul(int e) => b[e].recul; public float Force(int e) => b[e].force; public float Angle(int e) => b[e].angle;

    /// Pose voulue par la main, et pouce sur l'ergot ou non.
    public void Tenir(int e, Vector3 pos, Quaternion rot, bool ergot) { var s = b[e]; fixe[e] = false; s.tenu = true; s.pos = pos; s.rot = rot; s.presse = ergot; if (!s.port) Cable.Suivre(e, pos, rot); }
    public void Lacher(int e) { var s = b[e]; s.tenu = s.presse = false; s.force = 0; if (s.port && s.recul >= Entree) Quitter(e); if (!s.port) Cable.Lacher(e); }
    /// Bout posé quelque part et qui n'en bouge plus, jusqu'à ce qu'une main le prenne.
    readonly bool[] fixe = new bool[2]; public void Figer(int e, Vector3 pos, Quaternion rot) { fixe[e] = true; Cable.Ceder(e, false); Cable.Tenir(e, pos, rot); }
    /// Quitte tous les ports d'un coup, sans passer par la main : la scène se remet en place.
    public void Detacher() { for (int e = 0; e < 2; e++) { var s = b[e]; if (s.port) { s.port.Enclenche = false; s.port.Cordon = null; s.port.Lever(0); s.port = null; } s.enclenche = s.tenu = s.presse = false; s.force = 0; } }
    public CableSouple Cable => c ? c : c = GetComponent<CableSouple>();
    Transform Bout(int e) => e == 0 ? Cable.boutA : Cable.boutB;

    [Header("Déjà branché au départ")] public PortRJ45 portA, portB;
    void Start() { if (portA) Restaurer(0, portA); if (portB) Restaurer(1, portB); }
    /// Bout à fond et enclenché, sans passer par la main.
    public void Restaurer(int e, PortRJ45 p) { var s = b[e]; s.port = p; s.recul = 0; s.enclenche = p.Enclenche = true; p.Cordon = this; p.Bout = e; p.Lever(1); }
    void OnEnable() { Actifs.Add(this); Recenser(); } void OnDisable() => Actifs.Remove(this);
    void FixedUpdate() => Pas(Time.fixedDeltaTime);

    /// À appeler juste avant le pas du câble.
    public void Pas(float dt) { Un(0, dt); Un(1, dt); }

    void Un(int e, float dt)
    {
        if (fixe[e]) return; var s = b[e]; if (!s.tenu && Cable.Fige) return; /* rien ne bouge */ if (s.tenu && !s.port && (e == 0 ? rj45A : rj45B)) Chercher(e);
        if (s.port)
        {
            var t = s.port.transform; Vector3 lib = t.InverseTransformPoint(Bout(e).position) * 1000; lib.z = 0;
            if (s.tenu)
            {
                float main = -t.InverseTransformPoint(s.pos).z * 1000, k = raideurMain * .001f, pas = .02f; int n = Mathf.CeilToInt(vitesseGuidee * dt * 1000 / pas); bool droit = lib.magnitude < .15f && Quaternion.Angle(Bout(e).rotation, t.rotation) < 1;
                float mini = droit || s.recul < Devant ? 0 : Devant;
                for (int i = 0; i < n; i++)
                {
                    float f = Mathf.Clamp(k * (s.recul - main), -forceMain, forceMain); s.force = f;
                    if (f > 0) { if (s.recul <= mini || f <= Pousser(s.recul)) break; s.recul = Mathf.Max(mini, s.recul - pas); }
                    else
                    {
                        if (s.enclenche && s.recul >= Jeu - pas && !s.presse) { if (-f < retenue) break; Libere(e, true); }
                        if (-f <= Tirer(s.recul, s.enclenche)) break; s.recul += pas; if (s.enclenche && s.recul > Jeu) { if (s.presse) Libere(e, false); else s.recul = Jeu; }
                    }
                    if (!s.enclenche && !s.presse && f > 0 && s.recul <= Jeu) { s.enclenche = s.port.Enclenche = true; Change?.Invoke(e, s.port, true, false); Tous?.Invoke(s.port, true, false); }
                }
                if (s.recul >= Sortie || s.recul >= Devant && (Lateral(t, s.pos) > 9 || Quaternion.Angle(s.rot, t.rotation) > 40)) Quitter(e);
            }
            if (s.port) { Cable.Tenir(e, t.TransformPoint(0, 0, -s.recul * .001f), t.rotation); s.port.Lever(Mathf.Clamp01((Sortie - s.recul) / (Sortie - Devant - .4f))); }
        }
        Cable.Ceder(e, !s.port); if (s.tenu && !s.port) { Cable.Tenir(e, s.pos, s.rot); s.force = 0; }
        s.angle = Mathf.MoveTowards(s.angle, s.presse ? AngleMax : 0, 200 * dt); if (s.port && !s.enclenche) s.angle = Mathf.Max(s.angle, Plie(s.recul)); Ergot(e, s.angle);
    }

    void Chercher(int e)
    {
        var s = b[e]; foreach (var p in Ports)
        {
            if (!p || p.Cordon) continue; var l = p.transform.InverseTransformPoint(Bout(e).position) * 1000; if (-l.z < Devant - 1 || -l.z > Capture || new Vector2(l.x, l.y).magnitude > 6 || Quaternion.Angle(Bout(e).rotation, p.transform.rotation) > 25) continue;
            if (-p.transform.InverseTransformPoint(s.pos).z * 1000 > Sortie - .5f) continue; s.port = p; p.Cordon = this; p.Bout = e; s.recul = Mathf.Clamp(-l.z, Devant, Sortie - .1f); return;
        }
    }
    static float Lateral(Transform t, Vector3 x) { var l = t.InverseTransformPoint(x) * 1000; return new Vector2(l.x, l.y).magnitude; }
    void Libere(int e, bool force) { var s = b[e]; s.enclenche = s.port.Enclenche = false; Change?.Invoke(e, s.port, false, force); Tous?.Invoke(s.port, false, force); }
    void Quitter(int e) { var s = b[e]; if (s.enclenche) Libere(e, false); s.port.Lever(0); s.port.Cordon = null; s.port = null; }

    float Pousser(float r) => r <= Jeu ? glissement : r > Devant ? 0 : r > Entree ? volet : r > 2 ? Mathf.Lerp(glissement, 2, (r - 2) / (Entree - 2)) : r > .5f ? Mathf.Lerp(enclenchement, glissement, (r - .5f) / 1.5f) : enclenchement;
    float Tirer(float r, bool enc) => enc && r < Jeu ? 1 : r > Entree ? 0 : r > 2 ? 2 : glissement;
    static float Plie(float r) => r <= Jeu ? 0 : r < 2 ? 10 : r < 3 ? Mathf.Lerp(10, 5, r - 2) : r < 5 ? Mathf.Lerp(5, 0, (r - 3) / 2) : 0;

    void Ergot(int e, float a)
    {
        var s = b[e]; if (s.ergots == null) { s.ergots = Array.FindAll(Bout(e).GetComponentsInChildren<Transform>(true), x => x.name.StartsWith("Ergot_")); s.repos = Array.ConvertAll(s.ergots, x => x.localRotation); }
        for (int i = 0; i < s.ergots.Length; i++) s.ergots[i].localRotation = Quaternion.Euler(-a, 0, 0) * s.repos[i];
    }
}
