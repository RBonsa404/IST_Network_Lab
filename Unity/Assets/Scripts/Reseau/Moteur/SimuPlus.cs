using System;
using System.Collections.Generic;
using System.Linq;

namespace Reseau
{
    // ==================================================================== IPv6
    public readonly struct Ip6 : IEquatable<Ip6>
    {
        public readonly ulong h, l; public Ip6(ulong a, ulong b) { h = a; l = b; } public bool Nul => h == 0 && l == 0; public bool Locale => h >> 54 == 0x3FA; /* fe80::/10 */ public bool Groupe => h >> 56 == 0xFF;
        public bool Equals(Ip6 o) => h == o.h && l == o.l; public override bool Equals(object o) => o is Ip6 x && Equals(x); public override int GetHashCode() => (h * 397 ^ l).GetHashCode(); public static bool operator ==(Ip6 a, Ip6 b) => a.Equals(b); public static bool operator !=(Ip6 a, Ip6 b) => !a.Equals(b);
        public Ip6 Reseau(int p) => new(p >= 64 ? h : p == 0 ? 0 : h & ulong.MaxValue << (64 - p), p <= 64 ? 0 : p >= 128 ? l : l & ulong.MaxValue << (128 - p));
        public static bool Lire(string s, out Ip6 v)
        {
            v = default; int k = s.IndexOf('%'); if (k > 0) s = s[..k]; if (!s.Contains(':') || s.Any(c => !Uri.IsHexDigit(c) && c != ':')) return false; int d = s.IndexOf("::", StringComparison.Ordinal); if (d >= 0 && s.IndexOf("::", d + 1, StringComparison.Ordinal) >= 0) return false;
            string[] G(string x) => x == "" ? new string[0] : x.Split(':'); var a = G(d < 0 ? s : s[..d]); var b = d < 0 ? new string[0] : G(s[(d + 2)..]); if (d < 0 ? a.Length != 8 : a.Length + b.Length > 7) return false; if (a.Concat(b).Any(x => x.Length is 0 or > 4)) return false;
            var g = a.Concat(Enumerable.Repeat("0", 8 - a.Length - b.Length)).Concat(b).Select(x => Convert.ToUInt64(x, 16)).ToArray(); v = new Ip6(g[0] << 48 | g[1] << 32 | g[2] << 16 | g[3], g[4] << 48 | g[5] << 32 | g[6] << 16 | g[7]); return true;
        }
        public static Ip6 De(string s) => Lire(s, out var v) ? v : throw new ArgumentException(s);
        public static bool LirePrefixe(string s, out Ip6 v, out int p) { v = default; p = 0; int k = s.IndexOf('/'); return k > 0 && Lire(s[..k], out v) && int.TryParse(s[(k + 1)..], out p) && p is >= 0 and <= 128; }
        /// Écriture courte : la plus longue suite de zéros devient « :: ».
        public override string ToString()
        {
            var g = new int[8]; for (int i = 0; i < 4; i++) { g[i] = (int)(h >> (48 - 16 * i) & 0xFFFF); g[i + 4] = (int)(l >> (48 - 16 * i) & 0xFFFF); } int d = -1, n = 1; for (int i = 0; i < 8; i++) { int j = i; while (j < 8 && g[j] == 0) j++; if (j - i > n) { d = i; n = j - i; } i = Math.Max(i, j); }
            string T(int a, int b) => string.Join(":", g.Skip(a).Take(b - a).Select(x => x.ToString("x"))); return d < 0 ? T(0, 8) : T(0, d) + "::" + T(d + n, 8);
        }
        /// L'adresse de liaison locale, tirée de l'adresse physique (EUI-64).
        public static ulong Identifiant(string mac) { ulong m = Convert.ToUInt64(mac.Replace(".", ""), 16); return ((m >> 24 ^ 0x020000) << 40) | 0xFFFE000000UL | m & 0xFFFFFF; }
        public static Ip6 LocaleDe(string mac) => new(0xFE80UL << 48, Identifiant(mac));
    }
    public class Route6 { public Ip6 net, saut; public int p; public Interf par; }

