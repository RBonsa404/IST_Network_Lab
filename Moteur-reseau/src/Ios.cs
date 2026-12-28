using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Reseau
{
    /// Console d'un équipement Cisco : modes, abréviations, aide avec ?, complétion, messages d'erreur, configuration en cours et de démarrage.
    public partial class Ios
    {
        public enum Mode { User, Priv, Config, If, Range, SousIf, Vlan, Ligne, Router, Dhcp, AclStd, AclExt, Isakmp, Jeu, Ipsec, Wlan, Politique, Etiquette }
        public readonly Cisco ap; public Mode mode = Mode.User; public readonly StringBuilder sortie = new(); public readonly List<string> histoire = new(); List<Interf> ifs = new(); int vlanC; Cisco.Ligne ligneC; Acl aclC; Reserve resC; public bool ferme, distante; Interf If => ifs[0]; Switch Sw => ap as Switch; bool muet;
        /// Question en attente : la prochaine ligne y répond. masque : la saisie ne s'affiche pas (mot de passe).
        public Action<string> attente; public string invite; public bool masque; public List<Etape> trajet; public event Action<string> Fait; // Fait : commande acceptée, forme complète
        public Ios(Cisco a, bool distant = false) { ap = a; distante = distant; Grammaire(); a.journal += Journal; Entree(); }
        public void Quitter() { ap.journal -= Journal; ferme = true; }
        void Journal(string m) { if (!muet && !distante && ap.Allume) sortie.Append($"\n*{ap.sim.heure.ToString("MMM d HH:mm:ss.fff", System.Globalization.CultureInfo.InvariantCulture)}: {m}\n"); }
        void Entree() { if (ap.banniere != null) L(ap.banniere); var l = distante ? ap.vty : ap.console; if (!distante && (l.login || l.local)) Authentifier(l); }
        void Authentifier(Cisco.Ligne l)
        {
            L(""); L("User Access Verification"); L(""); int n = 0; void Mdp() => Poser("Password: ", true, m => { if (m == l.mdp) return; if (++n >= 3) { L("% Bad passwords"); Mdp(); n = 0; } else Mdp(); }); void Compte() { string u = null; Poser("Username: ", false, x => { u = x; Poser("Password: ", true, m => { if (ap.comptes.TryGetValue(u, out var c) && c.mdp == m) { if (c.niv == 15) mode = Mode.Priv; } else { L("% Login invalid"); L(""); Compte(); } }); }); } if (l.local) Compte(); else if (l.mdp != null) Mdp(); else { L("Password required, but none set"); ferme = distante; }
        }
        void Poser(string q, bool cache, Action<string> f) { invite = q; masque = cache; attente = f; }
        void L(string s) => sortie.Append(s).Append('\n');
        public string Prompt => attente != null ? invite : ap.nom + mode switch { Mode.User => ">", Mode.Priv => "#", Mode.Config => "(config)#", Mode.If => "(config-if)#", Mode.Range => "(config-if-range)#", Mode.SousIf => "(config-subif)#", Mode.Vlan => "(config-vlan)#", Mode.Ligne => "(config-line)#", Mode.Router => "(config-router)#", Mode.Dhcp => "(dhcp-config)#", Mode.AclStd => "(config-std-nacl)#", Mode.Isakmp => "(config-isakmp)#", Mode.Jeu => "(cfg-crypto-trans)#", Mode.Ipsec => "(ipsec-profile)#", Mode.Wlan => "(config-wlan)#", Mode.Politique => "(config-wireless-policy)#", Mode.Etiquette => "(config-policy-tag)#", _ => "(config-ext-nacl)#" };
        /// Rend et vide ce que la console a écrit.
        /// La session où l'on tape vraiment : au bout des SSH ouverts l'un dans l'autre.
        public Ios Devant => distant != null ? distant.Devant : this;
        public string Lire() { if (distant != null) sortie.Append(distant.Lire()); var s = sortie.ToString(); sortie.Clear(); return s; }
        public string Faire(params string[] l) { foreach (var x in l) Taper(x); return Lire(); }

        // ================================================================ grammaire
        class Noeud { public string mot, aide; public readonly List<Noeud> suite = new(); public Action<List<string>> fin; public bool Param => mot[0] == '<'; }
        readonly Dictionary<Mode, Noeud> racines = new(); static readonly Mode[] Exec = { Mode.User, Mode.Priv }, Conf = { Mode.Config }, Ifs = { Mode.If, Mode.Range, Mode.SousIf };
        /// Mots séparés par des espaces ; <X> est un paramètre ; « mot|aide » donne l'aide.
        void D(Mode[] ms, string motif, string aide, Action<List<string>> f) { foreach (var m in ms) { if (!racines.TryGetValue(m, out var n)) racines[m] = n = new Noeud { mot = "" }; var q = motif.Split(' '); for (int i = 0; i < q.Length; i++) { var s = n.suite.FirstOrDefault(x => x.mot == q[i]); if (s == null) { n.suite.Add(s = new Noeud { mot = q[i], aide = Aides.TryGetValue(q[i], out var a) ? a : null }); } n = s; if (i == q.Length - 1) { n.fin = f; if (aide != null) n.aide = aide; } } } }
        void D(Mode m, string motif, string aide, Action<List<string>> f) => D(new[] { m }, motif, aide, f);
        static bool Convient(string mot, string e) { if (mot[0] != '<') return mot.StartsWith(e, StringComparison.OrdinalIgnoreCase); switch (mot) { case "<A.B.C.D>": return Ip.Lire(e, out _); case "<X:X>": return Ip6.Lire(e, out _); case "<X:X/P>": return Ip6.LirePrefixe(e, out _, out _); case "<MOT>": case "<LIGNE>": return true; case "<PLAGE>": return e.All(c => char.IsDigit(c) || c is ',' or '-'); case "<IF>": return Interface(e, out _, out _); } if (mot.Contains('-') && char.IsDigit(mot[1])) { var q = mot.Trim('<', '>').Split('-'); return long.TryParse(e, out var v) && v >= long.Parse(q[0]) && v <= long.Parse(q[1]); } return false; }
        static readonly string[] Types = { "GigabitEthernet", "FastEthernet", "TenGigabitEthernet", "Vlan", "Loopback", "Port-channel", "Tunnel" };
        public static bool Interface(string e, out string type, out string num) { type = num = null; int k = 0; while (k < e.Length && (char.IsLetter(e[k]) || e[k] == '-' && k > 0 && !char.IsDigit(e[Math.Min(k + 1, e.Length - 1)]))) k++; if (k == 0 || k == e.Length) return false; string t = e[..k]; var c = Types.Where(x => x.StartsWith(t, StringComparison.OrdinalIgnoreCase)).ToList(); if (c.Count == 0) return false; num = e[k..]; if (!num.All(x => char.IsDigit(x) || x is '/' or '.')) return false; type = c[0]; return true; }
        /// Découpe en mots avec leur position ; « gi 1/0/1 » et « vlan 10 » après interface ne font qu'un mot.
        static List<(string m, int p)> Mots(string s) { var l = new List<(string, int)>(); int i = 0; while (i < s.Length) { while (i < s.Length && s[i] == ' ') i++; if (i >= s.Length) break; int d = i; while (i < s.Length && s[i] != ' ') i++; l.Add((s[d..i], d)); } return l; }

        // resultat : 0 trouvé, 1 inconnu (position), 2 incomplet, 3 ambigu
        int Chercher(Noeud r, List<(string m, int p)> mots, out Noeud fin, out List<string> args, out string forme, out int pos)
        {
            fin = r; args = new(); forme = ""; pos = 0; int k = 0;
            while (k < mots.Count)
            {
                var (e, p) = mots[k]; pos = p; var ex = fin.suite.Where(x => !x.Param && x.mot.Equals(e, StringComparison.OrdinalIgnoreCase)).ToList(); var c = ex.Count > 0 ? ex : fin.suite.Where(x => !x.Param && Convient(x.mot, e)).ToList();
                if (c.Count > 1) return 3; if (c.Count == 1) { fin = c[0]; forme += (forme == "" ? "" : " ") + fin.mot; k++; continue; }
                var ligne = fin.suite.FirstOrDefault(x => x.mot == "<LIGNE>"); if (ligne != null) { string t = string.Join(" ", mots.Skip(k).Select(x => x.m)); fin = ligne; args.Add(t); forme += " " + t; return 0; }
                var pi = fin.suite.FirstOrDefault(x => x.mot == "<IF>"); if (pi != null) { string t = e; int n = 1; if (!t.Any(char.IsDigit) && k + 1 < mots.Count) { t += mots[k + 1].m; n = 2; } if (Interface(t, out var ty, out var nu)) { fin = pi; args.Add(ty + nu); forme += " " + ty + nu; k += n; continue; } if (n == 1 && !e.Any(char.IsDigit) && Types.Any(x => x.StartsWith(e, StringComparison.OrdinalIgnoreCase))) return 2; }
                var pr = fin.suite.FirstOrDefault(x => x.Param && x.mot != "<IF>" && Convient(x.mot, e)); if (pr == null) return 1; fin = pr; args.Add(e); forme += " " + e; k++;
            }
            return fin.fin != null ? 0 : 2;
        }
        Noeud Racine(Mode m) => racines[m];
        public void Taper(string s)
        {
            if (distant != null) { distant.Taper(s); sortie.Append(distant.Lire()); if (distant.ferme) { distant = null; L("\n[Connection closed by foreign host]"); } return; } // la session ouverte vers un autre appareil reçoit tout
            if (!ap.Allume || ferme) return; if (attente != null) { var f = attente; attente = null; invite = null; masque = false; f(s); return; }
            s = s.TrimEnd(); if (s.Trim() == "" || s.TrimStart()[0] == '!') return; histoire.Add(s.Trim()); if (s.Contains('|')) { var (a, b) = (s[..s.IndexOf('|')], s[(s.IndexOf('|') + 1)..].Trim()); Tuyau(a, b); return; } Executer(s, mode);
        }
        void Tuyau(string cmd, string filtre) { var garde = sortie.ToString(); sortie.Clear(); Executer(cmd, mode); var l = sortie.ToString().Split('\n').ToList(); sortie.Clear(); sortie.Append(garde); var q = filtre.Split(new[] { ' ' }, 2); string m = q.Length > 1 ? q[1] : ""; if (q[0] != "" && "include".StartsWith(q[0])) l = l.Where(x => x.Contains(m)).ToList(); else if (q[0] != "" && "exclude".StartsWith(q[0])) l = l.Where(x => !x.Contains(m)).ToList(); else if (q[0] != "" && "begin".StartsWith(q[0])) l = l.SkipWhile(x => !x.Contains(m)).ToList(); else if (q[0] != "" && "section".StartsWith(q[0])) { var g = new List<string>(); bool d = false; foreach (var x in l) { if (!x.StartsWith(" ")) d = x.Contains(m); if (d) g.Add(x); } l = g; } foreach (var x in l) if (x != "") L(x); }
        void Executer(string s, Mode m)
        {
            var mots = Mots(s); if (mots.Count == 0) return; if (m >= Mode.Config && "do".Equals(mots[0].m, StringComparison.OrdinalIgnoreCase) && mots.Count > 1) { Executer(new string(' ', mots[1].p) + s[mots[1].p..], Mode.Priv); return; }
            int r = Chercher(Racine(m), mots, out var n, out var a, out var forme, out int pos); if (r != 0 && m > Mode.Config) { int r2 = Chercher(Racine(Mode.Config), mots, out var n2, out var a2, out var f2, out int p2); if (r2 == 0 || r == 1 && p2 > pos) (r, n, a, forme, pos) = (r2, n2, a2, f2, p2); }
            if (r == 0) { n.fin(a); Fait?.Invoke(forme); return; }
            if (r == 3) { L($"% Ambiguous command:  \"{s.Trim()}\""); return; } if (r == 2) { L("% Incomplete command."); return; }
            if (m <= Mode.Priv && mots.Count == 1) { if (Adresse(mots[0].m)) return; if (m == Mode.User && Racine(Mode.Priv).suite.All(x => !Convient(x.mot, mots[0].m))) { Traduire(mots[0].m); return; } if (m == Mode.Priv) { Traduire(mots[0].m); return; } }
            L(new string(' ', (Prompt.Length + pos)) + "^"); L("% Invalid input detected at '^' marker."); L("");
        }
        bool Adresse(string m) => false; public bool rechercheNom = true;
        /// Le piège classique : un mot inconnu est pris pour un nom de machine.
        void Traduire(string m) { if (!rechercheNom) { L($"% Unknown command or computer name, or unable to find computer address"); return; } L($"Translating \"{m}\"...domain server (255.255.255.255)"); L("% Unknown command or computer name, or unable to find computer address"); }

        /// Aide de « ? » : les suites possibles de ce qui est déjà tapé.
        public string Aide(string s)
        {
            var o = new StringBuilder(); bool colle = s.Length > 0 && s[^1] != ' '; var mots = Mots(s); string bout = colle && mots.Count > 0 ? mots[^1].m : ""; if (colle && mots.Count > 0) mots.RemoveAt(mots.Count - 1); var l = new List<Noeud>(); foreach (var m in mode > Mode.Config ? new[] { mode, Mode.Config } : new[] { mode }) { if (m != mode && mots.Count == 0 && bout == "") break; int r = Chercher(Racine(m), mots, out var n, out _, out _, out _); if (r is 1 or 3) continue; foreach (var x in n.suite) if (l.All(y => y.mot != x.mot)) l.Add(x); if (!colle && n.fin != null && mots.Count > 0) l.Add(new Noeud { mot = "<cr>", aide = "" }); if (l.Count > 0) break; }
            if (colle) { var c = l.Where(x => !x.Param && x.mot.StartsWith(bout, StringComparison.OrdinalIgnoreCase)).Select(x => x.mot).OrderBy(x => x).ToList(); if (c.Count == 0) return "% Unrecognized command\n"; return string.Join("  ", c) + "\n"; } if (l.Count == 0) return "% Unrecognized command\n";
            int w = Math.Max(14, l.Max(x => Montrer(x.mot).Length) + 2); foreach (var x in l.OrderBy(x => x.mot == "<cr>" ? 2 : x.Param ? 0 : 1).ThenBy(x => x.mot)) o.Append("  " + Montrer(x.mot).PadRight(w) + (x.aide ?? "") + "\n"); return o.ToString();
        }
        static string Montrer(string m) => m switch { "<MOT>" => "WORD", "<LIGNE>" => "LINE", "<A.B.C.D>" => "A.B.C.D", "<X:X>" => "X:X:X:X::X", "<X:X/P>" => "X:X:X:X::X/<0-128>", "<IF>" => "GigabitEthernet, Vlan, Loopback, Port-channel", "<PLAGE>" => "WORD", _ => m };
        /// Touche Tab : complète le dernier mot s'il est seul possible.
        public string Completer(string s) { if (s.Length == 0 || s[^1] == ' ') return s; var mots = Mots(s); string b = mots[^1].m; mots.RemoveAt(mots.Count - 1); foreach (var m in mode > Mode.Config ? new[] { mode, Mode.Config } : new[] { mode }) { if (Chercher(Racine(m), mots, out var n, out _, out _, out _) is 1 or 3) continue; var c = n.suite.Where(x => !x.Param && x.mot.StartsWith(b, StringComparison.OrdinalIgnoreCase)).ToList(); if (c.Count == 1) return s[..^b.Length] + c[0].mot + " "; if (c.Count > 1) return s; } return s; }
        /// Touches Ctrl+Z et la commande end.
        public void Fin() { if (mode > Mode.Priv) { mode = Mode.Priv; ap.journal?.Invoke("%SYS-5-CONFIG_I: Configured from console by console"); } }

        static readonly Dictionary<string, string> Aides = new() { ["ipv6"] = "Global IPv6 configuration commands", ["tunnel"] = "Protocol-over-protocol tunneling", ["wlan"] = "Configure WLAN parameters", ["wireless"] = "Configure wireless parameters", ["security"] = "Configure the security policy for a WLAN", ["auto"] = "Configure Automation", ["<X:X>"] = "IPv6 address", ["<X:X/P>"] = "IPv6 prefix", ["show"] = "Show running system information", ["ip"] = "Global IP configuration subcommands", ["no"] = "Negate a command or set its defaults", ["interface"] = "Select an interface to configure", ["switchport"] = "Set switching mode characteristics", ["spanning-tree"] = "Spanning Tree Subsystem", ["line"] = "Configure a terminal line", ["access-list"] = "Add an access list entry", ["router"] = "Enable a routing process", ["copy"] = "Copy from one file to another", ["clear"] = "Reset functions", ["crypto"] = "Encryption module", ["access"] = "Set access mode characteristics of the interface", ["trunk"] = "Set trunking characteristics of the interface", ["vlan"] = "VLAN commands", ["address"] = "IP address", ["route"] = "Establish static routes", ["dhcp"] = "Configure DHCP server and relay parameters", ["nat"] = "NAT configuration commands", ["<IF>"] = "Interface name", ["<A.B.C.D>"] = "IP address or mask", ["<1-4094>"] = "VLAN ID", ["enable"] = "Modify enable password parameters", ["permit"] = "Specify packets to forward", ["deny"] = "Specify packets to reject", ["any"] = "Any host", ["host"] = "A single host", ["standby"] = "HSRP interface configuration commands", ["port-security"] = "Security related command", ["mode"] = "Set trunking mode of the interface", ["running-config"] = "Current operating configuration", ["startup-config"] = "Contents of startup configuration" };
    }
}
