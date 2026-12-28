using System;
using System.Collections.Generic;
using System.Linq;

/// Réseau simulé : appareils, ports, liens, trames. Aucune dépendance à Unity, pour pouvoir tout essayer hors du jeu.
namespace Reseau
{
    public static class Ip
    {
        public static bool Lire(string s, out uint v) { v = 0; var q = s.Split('.'); if (q.Length != 4) return false; foreach (var x in q) { if (x.Length == 0 || x.Length > 3 || !x.All(char.IsDigit) || int.Parse(x) > 255) return false; v = v << 8 | uint.Parse(x); } return true; }
        public static uint De(string s) => Lire(s, out var v) ? v : throw new ArgumentException(s);
        public static string Texte(uint v) => $"{v >> 24}.{v >> 16 & 255}.{v >> 8 & 255}.{v & 255}";
        public static bool Masque(uint m) => m != 0 && ((~m + 1) & ~m) == 0;
        public static int Long(uint m) { int n = 0; while (m != 0) { n++; m <<= 1; } return n; }
        public static uint DeLong(int n) => n == 0 ? 0 : uint.MaxValue << (32 - n);
    }

    public partial class Trame
    {
        static int suite; public int id = ++suite; public string src, dst, type = "IP", proto; public int vlan, ttl = 128, portS, portD; public uint ipS, ipD, cible; public object data; public const string Tous = "ffff.ffff.ffff";
        public Trame Copie() => (Trame)MemberwiseClone(); public bool Diffusion => dst == Tous || dst.StartsWith("0100.5e") || dst.StartsWith("3333");
        public string Nom => type is "IP6" or "NS" or "NA" or "RS" or "RA" ? Nom6 : proto is "GRE" ? $"enveloppe GRE vers {Ip.Texte(ipD)}, contenu lisible : {((Trame)data).Nom}" : proto is "ESP" ? $"enveloppe chiffrée vers {Ip.Texte(ipD)}, contenu illisible" : type == "ARP?" ? $"question ARP : qui a {Ip.Texte(cible)} ?" : type == "ARP!" ? $"réponse ARP de {Ip.Texte(ipS)}" : proto == "ICMP?" ? $"ping vers {Ip.Texte(ipD)}" : proto == "ICMP!" ? $"réponse au ping vers {Ip.Texte(ipD)}" : proto == "DHCP" ? "message DHCP " + ((Dhcp)data).quoi : proto + " vers " + Ip.Texte(ipD);
    }
    public class Dhcp { public string quoi, mac; public uint ip, masque, passerelle, dns, relais, serveur, tftp; }
    /// Une étape du trajet, pour la vue « suivre le paquet ».
    public class Etape { public Appareil ap; public Interf entree, sortie; public string texte; public Trame trame; public bool perdu; }

    public partial class Interf
    {
        public Appareil ap; public string type, num; public string mac; public bool ferme; public Interf autre; public string desc; public uint ip, masque; public bool dhcp; public List<(uint ip, uint m)> secondaires = new();
        public bool acces = true, fixe; /* mode écrit dans la configuration */ public int vlan = 1, natif = 1, voix; public SortedSet<int> permis; // null : tous
        public bool portfast, bpduguard, couche3; public DateTime? monte; public int encaps; public Interf parent; public List<Interf> membres = new(); public int groupe; public string modeCanal; public Interf canal; // agrégation
        public string aclIn, aclOut, nat; public uint relais; public int coutOspf; public bool passif; public bool secu; public int secuMax = 1; public string secuFaute = "shutdown"; public bool secuCollant; public SortedSet<string> secuMacs = new(); public int secuCompte; public bool confiance; /* DHCP snooping */ public bool erreur; public Dictionary<int, Hsrp> hsrp = new(); public string vitesse = "auto", duplex = "auto";
        public string Nom => type + num; public string Court => type switch { "GigabitEthernet" => "Gi", "FastEthernet" => "Fa", "TenGigabitEthernet" => "Te", "Port-channel" => "Po", "Vlan" => "Vl", "Loopback" => "Lo", "Tunnel" => "Tu", _ => type } + num;
        public bool Virtuel => type is "Vlan" or "Loopback" or "Port-channel" or "Tunnel" || parent != null; public bool Ip4 => ip != 0;
        public bool Lien => autre != null && !ferme && !erreur && ap.Allume && !autre.ferme && !autre.erreur && autre.ap.Allume && !ap.sim.cables_coupes.Contains(this) && !ap.sim.cables_coupes.Contains(autre);
        public bool Protocole => type switch { "Vlan" => !ferme && ap.Allume && ap is Switch s && s.VlanVivant(int.Parse(num)), "Loopback" => !ferme && ap.Allume, "Port-channel" => !ferme && membres.Any(m => m.canal == this && m.Lien && ap.sim.Agrege(m)), "Tunnel" => !ferme && ap.Allume && TunnelPret, _ => parent != null ? !ferme && parent.Lien : Lien };
        public Interf Logique => canal != null && ap.sim.Agrege(this) ? canal : this;
    }
    public class Hsrp { public uint vip; public int priorite = 100; public bool preempte; }
    public class Route { public char code; public uint net, masque, saut; public Interf par; public int distance, metrique; public bool defaut; }
    public class Regle { public bool permet; public string proto = "ip"; public uint s, sw = uint.MaxValue, d, dw = uint.MaxValue; public string op; public int port, seq; public int vus; }
    public class Acl { public string nom; public bool etendue; public List<Regle> regles = new(); }

