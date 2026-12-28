// Lanceur : choisit la version du jeu qui convient à la machine (complète ou légère), puis s'efface.
using System; using System.Diagnostics; using System.IO; using System.Text; using System.Text.RegularExpressions; using System.Runtime.InteropServices; using Microsoft.Win32;
using System.Reflection;
[assembly: AssemblyTitle("IST Network Lab")] [assembly: AssemblyProduct("IST Network Lab")] [assembly: AssemblyCompany("DEDSEC TECHNOLOGIES")] [assembly: AssemblyVersion("0.9.0.0")] [assembly: AssemblyFileVersion("0.9.0.0")]
static class Lanceur
{
    [StructLayout(LayoutKind.Sequential)] class Memoire { public uint taille = 64, charge; public ulong total, libre, a, b, c, d, e; }
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx([In, Out] Memoire m);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int MessageBox(IntPtr h, string t, string titre, uint type);

    /// Même règle que Reglages.Conseil() dans le jeu : 0 bas, 1 moyen, 2 élevé, 3 ultra. La meilleure carte du PC compte.
    static int Conseil(StringBuilder journal)
    {
        var me = new Memoire(); GlobalMemoryStatusEx(me); long ram = (long)(me.total >> 20); int mieux = 0; journal.AppendLine("Mémoire " + ram + " Mo");
        using (var c = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}")) if (c != null) foreach (var n in c.GetSubKeyNames())
        {
            if (!Regex.IsMatch(n, @"^\d{4}$")) continue; try { using (var k = c.OpenSubKey(n)) {
                string g = (k.GetValue("DriverDesc") as string ?? "").ToLowerInvariant(); object q = k.GetValue("HardwareInformation.qwMemorySize"); long v = q is long ? (long)q >> 20 : 0; bool integree = g.Contains("intel") && !g.Contains("arc") || g.Contains("radeon(tm) graphics") || g.Contains("vega") || g.Contains("microsoft basic");
                int r = integree || v < 1500 || ram < 6000 ? 0 : v < 2800 ? 1 : v < 5500 ? 2 : 3; journal.AppendLine(g + " : " + v + " Mo, niveau " + r); if (r > mieux) mieux = r; } } catch { }
        }
        return mieux;
    }
    static int Lire(string t, string nom, int defaut) { var m = Regex.Match(t, "\"" + nom + "\"\\s*:\\s*(-?\\d+)"); return m.Success ? int.Parse(m.Groups[1].Value) : defaut; }

    static int Main(string[] args)
    {
        string ici = AppDomain.CurrentDomain.BaseDirectory, bas = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), @"AppData\LocalLow\DEDSEC TECHNOLOGIES\IST Network Lab"); var j = new StringBuilder(); int niveau = -1, rendu = -1;
        try { string f = Path.Combine(bas, "reglages.json"); if (File.Exists(f)) { string t = File.ReadAllText(f); niveau = Lire(t, "niveau", -1); rendu = Lire(t, "rendu", -1); } } catch { }
        bool complet = rendu >= 0 ? rendu == 1 : Conseil(j) >= 1; /* la complète dès qu'une carte a sa propre mémoire : elle se règle seule sur le PC */ j.AppendLine("Réglage gardé : niveau " + niveau + ", version " + rendu + ". Version lancée : " + (complet ? "complète" : "légère"));
        string a = Path.Combine(ici, complet ? "Complet" : "Leger", "IST Network Lab.exe"), b = Path.Combine(ici, complet ? "Leger" : "Complet", "IST Network Lab.exe"); string exe = File.Exists(a) ? a : b;
        try { Directory.CreateDirectory(bas); File.WriteAllText(Path.Combine(bas, "lanceur.txt"), j.ToString(), Encoding.UTF8); } catch { }
        if (Array.IndexOf(args, "-dire") >= 0) return complet ? 11 : 10; // contrôle : dit le choix sans lancer
        if (!File.Exists(exe)) { MessageBox(IntPtr.Zero, "Les fichiers du jeu sont introuvables. Gardez les dossiers « Complet » et « Leger » à côté de ce lanceur.", "IST Network Lab", 0x10); return 1; }
        var sb = new StringBuilder(); foreach (var x in args) sb.Append('"').Append(x.Replace("\"", "\\\"")).Append("\" "); Process.Start(new ProcessStartInfo(exe, sb.ToString().Trim()) { WorkingDirectory = Path.GetDirectoryName(exe), UseShellExecute = false }); return 0;
    }
}
