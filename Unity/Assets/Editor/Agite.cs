using System.Linq; using System.Text; using Unity.Mathematics; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using Random = UnityEngine.Random;
/// Cordon tenu par un bout, dans le vide : combien de temps bouge-t-il, et qu'est-ce qui l'entretient ?
public static partial class EssaiCable
{
    static string Pendu(string nom, float longueur, System.Action<CableSouple> regle, bool tenirChaquePas, bool ceder, float dtp = .02f, float penche = 0)
    {
        var c = new GameObject("essai").AddComponent<CableSouple>(); c.longueur = longueur; const string S = "Assets/Equipements/01-Cordon-Legrand-051762/"; c.gaine = AssetDatabase.LoadAssetAtPath<Material>(S + "Materiaux/Gaine.mat"); Transform B() => ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(S + "Connecteur_051762.prefab"), c.transform)).transform; c.boutA = B(); c.boutB = B(); regle(c);
        var o = new Vector3(0, 10, 0); c.Poser(Enumerable.Range(0, 100).Select(i => o + new Vector3(0, 0, -longueur * i / 99f)).ToArray(), Vector3.up, Vector3.up); var pa = c.boutA.position; var ra = c.boutA.rotation * Quaternion.Euler(penche, 0, 0); c.Tenir(0, pa, ra); c.Ceder(0, ceder); c.Promener(0, ceder); Physics.SyncTransforms(); var s = new StringBuilder(nom + " : "); float m = 0, e0 = 0; int n = Mathf.RoundToInt(8 / dtp), par = Mathf.RoundToInt(1 / dtp);
        for (int i = 1; i <= n; i++) { if (tenirChaquePas) c.Tenir(0, pa, ra); c.Pas(dtp); m = Mathf.Max(m, c.Fige ? 0 : c.VitesseMax); if (i % par == 0) { s.Append($"{m * 100:F0} "); m = 0; } }
        { var P = c.Points; Vector3 r = Vector3.zero; s.Append(" plis"); for (int i = 1; i < 26; i++) { Vector3 k = Vector3.Cross(((Vector3)(P[i] - P[i - 1])).normalized, ((Vector3)(P[i + 1] - P[i])).normalized); if (r == Vector3.zero) r = k; s.Append($" {k.magnitude * Mathf.Rad2Deg * Mathf.Sign(Vector3.Dot(k, r)):F0}"); } s.Append(" "); } s.Append(c.Fige ? "figé" : "bouge"); s.Append($", {c.MsCalcul / c.Demis:F3} ms"); s.Append($", refaits {CableSouple.Traversees}, reprises {CableSouple.Reprises}"); Object.DestroyImmediate(c.gameObject); return s.ToString();
    }
    /// Après sept secondes : quel point bouge encore, de combien, et la main ou la fiche libre avec lui ?
    static void Trace(float longueur, float penche, bool ceder)
    {
        var c = new GameObject("essai").AddComponent<CableSouple>(); c.longueur = longueur; const string S = "Assets/Equipements/01-Cordon-Legrand-051762/"; c.gaine = AssetDatabase.LoadAssetAtPath<Material>(S + "Materiaux/Gaine.mat"); Transform B() => ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(S + "Connecteur_051762.prefab"), c.transform)).transform; c.boutA = B(); c.boutB = B();
        var o = new Vector3(0, 10, 0); c.Poser(Enumerable.Range(0, 100).Select(i => o + new Vector3(0, 0, -longueur * i / 99f)).ToArray(), Vector3.up, Vector3.up); var pa = c.boutA.position; var ra = c.boutA.rotation * Quaternion.Euler(penche, 0, 0); c.Tenir(0, pa, ra); c.Ceder(0, ceder); c.Promener(0, ceder); Physics.SyncTransforms();
        var fv = typeof(CableSouple).GetField("v", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance); for (int i = 0; i < 350; i++) { c.Tenir(0, pa, ra); c.Pas(.02f); } var s = new StringBuilder($"TRACE L {longueur:F2} {penche}° cède {ceder}\n"); int N = c.Points.Length;
        for (int i = 0; i < 14; i++)
        {
            var av = c.Points.ToArray(); var ma = c.boutA.position; var qb = c.boutB.rotation; var xb = c.boutB.position; c.Tenir(0, pa, ra); c.Pas(.02f); var v = (Unity.Collections.NativeArray<float3>)fv.GetValue(c); int k = 0, kd = 0; for (int n = 1; n < N - 1; n++) { if (math.length(v[n]) > math.length(v[k])) k = n; if (math.distance(av[n], c.Points[n]) > math.distance(av[kd], c.Points[kd])) kd = n; }
            float L = 0; for (int n = 1; n < N; n++) L += math.distance(c.Points[n], c.Points[n - 1]);
            s.Append($"CORDON  vmax {c.VitesseMax * 100:F1} cm/s ; point {k}/{N} v {math.length(v[k]) * 100:F1} ({v[k].x * 100:F0},{v[k].y * 100:F0},{v[k].z * 100:F0}) ; déplacé le plus {kd} de {math.distance(av[kd], c.Points[kd]) * 1000:F2} mm ; main {(c.boutA.position - ma).magnitude * 1000:F2} mm ; fiche {(c.boutB.position - xb).magnitude * 1000:F2} mm tourne {Quaternion.Angle(qb, c.boutB.rotation):F2}° ; longueur {L / longueur:F5}\n");
        }
        Debug.Log(s); Object.DestroyImmediate(c.gameObject);
    }
    /// Un bout fixé, l'autre promené vivement entre des poses au hasard, puis immobile : reprises du calcul, et plis restants.
    static void Tirer(string nom, System.Action<CableSouple> regle)
    {
        Random.InitState(7); int rep = 0, casse = 0, agite = 0; float pire = 0, pireRepos = 0; double ms = 0; int nd = 0;
        for (int essai = 0; essai < 24; essai++)
        {
            float longueur = essai % 2 == 0 ? .4107f : .9107f; var c = new GameObject("essai").AddComponent<CableSouple>(); c.longueur = longueur; const string S = "Assets/Equipements/01-Cordon-Legrand-051762/"; c.gaine = AssetDatabase.LoadAssetAtPath<Material>(S + "Materiaux/Gaine.mat"); Transform B() => ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(S + "Connecteur_051762.prefab"), c.transform)).transform; c.boutA = B(); c.boutB = B(); regle(c);
            var o = new Vector3(0, 10, 0); c.Poser(Enumerable.Range(0, 100).Select(i => { float a = Mathf.PI * i / 99f; return o + new Vector3(Mathf.Cos(a), -Mathf.Sin(a), 0) * longueur / Mathf.PI; }).ToArray(), Vector3.forward, Vector3.forward); Physics.SyncTransforms(); var pa = c.boutA.position; var ra = c.boutA.rotation; CableSouple.Traversees = CableSouple.Reprises = 0; c.Ceder(1, true); c.Promener(1, true); var x = c.boutB.position; var q = c.boutB.rotation;
            for (int k = 0; k < 5; k++) { x = pa + Random.onUnitSphere * Random.Range(.25f, 1.05f) * longueur; q = Random.rotation; int n = k == 4 ? 200 : 40; for (int i = 0; i < n; i++) { c.Tenir(0, pa, ra); c.Tenir(1, x, q); c.Pas(.02f); float m = Pli(c); pire = Mathf.Max(pire, m); if (k == 4 && i == n - 1) { pireRepos = Mathf.Max(pireRepos, m); if (m > 30) casse++; if (c.VitesseMax > .05f && !c.Fige) agite++; } } }
            rep += CableSouple.Reprises; ms += c.MsCalcul; nd += c.Demis; Object.DestroyImmediate(c.gameObject);
        }
        Debug.Log($"CORDON {nom} : reprises {rep}, pli par maillon : pire {pire:F0}°, au repos {pireRepos:F0}° (limite 23°), cassés {casse}/24, agités {agite}/24, {ms / nd:F2} ms");
    }
    static float Pli(CableSouple c) { var p = c.Points; float m = 0; for (int i = 1; i < p.Length - 1; i++) m = Mathf.Max(m, Vector3.Angle(p[i] - p[i - 1], p[i + 1] - p[i])); return m; }
    public static void Agite()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); void D(string x) => Debug.Log("CORDON " + x + " (cm/s, seconde par seconde)");
        foreach (int sp in new[] { 12, 8, 6, 4 }) { Tirer($"sous-pas {sp}", c => c.sousPas = sp); D(Pendu($"L .91 sous-pas {sp}", .9107f, c => c.sousPas = sp, true, true, .02f, 40)); D(Pendu($"L 1.91 sous-pas {sp}", 1.9107f, c => c.sousPas = sp, true, true, .02f, 40)); }
        EditorApplication.Exit(0);
    }
}
