#if !CLUB_LEGER
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

public static partial class ImportCordon
{
    /// sol : moquette, parquet ou carrelage gardé ; chaise : teinte des coques ; plafond : îlots de feutre ; objets : ce qui cherche sa place le long des murs, dans l'ordre.
    static readonly (string cle, string sol, string teinte, string chaise, string ilot, string[] objets)[] AMBIANCES = {
        ("hall", "parquet", "#FFFFFF", "#E0E4E8", "#1B4F82", new[] { "salon", "bac_haut", "pachira", "plante2" }),
        ("cafeteria", "", "", "#D9713C", "#D9713C", new[] { "bac_haut", "plante1", "bac_bas", "pachira" }),
        ("polyvalente", "parquet", "#F4EDE2", "#2F6FA8", "#6FA3D0", new[] { "pachira", "plante1", "plante2" }),
        ("atelier", "", "", "#E08A2C", "#E08A2C", new[] { "plante1" }),
        ("securite", "moquette", "#8A9299", "#35597A", "", new[] { "plante2" }),
        ("club", "moquette", "#959C97", "#2E8068", "#2E8068", new[] { "salon", "pachira", "plante1" }),
        ("reunion", "moquette", "#A69A90", "#B8603A", "#C9805C", new[] { "bac_bas", "pachira", "plante1" }),
        ("labo_a", "moquette", "#8D969E", "#2F78B4", "", new[] { "plante1", "bac_bas" }),
        ("labo_b", "moquette", "#96949E", "#6A54B8", "", new[] { "plante2", "bac_bas" }),
        ("supervision", "moquette", "#767E86", "#33475A", "#1F5478", new[] { "plante1" }),
        ("crise", "moquette", "#8C8E93", "#4A5263", "#8A6A4A", new[] { "fauteuil", "plante2", "plante1" }),
        ("tp1", "moquette", "#939C9A", "#1B8A82", "#35A198", new[] { "plante1", "plante2" }),
        ("tp2", "moquette", "#969E98", "#3A9168", "#58AD84", new[] { "plante2", "plante1" }),
        ("cours", "parquet", "#F1E3CF", "#CF7430", "#E09A5C", new[] { "plante1" }),
        ("sansfil", "moquette", "#9C959B", "#96397F", "#A8569A", new[] { "fauteuil", "plante2" }),
        ("plateau", "moquette", "#979DA2", "#4A6B82", "#7F9DB2", new[] { "salon", "pachira", "bac_haut", "plante1", "bac_bas" }) };
    /// Composition d'un ensemble : modèle, décalage (x le long du mur, z vers la salle), rotation. Encombrement : largeur, profondeur, hauteur.
    static (float l, float p, float h, (string m, Vector3 o, float r)[] c) Ensemble(string n) => n switch
    {
        "salon" => (3.0f, 2.2f, .95f, new[] { ("Sofa_01", new Vector3(-.3f, 0, .42f), 0f), ("modern_coffee_table_01", new Vector3(-.3f, 0, 1.28f), 90f), ("modern_arm_chair_01", new Vector3(1.02f, 0, 1.45f), -78f), ("potted_plant_02", new Vector3(1.05f, 0, .42f), 20f) }),
        "fauteuil" => (1.75f, 1.0f, 1.2f, new[] { ("mid_century_lounge_chair", new Vector3(-.3f, 0, .62f), 18f), ("side_table_01", new Vector3(.55f, 0, .42f), 0f), ("potted_plant_04", new Vector3(.55f, .551f, .42f), 0f) }),
        "bac_haut" => (1.3f, .5f, 2.1f, new[] { ("planter_box_02", new Vector3(0, 0, .28f), 0f), ("pachira_aquatica_01", new Vector3(-.28f, .36f, .28f), 40f), ("calathea_orbifolia_01", new Vector3(.32f, .36f, .28f), 0f) }),
        "bac_bas" => (.95f, .5f, .9f, new[] { ("planter_box_01", new Vector3(0, 0, .25f), 0f), ("calathea_orbifolia_01", new Vector3(-.17f, .33f, .25f), 60f), ("calathea_orbifolia_01", new Vector3(.2f, .33f, .25f), 200f) }),
        "pachira" => (.9f, .9f, 2.2f, new[] { ("planter_box_01", new Vector3(0, 0, .30f), 0f), ("pachira_aquatica_01", new Vector3(0, .33f, .30f), 110f) }),
        "plante1" => (.62f, .62f, 1.35f, new[] { ("potted_plant_01", new Vector3(0, 0, .36f), 30f) }),
        _ => (.72f, .70f, .9f, new[] { ("potted_plant_02", new Vector3(0, 0, .38f), 0f) })
    };
    static Material SolSalle(string cle, string sol, Color c)
    {
        var a = MatSalle("Sol_" + cle); string T = "../Textures/38-Mobilier-salles/", L = PH + "laminate_floor_02/laminate_floor_02_"; bool mo = sol == "moquette";
        a.SetTexture("_BaseColorMap", mo ? ImageSalle(T + "moquette_couleur.png", "moquette_teinte.png", true, false, 1024) : ImageSalle(L + "diff_2k.jpg", "parquet_couleur.jpg", true, false, 2048)); a.SetTexture("_NormalMap", mo ? ImageSalle(T + "moquette_normale.png", "moquette_normale.png", false, true, 1024) : ImageSalle(L + "nor_gl_2k.jpg", "parquet_normale.jpg", false, true, 2048)); a.SetTexture("_MaskMap", mo ? null : MasqueSalle(L + "arm_2k.jpg", "parquet", true));
        a.SetFloat("_Smoothness", .08f); a.SetFloat("_NormalScale", mo ? 1 : .7f); a.SetColor("_BaseColor", c); var e = Vector2.one * (mo ? 1.2f : .6f); foreach (var n in new[] { "_BaseColorMap", "_NormalMap", "_MaskMap" }) a.SetTextureScale(n, e); /* le sol est dépliè à 1,2 m par motif */ return FiniSalle(a);
    }
    public static void MeublerSalles()
    {
        F = new Fiche { dossier = "38-Mobilier-salles" }; PreparerSalles(); Color C(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        var scene = EditorSceneManager.OpenScene(SCENE_M); var pl = LireMaison(); foreach (var x in scene.GetRootGameObjects().Where(x => x.name == "Ambiance_salles").ToArray()) Object.DestroyImmediate(x); var rac = new GameObject("Ambiance_salles").transform; string N_(string s) => s.Normalize();
        var sols = GameObject.Find("Murs_et_sols").GetComponentsInChildren<MeshRenderer>(true).ToDictionary(r => N_(r.name), r => r); var tous = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && !r.transform.IsChildOf(rac) && !N_(r.name).Contains("_Murs_") && !N_(r.name).Contains("_Sol_") && !N_(r.name).Contains("_Plafond_") && !r.transform.root.name.StartsWith("Quartier") && !r.transform.root.name.StartsWith("Decors")).ToArray(); int poses = 0, rates = 0, chaises = 0, ilots = 0;
        var carre = CubeSalle(); int hs = 0; GameObject Mod(string m, Vector3 p, Quaternion q, Transform pa) { var o = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{SAL}{m}.prefab")); o.transform.SetParent(pa, false); o.transform.SetPositionAndRotation(p, q); return o; }
        foreach (var s in SALLES)
        {
            var am = AMBIANCES.First(a => a.cle == s.cle); var p = pl.pieces.First(x => x.etage == s.e && N_(x.nom) == N_(s.piece)); var gr = new GameObject(s.piece).transform; gr.SetParent(rac, false); if (am.sol != "") { if (sols.TryGetValue(N_($"E{s.e}_Sol_{s.piece}"), out var r)) r.sharedMaterials = r.sharedMaterials.Select(_ => SolSalle(s.cle, am.sol, C(am.teinte))).ToArray(); else Debug.Log("CORDON sol introuvable " + s.piece); }
            var pris = new List<Bounds>(); foreach (var r in tous) { var b = r.bounds; if (b.max.y < p.y + .02f || b.min.y > p.y + 2.2f || b.max.x < p.x0 || b.min.x > p.x1 || b.max.z < p.z0 || b.min.z > p.z1) continue; bool mince = Mathf.Min(b.size.x, b.size.z) < .13f && Mathf.Max(b.size.x, b.size.z) > 1.2f; if (mince) continue; if (b.size.x > 5 && b.size.z > 3) continue; if (Mathf.Max(b.size.x, b.size.z) < .25f && b.min.y > p.y + .15f) b.Expand(new Vector3(.35f, 0, .35f)); pris.Add(b); }
            foreach (var o in pl.ouvertures.Where(o => o.genre is "porte" or "passage" or "ascenseur" && Mathf.Abs(o.y0 - p.y) < .5f)) { var b = new Bounds(new((o.x0 + o.x1) / 2, p.y + 1, (o.z0 + o.z1) / 2), new(o.x1 - o.x0 + .5f, 2, o.z1 - o.z0 + .5f)); b.Expand(new Vector3(o.x1 - o.x0 > .5f ? .3f : 2.6f, 0, o.x1 - o.x0 > .5f ? 2.6f : .3f)); pris.Add(b); }
            foreach (var n in am.objets)
            {
                var (l, pr, h, comp) = Ensemble(n); float mieux = -1; Vector3 ou = default; Quaternion sens = default; Bounds pri = default;
                foreach (var (o0, u, f, lon) in new[] { (new Vector3(p.x0, p.y, p.z0), Vector3.right, Vector3.forward, p.x1 - p.x0), (new Vector3(p.x0, p.y, p.z1), Vector3.right, Vector3.back, p.x1 - p.x0), (new Vector3(p.x0, p.y, p.z0), Vector3.forward, Vector3.right, p.z1 - p.z0), (new Vector3(p.x1, p.y, p.z0), Vector3.forward, Vector3.left, p.z1 - p.z0) })
                    for (float t = l / 2 + .06f; t <= lon - l / 2 - .06f; t += .1f)
                    {
                        var c = o0 + u * t + f * (pr / 2 + .02f) + Vector3.up * h / 2; var b = new Bounds(c, new(Mathf.Abs(u.x) * l + Mathf.Abs(f.x) * pr, h - .04f, Mathf.Abs(u.z) * l + Mathf.Abs(f.z) * pr)); if (pris.Any(q => q.Intersects(b))) continue;
                        float coin = Mathf.Min(t - l / 2, lon - t - l / 2), loin = pris.Count == 0 ? 3 : Mathf.Min(3, pris.Min(q => Vector3.Distance(q.ClosestPoint(c), c))); float note = 3 - Mathf.Min(coin, 3) * .8f + loin * .5f + 1; if (note > mieux) { mieux = note; ou = o0 + u * t; sens = Quaternion.LookRotation(f); pri = b; }
                    }
                if (mieux < 0) { rates++; Debug.Log($"CORDON pas de place : {n} dans {s.piece}"); continue; }
                foreach (var (m, d, ro) in comp) Mod(m, ou + sens * d, sens * Quaternion.Euler(0, ro, 0), gr); pri.Expand(new Vector3(.25f, 0, .25f)); pris.Add(pri); poses++;
            }
            // coques de chaises à la couleur de la salle
            var ch = tous.Where(r => p.x0 < r.bounds.center.x && r.bounds.center.x < p.x1 && p.z0 < r.bounds.center.z && r.bounds.center.z < p.z1 && r.bounds.center.y > p.y && r.bounds.center.y < p.y + 1.5f && r.GetComponentsInParent<Transform>().Any(t => t.name.StartsWith("Chaise"))).ToArray();
            foreach (var r in ch) { r.sharedMaterials = r.sharedMaterials.Select(m => { if (!m || (m.name != "Coque_chaise" && !EstCoque(m))) return m; string q = "Coque_" + s.cle; var a = MatSalle(q); if (!a.name.StartsWith("Coque_")) return m; a.CopyPropertiesFromMaterial(m); a.SetColor("_BaseColor", C(am.chaise)); return FiniSalle(a); }).ToArray(); chaises++; }
            // îlots acoustiques : dalles de feutre suspendues entre les luminaires
            if (am.ilot != "")
            {
                var lu = pl.luminaires.Where(q => q.x > p.x0 && q.x < p.x1 && q.z > p.z0 && q.z < p.z1 && Mathf.Abs(q.y - p.y - 2.8f) < .3f).ToArray(); var fe = MatSalle("Feutre_" + s.cle); fe.SetTexture("_BaseColorMap", ImageSalle("../Textures/38-Mobilier-salles/feutre_couleur.png", "feutre_teinte.png", true, false, 1024)); fe.SetTexture("_NormalMap", ImageSalle("../Textures/38-Mobilier-salles/feutre_normale.png", "feutre_normale.png", false, true, 1024)); fe.SetFloat("_Smoothness", .05f); fe.SetColor("_BaseColor", C(am.ilot)); FiniSalle(fe);
                var xs = lu.Select(q => Mathf.Round(q.x * 10) / 10).Distinct().OrderBy(q => q).ToArray(); var zs = lu.Select(q => Mathf.Round(q.z * 10) / 10).Distinct().OrderBy(q => q).ToArray();
                for (int i = 0; i + 1 < xs.Length; i++) for (int j = 0; j < zs.Length; j++) { float ec = xs[i + 1] - xs[i]; if (ec < 1.3f) continue; int nb = Mathf.Clamp(Mathf.FloorToInt((ec - .9f) / .30f), 1, 7); for (int k = 0; k < nb; k++) { var o = new GameObject("Lame"); o.transform.SetParent(gr, false); o.transform.position = new((xs[i] + xs[i + 1]) / 2 + (k - (nb - 1) / 2f) * .30f, p.y + 2.8f - .115f, zs[j]); o.transform.localScale = new(.04f, .22f, Mathf.Min(1.8f, p.z1 - p.z0 - .6f)); o.AddComponent<MeshFilter>().sharedMesh = carre; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = fe; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveGI = ReceiveGI.LightProbes; GameObjectUtility.SetStaticEditorFlags(o, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic); hs++; } ilots++; }
            }
            // suspensions au-dessus des tables de repas et de réunion
            if (s.cle is "cafeteria" or "crise") { var ta = tous.Where(r => r.name.EndsWith("LOD0") && r.GetComponentsInParent<Transform>().Any(t => t.name == "Bureau") && p.x0 < r.bounds.center.x && r.bounds.center.x < p.x1 && p.z0 < r.bounds.center.z && r.bounds.center.z < p.z1 && Mathf.Abs(r.bounds.center.y - p.y - .4f) < .5f && r.bounds.size.x + r.bounds.size.z > 1.2f).Select(r => r.bounds.center).Aggregate(new List<Vector3>(), (l, v) => { if (l.All(q => Vector2.Distance(new(q.x, q.z), new(v.x, v.z)) > 1.3f)) l.Add(v); return l; }); foreach (var v in ta) if (!pl.luminaires.Any(q => q.etage == s.e && Vector2.Distance(new(q.x, q.z), new(v.x, v.z)) < .5f)) Mod("modern_ceiling_lamp_01", new(v.x, p.y + 2.8f - .952f, v.z), Quaternion.identity, gr); }
        }
        foreach (var r in rac.GetComponentsInChildren<MeshRenderer>()) if (r.name != "Lame") GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.OccludeeStatic);
        V("ambiances", rates <= 3 && chaises > 100, $"{poses} ensembles posés, {rates} sans place, {chaises} chaises teintées, {ilots} îlots de {hs} lames"); AssetDatabase.SaveAssets(); EditorSceneManager.SaveScene(scene); VuesSalles(pl); Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }
    static bool EstCoque(Material m) { var c = m.GetColor("_BaseColor"); return Mathf.Min(c.r, c.g, c.b) > .5f && m.GetFloat("_Metallic") < .5f; }
    static Mesh CubeSalle() { string f = SAL + "Modeles/Lame.asset"; var m = AssetDatabase.LoadAssetAtPath<Mesh>(f); if (m) return m; var g = GameObject.CreatePrimitive(PrimitiveType.Cube); m = Object.Instantiate(g.GetComponent<MeshFilter>().sharedMesh); Object.DestroyImmediate(g); AssetDatabase.CreateAsset(m, f); return m; }
    static void VuesSalles(PlanM pl)
    {
        Directory.CreateDirectory("../Rendus/38-Beaute/salles"); var cam = Camera.main; var de = Object.FindFirstObjectByType<Dehors>(); foreach (var u in Object.FindObjectsByType<UniteCentrale>(FindObjectsSortMode.None)) { if (u.ecran) u.ecran.luminance = 120; if (!u.Allume) u.Appuyer(); }
        foreach (var s in SALLES) { var p = pl.pieces.First(x => x.etage == s.e && x.nom.Normalize() == s.piece.Normalize()); bool est = s.mur == 'E'; float zi = p.z0 > 0 ? p.z0 + .5f : p.z1 - .5f, zo = p.z0 > 0 ? p.z1 - 1.5f : p.z0 + 1.5f; var a = new Vector3(est ? p.x0 + .5f : p.x1 - .5f, p.y + 1.65f, zi); var b = new Vector3(est ? p.x1 - 1 : p.x0 + 1, p.y + 1.15f, zo); cam.transform.SetPositionAndRotation(a, Quaternion.LookRotation(b - a)); cam.fieldOfView = 68; de.Regler(a); Image(cam, Path.GetFullPath("../Rendus/38-Beaute/salles/") + s.cle + ".png"); }
    }
}
#endif