    public class Simu
    {
        public readonly List<Appareil> appareils = new(); public readonly HashSet<Interf> cables_coupes = new(); /* cordons aux fils rompus */ public DateTime heure = new(2026, 12, 28, 7, 30, 0); public int version; readonly Queue<(Interf i, Trame t)> file = new(); public List<Etape> trajet; public bool Tempete { get; internal set; } int traites, prof;
        public T Ajouter<T>(T a) where T : Appareil { a.sim = this; appareils.Add(a); version++; return a; }
        public void Relier(Interf a, Interf b) { if (a.autre != null) Couper(a); if (b.autre != null) Couper(b); cables_coupes.Remove(a); cables_coupes.Remove(b); a.autre = b; b.autre = a; Bouge(a, b); }
        public void Couper(Interf a) { var b = a.autre; if (b == null) return; a.autre = b.autre = null; Bouge(a, b); }
        public bool charge; /* une grosse copie occupe les liens */ public void Avancer(double s) { heure = heure.AddSeconds(s); version++; foreach (var b in appareils.OfType<Borne>().ToList()) b.Veiller(); foreach (var t in appareils.OfType<Telephone>().ToList()) t.Veiller(); if (appareils.Any(a => a.routage6)) foreach (var p in appareils.OfType<Poste>().ToList()) p.Solliciter(); }
        /// Un lien a changé : les ports repartent de zéro, les adresses apprises dessus sont oubliées, chaque console l'annonce.
        public void Bouge(params Interf[] l) { version++; foreach (var a in l) { bool haut = a.Lien; if (haut == a.monte.HasValue) continue; a.monte = haut ? heure : null; if (a.ap is Switch s && !haut) s.Oublier(a); a.ap.Annoncer(a, haut); if (haut && a.dhcp) { } } }
        public void Verifier() { foreach (var a in appareils) Bouge(a.interfaces.Where(i => !i.Virtuel).ToArray()); }

        public void Envoyer(Interf par, Trame t) { if (par.type == "Port-channel") par = par.membres.FirstOrDefault(m => m.Lien && Agrege(m)); if (par == null || !par.Lien) return; file.Enqueue((par.autre, t.Copie())); }
        public void Vider() { if (prof == 0) traites = 0; prof++; try { while (file.Count > 0) { if (++traites > 5000) { Tempete = true; file.Clear(); break; } var (i, t) = file.Dequeue(); if (i.ap.Allume) i.ap.Recevoir(i, t); } } finally { prof--; } }
        public void Noter(Appareil a, Interf e, Interf s, Trame t, string x, bool perdu = false) => trajet?.Add(new Etape { ap = a, entree = e, sortie = s, texte = x, trame = t.Copie(), perdu = perdu });

        // ---------------------------------------------------------------- agrégation de liens
        public bool Agrege(Interf m)
        {
            if (m.canal == null || !m.Lien || m.autre.canal == null || m.canal.ferme) return false; string a = m.modeCanal, b = m.autre.modeCanal; bool bon = a == "on" && b == "on" || a is "active" or "passive" && b is "active" or "passive" && (a == "active" || b == "active") || a is "desirable" or "auto" && b is "desirable" or "auto" && (a == "desirable" || b == "desirable");
            if (!bon) return false; var pre = m.canal.membres.FirstOrDefault(x => x.Lien && x.autre.canal != null); return pre == null || pre.autre.canal == m.autre.canal && pre.acces == m.acces && pre.vlan == m.vlan;
        }
        // ---------------------------------------------------------------- Spanning Tree, calculé pour un VLAN
        public class Arbre { public Dictionary<Switch, (int prio, string mac)> racine = new(); public Dictionary<Switch, int> cout = new(); public Dictionary<Interf, string> role = new(); }
        readonly Dictionary<int, (int v, Arbre a)> arbres = new(); readonly Dictionary<int, string> signes = new();
        public static int Cout(Interf i) => i.type switch { "FastEthernet" => 19, "TenGigabitEthernet" => 2, "Port-channel" => 3, _ => 4 };
        public Arbre Stp(int vlan)
        {
            if (arbres.TryGetValue(vlan, out var c) && c.v == version) return c.a; var r = new Arbre(); var sw = appareils.OfType<Switch>().Where(s => s.Allume && s.vlans.ContainsKey(vlan) && !s.sansStp.Contains(vlan)).ToList(); (int, string) Id(Switch s) => (s.Priorite(vlan), s.mac);
            IEnumerable<Interf> Ports(Switch s) => s.interfaces.Where(i => i.type != "Vlan" && i.canal == null && i.Protocole && s.Porte(i, vlan) || i.canal != null && !Agrege(i) && i.Lien && s.Porte(i, vlan)); Interf Face(Interf i) { var m = i.type == "Port-channel" ? i.membres.First(x => Agrege(x)) : i; return m.autre.Logique; }
            var reste = new HashSet<Switch>(sw); foreach (var s in sw) { r.racine[s] = Id(s); r.cout[s] = 0; } bool ch = true; int tours = 0;
            while (ch && tours++ < 60) { ch = false; foreach (var s in sw) foreach (var p in Ports(s)) if (Face(p) is { ap: Switch v } q && reste.Contains(v) && v.Porte(q, vlan)) { var ra = r.racine[v]; int co = r.cout[v] + Cout(p); if (ra.CompareTo(r.racine[s]) < 0 || ra == r.racine[s] && co < r.cout[s]) { r.racine[s] = ra; r.cout[s] = co; ch = true; } } }
            foreach (var s in sw)
            {
                Interf rp = null; (int, (int, string), int) mieux = default; if (r.racine[s] != Id(s)) foreach (var p in Ports(s)) if (Face(p) is { ap: Switch v } q && reste.Contains(v) && v.Porte(q, vlan)) { var k = (r.cout[v] + Cout(p), Id(v), v.interfaces.IndexOf(q)); if (rp == null || k.CompareTo(mieux) < 0) { rp = p; mieux = k; } }
                foreach (var p in Ports(s)) { if (p == rp) { r.role[p] = "Root"; continue; } r.role[p] = "Desg"; if (Face(p) is { ap: Switch v } q && reste.Contains(v) && v.Porte(q, vlan)) { var moi = (r.cout[s], Id(s), s.interfaces.IndexOf(p)); var lui = (r.cout[v], Id(v), v.interfaces.IndexOf(q)); if (lui.CompareTo(moi) < 0) r.role[p] = "Altn"; } }
            }
            string sg = string.Join(" ", r.role.Select(x => x.Key.mac + x.Value).OrderBy(x => x)); if (!signes.TryGetValue(vlan, out var vieux) || vieux != sg) { signes[vlan] = sg; foreach (var s in appareils.OfType<Switch>()) foreach (var k in s.table.Keys.Where(k => k.v == vlan).ToList()) s.table.Remove(k); } // la topologie a changé : les adresses apprises sont oubliées
            arbres[vlan] = (version, r); return r;
        }

