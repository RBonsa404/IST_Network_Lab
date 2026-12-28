using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// Imprimante HP LaserJet Pro M404dn (fiche 22) : matières, connecteurs, collisions, masse, contrôles et rendus. Façade en +Z, origine au sol.
public static partial class ImportCordon
{
    public static void ImprimanteHP()
    {
        F = new Fiche { dossier = "16-Imprimante-HP-M404dn" }; AssetDatabase.Refresh(); var op = Mat("Imprimante_opaque", Tex("imprimante_couleur", true, true), Tex("imprimante_masque", false, true), Tex("grain_detail", false, false)); Vector3 v(float x, float y, float z) => new(x, y, z);
        var abs = Phy("ABS", .4f, .5f, .1f); var pieds = Phy("Pieds", .6f, .7f, .05f); var image = Tex("ecran_lcd", true, false); // hypothèses : frottements usuels
        var lcd = Mat("Ecran_lcd", null, null, null); lcd.SetColor("_BaseColor", new Color(.10f, .115f, .15f)); lcd.SetFloat("_Smoothness", .8f); lcd.SetTexture("_EmissiveColorMap", image); lcd.SetColor("_EmissiveColor", Color.black); HDMaterial.ValidateMaterial(lcd); lcd.EnableKeyword("_EMISSIVE_COLOR_MAP"); EditorUtility.SetDirty(lcd);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var g = Assembler("Imprimante", "Imprimante", new[] { op, op }, new[] { .2f, .05f, .006f }); var rs = g.GetComponentsInChildren<MeshRenderer>();
        foreach (string n in new[] { "Deco_face", "Deco_panneau", "Deco_arriere" }) { var q = Decalque(n, false); var l = rs.Where(r => r.name.StartsWith(n)).ToArray(); V("décor " + n, l.Length == 3, l.Length + " niveaux"); foreach (var r in l) { r.sharedMaterials = new[] { q }; r.shadowCastingMode = ShadowCastingMode.Off; } }
        var im = g.AddComponent<Imprimante>(); im.contenu = image; im.ecran = rs.Where(r => r.name.StartsWith("Ecran_lcd")).ToArray(); foreach (var r in im.ecran) { r.sharedMaterials = new[] { lcd }; r.shadowCastingMode = ShadowCastingMode.Off; }
        var bt = new GameObject("Bouton").transform; bt.SetParent(g.transform, false); foreach (var r in rs.Where(r => r.name.StartsWith("Bouton_marche"))) r.transform.SetParent(bt, true); im.bouton = bt;
        Transform Repere(string n, float x, float y, float z, Vector3 haut) { var t = new GameObject(n).transform; t.SetParent(g.transform, false); t.localPosition = v(-x, z, -y) * .001f; t.localRotation = Quaternion.LookRotation(Vector3.forward, haut); return t; } // cotes Blender : export/poses.json
        im.reseau = Repere("RJ45", -138.915f, 345.02f, 104, Vector3.right).gameObject.AddComponent<PortRJ45>(); var c14 = Repere("C14", -126, 337, 27.5f, Vector3.left); Repere("USB_A", -144, 334.6f, 146, Vector3.right); Repere("USB_B", -144, 353, 125, Vector3.right);
        // collisions : caisse creusée devant les connecteurs et sous le bac de sortie ; x d'Unity = -x du modèle
        void Bo(float x0, float x1, float y0, float y1, float z0, float z1, PhysicsMaterial m) => Boite(g, v((x0 + x1) / 2, (y0 + y1) / 2, -(z0 + z1) / 2), v(x1 - x0, y1 - y0, z1 - z0), m);
        Bo(-187, 187, 3, 146, 4, 330, abs); Bo(-187, 187, 146, 188, 4, 54, abs); Bo(-190, -113, 146, 196, 1, 356, abs); Bo(114, 190, 146, 196, 1, 356, abs); Bo(-113, 114, 146, 196, 285, 356, abs); Bo(-182, -106, 196, 212, 120, 160, abs); Bo(-187, 109, 3, 146, 330, 353, abs); Bo(159, 187, 3, 146, 330, 353, abs); Bo(109, 159, 43, 96, 330, 353, abs); foreach (int s in new[] { -1, 1 }) foreach (float z in new[] { 32f, 325f }) Bo(s * 160 - 8, s * 160 + 8, 0, 4, z - 8, z + 8, pieds);
        var rb = g.AddComponent<Rigidbody>(); rb.mass = 8.56f; rb.isKinematic = true; var pf = Garder(g); g = (GameObject)PrefabUtility.InstantiatePrefab(pf); im = g.GetComponent<Imprimante>(); Physics.SyncTransforms();
        var t0 = Cadre(g).size; Cote("largeur", t0.x, 381, .2f); Cote("hauteur", t0.y, 216, .2f); Cote("profondeur", t0.z, 357, .5f); V("triangles", true, string.Join(", ", g.GetComponent<LODGroup>().GetLODs().Select(l => l.renderers.Sum(r => r.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3))));
        V("éteinte", !im.Allume && im.reseau.vitesse == 0, "pas de lien réseau"); im.luminance = .53f; im.Allumer(true); V("allumée", im.Allume && im.reseau.vitesse == 1000, "lien à 1 000 Mb/s"); im.Enfoncer(true); V("course du bouton", Mathf.Abs(im.bouton.localPosition.z * 1000 + .6f) < .01f, "0,6 mm"); im.Enfoncer(false);
        // stabilité : lâchée de 2 mm
        var sol = GameObject.CreatePrimitive(PrimitiveType.Cube); sol.transform.position = v(0, -.5f, 0); sol.transform.localScale = v(5, 1, 5); var es = ((GameObject)PrefabUtility.InstantiatePrefab(pf)).transform; es.position = v(1.2f, .002f, 0); es.GetComponent<Rigidbody>().isKinematic = false; Physics.simulationMode = SimulationMode.Script; for (int i = 0; i < 200; i++) Physics.Simulate(.01f); V("stable", Mathf.Abs(es.position.y) < .0015f && Vector3.Angle(es.up, Vector3.up) < .3f, $"hauteur {es.position.y * 1000:F2} mm, penchée de {Vector3.Angle(es.up, Vector3.up):F2}°"); Object.DestroyImmediate(es.gameObject); Object.DestroyImmediate(sol);
        // cordons à fond : C13 et fiche RJ45 ne touchent aucune collision de la caisse
        var c13 = (GameObject)PrefabUtility.InstantiatePrefab(Pre("14-Courant-et-cordons/IEC_C13")); c13.transform.SetPositionAndRotation(g.transform.Find("C14").position, g.transform.Find("C14").rotation); Physics.SyncTransforms(); float pire = 0; foreach (var a in c13.GetComponentsInChildren<Collider>()) foreach (var b in g.GetComponentsInChildren<Collider>()) if (Physics.ComputePenetration(a, a.transform.position, a.transform.rotation, b, b.transform.position, b.transform.rotation, out _, out float q)) pire = Mathf.Max(pire, q); V("C13 à fond, contact", pire < .0005f, $"{pire * 1000:F2} mm");
        var (cam, sl, vs) = Decor(); AssetDatabase.SaveAssets(); string f = Path.GetFullPath("../Rendus/" + F.dossier + "/unity-"); sl.transform.rotation = Quaternion.Euler(50, 155, 0);
        void Vue(string nom, Vector3 pos, Vector3 vers, float fov, int lod) { Forcer(lod); cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(vers - pos)); cam.fieldOfView = fov; Image(cam, f + nom + ".png"); }
        Vue("face", v(0, .37f, .90f), v(0, .10f, -.1f), 29, 0); Vue("face_lod1", v(0, .37f, .90f), v(0, .10f, -.1f), 29, 1); Vue("face_lod2", v(0, .37f, .90f), v(0, .10f, -.1f), 29, 2); Vue("dessus", v(-.42f, .74f, .56f), v(-.0f, .10f, -.15f), 36, 0); Vue("pupitre", v(-.145f, .40f, .10f), v(-.145f, .205f, -.13f), 24, 0); sl.transform.rotation = Quaternion.Euler(45, -25, 0); Vue("dos", v(.62f, .45f, -.95f), v(.02f, .09f, -.2f), 30, 0); Vue("ports", v(.25f, .16f, -.75f), v(.135f, .085f, -.35f), 28, 0); Finir(scene);
    }
}
