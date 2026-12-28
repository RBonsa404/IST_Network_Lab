using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Démarches filmées sans lancer le jeu, de trois quarts et de côté : la caméra accompagne la personne sur du carrelage. FILM=presidente:08_04,… pour comparer d'autres mouvements captés.
public static partial class ImportCordon
{
    public static void FilmMarches()
    {
        F = new Fiche { dossier = "20-Personnages" }; var noms = (System.Environment.GetEnvironmentVariable("FILM") ?? "presidente,mentore,membre1,membre2,gardien").Split(','); int N = int.TryParse(System.Environment.GetEnvironmentVariable("IMAGES"), out int nn) ? nn : 180; const int W = 640, H = 720; const float dt = 1 / 60f;
        var mv = noms.Where(x => x.Contains(':')).Select(x => x.Split(':')[1]).Distinct().ToDictionary(x => x, x => Mouvement(x, true));
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var (cam, sl, vs) = Decor(); cam.farClipPlane = 60; cam.nearClipPlane = .1f; sl.transform.rotation = Quaternion.Euler(42, 150, 0); var so = GameObject.Find("Sol neutre"); so.transform.localScale = Vector3.one * 6; { var m = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Equipements/18-Batiment/Materiaux/Carrelage.mat")); m.SetTextureScale("_BaseColorMap", Vector2.one * 50); m.SetTextureScale("_NormalMap", Vector2.one * 50); so.GetComponent<Renderer>().sharedMaterial = m; }
        var rt = new RenderTexture(W, H, 24, UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_SRGB); var t = new Texture2D(W, H, TextureFormat.RGB24, false); cam.targetTexture = rt; cam.aspect = (float)W / H; Forcer(0);
        foreach (var n in noms) for (int vue = 0; vue < 2; vue++)
        {
            string d = Path.GetFullPath($"../Rendus/20-Personnages/film/{n.Replace(':', '_')}/{vue}"); if (Directory.Exists(d)) Directory.Delete(d, true); Directory.CreateDirectory(d); string q = n.Split(':')[0];
            var o = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{D}/{q}.prefab")); var p = o.GetComponent<Personnage>(); o.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate; if (n.Contains(':')) p.marche = mv[n.Split(':')[1]]; Allure(p, q); p.Etalonner(); foreach (var g in o.GetComponentsInChildren<LODGroup>()) g.ForceLOD(0);
            p.Poser(new Vector3(0, 0, -8), Vector3.forward); p.Aller(new[] { new Vector3(0, 0, 60) }, Vector3.forward); for (int i = 0; i < 150; i++) p.Pas(dt); var l = new List<Personnage> { p };
            for (int i = -8; i < N; i++)
            {
                p.Pas(dt); Figer(l, 0, true); var c = new Vector3(0, .93f, p.transform.position.z); cam.transform.position = c + (vue == 0 ? new Vector3(1.3f, .25f, 4.6f) : new Vector3(4.8f, 0, 0)); cam.transform.LookAt(c); cam.fieldOfView = 25; cam.Render(); foreach (var g in figes) { if (g.TryGetComponent<MeshFilter>(out var mf)) Object.DestroyImmediate(mf.sharedMesh); }
                if (i < 0) continue; RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, W, H), 0, 0); RenderTexture.active = null; File.WriteAllBytes($"{d}/{i:D4}.jpg", t.EncodeToJPG(93));
            }
            Figer(l, 0, false); Object.DestroyImmediate(o);
        }
        Debug.Log("CORDON CONTROLE OK"); EditorApplication.Exit(0);
    }
    /// Carrure de chacun : écart des pieds et pointes vers l'extérieur.
    static void Allure(Personnage p, string n) { if (n == "presidente") { p.large = new Vector2(.075f, .085f); p.pointes = 8; p.cadence = 1.15f; } else { p.large = new Vector2(.06f, .075f); p.pointes = 6; p.cadence = 1; } }
}