        // ---------------------------------------------------------------- voisins de couche 3 : qui partage le même réseau physique
        public List<Interf> Segment(Interf i)
        {
            if (i.type == "Tunnel") return i.Protocole ? appareils.OfType<Cisco>().SelectMany(c => c.interfaces).Where(u => u != i && u.type == "Tunnel" && u.Protocole && u.tunSource.ip == i.tunDest && u.tunDest == i.tunSource.ip).ToList() : new(); // l'autre bout du tunnel est un voisin direct
            var vus = new HashSet<(Interf, int)>(); var l = new List<Interf>(); var f = new Queue<(Interf, int)>(); void Vers(Interf p, int tag) { if (p.type == "Port-channel") p = p.membres.FirstOrDefault(m => Agrege(m)); if (p != null && p.Lien && vus.Add((p.autre, tag))) f.Enqueue((p.autre, tag)); }
            void Dans(Switch s, int v, Interf sauf) { var svi = s.interfaces.FirstOrDefault(x => x.type == "Vlan" && x.num == v.ToString()); if (svi != null && svi != i && svi.Protocole && !l.Contains(svi)) l.Add(svi); foreach (var p in s.interfaces.Where(x => x.type != "Vlan" && x.canal == null | !Agrege(x) && x != sauf && x.Protocole && s.Porte(x, v) && s.Passe(x, v))) Vers(p, !p.acces && v != p.natif ? v : 0); }
            if (i.type == "Vlan") Dans((Switch)i.ap, int.Parse(i.num), null); else if (i.parent != null) Vers(i.parent, i.encaps); else Vers(i, 0);
            while (f.Count > 0) { var (e, tag) = f.Dequeue(); if (e.ap is Switch s && !e.couche3) { var p = e.Logique; int v = s.VlanDe(p, tag); if (v > 0 && s.Passe(p, v)) Dans(s, v, p); } else { var x = e.ap.Couche3(e, tag); if (x != null && x != i && !l.Contains(x)) l.Add(x); } } return l;
        }
        public bool Joindre(Appareil de, uint vers, int port, out Appareil cible, string proto = "TCP") { cible = null; var t = new Trame { proto = proto, ipD = vers, portS = 50000 + version % 9000, portD = port, ttl = 64 }; int id = t.id; if (!de.Emettre(t)) return false; Vider(); if (!de.recus.TryGetValue(id, out var r)) return false; de.recus.Remove(id); cible = r.data as Appareil; return r.proto == proto + "!"; }
    }

    // ==================================================================== appareil
    public abstract partial class Appareil
    {
        static int fab = 0x10; public Simu sim; public string nom; public bool allume = true; public bool Allume => allume; public readonly string mac; readonly int serie; public readonly List<Interf> interfaces = new(); public readonly Dictionary<uint, (string mac, Interf i, DateTime t)> arp = new(); public readonly Dictionary<int, Trame> recus = new(); public readonly List<Route> statiques = new(); public bool routage; public uint passerelle; public Action<string> journal;
        protected Appareil(string n) { nom = n; serie = ++fab; mac = Mac(0); } string Mac(int k) { string h = $"00a1b2{serie:x2}{k + 1:x4}"; return h[..4] + "." + h[4..8] + "." + h[8..]; }
        protected Interf Port(string type, string num) { var i = new Interf { ap = this, type = type, num = num, mac = Mac(interfaces.Count + 1) }; interfaces.Add(i); return i; }
        public Interf Virtuelle(string type, string num) { var i = Trouver(type, num); return i ?? Port(type, num); }
        public Interf Trouver(string type, string num) => interfaces.FirstOrDefault(i => i.type == type && i.num == num); public Interf this[string court] => interfaces.First(i => i.Court == court || i.Nom == court);
        public abstract void Recevoir(Interf i, Trame t); public virtual Interf Couche3(Interf i, int tag) => tag == 0 ? i : interfaces.FirstOrDefault(x => x.parent == i && x.encaps == tag);
        public virtual void Annoncer(Interf i, bool haut) { journal?.Invoke($"%LINK-3-UPDOWN: Interface {i.Nom}, changed state to {(haut ? "up" : "down")}"); journal?.Invoke($"%LINEPROTO-5-UPDOWN: Line protocol on Interface {i.Nom}, changed state to {(haut ? "up" : "down")}"); }
        public void Courant(bool oui) { if (allume == oui) return; allume = oui; arp.Clear(); sim.Verifier(); }