    public partial class Trame { public Ip6 s6, d6; public string Nom6 => type switch { "NS" => $"question IPv6 : qui a {d6} ?", "NA" => $"réponse IPv6 de {s6}", "RS" => "y a-t-il un routeur IPv6 ?", "RA" => $"annonce du routeur {s6}", _ => proto == "ICMP?" ? $"ping vers {d6}" : proto == "ICMP!" ? $"réponse au ping vers {d6}" : proto + " vers " + d6 }; }
    public partial class Interf
    {
        public bool v6; public List<(Ip6 a, int p)> ip6 = new(); public Ip6 locale6; public Ip6 Locale6 => locale6.Nul ? Ip6.LocaleDe(mac) : locale6; public bool Ip6Actif => (v6 || ip6.Count > 0) && Protocole;
        // tunnel
        public Interf tunSource; public uint tunDest; public string tunMode = "gre", tunProfil; public int tunVus, tunRecus; public bool qos; public string qosType;
        public bool TunnelPret => ap is Cisco c && tunSource != null && tunDest != 0 && tunSource.Protocole && tunSource.Ip4 && c.VersTunnel(this) && (tunProfil == null ? tunMode == "gre" : c.Accord(this));
    }

    public abstract partial class Appareil
    {
        public bool routage6; public Ip6 passerelle6; public readonly Dictionary<Ip6, (string mac, Interf i)> voisins6 = new(); public readonly List<Route6> statiques6 = new();
        public bool AMoi6(Ip6 a) => interfaces.Any(i => i.Ip6Actif && (i.Locale6 == a || i.ip6.Any(x => x.a == a)));
        public IEnumerable<Route6> Routes6() { foreach (var i in interfaces.Where(i => i.Ip6Actif)) foreach (var (a, p) in i.ip6) yield return new Route6 { net = a.Reseau(p), p = p, par = i }; foreach (var r in statiques6) { if (r.par != null && r.par.Protocole) yield return r; else if (r.par == null) { var i = interfaces.FirstOrDefault(x => x.Ip6Actif && x.ip6.Any(y => r.saut.Reseau(y.p) == y.a.Reseau(y.p))); if (i != null) yield return new Route6 { net = r.net, p = r.p, saut = r.saut, par = i }; } } }
        bool Chemin6(Ip6 d, Interf force, out Interf par, out Ip6 saut)
        {
            saut = d; par = null; if (d.Locale) { par = force ?? interfaces.FirstOrDefault(i => i.Ip6Actif); return par != null; } var r = Routes6().Where(x => d.Reseau(x.p) == x.net).OrderByDescending(x => x.p).FirstOrDefault(); if (r != null) { par = r.par; if (!r.saut.Nul) saut = r.saut; return true; }
            if (routage6 || passerelle6.Nul) return false; saut = passerelle6; par = interfaces.FirstOrDefault(i => i.Ip6Actif); return par != null;
        }
        public bool Emettre6(Trame t, Interf force = null)
        {
            t.type = "IP6"; if (AMoi6(t.d6)) { if (t.s6.Nul) t.s6 = t.d6; Local6(null, t); return true; } if (!Chemin6(t.d6, force, out var i, out var saut)) { sim.Noter(this, null, null, t, $"{nom} n'a aucune route IPv6 vers {t.d6}.", true); return false; }
            if (t.s6.Nul) t.s6 = t.d6.Locale || i.ip6.Count == 0 ? i.Locale6 : i.ip6[0].a;
            if (!voisins6.TryGetValue(saut, out var v)) { arpNeuf = true; var q = new Trame { type = "NS", src = i.mac, dst = "3333.0000.0001", s6 = i.Locale6, d6 = saut }; sim.Noter(this, null, i, q, $"{nom} cherche l'adresse physique de {saut}. En IPv6, il n'y a plus d'ARP : il interroge un groupe."); Sortir(i, q); sim.Vider(); if (!voisins6.TryGetValue(saut, out v)) { sim.Noter(this, null, i, t, $"Personne ne répond pour {saut}.", true); return false; } }
            t.src = i.mac; t.dst = v.mac; sim.Noter(this, null, i, t, $"{nom} envoie par {i.Nom} : {t.Nom6}."); Sortir(i, t); return true;
        }
        protected bool Monter6(Interf i, Trame t)
        {
            if (t.type is not ("IP6" or "NS" or "NA" or "RS" or "RA")) return false; if (!i.Ip6Actif) return true;
            if (t.type == "NS") { if (i.Locale6 != t.d6 && !i.ip6.Any(x => x.a == t.d6)) return true; voisins6[t.s6] = (t.src, i); var r = new Trame { type = "NA", src = i.mac, dst = t.src, s6 = t.d6, d6 = t.s6 }; sim.Noter(this, i, i, r, $"{nom} se reconnaît et donne son adresse physique : {i.mac}."); Sortir(i, r); return true; }
            if (t.type == "NA") { voisins6[t.s6] = (t.src, i); return true; }
            if (t.type == "RS") { if (!routage6 || i.ip6.Count == 0) return true; Sortir(i, new Trame { type = "RA", src = i.mac, dst = t.src, s6 = i.Locale6, d6 = t.s6, data = i.ip6[0] }); return true; }
            if (t.type == "RA") { if (this is Poste po && po.auto6) { var (a, p) = ((Ip6 a, int p))t.data; if (p == 64) { var moi = (new Ip6(a.h, Ip6.Identifiant(i.mac)), 64); if (i.ip6.Count != 1 || i.ip6[0] != moi || passerelle6 != t.s6) { i.ip6.Clear(); i.ip6.Add(moi); passerelle6 = t.s6; } po.annonce6 = true; } } return true; }
            if (AMoi6(t.d6)) { Local6(i, t); return true; } if (!routage6 || t.d6.Locale) return true;
            if (--t.ttl <= 0) { sim.Noter(this, i, null, t, $"Le paquet a fait trop de sauts. {nom} le détruit.", true); Emettre6(new Trame { proto = "ICMP_TTL", d6 = t.s6, id = t.id }); return true; } if (!Chemin6(t.d6, null, out _, out _)) { sim.Noter(this, i, null, t, $"{nom} n'a aucune route IPv6 vers {t.d6}.", true); Emettre6(new Trame { proto = "ICMP_INJ", d6 = t.s6, id = t.id }); return true; } var u = t.Copie(); u.vlan = 0; Emettre6(u); return true;
        }
        void Local6(Interf i, Trame t) { if (t.proto == "ICMP?") { sim.Noter(this, i, null, t, $"Le ping est arrivé chez {nom}. Il répond."); if (i == null) { recus[t.id] = new Trame { proto = "ICMP!", s6 = t.d6 }; return; } Emettre6(new Trame { proto = "ICMP!", s6 = t.d6, d6 = t.s6, id = t.id, ttl = this is Poste ? 128 : 64 }, i); } else recus[t.id] = t; }
        public string Ping6(Ip6 d, out Ip6 de, int ttl = 0, List<Etape> tr = null)
        {
            de = default; var t = new Trame { proto = "ICMP?", d6 = d, ttl = ttl > 0 ? ttl : 64 }; int id = t.id; arpNeuf = false; sim.trajet = tr; try { bool parti = Emettre6(t); sim.Vider(); if (recus.TryGetValue(id, out var r)) { recus.Remove(id); de = r.s6; return r.proto == "ICMP!" ? "ok" : r.proto == "ICMP_TTL" ? "ttl" : "reseau"; } return parti ? "delai" : Chemin6(d, null, out _, out _) ? "voisin" : "local"; } finally { sim.trajet = null; }
        }
    }

