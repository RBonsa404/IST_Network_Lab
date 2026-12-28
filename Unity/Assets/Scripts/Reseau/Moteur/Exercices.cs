using System;
using System.Collections.Generic;
using System.Linq;

namespace Reseau
{
    /// Une question de calcul d'adresses, avec quatre réponses et la façon de la trouver.
    public class Question { public string sujet, texte, pourquoi; public string[] choix; public int bonne; }

    /// L'entraînement au calcul d'adresses : le point 1.6 du programme CCNA 200-301, sans fin et sans répétition.
    public static class Exercices
    {
        public static readonly string[] Sujets = { "Masque et préfixe", "Adresse du réseau", "Adresse de diffusion", "Nombre de postes", "Le plus petit réseau", "Même réseau ?", "Binaire", "Quelle route ?" };
        static uint Hote(Random h) => h.Next(3) switch { 0 => Ip.De("10.0.0.0") | (uint)h.Next(1 << 24), 1 => Ip.De("172.16.0.0") | (uint)h.Next(1 << 20), _ => Ip.De("192.168.0.0") | (uint)h.Next(1 << 16) };
        static string Cidr(uint n, int p) => Ip.Texte(n) + "/" + p; static uint Bas(uint a, int p) => a & Ip.DeLong(p); static uint Haut(uint a, int p) => Bas(a, p) | ~Ip.DeLong(p); static long Postes(int p) => (1L << 32 - p) - 2;
        /// Où se coupe l'adresse : l'octet qui compte, et le pas entre deux réseaux.
        static string Pas(int p) { int o = (p - 1) / 8, pas = 256 >> p - o * 8; return p % 8 == 0 ? $"/{p} coupe juste après le {(o == 0 ? "premier" : o == 1 ? "deuxième" : "troisième")} nombre." : $"Avec /{p}, les réseaux avancent de {pas} en {pas} dans le {(o == 0 ? "premier" : o == 1 ? "deuxième" : o == 2 ? "troisième" : "quatrième")} nombre."; }
        static Question Q(Random h, string s, string t, string bon, string pourquoi, IEnumerable<string> faux) { var c = faux.Where(x => x != bon).Distinct().Take(3).Append(bon).OrderBy(_ => h.Next()).ToArray(); return new() { sujet = s, texte = t, choix = c, bonne = Array.IndexOf(c, bon), pourquoi = pourquoi }; }