        // ---------------------------------------------------------------- routes
        public IEnumerable<Interf> Actives => interfaces.Where(i => i.Ip4 && i.Protocole); int vRoutes = -1; List<Route> routes;
        public List<Route> Routes()
        {
            if (vRoutes == sim.version && routes != null) return routes; var l = new List<Route>(); vRoutes = sim.version; routes = l; foreach (var i in Actives) l.Add(new Route { code = 'C', net = i.ip & i.masque, masque = i.masque, par = i });
            foreach (var s in statiques) { var r = new Route { code = 'S', net = s.net, masque = s.masque, saut = s.saut, par = s.par, distance = s.distance, defaut = s.masque == 0 }; if (r.saut != 0 && !Actives.Any(i => (r.saut & i.masque) == (i.ip & i.masque))) continue; if (r.saut == 0 && (r.par == null || !r.par.Protocole)) continue; l.Add(r); }
            Apprendre(l); routes = l.GroupBy(r => (r.net, r.masque)).SelectMany(g => { int m = g.Min(r => r.distance); var h = g.Where(r => r.distance == m).ToList(); int c = h.Min(r => r.metrique); return h.Where(r => r.metrique == c); }).OrderBy(r => r.net).ThenBy(r => r.masque).ToList(); return routes;
        }
        protected virtual void Apprendre(List<Route> l) { }
        /// Prochaine sortie vers une adresse : l'interface et l'adresse du voisin à joindre.
        public bool Chemin(uint d, out Interf par, out uint saut)
        {
            par = null; saut = d; uint v = d; if (!routage) { par = Actives.FirstOrDefault(i => (d & i.masque) == (i.ip & i.masque)); if (par != null) return true; if (passerelle == 0) return false; saut = passerelle; uint g = passerelle; par = Actives.FirstOrDefault(i => (g & i.masque) == (i.ip & i.masque)); return par != null; }
            for (int k = 0; k < 6; k++) { var r = Routes().Where(x => (v & x.masque) == x.net).OrderByDescending(x => x.masque).FirstOrDefault(); if (r == null) return false; if (r.par != null) { par = r.par; saut = r.saut != 0 ? r.saut : v; return true; } v = r.saut; } return false;
        }
        public bool AMoi(uint ip) => interfaces.Any(i => i.Protocole && (i.ip == ip && ip != 0 || i.hsrp.Any(h => h.Value.vip == ip && Maitre(i, h.Key))));
        public bool Maitre(Interf i, int g) { if (!i.Protocole || !i.hsrp.TryGetValue(g, out var h)) return false; return !sim.Segment(i).Any(x => x.hsrp.TryGetValue(g, out var o) && x.Protocole && (o.priorite > h.priorite || o.priorite == h.priorite && x.ip > i.ip)); }

        // ---------------------------------------------------------------- envoi et réception IP
        public bool arpNeuf;
        string Resoudre(Interf i, uint ip)
        {
            if (arp.TryGetValue(ip, out var a)) return a.mac; arpNeuf = true; var t = new Trame { type = "ARP?", src = i.mac, dst = Trame.Tous, ipS = i.ip, cible = ip }; sim.Noter(this, null, i, t, $"{nom} ne connaît pas l'adresse physique de {Ip.Texte(ip)}. Il demande à tout le monde."); Sortir(i, t); sim.Vider(); return arp.TryGetValue(ip, out a) ? a.mac : null;
        }
        /// Pose la trame sur le fil depuis une interface de couche 3.
        protected virtual void Sortir(Interf i, Trame t) { if (i.parent != null) { t.vlan = i.encaps; sim.Envoyer(i.parent, t); } else sim.Envoyer(i, t); }
        public virtual bool Emettre(Trame t)
        {
            if (AMoi(t.ipD)) { if (t.ipS == 0) t.ipS = t.ipD; Local(null, t); return true; }
            if (!Chemin(t.ipD, out var i, out var saut)) { sim.Noter(this, null, null, t, routage ? $"{nom} n'a aucune route vers {Ip.Texte(t.ipD)}." : $"{nom} n'a pas de passerelle pour sortir de son réseau.", true); return false; }
            if (t.ipS == 0) t.ipS = i.ip; if (!Apres(i, t)) return false; if (this is Cisco ct && ct.Tunneler(i, t)) return true; var m = Resoudre(i, saut); if (m == null) { sim.Noter(this, null, i, t, $"Personne ne répond pour {Ip.Texte(saut)}. Le paquet est abandonné.", true); return false; }
            t.src = i.mac; t.dst = m; sim.Noter(this, null, i, t, $"{nom} envoie par {i.Nom} : {t.Nom}."); Sortir(i, t); return true;
        }
        /// Filtres et traduction juste avant la sortie. Faux : le paquet s'arrête là.
        protected virtual bool Apres(Interf i, Trame t) => true; protected virtual bool Avant(Interf i, Trame t) => true;
        protected void Monter(Interf i, Trame t)
        {
            if (i == null || !i.Protocole) return; if (t.dst != i.mac && !t.Diffusion && !i.hsrp.Any(h => t.dst == MacVirtuelle(h.Key) && Maitre(i, h.Key))) return;
            if (t.type == "ARP?") { bool v = i.hsrp.Any(h => h.Value.vip == t.cible && Maitre(i, h.Key)); if ((i.ip != t.cible || i.ip == 0) && !v && !(i.nat == "outside" && this is Cisco cn && cn.natFixe.Any(x => x.dehors == t.cible))) return; if (t.ipS != 0) arp[t.ipS] = (t.src, i, sim.heure); var r = new Trame { type = "ARP!", src = v ? MacVirtuelle(i.hsrp.First(h => h.Value.vip == t.cible).Key) : i.mac, dst = t.src, ipS = t.cible, cible = t.ipS }; sim.Noter(this, i, i, r, $"{nom} se reconnaît et donne son adresse physique : {r.src}."); Sortir(i, r); return; }
            if (t.type == "ARP!") { arp[t.ipS] = (t.src, i, sim.heure); sim.Noter(this, i, null, t, $"{nom} note l'adresse physique de {Ip.Texte(t.ipS)}."); return; }
            if (Monter6(i, t)) return; if (t.type != "IP") return; if (t.proto == "DHCP") { Attribuer(i, t); return; } if (!Avant(i, t)) return; if (AMoi(t.ipD) || t.ipD == uint.MaxValue || i.Ip4 && t.ipD == (i.ip | ~i.masque)) { Local(i, t); return; }
            if (!routage) return; if (--t.ttl <= 0) { sim.Noter(this, i, null, t, $"Le paquet a fait trop de sauts. {nom} le détruit.", true); Repondre(t, "ICMP_TTL", i); return; }
            if (!Chemin(t.ipD, out var s, out _)) { sim.Noter(this, i, null, t, $"{nom} n'a aucune route vers {Ip.Texte(t.ipD)}. Il prévient l'expéditeur.", true); Repondre(t, "ICMP_INJ", i); return; } var u = t.Copie(); u.vlan = 0; Emettre(u);
        }
        public static string MacVirtuelle(int g) => $"0000.0c07.ac{g:x2}";
        void Repondre(Trame t, string proto, Interf par) { if (t.proto.StartsWith("ICMP") && t.proto != "ICMP?") return; Emettre(new Trame { proto = proto, ipS = par?.ip ?? 0, ipD = t.ipS, id = t.id, ttl = 255, portS = t.portD, portD = t.portS }); }
        void Local(Interf i, Trame t)
        {
            if (t.proto == "ICMP?") { sim.Noter(this, i, null, t, $"Le ping est arrivé chez {nom}. Il répond."); if (i == null) { recus[t.id] = new Trame { proto = "ICMP!", ipS = t.ipD, ttl = 128 }; return; } Emettre(new Trame { proto = "ICMP!", ipS = t.ipD, ipD = t.ipS, id = t.id, ttl = this is Poste ? 128 : 255 }); }
            else if (this is Cisco tc && tc.Tunnel(t)) { } else if (t.proto is "TCP" or "UDP") { bool ouvert = Ecoute(t.portD, t.ipS); var r = new Trame { proto = t.proto + (ouvert ? "!" : "X"), ipS = t.ipD, ipD = t.ipS, id = t.id, data = this, portS = t.portD, portD = t.portS, ttl = 255 }; if (i == null) recus[t.id] = r; else Emettre(r); }
            else { sim.Noter(this, i, null, t, $"{nom} reçoit : {t.Nom}."); recus[t.id] = t; }
        }
        public virtual bool Ecoute(int port, uint de) => false; protected virtual void Attribuer(Interf i, Trame t) { }

