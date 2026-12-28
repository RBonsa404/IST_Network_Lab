using System;
using System.Collections.Generic;
using System.Linq;

namespace Reseau
{
    /// Où aller à chaque étape de chaque niveau. « p:A » : le poste A. « c:SW1 » : la console de SW1. « b:X>Y » : un cordon entre deux ports. « x:X » : un port à débrancher. « r:X » : un port à rebrancher où il était. Étapes séparées par |, gestes par un point-virgule.
    public static class Reperes
    {
        static readonly Dictionary<int, string> T = new()
        {
            [1] = "b:A>S1 *;b:B>S1 *|p:A|p:A;p:B|p:A|p:A",
            [2] = "c:S1|c:S1|p:A;c:S1|c:S1|c:S1",
            [3] = "c:SW-RDC|c:SW-RDC|c:SW-RDC|c:SW-RDC|p:A",
            [4] = "p:P1;p:P2;p:P3;p:P4;c:SW-CLUB",
            [5] = "p:ETU1|c:SW1|c:SW1|p:ETU1",
            [6] = "p:ETU1|c:SW1;c:SW2|p:ETU1;p:ADM1|c:SW1;c:SW2",
            [7] = "p:P1|c:SW1;c:SW2|c:SW1|c:SW2;p:P1|x:SW1 Gi1/0/23;p:P1",
            [8] = "c:SW1;c:SW2|c:SW1|x:SW1 Gi1/0/23;p:P1",
            [9] = "c:R1|c:R1|p:A;p:B|p:A",
            [10] = "c:SW1|c:R1|p:P30",
            [11] = "p:TP1|c:R1|p:TP1;p:TP2|c:R1;c:R2",
            [12] = "p:A;c:R-MAISON|c:R-MAISON|c:R-CLUB;p:A",
            [13] = "c:R1|p:A|c:R1|c:R1|p:A;p:B;c:R1",
            [14] = "c:R1;c:R2;c:R3|c:R1|p:P1|x:R1 Gi0/0/1;p:P1",
            [15] = "p:ETU|c:R1|c:R1|p:ETU",
            [16] = "p:A|c:SW1|p:A;p:B|c:SW1|c:SW1;b:B>SW1 Gi1/0/2",
            [19] = "c:R1;c:R2|c:R1|p:A|p:A",
            [20] = "b:SRV-DNS>SW1 Gi1/0/2;b:SRV-WEB>SW-DMZ Gi1/0/1|p:SRV-DNS|c:R1;p:ETU|c:R1;p:CLIENT|c:R1;p:CLIENT;p:ETU|c:R1;p:SRV-WEB;p:ETU",
            [21] = "p:B;p:A|c:R1|c:R1|p:C;c:R1;p:A",
            [22] = "c:R1;c:R2|c:R1;c:R2;p:MAISON|c:R1;c:R2|p:MAISON;c:R1",
            [23] = "p:ETU;c:SW1|c:SW1;c:SW2;p:ADM|p:ADM|c:R1;p:ETU",
            [24] = "b:ETU>SW1 Gi1/0/1;b:ADM>SW1 Gi1/0/2;b:ETU2>SW2 Gi1/0/1;b:SW1 Gi1/0/23>SW2 Gi1/0/24;b:SW1 Gi1/0/24>R1 Gi0/0/0;b:R1 Gi0/0/1>FAI Gi0/0/0|c:R1;c:SW1;c:SW2|c:R1|c:R1|c:R1;p:ETU2|c:R1;p:ETU|c:R1;c:SW1;c:SW2",
            [25] = "c:R-BOBO|c:R-BOBO|c:R-BOBO|p:ETU;p:ADM;c:R-BOBO",
            [26] = "p:ETU;c:R-OUAGA|c:R-OUAGA|c:R-OUAGA|x:R-OUAGA Gi0/0/1;p:ETU|r:R-OUAGA Gi0/0/1;c:R-OUAGA",
            [27] = "c:R-OUAGA|c:R-OUAGA|c:R-OUAGA|p:ETU",
            [28] = "c:R-OUAGA|c:R-OUAGA|c:R-OUAGA",
            [29] = "c:R-OUAGA|c:R-OUAGA|c:R-OUAGA|c:R-OUAGA|c:R-OUAGA",
            [100] = "p:ETU;p:ADM;c:SW1;c:SW2;c:R1",
        };
        public static string[] De(int n, int k) { if (!T.TryGetValue(n, out var t)) return Array.Empty<string>(); var l = t.Split('|'); return k >= 0 && k < l.Length ? l[k].Split(';') : Array.Empty<string>(); }
        /// Contrôle : autant d'étapes que le niveau, et aucun nom inconnu.
        public static string Verifier()
        {
            var s = new List<string>(); foreach (var n in Programme.Complet) { if (!T.TryGetValue(n.n, out var t)) { if (n.n is not (0 or 17 or 18)) s.Add($"niveau {n.n} sans repère"); continue; } if (t.Split('|').Length != n.etapes.Length) s.Add($"niveau {n.n} : {t.Split('|').Length} repères pour {n.etapes.Length} étapes"); var m = new Monde(1); n.monter(m); foreach (var x in t.Split('|', ';')) foreach (var q in x[2..].Split('>')) { var nom = q.Split(' ')[0]; if (!m.etiquettes.ContainsKey(nom)) { s.Add($"niveau {n.n} : {nom} n'existe pas"); continue; } if (q.Contains(' ') && !q.EndsWith("*")) try { if (m.Port(q) == null) s.Add($"niveau {n.n} : {q}"); } catch (Exception) { s.Add($"niveau {n.n} : port {q}"); } }
                for (int k = 0; k <= n.etapes.Length; k++) if ((k == 0 ? Lecons.Cours(n.n) : Lecons.Etape(n.n, k - 1)) == null) s.Add($"niveau {n.n} : leçon {k} absente"); }
            return string.Join(" ; ", s);
        }
    }
}
