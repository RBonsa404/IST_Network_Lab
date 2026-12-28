using System.Collections.Generic;

namespace Reseau
{
    /// Le cours du Mentor. Pour chaque niveau : d'abord l'idée du jour, puis une explication par étape, dite au moment où l'on en a besoin.
    /// Jamais de commande ni d'adresse ici : la leçon explique, la consigne dit quoi faire, l'indice donne la commande.
    public static class Lecons
    {
        /// L'idée du niveau, ou rien.
        public static string Cours(int n) => T.TryGetValue(n, out var l) ? l[0] : null;
        /// L'explication de l'étape k (la première porte le numéro 0), ou rien.
        public static string Etape(int n, int k) => T.TryGetValue(n, out var l) && k >= 0 && k + 1 < l.Length ? l[k + 1] : null;
        public static IEnumerable<(string id, string texte)> Toutes { get { foreach (var x in T) for (int k = 0; k < x.Value.Length; k++) yield return ($"lec_{x.Key:00}_{k}", x.Value[k]); } }

        static readonly Dictionary<int, string[]> T = new()
        {
            [1] = new[] {
                "Un réseau, c'est des machines qui se parlent. Il faut trois choses : un câble, un appareil au milieu qui fait passer les messages, et une adresse pour chacun. On va les poser une par une.",
                "Le switch est comme un carrefour : chaque poste y a sa route. Chaque poste arrive par le mur au panneau, en haut de la baie. Prends un cordon neuf sur le bureau : un bout dans le port du panneau, l'autre dans un port du switch. Puis patiente : le voyant passe de l'orange au vert.",
                "Le câble est là. Est-ce que les postes se parlent ? On ne le suppose pas, on le demande. Le ping envoie un petit message et attend la réponse. Assieds-toi devant le poste A et essaie. S'il échoue, c'est normal : il nous apprend quelque chose.",
                "Un poste sans adresse, c'est une maison sans numéro : le facteur ne sait pas où aller. On donne donc une adresse à chacun. Le début est le même pour tous, c'est le quartier. La fin change, c'est la maison. Le masque dit où s'arrête le quartier.",
                "Maintenant, chacun a son numéro. Avant d'envoyer, le poste A crie dans le réseau : qui a cette adresse ? B répond avec son adresse physique, gravée dans sa carte. Cette question s'appelle ARP. Refais le ping, et cette fois, regarde la réponse.",
                "Le switch tient une liste : telle machine, tel port. Quand je déplace un câble, sa liste est fausse, mais pas longtemps. Dès que le poste parle, il corrige. Attends le voyant vert, puis relance le ping."},
            [2] = new[] {
                "Un switch obéit même quand on ne le règle pas. Mais un professionnel lui parle. On branche un câble spécial, le câble console, et on lui écrit des ordres. C'est ce que tu vas faire toute ta carrière.",
                "Passe derrière la baie, au portable. Branche la fiche USB, puis l'autre bout dans la prise console du switch. Ouvre l'écran. Tu arrives en simple visiteur : tu peux regarder, pas toucher. Il faut demander les droits, avec un mot anglais qui veut dire autoriser.",
                "Il y a plusieurs pièces dans un switch : l'entrée, le bureau, et l'atelier où l'on change les réglages. Entre dans l'atelier, la configuration, puis donne un nom. Un appareil sans nom, un jour ou l'autre, on débranche le mauvais.",
                "Le switch apprend en écoutant. Une machine parle, il note son adresse physique et le port. Si personne ne parle, sa liste est vide. Fais donc parler les postes avec un ping, puis demande-lui sa table.",
                "Tu vois ? Le nom a disparu. Le switch a deux mémoires : l'une rapide, qui oublie tout quand le courant tombe, l'autre lente, qui se souvient. Refais ton réglage, puis copie la première dans la seconde. C'est le geste que tout le monde oublie une fois.",
                "Une sauvegarde qu'on n'a pas vérifiée, c'est un espoir. Je coupe encore. Rouvre la console, et lis le nom écrit au début de la ligne."},
            [3] = new[] {
                "Celui qui touche au switch commande tout le réseau. Une porte fermée ne suffit pas : il faut des mots de passe, et un moyen d'entrer à distance sans que personne n'écoute.",
                "Un port peut être fermé par un ordre, même avec un bon câble dedans. Le voyant reste éteint et on change le câble dix fois pour rien. Demande au switch l'état de ses ports, trouve celui qui est désactivé, et rouvre-le.",
                "Deux serrures à poser. La première protège les droits complets : celle-là est chiffrée. La seconde protège la prise console elle-même. Choisis un mot de passe, et demande au switch de l'exiger à l'entrée.",
                "Pour parler au switch de loin, il lui faut une adresse à lui. Mais ses ports n'en ont pas. On crée alors une interface virtuelle, rangée dans un réseau réservé aux techniciens. Donne-lui son adresse, et pense à l'allumer.",
                "Il existe deux façons d'entrer à distance. Telnet envoie ton mot de passe en clair : n'importe qui peut le lire. SSH le chiffre. Il lui faut un nom de domaine, une paire de clés et un compte. Ensuite, on interdit tout le reste.",
                "C'est le moment de vérité. Laisse le câble console, assieds-toi devant le poste A, et entre dans le switch par le réseau, avec ton compte. Si ça marche, tu n'auras plus besoin de descendre au local."},
            [4] = new[] {
                "Aujourd'hui, pas de nouveauté : une méthode. Un bon dépanneur ne cherche pas au hasard. Il part du bas et il monte : le câble, puis le port, puis l'adresse. Et il ne change qu'une chose à la fois.",
                "Quatre postes, plusieurs pannes. Commence par les voyants : un port éteint, c'est un câble ou un port fermé. Un port vert, c'est plus haut : l'adresse ou le masque. Compare toujours un poste malade avec un poste en bonne santé. La différence, c'est la panne."},
            [5] = new[] {
                "Dans un switch neuf, tout le monde voit tout le monde. Pour un club, ça va. Pour une entreprise, non. Le VLAN découpe un seul switch en plusieurs réseaux séparés, sans acheter un seul appareil.",
                "D'abord, on constate. Un étudiant peut joindre l'administration. Ce n'est pas une panne, c'est le réglage d'origine. Fais le ping depuis le poste de l'étudiant : aujourd'hui il passe, et c'est bien le problème.",
                "Imagine deux salles sans porte entre elles. Un VLAN, c'est ça. On lui donne un numéro, que le switch utilise, et un nom, que les humains lisent. Crée les deux, celui des étudiants et celui de l'administration.",
                "Les salles existent, mais personne n'est dedans. Range chaque port dans la sienne. Un port relié à un simple poste s'appelle un port d'accès : il n'appartient qu'à un seul VLAN. Tu peux en régler plusieurs d'un coup.",
                "Deux essais, pas un. L'étudiant doit encore joindre son camarade, et ne plus joindre l'administration. Vérifier que ça bloque est aussi important que vérifier que ça passe."},
            [6] = new[] {
                "Le bâtiment a des étages, et chaque étage a son switch. Les étudiants du premier doivent retrouver ceux du deuxième. On ne va pas tirer un câble par VLAN : un seul suffit, si on met une étiquette sur chaque message.",
                "Essaie d'abord. Les deux étudiants sont dans le même VLAN, avec de bonnes adresses, et pourtant rien ne passe. Le câble entre les étages ne transporte qu'un seul réseau, et ce n'est pas le leur.",
                "Un lien qui porte plusieurs VLAN s'appelle un trunk. Avant d'envoyer, le switch colle une étiquette avec le numéro du VLAN. De l'autre côté, on la lit et on la retire. Les deux bouts doivent être réglés pareil, sinon personne ne se comprend.",
                "Teste chaque VLAN, un par un : un étudiant avec un étudiant, un administratif avec un administratif. Un trunk peut très bien marcher pour l'un et pas pour l'autre.",
                "Par défaut, un trunk laisse tout passer, même ce qui n'a rien à faire là. On ferme. On donne la liste exacte des VLAN autorisés, la même des deux côtés. Moins il y a de portes ouvertes, moins il y a de surprises."},
            [7] = new[] {
                "Un seul câble entre deux switchs, c'est fragile. On en met deux. Mais alors les messages peuvent tourner en rond, sans jamais s'arrêter. Tu vas voir une tempête, puis le protocole qui l'empêche : Spanning Tree.",
                "Regarde bien les voyants après ce ping. Le message part à tout le monde, chaque switch le recopie, et il revient par l'autre câble. Il ne meurt jamais, il se multiplie. En quelques secondes, plus rien ne passe.",
                "Quelqu'un a éteint la protection. Spanning Tree cherche les boucles tout seul, et ferme le port de trop. Rallume-le sur les deux switchs, puis laisse-lui le temps de réfléchir.",
                "Les switchs élisent un chef, qu'on appelle la racine. Tous les chemins se calculent à partir de lui. Si tu ne choisis pas, c'est souvent le plus vieux qui gagne. Choisis toi-même le plus solide.",
                "Un des ports est fermé, et c'est voulu. Il n'est pas en panne, il attend son tour. Demande au second switch où il se trouve, puis vérifie que les postes se parlent.",
                "Voici la preuve. Débranche le câble qui travaille. Le port qui attendait va s'ouvrir tout seul. Laisse passer une trentaine de secondes, puis relance le ping."},
            [8] = new[] {
                "Spanning Tree nous protège, mais il laisse dormir un câble sur deux. On peut faire mieux : attacher les deux câbles ensemble, pour que les switchs n'en voient qu'un seul, deux fois plus large.",
                "On appelle ça un EtherChannel. Les deux switchs se mettent d'accord avec un protocole, LACP. Il faut qu'au moins un des deux propose. Mets les mêmes ports dans le même groupe, des deux côtés.",
                "Lis toujours le résultat. Une lettre à côté de chaque port dit son état. La lettre P, c'est bon : le port travaille dans le groupe. Toute autre lettre veut dire que les deux côtés ne sont pas d'accord.",
                "Débranche un câble, n'importe lequel. Cette fois, pas d'attente : le groupe perd un peu de débit, mais il tient. C'est toute la différence avec le niveau précédent."},
            [17] = new[] {
                "Le Wi-Fi n'a rien de magique : c'est un switch dont les câbles sont des ondes. Et comme les ondes traversent les murs, il faut décider qui entre, et où il arrive une fois entré.",
                "La borne va porter deux réseaux, les membres et les invités, sur un seul câble. Tu connais déjà la solution : son port sur le switch doit porter plusieurs VLAN.",
                "Un réseau sans fil a trois choses : un nom que tout le monde voit, une protection, et une clé. D'origine, la borne attend un serveur de comptes que nous n'avons pas. On le retire, et on met une clé partagée.",
                "Il manque un lien : dans quel VLAN tombent ceux qui se connectent ? C'est le profil de politique qui le dit. Ensuite, une étiquette marie le nom du réseau et la politique. Puis connecte le portable.",
                "Pour les invités, on refait les mêmes gestes, avec un autre nom, une autre clé et un autre VLAN. Mêmes ondes, même borne, et pourtant deux mondes.",
                "Attention au piège. Les VLAN séparent, mais le routeur relie. Sans règle, un invité passe par lui et arrive chez les membres. Il faut lui interdire ce chemin, et lui laisser Internet. Prouve les deux.",
                "Une clé partagée finit toujours par circuler. Le jour où elle fuit, on ne discute pas, on la change. On ferme le réseau, on met la nouvelle, on rouvre, et chacun se reconnecte."},
            [18] = new[] {
                "Un téléphone de bureau est un appareil réseau comme un autre. Mais la voix est fragile : un fichier peut attendre une seconde, une phrase non. On va donc la séparer, puis la faire passer devant.",
                "Un seul câble par bureau, et deux appareils dessus : le téléphone, et le poste branché derrière. Le téléphone met une étiquette sur sa voix, le poste n'en met pas. Le switch a un réglage exprès pour ça : le VLAN voix.",
                "En s'allumant, le téléphone demande deux choses : une adresse, et l'adresse de celui qui gère les appels. C'est le routeur qui répond. Crée la passerelle des téléphones, puis leur réserve d'adresses, avec cette information en plus.",
                "Les téléphones ont leur adresse, ils sont inscrits. Décroche le premier et compose le numéro du second. Ta voix part en petits paquets, une cinquantaine par seconde.",
                "Voilà le problème : quelqu'un copie un gros fichier, et la conversation se coupe. Le câble est plein. On ne l'agrandit pas, on range la file d'attente : la voix d'abord. C'est la qualité de service.",
                "Dernière vérification, celle qu'on oublie. En réglant le téléphone, as-tu cassé le poste derrière lui ? Assieds-toi devant et joins sa passerelle."},
            [20] = new[] {
                "Un site web qu'on ouvre au monde entier, c'est une porte sur la rue. On va lui donner un nom, une adresse publique, et surtout une pièce à part, pour que celui qui force la porte ne soit pas dans la maison.",
                "Deux serveurs, deux places. Celui des noms reste à l'intérieur, avec les autres. Celui du site va sur un autre switch, relié à un autre port du routeur. On appelle cet endroit une zone démilitarisée.",
                "Les gens retiennent des noms, les machines veulent des adresses. Le DNS est l'annuaire entre les deux. Mais un annuaire vide ne sert à rien : ajoute la ligne du site.",
                "L'annuaire existe, il faut encore dire aux postes où il se trouve. Le routeur leur donne déjà une adresse : qu'il leur donne aussi celle de l'annuaire. Le poste doit redemander pour l'apprendre.",
                "De l'extérieur, l'adresse du serveur n'existe pas. Le routeur va tenir une traduction fixe : cette adresse publique, c'est toujours ce serveur. Une seule ligne suffit. Essaie ensuite depuis le client d'Internet.",
                "Maintenant, tout le monde peut frapper à toutes les portes du serveur. On n'en laisse qu'une, celle du web. Pense aux réponses qui reviennent vers les étudiants : si tu les bloques, ils perdent Internet.",
                "Pense comme un attaquant. Si je prends le serveur, où puis-je aller ? La réponse doit être : nulle part. Il a le droit de répondre à qui l'appelle, jamais d'appeler l'intérieur."},
            [21] = new[] {
                "Les adresses que tu connais sont presque épuisées. IPv6 en a tellement qu'on n'en manquera pas. L'écriture change, mais les idées restent : une adresse, un réseau, une passerelle, une route.",
                "Surprise : les postes ont déjà une adresse IPv6, et personne ne la leur a donnée. Elle commence toujours pareil, et ne sert qu'entre voisins du même câble. Lis celle de B, puis essaie de le joindre depuis A.",
                "Pour sortir de son quartier, il faut une vraie adresse. Le routeur annonce le début, le poste fabrique la fin tout seul. Pas de serveur, pas de liste à tenir. Allume le routage IPv6, et regarde les postes se servir.",
                "On ne remplace pas IPv4, on ajoute IPv6 à côté. La même interface porte les deux. On appelle cela la double pile, et c'est ainsi que le monde entier est en train de changer. Fais la même chose vers le second routeur.",
                "Un routeur ne connaît que ses voisins, en IPv6 aussi. Le réseau de C est derrière l'autre routeur : dis-lui par où passer. Tu as déjà fait cette route, seule l'écriture est nouvelle."},
            [22] = new[] {
                "Deux bâtiments, et Internet entre les deux. On va construire un couloir privé à travers la rue : un tunnel. Puis on va le rendre opaque, pour que personne ne voie ce qui passe dedans.",
                "Un tunnel, c'est une enveloppe dans une enveloppe. À l'intérieur, tes adresses privées. À l'extérieur, les adresses publiques des deux routeurs. Chaque bout doit connaître l'autre, comme dans un miroir.",
                "Le couloir est ouvert, mais personne ne sait qu'il existe. Ajoute une route de chaque côté : pour aller là-bas, passe par le tunnel. Une route dans un seul sens, et le message part sans jamais revenir.",
                "Un tunnel seul ne cache rien. Pour chiffrer, les deux routeurs doivent être d'accord sur la méthode, la clé, et la protection des paquets. Écris les mêmes réglages des deux côtés, puis pose-les sur le tunnel. Une seule différence, et tout tombe.",
                "Ne crois pas le réglage, crois les compteurs. Envoie un ping, puis demande au routeur combien de paquets il a chiffrés. Et vérifie qu'Internet marche toujours, sans passer par le tunnel."},
            [9] = new[] {
                "Un switch relie des machines d'un même réseau. Pour aller dans un autre réseau, il faut un routeur. C'est lui la frontière : un pied dans chaque réseau, et il fait passer les messages de l'un à l'autre.",
                "Contrairement au switch, un routeur arrive toutes portes fermées. Pour chaque interface, trois gestes : on y entre, on lui donne une adresse, on l'ouvre. Oublier le troisième, c'est l'erreur la plus courante du métier.",
                "Même chose de l'autre côté, avec une adresse d'un autre réseau. Un routeur refuse deux interfaces dans le même réseau : il n'aurait rien à relier.",
                "Les postes ne savent pas encore que le routeur existe. La passerelle, c'est la sortie du quartier : tout ce qui n'est pas d'ici, on le lui confie. Donne à chaque poste l'adresse du routeur de son côté.",
                "Le message sort du réseau de A, passe par le routeur, et entre dans celui de B. Fais le ping, puis demande le chemin : tu verras le routeur au milieu. C'est exactement ainsi qu'Internet marche, avec plus d'étapes."},
            [10] = new[] {
                "Les VLAN séparent, le routeur relie. Mais avec dix VLAN, il faudrait dix ports. L'astuce tient en un seul câble, avec des étiquettes. On l'appelle le routeur sur un bâton.",
                "Le câble qui monte au routeur doit porter les trois VLAN. Tu sais déjà faire : c'est un trunk, comme entre deux étages. On commence toujours par le switch.",
                "Côté routeur, on découpe une seule prise en plusieurs interfaces. Chacune a le numéro de son VLAN et une adresse, qui sera la passerelle. Donne le numéro avant l'adresse, sinon le routeur refuse. Et ouvre l'interface principale.",
                "Suis le message en pensée : il monte avec l'étiquette du premier VLAN, le routeur la change, et il redescend avec une autre. Le même câble, deux fois. Fais les deux ping."},
            [11] = new[] {
                "Régler une adresse à la main, ça va pour trois postes. Pour cent, on se trompe. Le DHCP distribue les adresses tout seul : le poste demande, le serveur prête.",
                "Demande au poste son adresse. Si elle commence par cent soixante-neuf, deux cent cinquante-quatre, ce n'est pas une vraie : il a demandé, personne n'a répondu, il s'est débrouillé. Retiens ce signe, il te servira toute ta vie.",
                "Notre routeur va servir de distributeur. On met d'abord de côté les premières adresses, pour les équipements. Ensuite on crée la réserve : le réseau, et la passerelle à annoncer.",
                "Le poste crie : qui peut me donner une adresse ? Le serveur propose, le poste accepte, le serveur confirme. Quatre messages, moins d'une seconde. Fais redemander les deux postes.",
                "Un cri ne traverse pas un routeur. Le poste du labo est derrière le second : sa demande n'arrive jamais. On ne met pas un serveur partout, on demande au routeur du milieu de porter la demande. Cela s'appelle un relais."},
            [12] = new[] {
                "Deux bâtiments, deux routeurs. Chacun connaît ce qu'il touche, et rien de plus. Pour aller plus loin, il faut lui apprendre le chemin. C'est la route statique, écrite à la main.",
                "Lis la table du routeur, c'est sa carte. Chaque ligne est un réseau qu'il sait atteindre. Le réseau de l'autre bâtiment n'y est pas : alors il jette le message.",
                "Une route se dit en une phrase : pour aller dans ce réseau, passe par ce voisin. Le voisin, c'est l'adresse du routeur d'en face, celle que tu peux toucher directement.",
                "Le message arrive, mais la réponse se perd. L'autre routeur ne connaît pas le chemin du retour. Dans un réseau, on pense toujours deux fois : l'aller, puis le retour."},
            [13] = new[] {
                "Toutes les machines du bâtiment veulent Internet, et l'opérateur ne donne qu'une adresse. Le routeur va parler au nom de tous, et se souvenir de qui a demandé quoi. C'est la traduction d'adresses, le NAT.",
                "On ne peut pas écrire une route pour chaque site du monde. On écrit la route par défaut : tout ce que tu ne connais pas, donne-le à l'opérateur. C'est la dernière ligne, celle qu'on lit quand rien d'autre ne va.",
                "Essaie. Le message part, et rien ne revient. Ton adresse est privée : elle sert dans des millions de bâtiments, personne sur Internet ne sait où te répondre.",
                "D'abord, on dit qui aura le droit d'être traduit. C'est une liste. Elle utilise un masque à l'envers : là où il y a zéro, l'adresse doit être identique. Là où il y a deux cent cinquante-cinq, peu importe.",
                "Trois réglages, et il faut les trois : qui on traduit et vers quelle adresse, où est l'intérieur, où est l'extérieur. Le mot overload permet à tout le monde de partager la même adresse, grâce aux numéros de port.",
                "Fais sortir les deux postes, puis lis le carnet du routeur. Une seule adresse publique, mais un numéro différent pour chacun : c'est ainsi qu'il rend la bonne réponse au bon poste."},
            [14] = new[] {
                "Écrire les routes à la main, c'est long, et quand un câble tombe, elles sont fausses. Avec OSPF, les routeurs se parlent, dessinent la carte ensemble et la corrigent tout seuls.",
                "On allume OSPF sur chaque routeur, et on lui dit quels réseaux il a le droit de raconter. Ici, tous ceux qui commencent par dix. Mets tout le monde dans la même zone, la zone zéro.",
                "Regarde d'abord s'ils se connaissent : la liste des voisins. Puis lis la table des routes. Celles qui portent la lettre O, personne ne les a écrites, elles ont été apprises.",
                "Chaque lien a un coût : plus il est rapide, moins il coûte. OSPF additionne et prend le total le plus bas. Ici, le chemin direct gagne.",
                "Le moment que je préfère. Débranche le lien direct. Les routeurs s'en aperçoivent, refont la carte, et passent par l'autre côté. Relance le ping, sans rien taper d'autre."},
            [15] = new[] {
                "Le routeur relie tout le monde, sans se demander qui a le droit. À toi de lui donner des règles. On les appelle des listes d'accès : une suite de oui et de non, lue de haut en bas.",
                "On constate avant de corriger. L'étudiant atteint le poste de la comptabilité. Garde ce résultat en tête : tout à l'heure, le même essai devra échouer.",
                "Le routeur lit ta liste ligne par ligne et s'arrête à la première qui convient. Donc l'interdiction d'abord, l'autorisation générale ensuite. Et attention : à la fin de chaque liste, il y a un non que personne n'a écrit.",
                "Une liste écrite ne fait rien tant qu'on ne l'a pas posée sur une porte. Mets-la là où les étudiants entrent dans le routeur. Un message interdit n'a pas à voyager pour rien.",
                "Deux preuves encore : ce qui doit être bloqué l'est, et ce qui doit passer passe. Une règle trop large est une panne que tu as fabriquée toi-même."},
            [19] = new[] {
                "Un poste ne connaît qu'une passerelle. Si ce routeur s'éteint, tout s'arrête. On en met deux, et on leur fait partager une adresse, comme deux gardiens pour un seul poste. C'est le HSRP.",
                "Chaque routeur garde sa propre adresse. En plus, ils en partagent une troisième, virtuelle : c'est elle que les postes utilisent. Le même groupe et la même adresse, des deux côtés.",
                "Un seul des deux travaille, l'autre surveille. Celui qui a la plus grande priorité gagne. Donne l'avantage au premier, et dis-lui de reprendre sa place quand il revient d'une panne.",
                "Le poste appelle l'adresse partagée. Il ne sait pas quel routeur lui répond, et c'est tout l'intérêt.",
                "J'ai éteint le premier. Le second n'entend plus son collègue, attend quelques secondes, et prend sa place. Laisse-lui ce temps, puis relance."},
            [16] = new[] {
                "Certaines attaques viennent de l'intérieur, et souvent sans méchanceté : une box apportée de la maison, un portable branché n'importe où. Le switch peut se défendre tout seul, si on le lui apprend.",
                "Ce poste a une adresse, mais pas une des nôtres. Quelqu'un d'autre distribue des adresses dans la salle, plus vite que notre routeur. Lis l'adresse et la passerelle : elles trahissent le coupable.",
                "On apprend au switch à qui faire confiance. Un seul port mène au vrai serveur. Toute offre d'adresse qui arrive par un autre port sera jetée. Active la surveillance, choisis le VLAN, puis marque le bon port.",
                "La box est toujours branchée, et elle répond encore. Mais le switch ne laisse plus passer sa voix. Fais redemander les deux postes, et regarde qui leur répond.",
                "Une prise réseau dans un mur, c'est une porte. On va dire au port : tu connais une seule machine, et tu refuses les autres. Le port apprend la première qui parle, et la retient.",
                "Le port s'est fermé tout seul : il a vu une machine inconnue. C'est exactement ce qu'on voulait. Trouve l'intrus, rends sa place au vrai poste, puis éteins et rallume le port. Il ne se rouvre pas sans toi."},
            [23] = new[] {
                "Une vraie nuit d'astreinte. Plusieurs pannes à la fois, et personne ne t'a dit lesquelles. Respire, prends une personne à la fois, et monte marche par marche. Écris ce que tu changes.",
                "Commence près du poste. Est-ce qu'il a un lien ? Est-ce que son port est ouvert, dans le bon VLAN ? Est-ce que son adresse est juste ? Tant que la passerelle ne répond pas, inutile de regarder plus loin.",
                "Celui-ci est derrière un second switch. Son VLAN doit exister partout, et passer sur chaque lien du chemin. Regarde le câble entre les deux switchs, d'un côté puis de l'autre.",
                "Il joint son propre réseau, mais aucun autre. Ce symptôme a presque toujours la même cause : il ne sait pas par où sortir.",
                "Tout marche à l'intérieur, rien vers l'extérieur. La panne est donc sur le routeur. Une route, une liste, une traduction, un intérieur, un extérieur : vérifie les cinq, dans l'ordre."},
            [24] = new[] {
                "Tu sais tout ce qu'il faut. Cette fois, je ne te donne rien d'autre qu'une baie vide et un plan. On monte le réseau entier d'un bâtiment, dans l'ordre : les câbles, les noms, les réseaux, les adresses, la sortie, la sécurité, la recette.",
                "Lis le plan deux fois avant de toucher un câble. Fais un lien après l'autre, et vérifie le port avant d'enclencher. Un câble mal placé maintenant, c'est une heure de recherche plus tard.",
                "On nomme d'abord, pour savoir où l'on est. Ensuite les VLAN sur les deux switchs, les ports des postes, et enfin les liens entre appareils. Le même VLAN doit exister partout où il passe.",
                "Une passerelle par VLAN, sur un seul câble. N'oublie pas d'ouvrir l'interface principale : sans elle, les autres restent mortes.",
                "Personne ne réglera les postes à la main. Deux VLAN, donc deux réserves, et les dix premières adresses de chacune gardées pour nous. Ensuite, fais demander chaque poste.",
                "La sortie vers Internet. Dis-toi la phrase dans l'ordre : mon adresse, ma route, qui je traduis, où est le dedans, où est le dehors. S'il manque un mot, rien ne sort.",
                "Le réseau marche : il faut maintenant le limiter. Les étudiants gardent Internet, mais n'atteignent pas l'administration. Prouve les deux, le non comme le oui.",
                "On finit toujours par la recette. Enregistre chaque appareil, puis préviens-moi. Je coupe le courant pour de vrai. Si tout revient sans que tu touches à rien, le réseau est livré."},
            [25] = new[] {
                "Un nouveau campus, et un seul petit bloc d'adresses. Si tu donnes à chacun la même part, il en manquera. On coupe donc à la bonne taille : c'est le découpage en sous-réseaux, la question préférée des examens.",
                "Commence toujours par le plus gros. Cent étudiants : soixante-quatre adresses, c'est trop peu ; cent vingt-huit, c'est bon. Enlève toujours deux adresses, la première et la dernière, elles ne vont à personne. Le masque découle de la taille.",
                "Le bloc suivant commence juste après la fin du précédent. Du plus grand au plus petit, tout s'emboîte sans trou. Écris-le sur une feuille avant de taper : c'est plus rapide que de corriger.",
                "Entre deux routeurs, il n'y a que deux bouts. Un réseau de quatre adresses suffit : deux pour les bouts, deux perdues. Plus grand, ce serait du gaspillage.",
                "Dernière adresse utile : prends la dernière du bloc, et recule d'un. Donne à chaque poste son masque et sa passerelle, puis la route par défaut du campus vers le siège. Et prouve que tout se joint."},
            [26] = new[] {
                "Un seul lien entre deux villes, et une pelle suffit pour tout couper. On ajoute un second chemin, plus lent, qui ne sert qu'en cas de malheur. Tout l'art est de le garder caché jusque-là.",
                "Regarde d'abord comment ça marche aujourd'hui. Dans la table, entre crochets, le premier nombre est une note de confiance. Plus elle est petite, plus la route est aimée.",
                "On écrit une seconde route vers le même endroit, avec une mauvaise note. Tant que la bonne existe, le routeur l'ignore. Le jour où la bonne disparaît, elle sort de l'ombre. C'est une route flottante.",
                "Le secours doit marcher dans les deux sens. Bobo-Dioulasso doit savoir revenir par le même chemin. Le routeur est à trois cents kilomètres : entre dedans à distance, et règle-le comme s'il était devant toi.",
                "Un secours qu'on n'a jamais essayé, c'est une promesse. Débranche la fibre toi-même, et regarde le message prendre l'autre route.",
                "Remets la fibre, et relis la table. La bonne route doit reprendre sa place, et le secours se cacher de nouveau. Un secours qui reste en service coûte cher."},
            [27] = new[] {
                "Trois villes maintenant. On dessine une étoile : le siège au centre, un tunnel vers chaque campus. Et comme personne ne veut écrire toutes les routes, on laisse OSPF les découvrir à travers les tunnels.",
                "Le premier rayon de l'étoile. Tu entres dans le routeur lointain par son adresse publique, c'est la seule porte ouverte. Règle les deux bouts en miroir : ma source, ta destination.",
                "Le second rayon, vers Tenkodogo. Un autre numéro de tunnel, un autre petit réseau. Ne mélange pas les deux : un tunnel, deux bouts, une paire d'adresses.",
                "Pour OSPF, un tunnel est un lien comme les autres. Allume-le sur les trois routeurs, uniquement pour nos réseaux privés. Les adresses publiques n'ont rien à faire dedans. Puis regarde les voisins apparaître.",
                "Vérifie depuis le siège, puis entre les deux campus. Leurs messages passent par le centre, c'est le prix de l'étoile. Simple à régler, mais le centre ne doit jamais tomber."},
            [28] = new[] {
                "Tu es à Ouagadougou, la panne est à Bobo-Dioulasso. Pas de câble à toucher, seulement ce que les appareils racontent. Une règle d'or : ne coupe jamais la branche sur laquelle tu es assis.",
                "Le réseau privé est tombé, mais le routeur répond encore à son adresse publique. Entre par là. Puis remonte : l'interface, le tunnel, le voisin, la route. Compare avec le routeur du siège : ils devraient se ressembler.",
                "Le routeur répond, le serveur non. La panne est entre les deux : c'est le switch. Entre dedans à son tour, et regarde le port du serveur. Est-il ouvert ? Est-il dans le bon VLAN ?",
                "Tout remarche, et tu as envie de fermer. Pas encore. Ce que tu as réparé n'est que dans la mémoire rapide. Enregistre les deux appareils, ou la prochaine coupure de courant te rappellera."},
            [29] = new[] {
                "Le dernier niveau. Trois villes, des tunnels, du chiffrement, des routes qui s'apprennent, des règles, et une coupure de courant à la fin. Rien de nouveau, tout ensemble. Avance par petites étapes, et vérifie chacune.",
                "D'abord l'étoile. Deux tunnels au siège, un sur chaque campus. Vérifie que chaque bout répond avant de passer à la suite : on ne chiffre pas un tunnel qui ne marche pas.",
                "Attention à l'ordre. Dès que tu protèges un bout, le tunnel tombe jusqu'à ce que l'autre soit protégé aussi. Entre donc par l'adresse publique, commence par la ville lointaine, et termine par le siège.",
                "Les routes, maintenant. OSPF partout, dans la même zone. Et le silence du côté des postes : ils n'ont pas besoin d'entendre les routeurs se parler.",
                "La comptabilité ne regarde que le siège. On refuse au plus près de la source, à l'entrée de chaque campus. Et on laisse passer tout le reste, sinon tu coupes les cours de deux villes.",
                "La recette finale. Enregistre les trois routeurs, relis-toi une dernière fois. Quand tu es prêt, je coupe le courant dans les trois villes. Ensuite, on ne touche plus à rien, et on regarde."},
            [Programme.Panne] = new[] {
                "Une panne, une seule, cachée quelque part dans un réseau que tu connais. Rien ne presse : pose-toi les bonnes questions dans le bon ordre.",
                "D'abord, qui est touché ? Un seul poste, et la panne est près de lui. Tout un étage, elle est sur le lien. Tout le monde, elle est au centre. Trouve le poste malade, puis suis le chemin de son message."},
        };
    }
}