        /// Un ping. Rend : ok, delai, reseau (injoignable, dit par « de »), ttl, local (pas de route ici).
        public string Ping(uint d, out uint de, int ttl = 0, List<Etape> tr = null) { de = 0; var t = new Trame { proto = "ICMP?", ipD = d, ttl = ttl > 0 ? ttl : this is Poste ? 128 : 255 }; int id = t.id; arpNeuf = false; sim.Tempete = false; sim.trajet = tr; try { bool parti = Emettre(t); sim.Vider(); if (recus.TryGetValue(id, out var r)) { recus.Remove(id); de = r.ipS; return r.proto == "ICMP!" ? "ok" : r.proto == "ICMP_TTL" ? "ttl" : "reseau"; } return parti ? "delai" : Chemin(d, out _, out _) ? "voisin" : "local"; } finally { sim.trajet = null; } }
        public bool Ping(string d) => Ping(Ip.De(d), out _) == "ok";
    }

    // ==================================================================== poste
    public partial class Poste : Appareil
    {
        public uint dns; public string messageDhcp; public Interf Carte => interfaces[0]; public Poste(string n) : base(n) { Port("Ethernet", "0").v6 = true; } public void Regler(string ip, string m, string g = null) { Carte.dhcp = false; Carte.ip = Ip.De(ip); Carte.masque = Ip.De(m); passerelle = g == null ? 0 : Ip.De(g); arp.Clear(); sim.version++; }
        public override void Recevoir(Interf i, Trame t) { if (t.vlan != 0) return; if (t.proto == "DHCP" && t.data is Dhcp d) { if (d.mac != i.mac) return; if (d.quoi == "OFFER" && messageDhcp == null) { messageDhcp = "REQUEST"; Diffuser(new Dhcp { quoi = "REQUEST", mac = i.mac, ip = d.ip, serveur = d.serveur }); } else if (d.quoi == "ACK") { i.ip = d.ip; i.masque = d.masque; passerelle = d.passerelle; dns = d.dns; messageDhcp = "ACK"; sim.version++; } return; } Monter(i, t); }
        void Diffuser(Dhcp d) { var t = new Trame { proto = "DHCP", src = Carte.mac, dst = Trame.Tous, ipD = uint.MaxValue, portS = 68, portD = 67, data = d }; sim.Noter(this, null, Carte, t, $"{nom} crie dans son réseau : {(d.quoi == "DISCOVER" ? "y a-t-il un serveur DHCP ?" : "je prends cette adresse.")}"); Sortir(Carte, t); }
        /// Demande une adresse. Sans réponse, Windows prend une adresse 169.254.
        public bool Demander(List<Etape> tr = null) { Carte.dhcp = true; Carte.ip = Carte.masque = passerelle = dns = 0; arp.Clear(); sim.version++; messageDhcp = null; sim.trajet = tr; Diffuser(new Dhcp { quoi = "DISCOVER", mac = Carte.mac }); sim.Vider(); sim.trajet = null; if (messageDhcp == "ACK") return true; Carte.ip = Ip.De("169.254.0.0") | (uint)(Math.Abs(Carte.mac.Aggregate(17, (a, c) => a * 31 + c)) % 65000 + 256); Carte.masque = Ip.De("255.255.0.0"); sim.version++; return false; }
        public bool Conflit => Carte.Protocole && Carte.ip != 0 && sim.Segment(Carte).Any(x => x.ip == Carte.ip);
    }

