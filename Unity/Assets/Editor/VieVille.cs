using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// La ville vivante : circulation, vent, drapeau, oiseaux. Se pose dans la scène ouverte.
public static partial class ImportCordon
{
    const string CI = "Assets/Equipements/34-Circulation/"; static GameObject[] engins;
    static void PreparerVie()
    {
        var garde = F; F = new Fiche { dossier = "34-Circulation" }; AssetDatabase.Refresh();
        Material U(string n, float r, float g, float b, float lisse, float metal = 0) { var a = Mat(n, null, null, null); a.SetColor("_BaseColor", new Color(r, g, b)); a.SetFloat("_Smoothness", lisse); a.SetFloat("_Metallic", metal); a.enableInstancing = true; HDMaterial.ValidateMaterial(a); EditorUtility.SetDirty(a); return a; }
        U("carrosserie", .75f, .76f, .77f, .82f); U("glace", .05f, .06f, .07f, .93f); U("pneu", .09f, .09f, .09f, .2f); U("jante", .62f, .62f, .64f, .6f, .8f); U("phare", .93f, .92f, .88f, .85f); U("feu", .55f, .05f, .05f, .8f); U("plastique_noir", .10f, .10f, .11f, .35f); U("chrome", .72f, .72f, .74f, .8f, 1); U("casque", .55f, .06f, .05f, .8f); U("veste", .20f, .28f, .42f, .2f); U("pantalon", .15f, .17f, .22f, .15f); U("peau", .26f, .16f, .11f, .4f); U("selle", .08f, .08f, .08f, .3f);
        U("peinture_blanc", .82f, .82f, .80f, .82f); U("peinture_gris", .42f, .44f, .46f, .8f, .3f); U("peinture_noir", .05f, .05f, .06f, .86f); U("peinture_rouge", .52f, .06f, .05f, .82f); U("peinture_bleu", .08f, .16f, .38f, .82f); U("peinture_vert_taxi", .05f, .36f, .18f, .75f); U("casque_noir", .05f, .05f, .05f, .85f); U("casque_blanc", .8f, .8f, .8f, .8f); U("veste_blanche", .72f, .70f, .66f, .15f); U("veste_orange", .72f, .34f, .10f, .15f); U("veste_verte", .16f, .32f, .18f, .15f);
        var dr = Mat("drapeau", null, null, null); dr.SetTexture("_BaseColorMap", Tex("drapeau_couleur", true, false)); dr.SetFloat("_Smoothness", .2f); dr.SetFloat("_DoubleSidedEnable", 1); dr.SetFloat("_DoubleSidedNormalMode", 1); HDMaterial.ValidateMaterial(dr); EditorUtility.SetDirty(dr); U("plume", .07f, .06f, .05f, .1f);
        var src = (GameObject)PrefabUtility.InstantiatePrefab(ModeleVille(CI + "Modeles/vehicules.fbx")); PrefabUtility.UnpackPrefabInstance(src, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); var rs = src.GetComponentsInChildren<MeshRenderer>();
        GameObject Pre(string nom, string modele, string peinture)
        {
            var o = new GameObject(nom); var c = new GameObject("Corps").transform; c.SetParent(o.transform, false); var l = new LOD[2]; for (int j = 0; j < 2; j++) { var r = Object.Instantiate(rs.First(x => x.name == $"{modele}_LOD{j}").gameObject, c).GetComponent<MeshRenderer>(); r.name = $"{modele}_LOD{j}"; r.sharedMaterials = r.sharedMaterials.Select(m => { string n = m.name.Split('.')[0].Split(' ')[0]; return Deja("34-Circulation", n == "carrosserie" && peinture != null ? peinture : n); }).ToArray(); r.lightProbeUsage = LightProbeUsage.BlendProbes; r.motionVectorGenerationMode = MotionVectorGenerationMode.Object; if (j == 1) r.shadowCastingMode = ShadowCastingMode.Off; l[j] = new LOD(j == 0 ? .10f : .006f, new Renderer[] { r }); }
            c.localRotation = Quaternion.Euler(0, 180, 0); /* l'avant du modèle arrive vers -z */ var g = o.AddComponent<LODGroup>(); g.SetLODs(l); g.RecalculateBounds(); var p = PrefabUtility.SaveAsPrefabAsset(o, CI + nom + ".prefab"); Object.DestroyImmediate(o); return p;
        }
        engins = new[] { Pre("Berline", "Berline", null), Pre("Taxi", "Berline", "peinture_vert_taxi"), Pre("Quatre_quatre", "Quatre_quatre", null), Pre("Moto", "Moto", null) }; Object.DestroyImmediate(src); F = garde;
    }
    static void PoserVie(Transform ra)
    {
        var x = ra.Find("Vie"); if (x) Object.DestroyImmediate(x.gameObject); var v = new GameObject("Vie"); v.transform.SetParent(ra, false); Material P(string n) => Deja("34-Circulation", n);
        var c = v.AddComponent<Circulation>(); c.berline = engins[0]; c.taxi = engins[1]; c.quatre = engins[2]; c.moto = engins[3]; c.peintures = new[] { "peinture_blanc", "peinture_blanc", "peinture_gris", "peinture_noir", "peinture_rouge", "peinture_bleu" }.Select(P).ToArray(); c.casques = new[] { "casque", "casque_noir", "casque_blanc" }.Select(P).ToArray(); c.vestes = new[] { "veste", "veste_blanche", "veste_orange", "veste_verte" }.Select(P).ToArray(); c.phare = P("phare"); c.feu = P("feu");
        var n = v.AddComponent<Nature>(); n.arbres = ra.Find("Arbres"); n.drapeau = P("drapeau"); n.plume = P("plume"); n.mat = new Vector3(-7 - 13, 7.42f, 5 - 15.5f); V("vie", c.moto && n.arbres, "circulation, vent, drapeau, oiseaux");
    }
}
