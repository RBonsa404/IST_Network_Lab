using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
#if !CLUB_LEGER
using UnityEngine.Rendering.HighDefinition;
#endif

/// Écrans du jeu : scène de lancement, caméra de l'accueil, logos, icône et réglages de l'exécutable.
public static partial class ImportCordon
{
    const string ID = "Assets/Identite/", LANCE = "Assets/Scenes/Lancement.unity";
    static Texture2D Logo(string n) { var i = (TextureImporter)AssetImporter.GetAtPath(ID + n + ".png"); i.npotScale = TextureImporterNPOTScale.None; i.mipmapEnabled = true; i.alphaIsTransparency = true; i.wrapMode = TextureWrapMode.Clamp; i.textureCompression = TextureImporterCompression.CompressedHQ; i.maxTextureSize = 2048; i.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Texture2D>(ID + n + ".png"); }
    static readonly string Credits = string.Join("\n", "# Une idée au service des étudiants", "IST Network Lab, pour le Club Informatique de l'Institut Supérieur de Technologies, Ouagadougou", "# Conception et direction", "Bonsa Abdul Rachid, CIO de DEDSEC", "# Réalisation", "DEDSEC TECHNOLOGIES", "# Modèles et images", "Équipements modélisés d'après les fiches des constructeurs", "Personnages : MetaHuman, d'Epic Games ; visages originaux, aucune personne réelle", "Vêtements : Elvaerwyn, DredNicolson, Mindfront et punkduck, licences CC BY 3.0 et 4.0 ; MRT et Namuhekam, CC0 ; ajustés, recolorés et retaillés", "Mouvements : 100STYLE, de Ian Mason, Sebastian Starke et Taku Komura, licence CC BY 4.0, mis en boucle ; base de l'université Carnegie Mellon, mocap.cs.cmu.edu, financée par NSF EIA-0196217", "Chemise du Mentor : motif inspiré du Faso Danfani, le pagne tissé du Burkina Faso", "Polices : Lato, de Łukasz Dziedzic, et JetBrains Mono, de JetBrains, licence OFL", "# Outils", "Unity, Blender, Unreal Engine, MakeHuman et MPFB, Python", "# Marques", "Cisco, Catalyst, Legrand, Fluke Networks, HP, StarTech, APC et Schneider Electric appartiennent à leurs propriétaires.", "Ce jeu de formation n'est ni édité ni approuvé par eux.");

    static void PoserEcrans(GameObject j, Joueur jo, Main m, Affichage vue)
    {
        AssetDatabase.Refresh(); foreach (var x in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(x => x && x.name == "Camera_accueil").ToArray()) Object.DestroyImmediate(x.gameObject);
        var cg = new GameObject("Camera_accueil"); cg.tag = "MainCamera"; var c = cg.AddComponent<Camera>(); c.nearClipPlane = .05f; c.farClipPlane = 600; cg.AddComponent<AudioListener>();
#if !CLUB_LEGER
        cg.AddComponent<HDAdditionalCameraData>().antialiasing = HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
#endif
        cg.SetActive(false); var h = m.GetComponent<Prologue>(); var e = j.AddComponent<Ecrans>(); h.ecrans = e; e.joueur = jo; e.main = m; e.vue = vue; e.histoire = h; e.camAccueil = c; e.logoClub = Logo("logo_club_sombre"); e.logoIst = Logo("logo_ist_sombre"); e.logoDedsec = Logo("logo_dedsec"); e.portraitElle = h.portraitElle; e.portraitLui = h.portraitLui; e.credits = Credits;
        Ecrans.Plan P(Vector3 a, Vector3 b, Vector3 v, Vector3 w, float f) => new() { de = a, a = b, vise = v, viseFin = w, champ = f };
        e.plans = new[] { P(W(18.2f, 8.2f, 1.7f), W(16.2f, 7.9f, 1.55f), W(9, 3.6f, 1.0f), W(8, 3.0f, 1.0f), 50), P(W(22.0f, 8.4f, 1.65f), W(22.4f, 7.5f, 1.6f), W(22.6f, 6, 1.45f), W(22.6f, 6, 1.42f), 42), P(W(-15, 16, 1.9f), W(-11, 14.5f, 2.1f), W(2, 9, 1.8f), W(3, 10, 2.0f), 52), P(W(6.0f, 9.6f, 1.6f), W(10, 9.9f, 1.6f), W(22, 10.2f, 1.4f), W(23, 10.2f, 1.4f), 46), P(W(14.6f, 16.6f, 2.1f), W(15.4f, 15.9f, 1.8f), W(21.5f, 13, .9f), W(22, 13.4f, .9f), 55) };
        foreach (var p in e.plans) for (int k = 0; k <= 8; k++) { var q = Vector3.Lerp(p.de, p.a, k / 8f); if (Physics.CheckSphere(q, .12f, ~0, QueryTriggerInteraction.Ignore)) { V("caméra de l'accueil", false, "contact en " + q); break; } }
        if (!Object.FindFirstObjectByType<Rendu>()) new GameObject("Rendu").AddComponent(System.AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => a.GetTypes()).First(t => t.IsSubclassOf(typeof(Rendu)) && !t.IsAbstract));
    }

    static bool File_existe(string p) => System.IO.File.Exists(p);
    static void ScenesDuJeu()
    {
        var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var g = new GameObject("Camera"); g.tag = "MainCamera"; var c = g.AddComponent<Camera>(); c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black; c.cullingMask = 0; g.AddComponent<AudioListener>();
#if !CLUB_LEGER
        var hd = g.AddComponent<HDAdditionalCameraData>(); hd.clearColorMode = HDAdditionalCameraData.ClearColorMode.Color; hd.backgroundColorHDR = Color.black;
#endif
        var l = new GameObject("Lancement").AddComponent<Lancement>(); l.club = Logo("logo_club_sombre"); l.ist = Logo("logo_ist_sombre"); l.dedsec = Logo("logo_dedsec"); l.icone = Logo("icone_jeu"); l.mot = Logo("logo_jeu"); CabineLancement(l); EditorSceneManager.SaveScene(s, LANCE); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(LANCE, true), new EditorBuildSettingsScene(SCENE, true) }.Concat(File_existe(SCENE_M) ? new[] { new EditorBuildSettingsScene(SCENE_M, true) } : new EditorBuildSettingsScene[0]).ToArray();
        PlayerSettings.productName = "IST Network Lab"; PlayerSettings.companyName = "DEDSEC TECHNOLOGIES"; PlayerSettings.bundleVersion = "0.9"; PlayerSettings.SplashScreen.show = false; PlayerSettings.SplashScreen.showUnityLogo = false; PlayerSettings.enableFrameTimingStats = true; PlayerSettings.runInBackground = false;
        var ic = (TextureImporter)AssetImporter.GetAtPath(ID + "icone.png"); ic.alphaIsTransparency = true; ic.textureCompression = TextureImporterCompression.Uncompressed; ic.SaveAndReimport(); var t = AssetDatabase.LoadAssetAtPath<Texture2D>(ID + "icone.png"); var ni = UnityEditor.Build.NamedBuildTarget.Standalone; int n = PlayerSettings.GetIconSizes(ni, IconKind.Any).Length; PlayerSettings.SetIcons(ni, Enumerable.Repeat(t, n).ToArray(), IconKind.Any); AssetDatabase.SaveAssets();
    }
}