    // ==================================================================== équipement Cisco : ce que switch et routeur partagent
    public class Reserve { public string nom; public uint net, masque, passerelle, dns, tftp; public Dictionary<string, uint> baux = new(); }
    public class Ospf { public int id; public uint routeur; public List<(uint net, uint inv, int aire)> reseaux = new(); public HashSet<string> passifs = new(); public bool defaut; }
    public abstract partial class Cisco : Appareil
    {
        public string secret, enablePass, banniere, domaine; public bool cles, chiffrer; public Dictionary<string, (string mdp, int niv, bool secret)> comptes = new(); public Dictionary<string, Acl> acls = new(); public List<Reserve> reserves = new(); public List<(uint a, uint b)> exclus = new(); public Ospf ospf; public string demarrage; public string versionSsh = "1.99";
        public class Ligne { public string mdp; public bool login, local; public string transport = "all"; public bool synchro; public int delai = 10; public string acl; } public Ligne console = new(), vty = new() { login = true };
        // NAT : liste intérieure vers l'interface extérieure, et traductions en cours
        public string natListe; public Interf natPar; public bool natSurcharge; public List<(uint dedans, uint dehors)> natFixe = new(); public readonly Dictionary<int, (uint ip, int port, uint pub)> natTable = new(); int natSuite = 1024;
        protected Cisco(string n) : base(n) { }
        public bool Filtre(string nom, Trame t) { if (nom == null || !acls.TryGetValue(nom, out var a) || a.regles.Count == 0) return true; foreach (var r in a.regles) { if (((t.ipS ^ r.s) & ~r.sw) != 0 || a.etendue && ((t.ipD ^ r.d) & ~r.dw) != 0) continue; string p = t.proto.StartsWith("ICMP") ? "icmp" : t.proto.StartsWith("TCP") ? "tcp" : t.proto is "GRE" or "ESP" ? t.proto.ToLowerInvariant() : "udp"; if (r.proto != "ip" && r.proto != p) continue; if (r.op == "eq" && t.portD != r.port || r.op == "established" && t.proto is not ("TCP!" or "TCPX") || r.op == "echo-reply" && t.proto != "ICMP!" || r.op == "echo" && t.proto != "ICMP?") continue; r.vus++; return r.permet; } return false; }
        protected override bool Avant(Interf i, Trame t)
        {
            if (!Filtre(i.aclIn, t)) { sim.Noter(this, i, null, t, $"La liste {i.aclIn} de {nom} refuse ce paquet.", true); return false; }
            if (i.nat == "outside") { var f = natFixe.FirstOrDefault(x => x.dehors == t.ipD); if (f.dehors != 0) t.ipD = f.dedans; else { int k = t.proto.StartsWith("ICMP") ? t.id : t.portD; if (natTable.TryGetValue(k, out var n) && n.pub == t.ipD) { t.ipD = n.ip; if (!t.proto.StartsWith("ICMP")) t.portD = n.port; sim.Noter(this, i, null, t, $"{nom} retrouve la traduction : le paquet est pour {Ip.Texte(n.ip)}."); } } } return true;
        }
        protected override bool Apres(Interf i, Trame t)
        {
            bool dedans = interfaces.Any(x => x.nat == "inside" && x.Ip4 && ((t.ipS & x.masque) == (x.ip & x.masque) || Routes().Any(r => r.par == x && (t.ipS & r.masque) == r.net && r.masque != 0)));
            if (i.nat == "outside" && dedans && !interfaces.Any(x => x.ip == t.ipS)) { var f = natFixe.FirstOrDefault(x => x.dedans == t.ipS); if (f.dehors != 0) t.ipS = f.dehors; else if (natListe != null && natPar == i && Filtre(natListe, t)) { int k = t.proto.StartsWith("ICMP") ? t.id : ++natSuite; natTable[k] = (t.ipS, t.portS, i.ip); sim.Noter(this, null, i, t, $"{nom} remplace l'adresse privée {Ip.Texte(t.ipS)} par son adresse publique {Ip.Texte(i.ip)}."); t.ipS = i.ip; if (!t.proto.StartsWith("ICMP")) t.portS = k; } }
            if (t.src != null && !Filtre(i.aclOut, t)) { sim.Noter(this, null, i, t, $"La liste {i.aclOut} de {nom} refuse ce paquet à la sortie.", true); return false; } return true;
        }
        public override bool Ecoute(int port, uint de) { if (vty.acl != null && !Filtre(vty.acl, new Trame { proto = "TCP", ipS = de, ipD = 0, portD = port })) return false; if (port == 22) return cles && vty.transport is "ssh" or "all" && cles && vty.local && comptes.Count > 0; if (port == 23) return vty.transport is "telnet" or "all" && vty.login; return false; }