    // ==================================================================== postes : services, IPv6 automatique, Wi-Fi
    public partial class Poste
    {
        public bool auto6 = true, annonce6, sansFil, montrer6; public readonly HashSet<int> services = new(); public readonly Dictionary<string, uint> noms = new(StringComparer.OrdinalIgnoreCase); public string page, ssid, cle;
        public override bool Ecoute(int port, uint de) => services.Contains(port);
        /// Demande au routeur le préfixe du réseau ; l'adresse se fabrique toute seule.
        public void Solliciter() { if (!auto6 || !Carte.Protocole) return; annonce6 = false; Sortir(Carte, new Trame { type = "RS", src = Carte.mac, dst = "3333.0000.0002", s6 = Carte.Locale6 }); sim.Vider(); if (!annonce6 && Carte.ip6.Count > 0) { Carte.ip6.Clear(); passerelle6 = default; } }
        /// Traduit un nom en adresse. « rien » : le serveur ne connaît pas ; « muet » : pas de serveur joignable.
        public string Nommer(string n, out uint ip) { ip = 0; if (dns == 0 || !sim.Joindre(this, dns, 53, out var c, "UDP") || c is not Poste s) return "muet"; return s.noms.TryGetValue(n.TrimEnd('.'), out ip) ? "ok" : "rien"; }
        public IEnumerable<(Borne b, Wlan w)> Reseaux => sim.appareils.OfType<Borne>().Where(b => b.Allume).SelectMany(b => b.wlans.Where(b.Diffuse).Select(w => (b, w)));
        /// Rejoint un réseau sans fil. Vide : réussi ; sinon la raison.
        public string Rejoindre(string nom, string mdp) { var (b, w) = Reseaux.FirstOrDefault(x => x.w.ssid == nom); if (b == null) return "absent"; if (!w.Accepte(mdp)) return w.dot1x ? "compte" : "cle"; Quitter(); ssid = nom; cle = mdp; b.Associer(this, w); Demander(); return ""; }
        public void Quitter() { if (sansFil && Carte.autre != null) sim.Couper(Carte); ssid = cle = null; Carte.ip = Carte.masque = passerelle = dns = 0; }
    }

