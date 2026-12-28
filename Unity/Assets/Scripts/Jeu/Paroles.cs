using System.Collections.Generic;

/// Ce que dit le Mentor au prologue et pendant la visite. Une ligne par voix : l'identifiant est celui du fichier son.
public static class Paroles
{
    public static readonly Dictionary<string, string> L = new()
    {
        // ------------------------------------------------ prologue : la salle
        ["ment_p01"] = "Bonsoir. Je suis le Mentor du club. Demain à 8 h, quarante personnes arrivent, et pas une machine n'a de réseau. On répare ça ce soir, toi et moi.",
        ["ment_p02"] = "Suis toujours le repère orange : il te montre où aller. En bas à gauche, le plan te montre le chemin. Commence par regarder l'écran de ce poste.",
        ["ment_p03"] = "Tu vois ? Il est allumé, mais il n'a pas de réseau. Un réseau, c'est simple : des machines reliées entre elles pour se parler. Celle-là ne peut parler à personne.",
        ["ment_p04"] = "Chaque poste a un câble qui va jusqu'à une prise, au mur. Va lire le numéro de celle-ci. C'est lui qui va nous guider.",
        ["ment_p05"] = "Retiens ce numéro. Derrière le mur, un câble part de cette prise et court jusqu'au local technique. Là-bas, on retrouvera exactement le même numéro.",
        ["ment_p06"] = "Ton carnet garde ce que tu découvres et ce qu'il te reste à faire. Si tu es perdu, ouvre-le. Essaie maintenant.",
        // ------------------------------------------------ la clé
        ["ment_p07"] = "Bien. Tous les câbles vont au local technique, et il est fermé à clé. C'est le gardien qui a la clé. Viens, je t'accompagne.",
        ["ment_p08"] = "Merci, chef. Le local est au bout du couloir. Suis-moi.",
        // ------------------------------------------------ le local
        ["ment_p09"] = "Voilà le cœur du réseau. Tous les câbles de la salle arrivent ici, dans ce coffret. Tourne la clé, puis ouvre la porte.",
        ["ment_p10"] = "Ça, c'est le panneau de brassage. Chaque port est l'autre bout d'une prise de la salle. Il ne réfléchit pas, il n'a pas de courant : il prolonge les câbles du mur, c'est tout.",
        ["ment_p11"] = "Ça, c'est le switch. C'est lui qui fait parler les machines entre elles. Un message entre par un port, et il ressort seulement par le port de celui qui doit le recevoir.",
        ["ment_p12"] = "Ça, c'est le bandeau de prises. Il donne le courant au matériel du coffret. Un seul interrupteur, et tout s'éteint : on y touche avec respect.",
        ["ment_p13"] = "Et ça, ce sont les cordons. Un cordon relie un port du panneau à un port du switch. Sans lui, le câble du mur ne mène nulle part.",
        ["ment_p14"] = "Voyons si tu as compris. Montre-moi, sur le panneau, le port qui correspond à la prise numéro sept de la salle.",
        ["ment_p15"] = "C'est ça. Le poste, la prise au mur, le câble dans le mur, le panneau, le cordon, le switch. Voilà tout le chemin. Retiens-le : il est le même dans tous les bâtiments du monde.",
        // ------------------------------------------------ le courant
        ["ment_p16"] = "Le switch est éteint. Regarde son cordon d'alimentation : il est bien branché derrière le switch, mais l'autre bout pend. Prends la fiche et branche-la sur le bandeau.",
        ["ment_p17"] = "La fiche est en place. Maintenant, allume le bandeau.",
        ["ment_p18"] = "Il démarre. Un switch, c'est un ordinateur : il se teste, puis il charge son programme. Quand le voyant SYST reste vert, sans clignoter, il est prêt.",
        ["ment_p19"] = "En attendant, regarde les voyants, un par port. Éteint : rien ne répond au bout. Orange : le port s'ouvre. Vert : le lien marche.",
        // ------------------------------------------------ les quatre derniers ports
        ["ment_p20"] = "L'équipe a déjà remis seize cordons cet après-midi. Regarde comme c'est rangé. Il en reste quatre, les ports un à quatre : ils sont pour toi.",
        ["ment_p21"] = "Prends un cordon bleu dans le bac. Un bout dans le port du panneau, l'autre dans le port du switch qui a le même numéro. Pousse jusqu'au clic : sans clic, ça ne tient pas.",
        ["ment_p22"] = "Regarde le voyant. Il est orange : pendant quelques secondes, le switch écoute, pour être sûr que ce câble ne crée pas une boucle. Ensuite, il passe au vert.",
        ["ment_p23"] = "Vert ! Un poste de la salle vient de retrouver le réseau, et c'est grâce à toi. Continue avec les autres.",
        // ------------------------------------------------ le poste muet
        ["ment_p24"] = "Attends. Un voyant reste éteint : ce poste n'a toujours rien. Beaucoup changeraient tout, au hasard. Nous, on cherche. Et pour chercher, on teste.",
        ["ment_p25"] = "Dans ce cordon, il y a huit petits fils. Dehors, il a l'air neuf. Dedans, un seul fil est coupé, et plus rien ne passe. Tu ne l'aurais jamais vu à l'œil.",
        ["ment_p26"] = "Prends un cordon neuf et refais la même liaison. Même port du panneau, même port du switch.",
        // ------------------------------------------------ au propre
        ["ment_p27"] = "Pour chacun de tes cordons, vise une fiche et appuie sur la touche affichée. Le cordon se range, et une étiquette dit d'où il vient et où il va.",
        ["ment_p28"] = "Propre. Ferme le coffret : la poussière et les curieux restent dehors.",
        ["ment_p29"] = "Demain, quarante personnes vont s'asseoir ici et travailler sans même penser au réseau. C'est ça, du bon travail : personne ne le remarque.",
        ["ment_p30"] = "Et tu as fini avant 21 h. Le club t'offre le repas.",
        // ------------------------------------------------ quand on lui parle
        ["ment_p31"] = "Suis le repère orange. Si tu hésites, regarde la consigne en haut à gauche : elle te dit quoi faire, et comment.",
        ["ment_p32"] = "Prends ton temps, je reste avec toi.",
        // ------------------------------------------------ visite : l'arrivée
        ["ment_v01"] = "Bienvenue à la Maison du Réseau. Avant de te laisser travailler, je te présente le matériel, pièce par pièce. Regarde ce que montre le repère orange, et je t'explique.",
        ["ment_v02"] = "Tu peux tout regarder, rien ne casse. À la fin, je te poserai quelques questions. Suis-moi.",
        // borne
        ["ment_v03"] = "Lève la tête. Cette boîte blanche au plafond, c'est une borne Wi-Fi. Elle fait la même chose qu'un câble, mais par radio. Un seul câble la relie au switch : il lui apporte le réseau et le courant.",
        // répartiteur
        ["ment_v04"] = "Voici le répartiteur de l'étage. Tous les câbles des bureaux de cet étage arrivent dans cette armoire. Il y en a une par étage, parce qu'un câble de cuivre ne doit pas dépasser cent mètres.",
        // labo
        ["ment_v05"] = "Voici un laboratoire. C'est ici que tu vas jouer la plupart des niveaux : des postes, une baie, et le droit de te tromper.",
        ["ment_v06"] = "Une baie, c'est une armoire pour le matériel réseau. Tous les appareils ont la même largeur, dix-neuf pouces. La hauteur se compte en unités : celle-ci en a quarante-deux.",
        ["ment_v07"] = "En haut, le panneau de brassage. Tu le connais : chaque port est l'autre bout d'une prise du mur. Le poste numéro un arrive au port un.",
        ["ment_v08"] = "Juste en dessous, le passe-fils. Il ne sert qu'à guider les cordons. Ça a l'air de rien, mais une baie rangée se dépanne en deux minutes. Une baie en désordre, en deux heures.",
        ["ment_v09"] = "Le switch, un Catalyst 9200. Il relie les machines d'un même réseau. Il apprend tout seul qui est branché sur quel port, et n'envoie chaque message qu'au bon endroit.",
        ["ment_v10"] = "Le routeur, un ISR 4331. Le switch relie des machines ; le routeur, lui, relie des réseaux. C'est la porte de sortie : pour aller ailleurs, tout passe par lui.",
        ["ment_v11"] = "Le petit bloc, juste à droite des deux prises, c'est un module. On le choisit selon le câble : cuivre ici, fibre pour les longues distances. On change le module, pas le routeur.",
        ["ment_v12"] = "Tout en bas, le bandeau de prises. Il donne le courant à toute la baie. Quand plus rien ne s'allume, on commence toujours par regarder là.",
        ["ment_v13"] = "Et voilà ton outil : un portable et un câble console, le câble bleu ciel. Pour parler à un switch ou à un routeur neuf, on se branche directement dessus, par sa prise console.",
        // table
        ["ment_v14"] = "Sur cette table, j'ai posé les petits appareils. Approche, on les regarde un par un.",
        ["ment_v15"] = "Le pare-feu. C'est le gardien du réseau : il est placé entre nous et Internet, il regarde chaque message, et il ne laisse passer que ce qu'on a autorisé.",
        ["ment_v16"] = "Le téléphone du bureau. Il ne passe plus par une ligne téléphonique : la voix est découpée en petits paquets et voyage sur le même réseau que les ordinateurs.",
        ["ment_v17"] = "Le testeur de câble. Tu t'en es déjà servi : il vérifie les huit fils un par un. Celui qui devine perd sa soirée. Celui qui teste rentre chez lui.",
        ["ment_v18"] = "Un cordon réseau. Au bout, une fiche RJ45 et ses huit contacts dorés. La petite languette en plastique, c'est l'ergot : il fait le clic, et il empêche la fiche de sortir.",
        // serveurs
        ["ment_v19"] = "Ici, on ne court pas et on ne boit rien : c'est la salle des serveurs. S'il fait trop chaud, tout s'arrête. S'il n'y a plus de courant, tout s'arrête.",
        ["ment_v20"] = "Un serveur est un ordinateur sans écran ni clavier. Il ne sert pas une personne, il en sert des centaines : les sites, les fichiers, les comptes de tout le monde sont là-dedans.",
        ["ment_v21"] = "En bas de la baie, l'onduleur. Il est plein de batteries. Quand le courant saute, il prend le relais en un instant, le temps que le groupe démarre ou que l'on éteigne proprement.",
        ["ment_v22"] = "Regarde l'allée : les baies se font face. L'air froid arrive entre elles, traverse le matériel, et ressort chaud de l'autre côté. On ne mélange jamais les deux.",
        ["ment_v23"] = "Au bout, les climatiseurs. Ils refroidissent la salle jour et nuit. Une panne de climatisation, ici, est aussi grave qu'une panne de courant.",
        // questions
        ["ment_v24"] = "À toi, maintenant. Je pose la question, et tu regardes la réponse. Pas de repère, cette fois.",
        ["ment_v25"] = "Montre-moi l'appareil qui relie les machines d'un même réseau.",
        ["ment_v26"] = "Montre-moi l'appareil qui permet de sortir vers un autre réseau.",
        ["ment_v27"] = "Montre-moi ce qui prolonge les câbles du mur, sans courant et sans réfléchir.",
        ["ment_v28"] = "C'est ça.",
        ["ment_v29"] = "Non, pas celui-là. Regarde encore, tu as le temps.",
        ["ment_v30"] = "Je te le montre : suis le repère.",
        // fin
        ["ment_v31"] = "Voilà, tu connais la maison. Tu n'as pas besoin de tout retenir : à chaque niveau, je t'expliquerai ce qu'il faut. On commence quand tu veux.",
        // ------------------------------------------------ dans les niveaux
        ["ment_g01"] = "Ça marche. Relis ton travail, puis termine le niveau depuis un poste.",
        ["ment_g02"] = "Bien. On passe à la suite.",
        ["ment_g03"] = "C'est ça. Étape suivante.",
        ["ment_g04"] = "Exact. Continue.",
        ["ment_g05"] = "Tu veux de l'aide ? Regarde la consigne en haut à gauche, et suis le repère orange. Si ça ne suffit pas, demande-moi un indice."
    };
    public static string De(string id) => L[id];
}
