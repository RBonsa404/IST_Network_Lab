<div align="center">

<img src="images/logo-jeu.png" alt="Icône du jeu IST Network Lab" width="112" />

# IST Network Lab

**Le réseau, les mains dedans.**

Jeu de formation aux réseaux du Club Informatique de l'Institut Supérieur de Technologies, Ouagadougou

![Unity](https://img.shields.io/badge/Unity-6000.7-000000?logo=unity&logoColor=white)
![C#](https://img.shields.io/badge/C%23-.NET-512BD4?logo=dotnet&logoColor=white)
![Blender](https://img.shields.io/badge/Blender-5.3-E87D0D?logo=blender&logoColor=white)
![Python](https://img.shields.io/badge/Python-3-3776AB?logo=python&logoColor=white)
![Windows](https://img.shields.io/badge/Windows-10_et_11-0078D4)
![Niveaux](https://img.shields.io/badge/Niveaux-29-F5A623)

**[Page des versions](https://github.com/RBonsa404/IST_Network_Lab/releases)** · l'installateur y sera déposé à la sortie publique

<img src="images/accueil.jpg" alt="Menu d'accueil du jeu, dans la salle du club" width="860" />

</div>

---

## Sommaire

- [Présentation](#présentation)
- [Le jeu en images](#le-jeu-en-images)
- [Ce qu'on y apprend](#ce-quon-y-apprend)
- [Installation](#installation)
- [Configuration](#configuration)
- [Commandes](#commandes)
- [Architecture](#architecture)
- [Structure du dépôt](#structure-du-dépôt)
- [Vérifications](#vérifications)
- [Marques et ressources](#marques-et-ressources)
- [Contact](#contact)

## Présentation

IST Network Lab se joue à la première personne. On marche jusqu'à la baie, on branche ses câbles à la main, on relie son câble console, puis on configure le vrai switch ou le vrai routeur en ligne de commande.

L'histoire commence par une panne, juste avant un concours de programmation au club. Elle continue à la **Maison du Réseau**, un bâtiment à étages où chaque salle a son sujet, du premier ping à trois villes reliées entre elles.

Trois principes guident le projet :

- **Du matériel réel.** Chaque équipement reprend un modèle existant, à la bonne taille, d'après les fiches de son fabricant.
- **De vrais gestes.** Rien ne se branche tout seul. Un port éteint, un mauvais câble ou une commande oubliée ont les mêmes conséquences que dans la vie.
- **Pour toutes les machines.** Le jeu existe en version complète et en version légère. Il lit la configuration du PC au premier lancement et s'y adapte.

## Le jeu en images

| | |
|:---:|:---:|
| <img src="images/ville.jpg" alt="Le campus et la ville" width="420" /><br>Le campus, dans la ville | <img src="images/mentor.jpg" alt="Le Mentor dans la salle du club" width="420" /><br>Le Mentor, guide du début à la fin |
| <img src="images/membres.jpg" alt="Deux membres du club" width="420" /><br>Les membres du club | <img src="images/brancher.jpg" alt="Câbles branchés sur un switch" width="420" /><br>Les câbles se branchent port par port |
| <img src="images/hall.jpg" alt="Le hall de la Maison du Réseau" width="420" /><br>Le hall de la Maison du Réseau | <img src="images/cafeteria.jpg" alt="La cafétéria" width="420" /><br>La cafétéria |
| <img src="images/serveurs.jpg" alt="L'allée de la salle des serveurs" width="420" /><br>La salle des serveurs | <img src="images/sansfil.jpg" alt="Le labo sans fil" width="420" /><br>Le labo sans fil |
| <img src="images/switch.jpg" alt="Un switch dans sa baie" width="420" /><br>Un switch dans sa baie | <img src="images/console.jpg" alt="La configuration d'un VLAN en ligne de commande" width="420" /><br>La configuration en ligne de commande |

## Ce qu'on y apprend

Après le prologue, les 29 niveaux s'enchaînent, de une à cinq étoiles. Une visite guidée présente d'abord le matériel, pièce par pièce.

| Niveau | Titre | Notion | Difficulté |
|:---:|---|---|:---:|
| 1 | Deux postes, un switch | Adresse IP et masque | ★ |
| 2 | Le premier nom | Câble console et ligne de commande | ★ |
| 3 | Fermer la porte | Mots de passe et accès SSH | ★ |
| 4 | Rien ne répond | Méthode de dépannage | ★ |
| 5 | Chacun chez soi | VLAN | ★★ |
| 6 | Un câble pour tous | Trunk 802.1Q | ★★ |
| 7 | La boucle | Spanning Tree | ★★ |
| 8 | Deux liens valent mieux | EtherChannel | ★★ |
| 9 | Le premier routeur | Passerelle et interfaces | ★★★ |
| 10 | Un routeur, trois VLAN | Routage entre VLAN | ★★★ |
| 11 | Les adresses toutes seules | DHCP et relais | ★★★ |
| 12 | La route à la main | Routes statiques | ★★★ |
| 13 | Sortir sur Internet | NAT et PAT | ★★★ |
| 14 | Les routes qui s'apprennent | OSPF | ★★★★ |
| 15 | Qui a le droit ? | Listes de contrôle d'accès | ★★★★ |
| 16 | Le faux serveur | Port-security et DHCP snooping | ★★★★ |
| 17 | Sans fil | Borne, contrôleur, WPA2 | ★★★★ |
| 18 | Allô ? | VLAN voix et priorité | ★★★★ |
| 19 | Le routeur de secours | HSRP | ★★★★ |
| 20 | La salle serveurs | DNS et zone démilitarisée | ★★★★★ |
| 21 | Le nouvel adressage | IPv6 | ★★★★★ |
| 22 | Le tunnel | VPN entre sites | ★★★★★ |
| 23 | La nuit blanche | Quatre pannes à la fois | ★★★★★ |
| 24 | La Maison du Réseau | Projet complet | ★★★★★ |
| 25 | Le plan avant le câble | Découpage VLSM | ★★★★ |
| 26 | Quand la fibre lâche | Route de secours | ★★★★ |
| 27 | L'étoile | Tunnels et OSPF entre villes | ★★★★★ |
| 28 | Au bout du fil | Réparer sans être sur place | ★★★★★ |
| 29 | Trois villes, un réseau | Projet entre sites | ★★★★★ |

### Les autres modes

| Mode | Contenu |
|---|---|
| Visite guidée | le matériel présenté pièce par pièce |
| Atelier libre | poser et câbler ce qu'on veut |
| Panne du jour | un défaut à trouver en cinq minutes |
| Calcul d'adresses | un entraînement sans fin |
| Aide-mémoire | une fiche par niveau atteint : l'essentiel, les mots de l'examen, les commandes |
| Mon parcours | niveaux, médailles et notions travaillées, à enregistrer en image |
| Journal du formateur | un tableau des résultats, écrit sur le PC ; rien n'est envoyé sur Internet |

## Installation

1. Prendre l'installateur, à sa sortie publique, dans la page des [versions](https://github.com/RBonsa404/IST_Network_Lab/releases).
2. L'ouvrir (un seul fichier d'environ 650 Mo, les deux versions comprises). Il choisit la version qui convient au PC, complète ou légère ; on peut cocher l'autre, ou les deux.
3. Lancer **IST Network Lab** depuis le menu Démarrer.

L'installation se fait sans droits d'administrateur et sans rien ajouter d'autre. La désinstallation passe par les paramètres de Windows et demande avant de toucher aux parties sauvegardées.

> [!NOTE]
> L'application est signée par DEDSEC TECHNOLOGIES avec son propre certificat. Windows ne le connaît pas encore et peut afficher un avertissement au premier lancement.

## Configuration

| | Version légère | Version complète |
|---|---|---|
| Système | Windows 10 ou 11, 64 bits | Windows 10 ou 11, 64 bits |
| Mémoire vive | 8 Go | 8 Go, 16 Go conseillés |
| Mémoire graphique | puce intégrée | 2 Go, 3 Go ou plus conseillés |
| Espace disque | 1,3 Go | 1,3 Go |

La version complète est un peu plus lourde et peut ne pas fonctionner sur toutes les machines. En dessous d'environ 3 Go de mémoire graphique, elle démarre avec une image un peu simplifiée et limitée à 45 ou 30 images par seconde. Le jeu le signale, et tout reste modifiable dans les paramètres.

## Commandes

| Touche | Action |
|---|---|
| `Z` `Q` `S` `D` ou flèches | marcher |
| `Maj` gauche | marcher vite |
| `C` | s'accroupir |
| Souris, clic gauche | regarder, prendre, brancher |
| `E` | utiliser |
| `Tab` | changer de bout du câble |
| `R` | ranger et étiqueter |
| `N` | ouvrir le carnet |
| `Entrée` | parole suivante |
| `Échap` | pause |

Au premier lancement, le jeu règle sa beauté sur le PC. Si l'image ralentit ensuite, il baisse de lui-même un peu de finesse, puis la remonte dès que possible (**Fluidité automatique**, rubrique **Image**).

Une manette branchée est reconnue, et le jeu affiche alors ses boutons. Les touches se modifient dans **Paramètres**, rubrique **Commandes**.

## Architecture

```mermaid
flowchart LR
    I[Installateur] --> L[Lanceur]
    L -->|selon le PC| C["Version complète<br/>Unity HDRP"]
    L -->|selon le PC| E["Version légère<br/>Unity URP"]
    B["Modèles 3D<br/>scripts Blender"] --> C
    C -->|conversion automatique| E
    M["Moteur réseau<br/>C# sans Unity"] --> C
    M --> E
```

| Composant | Rôle |
|---|---|
| Moteur réseau | simule postes, switchs, routeurs et ligne de commande ; il est indépendant de Unity et se teste seul |
| Jeu | déplacements, câbles souples, scénario, laboratoire, sauvegardes, réglages |
| Scripts Blender | construisent les équipements et les bâtiments à partir de cotes chiffrées |
| Lanceur | lit la configuration du PC et ouvre la bonne version |
| Installateur | installe, crée les raccourcis et désinstalle proprement |

## Structure du dépôt

```text
IST_Network_Lab/
├── Unity/             code du jeu et outils de l'éditeur, version complète
├── Unity-URP/         rendu propre à la version légère
├── Moteur-reseau/     simulation du réseau et ses essais
├── Blender/           scripts de construction des modèles 3D
├── Lanceur/           choix de la version selon le PC
├── Installateur/      script et images de l'installateur
└── images/            images de cette page
```

Ce dépôt contient le code. Les modèles, textures, personnages, sons et scènes n'y sont pas : ils sont volumineux, et certains ont une licence qui n'autorise leur diffusion qu'à l'intérieur du jeu. Le projet ne se reconstruit donc pas à partir du seul dépôt ; pour jouer, il faut passer par l'installateur.

## Vérifications

| Essai | Ce qu'il contrôle |
|---|---|
| `Moteur-reseau/essai` | le comportement du réseau et des commandes, sans ouvrir Unity |
| `EssaiPrologue` | le prologue, du début à la fin |
| `EssaiTournee` | les niveaux joués dans les salles |
| `EssaiAscenseur` | la fluidité des trajets entre les étages |
| `EssaiProfil` | le temps de calcul de chaque effet d'image |

## Marques et ressources

Cisco, Legrand, HP, Dell, APC, Fluke et StarTech sont des marques de leurs propriétaires. Leurs modèles sont représentés à des fins de formation. Ce projet n'est ni affilié à ces entreprises, ni approuvé par elles.

Les auteurs des ressources utilisées sont cités dans les **Crédits** du jeu.

## Contact

Un projet du **Club Informatique de l'IST**, réalisé par **DEDSEC TECHNOLOGIES**.

Abdoul Rachid Bonsa, [@RBonsa404](https://github.com/RBonsa404)
