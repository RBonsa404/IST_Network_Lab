using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Reseau
{
    /// Invite de commandes d'un poste Windows : ipconfig, ping, tracert, arp, ssh, telnet.
    public partial class Invite
    {
        public readonly Poste p; readonly StringBuilder o = new(); public readonly List<string> histoire = new(); public Ios distant; public List<Etape> trajet; public event Action<string> Fait; public readonly HashSet<uint> reussis = new(), rates = new(); // adresses qui ont répondu ou non au dernier ping
        public Invite(Poste p) { this.p = p; L("Microsoft Windows [version 10.0.26100]\n(c) Microsoft Corporation. Tous droits réservés.\n"); }
        void L(string s) => o.Append(s).Append('\n');
        public string Prompt => distant != null ? distant.Devant.Prompt : attente != null ? "Clé de sécurité réseau : " : p is Telephone tl ? $"Poste {tl.numero}. Numéro à appeler : " : @"C:\Users\club>"; public bool Masque => distant != null && distant.Devant.masque || attente != null;
        public string Lire() { var s = o.ToString(); o.Clear(); return s; }
        public string Faire(params string[] l) { foreach (var x in l) Taper(x); return Lire(); }
        public string Aide(string s) => distant?.Devant.Aide(s) ?? ""; public string Completer(string s) => distant?.Devant.Completer(s) ?? s;
        public void Taper(string s)
        {
            if (distant != null) { distant.Taper(s); o.Append(distant.Lire()); if (distant.ferme) { distant = null; L("\nConnexion fermée."); } return; }
            if (attente != null) { var f = attente; attente = null; f(s); return; } s = s.Trim(); if (s == "") return; if (Telephoner(s)) return; histoire.Add(s); var q = s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); var c = q[0].ToLowerInvariant(); if (c.EndsWith(".exe")) c = c[..^4];
            switch (c)
            {
                case "ipconfig": Ipconfig(q.Skip(1).Select(x => x.ToLowerInvariant().Replace('-', '/')).FirstOrDefault()); break;
                case "ping": Ping(q); break; case "tracert": Tracer(q); break; case "arp": Arp(q); break; case "ssh": case "telnet": Distante(c, q); break;
                case "netsh": SansFil(q); break; case "nslookup": Nslookup(q); break; case "curl": Curl(q); break; case "dnscmd": Dnscmd(q); break; case "hostname": L(p.nom); break; case "cls": o.Clear(); o.Append('\f'); break; case "exit": break; case "getmac": L("\nAdresse physique    Nom de transport\n=================== ==================\n" + Mac(p.Carte.mac) + "   " + (p.Carte.Protocole ? "Ethernet" : "Support déconnecté")); break;
                case "help": case "?": L("IPCONFIG   Affiche ou renouvelle l'adresse de la carte réseau.\nPING       Vérifie qu'une machine répond.\nTRACERT    Montre les routeurs traversés.\nARP        Affiche les adresses physiques connues.\nSSH        Ouvre une session chiffrée sur un équipement.\nNSLOOKUP   Demande l'adresse d'un nom.\nCURL       Demande une page web.\nNETSH      Montre et rejoint les réseaux sans fil.\nTELNET     Ouvre une session en clair sur un équipement.\nHOSTNAME   Affiche le nom de ce poste.\nCLS        Efface l'écran."); break;
                default: L($"'{q[0]}' n'est pas reconnu en tant que commande interne\nou externe, un programme exécutable ou un fichier de commandes.\n"); return;
            }
            Fait?.Invoke(s);
        }
        static string Mac(string m) { var h = m.Replace(".", "").ToUpperInvariant(); return string.Join("-", Enumerable.Range(0, 6).Select(k => h.Substring(k * 2, 2))); }
        static string Ligne(string n, string v) => "   " + Points(n) + ": " + v; static string Points(string n) { var b = new StringBuilder(n); while (b.Length < 38) b.Append(b.Length % 2 == 0 ? ' ' : '.'); return b.ToString(); }
        void Ipconfig(string a)
        {
            var i = p.Carte; if (a is "/release") { if (!i.dhcp) { L("\nL'opération a échoué : l'adresse de cette carte est fixe.\n"); return; } i.ip = i.masque = p.passerelle = p.dns = 0; p.sim.version++; } else if (a is "/renew") { if (!i.dhcp) { L("\nL'opération a échoué : l'adresse de cette carte est fixe.\n"); return; } if (!i.Protocole) { L("\nAucune opération ne peut être effectuée sur Ethernet lorsque son média est déconnecté.\n"); return; } trajet = new(); if (!p.Demander(trajet)) { p.sim.Avancer(10); L("\nUne erreur s'est produite lors du renouvellement de l'interface Ethernet :\nimpossible de contacter votre serveur DHCP. La requête a dépassé le délai.\n"); return; } } else if (a != null && a != "/all") { L("\nErreur : commande non reconnue ou incomplète.\n"); return; }
            L("\nConfiguration IP de Windows\n"); bool t = a == "/all"; if (t) L(Ligne("Nom de l'hôte", p.nom) + "\n"); L("\nCarte Ethernet Ethernet :\n"); if (!i.Protocole) { L(Ligne("Statut du média", "Média déconnecté")); if (t) L(Ligne("Adresse physique", Mac(i.mac))); L(""); return; }
            if (t) { L(Ligne("Adresse physique", Mac(i.mac))); L(Ligne("DHCP activé", i.dhcp ? "Oui" : "Non")); } bool auto = i.ip >> 16 == 0xA9FE; if (i.ip != 0) { L(Ligne(auto ? "Adresse d'autoconfiguration IPv4" : "Adresse IPv4", Ip.Texte(i.ip) + (t && p.Conflit ? "(en double)" : t ? "(préféré)" : ""))); L(Ligne("Masque de sous-réseau", Ip.Texte(i.masque))); } L(Ligne("Passerelle par défaut", p.passerelle == 0 ? "" : Ip.Texte(p.passerelle))); if (p.Carte.ip6.Count > 0) foreach (var (v, _) in p.Carte.ip6) L(Ligne("Adresse IPv6", v.ToString())); if (p.Carte.v6 && p.sim.appareils.Any(x => x.routage6 || x.interfaces.Any(y => y.ip6.Count > 0)) || p.montrer6) L(Ligne("Adresse IPv6 de liaison locale", p.Carte.Locale6 + "%4")); if (!p.passerelle6.Nul) L(Ligne("Passerelle IPv6", p.passerelle6 + "%4")); if (t && p.dns != 0) L(Ligne("Serveurs DNS", Ip.Texte(p.dns))); L("");
        }
        void Ping(string[] q)
        {
            int n = 4; string cible = null; for (int k = 1; k < q.Length; k++) if (q[k].ToLowerInvariant() is "-n" or "/n" && k + 1 < q.Length) int.TryParse(q[++k], out n); else if (q[k][0] is not ('-' or '/')) cible = q[k]; n = Math.Clamp(n, 1, 20); if (cible == null) { L("\nUtilisation : ping [-n échos] nom_cible\n"); return; }
            if (cible.Contains(':')) { Ping6(cible, n); return; } if (!Ip.Lire(cible, out _) && cible != "localhost" && Traduire(cible, out var nd)) { L($"\nEnvoi d'une requête 'ping' sur {cible} [{Ip.Texte(nd)}]"); cible = Ip.Texte(nd); }
            if (!Ip.Lire(cible == "localhost" ? "127.0.0.1" : cible, out var d)) { L($"La requête Ping n'a pas pu trouver l'hôte {cible}. Vérifiez le nom et essayez à nouveau."); return; }
            L($"\nEnvoi d'une requête 'Ping'  {Ip.Texte(d)} avec 32 octets de données :"); int recu = 0, bons = 0; bool boucle = d >> 24 == 127; for (int k = 0; k < n; k++)
            {
                var tr = new List<Etape>(); uint de = d; var r = boucle ? "ok" : p.Ping(d, out de, 0, tr); if (k == 0 || trajet == null) trajet = tr; switch (r)
                {
                    case "ok": recu++; bons++; L($"Réponse de {Ip.Texte(d)} : octets=32 temps<1ms TTL={(boucle || d == p.Carte.ip ? 128 : 64)}"); break;
                    case "reseau": recu++; L($"Réponse de {Ip.Texte(de)} : Impossible de joindre le réseau de destination."); break;
                    case "voisin": recu++; L($"Réponse de {Ip.Texte(p.Carte.ip)} : Impossible de joindre l'hôte de destination."); break;
                    case "local": L("PING : échec de la transmission. Défaillance générale."); break; default: L("Délai d'attente de la demande dépassé."); break;
                }
                p.sim.Avancer(r == "ok" ? 1 : 4);
            }
            (bons > 0 ? reussis : rates).Add(d); (bons > 0 ? rates : reussis).Remove(d); L($"\nStatistiques Ping pour {Ip.Texte(d)}:\n    Paquets : envoyés = {n}, reçus = {recu}, perdus = {n - recu} (perte {(n - recu) * 100 / n}%),"); if (bons > 0) L("Durée approximative des boucles en millisecondes :\n    Minimum = 0ms, Maximum = 0ms, Moyenne = 0ms"); L("");
        }
        void Tracer(string[] q)
        {
            if (q.Length < 2 || !Ip.Lire(q[^1], out var d)) { L(q.Length < 2 ? "\nUtilisation : tracert nom_cible\n" : $"Impossible de résoudre le nom du système cible {q[^1]}."); return; } L($"\nDétermination de l'itinéraire vers {Ip.Texte(d)} avec un maximum de 30 sauts.\n"); int muets = 0;
            for (int k = 1; k <= 30; k++) { var r = p.Ping(d, out var de, k); if (r is "ok" or "ttl") { muets = 0; L($"{k,3}    <1 ms    <1 ms    <1 ms  {Ip.Texte(de)}"); if (r == "ok") break; } else if (r == "reseau") { L($"{k,3}  {Ip.Texte(de)}  rapports : Impossible de joindre le réseau de destination."); break; } else if (r is "voisin" or "local") { L($"{k,3}  Impossible de joindre l'hôte de destination."); break; } else { L($"{k,3}     *        *        *     Délai d'attente de la demande dépassé."); if (++muets == 3) { L("^C"); return; } } } L("\nItinéraire déterminé.\n");
        }
        void Arp(string[] q)
        {
            var a = q.Length > 1 ? q[1].ToLowerInvariant().Replace('/', '-') : ""; if (a == "-d") { p.arp.Clear(); return; } if (a != "-a") { L("\nARP -a    Affiche les entrées ARP actives.\nARP -d    Efface toutes les entrées.\n"); return; } if (p.arp.Count == 0) { L("Aucune entrée ARP trouvée."); return; } L($"\nInterface : {Ip.Texte(p.Carte.ip)} --- 0x4\n  Adresse Internet      Adresse physique      Type"); foreach (var x in p.arp.OrderBy(x => x.Key)) L($"  {Ip.Texte(x.Key),-21} {Mac(x.Value.mac).ToLowerInvariant(),-21} dynamique"); L("");
        }
        void Distante(string c, string[] q)
        {
            string qui = null, ou = null; for (int k = 1; k < q.Length; k++) if (q[k] == "-l" && k + 1 < q.Length) qui = q[++k]; else if (q[k][0] != '-') { int a = q[k].IndexOf('@'); if (a > 0) { qui = q[k][..a]; ou = q[k][(a + 1)..]; } else ou ??= q[k]; }
            if (ou == null || !Ip.Lire(ou, out var d)) { L(c == "ssh" ? "utilisation : ssh utilisateur@adresse" : "utilisation : telnet adresse"); return; } if (c == "ssh" && qui == null) qui = "club"; var i = Ios.Ouvrir(p, d, c == "ssh" ? 22 : 23, qui, out var m); if (i == null) { L(m.StartsWith("%") ? $"{(c == "ssh" ? $"ssh: connect to host {ou} port 22" : $"Connexion à {ou}")}: délai de connexion dépassé" : $"{(c == "ssh" ? $"ssh: connect to host {ou} port 22" : $"Connexion à {ou}")}: connexion refusée"); return; } distant = i; o.Append(i.Lire());
        }
    }
}
