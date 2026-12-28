using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Mobilier (fiche 21) : bureau TROTTEN, chaise VIHALS, étagère HYLLIS, bac BITO 863051, tableau blanc. Façade en +Z, origine au sol.
public static partial class ImportCordon
{
    public static void Mobilier()
    {
        F = new Fiche { dossier = "15-Mobilier" }; AssetDatabase.Refresh(); var grain = Tex("grain_detail", false, false); var op = Mat("Mobilier_opaque", Tex("mobilier_couleur", true, true), Tex("mobilier_masque", false, true), grain); Vector3 v(float x, float y, float z) => new(x, y, z);
        var bois = Phy("Melamine", .35f, .45f, .1f); var metal = Phy("Metal_peint", .3f, .4f, .1f); var pp = Phy("Polypropylene", .3f, .35f, .15f); // hypothèses : frottements usuels
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject Fab(string n, float masse, bool fixe, Vector3 cotes, float tol, PhysicsMaterial ph, params (Vector3 c, Vector3 t)[] bo)
        {
            var g = Assembler(n, n, new[] { op, op }, new[] { .12f, .03f, .004f }); var t = Cadre(g).size; Cote(n + ", largeur", t.x, cotes.x, tol); Cote(n + ", hauteur", t.y, cotes.y, tol); Cote(n + ", profondeur", t.z, cotes.z, tol);
            foreach (var (c, d) in bo) Boite(g, c, d, ph); var u = new Bounds(); bool pr = true; Physics.SyncTransforms(); foreach (var c in g.GetComponentsInChildren<Collider>()) { if (pr) u = c.bounds; else u.Encapsulate(c.bounds); pr = false; } var m = Cadre(g);
            V(n + ", collisions dans le modèle", (u.min - m.min).magnitude < .012f && (u.max - m.max).magnitude < .012f, $"{(u.min - m.min) * 1000:F1} et {(u.max - m.max) * 1000:F1} mm"); var rb = g.AddComponent<Rigidbody>(); rb.mass = masse; rb.isKinematic = fixe; return Garder(g);
        }
        // boîtes en mm : X vers la droite d'Unity, façade à z = 0, le meuble s'étend vers -Z ; jambes inclinées approchées par trois tronçons
        var jb = new System.Collections.Generic.List<(Vector3, Vector3)> { (v(0, 740, -350), v(1200, 20, 700)), (v(0, 709.5f, -350), v(1044, 41, 60)) };
        foreach (int s in new[] { -1, 1 }) { jb.Add((v(s * 505, 712, -350), v(34, 36, 580))); foreach (int t in new[] { -1, 1 }) for (int k = 0; k < 3; k++) { float a = k * 230, b = a + 230, y = (a + b) / 2, yc = Mathf.Lerp(297, 62, y / 690); jb.Add((v(s * 505, y, -350 - t * yc), v(25, 230, 46 + (k == 0 ? 0 : 60)))); } }
        var bu = Fab("Bureau", 23.8f, false, v(1200, 750, 700), .5f, bois, jb.ToArray());
        var cb = new System.Collections.Generic.List<(Vector3, Vector3)> { (v(0, 435, -205), v(390, 30, 410)), (v(0, 700, -455), v(430, 178, 30)) };
        foreach (int s in new[] { -1, 1 }) { cb.Add((v(s * 183, 212, -22), v(20, 424, 30))); cb.Add((v(s * 215, 215, -422), v(20, 430, 44))); cb.Add((v(s * 208, 530, -418), v(20, 200, 34))); }
        var ch = Fab("Chaise", 3.48f, false, v(450, 790, 470), .5f, pp, cb.ToArray());
        var eb = new System.Collections.Generic.List<(Vector3, Vector3)>(); for (int k = 0; k < 4; k++) eb.Add((v(0, 100 + 427.5f * k + 8.7f, -135), v(598, 17.4f, 268))); foreach (int s in new[] { -1, 1 }) foreach (float z in new[] { -12.5f, -257.5f }) eb.Add((v(s * 287.5f, 700, z), v(25, 1400, 25)));
        var et = Fab("Etagere", 5.34f, true, v(601.9f, 1400, 271.9f), .5f, metal, eb.ToArray()); // vissée au mur, comme le demande la notice
        var ba = Fab("Bac", 1.21f, false, v(400, 220, 300), .5f, pp, (v(0, 6, -150), v(386, 12, 286)), (v(-196.5f, 85, -150), v(7, 145, 290)), (v(196.5f, 85, -150), v(7, 145, 290)), (v(-196.5f, 202, -150), v(7, 36, 300)), (v(196.5f, 202, -150), v(7, 36, 300)), (v(0, 110, -4.2f), v(400, 220, 8.4f)), (v(0, 110, -295.8f), v(400, 220, 8.4f)));
        var ta = Fab("Tableau", 26.23f, true, v(2000, 1228, 67.4f), .6f, metal, (v(0, 0, -7.5f), v(2000, 1200, 15)), (v(0, -623, 20), v(600, 10, 64)));

        // essai : la chaise, le bureau et le bac lâchés de 2 mm restent en place ; un bac tient sur l'étagère et sur le bureau
        var sol = GameObject.CreatePrimitive(PrimitiveType.Cube); sol.name = "Sol essai"; sol.transform.position = v(0, -.5f, 0); sol.transform.localScale = v(20, 1, 20); Transform Inst(GameObject p, Vector3 ou, float ry = 0) { var o = ((GameObject)PrefabUtility.InstantiatePrefab(p)).transform; o.SetPositionAndRotation(ou, Quaternion.Euler(0, ry, 0)); return o; }
        var objs = new[] { Inst(bu, v(0, .002f, 0)), Inst(ch, v(0, .002f, .55f), 180), Inst(ba, v(-1.35f, .5296f + .0184f, .02f)), Inst(ba, v(.35f, .752f, -.2f)), Inst(ba, v(-1.95f, .002f, .1f), 20) }; Inst(et, v(-1.35f, 0, 0)); Physics.simulationMode = SimulationMode.Script; var p0 = objs.Select(o => o.position).ToArray(); objs[2].position = p0[2] = v(-1.35f, .1f + .4275f + .0174f + .002f, .015f); Physics.SyncTransforms(); for (int i = 0; i < 250; i++) Physics.Simulate(.01f);
        for (int i = 0; i < objs.Length; i++) { float d = (objs[i].position - p0[i]).magnitude * 1000, a = Vector3.Angle(objs[i].up, Vector3.up); V($"stable, {objs[i].name} {i}", d < 4 && a < .5f, $"déplacé de {d:F2} mm, penché de {a:F2}°"); }
        Object.DestroyImmediate(sol); var t0 = Inst(ta, v(.9f, 1.5f, -.72f)); var (cam, sl, vs) = Decor(); AssetDatabase.SaveAssets(); string f = Path.GetFullPath("../Rendus/" + F.dossier + "/unity-"); sl.transform.rotation = Quaternion.Euler(50, 150, 0);
        void Vue(string nom, Vector3 pos, Vector3 vers, float fov, int lod) { Forcer(lod); cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(vers - pos)); cam.fieldOfView = fov; Image(cam, f + nom + ".png"); }
        Vue("ensemble", v(1.6f, 1.75f, 3.6f), v(-.35f, .72f, 0), 38, 0); Vue("ensemble_lod1", v(1.6f, 1.75f, 3.6f), v(-.35f, .72f, 0), 38, 1); Vue("chaise", v(1.0f, 1.05f, 1.5f), v(0, .42f, .35f), 32, 0); Vue("bac", v(-1.3f, .75f, 1.1f), v(-1.9f, .1f, 0), 30, 0); Finir(scene);
    }
}