    /// Téléphone IP : un petit switch à deux ports, avec sa propre voix étiquetée dans le VLAN que le switch lui annonce.
    public class Telephone : Poste
    {
        public readonly string numero; public uint serveurAppels; public string dernierAppel; int voixVue = -1; public Interf PortPc => interfaces[1]; public Telephone(string n, string num) : base(n) { numero = num; Port("Ethernet", "PC"); auto6 = false; }
        public int Voix => Carte.autre?.ap is Switch && Carte.autre.voix > 0 && Carte.autre.acces ? Carte.autre.voix : 0;
        public override Interf Couche3(Interf i, int tag) => i == Carte && tag == Voix ? i : null; protected override void Sortir(Interf i, Trame t) { t.vlan = Voix; sim.Envoyer(Carte, t); if (Voix == 0) sim.Envoyer(PortPc, t); }
        public override void Recevoir(Interf i, Trame t) { if (i == PortPc) { sim.Envoyer(Carte, t); if (Voix == 0) Moi(t); return; } if (t.vlan == 0) sim.Envoyer(PortPc, t); if (t.vlan == Voix) Moi(t); }
        void Moi(Trame t) { var u = t.Copie(); u.vlan = 0; if (u.data is Dhcp { quoi: "ACK" } d && d.mac == Carte.mac) serveurAppels = d.tftp; base.Recevoir(Carte, u); }
        /// Le téléphone redemande une adresse quand son VLAN change ou qu'il n'en a pas encore.
        public void Veiller() { if (!Carte.Protocole) { voixVue = -1; return; } if (Carte.autre.ap is Switch s && !s.Passe(Carte.autre, Voix > 0 ? Voix : Carte.autre.vlan)) return; if (voixVue == Voix && Carte.ip >> 16 != 0xA9FE && Carte.ip != 0 && serveurAppels != 0) return; voixVue = Voix; serveurAppels = 0; Demander(); }
        public bool Enregistre => serveurAppels != 0 && sim.Joindre(this, serveurAppels, 5060, out _);
        public string Appeler(string n) { dernierAppel = null; if (!Enregistre) return "Pas de service. Le téléphone n'a pas trouvé le serveur d'appels."; var c = sim.appareils.OfType<Telephone>().FirstOrDefault(x => x.numero == n && x != this); if (c == null) return $"Le numéro {n} n'existe pas."; if (!c.Enregistre) return $"Le {n} n'est pas joignable."; if (!Ping(Ip.Texte(c.Carte.ip))) return "La communication est coupée."; bool h = sim.charge && !(Voie(this) && Voie(c)); dernierAppel = h ? null : n; return h ? $"{c.nom} décroche. La voix est hachée : un mot sur deux se perd." : $"{c.nom} décroche. La voix est claire."; }
        static bool Voie(Telephone t) => t.Carte.autre is { qos: true };
    }

    // ==================================================================== borne sans fil et son contrôleur intégré
    public class Wlan { public string profil, ssid, cle; public int id; public bool wpa = true, dot1x = true, psk, ferme = true; public bool Accepte(string m) => !wpa && !dot1x && !psk || wpa && psk && !dot1x && cle != null && cle == m; public string Protection => !wpa ? "Ouvrir" : dot1x ? "WPA2 - Entreprise" : "WPA2 - Personnel"; }
    public class Politique { public string nom; public int vlan = 1; public bool ferme = true; }
    public class Borne : Cisco
    {
        public readonly List<Wlan> wlans = new(); public readonly List<Politique> politiques = new(); public readonly Dictionary<string, string> liens = new(); /* réseau -> politique, dans default-policy-tag */ public readonly Dictionary<Interf, Wlan> radios = new(); int suiteRadio;
        public Borne(string n = "EWC") : base(n) { Port("GigabitEthernet", "0"); } public Politique PolitiqueDe(Wlan w) => liens.TryGetValue(w.profil, out var p) ? politiques.FirstOrDefault(x => x.nom == p) : null;
        public bool Diffuse(Wlan w) => !w.ferme && PolitiqueDe(w) is { ferme: false } && interfaces[0].Protocole;
        public void Associer(Poste p, Wlan w) { var r = new Interf { ap = this, type = "Dot11Radio", num = "0/" + ++suiteRadio, mac = mac }; radios[r] = w; sim.Relier(p.Carte, r); }
        /// Les clients dont le réseau s'arrête ou change de clé sont mis dehors.
        public void Veiller() { foreach (var (r, w) in radios.ToList()) if (r.autre == null || !wlans.Contains(w) || !Diffuse(w) || r.autre.ap is Poste p && !w.Accepte(p.cle)) { if (r.autre?.ap is Poste q) q.Quitter(); radios.Remove(r); } }
        public override void Recevoir(Interf i, Trame t)
        {
            if (radios.TryGetValue(i, out var w)) { if (!Diffuse(w)) return; int v = PolitiqueDe(w).vlan; var u = t.Copie(); u.vlan = v == 1 ? 0 : v; sim.Noter(this, i, interfaces[0], t, $"{nom} reçoit la trame par la radio et la range dans le VLAN {v}."); sim.Envoyer(interfaces[0], u); Clients(t, v, i); return; } Clients(t, t.vlan == 0 ? 1 : t.vlan, i);
        }
        void Clients(Trame t, int v, Interf sauf) { foreach (var (r, w) in radios.ToList()) if (r != sauf && r.Lien && Diffuse(w) && PolitiqueDe(w).vlan == v && (t.Diffusion || r.autre.mac == t.dst)) { var u = t.Copie(); u.vlan = 0; sim.Noter(this, sauf, r, t, $"{nom} envoie la trame par la radio, sur {w.ssid}."); sim.Envoyer(r, u); } }
        public override Interf Couche3(Interf i, int tag) => null;
    }