        // ---------------------------------------------------------------- DHCP
        protected override void Attribuer(Interf i, Trame t)
        {
            var d = (Dhcp)t.data; if (d.quoi is "OFFER" or "ACK") { if (d.relais != 0) { var v = interfaces.FirstOrDefault(x => x.ip == d.relais && x.Protocole); if (v != null) { sim.Noter(this, i, v, t, $"{nom} rend la réponse DHCP au poste."); Sortir(v, new Trame { proto = "DHCP", src = v.mac, dst = Trame.Tous, ipS = v.ip, ipD = uint.MaxValue, data = d }); } else if (!AMoi(t.ipD) && routage) Emettre(t.Copie()); } return; }
            if (t.ipD != uint.MaxValue && !AMoi(t.ipD)) { if (routage) { var u = t.Copie(); u.vlan = 0; Emettre(u); } return; } uint vu = d.relais != 0 ? d.relais : i.ip; var r = reserves.FirstOrDefault(x => x.masque != 0 && vu != 0 && (vu & x.masque) == x.net);
            if (r == null) { if (i.relais != 0 && d.relais == 0) { sim.Noter(this, i, null, t, $"{nom} relaie la demande vers {Ip.Texte(i.relais)}."); Emettre(new Trame { proto = "DHCP", ipS = i.ip, ipD = i.relais, portD = 67, data = new Dhcp { quoi = d.quoi, mac = d.mac, ip = d.ip, serveur = d.serveur, relais = i.ip } }); } return; }
            if (d.quoi == "REQUEST" && d.serveur != 0 && interfaces.All(x => x.ip != d.serveur)) { r.baux.Remove(d.mac); return; } // le poste a choisi un autre serveur
            if (!r.baux.TryGetValue(d.mac, out var ip)) { for (uint k = r.net + 1; k < (r.net | ~r.masque); k++) if (!r.baux.ContainsValue(k) && !exclus.Any(e => k >= e.a && k <= e.b) && !AMoi(k) && k != r.passerelle && !sim.appareils.Any(q => q.AMoi(k))) { ip = k; break; } if (ip == 0) return; r.baux[d.mac] = ip; }
            var o = new Dhcp { quoi = d.quoi == "DISCOVER" ? "OFFER" : "ACK", mac = d.mac, ip = ip, masque = r.masque, passerelle = r.passerelle, dns = r.dns, tftp = r.tftp, serveur = i.ip, relais = d.relais }; sim.Noter(this, i, i, t, $"{nom} {(o.quoi == "OFFER" ? "propose" : "confirme")} l'adresse {Ip.Texte(ip)}."); if (d.relais != 0) Emettre(new Trame { proto = "DHCP", ipS = i.ip, ipD = d.relais, data = o }); else Sortir(i, new Trame { proto = "DHCP", src = i.mac, dst = Trame.Tous, ipS = i.ip, ipD = uint.MaxValue, data = o });
        }

        // ---------------------------------------------------------------- OSPF : voisins puis plus courts chemins
        public uint IdOspf => ospf.routeur != 0 ? ospf.routeur : interfaces.Where(i => i.type == "Loopback" && i.Ip4 && i.Protocole).Select(i => i.ip).DefaultIfEmpty(interfaces.Where(i => i.Ip4 && i.Protocole).Select(i => i.ip).DefaultIfEmpty(0u).Max()).Max();
        public int? Aire(Interf i) { if (ospf == null || !i.Ip4 || !i.Protocole) return null; foreach (var (n, w, a) in ospf.reseaux) if (((i.ip ^ n) & ~w) == 0) return a; return null; }
        public static int CoutOspf(Interf i) => i.coutOspf > 0 ? i.coutOspf : i.type == "Loopback" ? 1 : 1;
        public IEnumerable<(Interf moi, Interf lui)> Voisins() { if (ospf == null) yield break; foreach (var i in interfaces) { var a = Aire(i); if (a == null || i.type == "Loopback" || ospf.passifs.Contains(i.Nom)) continue; foreach (var x in sim.Segment(i)) if (x.ap is Cisco c && c.Aire(x) == a && !c.ospf.passifs.Contains(x.Nom) && x.masque == i.masque && (x.ip & x.masque) == (i.ip & i.masque)) yield return (i, x); } }
        protected override void Apprendre(List<Route> l)
        {
            if (ospf == null || !routage) return; var d = new Dictionary<Cisco, (int c, List<(Interf, uint)> par)> { [this] = (0, new()) }; var faits = new HashSet<Cisco>();
            while (true) { var u = d.Where(x => !faits.Contains(x.Key)).OrderBy(x => x.Value.c).Select(x => x.Key).FirstOrDefault(); if (u == null) break; faits.Add(u); foreach (var (m, v) in u.Voisins()) { var c = (Cisco)v.ap; int co = d[u].c + CoutOspf(m); var pa = u == this ? new List<(Interf, uint)> { (m, v.ip) } : d[u].par; if (!d.TryGetValue(c, out var e) || co < e.c) d[c] = (co, pa.ToList()); else if (co == e.c && !faits.Contains(c)) foreach (var q in pa) if (!e.par.Contains(q)) e.par.Add(q); } }
            foreach (var (c, (co, par)) in d) { if (c == this) continue; foreach (var i in c.interfaces) if (c.Aire(i) != null) { uint m = i.type == "Loopback" ? uint.MaxValue : i.masque; foreach (var (p, s) in par) l.Add(new Route { code = 'O', net = i.ip & m, masque = m, par = p, saut = s, distance = 110, metrique = co + CoutOspf(i) }); } if (c.ospf.defaut && c.statiques.Any(r => r.masque == 0)) foreach (var (p, s) in par) l.Add(new Route { code = 'O', defaut = true, par = p, saut = s, distance = 110, metrique = 1 }); }
        }
    }

    public class Routeur : Cisco
    {
        public Routeur(string n = "Router", int ports = 3, string prefixe = "0/0/") : base(n) { routage = true; for (int k = 0; k < ports; k++) Port("GigabitEthernet", prefixe + k).ferme = true; } // comme un vrai : ports fermés au départ
        public Interf Sous(Interf p, int n) { var i = Trouver(p.type, p.num + "." + n); if (i == null) { i = Port(p.type, p.num + "." + n); i.parent = p; } return i; }
        public override void Recevoir(Interf i, Trame t) => Monter(Couche3(i, t.vlan), t);
    }

