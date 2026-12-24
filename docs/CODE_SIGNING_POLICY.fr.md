# Politique de signature de code

Free code signing provided by [SignPath.io](https://signpath.io), certificate by [SignPath Foundation](https://signpath.org).

## Ce qui est signé

`TURBiX.exe` (portable) et `TURBiX-Setup.exe` (programme d’installation), les deux fichiers publiés dans les [Releases](../../../releases) de ce dépôt. Rien d’autre n’est signé.

Les deux sont compilés à partir du code source de ce dépôt par un workflow GitHub Actions ([`release.yml`](../.github/workflows/release.yml)) et ne sont signés que depuis cette compilation. Le programme d’installation contient le `TURBiX.exe` déjà signé.

## Rôles

- **Auteurs et relecteurs :** le mainteneur, [JulianR87](https://github.com/JulianR87), et les personnes dont il relit et intègre les pull requests.
- **Approbation des demandes de signature :** [JulianR87](https://github.com/JulianR87).
- Le mainteneur utilise l’authentification multifacteur sur GitHub et sur SignPath.

## Politique de confidentialité

TURBiX ne transfère aucune information vers d’autres systèmes en réseau, sauf demande expresse de la personne qui l’utilise ou l’installe.

Par défaut, il n’utilise pas Internet. La seule exception est facultative et désactivée par défaut (Paramètres › Mises à jour) : si la personne l’active, ou clique sur « Rechercher maintenant », TURBiX demande à GitHub quelle est la dernière version et la liste des nouveautés dans sa langue. Il n’envoie rien du PC et ne télécharge ni n’installe jamais rien tout seul. (Deux autres cas sont annoncés à l’écran : la réparation `DISM /RestoreHealth` et l’activation de certaines fonctionnalités de Windows peuvent amener *Windows lui-même* à télécharger des fichiers depuis Windows Update.)

## Signaler un problème

Failles de sécurité : voir [SECURITY](SECURITY.fr.md). Tout ce qui semble anormal dans une version signée : ouvrir une [issue](../../../issues).
