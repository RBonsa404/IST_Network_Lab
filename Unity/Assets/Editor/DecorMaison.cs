#if !CLUB_LEGER
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// Une identité par salle : ses couleurs, un grand motif sur un mur, sa plaque ; et dans les couloirs, une ligne de couleur qui part de l'ascenseur et mène à chaque porte.
public static partial class ImportCordon
{
    const string DECO = "Assets/Equipements/34-Decors/";
    // pièce, clé, étage, mur du motif (E ou O, vide : aucun), bas, haut
    static readonly (string piece, string cle, int e, char mur, string bas, string haut)[] SALLES = {
        ("Hall", "hall", 0, 'O', "#1B4F82", "#EEF1F4"), ("Cafétéria", "cafeteria", 0, 'E', "#A8452C", "#F4EBDD"), ("Salle polyvalente", "polyvalente", 0, 'E', "#2F6FA8", "#EEF3F7"), ("Atelier de câblage", "atelier", 0, 'O', "#C9741E", "#F5F0E6"), ("Poste de sécurité", "securite", 0, 'E', "#35597A", "#EDF1F4"),
        ("Bureau du Club", "club", 1, 'E', "#1F5A49", "#EFF2EA"), ("Salle de réunion", "reunion", 1, 'O', "#B8603A", "#F5ECE0"), ("Labo réseau A", "labo_a", 1, 'E', "#1E5684", "#ECF1F5"), ("Labo réseau B", "labo_b", 1, 'E', "#5B45A6", "#F0EEF6"), ("Salle de supervision", "supervision", 1, 'E', "#16405E", "#DCE4EB"), ("Salle de crise", "crise", 1, 'O', "#4A5263", "#EEEBE6"),
        ("Salle TP 1", "tp1", 2, 'E', "#14716B", "#EBF3F1"), ("Salle TP 2", "tp2", 2, 'E', "#2F7A57", "#EEF4EC"), ("Salle de cours", "cours", 2, 'O', "#B85F22", "#F6EFE3"), ("Labo sans-fil et voix", "sansfil", 2, 'O', "#7A2E6E", "#F3EDF5"), ("Plateau entreprise", "plateau", 2, 'E', "#4A6B82", "#F1F4F6") };
    static readonly string[] NIV = { "#C96A2B", "#1F5FA8", "#2F8A5F" };