        /// Difficulté de 1 à 3 : masques entiers, puis dernier nombre coupé, puis n'importe où.
        public static Question Tirer(Random h, int sujet, int niveau)
        {
            int p = niveau <= 1 ? new[] { 8, 16, 24, 24, 25, 26 }[h.Next(6)] : niveau == 2 ? h.Next(24, 31) : h.Next(17, 31); uint a = Hote(h); if (a == Bas(a, p) || a == Haut(a, p)) a = Bas(a, p) + 1 + (uint)h.Next((int)Math.Min(Postes(p), 200)); string s = Sujets[sujet], ap = Cidr(a, p); int Autre(int d) => Math.Clamp(p + d, 8, 30);
            switch (sujet)
            {
                case 0: return h.Next(2) == 0 ? Q(h, s, $"Quel masque s'écrit /{p} ?", Ip.Texte(Ip.DeLong(p)), $"{p} bits à 1, puis des zéros : {Ip.Texte(Ip.DeLong(p))}.", new[] { p - 1, p + 1, p + 2, p - 2, p + 3, p - 3 }.Where(x => x is >= 8 and <= 30).Select(x => Ip.Texte(Ip.DeLong(x)))) : Q(h, s, $"Quel préfixe correspond à {Ip.Texte(Ip.DeLong(p))} ?", "/" + p, $"Compte les bits à 1 : il y en a {p}.", new[] { p - 1, p + 1, p + 2, p - 2, p + 3, p - 3 }.Where(x => x is >= 8 and <= 30).Select(x => "/" + x));
                case 1: return Q(h, s, $"À quel réseau appartient {ap} ?", Ip.Texte(Bas(a, p)), Pas(p) + $" L'adresse tombe dans celui qui commence en {Ip.Texte(Bas(a, p))}.", new[] { Bas(a, Autre(1)), Bas(a, Autre(-1)), Bas(a, p) + (1u << 32 - p), Bas(a, p) - (1u << 32 - p), Bas(a, p) + 1, Haut(a, p) }.Select(Ip.Texte));
                case 2: return Q(h, s, $"Quelle est l'adresse de diffusion du réseau de {ap} ?", Ip.Texte(Haut(a, p)), Pas(p) + " La diffusion est la dernière adresse, juste avant le réseau suivant.", new[] { Haut(a, Autre(1)), Haut(a, Autre(-1)), Haut(a, p) - 1, Haut(a, p) + 1, Bas(a, p) }.Select(Ip.Texte));
                case 3: return Q(h, s, $"Combien de postes loge un réseau /{p} ?", Postes(p).ToString("N0", Fr), $"Il reste {32 - p} bits pour les postes : 2 puissance {32 - p}, moins l'adresse du réseau et celle de diffusion.", new[] { Postes(p) + 2, Postes(p) + 1, (Postes(p) + 2) * 2 - 2, (Postes(p) + 2) / 2 - 2 }.Where(x => x > 0).Select(x => x.ToString("N0", Fr)));
                case 4: { int q = Math.Max(p, 17); long max = Postes(q), min = q == 30 ? 1 : Postes(q + 1) + 1; int n = (int)min + h.Next((int)(max - min + 1)); return Q(h, s, $"Quel est le plus petit réseau qui loge {n.ToString("N0", Fr)} postes ?", "/" + q, $"/{q} loge {max.ToString("N0", Fr)} postes." + (q < 30 ? $" /{q + 1} n'en loge que {Postes(q + 1).ToString("N0", Fr)}." : ""), new[] { q + 1, q - 1, q + 2, q - 2, q - 3, q - 4 }.Where(x => x <= 30).Select(x => "/" + x)); }
                case 5: { bool oui = h.Next(2) == 0; uint b = oui ? Bas(a, p) + 1 + (uint)h.Next((int)Math.Min(Postes(p), 1 << 20)) : h.Next(2) == 0 || Bas(a, p) < (1u << 32 - p) ? Haut(a, p) + 2 + (uint)h.Next((int)Math.Min(Postes(p), 60)) : Bas(a, p) - 2 - (uint)h.Next((int)Math.Min(Postes(p), 60)); if (b == a) b = a == Haut(a, p) - 1 ? a - 1 : a + 1; oui = Bas(a, p) == Bas(b, p); var c = new[] { "Oui", "Non" }; return new() { sujet = s, texte = $"{ap} et {Cidr(b, p)} sont-ils dans le même réseau ?", choix = c, bonne = oui ? 0 : 1, pourquoi = $"Le premier est dans {Ip.Texte(Bas(a, p))}, le second dans {Ip.Texte(Bas(b, p))}." + (oui ? "" : " Il faut un routeur entre les deux.") }; }
                case 6: { int v = niveau <= 1 ? 1 << h.Next(8) | 1 << h.Next(8) : h.Next(3, 255); string B(int x) => Convert.ToString(x & 255, 2).PadLeft(8, '0'); var bits = Enumerable.Range(0, 8).Select(k => 128 >> k).Where(k => (v & k) != 0); string somme = bits.Count() == 1 ? $"Un seul bit à 1, celui qui vaut {v}." : string.Join(" + ", bits) + " = " + v + "."; return h.Next(2) == 0 ? Q(h, s, $"Comment s'écrit {v} en binaire ?", B(v), somme, new[] { B(v ^ 1), B(v ^ 2), B(v ^ 16), B(v ^ 64) }) : Q(h, s, $"Quel nombre s'écrit {B(v)} ?", v.ToString(), somme, new[] { v ^ 1, v ^ 2, v ^ 16, v ^ 64 }.Select(x => x.ToString())); }
                default:
                    { // la plus longue correspondance : un vrai routeur choisit la route la plus précise
                        uint d = Ip.De("10.0.0.0") | (uint)h.Next(1 << 24); int fin = h.Next(22, 28), moyen = h.Next(14, 20); var r = new List<(uint n, int p, string v)> { (Bas(d, fin), fin, ""), (Bas(d, moyen), moyen, ""), (0, 0, ""), (Bas(d ^ (1u << 32 - fin), fin + 1), fin + 1, "") }; var v = new[] { "10.255.0.1", "10.255.0.5", "10.255.0.9", "10.255.0.13" }.OrderBy(_ => h.Next()).ToArray(); for (int i = 0; i < 4; i++) r[i] = (r[i].n, r[i].p, v[i]); if (niveau <= 1 || h.Next(3) == 0) { r[0] = (Bas(d ^ (1u << 33 - fin), fin), fin, r[0].v); }
                        var bon = r.Where(x => Bas(d, x.p) == x.n || x.p == 0).OrderByDescending(x => x.p).First(); return Q(h, s, $"Un paquet part vers {Ip.Texte(d)}. Par quel voisin passe-t-il ?\n" + string.Join("\n", r.OrderBy(x => x.p).Select(x => $"{Cidr(x.n, x.p)}  par  {x.v}")), bon.v, $"Plusieurs routes conviennent parfois : le routeur prend la plus précise, ici {Cidr(bon.n, bon.p)}.", v);
                    }
            }
        }
        static readonly System.Globalization.NumberFormatInfo Fr = new() { NumberGroupSeparator = " ", NumberDecimalDigits = 0 };
    }

