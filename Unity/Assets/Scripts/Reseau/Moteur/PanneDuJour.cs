using System;
using System.Linq;

namespace Reseau
{
    /// La panne du jour : un bâtiment qui marche, un seul défaut, la plainte d'un utilisateur, cinq minutes. Le même défaut pour tout le monde ce jour-là.
    public static partial class Programme
    {
        public const int Panne = 100;
        public static readonly (string plainte, string lecon, Action<Monde> casser, Action<Monde> reparer)[] Defauts =
        {
            ("Mon poste ETU n'a plus de réseau du tout. Hier soir, ça marchait.", "Un port peut être fermé à la main : il reste éteint, même avec un bon câble.", m => m.Regler("SW1", "interface gi1/0/1", "shutdown"), m => m.Regler("SW1", "interface gi1/0/1", "no shutdown")),
            ("ETU a changé de bureau, et depuis, plus rien.", "Le VLAN appartient au port, pas au poste.", m => m.Regler("SW1", "interface gi1/0/1", "switchport access vlan 80"), m => m.Regler("SW1", "interface gi1/0/1", "switchport access vlan 30")),
            ("J'ai retapé l'adresse de ETU moi-même, et maintenant il est tout seul.", "Un chiffre oublié suffit à changer de réseau.", m => m.P("ETU").Regler("10.10.3.11", M24, "10.10.30.1"), m => m.P("ETU").Regler("10.10.30.11", M24, "10.10.30.1")),
            ("ETU joint son voisin de bureau, mais ni le serveur, ni Internet.", "Sans bonne passerelle, on reste dans son réseau.", m => m.P("ETU").Regler("10.10.30.11", M24, "10.10.30.254"), m => m.P("ETU").Regler("10.10.30.11", M24, "10.10.30.1")),
            ("L'administration ne joint plus rien. Les étudiants, eux, travaillent.", "Un trunk ne transporte que les VLAN permis.", m => m.Regler("SW1", "interface gi1/0/23", "switchport trunk allowed vlan 30,80"), m => m.Regler("SW1", "interface gi1/0/23", "switchport trunk allowed vlan 30,40,80")),
            ("Depuis qu'on a touché à SW2, ADM est coupé du monde.", "Un lien entre switchs doit être en trunk des deux côtés.", m => m.Regler("SW2", "interface gi1/0/24", "switchport mode access"), m => m.Regler("SW2", "interface gi1/0/24", "switchport mode trunk")),
            ("ADM a un voyant vert, une bonne adresse, et rien ne passe.", "Un VLAN effacé d'un switch éteint tous les ports qui l'utilisaient.", m => m.Regler("SW2", "no vlan 40"), m => m.Regler("SW2", "vlan 40")),
            ("ADM ne sort plus de son réseau. Le câble est bon, on l'a changé.", "La passerelle se règle sur le poste, pas sur le switch.", m => m.P("ADM").Regler("10.10.40.11", M24, null), m => m.P("ADM").Regler("10.10.40.11", M24, "10.10.40.1")),
            ("Plus personne n'a Internet. Le serveur du bâtiment, lui, répond.", "La route par défaut doit pointer vers le routeur de l'opérateur.", m => m.Regler("R1", "no ip route 0.0.0.0 0.0.0.0 203.0.113.1", "ip route 0.0.0.0 0.0.0.0 203.0.113.9"), m => m.Regler("R1", "no ip route 0.0.0.0 0.0.0.0 203.0.113.9", "ip route 0.0.0.0 0.0.0.0 203.0.113.1")),
            ("Internet est tombé pour tout le monde après une mise à jour du routeur.", "La traduction d'adresses a besoin d'un dehors.", m => m.Regler("R1", "interface gi0/0/1", "no ip nat outside"), m => m.Regler("R1", "interface gi0/0/1", "ip nat outside")),
            ("Le routeur joint l'opérateur, mais aucun poste ne sort.", "La liste dit qui a le droit d'être traduit.", m => m.Regler("R1", "no access-list 1", "access-list 1 permit 10.20.0.0 0.0.255.255"), m => m.Regler("R1", "no access-list 1", "access-list 1 permit 10.10.0.0 0.0.255.255")),
            ("Seuls les étudiants n'ont plus Internet. Le serveur leur répond encore.", "Chaque réseau du dedans doit être déclaré sur son interface.", m => m.Regler("R1", "interface gi0/0/0.30", "no ip nat inside"), m => m.Regler("R1", "interface gi0/0/0.30", "ip nat inside")),
            ("Le serveur ne répond plus à personne. Pourtant il est allumé.", "Le serveur reçoit la question, mais ne sait pas par où répondre.", m => m.P("SRV").Regler("10.10.80.10", M24, "10.10.80.254"), m => m.P("SRV").Regler("10.10.80.10", M24, "10.10.80.1")),
            ("On a passé l'aspirateur sous le bureau de ADM. Depuis, plus rien.", "Un cordon peut être coupé sans que cela se voie.", m => m.sim.cables_coupes.Add(m.Port("ADM")), m => m.sim.Relier(m.Port("ADM"), m.Port("SW2 Gi1/0/1"))),
            ("Le routeur a redémarré, et l'administration n'a plus de passerelle.", "Une sous-interface se ferme seule, sans toucher aux autres.", m => m.Regler("R1", "interface gi0/0/0.40", "shutdown"), m => m.Regler("R1", "interface gi0/0/0.40", "no shutdown")),
        };
        /// Le défaut d'une date : un tour complet avant de revoir le même.
        public static int DuJour(DateTime d) { int j = (int)(d.Date - new DateTime(2026, 1, 1)).TotalDays, tour = Math.DivRem(j, Defauts.Length, out int k); if (k < 0) { k += Defauts.Length; tour--; } var h = new Random(tour * 7919 + 13); return Enumerable.Range(0, Defauts.Length).OrderBy(_ => h.Next()).ElementAt(k); }
        public static Niveau PanneDuJour(int k)
        {
            var d = Defauts[k]; bool Tout(Monde m) => m.Joint("ETU", "198.51.100.10") && m.Joint("ADM", "198.51.100.10") && m.Joint("ETU", "10.10.80.10") && m.Joint("ADM", "10.10.80.10");
            return new() { n = Panne, etoiles = 3, minutes = 5, titre = "La panne du jour", lieu = "Le bâtiment", nouveaute = "Dépannage", objectif = "Un seul défaut. Cinq minutes. Tout doit remarcher.", histoire = d.plainte, mots = new[] { "du plus près au plus loin", "un seul changement à la fois" }, commandes = new[] { "ping", "ipconfig", "show interfaces status", "show vlan brief", "show interfaces trunk", "show ip route", "show running-config" },
                monter = m => { Batiment(m); foreach (var x in new[] { "R1", "SW1", "SW2" }) m.Garder(x); m.sim.Avancer(35); d.casser(m); foreach (var x in new[] { "R1", "SW1", "SW2" }) m.Garder(x); },
                etapes = new[] { E("ETU et ADM doivent joindre SRV, 10.10.80.10, et Internet, 198.51.100.10. Trouve le défaut, répare, puis prouve-le depuis le poste en panne.", m => Tout(m) && (m.Repond("ETU", "198.51.100.10") || m.Repond("ADM", "198.51.100.10") || m.Repond("ETU", "10.10.80.10") || m.Repond("ADM", "10.10.80.10")), "Qui est touché ? Un seul poste, un étage, ou tout le monde ? La réponse dit où chercher.", "Étudiants en VLAN 30, administration en 40, serveur en 80. SW1 port 23 vers SW2 port 24, SW1 port 24 vers R1.", d.lecon, m => m.Effacer()) },
                reproches = m => R((new[] { "R1", "SW1", "SW2" }.Any(x => !m.Garde(x)), "La réparation n'est pas enregistrée : demain, même panne.")) };
        }
    }
}
