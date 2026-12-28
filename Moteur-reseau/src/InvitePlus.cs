using System;
using System.Collections.Generic;
using System.Linq;

namespace Reseau
{
    /// Suite de l'invite : IPv6, noms, pages web, Wi-Fi, et le clavier du téléphone.
    public partial class Invite
    {
        Action<string> attente; public readonly HashSet<Ip6> reussis6 = new(); public readonly HashSet<string> pages = new(), bloquees = new(); public string appel; // dernier numéro bien entendu
        void Ping6(string cible, int n)
        {
            if (!Ip6.Lire(cible, out var d)) { L($"La requête Ping n'a pas pu trouver l'hôte {cible}. Vérifiez le nom et essayez à nouveau."); return; } L($"\nEnvoi d'une requête 'Ping'  {d} avec 32 octets de données :"); int bons = 0, recu = 0;
            for (int k = 0; k < n; k++) { var tr = new List<Etape>(); var r = p.Ping6(d, out var de, 0, tr); if (k == 0) trajet = tr; if (r is "ok" or "reseau" or "voisin") recu++; if (r == "ok") { bons++; L($"Réponse de {d} : temps<1ms"); } else L(r == "reseau" ? $"Réponse de {de} : Impossible de joindre le réseau de destination." : r == "voisin" ? $"Réponse de {p.Carte.Locale6} : Impossible de joindre l'hôte de destination." : r == "local" ? "PING : échec de la transmission. Défaillance générale." : "Délai d'attente de la demande dépassé."); p.sim.Avancer(r == "ok" ? 1 : 4); }
            if (bons > 0) reussis6.Add(d); else reussis6.Remove(d); L($"\nStatistiques Ping pour {d}:\n    Paquets : envoyés = {n}, reçus = {recu}, perdus = {n - recu} (perte {(n - recu) * 100 / n}%),\n");
        }
        bool Traduire(string nom, out uint ip) => p.Nommer(nom, out ip) == "ok";
        void Nslookup(string[] q)
        {
            if (q.Length < 2) { L("\nUtilisation : nslookup nom\n"); return; } if (p.dns == 0) { L("*** Aucun serveur DNS n'est réglé sur ce poste.\n"); return; } var r = p.Nommer(q[1], out var ip); L($"Serveur :   {(r == "muet" ? "UnKnown" : "dns")}\nAddress:  {Ip.Texte(p.dns)}\n"); L(r == "ok" ? $"Nom :    {q[1]}\nAddress:  {Ip.Texte(ip)}\n" : r == "rien" ? $"*** dns ne parvient pas à trouver {q[1]} : Non-existent domain\n" : "DNS request timed out.\n    timeout was 2 seconds.\n");
        }
        void Curl(string[] q)
        {
            if (q.Length < 2) { L("curl: try 'curl --help' for more information"); return; } string u = q[^1]; string h = u.StartsWith("http://") ? u[7..] : u; h = h.TrimEnd('/'); pages.Remove(h); bloquees.Remove(h); if (u.StartsWith("https://")) { L("curl: (7) Failed to connect: Connection refused"); return; }
            if (!Ip.Lire(h, out var d) && !Traduire(h, out d)) { L($"curl: (6) Could not resolve host: {h}"); bloquees.Add(h); return; } trajet = new(); p.sim.trajet = trajet; bool ok = p.sim.Joindre(p, d, 80, out var c); p.sim.trajet = null; if (ok && c is Poste s) { pages.Add(h); L(s.page ?? "<html><body>It works!</body></html>"); } else { bloquees.Add(h); L(c != null ? $"curl: (7) Failed to connect to {h} port 80: Connection refused" : $"curl: (28) Failed to connect to {h} port 80: Timed out"); }
        }
        void Dnscmd(string[] q) { if (!p.services.Contains(53)) { L("'dnscmd' n'est pas reconnu en tant que commande interne\nou externe, un programme exécutable ou un fichier de commandes.\n"); return; } var a = q.Select(x => x.ToLowerInvariant()).ToArray(); if (a.Length == 6 && a[1] == "/recordadd" && a[4] == "a" && Ip.Lire(q[5], out var ip)) { p.noms[a[3] == "@" ? a[2] : a[3] + "." + a[2]] = ip; L($"\nAjouter un enregistrement A pour {a[3]}.{a[2]} dans {a[2]}\nLa commande s'est terminée correctement.\n"); } else if (a.Length >= 2 && a[1] == "/enumrecords") { foreach (var n in p.noms) L($"{n.Key,-28} A   {Ip.Texte(n.Value)}"); L(""); } else L("\nUtilisation : dnscmd /recordadd zone nom A adresse\n              dnscmd /enumrecords zone\n"); }
        /// Windows demande un profil enregistré ; ici la clé se tape directement.
        void SansFil(string[] q)
        {
            var a = string.Join(" ", q.Skip(1)); if (!p.sansFil) { L("Il n'y a pas d'interface sans fil sur le système.\n"); return; } if (a.Equals("wlan show networks", StringComparison.OrdinalIgnoreCase)) { var l = p.Reseaux.ToList(); L($"\nNom de l'interface : Wi-Fi\nIl y a {l.Count} réseaux visibles actuellement.\n"); int k = 1; foreach (var (_, w) in l) L($"SSID {k++} : {w.ssid}\n    Authentification        : {w.Protection}\n    Chiffrement             : {(w.wpa ? "CCMP" : "Aucun")}\n"); return; }
            if (a.StartsWith("wlan disconnect", StringComparison.OrdinalIgnoreCase)) { p.Quitter(); L("La demande de déconnexion s'est terminée correctement pour l'interface \"Wi-Fi\"."); return; } int e = a.IndexOf("name=", StringComparison.OrdinalIgnoreCase); if (!a.StartsWith("wlan connect", StringComparison.OrdinalIgnoreCase) || e < 0) { L("\nUtilisation : netsh wlan show networks\n              netsh wlan connect name=NOM\n              netsh wlan disconnect\n"); return; }
            string n = a[(e + 5)..].Trim('"', ' '); var x = p.Reseaux.FirstOrDefault(y => y.w.ssid == n); if (x.b == null) { L($"Le réseau « {n} » n'est pas visible."); return; } void Aller(string cle) { var r = p.Rejoindre(n, cle); L(r == "" ? "La demande de connexion a été correctement effectuée." : r == "compte" ? "Ce réseau demande un compte d'entreprise. Aucun serveur ne répond." : "La clé de sécurité réseau est incorrecte."); } if (!x.w.wpa || x.w.dot1x) Aller(null); else attente = Aller;
        }
        bool Telephoner(string s) { if (p is not Telephone t) return false; if (s is "ipconfig" or "etat" or "état") { L($"{t.nom}, numéro {t.numero}\nVLAN voix : {(t.Voix == 0 ? "aucun" : t.Voix.ToString())}\nAdresse : {Ip.Texte(t.Carte.ip)}\nServeur d'appels : {(t.serveurAppels == 0 ? "inconnu" : Ip.Texte(t.serveurAppels))}\n{(t.Enregistre ? "Enregistré." : "Pas de service.")}"); return true; } appel = null; L(t.Appeler(s)); appel = t.dernierAppel; Fait?.Invoke("appel " + s); return true; }
    }
}