    /// L'atelier libre : on pose ses appareils, on câble, on règle, et on retrouve tout la fois suivante.
    public static class Atelier
    {
        public const int Max = 12; static readonly (string cle, string nom)[] Genres = { ("R", "R"), ("S", "SW"), ("P", "PC") };
        public static Niveau Niveau() => new() { n = 0, titre = "Atelier libre", lieu = "Atelier libre", objectif = "Construis ce que tu veux.", histoire = "", nouveaute = "", mots = new string[0], commandes = new string[0], etapes = new EtapeNiveau[0], minutes = 9999, monter = m => { } };
        static string Genre(Appareil a) => a is Routeur ? "R" : a is Switch ? "S" : "P";
        public static string Ajouter(Monde m, string genre) { if (m.etiquettes.Count >= Max) return null; string b = Genres.First(x => x.cle == genre).nom; int k = 1; while (m.etiquettes.ContainsKey(b + k)) k++; Poser(m, genre, b + k); return b + k; }
        static void Poser(Monde m, string genre, string nom) { if (genre == "R") m.Routeur(nom, true); else if (genre == "S") m.Switch(nom, true); else m.Poste(nom); }
        public static void Enlever(Monde m, string nom) { var a = m.etiquettes[nom]; foreach (var i in a.interfaces) if (i.autre != null) m.sim.Couper(i); m.etiquettes.Remove(nom); m.sim.appareils.Remove(a); m.Oublier(nom); }
        public static string Garder(Monde m)
        {
            var o = new List<string> { "IST Network Lab, atelier, 1" }; foreach (var (n, a) in m.etiquettes.Select(x => (x.Key, x.Value))) { o.Add($"A|{Genre(a)}|{n}"); if (a is Cisco c) o.Add($"K|{n}|{Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(new Ios(c, true).Config()))}|{(m.Garde(n) ? 1 : 0)}"); else if (a is Poste p) o.Add($"P|{n}|{Ip.Texte(p.Carte.ip)}|{Ip.Texte(p.Carte.masque)}|{Ip.Texte(p.passerelle)}|{(p.Carte.dhcp ? 1 : 0)}"); }
            string Bout(Interf i) { string n = m.etiquettes.First(x => x.Value == i.ap).Key; return i.ap is Poste ? n : n + " " + i.Court; } var vus = new HashSet<Interf>(); foreach (var i in m.etiquettes.Values.SelectMany(a => a.interfaces).Where(i => i.autre != null)) if (vus.Add(i) && vus.Add(i.autre)) o.Add($"C|{Bout(i)}|{Bout(i.autre)}"); return string.Join("\n", o);
        }
        /// Remonte un atelier gardé. Une ligne abîmée est ignorée : le reste revient quand même.
        public static void Remonter(Monde m, string t)
        {
            var l = (t ?? "").Replace("\r", "").Split('\n').Select(x => x.Split('|')).ToList(); void Pour(string k, int n, Action<string[]> f) { foreach (var x in l) if (x[0] == k && x.Length >= n) try { f(x); } catch (Exception) { } }
            Pour("A", 3, x => { if (!m.etiquettes.ContainsKey(x[2]) && m.etiquettes.Count < Max && x[1] is "R" or "S" or "P") Poser(m, x[1], x[2]); }); Pour("C", 3, x => m.Cable(x[1], x[2])); Pour("K", 4, x => { var c = m.C(x[1]); c.demarrage = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(x[2])); m.Console(x[1]).Redemarrer(); if (x[3] != "1") c.demarrage = null; }); m.sim.Avancer(35); Pour("P", 6, x => { var p = m.P(x[1]); if (x[5] == "1") p.Demander(); else if (x[2] != "0.0.0.0") p.Regler(x[2], x[3], x[4] == "0.0.0.0" ? null : x[4]); });
        }
    }
}
