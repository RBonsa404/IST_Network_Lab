using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// Passe-fils Linkeo 6 465 20 (fiche 18) et goulotte Mosaic 0 756 03 (fiche 19) : matières, collisions, montage, contrôles et rendus.
public static partial class ImportCordon
{
    static PhysicsMaterial Phy(string n, float d, float s, float r) { AssetDatabase.DeleteAsset(M + n + ".physicMaterial"); var p = new PhysicsMaterial(n) { dynamicFriction = d, staticFriction = s, bounciness = r }; AssetDatabase.CreateAsset(p, M + n + ".physicMaterial"); return p; }
    static Bounds Cadre(GameObject o) { var l = o.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.EndsWith("LOD0")).ToArray(); var q = l[0].bounds; foreach (var r in l) q.Encapsulate(r.bounds); return q; }
    static void Cote(string n, float lu, float voulu, float tol) => V(n, Mathf.Abs(lu * 1000 - voulu) <= tol, $"{lu * 1000:F2} mm pour {voulu}");
    static GameObject Garder(GameObject o) { var p = PrefabUtility.SaveAsPrefabAsset(o, D + "/" + o.name + ".prefab"); Object.DestroyImmediate(o); return p; }
    static void Forcer(int lod) { foreach (var l in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) l.ForceLOD(lod); }
    static void Finir(UnityEngine.SceneManagement.Scene s) { Forcer(-1); EditorSceneManager.SaveScene(s, D + "/Scene-validation.unity"); Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3); }

    public static void PasseFils()
    {
        F = new Fiche { dossier = "12-Passe-fils-Legrand-646520" }; AssetDatabase.Refresh(); var op = Mat("Passefils_opaque", Tex("passefils_couleur", true, true), Tex("passefils_masque", false, true), Tex("grain_detail", false, false)); var phy = Phy("Acier_peint", .35f, .45f, .05f); // hypothèse : frottement usuel
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var g = Assembler("Passe_fils", "Passe_fils", new[] { op, op }, new[] { .30f, .10f, .008f }); g.name = "Passe_fils_646520";
        void Bo(float x0, float x1, float z0, float z1, float y0, float y1) => Boite(g, new Vector3(-(x0 + x1) / 2, (z0 + z1) / 2, -(y0 + y1) / 2), new Vector3(x1 - x0, z1 - z0, y1 - y0), phy);
        Bo(-241.3f, 241.3f, 0, 44, 0, 1); Bo(-216, 216, 0, 1, 1, 12.5f); Bo(-216, 216, 43, 44, 1, 12.5f);
        for (int i = -2; i < 3; i++) { float a = i * 90 - 6, b = a + 12; Bo(a, b, 0, 44, -2.5f, 0); Bo(a, b, 41.5f, 44, -43, 0); Bo(a, b, 0, 2.5f, -50, 0); Bo(a, b, 26.5f, 44, -43, -40.5f); Bo(a, b, 0, 20.8f, -50, -47.5f); Bo(a, b, 20, 24.8f, -52.7f, -49); Bo(a, b, 24, 29, -55.5f, -51.4f); Bo(a, b, 28, 35, -55.5f, -53); }
        var rb = g.AddComponent<Rigidbody>(); rb.mass = .46f; rb.isKinematic = true; var t = Cadre(g).size; Cote("largeur", t.x, 482.6f, .1f); Cote("hauteur", t.y, 44, .1f); Cote("profondeur", t.z, 68, .1f);
        var pre = Garder(g); var p = ((GameObject)PrefabUtility.InstantiatePrefab(pre)).transform; p.position = new Vector3(0, .1f, 0);
        var (cam, sl, vs) = Decor(); AssetDatabase.SaveAssets(); string f = Path.GetFullPath("../Rendus/" + F.dossier + "/unity-"); sl.transform.rotation = Quaternion.Euler(50, 145, 0);
        void Vue(string nom, Vector3 pos, Vector3 vers, float fov, int lod) { Forcer(lod); cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(vers - pos)); cam.fieldOfView = fov; Image(cam, f + nom + ".png"); }
        Vector3 ph = new(.62f, .72f, 1.35f), m0 = new(0, .12f, 0); for (int k = 0; k < 3; k++) Vue("photo" + (k == 0 ? "" : "_lod" + k), ph, m0, 17, k); Vue("bracelet", new Vector3(.36f, .22f, .30f), new Vector3(.18f, .12f, .02f), 18, 0);
        GameObject Inst(string q) => (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Equipements/" + q + ".prefab"));
        var cof = Inst("04-Coffret-Legrand-Linkeo-646202/Coffret_646202"); var mo = cof.GetComponentsInChildren<MeshRenderer>().First(r => r.name == "Montant_G_LOD0").bounds; float Y(int u) => .0458f + (12 - u) * .04445f + .0003f;
        p.position = new Vector3(0, Y(3), mo.max.z + .001f); var pan = Inst("05-Panneau-Legrand-LCS3-033761/Panneau_033761"); pan.transform.position = new Vector3(0, Y(2), mo.max.z); Physics.SyncTransforms();
        float jeu = Cadre(pan).min.y - Cadre(p.gameObject).max.y; V("jeu sous le panneau", jeu > 0 && jeu < .003f, $"{jeu * 1000:F2} mm"); int tou = 0; foreach (var a in p.GetComponentsInChildren<Collider>()) foreach (var b in cof.GetComponentsInChildren<Collider>().Concat(pan.GetComponentsInChildren<Collider>())) if (Physics.ComputePenetration(a, a.transform.position, a.transform.rotation, b, b.transform.position, b.transform.rotation, out _, out float dp) && dp > .0002f) { tou++; if (tou < 6) Debug.Log($"CORDON touche {b.name} {dp * 1000:F2} mm"); }
        V("sans contact dans le coffret", tou == 0, tou + " contacts"); foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None)) if (v.sharedProfile.TryGet<HDShadowSettings>(out var hs) && v.name == "Ombres proches") hs.maxShadowDistance.value = 6;
        sl.transform.rotation = Quaternion.Euler(45, 150, 0); var pf = cof.GetComponent<PorteCoffret>(); pf.Tourner(false); for (float q = 0; q < 4; q += .02f) { pf.Pousser(q < .5f ? 0 : .5f); pf.Pas(.02f); } Vue("coffret", new Vector3(-.55f, .85f, 1.6f), new Vector3(.02f, .42f, .2f), 23, 0); Finir(scene);
    }

    public static void GoulotteMosaic()
    {
        F = new Fiche { dossier = "13-Goulotte-Legrand-Mosaic-075603" }; AssetDatabase.Refresh(); var op = Mat("Goulotte_opaque", Tex("goulotte_couleur", true, true), Tex("goulotte_masque", false, true), null); var phy = Phy("PVC", .3f, .4f, .1f); // hypothèse : frottement usuel
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); GameObject P(string n) => Garder(Assembler(n, n, new[] { op, op }, new[] { .10f, .03f, .003f })); GameObject co = P("Corps"), cv = P("Couvercle"), em = P("Embout"), jo = P("Joint_couvercle"); P("Angle_interieur");
        var h = new GameObject("Goulotte_075603"); var go = h.AddComponent<Goulotte>(); (go.corps, go.couvercle, go.embout, go.joint, go.matiere) = (co, cv, em, jo, phy); go.Monter(); var pre = Garder(h);
        go = ((GameObject)PrefabUtility.InstantiatePrefab(pre)).GetComponent<Goulotte>(); PrefabUtility.UnpackPrefabInstance(go.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); go.longueur = 2.6f; go.emboutDroit = false; go.appareils.Add(new Goulotte.Appareil { x = .6f, haut = true }); go.appareils.Add(new Goulotte.Appareil { x = 1.4f, haut = true }); go.transform.position = new Vector3(0, .9f, 0); go.Monter(); Physics.SyncTransforms();
        var t = Cadre(go.gameObject).size; Cote("hauteur avec embout", t.y, 132.8f, .1f); Cote("profondeur avec joints", t.z, 51.4f, .5f); V("couvercles", go.Coupes(true).Count == 3 && go.Coupes(false).Count == 2, "trois morceaux en haut, deux en bas"); float s = go.Coupes(true).Sum(c => c.b - c.a); V("longueur couverte", Mathf.Abs(s + 2 * .1063f - 2.6f) < 1e-4f, $"{s:F4} m de couvercle et deux prises");
        foreach (var a in go.appareils) { var o = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Equipements/03-Prise-Legrand-Mosaic-076546" })[0]))); var ce = Cadre(o); Debug.Log($"CORDON prise {ce.min * 1000:F1} {ce.max * 1000:F1}"); o.transform.position = go.Place(a) + new Vector3(0, 0, .011f); }
        // angle intérieur au bout : le second mur part vers la salle
        var ai = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(D + "/Angle_interieur.prefab")); Debug.Log($"CORDON angle {Cadre(ai).min * 1000:F1} {Cadre(ai).max * 1000:F1}");
        var (cam, sl, vs) = Decor(); AssetDatabase.SaveAssets(); string f = Path.GetFullPath("../Rendus/" + F.dossier + "/unity-"); sl.transform.rotation = Quaternion.Euler(50, 145, 0);
        var mur = GameObject.CreatePrimitive(PrimitiveType.Cube); mur.name = "Mur"; mur.transform.position = new Vector3(1.3f, .9f, -.05f); mur.transform.localScale = new Vector3(3, 1.8f, .0999f); mur.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Etalonnage/Materiaux/Gris_58.mat"); foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None)) if (v.sharedProfile.TryGet<HDShadowSettings>(out var hs) && v.name == "Ombres proches") hs.maxShadowDistance.value = 6;
        ai.transform.position = new Vector3(3.5f, .9f, 1);
        void Vue(string nom, Vector3 pos, Vector3 vers, float fov, int lod) { Forcer(lod); cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(vers - pos)); cam.fieldOfView = fov; Image(cam, f + nom + ".png"); }
        Vue("longueur", new Vector3(-.5f, 1.35f, 1.9f), new Vector3(1.0f, .88f, 0), 42, 0); Vue("prise", new Vector3(.40f, 1.05f, .55f), new Vector3(.62f, .905f, .03f), 26, 0); Vue("embout", new Vector3(-.25f, 1.08f, .42f), new Vector3(.04f, .9f, .02f), 26, 0); Vue("angle", new Vector3(3.2f, 1.15f, 1.6f), new Vector3(3.42f, .9f, 1), 24, 0); Finir(scene);
    }
}
