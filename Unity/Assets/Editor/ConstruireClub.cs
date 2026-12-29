using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

/// Place le joueur dans le club et produit l'exécutable Windows.
public static partial class ImportCordon
{
    /// Relie les ports de la scène : chaque prise murale porte le numéro de son poste et de son port au panneau.
    static void Relier()
    {
        foreach (var x in Object.FindObjectsByType<ReseauClub>(FindObjectsSortMode.None)) Object.DestroyImmediate(x.gameObject); var ba = Object.FindFirstObjectByType<PorteCoffret>().transform.parent; var vo = Object.FindFirstObjectByType<VoyantsSwitch>(); var r = new GameObject("Reseau_club").AddComponent<ReseauClub>(); r.voyants = vo; var tous = Object.FindObjectsByType<PortRJ45>(FindObjectsSortMode.None); var pan = ba.Find("Panneau");
        for (int n = 1; n <= 24; n++) { r.ports[n - 1] = vo.GetComponentsInChildren<PortRJ45>().First(p => p.name == $"Port_{n:00}"); r.panneau[n - 1] = pan.GetComponentsInChildren<PortRJ45>().First(p => p.name == $"Port_{n:00}"); if (n > 22) continue; var v = Attendu(n); r.murales[n - 1] = tous.Where(p => !p.transform.IsChildOf(ba)).OrderBy(p => Vector2.Distance(new Vector2(p.transform.position.x, p.transform.position.z), new Vector2(v.x, v.z))).First(p => p.GetComponentsInParent<Transform>().Any(q => q.name.StartsWith("Prise_P"))); }
        r.ficheSwitch = Object.FindObjectsByType<CableSouple>(FindObjectsSortMode.None).First(c => c.name.StartsWith("Cordon_switch")).boutA.GetComponentsInChildren<Transform>().First(x => x.name.StartsWith("Fiche_CEE77")); int postes = 0; foreach (var p in r.murales) if (p) { var b = Object.FindObjectsByType<Branchement>(FindObjectsSortMode.None).FirstOrDefault(q => q.portA == p || q.portB == p); if (b) postes++; }
        V("réseau relié", r.murales.Take(22).Distinct().Count() == 22 && postes == 22, $"{r.murales.Take(22).Distinct().Count()} prises murales différentes, {postes} avec un poste au bout");
    }

    /// Joue l'essai des gestes dans l'éditeur, sans construire. Le dossier vient de ESSAI_DIR.
    public static void Gestes() { EditorSceneManager.OpenScene(SCENE); if (!string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("CALME_DIR")) && !Object.FindFirstObjectByType<EssaiCalme>()) Object.FindFirstObjectByType<Joueur>().gameObject.AddComponent<EssaiCalme>(); EditorApplication.EnterPlaymode(); }

    /// Les arbres suivent quartier.json : une cime ne traverse jamais un mur. Ils ne comptent pas dans la lumière cuite.
    static void ReposerArbres()
    {
        var ta = GameObject.Find("Quartier").transform.Find("Arbres"); var l = JsonUtility.FromJson<PlanQ>(System.IO.File.ReadAllText(QU + "quartier.json")).arbres; for (int i = 0; i < l.Length; i++) { var t = ta.GetChild(i); t.position = new Vector3(l[i].x, -.15f, l[i].z); t.localScale = Vector3.one * l[i].e; }
        V("arbres hors des murs", l.Length == ta.childCount && !l.Any(a => a.x > -15 && a.x < 13 && a.z < 6 && a.z > -12.4f - 5.2f * a.e && a.z > -13 - 5.2f * a.e && a.z < -12), $"{l.Length} arbres");
    }

    public static void Jeu()
    {
        F = new Fiche { dossier = "18-Batiment" }; var scene = EditorSceneManager.OpenScene(SCENE); foreach (var v in Object.FindObjectsByType<Joueur>(FindObjectsSortMode.None)) Object.DestroyImmediate(v.gameObject);
        ReposerArbres();
        foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.gameObject.SetActive(false);
        { var hl = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).First(l => l.name == "Soleil").GetComponent<HDAdditionalLightData>(); hl.shadowResolution.useOverride = true; hl.shadowResolution.@override = 2048; hl.slopeBias = .2f; EditorUtility.SetDirty(hl); }
        var j = new GameObject("Joueur"); j.transform.SetPositionAndRotation(W(8.3f, 8.0f), Quaternion.Euler(0, 45, 0)); var cc = j.AddComponent<CharacterController>(); cc.radius = .22f; cc.height = 1.75f; cc.center = Vector3.up * .875f; cc.stepOffset = .15f; cc.skinWidth = .02f;
        var t = new GameObject("Tete"); t.transform.SetParent(j.transform, false); t.transform.localPosition = Vector3.up * 1.62f; t.tag = "MainCamera"; var cam = t.AddComponent<Camera>(); cam.fieldOfView = 62; cam.nearClipPlane = .03f; cam.farClipPlane = 600; var hd = t.AddComponent<HDAdditionalCameraData>(); hd.antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing; t.AddComponent<AudioListener>();
        var jo = j.AddComponent<Joueur>(); jo.tete = t.transform; var m = j.AddComponent<Main>(); m.oeil = cam; j.AddComponent<MesureClub>(); j.AddComponent<EssaiClub>(); j.AddComponent<EssaiPrologue>(); j.AddComponent<EssaiCalme>(); var af = j.AddComponent<Affichage>(); af.main = m; Relier(); Histoire(m, af); PoserEcrans(j, jo, m, af);
        V("scène de jeu", Object.FindObjectsByType<Branchement>(FindObjectsSortMode.None).Length == 49, $"{Object.FindObjectsByType<Branchement>(FindObjectsSortMode.None).Length} cordons manipulables sur 49 attendus (22 postes, 27 au bac)"); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        if (System.Environment.GetEnvironmentVariable("SANS_EXE") == "1") { Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3); return; }
        ScenesDuJeu(); bool essai = System.Environment.GetEnvironmentVariable("ESSAI") == "1"; string sortie = essai ? "Builds/Essai" : System.Environment.GetEnvironmentVariable("PROFILEUR") == "1" ? "Builds/Mesure" : "Builds/Club"; System.IO.Directory.CreateDirectory(sortie); var cible = UnityEditor.Build.NamedBuildTarget.Standalone; PlayerSettings.SetScriptingBackend(cible, essai ? ScriptingImplementation.Mono2x : ScriptingImplementation.IL2CPP); /* essai : compilation rapide, jamais pour mesurer */
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = EditorBuildSettings.scenes.Select(x => x.path).ToArray(), locationPathName = sortie + "/IST Network Lab.exe", target = BuildTarget.StandaloneWindows64, options = System.Environment.GetEnvironmentVariable("PROFILEUR") == "1" ? BuildOptions.Development : BuildOptions.None }); V("exécutable", r.summary.result == BuildResult.Succeeded, $"{r.summary.totalSize / 1e6:F0} Mo, {r.summary.totalErrors} erreurs"); Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }
}