    // ==================================================================== tunnels et chiffrement
    public class Isakmp { public int n; public string chiffre = "des", hachage = "sha", preuve = "rsa-sig"; public int groupe = 1; public bool Egale(Isakmp o) => chiffre == o.chiffre && hachage == o.hachage && preuve == o.preuve && groupe == o.groupe; }
    public class ProfilIpsec { public string nom, jeu; }
    public abstract partial class Cisco
    {
        public readonly List<Isakmp> isakmp = new(); public readonly Dictionary<uint, string> cleVoisin = new(); public readonly Dictionary<string, string> jeux = new(); public readonly List<ProfilIpsec> profils = new();
        public bool VersTunnel(Interf t) => interfaces.Any(i => i.type != "Tunnel" && i.Ip4 && i.Protocole && (t.tunDest & i.masque) == (i.ip & i.masque)) || statiques.Any(r => r.par?.type != "Tunnel" && (t.tunDest & r.masque) == r.net);
        string Jeu(Interf t) => profils.FirstOrDefault(p => p.nom == t.tunProfil)?.jeu is { } j && jeux.TryGetValue(j, out var x) ? x : null;
        /// Les deux bouts sont-ils d'accord : même politique, même clé, même chiffrement ?
        public bool Accord(Interf t) { uint moi = t.tunSource.ip; foreach (var o in sim.appareils.OfType<Cisco>()) foreach (var u in o.interfaces) if (u.type == "Tunnel" && !u.ferme && u.tunSource != null && u.tunSource.ip == t.tunDest && u.tunDest == moi) return u.tunMode == t.tunMode && u.tunProfil != null && Jeu(t) != null && Jeu(t) == o.Jeu(u) && isakmp.Any(a => a.preuve == "pre-share" && o.isakmp.Any(a.Egale)) && cleVoisin.TryGetValue(t.tunDest, out var k) && o.cleVoisin.TryGetValue(moi, out var q) && k == q; return false; }
        public bool Tunneler(Interf i, Trame t) { if (i.type != "Tunnel") return false; if (!i.Protocole) return true; i.tunVus++; string p = i.tunProfil != null ? "ESP" : "GRE"; var e = new Trame { proto = p, ipS = i.tunSource.ip, ipD = i.tunDest, ttl = 255, data = t.Copie() }; sim.Noter(this, null, i, t, p == "ESP" ? $"{nom} chiffre le paquet et le met dans un autre, adressé à {Ip.Texte(i.tunDest)}." : $"{nom} met le paquet dans un autre, adressé à {Ip.Texte(i.tunDest)}. Rien n'est caché."); Emettre(e); return true; }
        public bool Tunnel(Trame t) { if (t.proto is not ("GRE" or "ESP")) return false; var i = interfaces.FirstOrDefault(x => x.type == "Tunnel" && x.tunDest == t.ipS && x.tunSource?.ip == t.ipD && x.Protocole && t.proto == (x.tunProfil != null ? "ESP" : "GRE")); if (i == null) { sim.Noter(this, null, null, t, $"{nom} n'attend pas ce tunnel.", true); return true; } i.tunRecus++; var u = ((Trame)t.data).Copie(); u.dst = i.mac; u.vlan = 0; sim.Noter(this, null, i, u, $"{nom} ouvre l'enveloppe{(t.proto == "ESP" ? " et déchiffre" : "")} : {u.Nom}."); Monter(i, u); return true; }
    }
}