    public static void DecorMaison()
    {
        F = new Fiche { dossier = "34-Decors" }; foreach (var x in new[] { "Textures", "Materiaux", "Modeles" }) Directory.CreateDirectory(DECO + x); foreach (var f in Directory.GetFiles("../Textures/34-Decors", "*.png")) File.Copy(f, DECO + "Textures/" + Path.GetFileName(f), true); AssetDatabase.Refresh();
        Color C(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        var scene = EditorSceneManager.OpenScene(SCENE_M); var pl = LireMaison(); foreach (var x in scene.GetRootGameObjects().Where(x => x.name == "Decors").ToArray()) Object.DestroyImmediate(x); var rac = new GameObject("Decors").transform; var murs = GameObject.Find("Murs_et_sols").GetComponentsInChildren<MeshRenderer>(true).ToDictionary(r => r.name.Normalize(), r => r);
        Material Pein(string n, string src, string c) { string p = DECO + "Materiaux/" + n + ".mat"; var a = AssetDatabase.LoadAssetAtPath<Material>(p); var s = Deja("18-Batiment", src); if (!a) { a = new Material(s); AssetDatabase.CreateAsset(a, p); } else a.CopyPropertiesFromMaterial(s); a.SetColor("_BaseColor", C(c)); HDMaterial.ValidateMaterial(a); EditorUtility.SetDirty(a); return a; }
        Material Uni(string n, Color c, Texture2D t, float lisse) { string p = DECO + "Materiaux/" + n + ".mat"; var a = AssetDatabase.LoadAssetAtPath<Material>(p); if (!a) { a = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(a, p); } a.SetColor("_BaseColor", c); a.SetTexture("_BaseColorMap", t); a.SetFloat("_Smoothness", lisse); HDMaterial.ValidateMaterial(a); EditorUtility.SetDirty(a); return a; }
        Texture2D Img(string n) { string p = DECO + "Textures/" + n + ".png"; var i = (TextureImporter)AssetImporter.GetAtPath(p); i.sRGBTexture = true; i.mipmapEnabled = true; i.anisoLevel = 8; i.wrapMode = TextureWrapMode.Clamp; i.maxTextureSize = 2048; i.textureCompression = TextureImporterCompression.CompressedHQ; i.npotScale = TextureImporterNPOTScale.None; i.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Texture2D>(p); }
        // un panneau posé à plat : centre, sens vers lequel il regarde, largeur, hauteur
        int nm = 0; MeshRenderer Panneau(string n, Vector3 c, Vector3 n_, float l, float h, Material m, float ep, bool carte)
        {
            var o = new GameObject(n); o.transform.SetParent(rac, false); o.transform.SetPositionAndRotation(c + n_ * ep, Quaternion.LookRotation(-n_)); string p = $"{DECO}Modeles/P{++nm:000}.asset"; var me = new Mesh { name = n, vertices = new Vector3[] { new(-l / 2, -h / 2), new(l / 2, -h / 2), new(l / 2, h / 2), new(-l / 2, h / 2) }, uv = new Vector2[] { new(0, 0), new(1, 0), new(1, 1), new(0, 1) }, triangles = new[] { 0, 2, 1, 0, 3, 2 } }; me.uv2 = me.uv; me.RecalculateNormals(); me.RecalculateTangents(); me.RecalculateBounds(); AssetDatabase.DeleteAsset(p); AssetDatabase.CreateAsset(me, p);
            o.AddComponent<MeshFilter>().sharedMesh = me; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveGI = carte ? ReceiveGI.Lightmaps : ReceiveGI.LightProbes; GameObjectUtility.SetStaticEditorFlags(o, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic | (carte ? StaticEditorFlags.ContributeGI : 0)); return r;
        }
        int peintes = 0; void Peindre(string obj, Material bas, Material haut) { if (!murs.TryGetValue(obj.Normalize(), out var r)) { Debug.Log("CORDON murs introuvables " + obj); return; } r.sharedMaterials = r.sharedMaterials.Select(m => m && (m.name.StartsWith("Peinture_basse") || m.name.StartsWith("Bas_")) ? bas : m && (m.name.StartsWith("Peinture_haute") || m.name.StartsWith("Haut_")) ? haut : m).ToArray(); peintes++; }
        foreach (var s in SALLES)
        {
            var p = pl.pieces.First(x => x.etage == s.e && x.nom == s.piece); Peindre($"E{s.e}_Murs_{s.piece}", Pein("Bas_" + s.cle, "Peinture_basse", s.bas), Pein("Haut_" + s.cle, "Peinture_haute", s.haut));
            bool est = s.mur == 'E'; Panneau("Motif_" + s.cle, new(est ? p.x1 : p.x0, p.y + .08f + 1.36f, (p.z0 + p.z1) / 2), est ? Vector3.left : Vector3.right, p.z1 - p.z0 - .004f, 2.72f, Uni("Motif_" + s.cle, Color.white, Img(s.cle), .28f), .004f, true);
        }
        // couloirs et escalier : la couleur de l'étage, son numéro près de l'ascenseur, une ligne par salle
        int lignes = 0; for (int e = 0; e < 3; e++)
        {
            float y = e * ETAGE; var bas = Pein("Bas_etage_" + e, "Peinture_basse", NIV[e]); var haut = Pein("Haut_etage_" + e, "Peinture_haute", "#F3EFE6"); Peindre($"E{e}_Murs_Couloir", bas, haut); Peindre($"E{e}_Murs_Escalier", bas, haut); Panneau("Numero_" + e, new(.08f, y + 1.13f, 1.4f), Vector3.back, 1.0f, 1.90f, Uni("Numero_" + e, Color.white, Img("etage-" + e), .3f), .006f, true);
            foreach (int cote in new[] { 1, -1 })
            {
                float z = cote * 1.4f; var portes = pl.ouvertures.Where(o => o.etage == e && o.genre == "porte" && o.x1 - o.x0 > .4f && (cote > 0 ? Mathf.Abs(o.z0 - 1.4f) < .05f : Mathf.Abs(o.z1 + 1.4f) < .05f)).ToArray(); var l = new List<(string cle, string c, float x, int sens)>();
                foreach (var o in portes) { float cx = (o.x0 + o.x1) / 2; var pi = pl.pieces.FirstOrDefault(q => q.etage == e && cx > q.x0 && cx < q.x1 && (cote > 0 ? q.z0 > 1.4f : q.z1 < -1.4f)); if (pi == null) continue; string nom = pi.nom == "Sas" ? "Salle serveurs" : pi.nom; var s = SALLES.FirstOrDefault(q => q.e == e && q.piece == nom); string cle = s.cle ?? (nom == "Salle serveurs" ? "serveurs" : null); if (cle == null) continue; int sens = cx > -1.6f ? 1 : -1; l.Add((cle, s.bas ?? "#23262B", sens > 0 ? o.x0 - .40f : o.x1 + .40f, sens)); }
                foreach (int sens in new[] { 1, -1 }) { int k = 0; foreach (var q in l.Where(q => q.sens == sens).OrderBy(q => Mathf.Abs(q.x + 1.6f))) {
                    float h = y + 2.47f + .068f * k++, x0 = -1.6f; var m = Uni("Ligne_" + q.cle, C(q.c), null, .3f); var n_ = cote > 0 ? Vector3.back : Vector3.forward; Panneau("Ligne_" + q.cle, new((x0 + q.x + sens * .0225f) / 2, h, z), n_, Mathf.Abs(q.x + sens * .0225f - x0), .045f, m, .004f, false); float b = y + 1.62f; Panneau("Descente_" + q.cle, new(q.x, (h + b) / 2, z), n_, .045f, h - b, m, .0045f, false); Panneau("Plaque_" + q.cle, new(q.x, y + 1.54f, z), n_, .50f, .17f, Uni("Plaque_" + q.cle, Color.white, Img("plaque-" + q.cle), .35f), .008f, false); lignes++; } }
            }
        }
        V("décors", peintes == SALLES.Length + 6 && lignes >= 14, $"{peintes} pièces peintes, {SALLES.Length} motifs, {lignes} lignes de couloir"); AssetDatabase.SaveAssets(); EditorSceneManager.SaveScene(scene); Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }
}
#endif