    public class Switch : Cisco
    {
        public readonly SortedDictionary<int, string> vlans = new() { [1] = "default" }; public readonly Dictionary<(int v, string mac), (Interf i, DateTime t)> table = new(); public HashSet<int> sansStp = new(); public Dictionary<int, int> prio = new(); public string modeStp = "rapid-pvst"; public bool snooping; public readonly SortedSet<int> snoopVlans = new(); 
        public Switch(string n = "Switch", int ports = 24, string prefixe = "1/0/", int montants = 4) : base(n) { for (int k = 1; k <= ports; k++) Port("GigabitEthernet", prefixe + k); for (int k = 1; k <= montants; k++) Port("GigabitEthernet", "1/1/" + k); Port("Vlan", "1").ferme = true; }
        public int Priorite(int v) => (prio.TryGetValue(v, out var p) ? p : 32768) + v;
        /// Le port transporte-t-il ce VLAN ?
        public bool Porte(Interf i, int v) => vlans.ContainsKey(v) && !i.couche3 && (Acces(i) ? i.vlan == v || i.voix == v : i.permis == null || i.permis.Contains(v)); static bool Acces(Interf i) => i.acces;
        public int VlanDe(Interf i, int tag) { int v = i.acces ? (tag == 0 ? i.vlan : tag == i.voix ? tag : 0) : tag == 0 ? i.natif : tag; return v > 0 && Porte(i, v) ? v : 0; }
        /// Le port laisse-t-il passer, d'après Spanning Tree et le temps écoulé depuis son ouverture ?
        public bool Passe(Interf i, int v) { if (sansStp.Contains(v)) return true; var r = sim.Stp(v); if (r.role.TryGetValue(i, out var x) && x == "Altn") return false; var m = i.type == "Port-channel" ? i.membres.Where(k => k.Lien).Select(k => k.monte).Min() : i.monte; if (i.portfast && !(i.autre?.ap is Switch) || modeStp == "rapid-pvst" && i.autre?.ap is Switch) return true; return m.HasValue && (sim.heure - m.Value).TotalSeconds >= 30; }
        public string EtatStp(Interf i, int v) { var r = sim.Stp(v); if (!r.role.TryGetValue(i, out var x)) return null; if (x == "Altn") return "BLK"; if (Passe(i, v)) return "FWD"; return (sim.heure - (i.monte ?? sim.heure)).TotalSeconds < 15 ? "LIS" : "LRN"; }
        public bool VlanVivant(int v) => vlans.ContainsKey(v) && interfaces.Any(i => i.type != "Vlan" && i.canal == null && i.Protocole && Porte(i, v)); public void Oublier(Interf i) { foreach (var k in table.Where(x => x.Value.i == i).Select(x => x.Key).ToList()) table.Remove(k); }
        public override void Recevoir(Interf phys, Trame t)
        {
            if (phys.couche3) { Monter(phys, t); return; } var e = phys.Logique; int v = VlanDe(e, t.vlan); if (v == 0) { sim.Noter(this, e, null, t, $"{nom} jette la trame : le port {e.Court} ne porte pas ce VLAN.", true); return; } if (!Passe(e, v)) { if (e.monte.HasValue && !(e.autre?.ap is Switch)) sim.Noter(this, e, null, t, $"Le port {e.Court} n'est pas encore ouvert : Spanning Tree écoute.", true); return; }
            if (e.secu && e.acces && !e.secuMacs.Contains(t.src)) { if (e.secuMacs.Count < e.secuMax) e.secuMacs.Add(t.src); else { e.secuCompte++; sim.Noter(this, e, null, t, $"Adresse inconnue sur le port protégé {e.Court}.", true); if (e.secuFaute == "shutdown") { e.erreur = true; journal?.Invoke($"%PM-4-ERR_DISABLE: psecure-violation error detected on {e.Court}, putting {e.Court} in err-disable state"); sim.Bouge(e, e.autre); } return; } }
            if (snooping && snoopVlans.Contains(v) && !e.confiance && t.proto == "DHCP" && t.data is Dhcp { quoi: "OFFER" or "ACK" }) { sim.Noter(this, e, null, t, $"{nom} jette une offre DHCP venue de {e.Court} : ce port n'est pas de confiance.", true); return; }
            bool neuf = !table.ContainsKey((v, t.src)); table[(v, t.src)] = (e, sim.heure); var svi = Trouver("Vlan", v.ToString());
            if (svi != null && svi.Protocole && (t.Diffusion || t.dst == svi.mac || svi.hsrp.Keys.Any(g => t.dst == MacVirtuelle(g)))) { var m = t.Copie(); m.vlan = 0; Monter(svi, m); if (!t.Diffusion) return; } Commuter(e, t, v, neuf);
        }
        void Commuter(Interf e, Trame t, int v, bool neuf)
        {
            string appris = neuf && e != null ? $"{nom} retient que {t.src} est derrière {e.Court}. " : ""; void Vers(Interf s) { var u = t.Copie(); u.vlan = s.acces ? v == s.voix && v != s.vlan ? v : 0 : v != s.natif ? v : 0; sim.Envoyer(s, u); }
            if (!t.Diffusion && table.TryGetValue((v, t.dst), out var k) && k.i.Protocole) { if (k.i == e) return; sim.Noter(this, e, k.i, t, appris + $"Il connaît {t.dst} : la trame sort par {k.i.Court} seulement."); if (Passe(k.i, v)) Vers(k.i); return; }
            var l = interfaces.Where(s => s != e && s.type != "Vlan" && s.Logique == s && s.Protocole && Porte(s, v) && Passe(s, v)).ToList(); sim.Noter(this, e, null, t, appris + (t.Diffusion ? $"Message pour tous : il sort par {(l.Count > 1 ? $"les {l.Count} autres ports actifs" : l.Count == 1 ? "l'autre port actif" : "aucun port, il est seul")} du VLAN {v}." : $"Destination inconnue : la trame sort par tous les ports du VLAN {v}.")); foreach (var s in l) Vers(s);
        }
        protected override void Sortir(Interf i, Trame t) { if (i.type == "Vlan") { t.vlan = 0; Commuter(null, t, int.Parse(i.num), false); } else base.Sortir(i, t); }
        public override Interf Couche3(Interf i, int tag) => i.couche3 ? i : null;
    }
}
